using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    public partial class ModuleELECrate
    {
        /// <summary>The whole stack becomes part of an aircraft: it is tied down in there.</summary>
        internal bool JoinHold(Part on, Vector3 pos, Quaternion rot)
        {
            if (on == null || vessel == null || vessel.rootPart != part || vessel == on.vessel || vessel.packed || on.vessel.packed) return false;
            Place(pos, rot, on.Rigidbody.velocity); ownName = vessel.vesselName; ownType = vessel.vesselType.ToString(); var v = vessel; var host = on.vessel; var parts = v.parts.ToArray(); GameEvents.onActiveJointNeedUpdate.Fire(host); GameEvents.onActiveJointNeedUpdate.Fire(v); v.IgnoreGForces(20); host.IgnoreGForces(20); part.Couple(on);
            foreach (var p in parts) { if (!FlightGlobals.PersistentLoadedPartIds.ContainsKey(p.persistentId)) FlightGlobals.PersistentLoadedPartIds.Add(p.persistentId, p); if (p.protoPartSnapshot != null && !FlightGlobals.PersistentUnloadedPartIds.ContainsKey(p.protoPartSnapshot.persistentId)) FlightGlobals.PersistentUnloadedPartIds.Add(p.protoPartSnapshot.persistentId, p.protoPartSnapshot); }
            if (part.attachJoint != null) part.attachJoint.SetUnbreakable(true, true); return true;
        }
        internal Vessel LeaveHold()
        {
            var on = part.parent; if (on == null) return vessel; var all = Tree(); var host = vessel; var speed = part.Rigidbody.velocity; host.IgnoreGForces(20); System.Enum.TryParse(ownType, out VesselType type); if (type == VesselType.Debris) type = VesselType.Base; var name = string.IsNullOrEmpty(ownName) ? part.partInfo.title : ownName;
            part.Undock(new DockedVesselInfo { name = name, vesselType = type, rootPartUId = part.flightID }); var v = part.vessel; if (v == host) return v; v.vesselName = name; v.vesselType = type; v.IgnoreGForces(20); foreach (var p in all) if (p.Rigidbody != null) p.Rigidbody.velocity = speed; return v;
        }
        internal void Carry(Vector3 pos, Quaternion rot, Vector3 speed) => Place(pos, rot, speed);
        internal bool Rooted => vessel != null && vessel.rootPart == part; internal Vector3 Bottom => Under;
        internal void Hushed(Vessel host, bool on) { if (!on) { CollisionPairs.Free(this); return; } var l = new List<(Collider a, Collider b)>(); foreach (var a in Tree()) foreach (var x in a.GetComponentsInChildren<Collider>()) foreach (var b in host.parts) foreach (var y in b.GetComponentsInChildren<Collider>()) if (x != y) l.Add((x, y)); CollisionPairs.KeepApart(this, l); }
    }

    /// <summary>
    /// An aircraft hold with a ramp and a winch. Load: the ramp comes down, the cable runs out to the pallet, pulls it (and what is stacked on it) up the ramp and forward to a free place, then the straps go over and are ratcheted tight.
    /// Tied down it is part of the aircraft, so its weight and balance count. Part space: x right, y forward, height = -z.
    /// </summary>
    public class ModuleELECargoHold : PartModule
    {
        [KSPField] public float floor = .86f, front = 5f, back = -3.6f, width = 2.6f, height = 3.1f, maxLoad = 16f, reach = 25f;       // the room inside, m and t
        [KSPField] public Vector3 winch = new(0, 5.12f, 1.05f);                       // x, y, height
        [KSPField] public Vector3 hinge = new(0, -3.55f, .75f);
        [KSPField] public float rampLength = 4f, rampDown = 10.5f, rampShut = -38f, rampTime = 5f, pull = 1.1f;    // degrees below level when open; m/s
        [KSPField] public string rampName = "Ramp";
        [KSPField(isPersistant = true)] public bool open; [KSPField(isPersistant = true)] public string places = "";    // which part stands where
        [KSPField(guiActive = true, guiName = "Hold")] public string status = "Empty";
        enum Step { Idle, Ramp, Hook, Pull, Straps, Loose, Push, Clear } Step step; float t, now; ModuleELECrate load; Vector3 p0; Quaternion q0; float goalY, along, total; Transform ramp; Quaternion ramp0; LineRenderer cable; readonly Dictionary<ModuleELECrate, LineRenderer[]> straps = new(); AudioSource sound; static AudioClip motor, ratchet; int clicks;
        static Vector3 V(float x, float y, float h) => new(x, y, -h); Transform T => part.transform; Vector3 W(Vector3 v) => T.TransformPoint(V(v.x, v.y, v.z)); float Ground => hinge.z - Mathf.Sin(rampDown * Mathf.Deg2Rad) * rampLength;
        IEnumerable<ModuleELECrate> Inside => part.children.Select(c => c.FindModuleImplementing<ModuleELECrate>()).Where(c => c != null);
        public bool Busy => step != Step.Idle || dropping; bool dropping; public float Now => now;
        /// <summary>In flight: every stack goes out over the ramp, the rearmost first, and gets its parachute.</summary>
        [KSPEvent(guiActive = true, guiName = "Airdrop pallets")] public void Airdrop() { if (Busy) return; if (vessel.LandedOrSplashed) { Unload(); return; } if (!Inside.Any()) { Say("The hold is empty"); return; } if (DropChute.Height(vessel.CoM) < 60) { Say("Too low for an airdrop: at least 60 m"); return; } StartCoroutine(Dropping()); }
        [KSPAction("Airdrop pallets")] public void AirdropAction(KSPActionParam p) => Airdrop();
        System.Collections.IEnumerator Dropping()
        {
            dropping = true; open = true; while (now < .99f) yield return new WaitForFixedUpdate();
            foreach (var c in Inside.OrderBy(Y).ToList())
            {
                if (vessel == null || c == null || c.part.parent != part) continue; status = "Load away"; load = c; along = Y(c); Drop(c); var v = c.LeaveHold(); c.Hushed(vessel, true); float end = hinge.y - rampLength - c.outer.y * .5f - 1.5f, push = 0; bool turned = Vector3.Dot(c.part.transform.up, T.up) < 0;
                while (along > end && c != null && c.vessel != null && vessel != null) { push = Mathf.Min(6, push + 7 * Time.fixedDeltaTime); along -= push * Time.fixedDeltaTime; Pose(along, out var a, out var r); if (turned) r *= Quaternion.AngleAxis(180, Vector3.forward); v.IgnoreGForces(5); c.Carry(a, r, part.Rigidbody.velocity - T.up * push); yield return new WaitForFixedUpdate(); }
                load = null; DropChute.On(v); yield return new WaitForSeconds(.9f); if (c != null && vessel != null) c.Hushed(vessel, false);
            }
            dropping = false; open = false; status = "";
        }

        public override void OnStart(StartState s)
        {
            ramp = part.FindModelTransform(rampName); if (ramp != null) ramp0 = ramp.localRotation; now = open ? 1 : 0; Pose(); if (!HighLogic.LoadedSceneIsFlight) return; cable = Line("winch cable", .03f, new Color(.12f, .12f, .13f)); cable.enabled = false;
            sound = gameObject.AddComponent<AudioSource>(); sound.spatialBlend = 1; sound.minDistance = 4; sound.maxDistance = 90; sound.volume = GameSettings.SHIP_VOLUME * .5f; if (motor == null) { motor = Tone("winch", 1f, (q, r) => .22f * Mathf.Sin(q * 2 * Mathf.PI * 74) * (.7f + .3f * Mathf.Sin(q * 2 * Mathf.PI * 11)) + .05f * r); ratchet = Tone("ratchet", .05f, (q, r) => r * Mathf.Exp(-q * 110) * .7f); }
        }
        static AudioClip Tone(string n, float len, System.Func<float, float, float> f) { int k = (int)(22050 * len); var d = new float[k]; var r = new System.Random(4); for (int i = 0; i < k; i++) d[i] = f(i / 22050f, (float)r.NextDouble() * 2 - 1); var c = AudioClip.Create(n, k, 1, 22050, false); c.SetData(d, 0); return c; }
        LineRenderer Line(string n, float w, Color c) { var g = new GameObject(n); g.transform.SetParent(T, false); g.layer = part.gameObject.layer; var l = g.AddComponent<LineRenderer>(); l.useWorldSpace = false; l.startWidth = l.endWidth = w; l.numCornerVertices = 2; l.material = new Material(Shader.Find("KSP/Diffuse") ?? Shader.Find("Diffuse")) { color = c }; return l; }
        void Pose() { if (ramp != null) ramp.localRotation = ramp0 * Quaternion.AngleAxis(-Mathf.Lerp(rampShut, rampDown, now * now * (3 - 2 * now)), Vector3.right); }

        [KSPEvent(guiActive = true, guiActiveUnfocused = true, unfocusedRange = 12, guiName = "Load the nearest pallet")]
        public void LoadNearest()
        {
            if (Busy) return; if (!vessel.LandedOrSplashed || vessel.srfSpeed > .5) { Say("Stand still on the ground first"); return; }
            var c = ModuleELECrate.All.Where(q => q != null && q.Rooted && q.vessel != vessel && !q.vessel.packed && q.vessel.srfSpeed < .5 && (q.Bottom - W(hinge)).magnitude < reach).OrderBy(q => (q.Bottom - W(hinge)).sqrMagnitude).FirstOrDefault(); if (c == null) { Say($"No pallet within {reach:0} m of the ramp"); return; }
            if (c.outer.x > width) { Say("That pallet is too wide for the hold"); return; } if (c.Height > height) { Say($"The stack is {c.Height:0.0} m high, the hold only {height:0.0} m: take one off"); return; } if (c.Weight + Inside.Sum(q => q.Weight) > maxLoad) { Say($"Too heavy: the hold takes {maxLoad:0} t"); return; }
            if (!Room(c.outer.y, out goalY)) { Say("No room left in the hold"); return; } load = c; Go(Step.Ramp);
        }
        /// <summary>The most forward free stretch of floor.</summary>
        bool Room(float len, out float mid)
        {
            float edge = front - .35f; foreach (var c in Inside.OrderByDescending(Y)) { if (edge - (Y(c) + c.outer.y / 2) >= len + .1f) break; edge = Y(c) - c.outer.y / 2 - .15f; } mid = edge - len / 2; return mid - len / 2 >= back - .05f;
        }
        float Y(ModuleELECrate c) => T.InverseTransformPoint(c.Bottom).y;
        [KSPEvent(guiActive = true, guiActiveUnfocused = true, unfocusedRange = 12, guiName = "Unload the last pallet")]
        public void Unload() { if (Busy) return; if (!vessel.LandedOrSplashed || vessel.srfSpeed > .5) { Say("Stand still on the ground first"); return; } load = Inside.OrderBy(Y).FirstOrDefault(); if (load == null) { Say("The hold is empty"); return; } Go(Step.Loose); }
        [KSPEvent(guiActive = true, guiActiveUnfocused = true, unfocusedRange = 12, guiName = "Ramp up or down")] public void Toggle() { if (!Busy) open = !open; }
        [KSPAction("Ramp up or down")] public void RampAction(KSPActionParam p) => Toggle(); [KSPAction("Load the nearest pallet")] public void LoadAction(KSPActionParam p) => LoadNearest(); [KSPAction("Unload the last pallet")] public void UnloadAction(KSPActionParam p) => Unload();
        static void Say(string s) => ScreenMessages.PostScreenMessage(s, 4, ScreenMessageStyle.UPPER_CENTER);
        void Go(Step s) { step = s; t = 0; clicks = 0; if (s == Step.Ramp || s == Step.Loose) open = true; }

        // ---- the way: along the ground, up the ramp, over the edge, along the floor. y is measured in part space.
        void Path(float y, float half, out Vector3 at, out float pitch)
        {
            float H(float q) => q >= hinge.y ? floor : Mathf.Max(Ground + .03f, floor - (hinge.y - q) * Mathf.Tan(rampDown * Mathf.Deg2Rad)); float a = H(y + half * .8f), b = H(y - half * .8f); pitch = Mathf.Atan2(a - b, half * 1.6f) * Mathf.Rad2Deg; at = new Vector3(0, y, Mathf.Max((a + b) / 2, H(y)) + .01f);
        }
        void Pose(float y, out Vector3 pos, out Quaternion rot) { Path(y, load.outer.y / 2, out var at, out float pitch); pos = W(at); rot = T.rotation * Quaternion.AngleAxis(-pitch, Vector3.right); }

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed || part.Rigidbody == null || step == Step.Idle || dropping) return; float dt = Time.fixedDeltaTime; t += dt;
            if (step != Step.Straps && step != Step.Loose && (load == null || load.vessel == null) || vessel.srfSpeed > 3) { Stop("Loading stopped"); return; }
            switch (step)
            {
                case Step.Ramp: status = "Ramp coming down"; if (now >= .99f) { Go(Step.Hook); p0 = load.Bottom; q0 = load.part.transform.rotation; } break;
                case Step.Hook: status = "Cable going out"; if (t > 2.4f) { load.Hushed(vessel, true); p0 = load.Bottom; q0 = load.part.transform.rotation; along = hinge.y - Mathf.Max(rampLength + load.outer.y * .5f + .3f, 0); Pose(along, out var s, out _); total = Mathf.Max(.8f, (s - p0).magnitude / pull); Go(Step.Pull); } break;
                case Step.Pull:
                    {
                        load.vessel.IgnoreGForces(5); if (t < total) { float u = t / total, k = u * u * (3 - 2 * u); Pose(along, out var a, out var r); if (Vector3.Dot(q0 * Vector3.up, r * Vector3.up) < 0) r *= Quaternion.AngleAxis(180, Vector3.forward); load.Carry(Vector3.Lerp(p0, a, k), Quaternion.Slerp(q0, r, k), part.Rigidbody.velocity); status = "Pulling it to the ramp"; }       // swings into line first
                        else { along = Mathf.MoveTowards(along, goalY, pull * dt * Mathf.Clamp((goalY - along) * 1.5f + .15f, .15f, 1)); Pose(along, out var a, out var r); bool back = Vector3.Dot(load.part.transform.up, T.up) < 0; if (back) r *= Quaternion.AngleAxis(180, Vector3.forward); load.Carry(a, r, part.Rigidbody.velocity); status = $"Pulling it in, {goalY - along:0.0} m to go"; if (goalY - along < .01f) { if (load.JoinHold(part, a, r)) Go(Step.Straps); else Stop("Could not tie it down"); } } break;
                    }
                case Step.Straps: status = "Tying it down"; if (t > 5.2f) { status = ""; load = null; step = Step.Idle; open = false; Say("Tied down"); } break;
                case Step.Loose: status = "Untying it"; if (t > 3 && now >= .99f) { along = Y(load); Drop(load); load.LeaveHold(); load.Hushed(vessel, true); Go(Step.Push); } break;
                case Step.Push: { float end = hinge.y - rampLength - load.outer.y * .5f - 1.2f; load.vessel.IgnoreGForces(5); along = Mathf.MoveTowards(along, end, pull * dt); Pose(along, out var a, out var r); if (Vector3.Dot(load.part.transform.up, T.up) < 0) r *= Quaternion.AngleAxis(180, Vector3.forward); load.Carry(a, r, part.Rigidbody.velocity); status = $"Rolling it out, {along - end:0.0} m to go"; if (along - end < .01f) { load.vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, true); Go(Step.Clear); } break; }
                case Step.Clear: if (t > 1.5f) { load.Hushed(vessel, false); load = null; step = Step.Idle; } break;
            }
        }
        void Stop(string why) { if (load != null && load.vessel != null && load.vessel != vessel) load.Hushed(vessel, false); load = null; step = Step.Idle; Say(why); }

        // ---- what one sees
        void LateUpdate()
        {
            float goal = open ? 1 : 0; if (now != goal) { now = Mathf.MoveTowards(now, goal, Time.deltaTime / rampTime); Pose(); } if (!HighLogic.LoadedSceneIsFlight || cable == null) return;
            bool rope = load != null && (step == Step.Hook || step == Step.Pull || step == Step.Push); cable.enabled = rope; if (rope) { Vector3 a = V(winch.x, winch.y, winch.z), nose = load.part.transform.TransformPoint(new Vector3(0, (Vector3.Dot(load.part.transform.up, T.up) < 0 ? -1 : 1) * load.outer.y / 2, -(load.under + .15f))), b = T.InverseTransformPoint(nose); if (step == Step.Hook) b = Vector3.Lerp(a, b, Mathf.Clamp01(t / 1.9f)); cable.positionCount = 9; for (int i = 0; i < 9; i++) { float u = i / 8f; float slack = step == Step.Hook ? .5f : .04f; cable.SetPosition(i, Vector3.Lerp(a, b, u) + V(0, 0, -slack * 4 * u * (1 - u) * Mathf.Min(1, (b - a).magnitude / 6))); } }
            bool hum = rope || now != goal; if (hum && !sound.isPlaying) { sound.clip = motor; sound.loop = true; sound.Play(); } else if (!hum && sound.isPlaying && sound.loop) { sound.loop = false; sound.Stop(); }
            foreach (var c in Inside) if (!straps.ContainsKey(c)) straps[c] = Enumerable.Range(0, Mathf.Max(2, Mathf.RoundToInt(c.outer.y / 1.3f))).Select(_ => Line("strap", .055f, new Color(.80f, .42f, .08f))).ToArray();
            foreach (var k in straps.Keys.ToList()) { if (k == null || k.part.parent != part) { Drop(k); continue; } bool mine = k == load; Tie(k, !mine ? 1 : step == Step.Straps ? Mathf.Clamp01(t / 4.6f) : step == Step.Loose ? Mathf.Clamp01(1 - t / 2.6f) : 1); }
            if (status == "" || step == Step.Idle) { int n = Inside.Count(); status = n == 0 ? "Empty" : $"{n} stack{(n > 1 ? "s" : "")} tied down, {Inside.Sum(c => c.Weight):0.0} t"; }
        }
        void Drop(ModuleELECrate c) { if (c is null || !straps.TryGetValue(c, out var l)) return; foreach (var s in l) if (s != null) Destroy(s.gameObject); straps.Remove(c); }
        /// <summary>k 0..0.6: thrown over from the left, one after the other, still slack. 0.6..1: ratcheted tight, click by click.</summary>
        void Tie(ModuleELECrate c, float k)
        {
            var l = straps[c]; float y = Y(c), h = c.Height, w = c.outer.x / 2, rail = width / 2 - .1f; float tight = Mathf.Clamp01((k - .6f) / .4f); if (c == load && step == Step.Straps && tight > 0 && (int)(tight * 14) > clicks) { clicks = (int)(tight * 14); sound.PlayOneShot(ratchet); }
            for (int i = 0; i < l.Length; i++)
            {
                float yy = y + (l.Length == 1 ? 0 : Mathf.Lerp(-c.outer.y / 2 + .45f, c.outer.y / 2 - .45f, i / (l.Length - 1f))), g = Mathf.Clamp01(k / .6f * (l.Length + 1) - i * .9f), sag = (1 - tight) * .16f; var p = new[] { V(-rail, yy, floor), V(-w - .02f - sag, yy, floor + h * .55f), V(-w + .05f, yy, floor + h + .03f + sag * .5f), V(0, yy, floor + h + .04f + sag), V(w - .05f, yy, floor + h + .03f + sag * .5f), V(w + .02f + sag, yy, floor + h * .55f), V(rail, yy, floor) };
                l[i].enabled = g > .02f; float all = 0; for (int j = 1; j < p.Length; j++) all += (p[j] - p[j - 1]).magnitude; float left = all * g; int n = 1; var o = new List<Vector3> { p[0] }; for (; n < p.Length && left > 0; n++) { float d = (p[n] - p[n - 1]).magnitude; o.Add(Vector3.Lerp(p[n - 1], p[n], left / d)); left -= d; } l[i].positionCount = o.Count; l[i].SetPositions(o.ToArray());
            }
        }
        void OnDestroy() { foreach (var l in straps.Values) foreach (var s in l) if (s != null) Destroy(s.gameObject); }
    }

    /// <summary>Hangs a pallet stack, a vehicle or any other craft under a helicopter on a cable with four legs. Everything stays real physics: it swings.</summary>
    public class ModuleELESling : PartModule
    {
        [KSPField] public Vector3 hook = new(0, 1f, .35f); [KSPField] public float maxLoad = 16f, longest = 30f;      // x, y, height in part space
        [KSPField(isPersistant = true, guiActive = true, guiName = "Cable length", guiUnits = " m"), UI_FloatRange(minValue = 4, maxValue = 30, stepIncrement = 1)] public float length = 10;
        [KSPField(isPersistant = true)] public uint cargo; [KSPField(guiActive = true, guiName = "Sling")] public string status = "Nothing on the hook";
        Vessel load; ConfigurableJoint joint; Rigidbody held; Vector3 eye, half; float now, again; LineRenderer[] lines; Transform T => part.transform; Vector3 Hook => T.TransformPoint(new Vector3(hook.x, hook.y, -hook.z));
        public Vessel Hung => load; /// <summary>What hangs in the air on the hook, t.</summary>
        public float Weight => joint != null && load != null && !load.LandedOrSplashed ? (float)load.GetTotalMass() : 0f;
        /// <summary>How the load swings under the helicopter, m/s sideways.</summary>
        public Vector3 Swing => joint != null && held != null ? Vector3.ProjectOnPlane(held.velocity - part.Rigidbody.GetPointVelocity(Hook), vessel.upAxis) : Vector3.zero;
        /// <summary>Loose cable, m.</summary>
        public float Slack => joint != null && held != null ? Mathf.Max(0f, now - (held.transform.TransformPoint(eye) - Hook).magnitude) : 0f;
        /// <summary>Air under the load, m.</summary>
        public float LoadGap { get { if (load == null) return 0f; Vector3 up = vessel.upAxis, c = load.CoM; float low = 0f; foreach (var p in load.parts) foreach (var q in p.GetComponentsInChildren<Collider>()) { if (q.isTrigger || !q.enabled) continue; var e = q.bounds.extents; low = Mathf.Min(low, Vector3.Dot(q.bounds.center - c, up) - Mathf.Abs(up.x) * e.x - Mathf.Abs(up.y) * e.y - Mathf.Abs(up.z) * e.z); } float near = 99f; foreach (var h in Physics.RaycastAll(c, -up, 99f, (1 << 0) | (1 << 15) | (1 << 19), QueryTriggerInteraction.Ignore)) { var p = h.collider.GetComponentInParent<Part>(); if (p != null && (p.vessel == load || p.vessel == vessel)) continue; near = Mathf.Min(near, h.distance); } return Mathf.Max(0f, near + low); } }
        public override void OnStart(StartState s) { if (HighLogic.LoadedSceneIsFlight) Label(); }
        void Label() { Events[nameof(Grab)].guiName = joint != null ? "Let the load go" : "Hook on what is below"; }

        [KSPEvent(guiActive = true, guiName = "Hook on what is below")]
        public void Grab()
        {
            if (joint != null) { Drop(); return; } Vessel best = null; float near = 99; foreach (var v in FlightGlobals.VesselsLoaded) { if (v == null || v == vessel || v.packed || v.isEVA || v.vesselType == VesselType.Flag) continue; Vector3 d = v.CoM - Hook; float h = -Vector3.Dot(d, vessel.upAxis), side = Vector3.ProjectOnPlane(d, vessel.upAxis).magnitude; if (h < 0 || h > longest || side > 7 || side + h * .3f > near) continue; near = side + h * .3f; best = v; }
            if (best == null) { ModuleELECargoSay("Nothing under the hook: hover over the load, less than 7 m beside it"); return; } if (best.GetTotalMass() > maxLoad) { ModuleELECargoSay($"{best.vesselName} weighs {best.GetTotalMass():0.0} t, the hook takes {maxLoad:0} t"); return; } Hang(best);
        }
        [KSPAction("Hook on or let go")] public void GrabAction(KSPActionParam p) => Grab();
        static void ModuleELECargoSay(string s) => ScreenMessages.PostScreenMessage(s, 4, ScreenMessageStyle.UPPER_CENTER);
        void Hang(Vessel v)
        {
            load = v; cargo = v.persistentId; held = v.rootPart.Rigidbody; if (held == null) return; var b = Box(v, out var mid); half = b; eye = held.transform.InverseTransformPoint(mid + (Vector3)v.upAxis * Mathf.Min(2.5f, half.x + 1f)); now = Mathf.Max(1.5f, (held.transform.TransformPoint(eye) - Hook).magnitude + .2f);
            joint = part.gameObject.AddComponent<ConfigurableJoint>(); joint.autoConfigureConnectedAnchor = false; joint.connectedBody = held; joint.anchor = part.Rigidbody.transform.InverseTransformPoint(Hook); joint.connectedAnchor = eye; joint.xMotion = joint.yMotion = joint.zMotion = ConfigurableJointMotion.Limited; float m = (float)v.GetTotalMass(); joint.linearLimitSpring = new SoftJointLimitSpring { spring = m * 260, damper = m * 30 }; Limit(); joint.enableCollision = true; joint.breakForce = joint.breakTorque = float.PositiveInfinity;
            v.ActionGroups.SetGroup(KSPActionGroup.Brakes, false); v.IgnoreGForces(20); lines ??= Enumerable.Range(0, 5).Select(i => { var g = new GameObject("sling"); g.layer = part.gameObject.layer; var l = g.AddComponent<LineRenderer>(); l.positionCount = 2; l.startWidth = l.endWidth = i == 0 ? .05f : .03f; l.material = new Material(Shader.Find("KSP/Diffuse") ?? Shader.Find("Diffuse")) { color = new Color(.13f, .13f, .14f) }; return l; }).ToArray(); Label();
        }
        /// <summary>Half length and half width of the load's top, and the middle of its top.</summary>
        static Vector3 Box(Vessel v, out Vector3 top) { var t = v.rootPart.transform; Vector3 up = v.upAxis, f = Vector3.ProjectOnPlane(t.up, up).sqrMagnitude > .1f ? Vector3.ProjectOnPlane(t.up, up).normalized : Vector3.ProjectOnPlane(t.forward, up).normalized, r = Vector3.Cross(up, f); Vector3 lo = Vector3.one * 1e6f, hi = -lo; foreach (var p in v.parts) foreach (var c in p.GetComponentsInChildren<Collider>()) { if (c.isTrigger || !c.enabled) continue; Vector3 m = c.bounds.center - (Vector3)v.CoM, e = c.bounds.extents; foreach (var (a, i) in new[] { (r, 0), (up, 1), (f, 2) }) { float d = Vector3.Dot(m, a), x = Mathf.Abs(a.x) * e.x + Mathf.Abs(a.y) * e.y + Mathf.Abs(a.z) * e.z; lo[i] = Mathf.Min(lo[i], d - x); hi[i] = Mathf.Max(hi[i], d + x); } } var h = (hi - lo) / 2; top = (Vector3)v.CoM + up * hi.y; return new Vector3(Mathf.Clamp(h.x * .8f, .3f, 4), 0, Mathf.Clamp(h.z * .8f, .3f, 6)); }
        void Limit() { joint.linearLimit = new SoftJointLimit { limit = now }; }
        void Drop() { if (joint != null) Destroy(joint); joint = null; if (load != null) { load.IgnoreGForces(10); if (load.LandedOrSplashed || load.radarAltitude < 5) load.ActionGroups.SetGroup(KSPActionGroup.Brakes, true); } load = null; cargo = 0; status = "Nothing on the hook"; if (lines != null) foreach (var l in lines) if (l != null) l.enabled = false; Label(); }
        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed) { if (joint != null) { Destroy(joint); joint = null; } return; }
            if (joint == null) { if (cargo != 0 && Time.time > again) { again = Time.time + 1; var v = FlightGlobals.VesselsLoaded.Find(q => q != null && q.persistentId == cargo); if (v != null && !v.packed && (v.CoM - Hook).magnitude < longest + 15) Hang(v); } return; }
            if (load == null || held == null || load.state == Vessel.State.DEAD) { Drop(); return; } float goal = length; if (Mathf.Abs(now - goal) > .01f) { now = Mathf.MoveTowards(now, goal, 1.2f * Time.fixedDeltaTime); Limit(); }
            status = $"{load.vesselName}, {load.GetTotalMass():0.0} t{(load.LandedOrSplashed ? ", on the ground" : "")}";
        }
        void LateUpdate()
        {
            if (lines == null) return; bool on = joint != null && held != null; foreach (var l in lines) if (l != null) l.enabled = on; if (!on) return; Vector3 a = Hook, b = held.transform.TransformPoint(eye), up = held.transform.InverseTransformDirection(load.upAxis); lines[0].SetPosition(0, a); lines[0].SetPosition(1, b); var t = held.transform; Vector3 u = vessel.upAxis, f = Vector3.ProjectOnPlane(t.up, u).sqrMagnitude > .1f ? t.up : t.forward, r = Vector3.Cross(u, f).normalized; f = Vector3.Cross(r, u).normalized; float drop = Mathf.Min(2.5f, half.x + 1f);
            for (int i = 0; i < 4; i++) { lines[i + 1].SetPosition(0, b); lines[i + 1].SetPosition(1, b - u * drop + r * (half.x * ((i & 1) == 0 ? 1 : -1)) + f * (half.z * (i < 2 ? 1 : -1))); }
        }
        void OnDestroy() { if (joint != null) Destroy(joint); if (lines != null) foreach (var l in lines) if (l != null) Destroy(l.gameObject); }
    }

    /// <summary>An aircraft tug: drive backwards up to a nose wheel, the arms close round it and lift it. Then the plane follows, forwards and backwards. It can also bring the plane to a parking place by itself.</summary>
    public class ModuleELETug : PartModule
    {
        [KSPField] public Vector3 cradle = new(0, -1.55f, .22f); [KSPField] public float reach = 2.6f, lift = .16f, maxPlane = 400f, armOpen = 34f; [KSPField] public string armLeft = "ArmL", armRight = "ArmR";       // where the wheel's foot sits: x, y, height
        [KSPField(isPersistant = true)] public uint towed; [KSPField(guiActive = true, guiName = "Tug")] public string status = "Nothing hooked up";
        Vessel plane; ConfigurableJoint joint; Transform left, right; Quaternion l0, r0; float shut, up, again; TruckDriver driver; Rigidbody body; public Vessel Plane => plane; Vector3 Cradle => part.transform.TransformPoint(new Vector3(cradle.x, cradle.y, -cradle.z));
        public override void OnStart(StartState s) { left = part.FindModelTransform(armLeft); right = part.FindModelTransform(armRight); if (left != null) l0 = left.localRotation; if (right != null) r0 = right.localRotation; shut = towed != 0 ? 1 : 0; Pose(); Label(); }
        void Label() { bool on = towed != 0; Events[nameof(Grab)].guiName = on ? "Let the plane go" : "Take the nose wheel"; Events[nameof(Park)].guiActive = Events[nameof(PushBack)].guiActive = on; }
        void Pose() { if (left != null) left.localRotation = l0 * Quaternion.AngleAxis((1 - shut) * armOpen, Vector3.forward); if (right != null) right.localRotation = r0 * Quaternion.AngleAxis(-(1 - shut) * armOpen, Vector3.forward); }
        static void Say(string s) => ScreenMessages.PostScreenMessage(s, 4, ScreenMessageStyle.UPPER_CENTER);

        /// <summary>The foot of a plane's front wheel.</summary>
        public static bool NoseWheel(Vessel v, out Vector3 foot, out Part on)
        {
            foot = default; on = null; Vector3 hub = default; float best = -1e6f; Vector3 f = Vector3.ProjectOnPlane(v.ReferenceTransform.up, v.upAxis).normalized; int n = 0; float back = 1e6f; foreach (var w in v.FindPartModulesImplementing<ModuleWheelBase>()) { if (w.wheelColliderHost == null) continue; n++; Vector3 p = w.wheelColliderHost.position; float y = Vector3.Dot(p - (Vector3)v.CoM, f); back = Mathf.Min(back, y); if (y > best) { best = y; foot = p - (Vector3)v.upAxis * w.radius; on = w.part; hub = p; } } if (n > 0 && v.LandedOrSplashed && Physics.Raycast(hub + (Vector3)v.upAxis * .5f, -(Vector3)v.upAxis, out var g, 5, 1 << 15)) foot = g.point; return n >= 3 && best - back > 1f;
        }
        [KSPEvent(guiActive = true, guiName = "Take the nose wheel")]
        public void Grab()
        {
            if (towed != 0) { Drop(); return; } Vessel best = null; Vector3 at = default; Part on = null; float near = reach; foreach (var v in FlightGlobals.VesselsLoaded) { if (v == null || v == vessel || v.packed || !v.LandedOrSplashed || v.FindPartModuleImplementing<ModuleELETruck>() != null || !NoseWheel(v, out var p, out var q)) continue; float d = Vector3.ProjectOnPlane(p - Cradle, vessel.upAxis).magnitude; if (d < near) { near = d; best = v; at = p; on = q; } }
            if (best == null) { Say("No nose wheel between the arms: back the tug up to it"); return; } if (best.GetTotalMass() > maxPlane) { Say("That plane is too heavy"); return; } if (best.srfSpeed > 1) { Say("It is still rolling"); return; } Hook(best, at, on);
        }
        [KSPAction("Take or let go")] public void GrabAction(KSPActionParam p) => Grab();
        /// <summary>Is this plane on a tug? Then its pilot takes no orders.</summary>
        public static bool Holds(Vessel v) { foreach (var t in hooked) if (t != null && t.plane == v && v != null) return true; return false; }
        static readonly HashSet<ModuleELETug> hooked = new();
        void Hook(Vessel v, Vector3 foot, Part on)
        {
            body = on.Rigidbody ?? v.rootPart.Rigidbody; if (body == null) return; SmartPilot.Of(v)?.Player(PilotJob.None); plane = v; hooked.Add(this); towed = v.persistentId; up = 0; v.ActionGroups.SetGroup(KSPActionGroup.Brakes, false); vessel.IgnoreGForces(20); v.IgnoreGForces(20);
            // the wheel's foot is drawn into the cradle and lifted; the plane may turn round it freely, and nod a little
            joint = part.gameObject.AddComponent<ConfigurableJoint>(); joint.autoConfigureConnectedAnchor = false; joint.connectedBody = body; grip = part.Rigidbody.transform.InverseTransformPoint(foot); joint.anchor = grip; joint.connectedAnchor = body.transform.InverseTransformPoint(foot); joint.axis = Vector3.right; joint.secondaryAxis = Vector3.up; joint.xMotion = joint.yMotion = joint.zMotion = ConfigurableJointMotion.Free; joint.angularXMotion = joint.angularYMotion = joint.angularZMotion = ConfigurableJointMotion.Free; float m = Mathf.Clamp((float)v.GetTotalMass(), 8, 300); joint.xDrive = joint.yDrive = joint.zDrive = new JointDrive { positionSpring = m * 140, positionDamper = m * 26, maximumForce = m * 40 }; joint.enableCollision = false; joint.breakForce = joint.breakTorque = float.PositiveInfinity;
            freeAt = 0; Apart(v); Legs(false); foreach (var c in on.GetComponentsInChildren<Collider>()) if (c.enabled && !c.isTrigger && c.GetType().Name != "WheelCollider" && c.bounds.size.magnitude < 3 && (c.bounds.ClosestPoint(foot) - foot).magnitude < .5f) legs.Add(c); Legs(true); Label(); Say($"{v.vesselName} is on the tug");
        }
        public void Drop() { Legs(false); if (driver != null) driver.Finish(); driver = null; if (joint != null) Destroy(joint); joint = null; if (plane != null) { plane.ActionGroups.SetGroup(KSPActionGroup.Brakes, true); plane.IgnoreGForces(10); freeAt = Time.time + 2; last = plane; } plane = null; hooked.Remove(this); towed = 0; status = "Nothing hooked up"; Label(); }
        /// <summary>With a plane on the fork the tug keeps its feet, and while it pushes the two do not fold together.</summary>
        void Steady()
        {
            var rb = part.Rigidbody; Vector3 u = vessel.upAxis, w = rb.angularVelocity; float m = (float)vessel.GetTotalMass(); Vector3 mine = -part.transform.forward, tip = Vector3.Cross(mine, u), t = tip * m * 60 - Vector3.ProjectOnPlane(w, u) * m * 18;
            if (pushed >= 0) { float bend = Vector3.SignedAngle(Vector3.ProjectOnPlane(part.transform.up, u), Vector3.ProjectOnPlane(plane.ReferenceTransform.up, u), u); t += u * (Mathf.Clamp(bend, -30, 30) * Mathf.Deg2Rad * m * 30 - Vector3.Dot(w, u) * m * 15); }
            else { float bend = Vector3.SignedAngle(Vector3.ProjectOnPlane(part.transform.up, u), Vector3.ProjectOnPlane(plane.ReferenceTransform.up, u), u); if (Mathf.Abs(bend) > 50) t += u * (Mathf.Sign(bend) * Mathf.Min(Mathf.Abs(bend) - 50, 30) * Mathf.Deg2Rad * m * 40 - Vector3.Dot(w, u) * m * 10); }      // it does not fold up against the plane in a turn
            rb.AddTorque(t, ForceMode.Force);
        }
        /// <summary>In a turn the tug's own wheels would climb up the nose leg: the leg is not solid while it stands in the fork.</summary>
        void Legs(bool off) { foreach (var c in legs) if (c != null) c.enabled = !off; if (!off) legs.Clear(); }
        readonly List<Collider> legs = new();
        void Apart(Vessel v) { CollisionPairs.Free(this); var pairs = new List<(Collider a, Collider b)>(); foreach (var t in vessel.parts) foreach (var a in t.GetComponentsInChildren<Collider>()) foreach (var p in v.parts) foreach (var c in p.GetComponentsInChildren<Collider>()) if (a != c) pairs.Add((a, c)); CollisionPairs.KeepApart(this, pairs); }
        Vector3 grip; float scan, freeAt; Vessel last; bool Under(Vessel v) { if (v == null || !v.loaded) return false; var b = new Bounds(part.transform.position, Vector3.zero); foreach (var c in part.GetComponentsInChildren<Collider>()) b.Encapsulate(c.bounds); b.Expand(.4f); foreach (var p in v.parts) foreach (var c in p.GetComponentsInChildren<Collider>()) if (c.enabled && b.Intersects(c.bounds)) return true; return false; }      // they touch again once the tug has had time to drive off

        [KSPEvent(guiActive = false, guiName = "Bring it to a parking place")]
        public void Park()
        {
            if (plane == null) return; if (driver != null) { driver.Finish(); driver = null; status = "Stopped"; return; } Vector3 upv = vessel.upAxis, f = Vector3.ProjectOnPlane(vessel.ReferenceTransform.up, upv).normalized, spot; var a = SmartPilot.Of(plane); float r = Mathf.Max(8, Box(plane)); if (!GroundControl.Home(plane, out spot)) { spot = default; bool ok = false; for (int ring = 3; ring < 16 && !ok; ring++) for (int k = 0; k < 12 && !ok; k++) { var q = (Vector3)plane.CoM + Quaternion.AngleAxis(k * 30, upv) * f * ring * 25; if (GroundControl.Free(plane, q, r) && Clear(q, r)) { spot = q; ok = true; } } if (!ok) { Say("No free parking place near"); return; } }
            Vector3 way = Vector3.ProjectOnPlane(spot - (Vector3)plane.CoM, upv).normalized; int n = GroundControl.Take(plane, spot, r); driver = TruckDriver.Send(vessel, spot + way * (r * .5f + 4), way); driver.tows = true; driver.wait = up < lift; Say($"Bringing it to stand {n}");
        }
        static float Box(Vessel v) { float r = 0; foreach (var p in v.parts) foreach (var c in p.GetComponentsInChildren<Collider>()) r = Mathf.Max(r, Vector3.ProjectOnPlane(c.bounds.center - (Vector3)v.CoM, v.upAxis).magnitude + Mathf.Min(c.bounds.extents.magnitude, 12) * .6f); return r; }
        bool Clear(Vector3 q, float r) { foreach (var h in Physics.OverlapSphere(q + (Vector3)vessel.upAxis * (r + 1), r)) { var p = h.GetComponentInParent<Part>(); if (p == null || p.vessel != vessel && p.vessel != plane) return false; } return true; }
        float pushed = -1; Vector3 from; [KSPEvent(guiActive = false, guiName = "Push it back 30 m")] public void PushBack() { if (plane == null) return; if (pushed >= 0) { Halt(); return; } if (driver != null) { driver.Finish(); driver = null; } pushed = 0; from = vessel.mainBody.transform.InverseTransformPoint(vessel.CoM); vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, false); vessel.OnFlyByWire += Push; }
        void Halt() { pushed = -1; vessel.OnFlyByWire -= Push; vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, true); }
        void Push(FlightCtrlState c) { if (plane != null && up < lift) { c.wheelThrottle = 0; c.wheelSteer = 0; return; }      // first the wheel has to be up
            Vector3 f = vessel.ReferenceTransform.up; float v = Vector3.Dot(vessel.srf_velocity, f), bend = plane != null ? Vector3.SignedAngle(f, Vector3.ProjectOnPlane(-(Vector3)plane.ReferenceTransform.up, vessel.upAxis) * -1, vessel.upAxis) : 0; pushed = ((Vector3)vessel.CoM - vessel.mainBody.transform.TransformPoint(from)).magnitude; float want = Mathf.Min(2.2f, Mathf.Max(0, 30 - pushed) * .5f + .3f); c.wheelThrottle = Mathf.Clamp((-want - v) * 2.5f, -1, .4f); c.wheelSteer = Mathf.Clamp(bend * .03f, -.6f, .6f); if (pushed >= 30 || plane == null) Halt(); }
        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null) return; float want = towed != 0 ? 1 : 0; if (shut != want) { shut = Mathf.MoveTowards(shut, want, Time.fixedDeltaTime / 1.4f); Pose(); } if (towed == 0 && !vessel.packed && Time.time > scan) { scan = Time.time + .25f; foreach (var v in FlightGlobals.VesselsLoaded) if (v != null && v != vessel && !v.packed && v.LandedOrSplashed && (v.CoM - vessel.CoM).sqrMagnitude < 3600 && v.FindPartModuleImplementing<ModuleELETruck>() == null && NoseWheel(v, out var w, out _) && (w - Cradle).magnitude < 9) { if (last != v) { last = v; Apart(v); } freeAt = Time.time + 2; break; } }      // its nose passes over the cab while the tug backs up
            if (freeAt > 0 && Time.time > freeAt) { if (Under(last)) freeAt = Time.time + 1; else { freeAt = 0; last = null; CollisionPairs.Free(this); } }
            if (vessel.packed) { if (joint != null) { Destroy(joint); joint = null; } return; } if (joint == null) { if (towed != 0 && Time.time > again) { again = Time.time + 1; var v = FlightGlobals.VesselsLoaded.Find(q => q != null && q.persistentId == towed); if (v == null || v.packed) return; if (NoseWheel(v, out var p, out var on) && (p - Cradle).magnitude < reach + 2) Hook(v, p, on); else { towed = 0; Label(); } } return; }
            if (plane == null || body == null || plane.state == Vessel.State.DEAD || !plane.LandedOrSplashed && plane.radarAltitude > 15) { Drop(); return; } Steady(); if (up < lift) { if (shut >= 1 && (grip - part.Rigidbody.transform.InverseTransformPoint(Cradle)).sqrMagnitude < 1e-4f) up = Mathf.MoveTowards(up, lift, .16f * Time.fixedDeltaTime); grip = Vector3.MoveTowards(grip, part.Rigidbody.transform.InverseTransformPoint(Cradle), .5f * Time.fixedDeltaTime); joint.anchor = up > 0 ? part.Rigidbody.transform.InverseTransformPoint(Cradle + (Vector3)vessel.upAxis * up) : grip; }      // drawn in gently, then lifted
            if (driver != null) driver.wait = up < lift;
            if (plane.ActionGroups[KSPActionGroup.Brakes]) plane.ActionGroups.SetGroup(KSPActionGroup.Brakes, false); status = pushed >= 0 ? $"Pushing back, {30 - pushed:0} m to go" : driver != null ? "On the way to the stand" : $"{plane.vesselName}, {plane.GetTotalMass():0} t"; if (driver != null && (driver.There || driver.Stuck)) { bool ok = driver.There; driver.Finish(); driver = null; Say(ok ? $"{plane.vesselName} is parked" : "The tug is stuck"); if (ok) Drop(); }
        }
        void OnDestroy() { Legs(false); hooked.Remove(this); if (joint != null) Destroy(joint); if (driver != null) driver.Finish(); if (vessel != null) vessel.OnFlyByWire -= Push; }
    }
}
