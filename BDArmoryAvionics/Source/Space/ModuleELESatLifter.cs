using System;
using System.Collections.Generic;
using UnityEngine;

namespace BDArmory.Avionics.Orbital
{
    /// <summary>
    /// The satellite lifter as one part: flies itself to the ordered orbit, opens the bay, pushes the satellite out, comes home and lands on
    /// the spot it started from. The thinking is in LifterBrain; this class only moves the real thing.
    /// Engines: three groups (centre, pair, four) as separate engine modules with engineID centre, pair, four.
    /// </summary>
    public class ModuleELESatLifter : PartModule
    {
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Orbit height", guiUnits = " km"), UI_FloatEdit(scene = UI_Scene.All, minValue = 80, maxValue = 3000, incrementLarge = 500, incrementSmall = 50, incrementSlide = 1, sigFigs = 0)] public float height = 150;
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Orbit tilt", guiUnits = "°"), UI_FloatRange(scene = UI_Scene.All, minValue = 0, maxValue = 100, stepIncrement = 1)] public float tilt = 0;
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Stand over a longitude"), UI_Toggle(scene = UI_Scene.All, enabledText = "Yes", disabledText = "No")] public bool overPlace;
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Degrees east of the pad"), UI_FloatRange(scene = UI_Scene.All, minValue = -180, maxValue = 180, stepIncrement = 5)] public float east = 0;
        [KSPField(isPersistant = true, guiActive = true, guiName = "Speed up the waiting"), UI_Toggle(scene = UI_Scene.Flight, enabledText = "Yes", disabledText = "No")] public bool warpForMe = true;
        [KSPField(guiActive = true, guiName = "Autopilot")] public string state = "Ready";
        [KSPField(isPersistant = true)] public string phase = "Ready";
        [KSPField(isPersistant = true)] public bool flying, transferred;
        [KSPField(isPersistant = true)] public double homeLat, homeLon, homeAlt;
        [KSPField(isPersistant = true)] public double learnt = 21.5;
        [KSPField(isPersistant = true)] public float legs = 1, fins = 0, doors = 0;
        [KSPField] public string poses = "SpaceLifter", payloadNode = "payload";
        [KSPField] public float finTorque = 11, turnRate = 12, pushSpeed = .8f, dryMass = 17, minThrottle = .2f;

        public readonly LifterBrain brain = new(); PoseSet pose; ModuleEngines centre, pair, four; readonly List<ITorqueProvider> torque = new(); LifterOrder order; Vessel tied; Part released; float releasedAt; Vector3 authority; float nextLook; bool isFlight; Collider[] mine, theirs; double warpAsked; int legsWant = 1; double isp = 320;
        Part Payload { get { var n = part.FindAttachNode(payloadNode); return n?.attachedPart; } }
        public bool Working => flying && brain.phase != LifterPhase.Ready && brain.phase != LifterPhase.Down;

        public override void OnStart(StartState s)
        {
            pose = new PoseSet(part, poses); isFlight = HighLogic.LoadedSceneIsFlight;
            foreach (var e in part.FindModulesImplementing<ModuleEngines>()) { if (e.engineID == "centre") centre = e; else if (e.engineID == "pair") pair = e; else if (e.engineID == "four") four = e; }
            foreach (var m in part.Modules) if (m is ITorqueProvider q) torque.Add(q);
            Show(); if (!isFlight) return;
            legsWant = legs > .5f ? 1 : 0; brain.drag = learnt; if (flying && Enum.TryParse(phase, out LifterPhase p)) { Order(); brain.Restore(p, Planetarium.GetUniversalTime()); }
            GameEvents.onVesselGoOffRails.Add(Unrail); Events[nameof(Launch)].active = !flying; Events[nameof(Stop)].active = flying;
        }
        void OnDestroy() { Tie(null); if (isFlight) GameEvents.onVesselGoOffRails.Remove(Unrail); }
        void Unrail(Vessel v) { if (v == vessel) nextLook = 0; }
        void Tie(Vessel v) { if (tied == v) return; if (tied != null) tied.OnFlyByWire -= Steer; tied = v; if (tied != null) tied.OnFlyByWire += Steer; }
        void Show() { pose.Set("legs", legs); pose.Set("fins", fins); pose.Set("doors", doors); }
        void Order() { brain.height = height * 1000.0; brain.incl = tilt; brain.useSlot = overPlace; brain.slotLon = east; }

        [KSPEvent(guiActive = true, guiName = "Launch and come back", active = true)]
        public void Launch()
        {
            if (vessel == null) return; Order();
            if (vessel.LandedOrSplashed) { var b = vessel.mainBody; homeLat = b.GetLatitude(vessel.CoMD); homeLon = b.GetLongitude(vessel.CoMD); homeAlt = b.GetAltitude(vessel.CoMD); brain.payload = Payload != null; flying = true; brain.Launch(Planetarium.GetUniversalTime()); }
            else if (homeAlt != 0 && vessel.altitude > 70000) { flying = true; brain.payload = Payload != null; if (brain.payload) brain.phase = LifterPhase.Payload; else brain.Return(Planetarium.GetUniversalTime()); }
            else { ScreenMessages.PostScreenMessage("The lifter starts from the ground, or from orbit if it has flown before", 4); return; }
            Events[nameof(Launch)].active = false; Events[nameof(Stop)].active = true;
        }
        [KSPEvent(guiActive = true, guiName = "Stop the autopilot", active = false)]
        public void Stop() { flying = false; Quiet(); Tie(null); state = "Hand control"; phase = "Ready"; brain.phase = LifterPhase.Ready; Events[nameof(Launch)].active = true; Events[nameof(Stop)].active = false; Hands(true); }
        [KSPAction("Launch and come back")] public void LaunchAction(KSPActionParam p) => Launch();
        [KSPEvent(guiActive = true, guiActiveEditor = true, guiName = "Legs")] public void ToggleLegs() { legsWant = legsWant == 1 ? 0 : 1; if (!isFlight) { legs = legsWant; Show(); } }
        [KSPEvent(guiActive = true, guiActiveEditor = true, guiName = "Bay doors")] public void ToggleDoors() { doorsWant = doorsWant == 1 ? 0 : 1; if (!isFlight) { doors = doorsWant; Show(); } }
        int doorsWant;

        void Hands(bool manual) { foreach (var e in new[] { centre, pair, four }) if (e != null) { e.independentThrottle = !manual; e.independentThrottlePercentage = 0; } }
        void Quiet() { foreach (var e in new[] { centre, pair, four }) if (e != null) e.independentThrottlePercentage = 0; }
        float Most(ModuleEngines e) => e == null ? 0 : e.maxThrust * e.atmosphereCurve.Evaluate((float)(vessel.staticPressurekPa / 101.325)) / e.atmosphereCurve.Evaluate(0);

        public override void OnUpdate()
        {
            if (!isFlight) return; float dt = TimeWarp.deltaTime; bool moved = false;
            void To(ref float x, float w, float time) { if (x == w) return; x = Mathf.MoveTowards(x, w, dt / time); moved = true; }
            int wantFins = flying && order.fins ? 1 : 0; To(ref legs, legsWant, 4); To(ref fins, wantFins, 3); To(ref doors, doorsWant, 8); if (moved) Show();
        }

        public void FixedUpdate()
        {
            if (!isFlight || vessel == null || part.State == PartStates.DEAD) return; var load = Payload; if (load != null) load.ShieldedFromAirstream = doors < .05f;
            if (released != null && Time.time - releasedAt > 34) { Touching(true); released = null; }
            if (!flying) return; if (part != vessel.rootPart && vessel.FindPartModuleImplementing<ModuleELESatLifter>() != this) return;
            var b = vessel.mainBody; if (b != FlightGlobals.GetHomeBody()) { Stop(); return; }
            Tie(vessel); var env = SpaceUtil.Env(b); brain.env = env; double now = Planetarium.GetUniversalTime(), m = vessel.totalMass, dt = TimeWarp.fixedDeltaTime;
            brain.home = b.GetWorldSurfacePosition(homeLat, homeLon, homeAlt) - b.position; brain.homeH = homeAlt; brain.dry = dryMass + (load != null ? load.mass + load.GetResourceMass() : 0); if (brain.thrustCentre <= 0) brain.thrustCentre = 330;
            if (!vessel.packed)
            {
                float a = Most(centre), c = Most(pair), d = Most(four); if (a > 1) { brain.thrustCentre = a; isp = centre.atmosphereCurve.Evaluate(0) * .985; } if (c > 1) brain.thrustPair = c; if (d > 1) brain.thrustRing = d; brain.isp = isp;
                brain.given = (Push(centre) + Push(pair) + Push(four)) / m; brain.landed = legs > .9f && (vessel.Landed || part.GroundContact); double drag = part.dragScalar; if (order.fins && !vessel.Landed) { brain.LearnDrag(drag / m); learnt = brain.drag; }
            }
            var pos = vessel.CoMD - b.position; var vel = vessel.obt_velocity; order = brain.Step(now, pos, vel, m, dt); state = brain.note; phase = brain.phase.ToString();
            if (brain.phase == LifterPhase.Down) { Stop(); state = brain.note; legsWant = 1; vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, true); ScreenMessages.PostScreenMessage($"{vessel.vesselName}: {brain.note}", 6); return; }
            bool up = vessel.altitude - homeAlt > 60 && brain.phase == LifterPhase.Ascent; if (up) legsWant = 0; if (order.legs) legsWant = 1; if (order.release) doorsWant = 1; if (order.shut && released == null) doorsWant = 0;
            if (order.release && doors >= 1 && !vessel.packed) { if (load != null) Release(load); brain.payload = Payload != null || (released != null && Time.time - releasedAt < 20); }
            if (vessel.packed) { Quiet(); } else Engines(m);
            if (order.warp > 5 && warpForMe && vessel.isActiveVessel && !HighLogic.LoadedSceneIsEditor && TimeWarp.CurrentRateIndex == 0 && now > warpAsked + 4 && released == null && doors == 0 && vessel.altitude > b.atmosphereDepth) { warpAsked = now; Quiet(); TimeWarp.fetch.WarpTo(now + order.warp); }
        }
        static float Push(ModuleEngines e) => e != null && e.EngineIgnited ? e.finalThrust : 0;

        void Engines(double m)
        {
            foreach (var e in new[] { centre, pair, four }) if (e != null && !e.EngineIgnited) { e.Activate(); }
            Hands(false); if (TimeWarp.CurrentRateIndex > 0 && TimeWarp.WarpMode == TimeWarp.Modes.HIGH) return;
            float ang = Vector3.Angle(part.transform.up, order.nose), lim = vessel.dynamicPressurekPa > 1 ? 45 : 20; if (order.accel <= 0 || (ang > lim && brain.phase != LifterPhase.Landing)) return;
            double most = (order.centre ? brain.thrustCentre : 0) + (order.pair ? brain.thrustPair : 0) + (order.ring ? brain.thrustRing : 0); if (most <= 0) return; float t = Mathf.Clamp((float)(order.accel * m / most), minThrottle, 1) * 100;
            if (order.centre) centre.independentThrottlePercentage = t; if (order.pair && pair != null) pair.independentThrottlePercentage = t; if (order.ring && four != null) four.independentThrottlePercentage = t;
        }

        /// <summary>Turns the hull to the wanted direction: speed of turning by what the engines, jets and fins can really stop again.</summary>
        void Steer(FlightCtrlState c)
        {
            if (!flying || vessel.packed || part.Rigidbody == null) return; var tr = vessel.ReferenceTransform; if (Time.time >= nextLook) { nextLook = Time.time + .2f; Authority(); }
            Vector3 nose = part.transform.up, want = order.nose; float ang = Vector3.Angle(nose, want) * Mathf.Deg2Rad; var axis = Vector3.Cross(nose, want); if (axis.sqrMagnitude < 1e-8f) axis = ang > 1 ? tr.right : Vector3.zero; axis.Normalize();
            Vector3 I = vessel.MOI; float can = Mathf.Max(.01f, Mathf.Min(authority.x / Mathf.Max(I.x, 1), authority.z / Mathf.Max(I.z, 1))); float rate = Mathf.Min(turnRate * Mathf.Deg2Rad, Mathf.Sqrt(can * ang), ang * 1.6f); var err = axis * rate - part.Rigidbody.angularVelocity; var l = Quaternion.Inverse(tr.rotation) * err * 3f;
            c.pitch = Mathf.Clamp(-l.x * I.x / Mathf.Max(authority.x, .1f), -1, 1); c.roll = Mathf.Clamp(-l.y * I.y / Mathf.Max(authority.y, .1f), -1, 1); c.yaw = Mathf.Clamp(-l.z * I.z / Mathf.Max(authority.z, .1f), -1, 1); c.mainThrottle = 0;
            if (fins > .9f) { float k = (float)vessel.dynamicPressurekPa * finTorque; part.Rigidbody.AddTorque(tr.rotation * new Vector3(-c.pitch, -c.roll * .3f, -c.yaw) * k); }
        }
        void Authority() { var s = Vector3.zero; foreach (var q in torque) { q.GetPotentialTorque(out var a, out var b); s += Vector3.Min(new Vector3(Mathf.Abs(a.x), Mathf.Abs(a.y), Mathf.Abs(a.z)), new Vector3(Mathf.Abs(b.x), Mathf.Abs(b.y), Mathf.Abs(b.z))); } if (fins > .9f) { float k = (float)vessel.dynamicPressurekPa * finTorque; s += new Vector3(k, k * .3f, k); } authority = s; if (!vessel.ActionGroups[KSPActionGroup.RCS] && vessel.altitude > 25000) vessel.ActionGroups.SetGroup(KSPActionGroup.RCS, true); vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, false); }

        /// <summary>Springs push the satellite out sideways through the open door; for a moment the two cannot touch, so it never snags.</summary>
        void Release(Part p)
        {
            var side = part.transform.right; mine = part.GetComponentsInChildren<Collider>(); theirs = p.GetComponentsInChildren<Collider>(); var sat = p.FindModuleImplementing<ModuleELESatellite>(); sat?.Free(this);
            p.decouple(); released = p; releasedAt = Time.time; Touching(false); p.ShieldedFromAirstream = false;
            if (p.Rigidbody != null) p.Rigidbody.AddForce(side * pushSpeed, ForceMode.VelocityChange); part.Rigidbody.AddForce(-side * pushSpeed * p.mass / Mathf.Max(part.mass, 1), ForceMode.VelocityChange); part.PlayReleaseSound();
        }
        void Touching(bool on) { if (mine == null || theirs == null) return; foreach (var a in mine) foreach (var b in theirs) if (a != null && b != null && !a.isTrigger && !b.isTrigger) Physics.IgnoreCollision(a, b, !on); }

        public override string GetInfo() => "Flies itself to the chosen orbit, lets go of the satellite and lands back where it started.\n\nUp to 400 km it delivers to the final orbit. Higher, it leaves the satellite on a transfer orbit and the satellite's own motor makes the last burn.\n\nStay with the lifter until it is down: a craft you leave behind in the air is not flown.";
    }
    static class ReleaseSound { public static void PlayReleaseSound(this Part p) { var c = GameDatabase.Instance.GetAudioClip("Squad/Sounds/sound_decoupler_fire"); if (c != null) AudioSource.PlayClipAtPoint(c, p.transform.position, GameSettings.SHIP_VOLUME * .5f); } }
}
