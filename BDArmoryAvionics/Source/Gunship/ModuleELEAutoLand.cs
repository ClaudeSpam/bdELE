using System.Collections.Generic;
using UnityEngine;
using BDArmory.Control;

namespace BDArmory.Avionics
{
    /// <summary>
    /// The heavy helicopter's hand on the stick for the last hundred metres: finds level ground with room for the rotor, comes down on it straight and slowly,
    /// or lowers what hangs on the hook until it stands, lets it go and rises clear. The pilot's own stick always takes over again.
    /// </summary>
    public class ModuleELEAutoLand : PartModule
    {
        public enum Step { Off, Stop, Over, Down, Settle, LowerOver, Lower, Slack, Clear }
        [KSPField] public float room = 11.5f, search = 60f, steepest = 6f;      // rotor radius with a margin, how far it looks for a place, degrees
        [KSPField(guiActive = true, guiName = "Landing")] public string status = "Off";
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Pilot sent to a place"), UI_Toggle(disabledText = "Hovers there", enabledText = "Lands there")] public bool landThere;
        public Step Now { get; private set; } public bool Active => Now != Step.Off; public Vector3d Spot => vessel.mainBody.GetWorldSurfacePosition(spot.x, spot.y, spot.z);
        ModuleELEGunship ship; ModuleELESling sling; ModuleELEGunshipAI pilot; Vector3d spot; double hold; float since; bool shutDown; Vector3 face, faceLocal; Vector3d sentTo; bool sentDone;
        const int Solid = (1 << 0) | (1 << 15) | (1 << 19); readonly RaycastHit[] hits = new RaycastHit[32];
        static void Say(string s) => ScreenMessages.PostScreenMessage(s, 4f, ScreenMessageStyle.UPPER_CENTER);

        public override void OnStart(StartState s) { ship = part.FindModuleImplementing<ModuleELEGunship>(); sling = part.FindModuleImplementing<ModuleELESling>(); pilot = part.FindModuleImplementing<ModuleELEGunshipAI>(); Labels(); }
        void Labels() { Events[nameof(LandHere)].guiName = Active ? "Stop, hover here" : "Land here"; Events[nameof(SetDown)].active = !Active && sling != null && sling.Hung != null; }

        [KSPEvent(guiActive = true, guiName = "Land here")] public void LandHere() { if (Active) End("Stopped"); else Begin(false); }
        [KSPAction("Land here / stop landing")] public void LandAction(KSPActionParam p) => LandHere();
        [KSPEvent(guiActive = true, guiName = "Set the load down")] public void SetDown() { if (!Active) BeginLoad(); }
        [KSPAction("Set the load down")] public void SetDownAction(KSPActionParam p) => SetDown();

        /// <summary>Starts a landing. off: engines stop once it stands.</summary>
        public bool Begin(bool off)
        {
            if (ship == null || vessel.packed || ship.OnGround || Active) return false; if (!ship.running && ship.rpm < .8f) return false;
            if (sling != null && sling.Hung != null) { Say("Setting the load down first"); return BeginLoad(); }
            shutDown = off; Start(Step.Stop); return true;
        }
        bool BeginLoad() { if (sling == null || sling.Hung == null || sling.Hung.LandedOrSplashed || vessel.packed) return false; Start(Step.LowerOver); return true; }
        void Start(Step s) { Go(s); hold = vessel.altitude; faceLocal = vessel.mainBody.transform.InverseTransformDirection(Vector3.ProjectOnPlane(part.transform.up, vessel.upAxis)); if (vessel.ActionGroups[KSPActionGroup.Brakes]) vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, false); Labels(); }
        void Go(Step s) { Now = s; since = Time.fixedTime; }
        public void End(string why) { Now = Step.Off; status = why; if (ship != null) ship.lander = null; Labels(); }
        float For => Time.fixedTime - since;

        /// <summary>The first solid thing under a point that is neither this helicopter nor its load.</summary>
        bool Down(Vector3 from, float reach, out RaycastHit best)
        {
            best = default; float near = float.MaxValue; int n = Physics.RaycastNonAlloc(from, -(Vector3)vessel.upAxis, hits, reach, Solid, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) { if (hits[i].distance >= near) continue; var p = hits[i].collider.GetComponentInParent<Part>(); if (p != null && (p.vessel == vessel || sling != null && p.vessel == sling.Hung)) continue; best = hits[i]; near = hits[i].distance; }
            return near < float.MaxValue;
        }
        /// <summary>How bad a place is: steepness in degrees; infinite when something is in the way of rotor, tail or wheels.</summary>
        float Judge(Vector3 at, Vector3 up, Vector3 fwd, out Vector3 ground)
        {
            ground = at; if (!Down(at, 600f, out var mid)) return float.PositiveInfinity; ground = mid.point; if (FlightGlobals.getAltitudeAtPos(ground) < .3) return float.PositiveInfinity;
            var body = mid.rigidbody; if (body != null && body.GetComponentInParent<Part>() is Part q && !q.vessel.LandedOrSplashed) return float.PositiveInfinity;
            Vector3 right = Vector3.Cross(up, fwd); float h0 = Vector3.Dot(ground, up); Vector3 nose = default, r = default, l = default;
            for (int i = 0; i < 3; i++) { Vector3 o = i == 0 ? fwd * 6.75f : fwd * -1.75f + right * (i == 1 ? 2.2f : -2.2f); if (!Down(at + o, 600f, out var h)) return float.PositiveInfinity; if (Mathf.Abs(Vector3.Dot(h.point, up) - h0) > 1.6f) return float.PositiveInfinity; if (i == 0) nose = h.point; else if (i == 1) r = h.point; else l = h.point; }
            Vector3 n = Vector3.Cross(r - nose, l - nose); float worst = Vector3.Angle(Vector3.Dot(n, up) < 0f ? -n : n, up);
            for (int i = 0; i < 12; i++) { if (!Down(at + Quaternion.AngleAxis(i * 30f, up) * fwd * room, 600f, out var h)) return float.PositiveInfinity; if (Vector3.Dot(h.point, up) - h0 > 2.2f) return float.PositiveInfinity; }      // the rim of the rotor
            if (!Down(at - fwd * 14f, 600f, out var t) || Vector3.Dot(t.point, up) - h0 > 2.2f) return float.PositiveInfinity;      // the tail
            return worst;
        }
        bool Pick()
        {
            Vector3 up = vessel.upAxis, f = Vector3.ProjectOnPlane(part.transform.up, up).normalized, c = part.transform.position, best = default; float score = float.PositiveInfinity;
            for (float r = 0f; r <= search; r += 10f) for (int k = 0; k < (r == 0f ? 1 : 10); k++)
                {
                    float s = Judge(c + Quaternion.AngleAxis(k * 36f + r * 1.7f, up) * f * r, up, f, out var g); if (s > steepest) continue; s = Mathf.Max(0f, s - 1.5f) * 6f + r; if (s < score) { score = s; best = g; }
                }
            if (float.IsInfinity(score)) return false; vessel.mainBody.GetLatLonAlt(best, out double la, out double lo, out double al); spot = new Vector3d(la, lo, al); return true;
        }

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || ship == null) return; if (vessel.packed) { if (Active) End("Stopped"); return; }
            if (!Active) { Watch(); if (Events[nameof(SetDown)].active != (sling != null && sling.Hung != null && !sling.Hung.LandedOrSplashed)) Events[nameof(SetDown)].active = !Events[nameof(SetDown)].active; return; }
            if (vessel.isActiveVessel && (pilot == null || !pilot.pilotEnabled)) { var c = vessel.ctrlState; if (Mathf.Abs(c.pitch) > .3f || Mathf.Abs(c.yaw) > .3f || GameSettings.THROTTLE_UP.GetKeyDown() && InputLockManager.IsUnlocked(ControlTypes.THROTTLE)) { End("You have it"); return; } }
            if (ship.Rotor == null) { End("No rotor"); return; }
            Vector3 up = vessel.upAxis, vel = vessel.srf_velocity, hv = Vector3.ProjectOnPlane(vel, up); face = vessel.mainBody.transform.TransformDirection(faceLocal); Vector3 want = Vector3.zero; float climb = Mathf.Clamp((float)(hold - vessel.altitude) * .8f, -3f, 3f), gap = ship.Gap;
            var load = sling != null ? sling.Hung : null;
            switch (Now)
            {
                case Step.Stop:
                    status = "Stopping"; if (hv.magnitude < 2.5f && ship.Lean < 8f || For > 25f) { if (Pick()) Go(Step.Over); else { End("No level ground here"); Say("No level ground with room for the rotor within " + search.ToString("0") + " m"); return; } }
                    break;
                case Step.Over:
                case Step.Down:
                {
                    Vector3 off = Vector3.ProjectOnPlane((Vector3)Spot - part.transform.position, up); float d = off.magnitude; want = off.normalized * Mathf.Min(12f, d * .45f); if (d < .15f) want = Vector3.zero;
                    if (Now == Step.Over) { status = $"Going over the place, {d:0} m"; if (d < 1.2f && hv.magnitude < .8f) Go(Step.Down); else if (For > 60f) { End("Could not get over the place"); return; } break; }
                    status = $"Coming down, {gap:0.0} m"; climb = d > 4f && gap > 5f ? 0f : -7f; if (gap < 1.2f) want *= .4f;     // the ship itself slows this with height
                    if (gap > 6f && gap < 40f && For > 1f && Time.fixedTime % 1f < Time.fixedDeltaTime && Judge(part.transform.position + up * 2f, up, Vector3.ProjectOnPlane(part.transform.up, up).normalized, out _) > steepest + 4f) { hold = vessel.altitude + 6f; Go(Step.Stop); break; }        // someone drove in under it
                    if (ship.Settled) Go(Step.Settle);
                    break;
                }
                case Step.Settle:
                    status = "Down"; climb = -1f; if (!ship.Settled && For > 1f && gap > 1f) { End("Off the ground again"); return; }
                    if (For > 2f) { vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, true); if (shutDown) { ship.Stop(); pilot?.DeactivatePilot(); } End("Landed"); return; }
                    break;
                case Step.LowerOver:
                    if (load == null) { End("Nothing on the hook"); return; } status = "Steadying the load"; Vector3 swing = Vector3.ProjectOnPlane((Vector3)(load.srf_velocity - vessel.srf_velocity), up); if (hv.magnitude < .7f && swing.magnitude < .8f && For > 1f || For > 25f) Go(Step.Lower);
                    break;
                case Step.Lower:
                {
                    if (load == null) { End("Nothing on the hook"); return; } float under = sling.LoadGap; status = $"Lowering the load, {under:0.0} m"; climb = -Mathf.Clamp(.3f + under * .35f, .3f, 5f); if (load.LandedOrSplashed || under < .03f) { hold = vessel.altitude - .8; Go(Step.Slack); }
                    if (gap < 1.5f) { hold = vessel.altitude; End("The cable is too short to set it down"); return; }
                    break;
                }
                case Step.Slack:
                    status = "Letting go"; climb = Mathf.Clamp((float)(hold - vessel.altitude) * .8f, -.6f, .6f); if (load == null || For > 1f && sling.Slack > .3f || For > 5f) { if (load != null) sling.Grab(); hold = vessel.altitude + 5; Go(Step.Clear); }
                    break;
                case Step.Clear: status = "Load is down"; if (hold - vessel.altitude < .8 || For > 10f) { End("Load is down"); return; } break;
            }
            ship.lander = this; ship.OrderLanding(want, climb, face);
        }

        /// <summary>A pilot sent to a place comes down there, if that is what was chosen.</summary>
        void Watch()
        {
            if (!landThere || pilot == null || !pilot.pilotEnabled || pilot.currentCommand != PilotCommands.FlyTo) { sentDone = false; return; } var goal = pilot.commandGPS; if (goal != sentTo) { sentTo = goal; sentDone = false; } if (sentDone || ship.OnGround) return;
            Vector3d p = vessel.mainBody.GetWorldSurfacePosition(goal.x, goal.y, goal.z); if (Vector3.ProjectOnPlane((Vector3)(p - vessel.CoMD), vessel.upAxis).magnitude < 25f && vessel.horizontalSrfSpeed < 4) { sentDone = true; if (sling != null && sling.Hung != null) BeginLoad(); else Begin(true); }
        }
    }
}
