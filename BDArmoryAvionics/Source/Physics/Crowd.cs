using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using BDArmory.Control;
using BDArmory.CounterMeasure;
using BDArmory.Damage;
using BDArmory.Radar;
using BDArmory.Settings;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Work that every craft does about every other craft. Harmless with two, most of the frame with thirty. Nothing here changes who
    /// sees or shoots whom: answers KSP already has are reused, messages go only to whom they concern, and scans take turns.
    /// </summary>
    static class Crowd
    {
        public static int Asked, Looked, Warned; public static string Tell() { string s = $"scans asked {Asked} done {Looked}, with a missile coming {Warned}, one turn in {Turns}"; Asked = Looked = Warned = 0; return s; }
        static int stamp => SolidWork.Tick;
        /// <summary>One turn in how many: none skipped below ten armed craft, five steps (0.1 s) at most.</summary>
        static int Turns => !AvionicsSettings.SolidPlanes ? 1 : Mathf.Clamp(FlightGlobals.VesselsLoaded.Count / 8, 1, 5);
        static bool Mine(UnityEngine.Object o, int turns) => turns <= 1 || (stamp + (o.GetInstanceID() & 0x7fffffff) / 2) % turns == 0;

        /// <summary>KSP adds up the bodies' weight every step anyway; asking each part and each tank again costs 70 parts a question.</summary>
        [HarmonyPatch(typeof(Vessel), nameof(Vessel.GetTotalMass))]
        static class Patch_Mass
        {
            static bool Prefix(Vessel __instance, ref float __result)
            {
                if (!AvionicsSettings.SolidPlanes || !__instance.loaded || __instance.packed || !(__instance.totalMass > .001) || __instance.parts.Count < 8) return true;
                if (!weighed.TryGetValue(__instance, out var w) || w.parts != __instance.parts.Count || stamp - w.at > 10 || stamp < w.at) { weighed[__instance] = (__instance.parts.Count, stamp); return true; }
                __result = (float)__instance.totalMass; return false;
            }
            static readonly Dictionary<Vessel, (int parts, int at)> weighed = new();
        }

        /// <summary>BDArmory calls every warning receiver and missile in the world for each radar pulse; all but the target's return at once.</summary>
        [HarmonyPatch(typeof(RadarWarningReceiver), nameof(RadarWarningReceiver.PingRWR), new[] { typeof(Vessel), typeof(Vector3), typeof(RadarWarningReceiver.RWRThreatTypes), typeof(float), typeof(Vessel) })]
        static class Patch_Ping
        {
            static readonly FieldInfo list = AccessTools.Field(typeof(RadarWarningReceiver), "OnRadarPing"); static Delegate known; static int at = -1;
            static readonly Dictionary<Vessel, List<RadarWarningReceiver.RadarPing>> by = new(); static readonly List<RadarWarningReceiver.RadarPing> rest = new();
            static bool Prefix(Vessel v, Vector3 source, RadarWarningReceiver.RWRThreatTypes type, float persistTime, Vessel vSource)
            {
                if (!AvionicsSettings.SolidPlanes || v == null) return true; var all = list.GetValue(null) as Delegate; if (all == null) return false;
                if (!ReferenceEquals(all, known) || at != stamp)
                {
                    known = all; at = stamp; if (by.Count > 400) by.Clear(); foreach (var l in by.Values) l.Clear(); rest.Clear();
                    foreach (var d in all.GetInvocationList()) { var one = (RadarWarningReceiver.RadarPing)d; if (d.Target is PartModule m) { if (m == null || m.vessel == null) continue; if (!by.TryGetValue(m.vessel, out var l)) by[m.vessel] = l = new(); l.Add(one); } else rest.Add(one); }
                }
                if (by.TryGetValue(v, out var mine)) for (int i = 0; i < mine.Count; i++) mine[i](v, source, type, persistTime, vSource);
                for (int i = 0; i < rest.Count; i++) rest[i](v, source, type, persistTime, vSource);
                return false;
            }
        }

        /// <summary>A jammer's pulse shows for 0.2 s; sent every 0.1 s it never blinks out.</summary>
        [HarmonyPatch(typeof(VesselECMJInfo), "FixedUpdate")]
        static class Patch_Jam { static bool Prefix(VesselECMJInfo __instance) => !AvionicsSettings.SolidPlanes || Mine(__instance, 5); }

        /// <summary>Looking around for threats. A craft with a missile coming at it looks at least every other step.</summary>
        [HarmonyPatch(typeof(MissileFire), "UpdateGuardViewScan")]
        static class Patch_Look
        {
            static readonly AccessTools.FieldRef<MissileFire, float> aimed = AccessTools.FieldRefAccess<MissileFire, float>("incomingMissTime");
            static bool Prefix(MissileFire __instance, out float __state) { __state = -1f; int t = Turns; Asked++; if (__instance.missileIsIncoming) Warned++; if (__instance.missileIsIncoming) t = Math.Min(t, 2); if (!Mine(__instance, t)) return false; if (t > 1) __state = aimed(__instance); Looked++; return true; }
            static void Postfix(MissileFire __instance, float __state) { if (__state < 0) return; float now = aimed(__instance); if (now > __state) aimed(__instance) = now + Time.fixedDeltaTime * (__instance.missileIsIncoming ? 1 : Turns - 1); }
        }

        /// <summary>Health of parts that nothing has touched.</summary>
        [HarmonyPatch(typeof(HitpointTracker), "FixedUpdate")]
        static class Patch_Health { static bool Prefix(HitpointTracker __instance) => !AvionicsSettings.SolidPlanes || BDArmorySettings.HEART_BLEED_ENABLED || !SolidCraft.IsMerged(__instance.part) || __instance.part.skinTemperature > 400 || __instance.part.temperature > 400 || Mine(__instance, 8); }
    }
}
