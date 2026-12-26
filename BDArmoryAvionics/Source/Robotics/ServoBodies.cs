using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Infernal Robotics joints on one-piece craft: everything rigid on each side of a servo is one body, the servo is the only
    /// moving joint. Works from outside, on Infernal Robotics Next (by meirumeiru, GPL 3) as released; nothing here if it isn't installed.
    /// </summary>
    public static class ServoBodies
    {
        static readonly Type servo = AccessTools.TypeByName("InfernalRobotics_v3.Module.ModuleIRServo_v3");
        static FieldInfo F(string n) => AccessTools.Field(servo, n);
        static readonly FieldInfo joint = servo == null ? null : F("Joint"), limit = servo == null ? null : F("LimitJoint"), stability = servo == null ? null : F("StabilityJoint"), ease = servo == null ? null : F("easeJoint"),
            anchor = servo == null ? null : F("fixedMeshAnchor"), mesh = servo == null ? null : F("fixedMeshTransform"), meshHome = servo == null ? null : F("fixedMeshTransformParent"), swap = servo == null ? null : F("swap"), fixedNodes = servo == null ? null : F("fixedMeshNode");
        static readonly MethodInfo init = servo == null ? null : AccessTools.Method(servo, "Initialize1"), drive = servo == null ? null : AccessTools.Method(servo, "Initialize2");
        public static readonly bool Ready = servo != null && new object[] { joint, limit, stability, ease, anchor, mesh, meshHome, swap, fixedNodes, init, drive }.All(o => o != null);

        public static PartModule Find(Part p) { if (Ready && p != null) foreach (PartModule m in p.Modules) if (servo.IsInstanceOfType(m)) return m; return null; }

        /// <summary>A part on a servo's fixed end: Infernal Robotics ties it to the part below the servo, not to the servo.</summary>
        static bool OnFixedEnd(Part c, PartModule s)
        {
            var n = s.part.FindAttachNodeByPart(c); if (n == null) return false;
            return ((string)fixedNodes.GetValue(s)).Split('|').Contains(n.id) != (bool)swap.GetValue(s);
        }

        [HarmonyPatch(typeof(SolidCraft), "Joins")]
        static class Patch_Joins
        {
            static bool Prepare() => Ready;
            static void Postfix(Part p, ref bool __result)
            {
                if (!__result) return;
                if (Find(p) != null || Find(p.parent) is PartModule s && OnFixedEnd(p, s)) { __result = false; return; }
                foreach (var c in p.children) if (Find(c) is PartModule t && c.children.Any(g => OnFixedEnd(g, t))) { __result = false; return; }
            }
        }

        /// <summary>One-piece physics was for planes only; anything with a robotic joint gains from it too.</summary>
        [HarmonyPatch(typeof(SolidCraft), "Fits")]
        static class Patch_Fits
        {
            static bool Prepare() => Ready;
            static void Postfix(Vessel v, ref bool __result)
            {
                if (__result || v.isEVA || v.parts.Count < 5 || !v.parts.Any(p => Find(p) != null)) return;
                foreach (var p in v.parts) foreach (PartModule m in p.Modules) if (m is ModuleELEShipHull || m is ModuleELETracks || m is ModuleELEGunship || m is ModuleELEHitch) return;
                __result = true;
            }
        }

        /// <summary>The part below a servo changed bodies: drop the servo's helper joints to the old one, then let it set up on the new one.</summary>
        [HarmonyPatch(typeof(SolidCraft), "Rejoin")]
        static class Patch_Rejoin
        {
            static bool Prepare() => Ready;
            static void Kill(object o) { if (o is UnityEngine.Object u && u != null) UnityEngine.Object.DestroyImmediate(u); }
            static void Prefix(Part p)
            {
                var s = Find(p); if (s == null) return; Kill(limit.GetValue(s)); Kill(ease.GetValue(s)); foreach (var j in (ConfigurableJoint[])stability.GetValue(s)) Kill(j);
                if (anchor.GetValue(s) is GameObject a && a != null) foreach (var j in a.GetComponents<Joint>()) Kill(j);
            }
            static void Postfix(Part p)
            {
                var s = Find(p); if (s == null || p.attachJoint == null || p.attachJoint.Joint == null) return;
                joint.SetValue(s, p.attachJoint.Joint);      // not empty: an empty one means "first start" and would turn the meshes once more
                init.Invoke(s, null); fresh = true;
            }
        }

        /// <summary>The servo's fixed half hangs on a tiny extra body of its own. It can simply sit on the part below: one body less per servo.</summary>
        [HarmonyPatch]
        static class Patch_Meshes
        {
            static bool Prepare() => Ready;
            static MethodBase TargetMethod() => AccessTools.Method(servo, "InitializeMeshes");
            static void Prefix(PartModule __instance, out GameObject __state) => __state = anchor.GetValue(__instance) as GameObject;
            static void Postfix(PartModule __instance, GameObject __state)
            {
                if (!HighLogic.LoadedSceneIsFlight) return; var p = __instance.part; var a = anchor.GetValue(__instance) as GameObject; var j = joint.GetValue(__instance) as ConfigurableJoint;
                if (__state != null && __state != a && __state.transform.childCount == 0) UnityEngine.Object.Destroy(__state);
                if (a == null || j == null || p.parent == null || j.gameObject != p.gameObject) return;
                foreach (var k in a.GetComponents<Joint>()) UnityEngine.Object.DestroyImmediate(k); var rb = a.GetComponent<Rigidbody>(); if (rb != null) UnityEngine.Object.DestroyImmediate(rb);
                a.transform.SetParent(p.parent.partTransform, true);
            }
        }

        /// <summary>Wakes parked craft whose servos are told to move, keeps a servo's fixed half from rubbing on its own craft, and gives it back to the servo when the part below dies.</summary>
        [KSPAddon(KSPAddon.Startup.Flight, false)]
        public class Keeper : MonoBehaviour
        {
            static readonly MethodInfo moving = servo == null ? null : AccessTools.PropertyGetter(servo, "IsMoving");
            readonly List<PartModule> servos = new(); float next;
            void Awake() { if (Ready) GameEvents.onPartWillDie.Add(Dying); }
            void OnDestroy() { if (Ready) GameEvents.onPartWillDie.Remove(Dying); }
            void Dying(Part p) { if (p == null) return; foreach (var c in p.children) if (Find(c) is PartModule s && mesh.GetValue(s) is Transform t && t != null && meshHome.GetValue(s) is Transform h && h != null) t.SetParent(h, true); }

            void FixedUpdate()
            {
                if (!Ready || !FlightGlobals.ready) return;
                if (Time.time > next || fresh) { next = Time.time + 2; fresh = false; servos.Clear(); foreach (var v in FlightGlobals.VesselsLoaded) if (!v.packed) foreach (var p in v.parts) if (Find(p) is PartModule s) { servos.Add(s); Clear(s); Free(s); } }
                foreach (var s in servos)
                {
                    if (s == null || s.part == null || s.part.rb == null || moving == null || !(bool)moving.Invoke(s, null)) continue;      // its steps are too small to wake a body that has gone to sleep
                    s.part.rb.WakeUp(); if (joint.GetValue(s) is ConfigurableJoint j && j != null && j.connectedBody != null) j.connectedBody.WakeUp();
                }
            }

            /// <summary>KSP's own joint reset, which merging and splitting end with, locks a servo's joint like any other. Set its motor and limits up again.</summary>
            static void Free(PartModule s)
            {
                if (!(joint.GetValue(s) is ConfigurableJoint j) || j == null || s.part.attachJoint == null || s.part.attachJoint.Joint != j) return;
                if ((IRServo.Rotational(s) ? j.angularXMotion : j.xMotion) == ConfigurableJointMotion.Locked) drive.Invoke(s, null);
            }

            /// <summary>A collider that changes bodies forgets what it was told to ignore.</summary>
            static void Clear(PartModule s)
            {
                if (!(mesh.GetValue(s) is Transform m) || m == null) return; var own = m.GetComponentsInChildren<Collider>(); if (own.Length == 0) return;
                foreach (var p in s.vessel.parts) foreach (var c in p.GetComponentsInChildren<Collider>()) foreach (var o in own) if (c != o && c.enabled && o.enabled && !c.isTrigger && !Physics.GetIgnoreCollision(c, o)) Physics.IgnoreCollision(c, o, true);
            }
        }
        static bool fresh;
        [HarmonyPatch] static class Patch_Whole
        {
            static bool Prepare() => Ready;
            static IEnumerable<MethodBase> TargetMethods() { yield return AccessTools.Method(typeof(SolidCraft), "Merge"); yield return AccessTools.Method(typeof(SolidCraft), "Split"); }
            static void Postfix() => fresh = true;
        }
    }
}
