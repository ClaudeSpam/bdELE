using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

using BDArmory.Control;
using BDArmory.Weapons;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Guard mode only counts BDArmory's own turrets, so without an AI pilot it never fired a gun mounted on Infernal Robotics joints.
    /// Here it gets a true answer: can the joints under this weapon, within their limits, point it at the target?
    /// </summary>
    public static class ServoGuard
    {
        /// <summary>The joints that aim this part, base first; empty if it isn't on a servo turret.</summary>
        static readonly List<(PartModule servo, ModuleIRTurret set)> chain = new();
        static bool Chain(Part p)
        {
            chain.Clear(); if (!IRServo.Available || p == null) return false;
            for (var q = p.parent; q != null; q = q.parent)
            {
                var m = q.FindModuleImplementing<ModuleIRTurret>(); if (m == null || !m.aiming || m.gantry || m.tiltRole != 0) continue;
                var s = IRServo.Find(q); if (s != null && IRServo.Rotational(s) && !IRServo.FreeMoving(s)) chain.Insert(0, (s, m));
            }
            return chain.Count > 0;
        }

        /// <summary>Smallest angle left between the weapon and the target once the joints have done all their limits allow.</summary>
        public static float Miss(Part p, Vector3 target)
        {
            if (!Chain(p)) return 180; TurretLogic.AimRay(p, out var from, out var f); var d = (target - from).normalized; int n = chain.Count;
            var ax = new Vector3[n]; var at = new float[n]; var lo = new float[n]; var hi = new float[n];
            for (int i = 0; i < n; i++)
            {
                var s = chain[i].servo; if (!ServoKin.Get(s, chain[i].set, out ax[i], out _, out float g)) return 0;      // not measured yet: the first aim does that
                bool round = IRServo.Continuous(s); at[i] = 0; float pos = IRServo.Position(s); lo[i] = round ? -1e4f : (IRServo.Min(s) - pos) * g; hi[i] = round ? 1e4f : (IRServo.Max(s) - pos) * g;
            }
            float best = Vector3.Angle(f, d);
            for (int pass = 0; pass < 12 && best > .2f; pass++)
            {
                for (int i = 0; i < n; i++)
                {
                    Vector3 a = Vector3.ProjectOnPlane(f, ax[i]), b = Vector3.ProjectOnPlane(d, ax[i]); if (a.sqrMagnitude < 1e-4f || b.sqrMagnitude < 1e-4f) continue;
                    float t = Mathf.Clamp(at[i] + Vector3.SignedAngle(a, b, ax[i]), lo[i], hi[i]) - at[i]; at[i] += t; var q = Quaternion.AngleAxis(t, ax[i]); f = q * f; for (int k = i + 1; k < n; k++) ax[k] = q * ax[k];
                }
                best = Mathf.Min(best, Vector3.Angle(f, d));
            }
            return best;
        }

        static readonly AccessTools.FieldRef<MissileFire, Vessel> guardTarget = AccessTools.FieldRefAccess<MissileFire, Vessel>("guardTarget");
        static void Answer(MissileFire wm, Part p, float range, float tolerance, Vector3 target, ref bool result)
        {
            if (result || p == null || !Chain(p)) return;
            if (target == default) { var g = guardTarget(wm); if (g == null) return; target = g.CoM; }
            if ((target - p.transform.position).magnitude > range * 1.25f) return; result = Miss(p, target) <= Mathf.Max(tolerance, 2);
        }

        [HarmonyPatch(typeof(MissileFire), "TargetInTurretRange")]
        static class Patch_Turret { static void Postfix(MissileFire __instance, float tolerance, Vector3 gTarget, ModuleWeapon weapon, ref bool __result) { if (weapon != null) Answer(__instance, weapon.part, weapon.engageRangeMax, tolerance, gTarget, ref __result); } }

        [HarmonyPatch(typeof(MissileFire), "TargetInCustomTurretRange")]
        static class Patch_Custom { static void Postfix(MissileFire __instance, ModuleWeapon weapon, float tolerance, Vector3 gTarget, MissileBase msl, ref bool __result) { if (weapon != null) Answer(__instance, weapon.part, weapon.engageRangeMax, tolerance, gTarget, ref __result); else if (msl != null) Answer(__instance, msl.part, msl.engageRangeMax, tolerance, gTarget, ref __result); } }
    }
}
