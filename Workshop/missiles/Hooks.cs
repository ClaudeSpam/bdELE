using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

using BDArmory.Extensions;
using BDArmory.Guidances;
using BDArmory.Utils;
using BDArmory.Weapons;
using BDArmory.Weapons.Missiles;

namespace ELEMissiles
{
    /// <summary>
    /// Fixes for BDArmory's modular (procedural) missiles:
    ///  - seekers no longer search behind the missile or steer back to a stale point after losing the target;
    ///  - boresight checks use the nose (BDArmory measures from the side of the root part);
    ///  - pitch / yaw are worked out in the frame KSP applies them in, whatever part is the root;
    ///  - stages fire outermost first and drop when burnt out, without needing action groups,
    ///    and a missile standing on its own booster no longer drops that booster at launch.
    /// </summary>
    static class Hooks
    {
        const float SearchCone = 60f;   // degrees either side of the nose while looking for a target
        const float MemoryTime = 10f;   // seconds to keep flying to where a lost target should be

        class State
        {
            public bool aimed; public Vector3 aim;
            public bool seen; public Vector3d geo; public Vector3 vel; public float at;
            public bool blind;
            public List<int> stages; // depths left to burn, outermost first; null = the player's action groups run the staging
            public int current = -1;
        }

        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<BDModularGuidance, State> states = new();
        static readonly FieldInfo targetDecoupler = AccessTools.Field(typeof(BDModularGuidance), "_targetDecoupler");
        static readonly FieldInfo nextStage = AccessTools.Field(typeof(BDModularGuidance), "_nextStage");

        static State For(BDModularGuidance m) => states.GetOrCreateValue(m);
        static Vector3 Ahead(BDModularGuidance m)
        {
            Vector3 v = m.vessel.Velocity();
            return m.vessel.CoM + 5000f * (v.sqrMagnitude > 2500f ? v.normalized : m.GetForwardTransform());
        }

        // ---------------------------------------------------------------- seeker

        [HarmonyPatch(typeof(BDModularGuidance), "UpdateGuidance")]
        static class Patch_Seeker
        {
            static void Prefix(BDModularGuidance __instance, out float __state)
            {
                __state = __instance.maxOffBoresight;
                if (__instance.TargetingMode == MissileBase.TargetingModes.Radar && !__instance.radarTarget.exists)
                    __instance.maxOffBoresight = Mathf.Min(__state, SearchCone);
            }

            static void Postfix(BDModularGuidance __instance)
            {
                var m = __instance;
                var st = For(m);
                st.blind = false;
                bool radar = m.TargetingMode == MissileBase.TargetingModes.Radar;
                if (!radar && m.TargetingMode != MissileBase.TargetingModes.Heat || !m.guidanceActive || m.vessel == null) return;
                bool tracking = m.TargetAcquired && (radar ? m.radarTarget.exists : m.heatTarget.exists);
                if (tracking)
                {
                    st.seen = true; st.at = Time.time; st.vel = m.TargetVelocity;
                    st.geo = VectorUtils.WorldPositionToGeoCoords(m.TargetPosition, m.vessel.mainBody);
                    return;
                }
                float age = Time.time - st.at;
                if (st.seen && age < MemoryTime)
                {
                    m.TargetPosition = (Vector3)VectorUtils.GetWorldSurfacePostion(st.geo, m.vessel.mainBody) + st.vel * age;
                    m.TargetVelocity = st.vel;
                    m.TargetAcceleration = Vector3.zero;
                    m.TargetAcquired = true;
                    return;
                }
                st.blind = true;
                m.TargetPosition = Ahead(m);
                m.TargetVelocity = Vector3.zero;
                m.TargetAcceleration = Vector3.zero;
            }

            static void Finalizer(BDModularGuidance __instance, float __state) => __instance.maxOffBoresight = __state;
        }

        // ---------------------------------------------------------------- aim point

        // BDArmory compares maxOffBoresight with the angle from the missile's side. Switch that check off and use the nose.
        static void AimPrefix(BDModularGuidance m, out float state) { state = m.maxOffBoresight; m.maxOffBoresight = 1000f; }

        static void Aim(BDModularGuidance m, ref Vector3 aim)
        {
            var st = For(m);
            if (st.blind) aim = Ahead(m);
            st.aim = aim;
            st.aimed = true;
        }

        [HarmonyPatch(typeof(BDModularGuidance), "AAMGuidance")]
        static class Patch_AAM
        {
            static void Prefix(BDModularGuidance __instance, out float __state) => AimPrefix(__instance, out __state);
            static void Postfix(BDModularGuidance __instance, ref Vector3 __result) => Aim(__instance, ref __result);
            static void Finalizer(BDModularGuidance __instance, float __state) => __instance.maxOffBoresight = __state;
        }

        [HarmonyPatch(typeof(BDModularGuidance), "AGMGuidance")]
        static class Patch_AGM
        {
            static void Prefix(BDModularGuidance __instance, out float __state) => AimPrefix(__instance, out __state);
            static void Postfix(BDModularGuidance __instance, float __state, ref Vector3 __result)
            {
                var m = __instance;
                if (m.TargetAcquired && !For(m).blind)
                {
                    // The ground attack law aims high and hardly leads: against something flying, use the air-to-air one.
                    if (m.targetVessel != null && m.targetVessel.isFlying)
                        __result = MissileGuidance.GetAirToAirTargetModular(m.TargetPosition, m.TargetVelocity, m.TargetAcceleration, m.vessel, out _);
                    else if (m.vessel.srfSpeed < 75 && m.vessel.verticalSpeed < 10)
                        __result = m.TargetPosition; // BDArmory steers out of the missile's side here
                    if (m.TargetingMode != MissileBase.TargetingModes.Gps
                        && Vector3.Angle(m.GetForwardTransform(), m.TargetPosition - m.vessel.CoM) > __state) m.guidanceActive = false;
                }
                Aim(m, ref __result);
            }
            static void Finalizer(BDModularGuidance __instance, float __state) => __instance.maxOffBoresight = __state;
        }

        [HarmonyPatch(typeof(BDModularGuidance), "CruiseGuidance")]
        static class Patch_Cruise { static void Postfix(BDModularGuidance __instance, ref Vector3 __result) => Aim(__instance, ref __result); }

        [HarmonyPatch(typeof(BDModularGuidance), "BallisticGuidance")]
        static class Patch_Ballistic { static void Postfix(BDModularGuidance __instance, ref Vector3 __result) => Aim(__instance, ref __result); }

        // ---------------------------------------------------------------- steering

        [HarmonyPatch(typeof(BDModularGuidance), nameof(BDModularGuidance.GuidanceSteer))]
        static class Patch_Steer
        {
            // Guide from launch: BDArmory waits for MinSpeedGuidance before it works out any aim point.
            static void Prefix(BDModularGuidance __instance, out float __state)
            {
                __state = __instance.MinSpeedGuidance;
                if (ModuleMissileBrain.Flies(__instance)) __instance.MinSpeedGuidance = 0f;
            }

            static void Postfix(BDModularGuidance __instance, FlightCtrlState s)
            {
                var m = __instance;
                var st = For(m);
                if (!st.aimed) return;
                st.aimed = false;
                var brain = ModuleMissileBrain.For(m);
                if (brain == null || !brain.Assisted || m.GuidanceMode == MissileBase.GuidanceModes.Orbital) return;
                s.yaw = s.pitch = s.roll = 0f; // fins stay neutral, so where they sit can't reverse the steering
                brain.SetAim(st.aim);
            }

            static void Finalizer(BDModularGuidance __instance, float __state) => __instance.MinSpeedGuidance = __state;
        }

        /// <summary>Staging can leave the guidance on a new vessel: bring BDArmory's velocity reference and steering along.</summary>
        [HarmonyPatch(typeof(BDModularGuidance), nameof(BDModularGuidance.OnFixedUpdate))]
        static class Patch_Follow
        {
            static readonly FieldInfo velocityTransform = AccessTools.Field(typeof(BDModularGuidance), "_velocityTransform");
            static void Postfix(BDModularGuidance __instance)
            {
                var m = __instance;
                if (!m.HasFired || m.vessel == null || velocityTransform.GetValue(m) is not Transform vt || vt == null || vt.parent == m.vessel.transform) return;
                var old = vt.parent != null ? vt.parent.GetComponent<Vessel>() : null;
                if (old != null) old.OnFlyByWire -= m.GuidanceSteer;
                vt.position = m.vessel.transform.position;
                vt.SetParent(m.vessel.transform, true);
                m.vessel.OnFlyByWire -= m.GuidanceSteer;
                m.vessel.OnFlyByWire += m.GuidanceSteer;
                m.vessel.vesselName = m.GetShortName();
            }
        }

        // ---------------------------------------------------------------- staging

        static ModuleDecouplerBase Decoupler(Part p) => p.FindModuleImplementing<ModuleDecouplerBase>() is { isDecoupled: false } d ? d : null;
        static bool HasEngine(Part p) => p.FindModuleImplementing<ModuleEngines>() != null;

        /// <summary>Part of whatever carries the missile, rather than one of the missile's own stages.</summary>
        static bool IsCarrier(Part p) =>
            p.CrewCapacity > 0 || p.FindModuleImplementing<ModuleCommand>() != null || p.FindModuleImplementing<MissileBase>() != null
            || p.FindModuleImplementing<LaunchClamp>() != null || p.FindModuleImplementing<ModuleWheelBase>() != null;

        /// <summary>Parts joined to this one without crossing a decoupler.</summary>
        static List<Part> Segment(Part from)
        {
            var seen = new HashSet<Part> { from };
            var queue = new Queue<Part>(); queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                foreach (var n in Neighbours(p)) if (Decoupler(n) == null && seen.Add(n)) queue.Enqueue(n);
            }
            return seen.ToList();
        }

        static IEnumerable<Part> Neighbours(Part p)
        {
            if (p.parent != null) yield return p.parent;
            foreach (var c in p.children) if (c != null) yield return c;
        }

        /// <summary>The decoupler holding the missile to its carrier, or null if the missile stands on its own stages.</summary>
        static PartModule LaunchDecoupler(Part core)
        {
            for (var p = core.parent; p != null; p = p.parent)
            {
                var d = Decoupler(p);
                if (d == null) continue;
                if (p.parent == null) return null;
                if (Decoupler(p.parent) != null) continue;
                var seg = Segment(p.parent);
                if (seg.Any(IsCarrier) || !seg.Any(HasEngine)) return d;
            }
            return null;
        }

        [HarmonyPatch(typeof(BDModularGuidance), nameof(BDModularGuidance.FireMissile))]
        static class Patch_Fire
        {
            static void Prefix(BDModularGuidance __instance)
            {
                if (__instance.HasFired || __instance.part == null) return;
                targetDecoupler.SetValue(__instance, LaunchDecoupler(__instance.part));
            }

            // Fired without a weapon manager there is no team, and the seeker's friend-or-foe check needs one.
            static void Postfix(BDModularGuidance __instance) => __instance.Team ??= BDArmory.Competition.BDTeam.Get("Missile");
        }

        /// <summary>How many decouplers are between the guidance part and each part of the missile.</summary>
        static Dictionary<Part, int> Depths(Part core)
        {
            var depth = new Dictionary<Part, int> { [core] = 0 };
            var queue = new Queue<Part>(); queue.Enqueue(core);
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                foreach (var n in Neighbours(p))
                {
                    if (depth.ContainsKey(n)) continue;
                    depth[n] = depth[p] + (Decoupler(n) != null ? 1 : 0);
                    queue.Enqueue(n);
                }
            }
            return depth;
        }

        static bool UsesActionGroups(Vessel v, int stages)
        {
            KSPActionGroup mask = KSPActionGroup.None;
            for (int i = 1; i <= Mathf.Clamp(stages, 1, 9); i++) mask |= (KSPActionGroup)Enum.Parse(typeof(KSPActionGroup), "Custom0" + i);
            foreach (var p in v.parts)
            {
                foreach (BaseAction a in p.Actions) if ((a.actionGroup & mask) != 0) return true;
                foreach (PartModule pm in p.Modules) foreach (BaseAction a in pm.Actions) if ((a.actionGroup & mask) != 0) return true;
            }
            return false;
        }

        [HarmonyPatch(typeof(BDModularGuidance), nameof(BDModularGuidance.ExecuteNextStage))]
        static class Patch_Stage
        {
            static void Prefix(BDModularGuidance __instance)
            {
                var m = __instance;
                try
                {
                    if (m.part == null || m.vessel == null) return;
                    var st = For(m);
                    var depth = Depths(m.part);
                    if ((int)nextStage.GetValue(m) == 1)
                    {
                        st.stages = null; st.current = -1;
                        if (UsesActionGroups(m.vessel, (int)m.StagesNumber)) return;
                        st.stages = depth.Where(d => HasEngine(d.Key)).Select(d => d.Value).Distinct().OrderByDescending(d => d).ToList();
                        if (st.stages.Count == 0) { st.stages = null; return; }
                        m.StagesNumber = Mathf.Min(st.stages.Count, 9);
                    }
                    if (st.stages == null || st.stages.Count == 0) return;
                    int burn = st.stages[0]; st.stages.RemoveAt(0);

                    // Drop everything outside the stage about to burn, except a warhead that was never staged off.
                    foreach (var p in depth.Keys.ToList())
                    {
                        if (depth[p] != burn + 1) continue;
                        var d = Decoupler(p);
                        if (d == null) continue;
                        if (st.current < 0 && depth.Any(x => x.Value > burn && x.Key.FindModuleImplementing<BDExplosivePart>() != null)) continue;
                        d.Decouple();
                    }
                    if (st.current < 0) foreach (var p in depth.Keys) p.FindModuleImplementing<LaunchClamp>()?.Release();
                    int lit = 0;
                    foreach (var p in depth.Keys)
                    {
                        if (p == null || depth[p] != burn) continue;
                        foreach (PartResource r in p.Resources) r.flowState = true;
                        foreach (var e in p.FindModulesImplementing<ModuleEngines>()) if (!e.EngineIgnited) { e.Activate(); lit++; }
                    }
                    st.current = burn;
                    Debug.Log($"[ELEMissiles]: {m.GetShortName()}: stage {nextStage.GetValue(m)} of {m.StagesNumber:0}: {lit} engine(s) lit, {m.vessel.parts.Count} parts left");
                }
                catch (Exception e) { Debug.LogError($"[ELEMissiles]: missile staging: {e}"); }
            }
        }
    }
}
