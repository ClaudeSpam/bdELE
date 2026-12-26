using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using BDArmory.Control;
using BDArmory.Extensions;
using BDArmory.Weapons.Missiles;
using HarmonyLib;
using UnityEngine;

namespace BDArmory.Avionics
{
    public enum PilotJob { None, TakeOff, Cruise, Land, Formation, Refuel, Tanker, Taxi, Route, Station }

    /// <summary>The player's choices for every smart pilot.</summary>
    public static class PilotSettings
    {
        public static bool On = true, AutoRefuel = true, AutoLand = true, AutoTaxi = true, GoodShots = true, Dogfight = true, Evade = true, LooseWhenHeavy = true, Scramble = true, Resupply = true, WarBases = true, QuickTurn = true;
        public static int Shape = 0; public static float Gap = 0f, Step = 2f, Bingo = 0.2f; public static bool BankWithLeader = false;      // gap 0 = from the size of the aeroplanes
        static string PathOf => Path.Combine(KSPUtil.ApplicationRootPath, "GameData/BDArmoryAvionics/PluginData/Pilot/settings.cfg");
        static bool loaded;
        public static void Load()
        {
            if (loaded) return; loaded = true; try
            {
                if (!File.Exists(PathOf)) return; var n = ConfigNode.Load(PathOf);
                foreach (var f in typeof(PilotSettings).GetFields(BindingFlags.Static | BindingFlags.Public)) { string s = n.GetValue(f.Name); if (s == null) continue; if (f.FieldType == typeof(bool) && bool.TryParse(s, out bool b)) f.SetValue(null, b); else if (f.FieldType == typeof(int) && int.TryParse(s, out int i)) f.SetValue(null, i); else if (f.FieldType == typeof(float) && float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float x)) f.SetValue(null, x); }
                Shape = Mathf.Clamp(Shape, 0, Enum.GetNames(typeof(FormationShape)).Length - 1);
            }
            catch (Exception e) { Debug.LogWarning($"[ELE Pilot] settings: {e.Message}"); }
        }
        public static void Save()
        {
            try { Directory.CreateDirectory(Path.GetDirectoryName(PathOf)); var n = new ConfigNode(); foreach (var f in typeof(PilotSettings).GetFields(BindingFlags.Static | BindingFlags.Public)) n.AddValue(f.Name, Convert.ToString(f.GetValue(null), CultureInfo.InvariantCulture)); n.Save(PathOf); } catch (Exception e) { Debug.LogWarning($"[ELE Pilot] settings: {e.Message}"); }
        }
    }

    /// <summary>
    /// One pilot for any aeroplane, with or without a BDArmory AI part. It looks at the craft, knows from its wings, engines, wheels and controls how to fly it,
    /// and gets better at it while flying. The brains (PilotCore, PilotAirport, PilotFormation, PilotFight) know nothing of KSP; this class feeds them and moves the stick.
    /// </summary>
    public partial class SmartPilot : VesselModule
    {
        static readonly Dictionary<Vessel, SmartPilot> all = new();
        public static SmartPilot Of(Vessel v) => v != null && all.TryGetValue(v, out var p) ? p : null;
        public static IEnumerable<SmartPilot> Everyone => all.Values;

        /// <summary>This one plane is left to BDArmory's own pilot.</summary>
        public bool off;
        /// <summary>On standby because it landed, not because the player asked for standby.</summary>
        public bool parked;
        public Airframe a; public readonly FlightCore core = new(); public readonly AirportOps air = new(); public readonly FormationOps form = new(); public readonly Dogfight fight = new(); public readonly PilotSense s = new(); public readonly PilotOut o = new();
        public PilotJob job; public string status = ""; public Vessel lead; public int slot = 1; public float heading, altitude, speed; public Runway runway;
        bool hooked, ab, busyTrim, flying, landed; float gearT, scanT, thrustRatio = 1f, override_, elevT, elev, fuelT, fuel = 1f, noticed, aimT, holdT, abT; Vector3 lastVel, lastAim, aimRate; int lastFrame = -1;
        readonly List<Vector3d> route = new(); int routeFor; Runway strip; Vector3 stripDir; Vector3d stripAt; bool ownStrip;

        public override Activation GetActivation() => Activation.LoadedVessels;
        public override bool ShouldBeActive() => HighLogic.LoadedSceneIsFlight && vessel != null && vessel.loaded;
        public override void OnLoadVessel() { PilotSettings.Load(); all[vessel] = this; }
        public override void OnUnloadVessel() => Gone();
        void OnDestroy() => Gone();
        void Gone() { if (vessel == null) return; if (hooked) { vessel.OnFlyByWire -= Fly; hooked = false; } if (a != null && a.hours > 0.01f && vessel.parts.Count > 0) AirframeScan.Save(vessel, a); all.Remove(vessel); }

        BDModulePilotAI AI => AirOps.PilotOf(vessel);
        public bool Flies { get { if (a == null) Look(); return a != null && a.liftSlope > 1.6f && vessel.FindPartModuleImplementing<ModuleEngines>() != null && !vessel.isEVA; } }
        public void Look() { if (vessel == null || vessel.packed || vessel.parts.Count < 1 || vessel.isEVA) return; a = AirframeScan.Scan(vessel); core.Reset(); }

        // ---------------- orders ----------------
        public bool Order(PilotJob j, Vessel with = null)
        {
            if (!Flies) { Say("This craft has no wings or no engine"); return false; }
            if (j != PilotJob.None && ModuleELETug.Holds(vessel)) { if (vessel == FlightGlobals.ActiveVessel) Say("The plane is on a tug: let it go first"); return false; }
            if (j != PilotJob.None && !PilotSettings.On) PilotSettings.On = true;
            if (parked && j != PilotJob.None && j != PilotJob.Taxi) { parked = false; var sb = AI; if (sb != null) sb.standbyMode = false; }
            job = j; lead = with ?? lead; form.Reset(); route.Clear(); routeFor = 0; strip = null; ownStrip = false; entered = false; GroundControl.Gone(vessel); air.phase = ""; core.Reset(); holdT = 0; var ai = AI;
            if (j == PilotJob.None) { Release(); if (AirOps.OpFor(vessel) != null) AirOps.Cancel(vessel); status = ""; return true; }
            if (j != PilotJob.Taxi) Engines();
            if (j == PilotJob.Land) { runway = Runways.Best(vessel, vessel.ActiveController().WM?.Team); if (runway == null) { Say("No runway known here: draw one in the Airfields window"); job = PilotJob.None; return false; } PickEnd(); if (ai != null) { AirOps.StartLanding(vessel); var op = AirOps.OpFor(vessel); if (op != null) op.runway = runway; } else ATC.Request(vessel, runway); air.BeginLanding(); told = false; }
            if (j == PilotJob.Cruise || j == PilotJob.Tanker || j == PilotJob.Route || j == PilotJob.Station) { heading = Heading(); altitude = Mathf.Max((float)vessel.altitude, Ground() + 300f); speed = Mathf.Clamp((float)vessel.srfSpeed, a.Stall(1.1f, (float)vessel.totalMass, 9.81f) * 1.5f, 260f); }
            if (j == PilotJob.Tanker) { AccessTools.Method(typeof(AirOps), "DeployTanker").Invoke(null, new object[] { vessel }); }
            if (j == PilotJob.Refuel) { lead = with ?? Tankers(vessel).FirstOrDefault(); if (lead == null) { Say("No tanker near that fits this aircraft"); job = PilotJob.None; return false; } var t = Of(lead); if (t != null && t.job == PilotJob.None && lead != FlightGlobals.ActiveVessel && !lead.LandedOrSplashed && t.Flies) { t.Order(PilotJob.Tanker); } fuelT = 0; startPress = 0; }
            if (j == PilotJob.Formation && lead == null) { Say("Pick a leader first"); job = PilotJob.None; return false; }
            if (ai != null && !ai.pilotEnabled && j != PilotJob.None) ai.ActivatePilot();
            Hook(true); return true;
        }
        bool told; float startPress;
        static void Say(string t) => ScreenMessages.PostScreenMessage(t, 4f, ScreenMessageStyle.UPPER_CENTER);
        void Hook(bool on) { if (on == hooked) return; hooked = on; if (on) vessel.OnFlyByWire += Fly; else vessel.OnFlyByWire -= Fly; }
        void Engines() { foreach (var e in vessel.FindPartModulesImplementing<ModuleEngines>()) if (!e.EngineIgnited && e.isEnabled && !e.engineShutdown && (e.part.FindModuleImplementing<MultiModeEngine>() == null || e.part.FindModuleImplementing<MultiModeEngine>().runningPrimary == (e.engineID == e.part.FindModuleImplementing<MultiModeEngine>().primaryEngineID))) e.Activate(); }

        /// <summary>Tankers in the air that this craft can take fuel from, nearest first.</summary>
        public static IEnumerable<Vessel> Tankers(Vessel v)
        {
            bool port = v.FindPartModuleImplementing<ModuleELEReceiver>() != null, probe = !port && v.parts.Any(p => ELERefuel.Find(p, "FuelProbe") != null); if (!port && !probe) return Enumerable.Empty<Vessel>(); var team = v.ActiveController().WM?.Team;
            return FlightGlobals.VesselsLoaded.Where(t => t != v && !t.LandedOrSplashed && (port ? ELERefuel.Boom(t) != null : t.parts.Any(p => ELERefuel.Find(p, "FuelDrogue") != null)) && (team == null || t.ActiveController().WM == null || t.ActiveController().WM.Team == team)).OrderBy(t => (t.CoMD - v.CoMD).sqrMagnitude);
        }
        public bool CanTakeFuel => vessel.FindPartModuleImplementing<ModuleELEReceiver>() != null || vessel.parts.Any(p => ELERefuel.Find(p, "FuelProbe") != null);
        public bool IsTanker => ELERefuel.Boom(vessel) != null || vessel.parts.Any(p => ELERefuel.Find(p, "FuelDrogue") != null);

        // ---------------- senses ----------------
        float Heading() { Vector3 f = Vector3.ProjectOnPlane(vessel.srfSpeed > 20 ? (Vector3)vessel.srf_velocity : vessel.ReferenceTransform.up, vessel.up), n = Vector3.ProjectOnPlane((Vector3)(vessel.mainBody.position + vessel.mainBody.transform.up * (float)vessel.mainBody.Radius) - vessel.CoM, vessel.up); return Mathf.Repeat(Vector3.SignedAngle(n, f, vessel.up), 360f); }
        Vector3 Course(float deg) { Vector3 up = vessel.up, n = Vector3.ProjectOnPlane((Vector3)(vessel.mainBody.position + vessel.mainBody.transform.up * (float)vessel.mainBody.Radius) - vessel.CoM, up).normalized; return Quaternion.AngleAxis(deg, up) * n; }
        float Ground() => Mathf.Max(0f, (float)vessel.mainBody.TerrainAltitude(vessel.latitude, vessel.longitude));
        void Sense()
        {
            if (lastFrame >= 0 && Mathf.Abs(Time.fixedTime - noticed) < 1e-4f) return; bool fresh = Time.fixedTime - noticed > 0.2f; noticed = Time.fixedTime; lastFrame = 1; var rt = vessel.ReferenceTransform;
            s.dt = Time.fixedDeltaTime; s.up = vessel.up; s.nose = rt.up; s.top = -rt.forward; s.right = rt.right; s.pos = vessel.CoM; s.vel = vessel.srf_velocity; s.V = (float)vessel.srfSpeed; s.g = (float)vessel.graviticAcceleration.magnitude; if (s.g < 0.1f) s.g = 9.81f;
            if (fresh) { lastVel = s.vel; s.acc = Vector3.zero; core.Reset(); } s.acc = Vector3.Lerp(s.acc, (s.vel - lastVel) / s.dt, 0.5f); lastVel = s.vel;
            s.rho = Mathf.Max(0.0001f, (float)vessel.atmDensity); s.q = (float)vessel.dynamicPressurekPa; s.mach = (float)vessel.mach; s.mass = (float)vessel.totalMass; s.alt = (float)vessel.altitude; s.agl = Mathf.Max(0f, (float)vessel.radarAltitude); s.ground = vessel.LandedOrSplashed;
            Vector3 w = vessel.angularVelocity; s.pr = -w.x; s.yr = -w.z; s.rr = -w.y;
            float now = 0, can = 0; foreach (var e in vessel.FindPartModulesImplementing<ModuleEngines>()) { if (!e.EngineIgnited || !e.isOperational || !e.isEnabled) continue; now += e.finalThrust; can += e.maxThrust * e.thrustPercentage * 0.01f; if (e.currentThrottle > 0.12f && e.maxThrust > 0) { float r = e.finalThrust / (e.currentThrottle * e.maxThrust * Mathf.Max(0.01f, e.thrustPercentage * 0.01f)); thrustRatio += (Mathf.Clamp(r, 0.03f, 2f) - thrustRatio) * 0.02f; } }
            s.thrust = now; s.maxThrust = Mathf.Max(0.1f, can * thrustRatio);
            if (!s.ground && s.V > a.topSpeed && Mathf.Abs(s.Climb) < 5f && s.V < 900f) a.topSpeed = s.V;
            if (s.ground && !landed && s.V < 5f && Time.time - scanT > 5f) { scanT = Time.time; AirframeScan.Wheels(vessel, a, s.pos, s.nose, s.top); }
            landed = s.ground; core.Observe(s, a);
        }

        // ---------------- flying without a BDArmory AI ----------------
        void Fly(FlightCtrlState c)
        {
            if (vessel == null || vessel.packed || job == PilotJob.None) return; var ai = AI; if (ai != null && ai.pilotEnabled) return;       // the AutoPilot patch calls us instead
            bool hand = vessel.isActiveVessel && Mathf.Max(Mathf.Abs(c.pitch - c.pitchTrim), Mathf.Abs(c.roll - c.rollTrim), Mathf.Abs(c.yaw - c.yawTrim)) > 0.4f && !vessel.ActionGroups[KSPActionGroup.SAS]; override_ = hand ? override_ + Time.fixedDeltaTime : 0;
            if (override_ > 0.25f) { override_ = 0; Say(mission != null ? "You have control, the mission waits" : "You have control"); Player(PilotJob.None); return; }
            Work(c, null);
        }

        /// <summary>One physics tick. True when this pilot flew it; false hands the tick to BDArmory's own logic, whose steering still comes through our flight core.</summary>
        public bool Work(FlightCtrlState c, BDModulePilotAI ai)
        {
            if (!PilotSettings.On || off || vessel.packed) return false; if (a == null) Look(); if (!Flies || s == null || vessel.atmDensity < 0.005) return false;
            Sense(); bool did; try { did = Decide(c, ai); } catch (Exception e) { Debug.LogError($"[ELE Pilot] {vessel.vesselName}: {e}"); job = PilotJob.None; Release(); return false; }
            if (did) { Trims(true); Apply(c, ai); if (ai != null) setStatus.Invoke(ai, new object[] { status }); } else if (ai != null) Trims(true);
            flying = did; if (AvionicsSettings.AirOpsTelemetry && Time.time > logT) { logT = Time.time + 1f; Debug.Log($"[ELE Pilot] {vessel.vesselName} {job} {air.phase} {status} | V {s.V:F0} agl {s.agl:F0} bank {s.Bank:F0} pitch {s.Pitch:F1} aoa {core.alpha * 57.3f:F1} G {core.load / 9.81f:F1} thr {o.throttle:F2} T {s.thrust:F0}/{s.maxThrust:F0} stick {o.pitch:F2} {o.yaw:F2} {o.roll:F2} err {form.error:F1} str {a.scale[0]:F2}/{a.scale[1]:F2}/{a.scale[2]:F2} lift {a.liftScale:F2} side {lastSide:F1} along {lastAlong:F0} h {lastH:F1}"); }
            return did;
        }
        float logT, lastSide, lastAlong, lastH;

        static readonly MethodInfo adjustThrottle = AccessTools.Method(typeof(BDModulePilotAI), "AdjustThrottle"), setStatus = AccessTools.Method(typeof(BDModulePilotAI), "SetStatus"), prepare = AccessTools.Method(typeof(AirOps), "Prepare"), avoidGround = AccessTools.Method(typeof(BDModulePilotAI), "FlyAvoidTerrain"), avoidOthers = AccessTools.Method(typeof(BDModulePilotAI), "FlyAvoidOthers");

        void Trims(bool take) { if (take == busyTrim) return; busyTrim = take; foreach (var t in vessel.FindPartModulesImplementing<ModuleELEAutoTrim>()) t.on = !take; }
        void Release() { Trims(false); Wheels(1f); Grip(false); Hook(false); if (flying && vessel.loaded) { if (vessel.isActiveVessel) FlightInputHandler.state.mainThrottle = o.throttle; if (!vessel.LandedOrSplashed) { Group(KSPActionGroup.Brakes, false); vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, true); } } flying = false; }
        // the brake key is all or nothing, and opens the airbrake too: how hard the wheels hold is set at the wheels, and given back afterwards
        readonly Dictionary<ModuleWheels.ModuleWheelBrakes, float> brakes = new(); float held = 1f, wheelsAt;
        void Wheels(float f)
        {
            if (f >= 1f) { if (brakes.Count > 0) { foreach (var k in brakes) if (k.Key != null) k.Key.brakeTweakable = k.Value; brakes.Clear(); } held = 1f; return; }
            if (brakes.Count == 0 || Time.time > wheelsAt) { wheelsAt = Time.time + 3f; foreach (var m in vessel.FindPartModulesImplementing<ModuleWheels.ModuleWheelBrakes>()) if (!brakes.ContainsKey(m)) brakes[m] = m.brakeTweakable; }
            held = f; foreach (var k in brakes) if (k.Key != null) k.Key.brakeTweakable = k.Value * f;
        }
        // grip in proportion: a braked main wheel has less left to hold the tail, and a steered nose wheel with full grip then swings a short aeroplane round
        readonly Dictionary<ModuleWheelBase, (bool auto, float f)> grips = new();
        void Grip(bool on)
        {
            if (on == grips.Count > 0) return;
            if (!on) { foreach (var k in grips) if (k.Key != null) { k.Key.autoFriction = k.Value.auto; k.Key.frictionMultiplier = k.Value.f; } grips.Clear(); return; }
            foreach (var m in vessel.FindPartModulesImplementing<ModuleWheelBase>()) { grips[m] = (m.autoFriction, m.frictionMultiplier); m.autoFriction = false; m.frictionMultiplier *= m.part.FindModuleImplementing<ModuleWheels.ModuleWheelSteering>() != null ? AirportOps.tNose : AirportOps.tMain; }
            Debug.Log($"[ELE Pilot] {vessel.vesselName}: wheel grip {string.Join(" / ", grips.Select(k => $"{k.Value.f:F2} to {k.Key.frictionMultiplier:F2}"))}");
        }
        void Group(KSPActionGroup g, bool on) { if (vessel.ActionGroups[g] != on) vessel.ActionGroups.SetGroup(g, on); }

        void Apply(FlightCtrlState c, BDModulePilotAI ai)
        {
            c.pitch = Mathf.Clamp(o.pitch, -1f, 1f); c.yaw = Mathf.Clamp(o.yaw, -1f, 1f); c.roll = Mathf.Clamp(o.roll, -1f, 1f); c.wheelSteer = s.ground ? o.steer : 0; Group(KSPActionGroup.SAS, false);
            bool want = a.armed && !s.ground && o.throttle > 0.97f && (fight.move != "" || air.phase == "climb") || a.armed && s.ground && o.throttle > 0.97f && air.phase != "" || !s.ground && o.throttle > 0.97f && job == PilotJob.Cruise && speed - vessel.srfSpeed > (ab ? 4 : 45); if (want != ab) { abT += s.dt; if (abT > 0.6f) { ab = want; abT = 0; } } else abT = 0;
            if (ai != null) adjustThrottle.Invoke(ai, new object[] { 400f, false, ab, ab, Mathf.Clamp01(o.throttle) }); else foreach (var m in vessel.FindPartModulesImplementing<MultiModeEngine>()) if (!m.autoSwitch && (a.armed || job == PilotJob.Cruise) && m.runningPrimary == ab && Time.time > modeT) { modeT = Time.time + 1f; m.ModeEvent(); }
            c.mainThrottle = Mathf.Clamp01(o.throttle); if (vessel.isActiveVessel) FlightInputHandler.state.mainThrottle = c.mainThrottle;
            Group(KSPActionGroup.Brakes, s.ground && o.brake || o.airbrake); Grip(s.ground && s.V > 9f && a.Agile); Wheels(s.ground ? o.brake ? Mathf.Clamp01(o.brakeForce) : 0f : 1f);
            bool gear = o.gear || s.ground; if (gear != vessel.ActionGroups[KSPActionGroup.Gear]) { gearT += s.dt; if (gearT > 0.8f) { gearT = 0; vessel.ActionGroups.SetGroup(KSPActionGroup.Gear, gear); } } else gearT = 0;
        }

        // ---------------- what to do now ----------------
        bool Decide(FlightCtrlState c, BDModulePilotAI ai)
        {
            var op = ai != null ? AirOps.OpFor(vessel) : null; var wm = ai != null ? ai.vessel.ActiveController().WM : null;
            // orders given through BDArmory, the command centre or the tower become ours
            if (op != null && job != PilotJob.Land && op.kind == AirOpKind.Landing) { runway = op.runway; job = PilotJob.Land; air.BeginLanding(); route.Clear(); routeFor = 0; told = false; }
            if (op != null && job != PilotJob.Refuel && op.kind == AirOpKind.Refuel) { lead = op.tanker; job = PilotJob.Refuel; form.Reset(); }
            if (op != null && job != PilotJob.Tanker && op.kind == AirOpKind.Tanker) { job = PilotJob.Tanker; heading = Heading(); altitude = (float)op.tankerAlt; speed = Mathf.Max(op.tankerSpeed, a.Stall(s.rho, s.mass, s.g) * 1.5f); }
            if (op == null && ai != null && job == PilotJob.Land && air.phase != "" && air.phase != "vacate" && routeFor != 3) { job = PilotJob.None; }                                  // cancelled elsewhere

            if (vessel.Splashed) return false;
            if (!s.ground && wm != null && PilotSettings.Evade && Missile(wm, ai)) { fight.floor = 120f; status = $"Evading: {fight.move}"; return true; }
            fight.move = s.ground ? "" : fight.move;
            switch (job)
            {
                case PilotJob.TakeOff: if (TakeOff(ai)) { job = PilotJob.None; if (ai == null) { Order(PilotJob.Cruise); altitude = (float)vessel.altitude + (a.Agile ? 1500f : 900f); speed = a.Stall(1.1f, s.mass, s.g) * 1.9f; } } return true;
                case PilotJob.Land: Landing(ai, op); return true;
                case PilotJob.Taxi: { status = "Taxiing"; if (Roll(runway != null ? 1 : 3)) { AirportOps.Stop(s, o); if (s.V < 0.5f) { job = PilotJob.None; Group(KSPActionGroup.Brakes, true); if (ai == null) Release(); } } return true; }
                case PilotJob.Refuel: Refuel(ai, op); return true;
                case PilotJob.Tanker: Track(); status = $"Tanker track {heading:F0}°, {speed:F0} m/s"; return true;
                case PilotJob.Cruise: Track(); status = $"Heading {heading:F0}°, {altitude:F0} m, {speed:F0} m/s"; return true;
                case PilotJob.Route: FlyRoute(); return true;
                case PilotJob.Station: FlyStation(); return true;
                case PilotJob.Formation: if (s.ground) { if (lead == null || lead.LandedOrSplashed) { AirportOps.Stop(s, o); status = "Waiting for the leader"; return true; } TakeOff(ai); return true; } Formation(lead, slot); return true;
            }
            if (ai == null) return false;
            fuelT -= s.dt; if (fuelT <= 0) { fuelT = 3f; fuel = Fuel(); Low(wm); }
            if (s.ground || ai.TakingOff)
            {
                if (vessel.mainBody.ocean && vessel.mainBody.TerrainAltitude(vessel.latitude, vessel.longitude, true) < -5) return false;                                       // on a ship: the deck crew's own launch
                if (ai.standbyMode && wm != null && wm.currentTarget == null) return false; if (TakeOff(ai)) { ai.TakingOff = false; air.phase = ""; strip = null; } return true;
            }
            if (ai.currentCommand == PilotCommands.Follow && ai.commandLeader != null && ai.commandLeader.vessel != null && !ai.commandLeader.vessel.LandedOrSplashed) { Formation(ai.commandLeader.vessel, ai.commandFollowIndex + 1); return true; }
            if (PilotSettings.Dogfight && ai.currentCommand == PilotCommands.Free && wm != null && wm.guardMode && Fight(c, ai, wm)) return true;
            fight.move = ""; return Loiter(c, ai, wm);
        }

        float Fuel() { double x = 0, m = 0; foreach (var p in vessel.parts) foreach (PartResource r in p.Resources) if (r.resourceName == "LiquidFuel") { x += r.amount; m += r.maxAmount; } return m > 0 ? (float)(x / m) : 1f; }
        void Low(MissileFire wm)
        {
            if (s.ground || job != PilotJob.None || fuel > PilotSettings.Bingo || fuel <= 0 || fight.defensive) return;
            if (PilotSettings.AutoRefuel && CanTakeFuel) { var t = Tankers(vessel).FirstOrDefault(); if (t != null && (t.CoMD - vessel.CoMD).magnitude < 80000) { Order(PilotJob.Refuel, t); return; } }
            if (PilotSettings.AutoLand && fuel < PilotSettings.Bingo * 0.7f && Runways.Best(vessel, wm?.Team) != null) Order(PilotJob.Land);
        }

        // ---------------- airport ----------------
        /// <summary>Which end to use: enough runway either way, and the shorter way round from here.</summary>
        void PickEnd()
        {
            if (runway == null || ATC.ActiveDirection(runway.name).HasValue) return; Vector3 d = Vector3.ProjectOnPlane((Vector3)(runway.B - runway.A), vessel.up).normalized, me = (Vector3)((runway.A + runway.B) * 0.5 - vessel.CoMD), v = Vector3.ProjectOnPlane(vessel.srf_velocity, vessel.up).normalized;
            float now = Vector3.Dot(me.normalized, d) * 1.5f + Vector3.Dot(v, d); if (AirfieldsScenario.ApproachFor(runway) == null && now < -0.3f) runway = runway.Reversed;
        }
        const int Scenery = 1 << 15;
        Strip StripOf(Runway r)
        {
            Vector3 A = r.A, B = r.B, up = vessel.up, d = Vector3.ProjectOnPlane(B - A, up).normalized; var t = new Strip { dir = d, up = up, right = Vector3.Cross(up, d), length = (B - A).magnitude, width = 60f }; Vector3 rel = vessel.CoM - A; t.along = Vector3.Dot(rel, d); t.side = Vector3.Dot(rel, t.right);
            if (Time.time > elevT) { elevT = Time.time + 2f; Vector3 p = A + d * 200f; elev = Physics.Raycast(p + up * 400f, -up, out var h, 900f, Scenery, QueryTriggerInteraction.Ignore) ? (float)FlightGlobals.getAltitudeAtPos(h.point) : (float)r.Elevation; }
            float over = (float)vessel.altitude - elev; if (over < 120f && Physics.Raycast((Vector3)vessel.CoM, -up, out var g, 200f, Scenery, QueryTriggerInteraction.Ignore) && t.along > -250f) over = g.distance; t.height = over; lastSide = t.side; lastAlong = t.along; lastH = t.height - a.gearHeight; return t;
        }

        void Landing(BDModulePilotAI ai, AirOps.Op op)
        {
            var r = StripOf(runway); if (op != null && op.forceGoAround) { op.forceGoAround = false; if (air.phase == "final" || air.phase == "flare") air.phase = "go-around"; }
            if (routeFor == 3) { Park(ai, op); return; }
            if (air.phase == "") { if (s.ground) { Finish(ai, op); return; } air.BeginLanding(); }
            if (op != null && !op.cleared) { op.cleared = ATC.ClearApproach(vessel, runway); if (!op.cleared) { Hold(r, op); return; } }
            if (op != null && op.fixes != null && op.fixIndex < op.fixes.Count && (air.phase == "join" || air.phase == "circuit"))
            {   // a published approach: its fixes first
                var f = op.fixes[op.fixIndex]; Vector3 to = (Vector3)vessel.mainBody.GetWorldSurfacePosition(f.x, f.y, f.z) - vessel.CoM; GoTo(to, a.Approach(s.rho, s.mass, s.g) * 1.7f); status = $"Landing: fix {op.fixIndex + 1}/{op.fixes.Count}"; op.phase = "procedure"; Vector3 flat = Vector3.ProjectOnPlane(to, s.up); if (flat.magnitude < Mathf.Max(1000f, s.V * 9f) || flat.magnitude < 4000f && Vector3.Dot(flat, s.vel) < 0) op.fixIndex++; return;
            }
            float far = -r.along; if (air.phase == "final" && far < 1400f) air.cleared = ATC.ClearToLand(vessel, runway, ref told); else air.cleared = true;
            string was = air.phase; bool stop = air.Land(s, a, core, o, r); if (air.phase == "go-around" && was != "go-around") { ATC.GoAround(vessel, air.why); told = false; if (air.tries >= 4 && ai != null) { Say($"{vessel.vesselName}: landing given up after four tries"); Finish(ai, op); return; } }
            if (air.phase == "flare" || air.phase == "rollout") o.airbrake = air.phase == "rollout"; status = $"Landing {runway.name}: {air.phase} {air.why}";
            if (op != null) { op.phase = air.phase == "join" || air.phase == "circuit" ? "approach" : air.phase; op.finalDistance = air.phase == "final" ? far : float.MaxValue; }
            if (stop) { routeFor = 3; route.Clear(); if (op != null) op.phase = "vacate"; holdT = 0; if (PilotSettings.AutoTaxi) FindPark(r); }
        }
        void FindPark(Strip r)
        {   // the nearest flat place well clear of the runway
            float size = Mathf.Max(a.span, a.length) * 0.5f; if (GroundControl.Home(vessel, out Vector3 old) && (old - (Vector3)vessel.CoM).magnitude < 4000f && GroundControl.Free(vessel, old, size)) { var back = TaxiRoute.Find(vessel, old, a.span); if (back != null) { route.AddRange(back); ATC.Tell(vessel, $"taxi to stand {GroundControl.Take(vessel, old, size)}"); return; } }
            Vector3 best = Vector3.zero; float bs = 1e9f; float clear = 75f + a.span * 0.5f; foreach (float side in new[] { 1f, -1f }) foreach (float on in new[] { 40f, 120f, 240f, 360f, 480f, 600f, 720f, 840f, 960f, -80f }) { Vector3 p = (Vector3)vessel.CoM + r.dir * (on + a.wheelbase * 2f) + r.right * (side * clear - r.side); if (!Physics.Raycast(p + r.up * 200f, -r.up, out var h, 500f, Scenery)) continue; float slope = Vector3.Angle(h.normal, r.up), dh = Mathf.Abs((float)FlightGlobals.getAltitudeAtPos(h.point) - elev), sc = slope * 20f + dh * 25f + Mathf.Abs(on - 100f) * 0.2f + (on < 0 ? 150f : 0) + (1f - TaxiRoute.Open(p, r.up, a.span * 0.5f + 30f + a.wheelbase * 2f)) * 20000f; if (slope < 6f && sc < bs && r.along + on < r.length + 50f && GroundControl.Free(vessel, p, size)) { bs = sc; best = p; } }
            if (bs > 1e8f) return; Debug.Log($"[BDArmoryAvionics]: parking {vessel.vesselName} {(best - (Vector3)vessel.CoM).magnitude:0} m away, ground around it {TaxiRoute.Open(best, r.up, a.span * 0.5f + 30f + a.wheelbase * 2f):P0} open"); var path = TaxiRoute.Find(vessel, best, a.span); if (path != null) { route.AddRange(path); ATC.Tell(vessel, $"taxi to stand {GroundControl.Take(vessel, best, size)}"); }
        }
        void Park(BDModulePilotAI ai, AirOps.Op op) { status = "Clearing the runway"; holdT += s.dt; if (route.Count == 0 || holdT > 180f) { AirportOps.Stop(s, o); if (s.V < 0.5f) Finish(ai, op); return; } if (Follow()) route.Clear(); }
        void Finish(BDModulePilotAI ai, AirOps.Op op)
        {
            AirportOps.Stop(s, o); Group(KSPActionGroup.Brakes, true); job = PilotJob.None; routeFor = 0; route.Clear(); air.phase = ""; status = s.ground ? "Parked" : ""; if (s.ground && PilotSettings.AutoTaxi) { ShutDown(); Turnaround.Arrived(vessel); } if (ai != null) { if (s.ground) { if (!ai.standbyMode) { ai.standbyMode = true; parked = true; } ai.TakingOff = true; } AirOps.Ops.Remove(ai); ai.ReleaseCommand(); } ATC.Done(vessel, s.ground ? $"welcome to {Runways.BaseName(runway.name)}" : null); AirframeScan.Save(vessel, a); if (ai == null) { Release(); Group(KSPActionGroup.Brakes, s.ground); }
        }
        void Hold(Strip r, AirOps.Op op)
        {
            var b = vessel.mainBody; Vector3 fix = op.fixes != null && op.fixes.Count > 0 ? (Vector3)b.GetWorldSurfacePosition(op.fixes[0].x, op.fixes[0].y, 0) : (Vector3)runway.A - r.dir * 12000f; float h = elev + ATC.HoldAltitude(vessel), R = Mathf.Max(3000f, s.V * s.V / 3.5f); Vector3 rad = Vector3.ProjectOnPlane((Vector3)vessel.CoM - fix, s.up), tan = Vector3.Cross(s.up, rad.normalized); Vector3 aimAt = fix + (rad.normalized * Mathf.Cos(0.5f) + tan * Mathf.Sin(0.5f)) * R - vessel.CoM;
            GoTo(aimAt, a.Approach(s.rho, s.mass, s.g) * 1.6f, h); op.phase = "procedure"; status = $"Holding #{ATC.Number(vessel)} at {h:F0} m";
        }

        bool TakeOff(BDModulePilotAI ai)
        {
            if (!s.ground && air.phase == "") { air.phase = "climb"; }
            if (strip == null && !ownStrip) ChooseStrip(); Strip r;
            if (strip != null) r = StripOf(strip); else { Vector3 A = vessel.mainBody.GetWorldSurfacePosition(stripAt.x, stripAt.y, stripAt.z), up = s.up, d = Vector3.ProjectOnPlane(stripDir, up).normalized, rel = vessel.CoM - A; r = new Strip { dir = d, up = up, right = Vector3.Cross(up, d), length = 3000f, width = 40f }; r.along = Vector3.Dot(rel, d); r.side = Vector3.Dot(rel, r.right); r.height = s.agl; }
            if (routeFor == 1) { status = $"Taxiing to {strip?.name}"; holdT += s.dt; if (HoldShort(r)) return false; if (!(Follow() || holdT > 1800f)) return false; routeFor = 2; route.Clear(); air.phase = ""; }
            if (s.ground && s.V < 3f && !ATC.CanDepart(vessel)) { AirportOps.Stop(s, o); status = "Holding for landing traffic"; return false; }
            if (s.ground && s.V < 1f) Engines(); status = $"Taking off: {air.phase}"; bool done = air.Takeoff(s, a, core, o, r, a.Agile ? 200f : 150f); if (done) { air.phase = ""; entered = false; GroundControl.Gone(vessel); strip = null; ownStrip = false; routeFor = 0; } return done;
        }
        void ChooseStrip()
        {
            ownStrip = true; stripDir = s.nose; stripAt = new Vector3d(vessel.latitude, vessel.longitude, vessel.altitude); if (!s.ground) return; float need = AirportOps.TakeoffRun(s, a), best = 1e9f; Runway pick = null; bool on = false;
            foreach (var r0 in Runways.All(vessel.mainBody, vessel.ActiveController().WM?.Team)) foreach (var r in new[] { r0, r0.Reversed })
                {
                    Vector3 A = r.A, d = Vector3.ProjectOnPlane((Vector3)(r.B - r.A), s.up), rel = vessel.CoM - A; float len = d.magnitude; d.Normalize(); float al = Vector3.Dot(rel, d), sd = Vector3.Dot(rel, Vector3.Cross(s.up, d)), ang = Vector3.Angle(Vector3.ProjectOnPlane(s.nose, s.up), d);
                    if (Mathf.Abs(sd) < 30f && al > -80f && len - al > need && ang < 30f) { strip = r; on = true; break; } if (on) break;
                    float dist = (rel - d * 60f).magnitude; if (dist < 6000f && dist * 1f + (len < need ? 9000f : 0) + ang < best) { best = dist + (len < need ? 9000f : 0) + ang; pick = r; }
                }
            if (on || pick == null || !PilotSettings.AutoTaxi) return; strip = pick; var q = StripOf(pick); Vector3 th = (Vector3)pick.A; float lead0 = Mathf.Max(30f, a.wheelbase * 2.5f);
            var path = TaxiRoute.Find(vessel, th + q.dir * lead0, a.span); if (path == null) { strip = null; return; } route.Clear(); GroundControl.Leaves(vessel); route.AddRange(path); Vector3 line = th + q.dir * (lead0 + Mathf.Max(40f, a.wheelbase * 4f)); route.Add(new Vector3d(vessel.mainBody.GetLatitude(line), vessel.mainBody.GetLongitude(line), 0)); routeFor = 1; holdT = 0;
        }
        /// <summary>Taxi orders from the window: 1 to the runway, 3 to a place picked by the player.</summary>
        public void TaxiTo(Vector3 world) { if (!Order(PilotJob.Taxi)) return; runway = null; var p = TaxiRoute.Find(vessel, world, a.span); if (p == null) { Say("No way for wheels to get there"); Order(PilotJob.None); return; } Engines(); route.AddRange(p); }
        public void TaxiToRunway() { if (!Order(PilotJob.Taxi)) return; Sense(); strip = null; ChooseStrip(); if (strip == null || route.Count == 0) { Say(strip != null ? "Already on the runway" : "No runway within reach of the wheels"); Order(PilotJob.None); return; } Engines(); }
        bool Roll(int which) => route.Count == 0 || Follow();
        readonly List<Vector3> pts = new();
        float freeT;
        /// <summary>A wide turn can leave the aeroplane beside its route: look at the way ahead each second and plan again from here if something stands in it.</summary>
        void Recheck()
        {
            if (Time.time < freeT || route.Count == 0) return; freeT = Time.time + 1f; var b = vessel.mainBody; Vector3 At(Vector3d q) => (Vector3)(b.GetWorldSurfacePosition(q.x, q.y, vessel.altitude) - vessel.CoMD); if (TaxiRoute.Free(vessel, At(route[0]), a.span, 90f)) return;
            int keep = routeFor == 1 && route.Count > 1 ? 1 : 0; var tail = route.GetRange(route.Count - keep, keep); var way = TaxiRoute.Find(vessel, (Vector3)vessel.CoM + At(route[route.Count - 1 - keep]), a.span); if (way == null) return; route.Clear(); route.AddRange(way); route.AddRange(tail); freeT = Time.time + 3f;
        }
        bool Follow()
        {
            Recheck(); pts.Clear(); var b = vessel.mainBody; foreach (var q in route) pts.Add((Vector3)(b.GetWorldSurfacePosition(q.x, q.y, vessel.altitude) - vessel.CoMD)); int n = pts.Count; float ahead = TaxiRoute.Ahead(vessel, Vector3.ProjectOnPlane(s.nose, s.up).normalized, a.span); bool done = air.Taxi(s, a, o, pts, ahead); while (route.Count > pts.Count && n-- > 0) route.RemoveAt(0); if (!done) Unblock(ahead); return done;
        }

        // ---------------- in the air ----------------
        void GoTo(Vector3 to, float v, float alt = -1f)
        {
            float h = alt >= 0 ? alt - s.alt : Vector3.Dot(to, s.up); Vector3 A = Vector3.ProjectOnPlane(FlightCore.Toward(s, Vector3.ProjectOnPlane(to, s.up), a.Agile ? 0.4f : 0.16f), s.up) + s.up * FlightCore.Height(s, Mathf.Max(h, Clearance() - s.alt), 25f, 25f); core.Fly(s, a, A, FlightCore.Hold(s, v), o, a.MaxBank, false); o.gear = false; o.flaps = false;
        }
        /// <summary>Lowest safe height for the ground ahead.</summary>
        float Clearance() { float top = 0; Vector3 v = Vector3.ProjectOnPlane(s.vel, s.up); for (int i = 0; i <= 6; i++) { Vector3 p = (Vector3)vessel.CoM + v * (i * 5f); top = Mathf.Max(top, (float)vessel.mainBody.TerrainAltitude(vessel.mainBody.GetLatitude(p), vessel.mainBody.GetLongitude(p))); } return top + 150f; }
        void Track()
        {
            float V = Mathf.Clamp(speed, a.Stall(s.rho, s.mass, s.g) * 1.35f, 900f), climb = Mathf.Clamp((s.maxThrust - core.Drag) / s.mass / s.g * s.V * 0.7f, 2f, a.Agile ? 90f : 15f); if (s.V < V * 0.8f) climb = Mathf.Min(climb, 3f); bool soft = job == PilotJob.Tanker; Vector3 d = Course(heading);
            Vector3 A = Vector3.ProjectOnPlane(FlightCore.Toward(s, d, soft ? 0.1f : a.Agile ? 0.35f : 0.15f), s.up) + s.up * FlightCore.Height(s, Mathf.Max(altitude, Clearance()) - s.alt, climb, soft ? 6f : 20f); core.Fly(s, a, A, FlightCore.Hold(s, V, soft ? 1f : 5f), o, soft ? 12f : Mathf.Min(a.MaxBank, a.Agile ? 45f : 25f), false); o.gear = false; o.flaps = false;
            if (soft) { bool near = all.Values.Any(p => p.job == PilotJob.Refuel && p.lead == vessel && (p.vessel.CoMD - vessel.CoMD).magnitude < 1500) || vessel != null && FlightGlobals.ActiveVessel != vessel && (FlightGlobals.ActiveVessel.CoMD - vessel.CoMD).magnitude < 1500 && FlightGlobals.ActiveVessel.FindPartModuleImplementing<ModuleELEReceiver>() != null; var b = ELERefuel.Boom(vessel); if (b != null && near && !ELERefuel.Down(b) && Time.time > boomT) { boomT = Time.time + 8f; ELERefuel.Lower(b, true); } }
        }
        float boomT;

        Vessel leadWas; Vector3 leadVel, leadAcc;
        Lead LeadOf(Vessel v)
        {
            if (leadWas != v) { leadWas = v; leadVel = v.srf_velocity; leadAcc = Vector3.zero; } leadAcc = Vector3.Lerp(leadAcc, ((Vector3)v.srf_velocity - leadVel) / Time.fixedDeltaTime, 0.3f); leadVel = v.srf_velocity; return new Lead { pos = v.CoM, vel = leadVel, acc = leadAcc, up = -v.ReferenceTransform.forward };
        }
        /// <summary>Metres between places in the formation. The setting may make it wider or tighter, but never so tight that wings or noses touch.</summary>
        public static float GapFor(Airframe me, Vessel L)
        {
            var p = Of(L); float span = p?.a != null ? p.a.span : 20f, len = p?.a != null ? p.a.length : 20f, big = Mathf.Max(Mathf.Max(span, me.span), Mathf.Max(len, me.length));
            float least = Mathf.Max((span + me.span) * .5f, (len + me.length) * .5f / 1.3f) + Mathf.Max(4f, .15f * big); float wide = (FormationShape)PilotSettings.Shape == FormationShape.Wall ? 10f : (FormationShape)PilotSettings.Shape == FormationShape.FluidPair ? 6f : 1f;      // these two put the places several spacings apart
            return PilotSettings.Gap > 0 ? Mathf.Max(PilotSettings.Gap, least / wide) : Mathf.Max(least, .4f * (Mathf.Max(span, len) + Mathf.Max(me.span, me.length)) * 2f);
        }
        void Formation(Vessel L, int n)
        {
            if (L == null || !L.loaded || L.LandedOrSplashed) { Track(); status = "No leader"; if (altitude < 1f) { heading = Heading(); altitude = s.alt; speed = s.V; } return; }
            float gap = GapFor(a, L); Vector3 at = FormationOps.Slot((FormationShape)PilotSettings.Shape, Mathf.Max(1, n), gap, PilotSettings.Step * (a.Agile ? 1f : 2f)); var Ld = LeadOf(L); if (s.agl < 60f && at.z > 0) at.z = 0; Vector3 F = Ld.vel;
            form.Keep(s, a, core, o, Ld, at, 25f, PilotSettings.BankWithLeader && a.Agile); o.gear = false; o.flaps = false; Low60(); status = form.phase == "rejoin" ? $"Joining {L.vesselName}, {form.error / 1000f:F1} km" : $"Number {n + 1} on {L.vesselName}, {form.error:F1} m off"; altitude = s.alt; heading = Heading(); speed = s.V;
        }
        void Low60() { if (s.agl < 40f && s.Climb < -1f || s.alt < Clearance() - 110f) core.Fly(s, a, s.up * FlightCore.Height(s, 120f, 20f, 5f), 5f, o, 30f, false); }

        static readonly MethodInfo targetDrogue = AccessTools.Method(typeof(AirOps), "TargetDrogue"), drogueAt = AccessTools.Method(typeof(AirOps), "DrogueTransform"), probeAt = AccessTools.Method(typeof(AirOps), "ProbeTransform");
        void Refuel(BDModulePilotAI ai, AirOps.Op op)
        {
            void End(string why) { if (why != null) Say($"{vessel.vesselName}: {why}"); job = PilotJob.None; form.Reset(); if (ai != null) { AirOps.Ops.Remove(ai); ai.ReleaseCommand(); } else { Order(PilotJob.Cruise); } }
            if (lead == null || !lead.loaded || lead.LandedOrSplashed) { End("tanker lost"); return; } var rec = vessel.FindPartModuleImplementing<ModuleELEReceiver>(); var L = LeadOf(lead); Vector3 mouth, tip; bool basket = rec == null, filling, full = Fuel() > 0.985f; PartModule probe = null; if (Time.time > boomT) { boomT = Time.time + 6f; if (!basket) { var b = ELERefuel.Boom(lead); if (b != null && !ELERefuel.Down(b) && (lead.CoMD - vessel.CoMD).magnitude < 1500) ELERefuel.Lower(b, true); } else if ((lead.CoMD - vessel.CoMD).magnitude < 3000) AccessTools.Method(typeof(AirOps), "DeployTanker").Invoke(null, new object[] { lead }); }
            Vector3 back = -L.vel.normalized;
            if (!basket) { var socket = rec.part.FindModelTransform("ProbeTransform"); mouth = (socket != null ? socket : rec.part.transform).position - (Vector3)vessel.CoM; var t = ELERefuel.Tip(lead); var bm = ELERefuel.Boom(lead); if (t != null) boomRel = Quaternion.Inverse(lead.ReferenceTransform.rotation) * (t.position - (Vector3)lead.CoM); tip = boomRel != Vector3.zero ? (Vector3)lead.CoM + lead.ReferenceTransform.rotation * boomRel : (bm != null ? bm.part.transform.position : (Vector3)lead.CoM) + back * 18f - s.up * 8f; filling = rec.status == "Fuel flowing"; if (rec.status == "Finished" && startPress > 0) full = true; }
            else
            {
                PartModule dr = null; foreach (var p in vessel.parts) if ((probe = ELERefuel.Find(p, "FuelProbe")) != null) break; foreach (var p in lead.parts) if ((dr = ELERefuel.Find(p, "FuelDrogue")) != null) break; if (probe == null || dr == null) { End("no basket to fly to"); return; }
                if (startPress == 0) { startPress = 1; ELERefuel.Call(probe, "Activate"); } targetDrogue.Invoke(null, new object[] { vessel, probe, dr, lead }); mouth = ((Transform)probeAt.Invoke(null, new object[] { probe })).position - (Vector3)vessel.CoM; tip = ((Transform)drogueAt.Invoke(null, new object[] { dr })).position; filling = ELERefuel.Flag(probe, "IsContact");
            }
            bool done = form.Refuel(s, a, core, o, L, mouth, tip, basket, filling, full, out bool press, rec != null && rec.status == "Closing in");
            if (rec != null && rec.status == "Closing in" && form.phase != "closing" && form.phase != "taking fuel") rec.Begin();                   // backing off: let go first, or the pull holds us there
            o.gear = false; o.flaps = false; Low60(); status = $"Refuelling: {form.phase}, {(tip - (Vector3)vessel.CoM - mouth).magnitude:F0} m"; if (op != null) op.phase = form.phase;
            if (press && !basket && rec.status != "Closing in" && rec.status != "Fuel flowing" && Time.time - startPress > 4f) { startPress = Time.time; var old = FlightGlobals.fetch.VesselTarget; rec.Begin(); }
            if (done) { if (basket) ELERefuel.Call(probe, "Deactivate"); fuel = Fuel(); End(full ? "tanks full" : null); }
        }
        Vector3 boomRel;

        // ---------------- fighting ----------------
        bool Missile(MissileFire wm, BDModulePilotAI ai)
        {
            if (!wm.missileIsIncoming || wm.incomingMissileVessel == null || !wm.incomingMissileVessel.loaded) return false; var m = wm.incomingMissileVessel; Vector3 los = (Vector3)(m.CoMD - vessel.CoMD), rel = (Vector3)m.srf_velocity - s.vel; float close = -Vector3.Dot(rel, los.normalized), tti = los.magnitude / Mathf.Max(1f, close); if (close < 20f || tti > (a.Agile ? 16f : 25f) || los.magnitude > 30000f) return false;
            var mb = m.FindPartModuleImplementing<MissileBase>(); bool radar = mb == null || mb.TargetingMode == MissileBase.TargetingModes.Radar || mb.TargetingMode == MissileBase.TargetingModes.AntiRad; fight.floor = 90f; fight.Evade(s, a, core, o, m.CoM, m.srf_velocity, radar, s.agl); o.gear = false; return true;
        }

        bool Fight(FlightCtrlState c, BDModulePilotAI ai, MissileFire wm)
        {
            var t = wm.currentTarget; var e = t != null ? t.Vessel : null; if (e == null || t.isMissile || e.LandedOrSplashed || e.srfSpeed < 30 || !e.loaded) return false; float R = (float)(e.CoMD - vessel.CoMD).magnitude; if (R > 12000f || Tactician.OnLeg(vessel) && R > 4000f) return false;
            if (Time.time > aimT) { aimT = Time.time + 2f; hasArms = wm.Ready(); } if (!hasArms) return false;
            // hills and other aeroplanes first: BDArmory looks for those, our core flies the answer
            prepare.Invoke(null, new object[] { ai, false }); if (s.agl < 2500f && (bool)avoidGround.Invoke(ai, new object[] { c })) { status = "Avoiding the ground"; return Handed(c); }
            Vector3? aim = null; var gun = wm.currentGun; float gr = 0;
            if (gun != null) { gr = Mathf.Min(wm.gunRange, Mathf.Max(300f, gun.engageRangeMax)); bool turret = gun.turret && (gun.yawRange > 0 || gun.maxPitch > gun.minPitch); Vector3 to = (Vector3)e.CoM - s.pos; if (!turret) { to = (Vector3)e.CoM - gun.GetLeadOffset() - (s.pos + gun.offsetWeaponPosition); Vector3 wd = vessel.ReferenceTransform.TransformDirection(gun.offsetWeaponDirection); if (wd.sqrMagnitude > 0.5f) to = Quaternion.FromToRotation(wd, s.nose) * to; } aim = to; Vector3 u = to.normalized; if (lastAim != Vector3.zero && Vector3.Angle(u, lastAim) < 8f) aimRate = Vector3.Lerp(aimRate, Vector3.ClampMagnitude((u - lastAim) / s.dt, 0.8f), 0.12f); else aimRate = Vector3.zero; lastAim = u; } else { lastAim = Vector3.zero; aimRate = Vector3.zero; }
            fight.missileMax = 0; var ms = wm.CurrentMissile; if (ms != null) { var z = MissileLaunchParams.GetDynamicLaunchParams(ms, e.srf_velocity, e.CoM); fight.missileMin = z.minLaunchRange * 1.2f; fight.missileMax = z.maxLaunchRange * 0.75f; fight.missileCone = Mathf.Clamp(ms.maxOffBoresight * 0.4f, 8f, 40f); }
            fight.likeRange = gun != null || ms == null ? Mathf.Clamp((gr > 0 ? gr : 1500f) * 0.3f, 250f, 600f) : Mathf.Clamp(fight.missileMax * 0.35f, 700f, 3500f); fight.floor = Mathf.Clamp(ai.minAltitude, 100f, 500f); a.aiG = ai.maxAllowedGForce < 24f ? ai.maxAllowedGForce : 0; var ep = Of(e); Vector3 ea = ep != null && ep.a != null && Mathf.Abs(Time.fixedTime - ep.noticed) < 0.1f ? ep.s.acc : LeadOf(e).acc;
            fight.Fly(s, a, core, o, new Bandit { pos = e.CoM, vel = e.srf_velocity, acc = ea, nose = e.ReferenceTransform.up, gunRange = gr > 0 ? gr : 1800f }, s.agl, aim, aimRate); o.gear = false; o.flaps = false; status = $"Engaging {e.vesselName}: {fight.move}"; return true;
        }
        /// <summary>Nothing to fight: wait in a level circle round the assigned place, or fly to the place BDArmory was told to go to.</summary>
        bool Loiter(FlightCtrlState c, BDModulePilotAI ai, MissileFire wm)
        {
            bool to = ai.currentCommand == PilotCommands.FlyTo; if (!to && ai.currentCommand != PilotCommands.Free || Tactician.OnLeg(vessel) || wm != null && (wm.currentTarget != null || wm.missileIsIncoming || wm.underFire)) return false;
            prepare.Invoke(null, new object[] { ai, false }); if ((bool)avoidOthers.Invoke(ai, new object[] { c })) { status = "Avoiding another aircraft"; float t = o.throttle; Handed(c); o.throttle = Mathf.Max(t, 0.5f); return true; }
            Vector3d w = ai.assignedPositionWorld; Vector3 off = Vector3.ProjectOnPlane((Vector3)((Vector3d)vessel.CoM - w), s.up); float h = Mathf.Max(0, (float)vessel.mainBody.TerrainAltitude(vessel.mainBody.GetLatitude(w), vessel.mainBody.GetLongitude(w))) + ai.defaultAltitude, V = Mathf.Max(ai.idleSpeed, a.Approach(s.rho, s.mass, s.g) * 1.35f), R = Mathf.Max(1500f, V * V / (s.g * Mathf.Tan((a.Agile ? 35f : 18f) * Mathf.Deg2Rad)));
            if (to) V = Mathf.Max(V, Mathf.Min(ai.maxSpeed, a.Agile ? 260f : V * 1.2f));
            if (off.magnitude > R * 1.5f) { GoTo(-off, V, h); status = to ? $"Flying to the point, {off.magnitude / 1000f:F1} km" : "Going to the waiting circle"; return true; }
            if (to) ai.ReleaseCommand(false);
            float side = ai.ClockwiseOrbit ? 1f : -1f; Vector3 rad = off.sqrMagnitude > 1f ? off.normalized : s.right, tan = Vector3.Cross(s.up, rad) * side, vh = FlightCore.Off(s.vel, s.up); float e = off.magnitude - R, er = Vector3.Dot(vh, rad), vt = Mathf.Max(0, Vector3.Dot(vh, tan)); const float k = 0.06f;
            Vector3 want = (tan + rad * Mathf.Clamp(-e / (0.35f * R), -1.2f, 1.2f)).normalized, A = -rad * (vt * vt / Mathf.Max(R, off.magnitude) + Mathf.Clamp(k * k * e + 1.6f * k * er, -3f, 3f)); if (Vector3.Dot(vh.normalized, want) < 0.6f) A = FlightCore.Off(FlightCore.Toward(s, want, a.Agile ? 0.4f : 0.16f), s.up);
            A += s.up * FlightCore.Height(s, Mathf.Max(h, Clearance()) - s.alt, 25f, 25f); core.Fly(s, a, A, FlightCore.Hold(s, V), o, a.MaxBank, false); o.gear = false; o.flaps = false; status = $"Waiting at {h:F0} m"; return true;
        }

        float modeT; bool hasArms; bool Handed(FlightCtrlState c) { o.pitch = c.pitch; o.yaw = c.yaw; o.roll = c.roll; o.throttle = 1f; o.airbrake = false; o.gear = false; return true; }

        /// <summary>BDArmory decided where to go; this moves the stick there. Errors in degrees: nose up, nose right, roll right.</summary>
        public bool Steer(FlightCtrlState c, float up, float right, float roll, BDModulePilotAI ai)
        {
            if (!PilotSettings.On || off || a == null || vessel.packed || Mathf.Abs(Time.fixedTime - noticed) > 0.03f || s.V < 25f || s.ground) return false; right = Mathf.Clamp(right, -8f, 8f); up = Mathf.Clamp(up, -60f, 60f); float pr = up * Mathf.Deg2Rad, yr = right * Mathf.Deg2Rad; Vector3 d = s.nose * (Mathf.Cos(pr) * Mathf.Cos(yr)) + s.top * Mathf.Sin(pr) + s.right * (Mathf.Sin(yr) * Mathf.Cos(pr));
            float thr = o.throttle; bool br = o.airbrake; core.Point(s, a, d, Vector3.zero, FlightCore.Turn(s.top, s.nose, roll), 0, o, ai != null ? ai.maxAllowedGForce : 99f); o.throttle = thr; o.airbrake = br; c.pitch = o.pitch; c.yaw = o.yaw; c.roll = o.roll; return true;
        }
    }

    [HarmonyPatch(typeof(BDModulePilotAI), "AutoPilot")]
    static class Patch_SmartPilot
    {
        [HarmonyPriority(Priority.First)]
        static bool Prefix(BDModulePilotAI __instance, FlightCtrlState s) { var p = SmartPilot.Of(__instance.vessel); return p == null || !p.Work(s, __instance); }
    }

    /// <summary>Landing leaves the plane on standby. Switching its pilot off and on again means "go": take the standby off.</summary>
    [HarmonyPatch(typeof(BDModulePilotAI), nameof(BDModulePilotAI.ActivatePilot))]
    static class Patch_SmartWake
    {
        static void Prefix(BDModulePilotAI __instance) { if (__instance.pilotEnabled) return; var p = SmartPilot.Of(__instance.vessel); if (p != null && p.parked) { p.parked = false; __instance.standbyMode = false; } }
    }

    /// <summary>Holds a missile back until it has a good chance: well inside its reach for how the target is moving, and not while pulling hard.</summary>
    [HarmonyPatch(typeof(MissileFire), nameof(MissileFire.GetLaunchAuthorization))]
    static class Patch_SmartShot
    {
        static void Postfix(ref bool __result, Vessel targetV, MissileFire mf, MissileBase missile)
        {
            if (!__result || !PilotSettings.On || !PilotSettings.GoodShots || targetV == null || missile == null || targetV.LandedOrSplashed || mf.vessel.LandedOrSplashed || !mf.guardMode) return; var p = SmartPilot.Of(mf.vessel); if (p?.a == null || AirOps.PilotOf(mf.vessel) == null) return;
            var z = MissileLaunchParams.GetDynamicLaunchParams(missile, targetV.srf_velocity, targetV.CoM); Vector3 los = targetV.CoM - mf.vessel.CoM; float R = los.magnitude, away = Vector3.Dot(((Vector3)targetV.srf_velocity).normalized, los.normalized), part = away > 0.3f ? 0.6f : 0.78f; if (R > z.minLaunchRange + (z.maxLaunchRange - z.minLaunchRange) * part) __result = false; if (p.core.load > 7.5f * 9.81f) __result = false;
        }
    }
}
