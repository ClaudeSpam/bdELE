using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BDArmory.Control;

namespace BDArmory.Avionics
{
    public enum StratoJob { Off, Hover, TakeOff, Land }

    /// <summary>
    /// Stratolifter 2: four lift fans under shutters, 96 wheels on its own springs, and the flight computer that takes it up and down on the spot.
    /// The fans share the load by a small least squares sum, so three of them carry on when one is gone; bleed air from the engines makes up the rest.
    /// Part space: x right, y forward, height = -z.
    /// </summary>
    public partial class ModuleELEStrato : PartModule
    {
        [KSPField] public float fanMax = 2400f, boost = 1.5f, bleed = 25000f, closeSpeed = 125f, openSpeed = 140f, climbRate = 6f, shutAngle = 76f, vaneAngle = 82f, burn = 9f, chargeRate = 120f;
        [KSPField(isPersistant = true)] public StratoJob job; [KSPField(isPersistant = true)] public int step; [KSPField(isPersistant = true)] public float open, spin; [KSPField(isPersistant = true)] public string sound4 = "1,1,1,1";
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "AI takes off straight up"), UI_Toggle(disabledText = "No, runway", enabledText = "Yes", scene = UI_Scene.All)] public bool aiVertical = true;
        [KSPField(guiActive = true, guiName = "Lift fans")] public string fanStatus = "Closed";
        [KSPField(guiActive = true, guiName = "Flight computer")] public string jobStatus = "Off";

        public readonly float[] health = { 1, 1, 1, 1 }, force = new float[4]; public float Gap { get; private set; } = 99f; public float Carry { get; private set; } public int WheelsDown { get; private set; } public bool Airborne => WheelsDown == 0;
        /// <summary>For tests: how it touched down.</summary>
        public float TouchSink { get; private set; } public float TouchDrift { get; private set; } public float TouchLean { get; private set; } public float WorstLean { get; private set; } public void ClearMarks() { TouchSink = TouchDrift = TouchLean = WorstLean = 0; }
        class Fan { public Transform hub, rotor; public Vector3 at; public Transform[] shut, vane; public Quaternion rotor0; public Quaternion[] shut0, vane0; public float turn; } readonly List<Fan> fans = new();
        Vector3 Up => -part.transform.forward; Vector3 Ahead => part.transform.up; Vector3 Right => part.transform.right; Vector3 Sky => vessel.upAxis;
        float touching; bool holding; double holdLat, holdLon; float holdAlt = float.NaN, holdHead, lastVs = float.NaN, settle, jobAt, throttle, pitchGoal, push01; bool fansOn; Vector3 lean; SmartPilot pilot; BDModulePilotAI ai; AudioSource whine; List<ModuleEngines> engines; float nextLook; FlightInputCallback hook;
        [System.NonSerialized] public Vector2 testStick; [System.NonSerialized] public float testLift, testTurn;       // for tests: stands in for the keys

        public override void OnStart(StartState state)
        {
            var h = sound4.Split(','); for (int i = 0; i < 4 && i < h.Length; i++) if (float.TryParse(h[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float q)) health[i] = q;
            for (int i = 0; i < 4; i++)
            {
                var t = part.FindModelTransform("Fan" + i); if (t == null) continue; var f = new Fan { hub = t, rotor = part.FindModelTransform("fanRotor" + i), at = part.transform.InverseTransformPoint(t.position) };
                f.shut = Enumerable.Range(0, 11).Select(k => part.FindModelTransform($"shut{i}_{k}")).Where(x => x != null).ToArray(); f.vane = Enumerable.Range(0, 9).Select(k => part.FindModelTransform($"vane{i}_{k}")).Where(x => x != null).ToArray();
                f.shut0 = f.shut.Select(x => x.localRotation).ToArray(); f.vane0 = f.vane.Select(x => x.localRotation).ToArray(); if (f.rotor != null) f.rotor0 = f.rotor.localRotation; fans.Add(f);
            }
            GearStart(); PoseFans(true); if (!HighLogic.LoadedSceneIsFlight) return; hook = Fly;
            var clip = GameDatabase.Instance.GetAudioClip("BDArmoryAvionics/Sounds/gunship_turbine"); if (clip != null) { whine = part.gameObject.AddComponent<AudioSource>(); whine.clip = clip; whine.loop = true; whine.playOnAwake = false; whine.spatialBlend = 1; whine.minDistance = 25; whine.maxDistance = 2500; whine.dopplerLevel = .2f; }
            if (job != StratoJob.Off) { jobAt = Time.time; fansOn = true; } All.Add(this);
        }
        public static readonly List<ModuleELEStrato> All = new();
        void OnDestroy() { All.Remove(this); if (vessel != null && hook != null) vessel.OnFlyByWire -= hook; }
        public override void OnSave(ConfigNode node) => node.SetValue("sound4", sound4 = string.Join(",", health.Select(x => x.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture))), true);
        static void Say(string s) => ScreenMessages.PostScreenMessage(s, 4, ScreenMessageStyle.UPPER_CENTER);

        // ---------------- buttons
        [KSPEvent(guiActive = true, guiName = "Vertical take-off")] public void TakeOff() { if (WheelsDown == 0 && Gap > 20) { Say("Already in the air"); return; } Begin(StratoJob.TakeOff); }
        [KSPEvent(guiActive = true, guiName = "Vertical landing")] public void Land() { if (WheelsDown > 0) { Say("Already on the ground"); return; } Begin(StratoJob.Land); }
        [KSPEvent(guiActive = true, guiName = "Hover")] public void Hover() { if (job == StratoJob.Hover) { Cancel(); return; } if (vessel.srfSpeed > openSpeed) { Say($"Too fast for the fans: slow down to {openSpeed:0} m/s"); return; } Begin(StratoJob.Hover); }
        [KSPEvent(guiActive = true, guiName = "Flight computer off")] public void Cancel() { if (job == StratoJob.Hover && Airborne && vessel.srfSpeed < closeSpeed * .8f) { Say("Too slow to fly on the wings: land, or use vertical take-off to speed up"); if (step >= 0) return; } End("Off"); }
        [KSPAction("Vertical take-off")] public void TakeOffAction(KSPActionParam p) => TakeOff(); [KSPAction("Vertical landing")] public void LandAction(KSPActionParam p) => Land(); [KSPAction("Hover")] public void HoverAction(KSPActionParam p) => Hover();

        public void Begin(StratoJob j)
        {
            job = j; step = 0; jobAt = Time.time; holding = false; holdAlt = float.NaN; holdHead = Heading(); throttle = 0; pitchGoal = 0; Carry = 0; lastVs = float.NaN; if (WheelsDown > 0) { settle = 0; vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, true); if (kneeling) kneeling = false; } else settle = 1;
            fansOn = j != StratoJob.Land; if (j == StratoJob.TakeOff && Airborne) step = 1; Look(true); foreach (var e in engines) if (!e.EngineIgnited) e.Activate(); vessel.OnFlyByWire -= hook; vessel.OnFlyByWire += hook; WorstLean = 0;
        }
        void End(string why) { job = StratoJob.Off; jobStatus = why; fansOn = false; vessel.OnFlyByWire -= hook; }
        void Look(bool now = false) { if (!now && Time.time < nextLook) return; nextLook = Time.time + .5f; pilot = SmartPilot.Of(vessel); ai = vessel.FindPartModuleImplementing<BDModulePilotAI>(); engines = part.FindModulesImplementing<ModuleEngines>(); if (job != StratoJob.Off) { vessel.OnFlyByWire -= hook; vessel.OnFlyByWire += hook; } }
        float Heading() { var n = Vector3.ProjectOnPlane(vessel.mainBody.transform.up, Sky); return Vector3.SignedAngle(n, Vector3.ProjectOnPlane(Ahead, Sky), Sky); }
        Vector3 HeadingWay(float h) => Quaternion.AngleAxis(h, Sky) * Vector3.ProjectOnPlane(vessel.mainBody.transform.up, Sky).normalized;

        // ---------------- a hit near a fan
        /// <summary>Takes strength from a fan: 1 is all of it.</summary>
        public void HurtFan(int i, float by) { if (i < 0 || i > 3 || health[i] <= 0) return; health[i] = Mathf.Max(0, health[i] - by); if (health[i] < .15f) { health[i] = 0; Say($"Lift fan {i + 1} is out. The other three carry on"); } }
        public void MendFans() { for (int i = 0; i < 4; i++) health[i] = 1; }
        public float FanHealth => health.Min(); public Vector3 FanAt(int i) => part.transform.TransformPoint(fans[i].at); public int FanCount => fans.Count;

        // ---------------- the flight computer
        public void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || part.rb == null) return; float dt = Time.fixedDeltaTime;
            if (vessel.packed) { GearRest(); lastVs = float.NaN; holding = false; return; }
            Look(); Vector3 up = Sky, vel = vessel.srf_velocity; float vs = Vector3.Dot(vel, up); Vector3 hv = vel - up * vs; float v = hv.magnitude, g = (float)vessel.graviticAcceleration.magnitude, m = Mathf.Max(20, (float)vessel.totalMass);
            MeasureGap(up); GearWork(up, dt, m, g);
            if (job == StratoJob.Off) AskedByPilot();
            Vector3 want = Vector3.zero; float climb = 0, turn = 0;
            if (job != StratoJob.Off) Plan(dt, up, hv, vs, v, ref want, ref climb, ref turn);
            // shutters first, then the fans run up; the other way round when they stop
            float air = Mathf.Clamp01(Mathf.Pow((float)vessel.atmDensity / 1.2f, .7f)); bool feed = true; if (spin > .02f) { double need = burn * Mathf.Lerp(.25f, 1, force.Sum() / (4 * fanMax)) * spin * dt; feed = CheatOptions.InfinitePropellant || part.RequestResource("LiquidFuel", need) > need * .2; part.RequestResource("ElectricCharge", -(double)(chargeRate * spin * dt)); }
            open = Mathf.MoveTowards(open, fansOn || spin > .25f ? 1 : 0, dt / 4f); spin = Mathf.MoveTowards(spin, fansOn && open > .9f && feed ? 1 : 0, dt / (fansOn ? 6f : 4f)); int well = health.Count(x => x > 0); fanStatus = spin > .98f ? $"Running, {force.Sum() / Mathf.Max(1, m * g) * 100:0} % of the weight" + (well < 4 ? $", {4 - well} lost" : "") : fansOn ? open < .9f ? "Opening" : $"Running up, {spin * 100:0} %" : spin > .02f ? "Stopping" : open > .02f ? "Closing" : well < 4 ? $"Closed, {4 - well} lost" : "Closed";
            Lift(dt, up, hv, vs, m, g, air, want, climb, turn);
            if (job != StratoJob.Off) { float l = Vector3.Angle(Up, up); if (WheelsDown == 0) WorstLean = Mathf.Max(WorstLean, l); }
        }

        /// <summary>The AI pilot, or the take-off button of the pilot window, on the ground: the computer does the going up.</summary>
        void AskedByPilot()
        {
            if (!aiVertical || WheelsDown < 8 || vessel.srfSpeed > 8 || kneel > .05f) return; bool asks = pilot != null && pilot.job == PilotJob.TakeOff || ai != null && ai.pilotEnabled && (pilot == null || pilot.job == PilotJob.None);
            if (!asks) { askedAt = -1; return; } if (askedAt < 0) askedAt = Time.time; if (Time.time - askedAt > 1.5f && Time.time - jobAt > 20) Begin(StratoJob.TakeOff);
        }
        float askedAt = -1;

        void Plan(float dt, Vector3 up, Vector3 hv, float vs, float v, ref Vector3 want, ref float climb, ref float turn)
        {
            float alt = (float)vessel.altitude, t = Time.time - jobAt; Vector3 A = Vector3.ProjectOnPlane(Ahead, up).normalized, R = Vector3.Cross(up, A); throttle = 0; float headErr = Mathf.DeltaAngle(Heading(), holdHead); turn = Mathf.Clamp(headErr * .02f, -.08f, .08f);
            void KeepPlace(float top) { if (!holding) { if (hv.magnitude > 4) return; holding = true; vessel.mainBody.GetLatLonAlt(vessel.CoM, out holdLat, out holdLon, out _); } }
            Vector3 ToPlace(float top) { var w = (Vector3)(vessel.mainBody.GetWorldSurfacePosition(holdLat, holdLon, alt) - (Vector3d)vessel.CoM); w = Vector3.ProjectOnPlane(w, up); float d = w.magnitude; return d < .05f ? Vector3.zero : w / d * Mathf.Min(top, Mathf.Min(d * .3f, Mathf.Sqrt(1.4f * d))); }
            switch (job)
            {
                case StratoJob.TakeOff:
                    if (step == 0) { jobStatus = "Fans running up"; climb = 0; if (spin > .97f) { settle = Mathf.MoveTowards(settle, 1, dt / 4f); if (settle >= 1) { KeepPlace(3); step = 1; jobAt = Time.time; holdAlt = alt; } } break; }
                    if (step == 1)
                    {
                        jobStatus = $"Going up, {Gap:0} m"; settle = 1; KeepPlace(3); if (holding) want = ToPlace(3); climb = Mathf.Min(climbRate, .8f + Mathf.Max(0, Gap) * .25f); if (Gap > 35) GearTo(false); if (Gap > 60) { step = 2; jobAt = Time.time; } if (t > 90 && Gap < 5) { Say("Too heavy to go straight up. Use a runway, or leave some of the load"); Begin(StratoJob.Land); step = 2; holding = false; } break;
                    }
                    if (step == 2)
                    {
                        float g = (float)vessel.graviticAcceleration.magnitude; jobStatus = $"Speeding up, wings carry {Mathf.Clamp01(Carry / g) * 100:0} %"; throttle = 1; want = A * (v + 40); climb = Mathf.Clamp((160 - Gap) * .1f, 0, 5); pitchGoal = Mathf.MoveTowards(pitchGoal, v < 40 ? 1 : Carry < g * .97f ? 9 : 2, dt * 1.2f);
                        if (v > closeSpeed && Carry > g * .9f || v > closeSpeed * 1.6f) { step = 3; jobAt = Time.time; fansOn = false; }
                        break;
                    }
                    jobStatus = "Handing over"; throttle = 1; want = A * (v + 40); climb = 3; if (t > 5) HandOver(alt); break;

                case StratoJob.Land:
                    if (step == 0)
                    {
                        // still on the wings: the pilot slows down and flies to the target
                        float far = float.PositiveInfinity; Vector3 to = Vector3.zero; if (Goal(out var goal)) { to = Vector3.ProjectOnPlane(goal - vessel.CoM, up); far = to.magnitude; if (far > 60000) far = float.PositiveInfinity; }
                        bool aim = !float.IsInfinity(far); float need = v * v / 2.4f + v * 12; jobStatus = aim && far > need ? $"Flying to the target, {far / 1000:0.0} km" : $"Slowing down, {v:0} m/s"; bool slowNow = !aim || far < need + v * 25;
                        if (v > openSpeed || aim && far > need) { if (pilot != null && pilot.Flies) { if (pilot.job != PilotJob.Cruise) { pilot.Order(PilotJob.Cruise); pilot.altitude = alt - Gap + 260; pilot.heading = Heading(); } if (aim) { var n = Vector3.ProjectOnPlane(vessel.mainBody.transform.up, up); pilot.heading = (Vector3.SignedAngle(n, to, up) + 360) % 360; } if (slowNow) pilot.speed = openSpeed * .85f; manual = false; return; } manual = true; holdAlt = float.IsNaN(holdAlt) ? alt : holdAlt; climb = Mathf.Clamp((holdAlt - alt) * .1f, -5, 5); pitchGoal = Mathf.Clamp(climb - vs + 2, -4, 8); return; }
                        manual = true; if (pilot != null && pilot.job != PilotJob.None) pilot.Order(PilotJob.None); if (ai != null && ai.pilotEnabled) ai.DeactivatePilot(); step = 1; jobAt = Time.time; fansOn = true; holdAlt = alt; settle = 1; aimed = aim; if (aim) vessel.mainBody.GetLatLonAlt(goal, out holdLat, out holdLon, out _); holding = aim; holdHead = Heading(); break;
                    }
                    if (step == 1)
                    {
                        jobStatus = spin < .97f ? "Opening the fans" : $"Braking, {v:0} m/s"; if (v < 90) GearTo(true); float over = Gap - 60; climb = Mathf.Clamp((spin < .97f ? holdAlt - alt : -over) * .1f, -6, 5); pitchGoal = Mathf.MoveTowards(pitchGoal, v > 25 ? 6 : 0, dt * 1.5f); if (spin < .97f) { pitchGoal = Mathf.Clamp(pitchGoal + (climb - vs) * dt, -3, 11); want = A * v; }
                        else if (aimed) want = ToPlace(120); else want = Vector3.MoveTowards(hv, Vector3.zero, Mathf.Max(1, v * .35f)); if (!aimed) KeepPlace(3); if (!aimed && holding) want = ToPlace(4); float off = holding ? Vector3.ProjectOnPlane((Vector3)(vessel.mainBody.GetWorldSurfacePosition(holdLat, holdLon, alt) - (Vector3d)vessel.CoM), up).magnitude : 0;
                        if (spin > .97f && v < 1.5f && off < 4) { step = 2; jobAt = Time.time; } break;
                    }
                    {
                        GearTo(true); pitchGoal = Mathf.MoveTowards(pitchGoal, 0, dt * 2); KeepPlace(3); if (holding && WheelsDown == 0) want = ToPlace(2); climb = -Mathf.Clamp(Gap * .14f, .55f, 7); if (gear < .97f && Gap < 14) climb = 0; jobStatus = WheelsDown > 0 ? "Letting it down on its wheels" : $"Coming down, {Gap:0} m";
                        touching = WheelsDown > 0 ? touching + dt : 0; if (WheelsDown >= 6 || touching > 1.2f) { settle = Mathf.MoveTowards(settle, 0, dt / 4f); climb = 0; if (settle <= 0) { vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, true); End("Landed"); } } else if (WheelsDown == 0) settle = 1; break;
                    }

                case StratoJob.Hover:
                    {
                        jobStatus = spin < .97f ? "Fans running up" : $"Hovering at {Gap:0} m"; var c = vessel.ctrlState; bool live = vessel.IsControllable, keys = vessel.isActiveVessel && live && InputLockManager.IsUnlocked(ControlTypes.THROTTLE);
                        float ahead = (live ? -stick.x : 0) + testStick.y, side = (live ? stick.z : 0) + testStick.x, ped = (live ? stick.y : 0) + testTurn, lift = (keys ? (GameSettings.THROTTLE_UP.GetKey() ? 1 : 0) - (GameSettings.THROTTLE_DOWN.GetKey() ? 1 : 0) : 0) + testLift;
                        if (WheelsDown > 0 && lift <= 0) { settle = Mathf.MoveTowards(settle, 0, dt / 4); climb = 0; holding = false; holdAlt = float.NaN; break; }
                        if (spin > .97f) settle = Mathf.MoveTowards(settle, 1, dt / 4); if (settle < 1) break;
                        if (Mathf.Abs(ped) > .05f) { turn = ped * .10f; holdHead = Heading() + ped * 2; }
                        if (Mathf.Abs(ahead) + Mathf.Abs(side) > .08f) { holding = false; want = A * (ahead * 35) + R * (side * 12); throttle = ahead > .3f ? ahead * .3f : 0; } else { KeepPlace(4); want = holding ? ToPlace(3) : Vector3.zero; }
                        if (Mathf.Abs(lift) > .05f) { climb = lift * climbRate; if (lift < 0) climb = Mathf.Max(climb, -Mathf.Max(.55f, Gap * .2f)); holdAlt = float.NaN; } else { if (float.IsNaN(holdAlt)) holdAlt = alt + vs * 1.5f; climb = Mathf.Clamp((holdAlt - alt) * .35f, -4, 4); }
                        pitchGoal = 0; break;
                    }
            }
        }
        bool manual = true, aimed; Vector3 stick;

        void HandOver(float alt)
        {
            float head = (Heading() + 360) % 360; bool fights = ai != null && ai.pilotEnabled; End("Off"); if (vessel.isActiveVessel) FlightInputHandler.state.mainThrottle = .8f; vessel.ctrlState.mainThrottle = .8f; if (fights || pilot == null || !pilot.Flies) return;
            if (pilot.Order(PilotJob.Cruise)) { pilot.heading = head; pilot.altitude = Mathf.Max(1500, alt - Gap + 1000); pilot.speed = 200; }
        }

        /// <summary>Last word on the controls while the computer has the aircraft.</summary>
        void Fly(FlightCtrlState c)
        {
            stick = new Vector3(c.pitch, c.roll, c.yaw); if (job == StratoJob.Off || job == StratoJob.Land && step == 0 && !manual) return; Vector3 w = Quaternion.Inverse(vessel.ReferenceTransform.rotation) * part.rb.angularVelocity; float q = (float)vessel.dynamicPressurekPa, k = Mathf.Clamp(4f / Mathf.Max(1, q), .35f, 1);
            // lean holds the wanted turn in body axes: right wing, nose, top
            c.pitch = Mathf.Clamp((lean.x * 3 - Vector3.Dot(part.rb.angularVelocity, Right) * 5) * -k, -1, 1); c.roll = Mathf.Clamp((lean.y * 2 - Vector3.Dot(part.rb.angularVelocity, Ahead) * 3) * -k, -1, 1); c.yaw = Mathf.Clamp((lean.z * 2 - Vector3.Dot(part.rb.angularVelocity, Up) * 4) * k, -1, 1); c.mainThrottle = throttle; if (WheelsDown > 0) { c.wheelSteer = 0; c.wheelThrottle = 0; }
        }

        // ---------------- fans
        void Lift(float dt, Vector3 up, Vector3 hv, float vs, float m, float g, float air, Vector3 want, float climb, float turn)
        {
            float a = float.IsNaN(lastVs) ? 0 : (vs - lastVs) / dt; lastVs = vs; float made = 0; for (int i = 0; i < 4; i++) made += force[i]; float level = Mathf.Clamp(Vector3.Dot(Up, up), .5f, 1);
            if (WheelsDown > 0) Carry = 0; else Carry = Mathf.Clamp(Mathf.Lerp(Carry, a + g - made * level / m, dt / .7f), -.3f * g, 1.6f * g);
            Vector3 A = Vector3.ProjectOnPlane(Ahead, up).normalized, R = Vector3.Cross(up, A), com = vessel.CoM; bool work = job != StratoJob.Off && spin > .3f && fans.Count == 4;
            // attitude: level, or the nose a little up; it leans into a push no more than 3 degrees
            Vector3 push = Vector3.zero; if (job != StratoJob.Off) { push = Vector3.ClampMagnitude((want - hv) * .5f, 1.5f); if (settle < 1) push = Vector3.zero; }
            float p = pitchGoal * Mathf.Deg2Rad, r = Mathf.Clamp(Vector3.Dot(push, R) * .035f, -.05f, .05f); Vector3 goal = (up * Mathf.Cos(p) - A * Mathf.Sin(p) + R * r).normalized, axis = Vector3.Cross(Up, goal); lean = new Vector3(Vector3.Dot(axis, Right), Vector3.Dot(axis, Ahead), turn * 2);
            if (!work) { for (int i = 0; i < 4; i++) force[i] = Mathf.MoveTowards(force[i], 0, fanMax * dt); if (made < 1) return; }
            Vector3 rate = Vector3.ClampMagnitude(axis * .8f, .10f) + Up * turn, w = part.rb.angularVelocity, acc = Vector3.ClampMagnitude((rate - w) * 1.6f, .16f); if (!work) return; Vector3 tq = Turned(acc, m) * (settle < 1 ? settle : 1);
            float need = Mathf.Clamp(g + Mathf.Clamp((climb - vs) * 1.1f, -2.2f, 2.5f) - Carry, 0, 1.5f * g) * m / level * settle; int well = 0; for (int i = 0; i < 4; i++) if (health[i] > 0) well++; float most = fanMax * (well < 4 ? boost : 1.12f) * air * spin * spin;
            Share(need, Vector3.Dot(tq, Right), Vector3.Dot(tq, Ahead), com, most, m * g); made = 0; Vector3 left = tq - Up * Vector3.Dot(tq, Up);
            for (int i = 0; i < 4; i++) { float cap = most * health[i]; force[i] += (Mathf.Min(ask[i], cap) - force[i]) * Mathf.Clamp01(dt / .35f); if (health[i] <= 0) force[i] = 0; Vector3 at = FanAt(i); part.rb.AddForceAtPosition(Up * force[i], at); left -= Vector3.Cross(at - com, Up * force[i]); made += force[i]; }
            // engine air through the nozzles at the nose, tail and wing tips makes up what the fans cannot; the vanes under the fans turn it and push it sideways
            left -= Up * Vector3.Dot(left, Up); part.rb.AddTorque(Vector3.ClampMagnitude(left, bleed * spin)); part.rb.AddTorque(Up * Mathf.Clamp(Vector3.Dot(tq, Up), -made * 3.5f, made * 3.5f)); Vector3 slide = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(push * m, Up), made * .2f); part.rb.AddForceAtPosition(slide, com); push01 = made > 1 ? Vector3.Dot(slide, Ahead) / made : 0;
        }
        Vector3 Turned(Vector3 acc, float m) { var rb = part.rb; Quaternion q = rb.rotation * rb.inertiaTensorRotation; Vector3 I = rb.inertiaTensor, l = Quaternion.Inverse(q) * acc; float k = Mathf.Max(1, m / Mathf.Max(1, rb.mass)); return q * Vector3.Scale(l, I) * k; }

        readonly float[] ask = new float[4]; readonly bool[] free = new bool[4]; readonly float[,] M = new float[4, 5];
        /// <summary>Forces for the four fans that carry the weight and turn the aircraft as asked, none below zero or above its limit.</summary>
        void Share(float need, float tx, float ty, Vector3 com, float most, float weight)
        {
            var row = new float[3, 4]; float W = 1f / Mathf.Max(1, weight), L = W / 6f; for (int i = 0; i < 4; i++) { Vector3 t = Vector3.Cross(FanAt(i) - com, Up); row[0, i] = W; row[1, i] = Vector3.Dot(t, Right) * L; row[2, i] = Vector3.Dot(t, Ahead) * L; free[i] = health[i] > 0; ask[i] = 0; }
            float[] b = { need * W, tx * L, ty * L };
            for (int turn = 0; turn < 5; turn++)
            {
                var idx = Enumerable.Range(0, 4).Where(i => free[i]).ToArray(); int n = idx.Length; if (n == 0) return; float eps = W * W * .002f; float[] rest = { b[0], b[1], b[2] }; for (int k = 0; k < 3; k++) for (int i = 0; i < 4; i++) if (!free[i]) rest[k] -= row[k, i] * ask[i];
                for (int i = 0; i < n; i++) { for (int j = 0; j < n; j++) { float s = i == j ? eps : 0; for (int k = 0; k < 3; k++) s += row[k, idx[i]] * row[k, idx[j]]; M[i, j] = s; } float q = 0; for (int k = 0; k < 3; k++) q += row[k, idx[i]] * rest[k]; M[i, 4] = q; }
                for (int c = 0; c < n; c++) { int best = c; for (int i = c + 1; i < n; i++) if (Mathf.Abs(M[i, c]) > Mathf.Abs(M[best, c])) best = i; if (best != c) for (int j = 0; j < 5; j++) (M[c, j], M[best, j]) = (M[best, j], M[c, j]); float d = M[c, c]; if (Mathf.Abs(d) < 1e-20f) continue; for (int i = 0; i < n; i++) if (i != c) { float k = M[i, c] / d; for (int j = c; j < 5; j++) M[i, j] -= k * M[c, j]; } }
                bool ok = true; for (int i = 0; i < n; i++) { float f = Mathf.Abs(M[i, i]) < 1e-20f ? 0 : M[i, 4] / M[i, i], cap = most * health[idx[i]]; ask[idx[i]] = f; if (f < 0) { ask[idx[i]] = 0; free[idx[i]] = false; ok = false; } else if (f > cap) { ask[idx[i]] = cap; free[idx[i]] = false; ok = false; } } if (ok) return;
            }
        }

        // ---------------- what one sees and hears
        float posedOpen = -1, posedPush = -9;
        void PoseFans(bool all = false)
        {
            float o = open * open * (3 - 2 * open), pv = push01 * 60; if (all || Mathf.Abs(posedOpen - o) > .002f || o > .01f && Mathf.Abs(pv - posedPush) > .4f) { posedOpen = o; posedPush = pv; foreach (var f in fans) { for (int i = 0; i < f.shut.Length; i++) f.shut[i].localRotation = f.shut0[i] * Quaternion.AngleAxis(shutAngle * o, Vector3.up); for (int i = 0; i < f.vane.Length; i++) f.vane[i].localRotation = f.vane0[i] * Quaternion.AngleAxis((pv - vaneAngle) * o, Vector3.right); } }
            if (spin > .01f) for (int i = 0; i < fans.Count; i++) { var f = fans[i]; if (f.rotor == null) continue; f.turn = (f.turn + (i % 2 == 0 ? 1 : -1) * spin * (health[i] > 0 ? 1400 : 60) * Time.deltaTime) % 360; f.rotor.localRotation = f.rotor0 * Quaternion.AngleAxis(f.turn, Vector3.forward); }
        }
        void LateUpdate()
        {
            if (vessel == null && HighLogic.LoadedSceneIsFlight) return; PoseFans(); GearPose(); Extras(); if (!HighLogic.LoadedSceneIsFlight) return;
            if (whine != null) { if (spin > .02f && !vessel.packed) { if (!whine.isPlaying) whine.Play(); whine.volume = GameSettings.SHIP_VOLUME * spin; whine.pitch = .35f + .55f * spin; } else if (whine.isPlaying) whine.Stop(); }
            bool fly = WheelsDown == 0; Events[nameof(TakeOff)].active = !fly && job == StratoJob.Off; Events[nameof(Land)].active = fly && job != StratoJob.Land; Events[nameof(Hover)].guiName = job == StratoJob.Hover ? "Stop hovering" : "Hover"; Events[nameof(Cancel)].active = job == StratoJob.TakeOff || job == StratoJob.Land;
        }
    }
}
