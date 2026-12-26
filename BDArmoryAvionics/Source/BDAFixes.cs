using System.Runtime.CompilerServices;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BDArmory.Competition;
using BDArmory.Control;
using BDArmory.Radar;
using BDArmory.VesselSpawning;
using BDArmory.Weapons;
using HarmonyLib;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>The radar window sized its lists without the radars of other craft, but still walked over them: an error every frame and a dead window.</summary>
    [HarmonyPatch(typeof(VesselRadarData), "UpdateGUIData")]
    static class Patch_RadarListSize
    {
        static readonly FieldInfo[] floats = { F("radarAngleArr"), F("radarCurrAngleArr"), F("radarFOVAngleArr") }, points = { F("scanPosArr"), F("leftPosArr"), F("rightPosArr") };
        static readonly FieldInfo size = F("arrSize"), radars = F("rCount"), irsts = F("iCount");
        static FieldInfo F(string n) => AccessTools.Field(typeof(VesselRadarData), n);
        static void Prefix(VesselRadarData __instance)
        {
            int need = (int)radars.GetValue(__instance) + (int)irsts.GetValue(__instance);
            if ((int)size.GetValue(__instance) >= need) return;
            foreach (var f in floats) f.SetValue(__instance, new float[need]);
            foreach (var f in points) f.SetValue(__instance, new Vector2[need]);
            size.SetValue(__instance, need);
        }
    }

    /// <summary>An up to date target was written to the log as an error on every shot.</summary>
    [HarmonyPatch(typeof(ModuleWeapon), "CheckAIAutofire")]
    static class Patch_StaleTargetLog
    {
        static void Quiet(object o) { }
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code)
        {
            var log = AccessTools.Method(typeof(Debug), nameof(Debug.LogError), new[] { typeof(object) });
            foreach (var c in code)
            {
                if (c.Calls(log)) { c.opcode = OpCodes.Call; c.operand = AccessTools.Method(typeof(Patch_StaleTargetLog), nameof(Quiet)); }
                yield return c;
            }
        }
    }

    /// <summary>Merchant ships carry no weapon manager, and the spawner threw them away for it.</summary>
    [HarmonyPatch(typeof(BDACompetitionMode), "IsValidVessel")]
    static class Patch_MerchantSpawn
    {
        static void Postfix(Vessel vessel, ref BDACompetitionMode.InvalidVesselReason __result)
        {
            if (__result == BDACompetitionMode.InvalidVesselReason.None || vessel == null || vessel.rootPart == null) return;
            var s = SingleVesselSpawning.Instance;
            if (s != null && s.vesselsSpawning && Merchant(vessel)) __result = BDACompetitionMode.InvalidVesselReason.None;
        }
        internal static bool Merchant(Vessel v) => v != null && v.rootPart != null && v.rootPart.Modules.Contains("ModuleELECivilShip") && v.FindPartModuleImplementing<MissileFire>() == null;
    }

    /// <summary>...and then waited for that weapon manager until it fell over.</summary>
    [HarmonyPatch(typeof(VesselSpawnerBase), "WaitForWeaponManager")]
    static class Patch_MerchantNoWait
    {
        static IEnumerator Nothing() { yield break; }
        static bool Prefix(Vessel vessel, ref IEnumerator __result) { if (!Patch_MerchantSpawn.Merchant(vessel)) return true; __result = Nothing(); return false; }
    }

    /// <summary>The surface pilot of a merchant ship has no unlocked-limits switch, and stopped starting up when it looked for it.</summary>
    [HarmonyPatch(typeof(BDModuleSurfaceAI), "SetOnUpToElevenChanged")]
    static class Patch_SurfaceHelm
    {
        static bool Prefix(BDModuleSurfaceAI __instance)
        {
            var f = __instance.Fields["upToEleven"];
            return f != null && (HighLogic.LoadedSceneIsFlight ? f.uiControlFlight : f.uiControlEditor) is UI_Toggle;
        }
    }

    /// <summary>The refuelling mod switches its whole part on when a craft loads. On a one-piece jet that also tried to start the engines, and its labels failed.</summary>
    [HarmonyPatch]
    static class Patch_ProbeStart
    {
        internal static bool Busy;
        static IEnumerable<MethodBase> TargetMethods() { foreach (var n in new[] { "FuelProbe", "FuelBoom", "FuelBoomAndPod" }) { var m = AccessTools.TypeByName(n) is System.Type t ? AccessTools.DeclaredMethod(t, "OnStart") : null; if (m != null) yield return m; } }
        static bool Prepare() => AccessTools.TypeByName("FuelProbe") != null;
        static void Prefix() => Busy = true;
        static System.Exception Finalizer(System.Exception __exception) { Busy = false; return __exception is System.NullReferenceException ? null : __exception; }
    }
    [HarmonyPatch(typeof(ModuleEngines), "OnActive")]
    static class Patch_ProbeNoEngine { static bool Prefix() => !Patch_ProbeStart.Busy; }

    /// <summary>KSP brakes anything that moves slowly in water. A big ship never got away from it: a carrier at full power stayed at 0.3 m/s. Our hulls make their own resistance.</summary>
    [HarmonyPatch(typeof(PartBuoyancy), "FixedUpdate")]
    static class Patch_ShipBrake
    {
        static readonly ConditionalWeakTable<Part, object> hulls = new(); static readonly object yes = new(), no = new();
        static void Postfix(Part ___part)
        {
            if (___part == null || ___part.rb == null || !___part.WaterContact) return; if (!hulls.TryGetValue(___part, out var k)) hulls.Add(___part, k = ___part.FindModuleImplementing<ModuleELEShipHull>() != null || ___part.Modules.Contains("ModuleELECivilShip") ? yes : no);
            if (k == yes) { ___part.rb.drag = 0; ___part.rb.angularDrag = .05f; }
        }
    }

    /// <summary>BDArmory counts a turret's middle from the part's nose. The helicopter's guns look out of the windows and the ramp, so their mounts get a fixed foot that keeps that direction.</summary>
    [HarmonyPatch(typeof(BDArmory.WeaponMounts.ModuleTurret), "OnStart")]
    static class Patch_WindowGuns
    {
        const string Foot = "ELEgunFoot";
        static void Prefix(BDArmory.WeaponMounts.ModuleTurret __instance)
        {
            if (__instance.part?.partInfo == null || __instance.part.partInfo.name.Replace('_', '.') != "ELE.HeavyLift") return; var t = __instance.part.FindModelTransform(__instance.yawTransformName); if (t == null || t.parent == null || t.parent.name == Foot) return;
            var f = new GameObject(Foot).transform; f.SetParent(t.parent, false); f.localPosition = t.localPosition; f.localRotation = t.localRotation; f.localScale = Vector3.one; t.SetParent(f, false); t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity;
        }
    }
}
