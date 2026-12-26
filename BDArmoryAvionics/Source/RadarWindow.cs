using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

using BDArmory.Radar;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    /// <summary>
    /// When BDArmory's radar window is up. It shows itself on any craft that gets a radar picture, and its X only switches the craft's own
    /// radars off, so on a launcher that lives off the team's data link it could not be closed. Here X closes it on every craft, switching a
    /// radar on (or the Radar button under the weapon manager) opens it again, and craft whose weapons need no radar don't get it unasked.
    /// </summary>
    public static class RadarWindow
    {
        static readonly AccessTools.FieldRef<VesselRadarData, bool> Draws = AccessTools.FieldRefAccess<VesselRadarData, bool>("drawGUI");
        static readonly Dictionary<uint, bool> asked = new();                       // what the player chose, per craft
        static readonly Dictionary<uint, (float at, bool needs)> needs = new();
        static bool inWindow;

        public static bool Shown(VesselRadarData d) => d != null && Wanted(d);
        public static void Set(Vessel v, bool open) { if (v != null) asked[v.persistentId] = open; }

        static bool Wanted(VesselRadarData d)
        {
            var v = d.vessel; if (v == null) return false;
            if (asked.TryGetValue(v.persistentId, out var a)) return a;
            var wm = d.weaponManager;
            if (wm == null) return true;
            foreach (var r in wm.radars) if (r != null && r.radarEnabled) return true;
            foreach (var r in wm.irsts) if (r != null && r.irstEnabled) return true;
            return NeedsRadar(v);
        }

        /// <summary>Has it a missile that must be shown its target by radar?</summary>
        static bool NeedsRadar(Vessel v)
        {
            if (needs.TryGetValue(v.persistentId, out var n) && Time.time - n.at < 2f && Time.time >= n.at) return n.needs;
            bool any = false;
            foreach (var m in v.FindPartModulesImplementing<MissileBase>()) if (m != null && !m.HasFired && m.TargetingMode == MissileBase.TargetingModes.Radar) { any = true; break; }
            needs[v.persistentId] = (Time.time, any);
            return any;
        }

        [HarmonyPatch(typeof(VesselRadarData), "LateUpdate")]
        static class Hide { static void Postfix(VesselRadarData __instance) { if (Draws(__instance) && !Wanted(__instance)) Draws(__instance) = false; } }

        [HarmonyPatch(typeof(VesselRadarData), "WindowRadar")]
        static class Inside { static void Prefix() => inWindow = true; static void Finalizer() => inWindow = false; }

        [HarmonyPatch(typeof(VesselRadarData), "DisableAllRadars")]
        static class Close { static void Postfix(VesselRadarData __instance) { if (inWindow) Set(__instance.vessel, false); } }

        [HarmonyPatch(typeof(ModuleRadar), nameof(ModuleRadar.EnableRadar))]
        static class Open { static void Postfix(ModuleRadar __instance) { if (__instance.vessel != null) asked.Remove(__instance.vessel.persistentId); } }
    }
}
