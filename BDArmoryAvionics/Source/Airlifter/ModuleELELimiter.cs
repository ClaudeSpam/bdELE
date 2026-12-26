using System.Collections.Generic;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Fly-by-wire limiter: the faster the aircraft goes, the less the named tail surface and the nozzles move,
    /// and pulling is eased off as the angle of attack nears its limit. Pushing the nose back down is never eased by the angle limit.
    /// </summary>
    public class ModuleELELimiter : PartModule
    {
        [KSPField] public string surface = "ELE.FtrStab";
        [KSPField] public float range = 7.5f, gimbal = 100f, slow = 170f, maxAoA = 18f, easeFrom = 9f;
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "G limiter"), UI_Toggle(enabledText = "On", disabledText = "Off")] public bool on = true;
        readonly List<ModuleControlSurface> tail = new List<ModuleControlSurface>(); readonly List<ModuleGimbal> noz = new List<ModuleGimbal>(); int count = -1; float k = 1;

        void Find()
        {
            count = vessel.parts.Count; tail.Clear(); noz.Clear();
            foreach (var p in vessel.parts)
            {
                if (p.partInfo != null && p.partInfo.name == surface) { var c = p.FindModuleImplementing<ModuleControlSurface>(); if (c != null) tail.Add(c); }
                foreach (var c in p.FindModulesImplementing<ModuleELEFlap>()) if (c.transformName.StartsWith("Stab")) tail.Add(c);
                if (p.partInfo != null && (p.partInfo.name.StartsWith("ELE.Ftr") || p == part && OnePiece.Is(p))) { var g = p.FindModuleImplementing<ModuleGimbal>(); if (g != null) noz.Add(g); }
            }
        }

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || !vessel.loaded || vessel.packed) return;
            if (count != vessel.parts.Count) Find();
            float want = 1;
            float v = (float)vessel.srfSpeed;
            if (on && v > 40)
            {
                want = Mathf.Clamp(slow * slow / (v * v) * Mathf.Clamp((float)(1.1 / System.Math.Max(.05, vessel.atmDensity)), 1, 3), .22f, 1);
                var l = Quaternion.Inverse(vessel.ReferenceTransform.rotation) * (Vector3)vessel.srf_velocity;
                float aoa = Mathf.Atan2(l.z, l.y) * Mathf.Rad2Deg;
                if (vessel.ctrlState.pitch > 0 && aoa > easeFrom) want *= Mathf.Clamp01((maxAoA - aoa) / (maxAoA - easeFrom));
            }
            k = Mathf.MoveTowards(k, want, 4 * Time.fixedDeltaTime);
            foreach (var c in tail) if (c != null) c.ctrlSurfaceRange = Mathf.Max(.05f, range * k);
            foreach (var g in noz) if (g != null) g.gimbalLimiter = gimbal * k;
        }
    }
}
