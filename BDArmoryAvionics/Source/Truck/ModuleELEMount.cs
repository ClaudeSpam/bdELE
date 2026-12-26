using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using BDArmory.WeaponMounts;
using BDArmory.Weapons;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    /// <summary>
    /// For a turret that carries guns and missiles on one mount. Keeps the missiles in their tubes while the guns are doing the aiming,
    /// and stops the weapon that was just put away from pulling the turret home while the other one is using it.
    /// </summary>
    public class ModuleELEMount : PartModule
    {
        static readonly System.Reflection.MethodInfo follow = AccessTools.Method(typeof(MissileTurret), "UpdateMissilePositions");
        MissileTurret missiles;
        ModuleWeapon gun;
        ModuleTurret turret;
        Quaternion yaw, pitch;

        public override void OnStart(StartState state)
        {
            missiles = part.FindModuleImplementing<MissileTurret>(); gun = part.FindModuleImplementing<ModuleWeapon>(); turret = part.FindModuleImplementing<ModuleTurret>();
        }

        public bool Busy => gun != null && (gun.weaponState == ModuleWeapon.WeaponStates.Enabled || gun.weaponState == ModuleWeapon.WeaponStates.PoweringUp) || missiles != null && missiles.turretEnabled;

        public void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || missiles == null || turret == null || turret.yawTransform == null || vessel == null || vessel.packed) return;
            if (turret.yawTransform.localRotation == yaw && turret.pitchTransform.localRotation == pitch) return;
            yaw = turret.yawTransform.localRotation; pitch = turret.pitchTransform.localRotation;
            if (!missiles.turretEnabled) follow.Invoke(missiles, null);
        }
    }

    /// <summary>BDArmory makes its ripple list only when it reads saved data, so picking a gun failed on a craft file without any.</summary>
    [HarmonyPatch(typeof(BDArmory.Control.MissileFire), "UpdateSelectedWeaponState")]
    static class Patch_MissileFire_RippleList
    {
        static void Prefix(ref Dictionary<string, BDArmory.Weapons.RippleOption> ___rippleDictionary)
        {
            if (___rippleDictionary == null) ___rippleDictionary = new Dictionary<string, BDArmory.Weapons.RippleOption>();
        }
    }

    /// <summary>A missile leaving its tube must not bump into the launcher or the missiles still packed around it.</summary>
    [HarmonyPatch(typeof(MissileLauncher), nameof(MissileLauncher.FireMissile))]
    static class Patch_MissileLauncher_TubeClearance
    {
        static void Prefix(MissileLauncher __instance, out List<Collider> __state)
        {
            __state = null;
            var t = __instance.missileTurret; if (t == null || t.part == null || __instance.vessel != t.vessel) return;
            if (t.part.FindModuleImplementing<ModuleELEMount>() == null && t.part.FindModuleImplementing<ModuleELEErector>() == null) return;
            __state = new List<Collider>();
            foreach (var p in t.vessel.parts) if (p != __instance.part) foreach (var c in p.GetComponentsInChildren<Collider>()) if (!c.isTrigger) __state.Add(c);
        }
        static void Postfix(MissileLauncher __instance, List<Collider> __state)
        {
            if (__state != null && __instance != null && __instance.HasFired) __instance.StartCoroutine(Clear(__instance, __state));
        }
        static IEnumerator Clear(MissileLauncher ml, List<Collider> others)
        {
            var mine = new List<Collider>(); foreach (var c in ml.part.GetComponentsInChildren<Collider>()) if (!c.isTrigger) mine.Add(c);
            // KSP rebuilds these pairs when the vessel splits, so keep setting them until the missile is well away
            for (float end = Time.time + 1.2f; Time.time < end && ml != null;)
            {
                foreach (var a in mine) if (a != null) foreach (var b in others) if (b != null && b.gameObject.activeInHierarchy && a.enabled && b.enabled) Physics.IgnoreCollision(a, b, true);
                yield return new WaitForFixedUpdate();
            }
        }
    }

    [HarmonyPatch(typeof(ModuleTurret), nameof(ModuleTurret.ReturnTurret))]
    static class Patch_ModuleTurret_SharedMount
    {
        static bool Prefix(ModuleTurret __instance, ref bool __result)
        {
            var m = __instance.part.FindModuleImplementing<ModuleELEMount>();
            if (m == null || !m.Busy) return true;
            __result = true; return false;
        }
    }
}
