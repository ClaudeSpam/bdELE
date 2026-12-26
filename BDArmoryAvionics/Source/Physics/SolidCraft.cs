using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Expansions.Serenity;
using HarmonyLib;
using UnityEngine;

using BDArmory.WeaponMounts;
using BDArmory.Weapons;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    /// <summary>
    /// A plane's structure as one physics body instead of one per part. Every part keeps its own health, drag, lift and modules; only
    /// the bodies and the joints between them go. Uses KSP's own "physicsless" parts and adds what those lack: true balance and
    /// inertia, crashes that hit the part that touched, parts that live on when what they ride on is destroyed.
    /// Wheels, missiles, robotics, docking ports and anything else that moves or detaches keeps its own body.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class SolidCraft : MonoBehaviour
    {
        class Member { public Vector3 com, unit; public Quaternion axes; }      // own balance point; inertia per ton along its own axes
        static readonly Dictionary<Part, Member> merged = new();                 // parts without a body of their own, by our doing
        static readonly Dictionary<Part, Member> bodies = new();                 // the parts that carry them
        static readonly HashSet<Vessel> done = new(), dirty = new(); static readonly Dictionary<Vessel, float> seen = new();
        float next, balance;

        void Awake()
        {
            merged.Clear(); bodies.Clear(); done.Clear(); dirty.Clear(); seen.Clear(); SolidWork.Clear(); SolidAir.Clear();
            GameEvents.onPartWillDie.Add(WillDie); GameEvents.onVesselWasModified.Add(Changed); GameEvents.onVesselDestroy.Add(Gone); GameEvents.onVesselChange.Add(Flown);
        }
        void OnDestroy() { GameEvents.onPartWillDie.Remove(WillDie); GameEvents.onVesselWasModified.Remove(Changed); GameEvents.onVesselDestroy.Remove(Gone); GameEvents.onVesselChange.Remove(Flown); merged.Clear(); bodies.Clear(); done.Clear(); dirty.Clear(); seen.Clear(); SolidWork.Clear(); SolidAir.Clear(); }
        void Changed(Vessel v) { if (v != null && merged.Count > 0) dirty.Add(v); }
        void Gone(Vessel v) { done.Remove(v); dirty.Remove(v); seen.Remove(v); SolidWork.Forget(v); }

        /// <summary>KSP takes bodiless children down with their parent; ours are real parts and must fall free instead.</summary>
        void WillDie(Part p) { if (p == null || p.vessel == null || merged.Count == 0) return; foreach (var c in p.children.ToArray()) if (c != null && merged.ContainsKey(c) && c.State != PartStates.DEAD) c.PromoteToPhysicalPart(); }

        public static bool IsBody(Part p) => bodies.ContainsKey(p);
        public static bool IsMerged(Part p) => merged.ContainsKey(p);
        public static bool IsSolid(Vessel v) => v.rootPart != null && bodies.ContainsKey(v.rootPart) && done.Contains(v);
        /// <summary>The part whose body this one rides on.</summary>
        public static Part Carrier(Part p) { while (p.rb == null && p.parent != null) p = p.parent; return p; }
        static bool Fits(Vessel v) => v.parts.Count >= 6 && !v.isEVA && v.parts.Count(p => p.FindModuleImplementing<ModuleLiftingSurface>() != null) >= 2 && !v.parts.Any(p => p.Modules.Cast<PartModule>().Any(m => m is ModuleELEShipHull || m is ModuleELETracks || m is ModuleELEGunship || m is ModuleELEHitch));
        static bool Joins(Part p, HashSet<Part> strutted)
        {
            if (p.parent == null || p.physicalSignificance != Part.PhysicalSignificance.FULL || p.rb == null || p.servoRb != null || p.State == PartStates.DEAD || p is CompoundPart || strutted.Contains(p)) return false;
            foreach (PartModule m in p.Modules)
                if (m is MissileBase && !Parked(p, m) || m is ModuleWheelBase || m is BaseServo || m is KerbalEVA || m is ModuleDockingNode || m is ModuleParachute || m is ModuleDecouplerBase || m is LaunchClamp || m is ModuleGrappleNode || m.moduleName.StartsWith("ModuleELE")) return false;
            return true;
        }
        /// <summary>A plain missile hanging on a fixed mount rides along; KSP gives it its body back the moment it is let go.</summary>
        static bool Parked(Part p, PartModule m)
        {
            if (!(m is MissileLauncher l) || l.HasFired || l.launched || p.children.Count > 0) return false;
            for (var q = p.parent; q != null; q = q.parent) foreach (PartModule t in q.Modules) if (t is MissileTurret || t is BDRotaryRail || t is BDDeployableRail || t is ModuleTurret) return false;
            return true;
        }
        static bool Wet(Vessel v) => v.Splashed || v.mainBody.ocean && v.altitude < 8 && v.terrainAltitude < 0;

        void FixedUpdate() { if (FlightGlobals.ready && !FlightDriver.Pause) SolidWork.Step(); }
        void Flown(Vessel v) => SolidWork.WakeAll(v);
        float bed;

        void Update()
        {
            if (FlightGlobals.ready && !FlightDriver.Pause) { SolidWork.Frame(); if (Time.time > bed) { bed = Time.time + .5f; SolidWork.Beds(); } }
            if (Time.time < next || !FlightGlobals.ready) return; next = Time.time + .2f;
            foreach (var v in FlightGlobals.VesselsLoaded.ToArray())
            {
                if (v == null || v.packed || v.rootPart == null || v.rootPart.rb == null) { if (v != null) seen.Remove(v); continue; }
                bool on = AvionicsSettings.SolidPlanes && !Wet(v);
                if (done.Contains(v)) { if (!on && (!AvionicsSettings.SolidPlanes || Wet(v))) { Split(v); done.Remove(v); seen[v] = Time.time + 5; } continue; }
                if (!on) { if (v.parts.Any(merged.ContainsKey)) Split(v); continue; }
                if (!seen.TryGetValue(v, out float t)) { seen[v] = Time.time; continue; }
                if (Time.time - t < 1f || v.altitude < 30 && v.mainBody.ocean && v.terrainAltitude < 0) continue;
                done.Add(v); try { if (Fits(v)) Merge(v); } catch (System.Exception e) { Debug.LogWarning("[BDArmoryAvionics]: merging " + v.vesselName + ": " + e); }
            }
            if (Time.time > balance)
            {
                balance = Time.time + 5f; CrowdTurns.Prune(); foreach (var d in merged.Keys.Concat(bodies.Keys).Where(q => q == null).ToArray()) { merged.Remove(d); bodies.Remove(d); SolidWork.Remove(d); SolidAir.Remove(d); }
            }
            foreach (var v in dirty) Level(v); dirty.Clear();
            // fuel burns slowly: one craft a turn
            if (bodies.Count > 0 && FlightGlobals.VesselsLoaded.Count > 0 && (SolidWork.Craft < 40 || Time.frameCount % 4 == 0)) Level(FlightGlobals.VesselsLoaded[++turn % FlightGlobals.VesselsLoaded.Count]);
        }

        int turn;
        static void Level(Vessel v)
        {
            if (v == null || !v.loaded || v.packed || !done.Contains(v)) return;
            foreach (var p in v.parts) if (p.rb != null) { bool b = bodies.ContainsKey(p); if (!b) foreach (var c in p.children) if (merged.ContainsKey(c)) { b = true; break; } if (b) Balance(p); }
        }

        static Member Own(Part p) { var i = p.rb.inertiaTensor / Mathf.Max(.0001f, p.rb.mass); return new Member { com = p.CoMOffset, unit = i, axes = p.rb.inertiaTensorRotation }; }

        static void Merge(Vessel v)
        { CollisionPairs.Stale(v);
            var sw = System.Diagnostics.Stopwatch.StartNew(); var strutted = new HashSet<Part>();
            foreach (var c in v.parts.OfType<CompoundPart>()) { if (c.target != null) strutted.Add(c.target); if (c.parent != null) strutted.Add(c.parent); }
            var join = v.parts.Where(p => Joins(p, strutted)).ToList(); if (join.Count < 3) return;
            int before = v.parts.Count(p => p.rb != null); var root = v.rootPart.rb;
            foreach (var p in v.parts) if (p.rb != null && !join.Contains(p) && !bodies.ContainsKey(p)) bodies[p] = Own(p);
            foreach (var p in join) { merged[p] = Own(p); bodies.Remove(p); }
            foreach (var p in join)
            {
                var rb = p.rb; p.DemoteToPhysicslessPart();
                // now, not at the end of the frame: a joint to a body that vanishes pins the craft to the world
                foreach (var j in p.GetComponents<Joint>()) DestroyImmediate(j);
                if (p.collisionEnhancer != null) DestroyImmediate(p.collisionEnhancer); if (p.partBuoyancy != null) DestroyImmediate(p.partBuoyancy);
                if (rb != null) DestroyImmediate(rb); p.rb = null; SolidWork.Add(p);
            }
            foreach (var p in v.parts) if (p.rb != null && p.parent != null && p.parent.rb == null) Rejoin(p);      // also through parts KSP never gave a body, such as weapon rails
            foreach (var p in v.parts) if (p.rb != null && p.children.Any(merged.ContainsKey)) Balance(p); else if (p.rb != null && !p.children.Any(merged.ContainsKey)) bodies.Remove(p);
            foreach (var p in v.parts) if (p.rb != null) { p.SetCollisionIgnores(); p.ResetJoints(); }
            Debug.Log($"[BDArmoryAvionics]: {v.vesselName}: {v.parts.Count} parts now move as {v.parts.Count(p => p.rb != null)} bodies, was {before}, {SolidWork.Tell(v)} ({sw.Elapsed.TotalMilliseconds:F0} ms)");
        }

        /// <summary>What hangs on this part, directly or on bodiless parts, hangs on its new body now. KSP only looks at direct children.</summary>
        static void Carried(Part p) { foreach (var c in p.children) if (c != null) { if (c.rb != null) Rejoin(c); else Carried(c); } }

        static void Rejoin(Part p)
        {
            if (p.attachJoint != null) { foreach (var j in p.attachJoint.joints.ToArray()) if (j != null) DestroyImmediate(j); p.attachJoint.DestroyJoint(); }
            p.attachJoint = PartJoint.Create(p, p.parent, p.FindPartThroughNodes(p.parent), p.parent.FindPartThroughNodes(p), p.attachMode);
            if (p.attachJoint != null) p.attachJoint.SetUnbreakable(false, p.rigidAttachment);
        }

        /// <summary>Back to one body per part: KSP's water code floats a part only by its own body.</summary>
        static void Split(Vessel v)
        { CollisionPairs.Stale(v);
            var list = v.parts.Where(merged.ContainsKey).ToList(); if (list.Count == 0) return;
            foreach (var p in list) p.PromoteToPhysicalPart(); SolidWork.Forget(v);
            foreach (var p in v.parts) if (p.rb != null && p.parent != null && (list.Contains(p) || list.Contains(Carrier(p.parent)))) Rejoin(p);
            foreach (var p in v.parts) if (p.rb != null) { Balance(p); p.SetCollisionIgnores(); }
            Debug.Log($"[BDArmoryAvionics]: {v.vesselName}: split back into {v.parts.Count(p => p.rb != null)} bodies");
        }

        // ---- balance ----
        static readonly List<Part> riders = new();
        // KSP writes this back into the body every step (per ton, never less than one ton)
        static readonly AccessTools.FieldRef<Part, Vector3> unitInertia = AccessTools.FieldRefAccess<Part, Vector3>("inertiaTensor");
        static void SetInertia(Part p, Vector3 t, Quaternion axes) { unitInertia(p) = t / Mathf.Max(1f, p.rb.mass); p.rb.inertiaTensor = t; p.rb.inertiaTensorRotation = axes; }
        /// <summary>Where a rider's weight sits. Parts KSP itself leaves without a body count at their parent, as they did before merging.</summary>
        static Vector3 Seat(Part p, Part b, Member own) { while (p != b && !merged.ContainsKey(p)) p = p.parent; return p.transform.TransformPoint(p == b ? own.com : merged[p].com); }
        static void Riders(Part p) { foreach (var c in p.children) if (c != null && c.rb == null && c.physicalSignificance == Part.PhysicalSignificance.NONE) { riders.Add(c); Riders(c); } }

        /// <summary>Weight, balance point and inertia of a body with everything that rides on it.</summary>
        static void Balance(Part b)
        {
            if (b == null || b.rb == null) return; if (!bodies.TryGetValue(b, out var own)) bodies[b] = own = Own(b);
            riders.Clear(); Riders(b); var T = b.transform; var back = Quaternion.Inverse(T.rotation);
            if (riders.Count == 0) { b.CoMOffset = own.com; b.rb.centerOfMass = own.com; SetInertia(b, Safe(own.unit * b.rb.mass), own.axes); bodies.Remove(b); return; }
            float mb = b.mass + b.GetResourceMass(), M = mb; Vector3 sum = own.com * mb;
            foreach (var p in riders) { float m = p.mass + p.GetResourceMass(); M += m; sum += T.InverseTransformPoint(Seat(p, b, own)) * m; }
            if (M < 1e-5f) return; Vector3 com = sum / M; var I = new double[3, 3]; Add(I, mb, own.com - com, own.unit, own.axes);
            foreach (var p in riders)
            {
                float m = p.mass + p.GetResourceMass(); bool k = merged.TryGetValue(p, out var q); var at = T.InverseTransformPoint(Seat(p, b, own)) - com;
                Add(I, m, at, k ? q.unit : Vector3.zero, k ? back * p.transform.rotation * q.axes : Quaternion.identity);
            }
            Diagonal(I, out var tensor, out var axes);
            Vector3 v = b.rb.GetPointVelocity(T.TransformPoint(com)); b.CoMOffset = com; b.rb.mass = Mathf.Max(b.partInfo != null ? b.partInfo.MinimumRBMass : .001f, M);
            b.rb.centerOfMass = com; SetInertia(b, Safe(tensor), axes); b.rb.velocity = v;
        }
        static Vector3 Safe(Vector3 i) { float lo = Mathf.Max(1e-4f, Mathf.Max(i.x, Mathf.Max(i.y, i.z)) * .02f); return new Vector3(Mathf.Max(lo, i.x), Mathf.Max(lo, i.y), Mathf.Max(lo, i.z)); }

        static void Add(double[,] I, float m, Vector3 r, Vector3 unit, Quaternion axes)
        {
            var a = new[] { axes * Vector3.right, axes * Vector3.up, axes * Vector3.forward }; double rr = r.sqrMagnitude;
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) { double s = 0; for (int k = 0; k < 3; k++) s += unit[k] * (double)a[k][i] * a[k][j]; I[i, j] += m * (s + (i == j ? rr : 0) - (double)r[i] * r[j]); }
        }

        /// <summary>Principal axes of a symmetric tensor (Jacobi rotations).</summary>
        static void Diagonal(double[,] A, out Vector3 d, out Quaternion q)
        {
            var V = new double[3, 3]; for (int i = 0; i < 3; i++) V[i, i] = 1;
            for (int n = 0; n < 24; n++)
            {
                int p = 0, r = 1; if (System.Math.Abs(A[0, 2]) > System.Math.Abs(A[p, r])) { p = 0; r = 2; } if (System.Math.Abs(A[1, 2]) > System.Math.Abs(A[p, r])) { p = 1; r = 2; }
                if (System.Math.Abs(A[p, r]) < 1e-9) break; double th = (A[r, r] - A[p, p]) / (2 * A[p, r]), t = (th >= 0 ? 1 : -1) / (System.Math.Abs(th) + System.Math.Sqrt(th * th + 1)), c = 1 / System.Math.Sqrt(t * t + 1), s = t * c;
                for (int k = 0; k < 3; k++) { double x = A[k, p], y = A[k, r]; A[k, p] = c * x - s * y; A[k, r] = s * x + c * y; }
                for (int k = 0; k < 3; k++) { double x = A[p, k], y = A[r, k]; A[p, k] = c * x - s * y; A[r, k] = s * x + c * y; }
                for (int k = 0; k < 3; k++) { double x = V[k, p], y = V[k, r]; V[k, p] = c * x - s * y; V[k, r] = s * x + c * y; }
            }
            d = new Vector3((float)A[0, 0], (float)A[1, 1], (float)A[2, 2]); Vector3 y1 = new((float)V[0, 1], (float)V[1, 1], (float)V[2, 1]), x1 = new((float)V[0, 0], (float)V[1, 0], (float)V[2, 0]); q = Quaternion.LookRotation(Vector3.Cross(x1, y1), y1);
        }

        // ---- what KSP and BDArmory assume about bodies ----
        [HarmonyPatch(typeof(Part), nameof(Part.PromoteToPhysicalPart))]
        static class Patch_Promote
        {
            static void Prefix(Part __instance, out (Vector3 v, Vector3 w, bool own) __state)
            { __state = default; if (!merged.ContainsKey(__instance)) return; var rb = __instance.Rigidbody; if (rb != null) __state = (rb.GetPointVelocity(__instance.transform.position), rb.angularVelocity, true); }
            static void Postfix(Part __instance, (Vector3 v, Vector3 w, bool own) __state)
            {
                if (!__state.own || __instance.rb == null || !merged.TryGetValue(__instance, out var m)) return; merged.Remove(__instance); SolidWork.Remove(__instance); bodies[__instance] = m;
                __instance.rb.mass = Mathf.Max(.001f, __instance.mass + __instance.GetResourceMass()); __instance.rb.centerOfMass = Vector3.zero; __instance.rb.velocity = __state.v; __instance.rb.angularVelocity = __state.w;
                Carried(__instance); Balance(__instance); if (__instance.vessel != null) dirty.Add(__instance.vessel);
            }
        }

        /// <summary>A crash belongs to the part that touched, not to the one that carries the body.</summary>
        [HarmonyPatch(typeof(Part), nameof(Part.OnCollisionEnter))]
        static class Patch_Hit
        {
            static bool Prefix(Part __instance, Collision c)
            {
                if (bodies.Count == 0 || !bodies.ContainsKey(__instance) || c.contactCount == 0) return true; var col = c.GetContact(0).thisCollider; if (col == null) return true;
                var p = col.GetComponentInParent<Part>(); if (p == null || p == __instance || !merged.ContainsKey(p)) return true; p.OnCollisionEnter(c); return false;
            }
        }
        [HarmonyPatch(typeof(Part), nameof(Part.OnCollisionExit))]
        static class Patch_Leave
        {
            static bool Prefix(Part __instance, Collision c)
            {
                if (bodies.Count == 0 || !bodies.ContainsKey(__instance) || c.collider == null || __instance.currentCollisions.ContainsKey(c.collider)) return true;
                foreach (var p in __instance.vessel.parts) if (p.rb == null && merged.ContainsKey(p) && p.currentCollisions.ContainsKey(c.collider)) { p.OnCollisionExit(c); return false; }
                return true;
            }
        }

        /// <summary>KSP measures the turning inertia from each body's origin; with one big body that is far from its balance point.</summary>
        [HarmonyPatch(typeof(VesselPrecalculate), nameof(VesselPrecalculate.CalculatePhysicsStats))]
        static class Patch_Inertia
        {
            static readonly AccessTools.FieldRef<VesselPrecalculate, Vessel> Of = AccessTools.FieldRefAccess<VesselPrecalculate, Vessel>("vessel");
            static void Postfix(VesselPrecalculate __instance)
            {
                var v = Of(__instance); if (bodies.Count == 0 || v == null || !v.loaded || v.packed || !done.Contains(v) || v.ReferenceTransform == null) return; var R = v.ReferenceTransform; Vector3 I = Vector3.zero, com = v.CoM; bool any = false;
                foreach (var p in v.parts)
                {
                    if (p.rb == null) continue; any |= bodies.ContainsKey(p); var r = R.InverseTransformDirection(p.rb.worldCenterOfMass - com); float m = p.rb.mass; I += new Vector3(r.y * r.y + r.z * r.z, r.x * r.x + r.z * r.z, r.x * r.x + r.y * r.y) * m;
                    var q = Quaternion.Inverse(R.rotation) * p.rb.rotation * p.rb.inertiaTensorRotation; var t = p.rb.inertiaTensor; Vector3 a = q * Vector3.right, b = q * Vector3.up, d = q * Vector3.forward; I += Vector3.Scale(a, a) * t.x + Vector3.Scale(b, b) * t.y + Vector3.Scale(d, d) * t.z;
                }
                if (!any) return; v.MOI = I; v.angularMomentum = Vector3.Scale(I, v.angularVelocity);
            }
        }

        /// <summary>BDArmory reads part.rb directly. For a part without a body that is nothing; the body it rides on is meant.</summary>
        [HarmonyPatch]
        static class Patch_WhoseBody
        {
            static readonly FieldInfo rb = AccessTools.Field(typeof(Part), nameof(Part.rb)); static readonly MethodInfo body = AccessTools.PropertyGetter(typeof(Part), nameof(Part.Rigidbody));
            static IEnumerable<MethodBase> TargetMethods()
            {
                var all = typeof(MissileBase).Assembly; int n = 0;
                foreach (var name in new[] { "CounterMeasure.CMDropper", "Weapons.ModuleWeapon", "Control.MissileFire", "WeaponMounts.MissileTurret", "WeaponMounts.BDRotaryRail", "FX.BDAGaplessParticleEmitter", "FX.DecalGaplessParticleEmitter", "Bullets.PooledBullet", "Bullets.PooledRocket", "FX.ExplosionFx", "FX.NukeFX", "Ammo.ModuleCASE" })
                {
                    var t = all.GetType("BDArmory." + name); if (t == null) { Debug.LogWarning("[BDArmoryAvionics]: no " + name); continue; }
                    foreach (var k in new[] { t }.Concat(t.GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public)))
                        foreach (var m in AccessTools.GetDeclaredMethods(k))
                        {
                            if (m.IsAbstract || m.ContainsGenericParameters || m.GetMethodBody() == null) continue; bool uses = false; try { uses = PatchProcessor.ReadMethodBody(m).Any(i => i.Key == OpCodes.Ldfld && Equals(i.Value, rb)); } catch { }
                            if (uses) { n++; yield return m; }
                        }
                }
                Debug.Log($"[BDArmoryAvionics]: {n} BDArmory methods now ask for the body a part rides on");
            }
            static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code) { foreach (var i in code) { if (i.opcode == OpCodes.Ldfld && Equals(i.operand, rb)) { i.opcode = OpCodes.Callvirt; i.operand = body; } yield return i; } }
        }
    }
}
