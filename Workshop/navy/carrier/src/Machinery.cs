using System.Collections; using System.Collections.Generic; using System.Linq; using BDArmory.Avionics; using BDArmory.Control; using UnityEngine;
namespace ELESupercarrier
{
    /// <summary>Deck lift. Craft on the platform are pinned to it and ride along, whatever their wheels do.</summary>
    public class ModuleELEDeckLift : PartModule
    {
        [KSPField] public string platform = "lift1", title = "Lift 1"; [KSPField] public float width = 13f, length = 19f, travel = 7.5f, topSpeed = 1.2f;
        [KSPField(isPersistant = true)] public float depth; [KSPField(isPersistant = true)] public bool down;
        Transform t; Vector3 rest; ModuleELEFlightDeck deck; float speed; bool moving; readonly List<Guest> riders = new(); readonly List<Vector3> shift = new();
        /// <summary>Middle of the platform in ship space.</summary>
        public Vector3 Middle => t != null && deck != null ? deck.Local(t.position) : new Vector3(0, 0, -99f);
        /// <summary>Upward speed of the platform.</summary>
        public float Speed => moving ? speed : 0f; public bool dead; public bool Lost => dead || t == null || !t.gameObject.activeInHierarchy; public bool IsPlatform(Collider c) => c.transform.parent == t;

        public override void OnStart(StartState s)
        {
            t = part.FindModelTransform(platform); if (t != null) { rest = t.localPosition; Pose(); } deck = part.FindModuleImplementing<ModuleELEFlightDeck>();
            Events[nameof(Move)].guiName = title + ": up or down"; Actions[nameof(MoveAction)].guiName = title + ": up or down";
        }
        void Pose() => t.localPosition = rest + Vector3.forward * depth;      // part z points down
        [KSPAction("Lift: up or down")] public void MoveAction(KSPActionParam p) => Move();
        [KSPEvent(guiActive = true, guiName = "Lift: up or down", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 160f, groupName = "lifts", groupDisplayName = "Deck lifts", groupStartCollapsed = false)]
        public void Move()
        {
            if (t == null || vessel.packed) return; if (Lost) { ModuleELEFlightDeck.Say(title + " is out of action"); return; } if (moving) { down = !down; return; }
            var all = new List<Guest>(); var shift2 = new List<Vector3>(); Vector3 c = deck.Local(t.position);
            foreach (var g in deck.guests)
            {
                if (g.ignore || !g.Alive) continue; bool inside = Inside(g.root.transform.position, c); int on = 0, off = 0; foreach (var w in g.wheels) if (w != null) { if (Inside(w.transform.position, c)) on++; else off++; }
                if (!inside && on == 0) continue; if (off > 0) { ModuleELEFlightDeck.Say(g.v.vesselName + " is not fully on the lift"); return; }
                if (g.user != null || (g.root.rb.velocity - part.rb.GetPointVelocity(g.root.rb.worldCenterOfMass)).magnitude > .6f) { ModuleELEFlightDeck.Say(g.v.vesselName + " is still moving"); return; }
                if (!Fit(g, c, out var way)) { ModuleELEFlightDeck.Say(g.v.vesselName + " is too big for this lift"); return; }
                all.Add(g); shift2.Add(way);
            }
            shift.Clear(); shift.AddRange(shift2); riders.Clear(); foreach (var g in all) if (deck.Hold(g, true)) { g.user = this; riders.Add(g); } else { ModuleELEFlightDeck.Say(g.v.vesselName + " cannot be held"); foreach (var r in riders) { r.user = null; deck.Release(r); } riders.Clear(); return; }
            down = !down; moving = true; speed = 0;
        }
        /// <summary>Does the whole craft, nose, tail and wings, fit the opening? If it only stands off centre, way says how far to slide it.</summary>
        bool Fit(Guest g, Vector3 c, out Vector3 way)
        {
            const float gap = .25f; Vector2 lo = new(1e9f, 1e9f), hi = new(-1e9f, -1e9f); way = Vector3.zero;
            foreach (var p in g.v.parts) foreach (var k in p.GetComponentsInChildren<Collider>())
            {
                if (k == null || !k.enabled || k.isTrigger || k.GetType().Name == "WheelCollider") continue; var b = k is MeshCollider m && m.sharedMesh != null ? m.sharedMesh.bounds : k is BoxCollider q ? new Bounds(q.center, q.size) : new Bounds(k.transform.InverseTransformPoint(k.bounds.center), Vector3.zero);
                for (int i = 0; i < 8; i++) { var e = b.extents; var l = deck.Local(k.transform.TransformPoint(b.center + new Vector3((i & 1) == 0 ? e.x : -e.x, (i & 2) == 0 ? e.y : -e.y, (i & 4) == 0 ? e.z : -e.z))); lo = Vector2.Min(lo, l); hi = Vector2.Max(hi, l); }
            }
            if (hi.x < lo.x) return true; if (hi.x - lo.x > width - 2 * gap || hi.y - lo.y > length - 2 * gap) return false;
            way = new Vector3(Slide(lo.x, hi.x, c.x - width / 2 + gap, c.x + width / 2 - gap), Slide(lo.y, hi.y, c.y - length / 2 + gap, c.y + length / 2 - gap), 0); return true;
        }
        static float Slide(float lo, float hi, float a, float b) => lo < a ? a - lo : hi > b ? b - hi : 0f;
        void Carry(Guest g, Vector3 step) { if (g.joint != null && g.floor != null) g.joint.connectedAnchor += g.floor == part ? step : g.floor.transform.InverseTransformDirection(part.transform.TransformDirection(step)); if (g.Alive) g.v.IgnoreGForces(3); }
        /// <summary>Slides riders clear of the edges before the platform moves. True while it is still busy.</summary>
        bool Centre(float dt)
        {
            bool busy = false; for (int i = 0; i < riders.Count && i < shift.Count; i++) { if (shift[i] == Vector3.zero) continue; var left = Vector3.MoveTowards(shift[i], Vector3.zero, .6f * dt); Carry(riders[i], shift[i] - left); shift[i] = left; busy = true; } return busy;
        }
        bool Inside(Vector3 w, Vector3 c) { var p = deck.Local(w); return Mathf.Abs(p.x - c.x) < width / 2 && Mathf.Abs(p.y - c.y) < length / 2 && p.z > c.z - .5f && p.z < c.z + 7f; }

        void FixedUpdate()
        {
            if (!moving || t == null || vessel == null || vessel.packed || dead) return;
            if (Centre(Time.fixedDeltaTime)) return; float dt = Time.fixedDeltaTime, goal = down ? travel : 0f, left = goal - depth, want = Mathf.Sign(-left) * Mathf.Min(topSpeed, Mathf.Sqrt(1.0f * Mathf.Abs(left)) + .03f);
            speed = Mathf.MoveTowards(speed, want, .8f * dt); float was = depth; depth -= speed * dt; bool there = Mathf.Abs(left) < .02f && Mathf.Abs(speed) < .3f; if (there) depth = goal; depth = Mathf.Clamp(depth, 0, travel); Pose();
            var step = new Vector3(0, 0, depth - was);
            foreach (var g in riders) Carry(g, step);
            if (!there) return;
            moving = false; speed = 0; foreach (var g in riders) { g.user = null; if (g.Alive) deck.Hold(g); } riders.Clear();
        }
    }

    /// <summary>
    /// Catapult: pulls the craft into line behind the shuttle, raises the blast deflector, holds it there, and throws it to the chosen speed over the deck.
    /// It goes when you open the throttle, or on the button; a craft you are not flying gets its engines, and its BDArmory pilot, started.
    /// </summary>
    public class ModuleELECatapult : PartModule
    {
        [KSPField] public string title = "Catapult 1", shuttle = "shuttle1", deflector = "jbd1"; [KSPField] public Vector3 start, along = Vector3.up; [KSPField] public float stroke = 62f, jbdAngle = 50f;
        [KSPField(isPersistant = true, guiActive = true, guiName = "Launch speed", guiUnits = " m/s", groupName = "cats", groupDisplayName = "Catapults", groupStartCollapsed = false), UI_FloatRange(minValue = 35, maxValue = 95, stepIncrement = 5, scene = UI_Scene.Flight)] public float speed = 65f;
        [KSPField(guiActive = true, guiName = "Catapult", groupName = "cats")] public string status = "Free";
        public enum Do { Free, Pull, Ready, Go, Back } public Do state; public bool orders, dead; public bool Tense => state == Do.Ready && raise >= 1f && (orders || throttle || status == "Tension"); public bool Lost => dead || car == null || !car.gameObject.activeInHierarchy;
        Transform car, jbd; Vector3 carRest; Quaternion jbdRest; ModuleELEFlightDeck deck; public float raise; Guest g; float s, u, wait, front; bool throttle;

        public override void OnStart(StartState st)
        {
            car = part.FindModelTransform(shuttle); jbd = part.FindModelTransform(deflector); if (car) carRest = car.localPosition; if (jbd) jbdRest = jbd.localRotation; deck = part.FindModuleImplementing<ModuleELEFlightDeck>(); along.Normalize();
            Events[nameof(HookUp)].guiName = title + ": hook up"; Events[nameof(Fire)].guiName = title + ": LAUNCH"; Events[nameof(Abort)].guiName = title + ": let go"; Fields[nameof(speed)].guiName = title + " speed"; Fields[nameof(status)].guiName = title; Buttons();
        }
        void Buttons() { Events[nameof(HookUp)].active = state == Do.Free; Events[nameof(Fire)].active = state == Do.Ready; Events[nameof(Abort)].active = state is Do.Ready or Do.Pull; }
        void Set(Do d, string text) { state = d; status = text; Buttons(); }
        float Along(Vector3 w, out float off) { var p = deck.Local(w) - start; off = p.x * along.y - p.y * along.x; return p.x * along.x + p.y * along.y; }

        [KSPEvent(guiActive = true, guiName = "Hook up", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 160f, groupName = "cats")]
        public void HookUp() { if (!Hook(null)) ModuleELEFlightDeck.Say("Park a craft just behind the shuttle, facing along the track"); }
        /// <summary>Takes the given craft, or the best one that stands behind the shuttle.</summary>
        public bool Hook(Vessel only)
        {
            if (state != Do.Free || vessel.packed || Lost) return false; Guest best = null; float near = 1e9f;
            foreach (var q in deck.guests)
            {
                if (q.ignore || q.user != null || !q.Alive || q.v.packed || only != null && q.v != only) continue; float a = Along(q.v.CoM, out float off); if (a < -16f || a > 8f || Mathf.Abs(off) > 5f || Mathf.Abs(deck.Local(q.v.CoM).z) > 6f) continue;
                if (Vector3.Angle(Vector3.ProjectOnPlane(q.v.ReferenceTransform.up, deck.Up), deck.Dir(along)) > 30f || (q.root.rb.velocity - part.rb.GetPointVelocity(q.root.rb.worldCenterOfMass)).magnitude > 2f) continue;
                if (Mathf.Abs(off) + Mathf.Abs(a) * .2f < near) { near = Mathf.Abs(off) + Mathf.Abs(a) * .2f; best = q; }
            }
            if (best == null) return false;
            // nobody may stand on the deflector when it comes up
            foreach (var q in deck.guests) if (q != best && !q.ignore && q.Alive) { float a = Along(q.v.CoM, out float off); if (a < -10f && a > -20f && Mathf.Abs(off) < 7f) { ModuleELEFlightDeck.Say(q.v.vesselName + " stands on the blast deflector"); return false; } }
            g = best; g.user = this; deck.Release(g); g.v.ActionGroups.SetGroup(KSPActionGroup.Brakes, false); wait = Time.time; throttle = false; orders = false;
            // the nose wheel goes to the shuttle
            float com = Along(g.v.CoM, out _); front = 0f; foreach (var w in g.wheels) if (w != null) front = Mathf.Max(front, Along(w.transform.position, out _) - com); Set(Do.Pull, "Pulling into place"); return true;
        }
        [KSPEvent(guiActive = true, guiName = "LAUNCH", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 160f, groupName = "cats")] public void Fire() { if (state == Do.Ready) orders = true; }
        [KSPAction("Catapult: launch")] public void FireAction(KSPActionParam p) => Fire();
        [KSPEvent(guiActive = true, guiName = "Let go", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 160f, groupName = "cats")] public void Abort() { if (state is Do.Ready or Do.Pull) Drop(); }
        void Drop() { if (g != null) { Hands(false); deck.Release(g); g.user = null; g.freeUntil = Time.time + 3f; } g = null; orders = false; Set(Do.Back, "Resetting"); }

        // throttle of a craft nobody is flying
        void Full(FlightCtrlState c) => c.mainThrottle = 1f;
        void Hands(bool on) { if (g == null || g.v == null || throttle == on) return; throttle = on; if (on) g.v.OnFlyByWire += Full; else g.v.OnFlyByWire -= Full; }

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed) return; if (state == Do.Free && raise == 0f) return;
            float dt = Time.fixedDeltaTime; if (g != null && (!g.Alive || g.v.packed || dead && state != Do.Go)) Drop();
            bool up = state is Do.Ready or Do.Go; if (raise != (up ? 1f : 0f)) { raise = Mathf.MoveTowards(raise, up ? 1f : 0f, dt / 2.5f); if (jbd) jbd.localRotation = jbdRest * Quaternion.Euler(jbdAngle * raise, 0, 0); }
            var dir = deck.Dir(along);
            switch (state)
            {
                case Do.Pull:
                    float a = Along(g.v.CoM, out float off) + front; deck.Push(g, dir, Mathf.Clamp(-a * .8f, -1f, 1f), off, .1f, false); float yaw = Vector3.Angle(Vector3.ProjectOnPlane(g.v.ReferenceTransform.up, deck.Up), dir);
                    if (Mathf.Abs(a) < .12f && Mathf.Abs(off) < .12f && yaw < 1.5f && deck.Hold(g)) { wait = Time.time; Set(Do.Ready, g.v.vesselName + " ready: open the throttle"); }
                    else if (Time.time - wait > 40f) { ModuleELEFlightDeck.Say("Could not pull " + g.v.vesselName + " into place"); Drop(); }
                    break;
                case Do.Ready:
                    bool flown = g.v == FlightGlobals.ActiveVessel;
                    if (!orders && !(flown && g.v.ctrlState.mainThrottle > .9f) || raise < 1f) { wait = Time.time; break; }
                    if (!flown && !throttle) { Hands(true); foreach (var e in g.v.FindPartModulesImplementing<ModuleEngines>()) if (!e.EngineIgnited) e.Activate(); g.v.ActionGroups.SetGroup(KSPActionGroup.SAS, true); }
                    status = "Tension"; if (Time.time - wait < 1.5f) break;                          // engines spool up against the hold
                    deck.Release(g); g.v.ActionGroups.SetGroup(KSPActionGroup.Brakes, false); s = u = 0f; Set(Do.Go, "Launching"); break;
                case Do.Go:
                    float acc = speed * speed / (2f * stroke); u = Mathf.Min(speed, u + acc * dt); s = Along(g.v.CoM, out float o) + front; deck.Push(g, dir, u, o, acc * dt * 2f + .2f, s < stroke * .8f); if (car) car.localPosition = carRest + new Vector3(along.x, along.y) * Mathf.Clamp(s, 0, stroke);
                    if (s < stroke && Time.time - wait < 12f) break;
                    var v = g.v; g.launched = Time.time; g.freeUntil = Time.time + 5f; g.serviced = false; g.user = null; bool mine = throttle; g = null; orders = false; throttle = false; Set(Do.Back, "Resetting"); if (mine) StartCoroutine(Away(v)); break;
                case Do.Back:
                    var to = carRest; if (car) car.localPosition = Vector3.MoveTowards(car.localPosition, to, 9f * dt); if ((car == null || car.localPosition == to) && raise == 0f) Set(Do.Free, "Free"); break;
            }
        }
        /// <summary>Full power for the first seconds of an unmanned launch, then its own pilot takes over.</summary>
        IEnumerator Away(Vessel v)
        {
            var ai = v.FindPartModuleImplementing<BDModulePilotAI>(); yield return new WaitForSeconds(.4f); if (v != null && ai != null) ai.ActivatePilot();
            yield return new WaitForSeconds(ai != null ? 1.5f : 6f); if (v != null) v.OnFlyByWire -= Full;
        }
        void OnDestroy() => Hands(false);
    }

    /// <summary>Arresting wires. No hook is needed: whatever rolls or skims over a wire with its wheels down in landing direction is caught.</summary>
    public class ModuleELEArrestor : PartModule
    {
        [KSPField] public string stations = "";        // x,y of the middle of each wire
        [KSPField] public Vector3 along = Vector3.up; [KSPField] public float half = 9.2f, runout = 50f, minSpeed = 12f, maxSpeed = 120f, reach = 2.6f;
        [KSPField(isPersistant = true, guiActive = true, guiName = "Arresting wires", groupName = "landing", groupDisplayName = "Landing", groupStartCollapsed = false), UI_Toggle(disabledText = "Slack", enabledText = "Set", scene = UI_Scene.Flight)] public bool armed = true;
        [KSPField(guiActive = true, guiName = "Last landing", groupName = "landing")] public string status = "None";
        Vector2[] wire; Transform[] left, right; ModuleELEFlightDeck deck; Guest g; int n; float u, acc, stop; Vector3 tip; bool slack; public bool Busy => g != null || slack; public Vector3 Tip => tip; public Vector3 Along => along;

        public override void OnStart(StartState st)
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture; wire = stations.Split(';').Select(q => { var c = q.Split(','); return new Vector2(float.Parse(c[0], ci), float.Parse(c[1], ci)); }).ToArray(); along.Normalize();
            left = wire.Select((_, i) => part.FindModelTransform("wireL" + (i + 1))).ToArray(); right = wire.Select((_, i) => part.FindModelTransform("wireR" + (i + 1))).ToArray(); deck = part.FindModuleImplementing<ModuleELEFlightDeck>(); for (int i = 0; i < wire.Length; i++) Draw(i, new Vector3(wire[i].x, wire[i].y, .08f));
        }
        /// <summary>The cable runs from both sheaves to the point p over the deck.</summary>
        void Draw(int i, Vector3 p) { One(left[i], new Vector3(wire[i].x - half, wire[i].y, .08f), p); One(right[i], new Vector3(wire[i].x + half, wire[i].y, .08f), p); }
        static void One(Transform t, Vector3 a, Vector3 b) { if (t == null) return; Vector3 A = new(a.x, a.y, -a.z), d = new Vector3(b.x, b.y, -b.z) - A; t.localPosition = A; t.localRotation = Quaternion.FromToRotation(Vector3.up, d); t.localScale = new Vector3(1, d.magnitude, 1); }
        float S(Vector2 p) => p.x * along.x + p.y * along.y;

        /// <summary>Middle of the main wheels: all but the foremost one.</summary>
        bool Mains(Guest q, out Vector3 p, out bool touch)
        {
            p = Vector3.zero; touch = false; int k = 0, first = -1; float best = -1e9f; for (int i = 0; i < q.wheels.Length; i++) if (q.wheels[i] != null) { var l = deck.Local(q.wheels[i].transform.position); float s = S(l); if (s > best) { best = s; first = i; } touch |= q.wheels[i].isGrounded; }
            for (int i = 0; i < q.wheels.Length; i++) if (q.wheels[i] != null && (i != first || q.wheels.Length == 1)) { p += deck.Local(q.wheels[i].transform.position); k++; }
            if (k == 0) return false; p /= k; return true;
        }

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed || wire == null) return; var dir = deck.Dir(along); float dt = Time.fixedDeltaTime;
            if (g == null)
            {
                if (slack) { tip = Vector3.MoveTowards(tip, new Vector3(wire[n].x, wire[n].y, .08f), 12f * dt); Draw(n, tip); if ((tip - new Vector3(wire[n].x, wire[n].y, .08f)).sqrMagnitude < 1e-4f) slack = false; }
                if (!armed || slack) return;
                for (int i = 0; i < deck.guests.Count; i++)
                {
                    var q = deck.guests[i]; if (q.ignore || q.user != null || q.joint != null || !q.Alive || q.v.packed || q.wheels.Length == 0 || Time.time - q.launched < 10f) continue;
                    float fast = Vector3.Dot(q.root.rb.velocity - part.rb.GetPointVelocity(q.root.rb.worldCenterOfMass), dir); if (fast < minSpeed) { q.lastS = 1e9f; continue; } if (!Mains(q, out var p, out bool touch)) continue; float s = S(p), was = q.lastS; q.lastS = s;
                    if (!touch && (p.z > reach || !q.v.ActionGroups[KSPActionGroup.Gear]) || p.z < -1f) continue;
                    for (int w = 0; w < wire.Length; w++)
                    {
                        float at = S(wire[w]); if (left[w] == null || !left[w].gameObject.activeInHierarchy || was > at || s < at || Mathf.Abs((p.x - wire[w].x) * along.y - (p.y - wire[w].y) * along.x) > half) continue;
                        if (fast > maxSpeed) { ModuleELEFlightDeck.Say("Too fast for the wires"); break; }
                        g = q; n = w; g.user = this; u = fast; acc = u * u / (2f * runout); stop = 0; status = $"Wire {w + 1}, {fast:F0} m/s"; ModuleELEFlightDeck.Say($"{q.v.vesselName}: wire {w + 1}"); return;
                    }
                }
                return;
            }
            if (!g.Alive || g.v.packed) { g = null; slack = true; return; }
            u = Mathf.Max(0f, u - acc * dt); deck.Push(g, dir, u, 0f, acc * dt * 2f + 1f, true); if (Mains(g, out var m, out _)) { tip = new Vector3(m.x, m.y, .12f); Draw(n, tip); }
            if (u > 0f) return;
            // standing: power off, brakes on, then the deck's own hold takes over
            if (stop == 0f)
            {
                stop = Time.time; if (g.v == FlightGlobals.ActiveVessel) FlightInputHandler.state.mainThrottle = 0f; else { var ai = g.v.FindPartModuleImplementing<BDModulePilotAI>(); if (ai != null && ai.pilotEnabled) ai.DeactivatePilot(); g.v.ctrlState.mainThrottle = 0f; } g.v.ActionGroups.SetGroup(KSPActionGroup.Brakes, true);
            }
            if (Time.time - stop < 1.2f) return; var done = g; g = null; done.user = null; done.lastS = 1e9f; done.serviced = false; slack = true; if (!done.Power) deck.Hold(done);
        }
    }

    /// <summary>The ball: shows whoever comes in to land if they are high, low or beside the strip.</summary>
    public class ModuleELELandingAid : PartModule
    {
        [KSPField] public Vector3 touchdown, along = Vector3.up; [KSPField] public float slope = 3.5f, range = 5000f;
        [KSPField(isPersistant = true, guiActive = true, guiName = "Landing aid on screen", groupName = "landing"), UI_Toggle(disabledText = "Off", enabledText = "On", scene = UI_Scene.Flight)] public bool show = true;
        Transform ball; Vector3 rest; ModuleELEFlightDeck deck; string text; float next; GUIStyle style;
        public float High, Seen = -99f, Dist;          // for the landing signal officer
        public override void OnStart(StartState s) { ball = part.FindModelTransform("ball"); if (ball) rest = ball.localPosition; deck = part.FindModuleImplementing<ModuleELEFlightDeck>(); along.Normalize(); }
        void Update()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed || deck == null) return; var a = FlightGlobals.ActiveVessel; if (a == null || a == vessel || a.isEVA) { text = null; return; }
            var p = deck.Local(a.CoM) - touchdown; float back = -(p.x * along.x + p.y * along.y), off = p.x * along.y - p.y * along.x; if (back < 15f || back > range || Mathf.Abs(off) > back * .5f || p.z < 0 || p.z > back) { text = null; return; }
            Seen = Time.time; Dist = back;
            float high = Mathf.Atan2(p.z - 1.5f, back) * Mathf.Rad2Deg - slope; if (ball) ball.localPosition = rest + Vector3.back * Mathf.Clamp(high * .7f, -1f, 1f);
            High = high; if (Time.time < next) return; next = Time.time + .2f; if (!show || !a.ActionGroups[KSPActionGroup.Gear] || a.Landed) { text = null; return; }
            float line = Mathf.Atan2(off, back) * Mathf.Rad2Deg, close = Vector3.Dot(a.rootPart.rb != null ? a.rootPart.rb.velocity - part.rb.velocity : Vector3.zero, deck.Dir(along));
            string h = high > 1.5f ? "HIGH" : high > .5f ? "a little high" : high < -1.2f ? "LOW, POWER" : high < -.4f ? "a little low" : "on the ball", l = line > .6f ? "come left" : line < -.6f ? "come right" : "lined up"; text = $"{h}   |   {l}   |   {back / 1000f:F1} km   |   {close:F0} m/s over the deck";
        }
        void OnGUI() { if (text == null || !HighLogic.LoadedSceneIsFlight) return; style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 18, fontStyle = FontStyle.Bold }; style.normal.textColor = text.StartsWith("on") ? new Color(.4f, 1f, .5f) : text.StartsWith("LOW") ? new Color(1f, .35f, .25f) : new Color(1f, .8f, .3f); GUI.Label(new Rect(Screen.width / 2f - 350, Screen.height * .16f, 700, 30), text, style); }
    }

    /// <summary>Deck crew: fills tanks and guns of craft that are held on the ship, and hangs new weapons on empty pylons from the ship's magazine.</summary>
    public class ModuleELEDeckCrew : PartModule
    {
        [KSPField] public float rate = 60f, rearmTime = 4f;
        [KSPField(isPersistant = true, guiActive = true, guiName = "Service parked craft", groupName = "crew", groupDisplayName = "Deck crew", groupStartCollapsed = false), UI_Toggle(disabledText = "On order", enabledText = "By itself", scene = UI_Scene.Flight)] public bool auto = true;
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Weapons in magazine", groupName = "crew")] public int magazine = 160;
        [KSPField(guiActive = true, guiName = "Deck crew", groupName = "crew")] public string status = "Waiting";
        static readonly string[] fuels = { "LiquidFuel", "Oxidizer", "MonoPropellant" }; ModuleELEFlightDeck deck; bool busy; float look; public Guest current;
        public override void OnStart(StartState s) => deck = part.FindModuleImplementing<ModuleELEFlightDeck>();
        [KSPEvent(guiActive = true, guiName = "Refuel and rearm all parked craft", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 160f, groupName = "crew")] public void Service() { foreach (var g in deck.guests) g.serviced = false; if (!busy) StartCoroutine(Job()); }
        [KSPAction("Refuel and rearm all parked craft")] public void ServiceAction(KSPActionParam p) => Service();
        void Update() { if (!auto || busy || Time.time < look || !HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed) return; look = Time.time + 3f; foreach (var g in deck.guests) if (Ready(g)) { StartCoroutine(Job()); return; } }
        static bool Ready(Guest g) => !g.ignore && !g.serviced && g.user == null && g.joint != null && g.Alive && !g.v.packed;
        static bool Rounds(string n) => n.Contains("Ammo") || n.Contains("Shells") || n.Contains("Rocket") || n.StartsWith("CM");

        IEnumerator Job()
        {
            busy = true;
            while (deck.guests.FirstOrDefault(Ready) is Guest g)
            {
                current = g; var carts = part.FindModuleImplementing<ModuleELECarrierGear>(); if (carts != null) { carts.Ask(); float t0 = Time.time; status = "Carts on their way"; while (Time.time - t0 < 25f && g.Alive && g.joint != null && carts.CartsComing(g)) yield return new WaitForSeconds(.5f); if (!g.Alive || g.joint == null) { current = null; continue; } } bool more = true; status = "Refuelling " + g.v.vesselName;
                while (more && g.Alive && g.joint != null && !vessel.packed)
                {
                    more = false; float dt = .25f;
                    foreach (var p in g.v.parts) foreach (var r in p.Resources)
                    {
                        double room = r.maxAmount - r.amount; if (!r.flowState || room < .01) continue;
                        if (fuels.Contains(r.resourceName)) { double got = part.RequestResource(r.info.id, System.Math.Min(room, rate * dt), ResourceFlowMode.ALL_VESSEL); if (got > 0) { r.amount += got; more = true; } }
                        else if (r.resourceName == "ElectricCharge" || Rounds(r.resourceName)) { r.amount = System.Math.Min(r.maxAmount, r.amount + System.Math.Max(1, r.maxAmount * .1) * dt); more = true; }
                    }
                    yield return new WaitForSeconds(dt);
                }
                int hung = 0;
                while (magazine > 0 && g.Alive && g.joint != null && !vessel.packed)
                {
                    var h = Hardpoints.On(g.v).FirstOrDefault(q => q.held == null && !string.IsNullOrEmpty(q.asBuilt)); if (h == null || hung > 40) break;
                    status = "Hanging " + Hardpoints.Title(h.asBuilt); yield return new WaitForSeconds(rearmTime); if (!g.Alive || g.joint == null || h.parent == null) break;
                    g.v.IgnoreGForces(20); int before = g.v.parts.Count; yield return Hardpoints.Create(h.asBuilt, h); if (!g.Alive || g.v.parts.Count <= before) break; magazine--; hung++;
                }
                if (g.Alive && g.joint != null) ModuleELEFlightDeck.Say(g.v.vesselName + (hung > 0 ? $" refuelled, {hung} weapons hung" : " refuelled")); g.serviced = true; yield return null;
            }
            status = "Waiting"; busy = false; current = null;
        }
        public override string GetInfo() => "Refuels and rearms any craft held on deck or in the hangar.";
    }

    /// <summary>Nuclear drive: like the Halberd's, with four shafts and more power, and no fuel to buy.</summary>
    public class ModuleELECarrierDrive : ModuleELEShipDrive
    {
        [KSPField] public float maxMW = 90f; Transform[] from, to;
        public override void OnStart(StartState s)
        {
            base.OnStart(s); foreach (var c in new[] { Fields[nameof(powerMW)].uiControlEditor, Fields[nameof(powerMW)].uiControlFlight }) if (c is UI_FloatRange r) { r.maxValue = maxMW; r.minValue = 10f; r.stepIncrement = 5f; }
            from = new[] { "propR", "propL", "rudder" }.Select(n => part.FindModelTransform(n)).ToArray(); to = new[] { "propR2", "propL2", "rudder2" }.Select(n => part.FindModelTransform(n)).ToArray();
        }
        void LateUpdate() { if (from == null || !HighLogic.LoadedSceneIsFlight) return; for (int i = 0; i < 3; i++) if (from[i] && to[i]) to[i].localRotation = from[i].localRotation; }
    }

    /// <summary>Hangar and room lamps that only burn while somebody is close.</summary>
    public class ModuleELENearLights : PartModule
    {
        [KSPField(isPersistant = true, guiActive = true, guiName = "Lamps"), UI_Toggle(disabledText = "Off", enabledText = "On", scene = UI_Scene.Flight)] public bool on = true; [KSPField] public float range = 75f; Light[] l; float next;
public override void OnStart(StartState s) { l = part.FindModelComponents<Light>().ToArray(); foreach (var q in l) q.enabled = false; }
        void Update() { if (l == null || Time.time < next || !HighLogic.LoadedSceneIsFlight || FlightCamera.fetch == null) return; next = Time.time + .7f; var c = FlightCamera.fetch.transform.position; foreach (var q in l) if (q != null) { bool want = on && (c - q.transform.position).sqrMagnitude < range * range; if (q.enabled != want) q.enabled = want; } }
    }
}
