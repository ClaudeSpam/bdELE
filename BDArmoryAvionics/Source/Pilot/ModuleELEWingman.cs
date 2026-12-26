using System.Collections.Generic;
using System.Linq;
using BDArmory.Control;
using BDArmory.Extensions;
using BDArmory.Weapons.Missiles;
using UnityEngine;

namespace BDArmory.Avionics
{
    public enum DroneOrder { Auto, Close, Attack, Cover, Scout, Home }

    /// <summary>
    /// The brain of an uncrewed wingman. The smart pilot flies, the tactician picks who shoots at whom; this decides what the drone is for right now:
    /// wait on the ground until its leader is up, take off after it, hold formation, break off when somebody comes near, get between the leader and whoever is on its tail,
    /// look ahead, come back when it strays, and go home when it is out of weapons or fuel. It knows only what the team's data link knows.
    /// </summary>
    public class ModuleELEWingman : PartModule
    {
        public static readonly List<ModuleELEWingman> All = new();
        [KSPField(isPersistant = true)] public DroneOrder order = DroneOrder.Auto;
        [KSPField(isPersistant = true)] public uint leadId;
        [KSPField(guiActive = true, guiName = "Drone")] public string note = "Waiting for a leader";
        public const float Near = 18000f, Leash = 25000f, Tail = 6000f, Ahead = 9000f;

        public Vessel Lead { get; private set; }
        public int Number { get; private set; } = 1;
        public bool Fighting { get; private set; }
        float next, foughtAt = -99f; bool home; Vessel prey;

        [KSPEvent(guiActive = true, guiName = "Drone orders")] public void Open() { PilotWindow.Show = true; PilotWindow.Drones(); }
        [KSPAction("Follow the leader")] public void ActClose(KSPActionParam p) => Give(DroneOrder.Close);
        [KSPAction("Fly by itself")] public void ActAuto(KSPActionParam p) => Give(DroneOrder.Auto);
        [KSPAction("Go home")] public void ActHome(KSPActionParam p) => Give(DroneOrder.Home);

        public override void OnStart(StartState state) { if (HighLogic.LoadedSceneIsFlight) { All.RemoveAll(m => m == null); All.Add(this); } }
        void OnDestroy() => All.Remove(this);

        public void Give(DroneOrder o) { order = o; next = 0; home = false; prey = null; foughtAt = -99f; }

        static MissileFire WM(Vessel v) => v != null ? v.ActiveController().WM : null;
        static bool SameSide(Vessel a, Vessel b) { var x = WM(a); var y = WM(b); return x == null || y == null || x.Team == null || y.Team == null || x.Team == y.Team; }

        /// <summary>The craft it flies with: the one it was given, or the nearest crewed aeroplane on its side, yours first.</summary>
        void FindLead()
        {
            if (Lead != null && Lead.loaded && Lead.persistentId == leadId) return;
            Lead = FlightGlobals.VesselsLoaded.FirstOrDefault(v => v.persistentId == leadId && leadId != 0);
            if (Lead != null) return;
            Lead = FlightGlobals.VesselsLoaded.Where(v => v != vessel && !v.isEVA && v.GetCrewCount() > 0 && SameSide(vessel, v) && SmartPilot.Of(v) is SmartPilot p && p.Flies)
                .OrderBy(v => (v == FlightGlobals.ActiveVessel ? 0 : 1e12) + (v.CoMD - vessel.CoMD).sqrMagnitude).FirstOrDefault();
            if (Lead != null) leadId = Lead.persistentId;
        }

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed || !FlightGlobals.ready || Time.time < next) return; next = Time.time + 1f;
            if (vessel.isActiveVessel && SmartPilot.Of(vessel)?.job == PilotJob.None && order == DroneOrder.Auto && !vessel.LandedOrSplashed) { note = "You are flying it"; return; }
            var p = SmartPilot.Of(vessel); if (p == null || !p.Flies) { note = "It needs wings and an engine"; return; }
            FindLead(); if (Lead != null) { var mates = All.Where(m => m != null && m.Lead == Lead).OrderBy(m => m.vessel.persistentId).ToList(); Number = Mathf.Max(1, mates.IndexOf(this) + 1); }
            var wm = WM(vessel); Think(p, wm);
        }

        void Think(SmartPilot p, MissileFire wm)
        {
            if (order == DroneOrder.Home || home) { if (vessel.LandedOrSplashed && p.job != PilotJob.Land) { note = "Home"; return; } Hold(wm); if (p.job != PilotJob.Land) p.Order(PilotJob.Land); note = "Going home"; return; }
            if (Lead == null) { note = "Waiting for a leader"; if (!vessel.LandedOrSplashed && p.job == PilotJob.None && !Fighting) p.Order(PilotJob.Cruise); return; }
            // refuelling and landing it decided on by itself come first
            if (p.job == PilotJob.Refuel || p.job == PilotJob.Land) { note = p.job == PilotJob.Refuel ? "Taking fuel" : "Landing"; return; }
            float far = (float)(Lead.CoMD - vessel.CoMD).magnitude;
            if (vessel.LandedOrSplashed) { Follow(p, wm); note = Lead.LandedOrSplashed ? "Ready, waiting for you to take off" : "Taking off after you"; return; }
            if (order != DroneOrder.Close && wm != null && !Armed(wm)) { if (order == DroneOrder.Auto) { home = Runways.Best(vessel, wm.Team) != null && Fighting; } if (Fighting) { Fighting = false; note = "Out of weapons"; if (home) return; } }
            if (order == DroneOrder.Close) { Follow(p, wm); note = $"On your wing, {far / 1000f:F1} km"; return; }

            var foe = wm != null && Armed(wm) ? Pick(wm, far) : null;
            if (foe != null)
            {
                foughtAt = Time.time; Fighting = true; if (p.job != PilotJob.None) p.Order(PilotJob.None); var ai = AirOps.PilotOf(vessel); if (ai != null && !ai.pilotEnabled) ai.ActivatePilot(); ai?.ReleaseCommand(false);
                if (!wm.guardMode) wm.ToggleGuardMode(); if (prey != foe.vessel) { prey = foe.vessel; if (foe.targetInfo != null) wm.SetOverrideTarget(foe.targetInfo); }
                note = OnTail(foe) ? $"Shielding you from {foe.Name}" : $"Fighting {foe.Name}"; return;
            }
            if (Fighting && Time.time - foughtAt < 6f && far < Leash) return;
            Fighting = false; prey = null;
            if (order == DroneOrder.Scout && !Lead.LandedOrSplashed)
            {
                // its radar looks, yours can stay off: what it sees comes over the data link
                Vector3 up = vessel.upAxis, dir = Vector3.ProjectOnPlane(Lead.srf_velocity, up).normalized, spot = Lead.CoM + dir * Ahead + Vector3.Cross(up, dir) * ((Number % 2 == 0 ? -1 : 1) * 2500f * ((Number + 1) / 2)), to = Vector3.ProjectOnPlane(spot - vessel.CoM, up);
                if (p.job != PilotJob.Cruise) p.Order(PilotJob.Cruise); Vector3 north = Vector3.ProjectOnPlane((Vector3)(vessel.mainBody.position + vessel.mainBody.transform.up * (float)vessel.mainBody.Radius) - vessel.CoM, up).normalized;
                float ahead = Vector3.Dot(to, dir); Vector3 aim = to.magnitude > 1500f ? to : dir * 4000f + to; p.heading = Mathf.Repeat(Vector3.SignedAngle(north, aim, up), 360f); p.altitude = Mathf.Max(600f, (float)Lead.altitude + 300f); p.speed = Mathf.Clamp((float)Lead.srfSpeed + ahead * 0.02f, 110f, 300f);
                if (wm != null) foreach (var r in wm.radars) if (r != null && !r.radarEnabled && r.canScan) r.EnableRadar(); Hold(wm); note = $"Looking ahead, {far / 1000f:F1} km out"; return;
            }
            Follow(p, wm); note = far > 1500f ? $"Coming back to you, {far / 1000f:F1} km" : order == DroneOrder.Cover ? "Covering you" : "On your wing";
        }

        void Follow(SmartPilot p, MissileFire wm)
        {
            Fighting = false; prey = null; Hold(wm); if (p.job == PilotJob.Formation && p.lead == Lead) { p.slot = Number; return; }
            p.slot = Number; p.Order(PilotJob.Formation, Lead); p.slot = Number;
        }
        /// <summary>Weapons off while it follows: it shoots when it is sent, or when someone is a threat.</summary>
        static void Hold(MissileFire wm) { if (wm != null && wm.guardMode) wm.ToggleGuardMode(); }
        static bool Armed(MissileFire wm) => wm.Ready();

        /// <summary>Is this one behind the leader with its nose on it?</summary>
        bool OnTail(NetTrack t)
        {
            if (Lead == null || t.vessel == null) return false; Vector3 to = Lead.CoM - t.vessel.CoM; float d = to.magnitude; if (d > Tail) return false;
            return WM(t.vessel)?.currentTarget?.Vessel == Lead || Vector3.Angle(t.vessel.srf_velocity, to) < 25f && Vector3.Dot(((Vector3)Lead.srf_velocity).normalized, to / Mathf.Max(1f, d)) > 0f;
        }

        NetTrack Pick(MissileFire wm, float far)
        {
            var net = DataLinkNetwork.For(wm.Team); if (net == null) return null; var mine = WM(Lead)?.currentTarget?.Vessel ?? AvionicsContacts.Selected?.vessel; NetTrack best = null; float top = 0;
            if (far > Leash && order != DroneOrder.Attack) return null;
            foreach (var t in net.tracks.Values)
            {
                if (!t.hostile || t.isMissile || t.vessel == null || t.targetInfo == null) continue; bool air = !t.vessel.LandedOrSplashed, tail = air && OnTail(t); float toLead = (float)(t.vessel.CoMD - Lead.CoMD).magnitude, toMe = (float)(t.vessel.CoMD - vessel.CoMD).magnitude;
                if (order == DroneOrder.Attack) { if (t.vessel != mine) continue; }
                else if (order == DroneOrder.Cover) { if (!tail && !(air && toLead < Tail)) continue; }
                else if (!air || toLead > Near && !tail) continue;
                float s = 1e4f / Mathf.Max(500f, toMe); if (tail) s *= 6f; if (t.vessel == prey) s *= 1.5f; if (t.vessel == mine && order != DroneOrder.Attack) s *= .6f;       // you have that one already
                s /= 1f + All.Count(m => m != null && m != this && m.prey == t.vessel) * (tail ? .3f : 1.2f); if (s > top) { top = s; best = t; }
            }
            return best;
        }
    }
}
