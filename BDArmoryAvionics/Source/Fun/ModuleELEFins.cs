using System.Collections.Generic;
using UnityEngine;

using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    /// <summary>Looks only: turns a missile's tail fins to match how it is turning. The steering itself is BDArmory's.</summary>
    public class ModuleELEFins : PartModule
    {
        [KSPField] public string finPrefix = "fin";
        [KSPField] public float maxAngle = 22f;     // degrees
        [KSPField] public float gain = 1.1f;        // degrees of fin per degree a second of turn

        class Fin { public Transform t; public Quaternion rest; public Vector3 axis; public float angle; }
        readonly List<Fin> fins = new();
        MissileBase missile;

        /// <summary>Largest fin angle right now.</summary>
        public float Deflection { get { float m = 0; foreach (var f in fins) m = Mathf.Max(m, Mathf.Abs(f.angle)); return m; } }

        public override void OnStart(StartState state)
        {
            if (!HighLogic.LoadedSceneIsFlight) return;
            missile = part.FindModuleImplementing<MissileBase>();
            fins.Clear();
            foreach (var mf in part.FindModelComponents<MeshFilter>())
            {
                if (!mf.name.StartsWith(finPrefix) || mf.sharedMesh == null) continue;
                var c = mf.sharedMesh.bounds.center; c.z = 0;     // a fin's centre lies straight out along its hinge
                if (c.sqrMagnitude > 1e-6f) fins.Add(new Fin { t = mf.transform, rest = mf.transform.localRotation, axis = c.normalized });
            }
        }

        void Update()
        {
            if (fins.Count == 0 || missile == null || !missile.HasFired || part.rb == null || Time.deltaTime <= 0) return;
            Vector3 w = part.transform.InverseTransformDirection(part.rb.angularVelocity) * Mathf.Rad2Deg * gain;
            foreach (var f in fins)
            {
                float want = Mathf.Clamp(-Vector3.Dot(w, f.axis) - w.z * 0.4f, -maxAngle, maxAngle);
                f.angle = Mathf.MoveTowards(f.angle, want, 120f * Time.deltaTime);
                f.t.localRotation = f.rest * Quaternion.AngleAxis(f.angle, f.axis);
            }
        }
    }
}
