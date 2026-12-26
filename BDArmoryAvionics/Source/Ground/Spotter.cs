using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

using BDArmory.Control;
using BDArmory.Targeting;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Howitzers and rocket trucks shoot over hills at what somebody else on their side sees. BDArmory only lets a crew fire at what it sees itself,
    /// so what every crew sees is written down here, and the long guns may use it for a short while. No spotter, no fire.
    /// </summary>
    [HarmonyPatch(typeof(MissileFire), nameof(MissileFire.CanSeeTarget), new[] { typeof(TargetInfo), typeof(bool), typeof(bool) })]
    static class Spotter
    {
        const float Fresh = 12; static readonly Dictionary<(string, Vessel), float> seen = new(); static readonly Dictionary<MissileFire, Transform> heads = new(); static float swept;
        internal static bool Long(MissileFire w) { var n = w.vessel?.rootPart?.partInfo?.name; return n is "ELE.Artillery" or "ELE.RocketTruck"; }

        static void Postfix(MissileFire __instance, TargetInfo target, ref MissileFire.TargetVisibility __result)
        {
            var v = target?.Vessel; if (v == null || __instance.vessel == null) return; var key = (__instance.Team.Name, v); float now = Time.time;
            if (now < swept || now - swept > 60) { swept = now; var old = new List<(string, Vessel)>(); foreach (var k in seen) if (k.Key.Item2 == null || now - k.Value > 60 || k.Value > now) old.Add(k.Key); foreach (var k in old) seen.Remove(k); }
            if (__result == MissileFire.TargetVisibility.Visible) { seen[key] = now; return; }
            if (!v.LandedOrSplashed) return;
            if (__instance.vessel.rootPart?.partInfo?.name == "ELE.Scout")      // the scout's camera looks out from the top of its mast, not from the seat
            {
                if ((v.CoM - __instance.vessel.CoM).sqrMagnitude > 36e6) return; if (!heads.TryGetValue(__instance, out var h) || h == null) heads[__instance] = h = __instance.vessel.rootPart.FindModelTransform("mastHead");
                if (h == null || BDArmory.Radar.RadarUtils.TerrainCheck(h.position, (Vector3)v.CoM + (Vector3)__instance.vessel.upAxis * v.vesselSize.y * .5f)) return;
                seen[key] = now; __instance.staleTarget[v] = false; __instance.detectedTargetTimeout[v] = 0; __result = MissileFire.TargetVisibility.Visible; return;
            }
            if (!Long(__instance)) return;
            if (!seen.TryGetValue(key, out var at) || now - at > Fresh) return;
            __instance.staleTarget[v] = false; __instance.detectedTargetTimeout[v] = 0; __result = MissileFire.TargetVisibility.Visible;
        }
    }

    /// <summary>A howitzer crew does not answer a tank two kilometres off with the roof gun.</summary>
    [HarmonyPatch(typeof(MissileFire), "CheckEngagementEnvelope")]
    static class MainGunFirst
    {
        static void Postfix(MissileFire __instance, BDArmory.Weapons.IBDWeapon weaponCandidate, float distanceToTarget, Vessel targetVessel, ref bool __result)
        { if (__result && distanceToTarget > 500 && targetVessel != null && targetVessel.LandedOrSplashed && weaponCandidate is BDArmory.Weapons.ModuleWeapon g && g.shortName.StartsWith("Roof") && Spotter.Long(__instance)) __result = false; }
    }
}
