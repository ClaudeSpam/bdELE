using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Expansions.Serenity;
using HarmonyLib;
using UnityEngine;

using BDArmory.Control;
using BDArmory.Damage;
using BDArmory.Weapons;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Structure that behaves like one: joints do not flex, and a section shot to pieces stays where it was as a burnt hulk that
    /// still carries what is bolted to it. Beaten further it snaps off at a joint. Only a hulk already torn loose can be blown away.
    /// </summary>
    public static class Structure
    {
        const float Stronger = 4f;      // rigid joints feel every knock at once, so they get more to hold with

        /// <summary>Joints that are meant to move, or to let go.</summary>
        static bool Moves(Part p) => p == null || p is CompoundPart || p.FindModuleImplementing<ModuleELEHitch>() != null || p.FindModuleImplementing<MissileBase>() != null || p.FindModuleImplementing<BaseServo>() != null || p.FindModuleImplementing<KerbalEVA>() != null;
        public static bool Rigid(PartJoint j) => AvionicsSettings.RigidJoints && HighLogic.LoadedSceneIsFlight && j != null && j.Child != null && j.Parent != null && !Moves(j.Child) && !Moves(j.Parent);

        [HarmonyPatch(typeof(PartJoint), nameof(PartJoint.SetUnbreakable))]
        static class Patch_Rigid
        {
            static void Prefix(PartJoint __instance, ref bool forceRigid, out bool __state) { __state = Rigid(__instance); if (__state) forceRigid = true; }
            static void Postfix(PartJoint __instance, bool unbreakable, bool __state)
            {
                if (!__state || unbreakable || __instance.joints == null) return;
                foreach (var c in __instance.joints) if (c != null) { c.breakForce *= Stronger; c.breakTorque *= Stronger; }
            }
        }

        [HarmonyPatch(typeof(HitpointTracker), nameof(HitpointTracker.DestroyPart))]
        static class Patch_Keep
        {
            static bool Prefix(HitpointTracker __instance) { try { return !Keep(__instance); } catch (System.Exception e) { Debug.LogWarning("[BDArmoryAvionics]: wreck: " + e); return true; } }
        }

        /// <summary>True if the part stays in the world instead of exploding.</summary>
        static bool Keep(HitpointTracker hp)
        {
            var p = hp.part; if (!AvionicsSettings.Wrecks || !HighLogic.LoadedSceneIsFlight || p == null || p.vessel == null || p.State == PartStates.DEAD) return false;
            var w = p.GetComponent<ELEWreck>();
            if (w == null)
            {
                if (!CanBe(p)) return false;
                p.gameObject.AddComponent<ELEWreck>().Begin(p, hp); return true;
            }
            return w.Again(hp);
        }

        static bool CanBe(Part p)
        {
            if (p.CrewCapacity > 0 || p.protoModuleCrew.Count > 0 || Moves(p)) return false;       // cabins and cockpits die the old way, with their crew
            foreach (PartModule m in p.Modules) if (m is ModuleCommand || m is MissileFire || m is BDExplosivePart || m is ModuleWheelBase || m is ModuleELETracks || m.moduleName == "ModuleCASE") return false;
            return p.children.Any(c => c != null && c.FindModuleImplementing<MissileBase>() == null) || Size(p) > 4f;
        }
        static float Size(Part p) { float s = 0; foreach (var c in p.FindModelComponents<MeshFilter>()) if (c.sharedMesh != null) s = Mathf.Max(s, Vector3.Scale(c.sharedMesh.bounds.size, c.transform.lossyScale).magnitude); return s; }
    }

    /// <summary>A section that has been shot out but still stands.</summary>
    public class ELEWreck : MonoBehaviour
    {
        Part part; ModuleELEShipHull hull; float quiet, born; int stage;
        public int Stage => stage; public bool Fresh => Time.time < quiet;

        public void Begin(Part p, HitpointTracker hp)
        {
            part = p; born = Time.time; stage = 1; hull = p.FindModuleImplementing<ModuleELEShipHull>(); Refill(hp, .8f);
            foreach (PartModule m in p.Modules)
            {
                if (m is HitpointTracker || m is ModuleELEShipHull) continue;
                try
                {
                    if (m is ModuleEngines e) { e.Shutdown(); e.allowRestart = false; }
                    else if (m is ModuleWeapon g) g.DisableWeapon();
                    else if (m is ModuleLiftingSurface l) { l.deflectionLiftCoeff *= .35f; if (!(m is ModuleControlSurface)) continue; }
                    else if (m is ModuleGenerator n) n.Shutdown();
                    m.isEnabled = false; m.enabled = false;
                }
                catch { }
            }
            foreach (PartResource r in p.Resources) { r.amount = 0; r.flowState = false; }
            FXMonger.Explode(p, p.transform.position, .5f); DynamicDamage.Wreck(p);
            if (!Heavy(p.vessel) && Heaviest() is Part off) { stage = 2; Refill(hp, .3f); StartCoroutine(Snap(off)); }
            Debug.Log($"[BDArmoryAvionics]: {p.partInfo.name} is a wreck, still holding {p.children.Count} parts and {(p.parent != null ? p.parent.partInfo.name : "nothing above it")}");
        }

        void Refill(HitpointTracker hp, float share) { hp.Hitpoints = hp.GetMaxHitpoints() * share; quiet = Time.time + .6f; }

        /// <summary>Only ships and tanks are built to hang on to a section that is shot out. On anything lighter it comes off at once.</summary>
        internal static bool Heavy(Vessel v) { foreach (var p in v.parts) if (p.FindModuleImplementing<ModuleELEShipHull>() != null || p.FindModuleImplementing<ModuleELETank>() != null || p.FindModuleImplementing<ModuleELETracks>() != null) return true; return false; }
        Part Heaviest()
        {
            Part cut = part.parent != null ? part : null; float most = part.parent != null ? part.vessel.GetTotalMass() - Weight(part) : 0;
            foreach (var c in part.children) { float w = Weight(c); if (w > most) { most = w; cut = c; } }
            return cut;
        }

        /// <summary>Beaten down again. True while there is something left of it.</summary>
        public bool Again(HitpointTracker hp)
        {
            if (Time.time < quiet) { hp.Hitpoints = Mathf.Max(hp.Hitpoints, hp.GetMaxHitpoints() * .5f); return true; }       // the rest of the same blast
            if (stage >= 2) return false;
            // the heaviest thing it is joined to tears away
            var cut = Heaviest(); if (cut == null) return false;
            stage = 2; Refill(hp, .5f); StartCoroutine(Snap(cut)); return true;
        }
        static float Weight(Part p) { float m = p.mass + p.GetResourceMass(); foreach (var c in p.children) m += Weight(c); return m; }

        IEnumerator Snap(Part cut)
        {
            yield return new WaitForFixedUpdate(); if (cut == null || cut.parent == null) yield break;
            var up = cut.parent; Debug.Log($"[BDArmoryAvionics]: {cut.partInfo.name} breaks away from {up.partInfo.name}");
            DynamicDamage.Part2(cut, up); cut.decouple();
        }

        void FixedUpdate()
        {
            if (part == null || hull == null || part.rb == null || part.vessel == null || part.vessel.packed) return;
            // holed below the waterline: this section floods and drags on its neighbours
            float g = (float)FlightGlobals.getGeeForceAtPosition(part.transform.position).magnitude;
            part.rb.AddForce(-(Vector3)part.vessel.upAxis * (hull.Displaced * g * .4f * Mathf.Clamp01((Time.time - born) / 60f)), ForceMode.Force);
        }
    }
}
