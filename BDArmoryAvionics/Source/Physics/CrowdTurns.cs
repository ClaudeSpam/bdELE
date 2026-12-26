using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Merged craft nobody is flying share out their thinking when there are many. Between turns the stick stays where the pilot left it
    /// and the engines go on pushing as hard as they did; fuel for the steps between is taken in lumps. Below ten craft nothing changes.
    /// </summary>
    static class CrowdTurns
    {
        static int step => SolidWork.Tick;
        static int PilotTurns => SolidWork.Craft < 10 ? 1 : SolidWork.Craft < 40 ? 2 : 3;
        static int EngineTurns => SolidWork.Craft < 10 ? 1 : SolidWork.Craft < 40 ? 2 : 3;
        static bool Rests(Vessel v, int turns) => turns > 1 && v is not null && SolidWork.Has(v) && !v.packed && v != FlightGlobals.ActiveVessel && (step + (v.GetInstanceID() & 0x7fffffff) / 2) % turns != 0;

        static int asked, rested, unknown; public static string Tell() { var t = $"pilots asked {asked}, rested {rested}, no stick kept {unknown}, craft {SolidWork.Craft}, turns {PilotTurns}, tick {step}"; asked = rested = unknown = 0; return t; }
        static readonly Dictionary<Vessel, FlightCtrlState> stick = new();
        public static void Forget(Vessel v) => stick.Remove(v);
        public static void Clear() { stick.Clear(); owed.Clear(); }

        /// <summary>KSP centres the stick of every craft but the flown one, then asks its autopilots. On a resting step it gets the last answer.</summary>
        [HarmonyPatch(typeof(Vessel), nameof(Vessel.FeedInputFeed))]
        static class Patch_Pilot
        {
            static bool Prefix(Vessel __instance, out bool __state) { __state = true; asked++; if (!Rests(__instance, PilotTurns)) return true; if (!stick.TryGetValue(__instance, out var s)) { unknown++; return true; } rested++; __state = false; __instance.ctrlState.CopyFrom(s); return false; }
            static void Postfix(Vessel __instance, bool __state) { if (!__state || PilotTurns == 1 || !SolidWork.Has(__instance)) return; if (!stick.TryGetValue(__instance, out var s)) stick[__instance] = s = new FlightCtrlState(); s.CopyFrom(__instance.ctrlState); }
        }

        static readonly Dictionary<ModuleEngines, (int steps, double fuel)> owed = new();
        public static void Prune() { List<ModuleEngines> gone = null; foreach (var e in owed.Keys) if (e == null) (gone ??= new()).Add(e); if (gone != null) foreach (var e in gone) owed.Remove(e); }
        /// <summary>The same push as last time.</summary>
        internal static void Coast(ModuleEngines e)
        {
            if (!e.EngineIgnited || !(e.finalThrust > 0f)) return;
                var p = e.part; for (int i = 0; i < e.thrustTransforms.Count; i++) { var t = e.thrustTransforms[i]; if (t != null) p.AddForceAtPosition(-t.forward * e.finalThrust * e.thrustTransformMultipliers[i], t.position); }
                owed.TryGetValue(e, out var o); owed[e] = (o.steps + 1, o.fuel + e.requestedMassFlow * Time.fixedDeltaTime); 
        }
        [HarmonyPatch(typeof(ModuleEngines), nameof(ModuleEngines.FixedUpdate))]
        static class Patch_Engine
        {
            static bool Prefix(ModuleEngines __instance, out bool __state)
            {
                __state = true; int turns = EngineTurns; if (LightCraft.Working || turns == 1 || !Rests(__instance.vessel, turns)) return true; __state = false; Coast(__instance); return false;
            }
            static void Postfix(ModuleEngines __instance, bool __state)
            {
                if (!__state || owed.Count == 0 || !owed.TryGetValue(__instance, out var o) || o.steps < 20 || CheatOptions.InfinitePropellant) return; owed[__instance] = default;
                if (__instance.EngineIgnited && !__instance.flameout && o.fuel > 0) __instance.RequestPropellant(o.fuel);
            }
        }

        /// <summary>Volume of every sound source: ten times a second does.</summary>
        [HarmonyPatch(typeof(AudioFX), "Update")]
        static class Patch_Sound { static bool Prefix(AudioFX __instance) => SolidWork.Craft < 10 || (Time.frameCount + (__instance.GetInstanceID() & 0x7fffffff) / 2) % 8 == 0; }
    }
}
