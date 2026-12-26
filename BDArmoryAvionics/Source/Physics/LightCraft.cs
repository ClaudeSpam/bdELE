using System.Collections.Generic;
using System.Linq;
using BDArmory.Damage;
using BDArmory.FX;
using BDArmory.Weapons.Missiles;
using HarmonyLib;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// A merged craft in the distance as one object. Its wings, flaps and engines are read once into plain lists; one loop works out
    /// what KSP's modules would, with KSP's own formulas, and pushes the body once. The parts' own scripts are switched off. Weapons,
    /// radar and pilot stay BDArmory's. Near the camera, when flown, or when hit, the parts take over again at the same speed.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class LightCraft : MonoBehaviour
    {
        const float Far = 300f, Near = 250f; const int From = 10, FullEvery = 10; static int EngineEvery => SolidWork.Craft < 40 ? 5 : 10;
        /// <summary>For tests: 1 makes every craft but the flown one light, whatever the distance and number.</summary>
        public static float Force;

        class Wing
        {
            public ModuleLiftingSurface m; public ModuleControlSurface c; public Vector3 at, lift, axis, pushLift, pushDrag; public float coeff, area; public bool omni, square, drag;
            public FloatCurve cl, clm, cd, cdm; public float ml, md; public float range, pitch, yaw, roll, rest, max, speed, dir; public bool smooth;
        }
        class Light { public Vessel v; public Part root; public readonly List<Wing> wings = new(); public readonly List<ModuleEngines> engines = new(); public int parts, turn; public readonly Dictionary<Part, List<Behaviour>> off = new(); }
        static readonly Dictionary<Vessel, Light> lights = new(); static readonly Dictionary<Vessel, float> hold = new(); static int nth; float next;
        public static int Count => lights.Count; public static bool Is(Vessel v) => v is not null && lights.ContainsKey(v);
        internal static bool Working;       // an engine is being run on purpose, not by KSP

        static readonly AccessTools.FieldRef<ModuleLiftingSurface, Transform> baseOf = AccessTools.FieldRefAccess<ModuleLiftingSurface, Transform>("baseTransform");
        static readonly AccessTools.FieldRef<ModuleControlSurface, float> bent = AccessTools.FieldRefAccess<ModuleControlSurface, float>("deflection"), facing = AccessTools.FieldRefAccess<ModuleControlSurface, float>("deflectionDirection");

        void Awake() { Clear(); GameEvents.onVesselDestroy.Add(Gone); GameEvents.onVesselChange.Add(Flown); GameEvents.onVesselGoOnRails.Add(Flown); }
        void OnDestroy() { GameEvents.onVesselDestroy.Remove(Gone); GameEvents.onVesselChange.Remove(Flown); GameEvents.onVesselGoOnRails.Remove(Flown); Clear(); }
        static void Clear() { lights.Clear(); hold.Clear(); }
        void Gone(Vessel v) { lights.Remove(v); hold.Remove(v); }
        void Flown(Vessel v) => Wake(v, 1f);

        /// <summary>Back to real parts, for at least so many seconds.</summary>
        public static void Wake(Vessel v, float secs)
        {
            if (v is null) return; hold[v] = Time.time + secs; if (!lights.TryGetValue(v, out var l)) return; lights.Remove(v);
            foreach (var p in l.off.Keys.ToArray()) Restore(l, p);
        }
        static void Restore(Light l, Part p) { if (!l.off.TryGetValue(p, out var list)) return; l.off.Remove(p); foreach (var b in list) if (b != null) b.enabled = true; SolidWork.Wake(p); }
        /// <summary>A part is leaving its craft: a missile let go, a piece shot off.</summary>
        public static void Leaves(Part p) { if (lights.Count == 0) return; foreach (var l in lights.Values) if (l.off.ContainsKey(p)) { Restore(l, p); return; } }

        void Update()
        {
            if (Time.time < next || !FlightGlobals.ready || FlightCamera.fetch == null) return; next = Time.time + .25f; var eye = FlightCamera.fetch.transform.position; int made = 0;
            foreach (var v in lights.Keys.ToArray()) if (v == null || !v.loaded || !SolidCraft.IsSolid(v)) { Wake(v, 1f); } else if (v == FlightGlobals.ActiveVessel || v.packed || Force <= 0 && (!Crowd() || Vector3.Distance(eye, v.CoM) < Near) || v.radarAltitude < 40) Wake(v, 2f); else if (lights[v].parts != v.parts.Count) Read(lights[v]);
            foreach (var v in FlightGlobals.VesselsLoaded)
            {
                if (made >= 4 || v == null || v.packed || v == FlightGlobals.ActiveVessel || lights.ContainsKey(v) || !SolidCraft.IsSolid(v) || v.radarAltitude < 60 || hold.TryGetValue(v, out float t) && Time.time < t) continue;
                if (Force > 0 || AvionicsSettings.SolidPlanes && Crowd() && Vector3.Distance(eye, v.CoM) > Far) { Make(v); made++; }
            }
        }
        static bool Crowd() => SolidWork.Craft >= From;

        static bool Ours(Behaviour b) => b.GetType().Assembly == typeof(MissileLauncher).Assembly;
        static bool Stops(Behaviour b)
        {
            if (b is KSPParticleEmitter || b is EffectBehaviour || b is HitpointTracker || b is BDAGaplessParticleEmitter) return true;
            if (!(b is PartModule) || Ours(b) || b.GetType().Assembly == typeof(LightCraft).Assembly) return false;
            return !(b is ModuleReactionWheel || b is ModuleCommand || b is ModuleGimbal || b is KerbalEVA);
        }

        static void Make(Vessel v)
        {
            foreach (var p in v.parts) if (p.Modules.Cast<PartModule>().Any(m => m is ModuleControlSurface c && c.displaceVelocity || m is ModuleLiftingSurface s && s.nodeEnabled)) { hold[v] = Time.time + 60f; return; }
            var l = new Light { v = v, root = v.rootPart, turn = nth++ }; Read(l); lights[v] = l;
            foreach (var p in v.parts)
            {
                if (p != v.rootPart && p.rb != null) continue;       // wheels go on as they are
                var list = new List<Behaviour>(); foreach (var b in p.GetComponentsInChildren<MonoBehaviour>(true)) if (b != null && b.enabled && Stops(b) && b.GetComponentInParent<Part>() == p) { b.enabled = false; list.Add(b); }
                l.off[p] = list; if (SolidWork.CanRest(p)) SolidWork.Sleep(p);
            }
        }

        static void Read(Light l)
        {
            var v = l.v; l.parts = v.parts.Count; l.root = v.rootPart; l.wings.Clear(); l.engines.Clear(); var T = l.root.transform; var back = Quaternion.Inverse(T.rotation); var R = v.ReferenceTransform; Vector3 com = v.CurrentCoM;
            foreach (var p in v.parts)
            {
                if (SolidCraft.Carrier(p) != l.root) continue;
                foreach (PartModule m in p.Modules)
                {
                    if (m is ModuleEngines e) { l.engines.Add(e); continue; }
                    if (!(m is ModuleLiftingSurface s) || p.ShieldedFromAirstream) continue; var b = baseOf(s); if (b == null) continue;
                    var up = (s.transformDir == ModuleLiftingSurface.TransformDir.Z ? b.forward : s.transformDir == ModuleLiftingSurface.TransformDir.Y ? b.up : b.right) * s.transformSign;
                    var w = new Wing { m = s, c = s as ModuleControlSurface, at = T.InverseTransformPoint(b.position), lift = back * up, axis = back * (b.rotation * Vector3.right), pushLift = T.InverseTransformPoint(p.partTransform.TransformPoint(p.CoLOffset)), pushDrag = T.InverseTransformPoint(p.partTransform.TransformPoint(p.CoPOffset)), coeff = s.deflectionLiftCoeff, omni = s.omnidirectional, square = s.perpendicularOnly, drag = s.useInternalDragModel, cl = s.liftCurve, clm = s.liftMachCurve, cd = s.dragCurve, cdm = s.dragMachCurve };
                    if (w.c != null)
                    {
                        // the stick's share in this flap, as KSP works it out each step; it depends only on where the flap sits
                        var c = w.c; var axis = b.rotation * Vector3.right; Vector3 q = b.InverseTransformPoint(com), flat = new(q.x, 0, q.z); float side = q.y < 0 ? -1 : 1, all = c.ctrlSurfaceRange * c.authorityLimiter * .01f, f = facing(c);
                        w.area = c.ctrlSurfaceArea; w.dir = f; w.speed = c.actuatorSpeed; w.smooth = c.useExponentialSpeed; w.max = 1.5f * Mathf.Abs(c.ctrlSurfaceRange);
                        w.pitch = c.ignorePitch ? 0 : side * Vector3.Dot(R.rotation * Vector3.right, axis); w.yaw = c.ignoreYaw ? 0 : side * Vector3.Dot(R.rotation * Vector3.forward, axis);
                        w.roll = c.ignoreRoll ? 0 : -flat.x * (1f - (Mathf.Abs(Vector3.Dot(flat.normalized, Quaternion.Inverse(b.rotation) * R.up)) * .5f + .5f)) * Mathf.Sign(Vector3.Dot(b.up, R.up)) * Mathf.Sign(c.ctrlSurfaceRange);
                        w.rest = 0; if (c.deploy) { float n = c.deployInvert ? -1 : 1; n *= c.usesMirrorDeploy ? (c.partDeployInvert ? -1 : 1) * (c.mirrorDeploy ? -1 : 1) : Mathf.Sign((Quaternion.Inverse(R.rotation) * (b.position - com)).x); w.rest = -n * c.deployAngle; }
                        w.range = all;
                    }
                    l.wings.Add(w);
                }
            }
        }

        /// <summary>Lift and drag of all wings in the craft's own frame, about its balance point.</summary>
        static void Air(Light l, Rigidbody rb, bool move, out Vector3 force, out Vector3 torque)
        {
            force = torque = Vector3.zero; var v = l.v; var back = Quaternion.Inverse(rb.rotation); Vector3 vel = back * (rb.velocity + Krakensbane.GetFrameVelocityV3f()), spin = back * rb.angularVelocity, com = rb.centerOfMass; float rho = (float)v.atmDensity, mach = (float)v.mach; if (rho <= 0) return; var s = v.ctrlState; float dt = Time.fixedDeltaTime;
            float Q = .5f * rho * vel.sqrMagnitude, KL = Q * PhysicsGlobals.LiftMultiplier, KD = Q * PhysicsGlobals.LiftDragMultiplier;
            for (int i = 0; i < l.wings.Count; i++)
            {
                var w = l.wings[i]; var dir = (vel + Vector3.Cross(spin, w.at - com)).normalized; w.ml = w.clm.Evaluate(mach) * w.coeff * KL; if (w.drag) w.md = w.cdm.Evaluate(mach) * w.coeff * KD;
                Vector3 up = Vector3.zero, slow = Vector3.zero; One(w, w.lift, dir, 1f - w.area, ref up, ref slow);
                if (w.c != null)
                {
                    float bend = bent(w.c); if (move) { float want = w.range * w.dir * Mathf.Clamp(s.pitch * w.pitch + s.yaw * w.yaw + s.roll * w.roll, -1f, 1f) + w.rest; want = Mathf.Clamp(want, -w.max, w.max) * w.dir; bend = w.smooth ? Mathf.Lerp(bend, want, w.speed * dt) : Mathf.MoveTowards(bend, want, w.speed * dt); bent(w.c) = bend; }
                    One(w, Quaternion.AngleAxis(bend, w.axis) * w.lift, dir, w.area, ref up, ref slow, true);
                }
                force += up + slow; torque += Vector3.Cross(w.pushLift - com, up) + Vector3.Cross(w.pushDrag - com, slow);
            }
        }
        static void One(Wing w, Vector3 lift, Vector3 dir, float share, ref Vector3 up, ref Vector3 slow, bool flap = false)
        {
            if (share <= 0) return; float dot = Vector3.Dot(dir, lift), abs = flap || w.omni ? Mathf.Abs(dot) : Mathf.Clamp01(dot); var f = -lift * (Mathf.Sign(dot) * w.cl.Evaluate(abs) * w.ml); if (w.square) f = Vector3.ProjectOnPlane(f, -dir);
            up += f * share; if (w.drag) slow -= dir * (w.cd.Evaluate(abs) * w.md * share);
        }

        /// <summary>The whole craft for one step: true if KSP's own code is not needed this time.</summary>
        static bool Step(Vessel v)
        {
            if (!lights.TryGetValue(v, out var l)) return false; var root = l.root; if (root == null || root.rb == null || root != v.rootPart || v.packed) return false; int step = SolidWork.Tick + l.turn; var rb = root.rb;
            Air(l, rb, true, out var f, out var t); rb.AddForce(rb.rotation * f); rb.AddTorque(rb.rotation * t);
            bool run = step % EngineEvery == 0; for (int i = 0; i < l.engines.Count; i++) { var e = l.engines[i]; if (e == null || e.vessel != v) continue; if (run && (e.EngineIgnited || step % (EngineEvery * 4) == 0)) { Working = true; try { e.FixedUpdate(); } finally { Working = false; } } else CrowdTurns.Coast(e); }
            if (step % FullEvery == 0 || !SolidAir.Ready(root)) return false;       // KSP's own step: weights, heat, and the bodies' drag measured afresh
            Vector3 g = v.precalc.integrationAccel; foreach (var p in v.parts) { var b = p.rb; if (b is null || b == null) continue; b.AddForce(g, ForceMode.Acceleration); if (p.servoRb != null) p.servoRb.AddForce(g, ForceMode.Acceleration); if (p.force != Vector3d.zero) b.AddForce(p.force); if (p.torque != Vector3d.zero) b.AddTorque(p.torque); for (int k = p.forces.Count - 1; k >= 0; k--) b.AddForceAtPosition(p.forces[k].force, p.forces[k].pos); p.forces.Clear(); p.force.Zero(); p.torque.Zero(); }
            SolidAir.Push(root, rb); v.speed = v.velocityD.magnitude; v.indicatedAirSpeed = v.speed * v.staticPressurekPa * 0.009869232667160128; return true;
        }
        [HarmonyPatch(typeof(FlightIntegrator), "FixedUpdate")]
        static class Patch_Step { static readonly AccessTools.FieldRef<FlightIntegrator, Vessel> of = AccessTools.FieldRefAccess<FlightIntegrator, Vessel>("vessel"); static bool Prefix(FlightIntegrator __instance) => lights.Count == 0 || !Step(of(__instance)); }

        /// <summary>Anything that hurts a part wants the real one.</summary>
        [HarmonyPatch(typeof(HitpointTracker), nameof(HitpointTracker.AddDamage))]
        static class Patch_Hurt { static void Prefix(HitpointTracker __instance) { if (lights.Count > 0 && __instance.part != null) Wake(__instance.part.vessel, 6f); } }

        /// <summary>For tests: this loop against the sum of KSP's own modules on a craft still flying by its parts.</summary>
        public static string Compare(Vessel v)
        {
            var l = new Light { v = v, root = v.rootPart }; Read(l); var rb = v.rootPart.rb; Air(l, rb, false, out var f, out var t); Vector3 F = Vector3.zero, M = Vector3.zero;
            foreach (var w in l.wings) { var p = w.m.part; Vector3 a = w.m.liftForce, d = w.m.useInternalDragModel ? w.m.dragForce : Vector3.zero; F += a + d; M += Vector3.Cross(p.partTransform.TransformPoint(p.CoLOffset) - rb.worldCenterOfMass, a) + Vector3.Cross(p.partTransform.TransformPoint(p.CoPOffset) - rb.worldCenterOfMass, d); }
            var b = Quaternion.Inverse(rb.rotation); F = b * F; M = b * M; float worst = 0; foreach (var w in l.wings) if (w.c != null) { var s = v.ctrlState; float want = Mathf.Clamp(w.range * w.dir * Mathf.Clamp(s.pitch * w.pitch + s.yaw * w.yaw + s.roll * w.roll, -1f, 1f) + w.rest, -w.max, w.max) * w.dir; worst = Mathf.Max(worst, Mathf.Abs(want - goal(w.c))); }
            return $"{l.wings.Count} wings: force KSP {F:F2} mine {f:F2} off {(F - f).magnitude / Mathf.Max(.01f, F.magnitude) * 100:0.0}%, torque KSP {M:F2} mine {t:F2} off {(M - t).magnitude / Mathf.Max(1f, M.magnitude) * 100:0.0}%, flap goal off {worst:0.00} deg";
        }
        static readonly AccessTools.FieldRef<ModuleControlSurface, float> goal = AccessTools.FieldRefAccess<ModuleControlSurface, float>("action");
        public static string Tell() => $"{lights.Count} light craft, {lights.Values.Sum(l => l.off.Values.Sum(o => o.Count))} scripts switched off, {SolidWork.Asleep} parts asleep";
    }
}
