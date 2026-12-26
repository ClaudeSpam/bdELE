using HarmonyLib;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// The game keeps one wheel controller per part, so on an aircraft made as a single part all three wheels shared it and only the last one held anything up:
    /// the jet lay on its belly and the gear took no orders. Here every wheel of a part gets a controller of its own.
    /// </summary>
    [HarmonyPatch(typeof(KSPWheelController), nameof(KSPWheelController.Create))]
    static class ManyWheels
    {
        static readonly System.Reflection.FieldInfo body = AccessTools.Field(typeof(KSPWheelController), "cachedRigidbody");
        static bool Prefix(Rigidbody rb, GameObject host, GameObject wheelColliderHost, ref KSPWheelController __result)
        {
            var part = host.GetComponent<Part>(); var col = wheelColliderHost.transform; if (part == null || part.FindModulesImplementing<ModuleWheelBase>().Count < 2) return true;
            // Two reasons for a small branch per wheel: a controller takes every wheel below it as its own, and a wheel only feels the ground if its upright runs along the body's own up axis,
            // which on an aircraft made as one part it never does. So the branch is a little hub with a body of its own, fixed to the airframe.
            var name = "ELEWheel " + wheelColliderHost.name; var seat = col.parent != null && col.parent.name == name ? col.parent : null;
            if (seat == null) { seat = new GameObject(name).transform; seat.SetParent(host.transform, false); seat.gameObject.layer = host.layer; seat.position = col.position; seat.rotation = col.rotation; col.SetParent(seat, true); }
            var hub = seat.GetComponent<WheelHub>(); if (hub == null) hub = seat.gameObject.AddComponent<WheelHub>(); hub.Fix(rb); rb = hub.Body;
            var w = seat.GetComponent<KSPWheelController>(); if (w == null) w = seat.gameObject.AddComponent<KSPWheelController>();
            body.SetValue(w, rb);
            var v = wheelColliderHost.GetComponent<VehiclePhysics.VPWheelCollider>(); if (v == null) v = wheelColliderHost.AddComponent<VehiclePhysics.VPWheelCollider>();
            w.wheelCollider = v; w.wcTransform = col; w.maxRpm = float.MaxValue;
            w.maxBrakeTorque = w.maxDriveTorque = w.maxSteerAngle = w.steeringResponse = w.driveResponse = w.brakeResponse = 0; __result = w; return false;
        }
    }

    /// <summary>The little body one wheel of a one-piece aircraft sits on. It stays exactly where it was built, whatever the game does to the airframe's position or speed.</summary>
    [DefaultExecutionOrder(-50)]
    public class WheelHub : MonoBehaviour
    {
        Rigidbody frame; FixedJoint joint; KSPWheelController wheel; Vector3 at; Quaternion turn; public Rigidbody Body { get; private set; }
        public void Fix(Rigidbody to)
        {
            if (Body != null && frame == to && joint != null) return;
            frame = to; at = transform.localPosition; turn = transform.localRotation; Body = GetComponent<Rigidbody>(); if (Body == null) Body = gameObject.AddComponent<Rigidbody>();
            Body.useGravity = false; Body.mass = .15f; Body.drag = Body.angularDrag = 0; Body.centerOfMass = Vector3.zero; Body.inertiaTensor = Vector3.one * .06f; Body.inertiaTensorRotation = Quaternion.identity; Body.maxAngularVelocity = to.maxAngularVelocity; Body.interpolation = to.interpolation; Body.isKinematic = to.isKinematic; Follow(); Join();
        }
        void Join() { if (joint != null) Destroy(joint); joint = gameObject.AddComponent<FixedJoint>(); joint.connectedBody = frame; joint.enableCollision = false; joint.breakForce = joint.breakTorque = float.PositiveInfinity; }
        void Follow() { transform.localPosition = at; transform.localRotation = turn; if (Body.isKinematic) return; Body.velocity = frame.GetPointVelocity(transform.position); Body.angularVelocity = frame.angularVelocity; }
        void FixedUpdate()
        {
            if (frame == null || Body == null) return; if (Body.isKinematic != frame.isKinematic) { Body.isKinematic = frame.isKinematic; Follow(); return; }
            if (Body.isKinematic) { Follow(); return; }
            // moved or sped up from outside (floating origin, Vessel Mover, warp): go along at once instead of being dragged by the joint
            if (wheel == null) wheel = GetComponent<KSPWheelController>(); if (wheel == null || !wheel.IsGrounded || Quaternion.Angle(transform.localRotation, turn) > 4 || (transform.localPosition - at).sqrMagnitude > .0025f || (Body.velocity - frame.GetPointVelocity(transform.position)).sqrMagnitude > 9) Follow();
        }
    }

    /// <summary>
    /// The game shares a craft's weight out to its suspensions, but only looks at the first one on each part. The other legs of a one-piece jet got no spring at all and folded under it.
    /// </summary>
    [HarmonyPatch(typeof(SuspensionLoadBalancer), "UpdateSuspensionModules")]
    static class EveryLegCarries
    {
        static void Postfix(SuspensionLoadBalancer __instance, System.Collections.Generic.List<ModuleWheels.ModuleWheelSuspension> ___suspensionModules)
        {
            if (___suspensionModules == null) return;
            foreach (var p in __instance.Vessel.parts) foreach (var m in p.FindModulesImplementing<ModuleWheels.ModuleWheelSuspension>()) if (!___suspensionModules.Contains(m)) ___suspensionModules.Add(m);
        }
    }

    /// <summary>
    /// Brakes, springs and folding sign up with their wheel before they have been told which one it is, so on a one-piece jet they all signed up with the first. This puts each with its own.
    /// </summary>
    [HarmonyPatch(typeof(ModuleWheelBase), nameof(ModuleWheelBase.OnStart))]
    static class RightWheel
    {
        static readonly System.Reflection.FieldInfo mine = AccessTools.Field(typeof(ModuleWheels.ModuleWheelSubmodule), "wheelBase");
        /// <summary>
        /// The wheel's contact with the ground must stand still on the airframe. On these jets it hung on the folding leg, whose animation moved it all the time, and a wheel that is moved starts over and never feels the ground.
        /// </summary>
        static void Prefix(ModuleWheelBase __instance)
        {
            var p = __instance.part; if (p == null || p.partInfo?.partPrefab == null || p.FindModulesImplementing<ModuleWheelBase>().Count < 2) return;
            var c = p.FindModelTransform(__instance.wheelColliderTransformName); var o = p.partInfo.partPrefab; var d = o.FindModelTransform(__instance.wheelColliderTransformName); var root = p.transform.Find("model"); if (c == null || d == null || root == null || c.parent == root || c.parent.name.StartsWith("ELEWheel")) return;
            c.SetParent(root, true); c.position = p.transform.TransformPoint(o.transform.InverseTransformPoint(d.position)); c.rotation = p.transform.rotation * (Quaternion.Inverse(o.transform.rotation) * d.rotation);
        }
        static void Postfix(ModuleWheelBase __instance)
        {
            var p = __instance.part; var all = p.FindModulesImplementing<ModuleWheelBase>(); if (all.Count < 2) return;
            foreach (var s in p.FindModulesImplementing<ModuleWheels.ModuleWheelSubmodule>()) { if (s.baseModuleIndex < 0 || s.baseModuleIndex >= p.Modules.Count || !(p.Modules[s.baseModuleIndex] is ModuleWheelBase b)) continue; foreach (var o in all) if (o != b) o.UnregisterSubmodule(s); mine.SetValue(s, b); b.RegisterSubmodule(s); }
        }
    }

    /// <summary>In the middle of setting a wheel up the game hangs its collider straight on the part. A wheel that has its own branch stays there.</summary>
    [HarmonyPatch(typeof(ModuleWheelBase), "wheelSetup")]
    static class StaysOnBranch
    {
        static void Hang(Transform t, Transform to) { if (t.parent == null || !t.parent.name.StartsWith("ELEWheel")) t.SetParent(to); }
        static System.Collections.Generic.IEnumerable<CodeInstruction> Transpiler(System.Collections.Generic.IEnumerable<CodeInstruction> code)
        {
            var set = AccessTools.Method(typeof(Transform), "SetParent", new[] { typeof(Transform) }); var hang = AccessTools.Method(typeof(StaysOnBranch), nameof(Hang)); int n = 0;
            foreach (var c in code) { if (c.operand as System.Reflection.MethodInfo == set) { c.opcode = System.Reflection.Emit.OpCodes.Call; c.operand = hang; n++; } yield return c; }
            if (n == 0) Debug.LogWarning("[ELE] wheel branches: the game's wheel setup has changed, one-piece aircraft may sit on their belly");
        }
    }
}
