using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using BDArmory.Competition;
using BDArmory.Control;
using BDArmory.CounterMeasure;
using BDArmory.Extensions;
using BDArmory.Settings;
using BDArmory.Targeting;
using BDArmory.UI;
using BDArmory.Radar;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Air on merged craft. All parts of one body meet the same wind, so their summed drag and body lift is one force and one torque
    /// that turn with the body and grow with the wind's pressure. It is worked out part by part every third step and scaled in between.
    /// The craft being flown is always worked out in full.
    /// </summary>
    static class SolidAir
    {
        static int Turns => SolidWork.Craft < 40 ? 3 : 5;
        class Sum { public Vector3 force, torque, f, t, own, ownT; public float q; public bool ready; }
        static readonly Dictionary<Part, Sum> sums = new(); static Vessel cv; static float ct = -1; static bool lazy, full;
        static int step => SolidWork.Tick;
        public static void Clear() { sums.Clear(); cv = null; }
        public static void Remove(Part p) => sums.Remove(p);
        public static bool Ready(Part root) => sums.TryGetValue(root, out var s) && (s.ready || s.q < 0);
        /// <summary>The body's drag as last measured, at today's wind.</summary>
        public static void Push(Part p, Rigidbody rb)
        {
            if (!sums.TryGetValue(p, out var s)) return; if (s.q < 0) { s.q = -s.q; s.force = s.f; s.torque = s.t; s.ready = true; }
            if (s.q > 1f) { float k = Mathf.Clamp(Wind(p, rb) / s.q, 0f, 2f); rb.AddForce(rb.rotation * (s.force + s.own) * k); rb.AddTorque(rb.rotation * (s.torque + s.ownT) * k); }
        }

        /// <summary>lazy: this craft may skip; full: this step is worked out.</summary>
        static void Look(Vessel v)
        {
            if (ReferenceEquals(v, cv) && ct == Time.fixedTime) return; cv = v; ct = Time.fixedTime;
            lazy = AvionicsSettings.SolidPlanes && v != null && !v.packed && v != FlightGlobals.ActiveVessel && SolidCraft.IsSolid(v) && !v.Splashed; full = !lazy || LightCraft.Is(v) || (step + (v.GetInstanceID() & 0x7fffffff) / 2) % Turns == 0;
        }
        static float Wind(Part p, Rigidbody rb) => (float)p.vessel.atmDensity * (rb.velocity + (Vector3)Krakensbane.GetFrameVelocity()).sqrMagnitude;

        [HarmonyPatch(typeof(FlightIntegrator), "UpdateAerodynamics")]
        static class Patch_Air
        {
            static bool Prefix(Part part)
            {
                Look(part.vessel); if (!lazy) return true; var rb = part.rb;
                if (rb != null)
                {
                    if (!SolidCraft.IsBody(part)) return true; if (!sums.TryGetValue(part, out var s)) sums[part] = s = new Sum();
                    if (full) { s.f = s.t = s.own = s.ownT = Vector3.zero; s.ready = false; s.q = -Wind(part, rb); }
                    else if (s.ready || s.q < 0)
                    {
                        if (s.q < 0) { s.q = -s.q; s.force = s.f; s.torque = s.t; s.ready = true; }
                        if (s.q > 1f) { float k = Mathf.Clamp(Wind(part, rb) / s.q, 0f, 2f); rb.AddForce(rb.rotation * s.force * k); rb.AddTorque(rb.rotation * s.torque * k); }
                    }
                    return true;
                }
                if (full) return true;
                return !(sums.TryGetValue(SolidCraft.Carrier(part), out var c) && c.ready);
            }
        }
        static void Add(Part p, Rigidbody rb, Vector3 force, Vector3 at, ForceMode mode)
        {
            if (!lazy || !full || !sums.TryGetValue(p.rb != null ? p : SolidCraft.Carrier(p), out var s)) return;
            if (mode == ForceMode.Acceleration) force *= rb.mass; var back = Quaternion.Inverse(rb.rotation); force = back * force; var turn = Vector3.Cross(back * (at - rb.worldCenterOfMass), force); if (p.rb != null) { s.own += force; s.ownT += turn; } else { s.f += force; s.t += turn; }
        }
        [HarmonyPatch(typeof(FlightIntegrator), "ApplyAeroDrag")]
        static class Patch_Drag { static void Postfix(Part part, Rigidbody rbPossible, ForceMode mode) { if (lazy && full) Add(part, rbPossible, -part.dragVectorDir * part.dragScalar, part.partTransform.TransformPoint(part.CoPOffset), mode); } }
        [HarmonyPatch(typeof(FlightIntegrator), "ApplyAeroLift")]
        static class Patch_Lift { static void Postfix(Part part, Rigidbody rbPossible, ForceMode mode) { if (lazy && full) Add(part, rbPossible, part.partTransform.TransformDirection(part.bodyLiftLocalVector), part.partTransform.TransformPoint(part.bodyLiftLocalPosition), mode); } }

        /// <summary>On the steps in between, only the few parts that have a body are visited, not the whole tree.</summary>
        [HarmonyPatch(typeof(FlightIntegrator), "Integrate")]
        static class Patch_Tree
        {
            static readonly System.Action<FlightIntegrator, Part> air = AccessTools.MethodDelegate<System.Action<FlightIntegrator, Part>>(AccessTools.Method(typeof(FlightIntegrator), "UpdateAerodynamics"));
            static bool Prefix(FlightIntegrator __instance, Part part)
            {
                var v = part.vessel; if (part.parent != null || v == null || part != v.rootPart) return true; Look(v); if (!lazy || full) return true;
                if (!sums.TryGetValue(part, out var s) || !(s.ready || s.q < 0)) return true;
                Vector3 a = v.precalc.integrationAccel; bool g = a != Vector3.zero; var all = v.parts;       // the public value: KSP Retooled caches it, stock KSP does not var all = v.parts;
                for (int i = 0; i < all.Count; i++)
                {
                    var p = all[i]; var rb = p.rb; if (rb is null) continue; if (rb == null) continue; if (g) { rb.AddForce(a, ForceMode.Acceleration); if (p.servoRb != null) p.servoRb.AddForce(a, ForceMode.Acceleration); }
                    if (p.force != Vector3d.zero) rb.AddForce(p.force); if (p.torque != Vector3d.zero) rb.AddTorque(p.torque); for (int k = p.forces.Count - 1; k >= 0; k--) rb.AddForceAtPosition(p.forces[k].force, p.forces[k].pos);
                    p.forces.Clear(); p.force.Zero(); p.torque.Zero(); air(__instance, p);
                }
                return false;
            }
        }
        /// <summary>Weight of every part and tank: fuel does not burn that fast.</summary>
        [HarmonyPatch(typeof(FlightIntegrator), "UpdateMassStats")]
        static class Patch_Weigh { static readonly AccessTools.FieldRef<FlightIntegrator, Vessel> of = AccessTools.FieldRefAccess<FlightIntegrator, Vessel>("vessel"); static bool Prefix(FlightIntegrator __instance) { Look(of(__instance)); return full; } }

        /// <summary>Air density, speed of sound and shape tables of each part: read again on the same steps.</summary>
        [HarmonyPatch(typeof(FlightIntegrator), "DragCubeSetupAndPartAeroStats")]
        static class Patch_Tables { static bool Prefix(Vessel v) { Look(v); return full; } }
    }

    /// <summary>With many craft about, one physics step does for two: merged craft have no joints that need the finer one.</summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class CrowdStep : MonoBehaviour
    {
        public const int From = 20; bool on; float next;
        void Update()
        {
            if (Time.realtimeSinceStartup < next) return; next = Time.realtimeSinceStartup + 1f; int n = 0, loose = 0;
            if (AvionicsSettings.SolidPlanes && AvionicsSettings.CrowdStep && FlightGlobals.ready) foreach (var v in FlightGlobals.VesselsLoaded) { if (v == null || v.packed) continue; if (SolidCraft.IsSolid(v)) n++; else if (v.parts.Count > 20) loose++; }
            bool want = n >= (on ? From - 5 : From) && loose <= 2 && Time.timeScale == 1f && TimeWarp.CurrentRate <= 1f; float dt = .02f * Time.timeScale;
            if (want && Mathf.Abs(Time.fixedDeltaTime - .02f) < .001f) { Time.fixedDeltaTime = .04f; if (Time.maximumDeltaTime < .04f) Time.maximumDeltaTime = .04f; if (!on) Debug.Log($"[BDArmoryAvionics]: {n} merged craft, physics at 25 steps a second"); on = true; }
            else if (!want && on) { Back(); Debug.Log("[BDArmoryAvionics]: physics back at 50 steps a second"); }
        }
        void Back() { if (Mathf.Abs(Time.fixedDeltaTime - .04f) < .001f && TimeWarp.CurrentRate <= 1f) Time.fixedDeltaTime = .02f; on = false; }
        void OnDestroy() { if (on) Back(); }
    }

    /// <summary>The jammers of the moment, gathered once a step. BDArmory asks every craft in the world for every missile and target.</summary>
    [HarmonyPatch(typeof(RadarUtils), nameof(RadarUtils.GetStandoffJammingModifier))]
    static class StandoffJammers
    {
        struct Jam { public Vessel v; public Vector3 at; public float power; public BDTeam team; }
        static readonly List<Jam> jams = new(); static float at = -1;
        static bool Prefix(Vessel v, BDTeam team, Vector3 position, Vessel targetV, float signature, ref float __result)
        {
            if (!AvionicsSettings.SolidPlanes || BDArmorySettings.DEBUG_RADAR) return true;
            if (at != Time.fixedTime)
            {
                at = Time.fixedTime; jams.Clear();
                foreach (var c in BDATargetManager.LoadedVessels) { if (c == null || !c.loaded || c.vesselType == VesselType.Debris) continue; var j = c.gameObject.GetComponent<VesselECMJInfo>(); if (!j || !(j.lockBreakStrength > 0f)) continue; var w = c.ActiveController().WM; if (w) jams.Add(new Jam { v = c, at = c.CoM, power = j.lockBreakStrength, team = w.Team }); }
            }
            __result = 1f; if (signature == 0f || jams.Count == 0 || targetV.ActiveController().WM == null) return false;
            float sum = 0; Vector3 to = targetV.CoM - position; float far = to.sqrMagnitude; if (far <= 0) return true;
            foreach (var j in jams)
            {
                if (ReferenceEquals(j.v, v) || ReferenceEquals(j.v, targetV)) continue; Vector3 d = j.at - position; float dot = Vector3.Dot(to, d); if (dot <= 0f) continue; float dd = d.sqrMagnitude; if (dd >= far * 10f || team.IsFriendly(j.team)) continue;
                float c = dot / Mathf.Sqrt(far * dd); sum += Mathf.Clamp01(c * c * c) * Mathf.Clamp(1f - Mathf.Log10(dd / far), 0f, 3f) * j.power;
            }
            __result = Mathf.Max(signature - sum / 100f, 0f) / signature; return false;
        }
    }
}
