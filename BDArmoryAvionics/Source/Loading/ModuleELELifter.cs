using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Forklift or crane for crates. A crate it holds stays a vessel of its own and is flown along with the forks or the hook, its weight
    /// resting on the vehicle, so it can be set down on the ground, on a truck or on the floor of an aircraft and tied down there.
    /// Vehicle space: part x = right, y = forward, minus z = up; heights are above the part's origin.
    /// </summary>
    public class ModuleELELifter : PartModule
    {
        [KSPField] public bool crane;
        [KSPField] public float maxMass = 4.5f;
        [KSPField] public float lowest = -.75f, highest = 3f;    // forks or hook, height in part space
        [KSPField] public float liftSpeed = .5f;                 // m/s
        [KSPField] public float face = 2.2f;                     // forklift: how far forward the back of the forks is
        [KSPField] public float pocket = .12f;                   // forklift: the forks sit this far above a crate's underside
        [KSPField] public float retracted = 5f, extended = 14f;  // crane: pivot to boom tip
        [KSPField] public float nearest = 2.5f;                  // crane: smallest working radius
        [KSPField] public float slewSpeed = 14f;
        [KSPField(isPersistant = true)] public uint heldId;
        [KSPField(isPersistant = true)] public Vector3 relAt, relTurn;
        [KSPField(isPersistant = true)] public float yaw = 999f, radius, level;
        [KSPField(guiActive = true, guiName = "Lift")] public string status = "Ready";
        [KSPField(guiActive = true, guiName = "Height", guiFormat = "0.0", guiUnits = " m"), UI_FloatRange(minValue = 0f, maxValue = 4f, stepIncrement = .05f, scene = UI_Scene.Flight)] public float want;
        [KSPField(isPersistant = true, guiActive = true, guiName = "Stacks"), UI_Toggle(disabledText = "Top one", enabledText = "Whole stack", scene = UI_Scene.Flight)] public bool whole;
        [KSPField] public int crew = 3;                          // ground crew that guides the load

        Transform mast, carriage, tYaw, tPitch, ext1, ext2, hook; Vector3 mast0, carriage0, e1, e2; Transform[] ropes; Material rope;
        Vessel held; ModuleELECrate crate; Vector3 at, goal; Quaternion turn = Quaternion.identity, turnGoal = Quaternion.identity;      // the crate's middle underside, in vehicle space
        enum Step { None, Reach, Seat, Line, Lower } Step step; Vessel wanted; readonly List<(Collider, Collider)> apart = new(); float shownWant, stuck;
        public Vector3 drive; public bool Holding => held != null; public Vessel Held => held; public bool Working => step != Step.None;
        static void Say(string s) => ScreenMessages.PostScreenMessage(s, 4f, ScreenMessageStyle.UPPER_CENTER);
        Vector3 Out(Vector3 v) => part.transform.TransformPoint(v); Vector3 In(Vector3 v) => part.transform.InverseTransformPoint(v);
        Vector3 Up => -part.transform.forward;
        static Vector3 V(float x, float y, float h) => new(x, y, -h);

        public override void OnStart(StartState state)
        {
            mast = part.FindModelTransform("mastInner"); carriage = part.FindModelTransform("carriage"); tYaw = part.FindModelTransform("boomYaw"); tPitch = part.FindModelTransform("boomPitch"); ext1 = part.FindModelTransform("boomExt1"); ext2 = part.FindModelTransform("boomExt2"); hook = part.FindModelTransform("hook");
            if (mast != null) mast0 = mast.localPosition; if (carriage != null) carriage0 = carriage.localPosition; if (ext1 != null) e1 = ext1.localPosition; if (ext2 != null) e2 = ext2.localPosition;
            if (!stowed) steep = .5f; Fields[nameof(whole)].guiActive = crane; if (HighLogic.LoadedSceneIsFlight) gameObject.AddComponent<LiftCrew>().lift = this; if (yaw > 900f) { yaw = 0; radius = crane ? retracted : 0; level = crane ? -Pivot.z - .5f : lowest; }
            var r = (UI_FloatRange)Fields[nameof(want)].uiControlFlight; r.maxValue = Mathf.Round((highest - lowest) * 20f) / 20f; want = shownWant = level - lowest; Pose();
        }
        void OnDestroy() { Together(); if (ropes != null) foreach (var c in ropes) if (c != null) Destroy(c.gameObject); }

        // ---------------- controls
        [KSPEvent(guiActive = true, guiName = "Pick up crate", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 40f)] public void Button() { if (held == null) Say(PickUp()); else Say(PutDown()); }
        [KSPEvent(guiActive = true, guiName = "Stop lift", active = false, guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 40f)] public void Halt() { step = Step.None; wanted = null; spot = default; want = shownWant = level - lowest; }
        [KSPAction("Pick up or put down", KSPActionGroup.Custom01)] public void ButtonAction(KSPActionParam p) => Button();
        [KSPAction("Raise lift")] public void RaiseAction(KSPActionParam p) => want = Mathf.Min(want + .5f, highest - lowest);
        [KSPAction("Lower lift")] public void LowerAction(KSPActionParam p) => want = Mathf.Max(want - .5f, 0f);

        static IEnumerable<ModuleELECrate> Loose(Vessel not) => ModuleELECrate.All.Where(c => c != null && c.vessel != null && c.vessel != not && !c.vessel.packed && (c.vessel.rootPart == c.part || c.Lower != null && c.vessel.Landed && c.vessel.srfSpeed < 1f || Tied(c, out _, out _)));
        /// <summary>Is this crate chained to a truck bed or a cargo floor that stands still?</summary>
        static bool Tied(ModuleELECrate c, out ModuleELETiedown bed, out ModuleELETiedown.Cargo load)
        {
            load = null; foreach (var t in ModuleELETiedown.On(c.vessel)) { load = t.loads.FirstOrDefault(l => l.root == c.part.flightID); if (load != null) { bed = t; return c.vessel.Landed && c.vessel.srfSpeed < 1f; } }
            bed = null; return false;
        }
        public string PickUp()
        {
            if (held != null) return "Already holding a crate"; if (vessel.packed) return "Leave time warp first";
            if (vessel.srfSpeed > 1f) return "Stop first";
            ModuleELECrate best = null; float bd = 99f, turnOff = 0; string why = crane ? $"No crate within {Reach:0} m" : "Drive up to a crate, forks towards it";
            foreach (var c in Loose(vessel))
            {
                if (ModuleELELifter.Carrier(c.vessel) != null || crane && (whole ? c.Lower != null : c.Uppers.Any())) continue; var p = In(Under(c)); float d; float a = 0;
                if (crane) { float r = new Vector2(p.x - Pivot.x, p.y - Pivot.y).magnitude; if (r > Reach || r < nearest - .5f) { if (r < nearest && c.vessel != null) why = "The crate is too close, back off a little"; continue; } d = (p - Hook).magnitude; }
                else { Side(c, out float half, out a); d = new Vector2(p.x, p.y - (face + half)).magnitude; if (d > 1.6f || Mathf.Abs(a) > 35f || p.y < face) { if (d < 5f) why = "Line up closer, forks towards the crate"; continue; } if (-p.z + pocket > highest || -p.z + pocket < lowest - .3f) { why = "The crate is out of the forks' height"; continue; } d += Mathf.Abs(-p.z + pocket - level) * .8f; }      // in a stack: the one the forks are level with
                if (d < bd) { bd = d; best = c; turnOff = a; }
            }
            if (best == null) return why;
            bool tied = best.vessel.rootPart != best.part && best.Lower == null; float t = best.Weight; if (t > maxMass) return $"Too heavy: {t:0.0} t, this lifts {maxMass:0.0} t" + (best.Uppers.Any() ? crane ? ". Set Stacks to Top one" : ". Raise the forks to take only the top one" : "");
            if (tied && Tied(best, out var bed, out var load)) bed.Free(load);      // off with the chains
            wanted = best.vessel; crate = best; step = Step.Reach; return "Picking up " + best.vessel.vesselName;
        }
        public string PutDown() { if (held == null) return "Nothing to put down"; if (step == Step.Seat) return "Still taking hold";
            if (crate.Find(Under(crate), crate.part.transform.rotation, 1.3f, out spot)) { if (!crane && !Shift(out _, out _)) return "Get a little closer and straighter, then set it down"; if (spot.low != null) spot.low.Expect(); lined = 0; step = Step.Line; return spot.low != null ? "Stacking it" : "Lining it up on the truck"; }
            spot = default; step = Step.Lower; return "Putting it down"; }
        // ---------------- lining up with what is below
        ModuleELECrate.Berth spot; float lined; public bool Lining => step == Step.Line; public ModuleELECrate Crate => crate; public bool Lowering => step == Step.Lower; public bool Reaching => step == Step.Reach || step == Step.Seat;
        /// <summary>Forks can shift their load a little. Where it has to go on them, and is that within their play?</summary>
        bool Shift(out Vector3 to, out Quaternion q)
        {
            to = In(spot.pos) - Frame; to.z = at.z; q = Quaternion.Inverse(part.transform.rotation) * spot.rot; var f = q * Vector3.up; float a = Mathf.Atan2(f.x, f.y) * Mathf.Rad2Deg; int n = Mathf.RoundToInt(a / 90f); float half = (n & 1) == 0 ? crate.outer.y / 2f : crate.outer.x / 2f; return Mathf.Abs(to.x) < 1.1f && to.y > face + half - .06f && to.y < face + half + .95f && Mathf.Abs(Mathf.DeltaAngle(n * 90f, a)) < 25f;
        }
        void Line(float dt)
        {
            if (spot.on == null || spot.on.vessel == null || spot.on.vessel.srfSpeed > 1f || !crate.Find(Under(crate), crate.part.transform.rotation, 1.6f, out var now)) { Say("Lost the place below, try again"); step = Step.None; return; }
            spot = now; if (spot.low != null) spot.low.Expect(); lined += dt; if (lined > 40f) { Say("It does not line up from here"); step = Step.None; return; }
            float up = .12f - spot.high; if (up > 0) { float to0 = level; level = Mathf.Min(level + liftSpeed * dt, highest); if (level <= to0) { Say("Cannot lift it high enough"); step = Step.None; } return; }      // first clear of it, then across
            bool there; if (crane)
            {
                var d = In(spot.pos) - Pivot; d.x -= at.x; d.y -= at.y; float ty = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, tr = new Vector2(d.x, d.y).magnitude; if (tr > Reach || tr < nearest) { Say(tr > Reach ? "Too far for the crane" : "Too close to the crane"); step = Step.None; return; } yaw = Mathf.MoveTowardsAngle(yaw, ty, slewSpeed * .35f * dt); radius = Mathf.MoveTowards(radius, tr, .6f * dt); turnGoal = Quaternion.Inverse(part.transform.rotation) * spot.rot; there = Mathf.Abs(Mathf.DeltaAngle(yaw, ty)) * Mathf.Deg2Rad * radius < .012f && Mathf.Abs(radius - tr) < .012f;
            }
            else { if (!Shift(out var to, out turnGoal)) { Say("Get a little closer and straighter, then set it down"); turnGoal = turn; step = Step.None; return; } at = Vector3.MoveTowards(at, to, .35f * dt); goal = at; there = (at - to).magnitude < .012f; }
            turn = Quaternion.RotateTowards(turn, turnGoal, 14f * dt); if (there && Quaternion.Angle(turn, turnGoal) < .4f) step = Step.Lower;
        }
        /// <summary>The lifter that holds this vessel, if any.</summary>
        public static ModuleELELifter Carrier(Vessel v) { foreach (var o in FlightGlobals.VesselsLoaded) if (o != v) foreach (var l in o.FindPartModulesImplementing<ModuleELELifter>()) if (l.held == v) return l; return null; }

        static Vector3 Under(ModuleELECrate c) => c.part.transform.TransformPoint(V(0, 0, c.under));
        /// <summary>Which side of the crate the forks look at: half its depth that way, and how far off square it stands.</summary>
        void Side(ModuleELECrate c, out float half, out float off)
        {
            var f = In(part.transform.position + c.part.transform.up); float a = Mathf.Atan2(f.x, f.y) * Mathf.Rad2Deg; int q = Mathf.RoundToInt(a / 90f); half = (q & 1) == 0 ? c.outer.y / 2f : c.outer.x / 2f; off = Mathf.DeltaAngle(q * 90f, a);
        }

        // ---------------- crane geometry
        Vector3 Pivot => tPitch != null ? In(tPitch.position) : Vector3.zero;
        float Reach => extended * .92f;
        Vector3 Hook => new(Pivot.x + Mathf.Sin(yaw * Mathf.Deg2Rad) * radius, Pivot.y + Mathf.Cos(yaw * Mathf.Deg2Rad) * radius, -level);
        float TipHeight => Mathf.Max(level + Mathf.Lerp(.7f, 1.3f, steep * 2f), -Pivot.z + Mathf.Min(radius * steep, Mathf.Sqrt(Mathf.Max(0, extended * extended - radius * radius))));
        [KSPField(isPersistant = true)] public bool stowed = true; float steep = .04f;      // boom laid flat for the road and low doors
        [KSPEvent(guiActive = true, guiName = "Stow boom", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 40f)] public void Stow() { if (held != null) { Say("Put the crate down first"); return; } step = Step.None; stowed = true; }
        const float SlingUp = 1.1f;                                       // hook above the top of a crate
        float CrateTop => crate != null ? crate.Height : 1.2f;

        void Update()
        {
            if (!HighLogic.LoadedSceneIsFlight || part.State == PartStates.DEAD) return;
            Events[nameof(Button)].guiName = held != null ? "Put crate down" : "Pick up crate"; Events[nameof(Halt)].active = step != Step.None; Events[nameof(Stow)].active = crane && !stowed;
            status = step == Step.Reach ? "Reaching" : step == Step.Seat ? "Taking hold" : step == Step.Line ? "Lining it up" : step == Step.Lower ? "Lowering" : held != null ? $"{(crate != null && crate.Levels > 1 ? $"Stack of {crate.Levels}" : held.vesselName)}, {held.GetTotalMass():0.0} t{(over ? ", over a stack: press 1" : "")}" : "Ready";
            Pose();
        }
        Vector3 Keys()
        {
            var k = drive; if (vessel != FlightGlobals.ActiveVessel || !InputLockManager.IsUnlocked(ControlTypes.LINEAR) || GUIUtility.keyboardControl != 0) return k;
            float A(KeyCode p, KeyCode m) => (Input.GetKey(p) ? 1 : 0) - (Input.GetKey(m) ? 1 : 0); return k + new Vector3(A(KeyCode.L, KeyCode.J), A(KeyCode.H, KeyCode.N), A(KeyCode.I, KeyCode.K));
        }

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed || part.Rigidbody == null) return;
            if (heldId != 0 && held == null) Again();
            float dt = Time.fixedDeltaTime; var k = Keys(); if (k != Vector3.zero && (step == Step.Lower || step == Step.Line)) step = Step.None;
            // height: slider, keys or the job in hand
            if (k.z != 0 && step == Step.None) want = Mathf.Clamp(want + k.z * liftSpeed * dt * (crane ? 2.4f : 1.4f), 0, highest - lowest);
            if (step == Step.None) level = Mathf.MoveTowards(level, lowest + want, liftSpeed * (crane ? 2.4f : 1.4f) * dt);
            if (crane)
            {
                if (k != Vector3.zero || step != Step.None || held != null) stowed = false; steep = Mathf.MoveTowards(steep, stowed && Mathf.Abs(yaw) < 1f && radius < retracted + .3f ? .04f : .5f, .12f * dt);
                if (stowed) { yaw = Mathf.MoveTowards(yaw, 0, slewSpeed * dt); radius = Mathf.MoveTowards(radius, retracted, 1.4f * dt); level = Mathf.MoveTowards(level, -Pivot.z - .5f, 1.2f * dt); want = level - lowest; }
            }
            if (crane && step != Step.Lower) { if (step == Step.None) { yaw = Mathf.Repeat(yaw + k.x * slewSpeed * dt + 180f, 360f) - 180f; radius = Mathf.Clamp(radius + k.y * 1.2f * dt, nearest, Reach); if (held != null && vessel == FlightGlobals.ActiveVessel) { float r = (Input.GetKey(KeyCode.E) ? 1 : 0) - (Input.GetKey(KeyCode.Q) ? 1 : 0); if (r != 0) turn = turnGoal = Quaternion.AngleAxis(-r * 25f * dt, Vector3.forward) * turn; } } }
            if (crane) { float top = Mathf.Sqrt(Mathf.Max(0, extended * extended - radius * radius)) - Pivot.z - 1.3f; if (level > top) { level = top; if (step == Step.None) want = level - lowest; } }

            if (step == Step.Reach)
            {
                if (wanted == null || !wanted.loaded || crate == null || wanted.srfSpeed > 2f) { Halt(); return; }
                var p = In(Under(crate));
                if (crane)
                {
                    var d = p - Pivot; float ty = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, tr = new Vector2(d.x, d.y).magnitude, th = -p.z + CrateTop + SlingUp; float away = Mathf.Abs(Mathf.DeltaAngle(yaw, ty)) * Mathf.Deg2Rad * radius + Mathf.Abs(radius - tr);
                    yaw = Mathf.MoveTowardsAngle(yaw, ty, slewSpeed * dt); radius = Mathf.MoveTowards(radius, tr, 1.4f * dt); level = Mathf.MoveTowards(level, away > .4f ? Mathf.Max(level, th + 1f) : th, 1.2f * dt);
                    if (away < .06f && Mathf.Abs(level - th) < .05f) Take();
                }
                else { float th = Mathf.Clamp(-p.z + pocket, lowest, highest); level = Mathf.MoveTowards(level, th, liftSpeed * 1.4f * dt); if (Mathf.Abs(level - th) < .02f) Take(); }
            }
            else if (step == Step.Seat)
            {
                at = Vector3.MoveTowards(at, goal, .7f * dt); turn = Quaternion.RotateTowards(turn, turnGoal, 20f * dt);
                if ((at - goal).magnitude < .01f && Quaternion.Angle(turn, turnGoal) < .5f) { step = Step.None; want = Mathf.Min(level - lowest + (crane ? .8f : .2f), highest - lowest); }
            }
            else if (step == Step.Line && held != null) Line(dt);
            else if (step == Step.Lower && held != null)
            {
                float gap = Below(); float v = Mathf.Clamp(gap, .06f, crane ? 1f : .5f); if (gap < .02f || level <= lowest + .001f) { stuck = 0; var c = crate; var low = spot.low; bool on = low != null && c.Find(Under(c), c.part.transform.rotation, .3f, out spot) && spot.low == low && spot.high < .15f; var b = spot; spot = default; Release(); step = Step.None; want = level - lowest; if (on && c.StackOn(b)) Say($"Stacked, {c.Levels + Below(c)} high"); }
                else level = Mathf.Max(lowest, level - v * dt);
            }
            if (step != Step.None) want = level - lowest; shownWant = want;
            if (held != null) Carry(dt);
            if (Time.time > peek) { peek = Time.time + .3f; Peek(); }
        }

        static int Below(ModuleELECrate c) { int n = 0; while ((c = c.Lower) != null) n++; return n; }
        // ---------------- what the ground crew sees: how the vehicle or its load has to move
        float peek, oldYaw, oldRadius, oldLevel; bool over; public bool Guiding { get; private set; } public Vector3 Guide { get; private set; } public ModuleELECrate Mark { get; private set; } public Vector3 Motion { get; private set; }     // Guide and Motion in vehicle space, z up
        void Peek()
        {
            Motion = new Vector3(Mathf.DeltaAngle(oldYaw, yaw) * Mathf.Deg2Rad * radius, radius - oldRadius, level - oldLevel) / .3f; oldYaw = yaw; oldRadius = radius; oldLevel = level; over = false; Guiding = false; Mark = null; if (vessel != FlightGlobals.ActiveVessel && step == Step.None && held == null) return;
            if (held != null)
            {
                if (step != Step.None || crate == null) return; if (crate.Find(Under(crate), crate.part.transform.rotation, 6f, out var b) && b.low != null) { b.low.Expect(); Mark = b.low; Guiding = true; Guide = In(b.pos) - In(Under(crate)); over = b.off < 1.2f; }
            }
            else if (step == Step.None && !crane)
            {
                float bd = 8f; foreach (var c in Loose(vessel)) { if (c.Lower != null || Carrier(c.vessel) != null) continue; var p = In(Under(c)); Side(c, out float half, out _); var g = new Vector3(p.x, p.y - (face + half), 0); if (p.y < face * .5f || g.magnitude > bd) continue; bd = g.magnitude; Mark = c; Guide = g; Guiding = true; }
            }
        }

        /// <summary>Clear height under the crate.</summary>
        float Below()
        {
            float best = 99f; var up = (Vector3)vessel.upAxis; var c = crate.part.transform;
            for (int i = -1; i < 2; i++) for (int j = -1; j < 2; j++)
            {
                var p = c.TransformPoint(V(i * crate.outer.x * .45f, j * crate.outer.y * .45f, crate.under)) + up * .3f;
                foreach (var h in Physics.RaycastAll(p, -up, 12f, LayerUtil.DefaultEquivalent | (1 << 15) | (1 << 0), QueryTriggerInteraction.Ignore)) { var q = h.collider.GetComponentInParent<Part>(); if (q != null && (q.vessel == vessel || q.vessel == held)) continue; best = Mathf.Min(best, h.distance - .3f); }
            }
            return Mathf.Max(0, best);
        }

        // ---------------- holding
        void Take()
        {
            held = crate.Lower != null ? crate.Unstack() : wanted; wanted = null; heldId = held.rootPart.flightID; step = Step.Seat; stuck = 0;
            var p = In(Under(crate)); at = p - Frame; turn = turnGoal = Quaternion.Inverse(part.transform.rotation) * crate.part.transform.rotation;
            if (crane) { goal = new Vector3(0, 0, CrateTop + SlingUp); turnGoal = Quaternion.FromToRotation(turn * Vector3.back, Vector3.back) * turn; }
            else { Side(crate, out float half, out float off); goal = new Vector3(0, face + half + .03f, pocket); turnGoal = Quaternion.AngleAxis(off, Vector3.forward) * turn; turnGoal = Quaternion.FromToRotation(turnGoal * Vector3.back, Vector3.back) * turnGoal; }
            Apart(); Say("Got it");
        }
        /// <summary>What the crate hangs on, in vehicle space.</summary>
        Vector3 Frame => crane ? Hook : new Vector3(0, 0, -level);
        void Again()
        {
            var c = Loose(vessel).FirstOrDefault(q => q.part.flightID == heldId); if (c == null) { stuck += Time.fixedDeltaTime; if (stuck > 8f) { heldId = 0; stuck = 0; } return; }
            held = c.vessel; crate = c; at = goal = relAt; turn = turnGoal = Quaternion.Euler(relTurn); step = Step.None; stuck = 0; Apart();
        }
        void Carry(float dt)
        {
            if (held.packed || !held.loaded || held.rootPart == null || held.rootPart.State == PartStates.DEAD) { if (held.rootPart == null || held.rootPart.State == PartStates.DEAD) Release(); return; }
            relAt = at; relTurn = turn.eulerAngles; var c = crate.part; var rot = part.transform.rotation * turn; var pos = Out(Frame + at) - rot * V(0, 0, crate.under);
            var miss = pos - c.transform.position; stuck = miss.magnitude > .8f ? stuck + dt : 0; if (stuck > 3f) { Say("The crate is caught on something"); Release(); return; }
            var hub = c.Rigidbody.worldCenterOfMass; var fix = rot * Quaternion.Inverse(c.transform.rotation); fix.ToAngleAxis(out float ang, out var axis); if (ang > 180f) ang -= 360f;
            var spin = part.Rigidbody.angularVelocity + (Mathf.Abs(ang) < .005f ? Vector3.zero : Vector3.ClampMagnitude(axis.normalized * ang * Mathf.Deg2Rad * 12f, 1.5f));
            var g = (Vector3)FlightGlobals.getGeeForceAtPosition(hub); var v = part.Rigidbody.GetPointVelocity(c.transform.position) + Vector3.ClampMagnitude(miss * 12f, 2.5f) - g * dt;
            foreach (var p in held.parts) { if (p.rb == null) continue; p.rb.angularVelocity = spin; p.rb.velocity = v + Vector3.Cross(spin, p.rb.worldCenterOfMass - c.transform.position); p.GroundContact = true; }
            // most of the weight goes onto the wheels; the rest is the counterweight's share
            part.Rigidbody.AddForceAtPosition(g * (held.GetTotalMass() * (crane ? .35f : .55f)), crane ? Out(new Vector3(Pivot.x, Pivot.y, 0)) : hub);
        }
        public void Release()
        {
            Together(); Stand(held, false); if (held != null && held.loaded) foreach (var p in held.parts) if (p.rb != null) { p.rb.velocity = part.Rigidbody.velocity; p.rb.angularVelocity = Vector3.zero; }
            if (held != null) held.ActionGroups.SetGroup(KSPActionGroup.Brakes, true);      // a truck bed ties down what stands still with its brakes on
            held = null; heldId = 0; stuck = 0; step = Step.None;
        }
        /// <summary>A crate on the forks counts as standing, or KSP would save it as flying and delete it on loading.</summary>
        static void Stand(Vessel v, bool on) { if (v == null) return; foreach (var p in v.parts) p.PermanentGroundContact = on; v.skipGroundPositioning = on; }
        void Apart() { Stand(held, true); Together(); foreach (var p in vessel.parts) foreach (var a in p.GetComponentsInChildren<Collider>()) foreach (var q in held.parts) foreach (var b in q.GetComponentsInChildren<Collider>()) if (!a.isTrigger && !b.isTrigger) { Physics.IgnoreCollision(a, b, true); apart.Add((a, b)); } }
        void Together() { foreach (var (a, b) in apart) if (a != null && b != null) Physics.IgnoreCollision(a, b, false); apart.Clear(); }

        // ---------------- looks
        void Pose()
        {
            if (!crane)
            {
                float h = level - lowest; if (carriage != null) carriage.localPosition = carriage0 + V(0, 0, h); if (mast != null) mast.localPosition = mast0 + V(0, 0, Mathf.Max(0, h - .25f) * .5f); return;
            }
            if (tYaw == null || tPitch == null || hook == null) return;
            tYaw.localRotation = Quaternion.Euler(0, yaw, 0); float rise = TipHeight + Pivot.z, len = Mathf.Min(extended, Mathf.Sqrt(rise * rise + radius * radius)); tPitch.localRotation = Quaternion.Euler(-Mathf.Atan2(rise, radius) * Mathf.Rad2Deg, 0, 0);
            float e = Mathf.Max(0, len - retracted) / 2f; if (ext1 != null) ext1.localPosition = e1 + Vector3.forward * e; if (ext2 != null) ext2.localPosition = e2 + Vector3.forward * e;
            hook.position = Out(Hook); hook.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(tYaw.forward, Up), Up);
            ropes ??= Enumerable.Range(0, 14).Select(_ => Rope()).ToArray(); var tip = tPitch.position + tPitch.forward * len; var side = hook.right * .09f;
            Line(ropes[0], tip + side, hook.position + side + Up * .3f, true); Line(ropes[1], tip - side, hook.position - side + Up * .3f, true); bool on = held != null && crate != null && held.loaded;
Vector3 Ring(int i, float h) => crate.part.transform.TransformPoint(V((i == 1 || i == 2 ? 1 : -1) * crate.outer.x * .47f, (i > 1 ? 1 : -1) * crate.outer.y * .47f, crate.under + h));
            bool bars = on && (crate.open || crate.Levels > 1); float over = bars ? crate.Height + .15f : 0;      // an open load hangs in a sling frame, so no rope runs through it
            for (int i = 0; i < 4; i++)
            {
                Line(ropes[2 + i], hook.position - Up * .12f, on ? Ring(i, bars ? over : crate.outer.z) : Vector3.zero, on);
                Line(ropes[6 + i], bars ? Ring(i, over) : Vector3.zero, bars ? Ring(i, crate.outer.z) : Vector3.zero, bars); Line(ropes[10 + i], bars ? Ring(i, over) : Vector3.zero, bars ? Ring((i + 1) % 4, over) : Vector3.zero, bars, 2.6f);
            }
        }
        Transform Rope()
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); DestroyImmediate(g.GetComponent<Collider>()); g.name = "liftRope"; rope ??= new Material(Shader.Find("KSP/Diffuse")) { color = new Color(.12f, .12f, .13f) };
            g.GetComponent<Renderer>().sharedMaterial = rope; g.transform.SetParent(part.transform, false); return g.transform;
        }
        static void Line(Transform t, Vector3 a, Vector3 b, bool on, float thick = 1f) { if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (!on) return; t.position = (a + b) / 2; t.rotation = Quaternion.FromToRotation(Vector3.up, b - a); t.localScale = new Vector3(.028f * thick, (b - a).magnitude / 2, .028f * thick); }
        public override string GetInfo() => $"Lifts crates up to {maxMass:0.0} t{(crane ? $", {Reach:0} m out" : $", {highest - lowest:0.0} m up")}.\nKeys: I and K up and down{(crane ? ", J and L turn, H and N out and in, Q and E turn the crate" : "")}. Action group 1 picks up and puts down. Put down over another crate or a truck bed it lines the load up by itself.";
    }
}
