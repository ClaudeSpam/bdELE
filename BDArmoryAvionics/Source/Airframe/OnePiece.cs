using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Whole aircraft in one part. KSP lets every wing panel of a part push at one shared point, so a one-piece plane would have no roll or pitch.
    /// These two modules give each panel its own place and its own tilt; everything else is KSP's own wing and control surface.
    /// at: where the panel's air force acts, in part space. tilt: how far the panel leans up at the tip (0 flat, 90 upright).
    /// </summary>
    public static class OnePiece
    {
        public static Transform Seat(Part part, string name, Vector3 at, float tilt)
        {
            var t = part.partTransform.Find(name); if (t == null) { t = new GameObject(name).transform; t.SetParent(part.partTransform, false); }
            float s = at.x < 0 ? -1f : 1f, a = tilt * Mathf.Deg2Rad; Vector3 outward = new Vector3(s * Mathf.Cos(a), 0, -Mathf.Sin(a)), nose = Vector3.up;   // part space: nose +Y, top -Z
            t.localPosition = at; t.localRotation = Quaternion.LookRotation(Vector3.Cross(outward, nose), nose); return t;
        }
        /// <summary>Where a wing or control surface pushes, whichever kind it is.</summary>
        public static Vector3 Place(ModuleLiftingSurface m) => m is ModuleELEFlap f && f.Seat != null ? f.Seat.position : m is ModuleELEWing w && w.Seat != null ? w.Seat.position : m.part.transform.position;
        public static Vector3 Up(ModuleLiftingSurface m) => m is ModuleELEFlap f && f.Seat != null ? f.Seat.forward : m is ModuleELEWing w && w.Seat != null ? w.Seat.forward : m.part.transform.forward;
        public static bool Is(Part p) => p != null && p.FindModuleImplementing<ModuleELEFlap>() != null;
        /// <summary>How hard the craft is to turn about one axis, from the physics body itself. 0 when it is not a one-piece plane.</summary>
        public static float Inertia(Vessel v, Vector3 axis)
        {
            var rb = v.rootPart != null && Is(v.rootPart) ? v.rootPart.rb : null; if (rb == null) return 0;
            var a = Quaternion.Inverse(rb.rotation * rb.inertiaTensorRotation) * axis.normalized; var I = rb.inertiaTensor; return a.x * a.x * I.x + a.y * a.y * I.y + a.z * a.z * I.z;
        }
    }

    /// <summary>A fixed piece of wing or fin.</summary>
    public class ModuleELEWing : ModuleLiftingSurface, ILiftProvider
    {
        [KSPField] public Vector3 at; [KSPField] public float tilt; [KSPField] public string seat = "wingSeat";
        public Transform Seat { get; private set; }
        public override void OnStart(StartState state) { base.OnStart(state); baseTransform = Seat = OnePiece.Seat(part, seat, at, tilt); }
        public new void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || part == null) return; Vector3 l = part.CoLOffset, d = part.CoPOffset; part.CoLOffset = part.CoPOffset = at;
            try { base.FixedUpdate(); } finally { part.CoLOffset = l; part.CoPOffset = d; }
        }
        public new void OnCenterOfLiftQuery(CenterOfLiftQuery q) { var l = part.CoLOffset; part.CoLOffset = Vector3.zero; try { base.OnCenterOfLiftQuery(q); } finally { part.CoLOffset = l; } }
    }

    /// <summary>A moving flap, rudder or tailplane.</summary>
    public class ModuleELEFlap : ModuleControlSurface, ILiftProvider, ITorqueProvider
    {
        [KSPField] public Vector3 at; [KSPField] public float tilt; [KSPField] public string seat = "flapSeat";
        public Transform Seat { get; private set; }
        public override void OnStart(StartState state) { usesMirrorDeploy = false; base.OnStart(state); usesMirrorDeploy = false; baseTransform = Seat = OnePiece.Seat(part, seat, at, tilt); }
        public new void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || part == null) return; Vector3 l = part.CoLOffset, d = part.CoPOffset; part.CoLOffset = part.CoPOffset = at;
            try { base.FixedUpdate(); } finally { part.CoLOffset = l; part.CoPOffset = d; }
        }
        public new void OnCenterOfLiftQuery(CenterOfLiftQuery q) { var l = part.CoLOffset; part.CoLOffset = Vector3.zero; try { base.OnCenterOfLiftQuery(q); } finally { part.CoLOffset = l; } }
        /// <summary>KSP measures the lever from the part's middle, which is the craft's middle here. Measured from the flap instead.</summary>
        public new void GetPotentialTorque(out Vector3 pos, out Vector3 neg)
        {
            pos = neg = Vector3.zero; if (Qlift == 0.0 || Seat == null || vessel == null || ignorePitch && ignoreYaw && ignoreRoll) return;
            var r = Seat.position - vessel.CurrentCoM; pos = Turn(Vector3.Cross(r, GetPotentialLift(true))); neg = Turn(Vector3.Cross(r, GetPotentialLift(false)));
        }
        Vector3 Turn(Vector3 t) { t = vessel.ReferenceTransform.InverseTransformDirection(t); return new Vector3(ignorePitch ? 0 : Mathf.Abs(t.x), ignoreRoll ? 0 : Mathf.Abs(t.y), ignoreYaw ? 0 : Mathf.Abs(t.z)); }
    }
}
