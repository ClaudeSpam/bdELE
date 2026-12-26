using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using BDArmory.Avionics;
using BDArmory.Control;

namespace ELEFleet
{
    [KSPAddon(KSPAddon.Startup.MainMenu, true)]
    public class Hooks : MonoBehaviour { void Awake() { var h = new Harmony("ELEFleet"); foreach (var t in typeof(Hooks).Assembly.GetTypes()) if (t.IsDefined(typeof(HarmonyPatch), false)) try { h.CreateClassProcessor(t).Patch(); } catch (System.Exception e) { Debug.LogError($"[ELEFleet] {t.Name} not hooked: {e.Message}"); } } }

    /// <summary>A ship on station keeps her place while her weapon manager fights: BDArmory's surface AI would otherwise leave the formation and run at the target.</summary>
    [HarmonyPatch(typeof(BDModuleSurfaceAI), "AutoPilot")]
    static class KeepStation
    {
        public static readonly HashSet<Vessel> On = new HashSet<Vessel>(); static readonly AccessTools.FieldRef<BDGenericAIBase, Vessel> Target = AccessTools.FieldRefAccess<BDGenericAIBase, Vessel>("targetVessel");
        static void Prefix(BDModuleSurfaceAI __instance) { if (On.Count > 0 && On.Contains(__instance.vessel)) Target(__instance) = null; }
    }

    /// <summary>A ship put into the world by the fleet is at sea already; the shipyard need not carry her there.</summary>
    [HarmonyPatch(typeof(ModuleELEShipyard), nameof(ModuleELEShipyard.OnStart))]
    static class NoLaunch { static void Prefix(ModuleELEShipyard __instance) { if (FleetFlight.Spawning) __instance.done = true; } }

    /// <summary>The camera stays with the player while a ship is being made.</summary>
    [HarmonyPatch(typeof(FlightGlobals), nameof(FlightGlobals.ForceSetActiveVessel))]
    static class NoJump1 { static bool Prefix(Vessel v) => !FleetFlight.Foreign(v); }
    [HarmonyPatch(typeof(FlightGlobals), nameof(FlightGlobals.SetActiveVessel), new[] { typeof(Vessel) })]
    static class NoJump2 { static bool Prefix(Vessel v, ref bool __result) { if (!FleetFlight.Foreign(v)) return true; __result = false; return false; } }

    /// <summary>Fleets on the map of the C2 console.</summary>
    [HarmonyPatch(typeof(C2ConsoleWindow), "DrawMap")]
    static class ConsoleMap
    {
        static readonly System.Reflection.MethodInfo to = AccessTools.Method(typeof(C2ConsoleWindow), "ToMap", new[] { typeof(Rect), typeof(CelestialBody), typeof(double), typeof(double) }); static System.Func<Rect, CelestialBody, double, double, Vector2> map;
        static void Postfix(Rect __0, CelestialBody __2) { if (Event.current.type != EventType.Repaint || __2 == null || __2 != FleetScenario.Home || FleetScenario.W == null || !FleetScenario.W.set.map || to == null) return; map = map ?? AccessTools.MethodDelegate<System.Func<Rect, CelestialBody, double, double, Vector2>>(to); var m = __0; Plot.Fleet(g => { var p = map(m, __2, g.lat, g.lon); return (p, m.Contains(p)); }, m); }
    }
}
