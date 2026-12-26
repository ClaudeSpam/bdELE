using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ELERangeFix
{
    /// <summary>
    /// Physics Range Extender's "terrain extender" makes every parked craft that comes into range the active vessel for two seconds, so that the
    /// ground loads under it, and puts it back at a position noted before that switch moved the world (or at none at all: 0,0,0). That throws craft
    /// about by up to the whole physics range. This turns that step off, has the terrain build itself under parked craft instead, and keeps
    /// them frozen until what they stood on is there.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Instantly, true)]
    public class RangeFix : MonoBehaviour
    {
        public static bool On = true;
        const int Ground = 1 << 15;

        void Start()
        {
            var h = new Harmony("ELE.RangeFix");
            var t = AccessTools.TypeByName("PhysicsRangeExtender.TerrainExtender");
            if (t == null) { Debug.Log("[ELE.RangeFix]: Physics Range Extender not found, nothing to do"); return; }
            var skip = new HarmonyMethod(typeof(RangeFix), nameof(Skip));
            h.Patch(AccessTools.Method(t, "FixedUpdate"), skip);
            h.Patch(AccessTools.Method(t, "Update"), skip);       // its on-screen message
            h.Patch(AccessTools.Method(typeof(Vessel), nameof(Vessel.GoOffRails)), new HarmonyMethod(typeof(RangeFix), nameof(WaitForGround)));
            h.Patch(AccessTools.Method(typeof(PQ), nameof(PQ.UpdateTargetRelativity)), null, new HarmonyMethod(typeof(RangeFix), nameof(NearestCraft)));
            DontDestroyOnLoad(this);
            Debug.Log("[ELE.RangeFix]: parked craft now load without switching to them");
        }

        static bool Skip() => !On;

        // ---- ground under parked craft: KSP refines each terrain tile by its distance to the active craft; here parked craft count too.
        struct Spot { public PQS sphere; public Vector3d dir; }
        static readonly List<Spot> spots = new List<Spot>();

        static void NearestCraft(PQ __instance, double ___angularinterval)
        {
            if (spots.Count == 0) return;
            for (int i = 0; i < spots.Count; i++)
            {
                if (spots[i].sphere != __instance.sphereRoot) continue;
                double dot = Vector3d.Dot(__instance.positionPlanetRelative, spots[i].dir);
                if (dot < 0.5) continue;
                double g = Math.Acos(Math.Min(1, dot)) * __instance.sphereRoot.radius * 1.3 * 2;      // twice as strict as for the active craft: just the ground around it
                if (g < __instance.gcd1) __instance.gcd1 = g;
                g -= ___angularinterval;
                if (g < __instance.gcDist) __instance.gcDist = g;
            }
        }

        // ---- frozen until the ground they stood on is there
        const float Slack = 0.75f, Near = 3000f;
        static readonly Dictionary<Guid, float> stood = new Dictionary<Guid, float>();   // height of a craft over what it stands on
        static readonly HashSet<Guid> waiting = new HashSet<Guid>();

        static bool Parked(Vessel v) => v != null && v.loaded && !v.isActiveVessel && v.Landed && !v.Splashed && !AtSea(v) && v.vesselType != VesselType.Debris && !v.isEVA && v.mainBody.pqsController != null;
        /// <summary>BDArmory makes ships "landed" on open water. No ground will ever come under them.</summary>
        static bool AtSea(Vessel v) => v.mainBody.ocean && v.altitude < 150 && v.mainBody.TerrainAltitude(v.latitude, v.longitude, true) < -3 && (Gap(v) is var g && (g < 0f || v.altitude - g < -2));
        static float Away(Vessel v) => (float)(v.CoM - FlightGlobals.ActiveVessel.CoM).magnitude;

        /// <summary>Height over the ground or runway below, or -1 without any.</summary>
        static float Gap(Vessel v)
        {
            Vector3 up = v.upAxis;
            return Physics.Raycast(v.vesselTransform.position + up * 100, -up, out var hit, 700, Ground, QueryTriggerInteraction.Ignore) ? hit.distance - 100 : -1f;
        }

        static bool WaitForGround(Vessel __instance)
        {
            var v = __instance;
            if (!On || !v.packed || FlightGlobals.ActiveVessel == null || !Parked(v)) return true;
            float away = Away(v);
            if (away < Near) { Woken(v); return true; }          // everything is loaded here: KSP's own check does the rest
            float gap = Gap(v);
            if (gap < 0f) { Waits(v, away); return false; }
            // Far from an airbase its runway isn't loaded, only the ground below it. Waking up on that means being buried once the runway appears.
            float was = stood.TryGetValue(v.id, out var s) ? s : v.protoVessel != null ? v.protoVessel.height : -1f;
            if (was > 0f && Mathf.Abs(gap - was) > Slack) { Waits(v, away); return false; }
            Woken(v);
            return true;
        }

        static void Waits(Vessel v, float away) { if (waiting.Add(v.id)) Debug.Log($"[ELE.RangeFix]: {v.vesselName}, {away / 1000:F1} km away, stays frozen until its ground is there"); }
        static void Woken(Vessel v) { if (waiting.Remove(v.id)) Debug.Log($"[ELE.RangeFix]: {v.vesselName} has its ground, {Away(v) / 1000:F1} km away"); }

        void FixedUpdate()
        {
            spots.Clear();
            if (!On || !HighLogic.LoadedSceneIsFlight || !FlightGlobals.ready || FlightGlobals.ActiveVessel == null) { if (!HighLogic.LoadedSceneIsFlight) { stood.Clear(); waiting.Clear(); } return; }
            var all = FlightGlobals.VesselsLoaded;
            for (int i = 0; i < all.Count; i++)
            {
                var v = all[i];
                if (!Parked(v)) continue;
                float away = Away(v);
                if (away > 1500f) spots.Add(new Spot { sphere = v.mainBody.pqsController, dir = v.mainBody.GetRelSurfaceNVector(v.latitude, v.longitude).normalized });
                if (v.packed) continue;
                float gap = Gap(v);
                bool known = stood.TryGetValue(v.id, out var was);
                if (known && away > Near && (gap < 0f || gap > was + Slack))
                {
                    v.GoOnRails();
                    v.heightFromTerrain = was;                    // what a save keeps
                    Waits(v, away);
                }
                else if (gap >= 0f) stood[v.id] = gap;
            }
        }
    }
}
