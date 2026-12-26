using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BDArmory.WeaponMounts;

namespace BDArmory.Avionics
{
    /// <summary>
    /// A munitions loader: rack nodes that carry BDArmory munitions and a boom that moves them to and from another vessel's hardpoints.
    /// The boom carries a copy of the munition's looks; the part itself changes hands once, when the boom arrives, so an
    /// interrupted job loses nothing. Vehicle space: part x = right, part y = forward, minus part z = up.
    /// </summary>
    public partial class ModuleELELoader : PartModule
    {
        [KSPField] public bool crane;                    // lifts from above and fills launcher tubes; otherwise lifts from below to pylons, rails and bays
        [KSPField] public float retracted = 2f;          // pivot to boom tip with everything pulled in
        [KSPField] public float extended = 5f;
        [KSPField] public float stowYaw = 180f, stowPitch = 2f, stowLength = 2.2f;
        [KSPField] public Vector3 rackExit = Vector3.zero;    // x = sideways step out of the rack (0 = straight up), y = 1 towards the middle, z = height to clear
        [KSPField] public float topRow = 0f;             // munitions with their node above this height go straight up
        [KSPField] public float speed = 1.3f;            // m/s
        [KSPField] public float maxMass = 2f;            // t
        [KSPField] public float range = 45f;             // how far off a craft can stand and still be listed
        [KSPField] public float section = 6.6f;          // a boom longer than two of these per extra section gets more sections
        [KSPField(guiActive = true, guiName = "Loader")] public string status = "Ready";

        public class Job { public Hardpoint rack, slot; }       // rack.held goes on, slot.held comes off; either may be empty
        public readonly Queue<Job> jobs = new();
        public bool Busy { get; private set; }
        public int Done { get; private set; }
        public Vessel target;

        Transform yaw, pitch, ext1, ext2, head; Transform[] cables; Material rope;
        float aYaw, aPitch, aLen; Vector3 ext1At, ext2At;
        GameObject load; Part hidden; readonly List<Renderer> off = new();
        Vector3 hook, head0; Quaternion hookRot; bool working; Func<Pose> mouth;

        static void Say(string s) => ScreenMessages.PostScreenMessage(s, 4f, ScreenMessageStyle.UPPER_CENTER);

        public override void OnStart(StartState state)
        {
            yaw = part.FindModelTransform("boomYaw"); pitch = part.FindModelTransform("boomPitch"); ext1 = part.FindModelTransform("boomExt1"); ext2 = part.FindModelTransform("boomExt2"); head = part.FindModelTransform("boomHead");
            if (head != null) head0 = head.localPosition;
            if (ext1 != null) ext1At = ext1.localPosition; if (ext2 != null) ext2At = ext2.localPosition;
            aYaw = stowYaw; aPitch = stowPitch; aLen = stowLength; Pose(); StartRails(); if (HighLogic.LoadedSceneIsFlight && part.FindModelTransform("airlockLeft") != null) crew = LoaderCrew.On(this);
        }
        void OnDestroy() { StopRails(); Drop(); if (cables != null) foreach (var c in cables) if (c != null) Destroy(c.gameObject); }

        // ---------------- what the crew has to know
        LoaderCrew crew; Job doing; public LoaderCrew Crew => crew;
        public bool Load(out Vector3 mid, out Vector3 nose, out float len) { mid = nose = Vector3.zero; len = 0; if (load == null) return false; mid = load.transform.position + load.transform.rotation * loadMid; nose = load.transform.rotation * loadNose; len = loadLength; return true; }
        public bool Slot(out Vector3 mid, out Vector3 nose, out float len)
        {
            mid = nose = Vector3.zero; len = 0; if (doing == null || doing.slot.parent == null) return false; var m = doing.rack.held ?? doing.slot.held; if (m == null) return false; m = Rest(m);
            var fit = Hardpoints.Fit(m, doing.slot); var a = Frame(doing.slot); var rot = a.rotation * fit.rotation; mid = a.position + a.rotation * fit.position + rot * Hardpoints.Size(m).center; nose = rot * Hardpoints.NoseOf(m); len = Hardpoints.Length(m); return true;
        }
        public bool Moving(Part p) => p != null && (p == hidden || doing != null && (p == doing.rack.held || p == doing.slot.held));

        // ---------------- the panel and its menu entries
        [KSPEvent(guiActive = true, guiName = "Open loading panel", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 40f)] public void Panel() => LoadingPanel.Open(this);
        [KSPEvent(guiActive = true, guiName = "Fill empty hardpoints", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 40f)] public void FillEvent() { target ??= Nearby().FirstOrDefault(); Say(Fill()); }
        [KSPEvent(guiActive = true, guiName = "Stop loading", active = false, guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 40f)] public void Stop() { jobs.Clear(); stop = true; }
        [KSPAction("Fill empty hardpoints")] public void FillAction(KSPActionParam p) => FillEvent();
        bool stop;

        /// <summary>Parked craft close by with somewhere to put a munition, nearest first.</summary>
        public List<Vessel> Nearby() => FlightGlobals.VesselsLoaded.Where(v => v != null && v != vessel && !v.isEVA && !v.packed && (v.CoM - part.transform.position).magnitude < range && Slots(v).Count > 0).OrderBy(v => (v.CoM - part.transform.position).sqrMagnitude).ToList();
        public List<Hardpoint> Rack() => Hardpoints.On(vessel, true).Where(h => h.parent == part && (!heavy || h.held != null || Number(h.node) <= Rails)).OrderBy(h => h.node).ToList();
        /// <summary>Hardpoints this loader can serve: a crane fills tubes, a lift arm everything else.</summary>
        public List<Hardpoint> Slots(Vessel v) => Hardpoints.On(v).Where(h => h.axial == crane || heavy && Vector3.Dot(h.Out, vessel.upAxis) > .7f).ToList();
        public Dictionary<string, int> Stock() => Rack().Where(h => h.held != null).GroupBy(h => h.held.partInfo.name).ToDictionary(g => g.Key, g => g.Count());

        // ---------------- what to do
        /// <summary>Queues whatever it takes to get from what hangs there to what is wanted, from stock. want: hardpoint key -> munition, "" for empty. Returns a line for the user.</summary>
        public string Order(Dictionary<string, string> want)
        {
            if (Busy) return "Still working";
            string no = Blocked(); if (no != null) return no;
            var rack = Rack(); var used = new HashSet<Hardpoint>(); int low = 0; int on = 0, off = 0, missing = 0, far = 0, weighty = 0, wide = 0; float worst = 0; var plan = new List<Job>();
            foreach (var s in Slots(target))
            {
                if (!want.TryGetValue(s.Key, out var name)) continue;
                var now = s.held != null ? s.held.partInfo.name : ""; if (now == name) continue;
                Hardpoint r = null;
                if (name != "")
                {
                    r = rack.FirstOrDefault(q => !used.Contains(q) && q.held != null && q.held.partInfo.name == name);
                    if (r == null) { missing++; continue; }
                    if (r.held.mass > maxMass) { weighty++; continue; }
                }
                else { r = rack.FirstOrDefault(q => !used.Contains(q) && q.held == null); if (r == null) return "No free place on the rack to unload to"; }
                if (s.held != null && Wide(s.held) > Room) { wide++; continue; }
                if (!crane && !s.axial && Clear(r.held ?? s.held, s) < .04f) { low++; continue; }
                float over = Short(r.held ?? s.held, s); if (over > 0) { far++; worst = Mathf.Max(worst, over); continue; }
                used.Add(r); plan.Add(new Job { rack = r, slot = s }); if (name != "") on++; else off++;
            }
            if (!crane) plan = plan.OrderByDescending(j => Vector3.ProjectOnPlane(j.slot.World - Pivot, Up).sqrMagnitude).ToList();      // the furthest first, so what is loaded never stands in the way of the rest
            foreach (var j in plan) jobs.Enqueue(j);
            if (plan.Count > 0) { stop = false; Done = 0; StartCoroutine(Work()); }
            var say = new List<string>(); if (on > 0) say.Add($"loading {on}"); if (off > 0) say.Add($"unloading {off}"); if (missing > 0) say.Add($"{missing} not in stock"); if (weighty > 0) say.Add($"{weighty} too heavy"); if (wide > 0) say.Add($"{wide} too wide for {Rails} rails"); if (low > 0) say.Add($"{low} too close to the ground for the arm"); if (far > 0) say.Add($"{far} out of reach, drive {worst:0.0} m closer");
            return say.Count == 0 ? "Nothing to do" : char.ToUpper(say[0][0]) + string.Join(", ", say).Substring(1);
        }
        public string Fill()
        {
            if (target == null) return NoTarget;
            var left = Stock(); var want = new Dictionary<string, string>();
            foreach (var s in Slots(target)) if (s.held == null) { var n = left.TryGetValue(s.asBuilt, out int c) && c > 0 ? s.asBuilt : left.Where(k => k.Value > 0).Select(k => k.Key).FirstOrDefault(); if (n == null) break; left[n]--; want[s.Key] = n; }
            return want.Count == 0 ? left.Count == 0 ? "The rack is empty" : "Nothing is empty" : Order(want);
        }
        public string NoTarget => heavy ? "Park beside a missile launcher" : crane ? "Park beside a launcher (tubes only)" : "Park beside an aircraft or rail";
        public string Unload() => target == null ? NoTarget : Order(Slots(target).Where(s => s.held != null).Take(Rack().Count(r => r.held == null)).ToDictionary(s => s.Key, s => ""));

        // ---------------- restocking from weapon crates
        /// <summary>Crates the boom can reach that hold something this rack can carry.</summary>
        public List<ModuleELECrate> Crates() => ModuleELECrate.All.Where(c => c != null && c.vessel != null && c.vessel.loaded && !c.vessel.packed && c.Capacity > 0 && Carries(c.Prefab) && CrateShort(c) <= 0).OrderBy(c => (c.part.transform.position - part.transform.position).sqrMagnitude).ToList();
        /// <summary>How much closer the nearest useful crate has to be, negative when there is none about.</summary>
        public float CrateGap() { var l = ModuleELECrate.All.Where(c => c != null && c.vessel != null && c.vessel.loaded && c.Capacity > 0 && Carries(c.Prefab) && (c.part.transform.position - part.transform.position).magnitude < range).Select(CrateShort).ToList(); return l.Count == 0 ? -1 : l.Min(); }
        bool Carries(Part m) => m != null && m.mass <= maxMass && Wide(m) <= Room && Rack().Count > 0 && (!crane || heavy || Hardpoints.OwnNode(m, Rack()[0]) != null);
        float CrateShort(ModuleELECrate c) { float need = 0; if (heavy && !Busy) Cargo(c.Prefab); for (int i = 0; i < c.Capacity; i += Mathf.Max(1, c.Capacity - 1)) need = Mathf.Max(need, (Tip(Mid(c, i), .15f) - Pivot).magnitude); return need - Mathf.Min(extended, 21f); }
        Pose Mid(ModuleELECrate c, int i) { var p = c.Cell(i); return new Pose(p.position + p.rotation * Hardpoints.Size(c.Prefab).center, p.rotation); }

        /// <summary>Fills the empty rack places from the crates in reach, a fair share from each.</summary>
        public string Restock()
        {
            if (Busy) return "Still working"; var from = Crates(); if (from.Count == 0) { float g = CrateGap(); return g < 0 ? heavy ? ModuleELECrate.All.Any(c => c != null && c.Prefab != null && Wide(c.Prefab) > Room && (c.part.transform.position - part.transform.position).magnitude < range) ? "Those need fewer rails" : "No weapon crate nearby" : crane ? "No crate here with munitions for tubes" : "No weapon crate nearby" : g < .05f ? "The crates are empty" : $"Drive {g:0.0} m closer to the crate"; }
            if (vessel.packed || vessel.srfSpeed > .5f) return "Stop first"; var free = Rack().Where(r => r.held == null).ToList(); if (free.Count == 0) return "The rack is full";
            var left = from.ToDictionary(c => c, c => c.auto ? 99 : c.count); if (left.Values.All(n => n <= 0)) return "The crates are empty, refresh them";
            var plan = new Queue<(ModuleELECrate, Hardpoint)>(); int k = 0; foreach (var r in free) { for (int n = 0; n < from.Count && left[from[k % from.Count]] <= 0; n++) k++; var c = from[k++ % from.Count]; if (left[c] <= 0) break; left[c]--; plan.Enqueue((c, r)); }
            int all = plan.Count; stop = false; Done = 0; StartCoroutine(FromCrates(plan)); return $"Taking {all} from {(from.Count == 1 ? "the crate" : from.Count + " crates")}";
        }
        IEnumerator FromCrates(Queue<(ModuleELECrate, Hardpoint)> plan)
        {
            Busy = working = true; Events[nameof(Stop)].active = true; string end = "Ready";
            while (plan.Count > 0 && !stop)
            {
                var (c, r) = plan.Dequeue(); float until = Time.time + 5f; while (c != null && c.count < 1 && c.auto && Time.time < until && !stop) yield return null; if (c == null || c.count < 1 || c.Prefab == null) continue;
                var name = c.munition; var m = c.Prefab; if (heavy) Cargo(m); int i = c.count - 1; var rel = c.part.transform.position - part.transform.position; status = "Taking " + Hardpoints.Title(name);
                bool here() => !stop && c != null && c.vessel != null && !vessel.packed && !c.vessel.packed && (c.part.transform.position - part.transform.position - rel).magnitude < .5f && part.State != PartStates.DEAD;
                float h = Mathf.Min(Hardpoints.Size(m).size.x, Hardpoints.Size(m).size.y) / 2f; Func<Pose> cell(int n) => () => { var p = Mid(c, i); return n == 0 ? p : new Pose(p.position - c.part.transform.forward * (c.inner.z + .35f), p.rotation); }; Func<Pose> rk(int n) => () => RackWay(m, r)[n];
                yield return Swing(cell(1), h, here); if (!here()) break; yield return Go(cell(1), cell(0), h, here); if (!here()) break;
                c.Take(); load = Copy(m); yield return Go(cell(0), cell(1), h, here); if (!here()) break;
                yield return Arc(cell(1), rk(2), h, here); if (!here()) break;
                for (int n = 2; n > 0; n--) { yield return Go(rk(n), rk(n - 1), h, here); if (!here()) break; }
                if (!here()) break;
                Ready(m, r); var x = Hardpoints.Create(name, r); while (x.MoveNext()) { Brace(); yield return x.Current; } Brace(); Drop(); Done++;
            }
            if (stop) { end = "Stopped"; Say(end); } else if (plan.Count > 0) { end = "Stopped: something moved"; Say(end); }
            Drop(); working = Busy = false; Events[nameof(Stop)].active = false; status = end; if (end == "Ready") Say($"Rack restocked: {Done} taken");
        }
        /// <summary>Puts what is on the rack back into the crates, to make room for something else.</summary>
        public string ClearRack()
        {
            if (Busy) return "Still working"; if (Crates().Count == 0) return "Park next to a weapon crate first"; var l = Rack().Where(r => r.held != null).Select(r => r.held).ToList();
            Hardpoints.Quiet = true; try { foreach (var p in l) p.Die(); } finally { Hardpoints.Quiet = false; } return l.Count == 0 ? "The rack is empty already" : $"{l.Count} put back";
        }
        [KSPEvent(guiActive = true, guiName = "Restock from crates", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 40f)] public void RestockEvent() => Say(Restock());
        [KSPAction("Restock from crates")] public void RestockAction(KSPActionParam p) => RestockEvent();

        string Blocked()
        {
            if (target == null || !target.loaded) return NoTarget;
            if (vessel.packed || target.packed) return "Leave time warp first";
            if (target.srfSpeed > .5f || vessel.srfSpeed > .5f) return "Both have to be parked";
            foreach (var t in target.FindPartModulesImplementing<MissileTurret>()) if (t.turretEnabled) return "Switch the launcher off first";
            return null;
        }

        // ---------------- reach. The boom is one straight telescope on a turntable.
        public Vector3 Pivot => pitch.position;
        Vector3 Up => -part.transform.forward;
        /// <summary>Boom tip for a munition held at this pose.</summary>
        Vector3 Tip(Pose p, float half) { var middle = p.position; return heavy ? HeavyTip(p) : crane ? middle + vessel.upAxis.ToFloat() * 1.5f : middle - Up * (half + .24f); }
        /// <summary>How far out of reach a hardpoint is, zero when it can be served.</summary>
        float Short(Part m, Hardpoint s)
        {
            float need = 0; assume = crane && s.parent.FindModuleImplementing<ModuleELEErector>() != null ? LoadAngle(s.parent) : null; if (heavy) Cargo(m); var way = Way(m, s); assume = null; foreach (var w in way) need = Mathf.Max(need, (Tip(w, .15f) - Pivot).magnitude); return Mathf.Max(0, need - extended);
        }
        /// <summary>For tests: how far each step of the way is from the arm's root.</summary>
        public string ReachNote(Hardpoint s) { var m = s.held; if (m == null) return "empty"; var way = Way(m, s); return string.Join(" > ", way.Select(w => $"{(Tip(w, .15f) - Pivot).magnitude:0.0} (flat {Vector3.ProjectOnPlane(Tip(w, .15f) - Pivot, Up).magnitude:0.0}, up {Vector3.Dot(Tip(w, .15f) - Pivot, Up):0.0})")) + $", reach {extended:0.0}, clear {Clear(m, s):0.00}"; }
        // the munition's middle and attitude on its way out of the hardpoint: [0] in place, [last] clear of it
        List<Pose> Way(Part m, Hardpoint s)
        {
            m = Rest(m); var mid = Hardpoints.Size(m).center; var fit = Hardpoints.Fit(m, s); var a = Frame(s); var rot = a.rotation * fit.rotation; var at = a.position + a.rotation * fit.position + rot * mid; var nose = rot * Hardpoints.NoseOf(m);
            if (s.axial && Open(m, s, at, nose)) return WayOut(new Pose(at, rot), nose);
            if (s.axial && heavy && Vector3.Dot(nose, (Vector3)vessel.upAxis) > .7f) return WayOut(new Pose(at, rot), nose, Mathf.Max(Hardpoints.Length(m), s.parent.FindModuleImplementing<ModuleELECarrier>()?.length ?? 0) + .8f);      // straight up out of a standing tube, then tipped over
            if (s.axial) { float l = Mathf.Max(Hardpoints.Length(m), s.parent.FindModuleImplementing<ModuleELECarrier>()?.length ?? 0) + .5f; return new() { new Pose(at, rot), new Pose(at + nose * l, rot) }; }
            var outw = a.rotation * s.outward; float down = Vector3.Dot(outw, -Up) > .5f ? Mathf.Clamp(Clear(m, s), .05f, .7f) : .7f; var below = at + outw * down; var to = Vector3.ProjectOnPlane(Pivot - below, Up); float far = Mathf.Min(1.2f, Mathf.Max(0, to.magnitude - 1.5f));
            return new() { new Pose(at, rot), new Pose(below, rot), new Pose(below + Aside(m, s, below, nose, to.normalized) * far, rot) };
        }
        /// <summary>How far a munition can be let down below its mount before the arm under it touches the ground.</summary>
        float Clear(Part m, Hardpoint s)
        {
            m = Rest(m); var fit = Hardpoints.Fit(m, s); var a = Frame(s); var at = a.position + a.rotation * fit.position + a.rotation * fit.rotation * Hardpoints.Size(m).center; var z = Hardpoints.Size(m).size; float best = 99f;
            foreach (var h in Physics.RaycastAll(at, -Up, 12f, (1 << 0) | (1 << 15), QueryTriggerInteraction.Ignore)) { var q = h.collider.gameObject.layer == 0 ? h.collider.GetComponentInParent<Part>() : null; if (q != null && (q.vessel == s.parent.vessel || q.vessel == vessel)) continue; best = Mathf.Min(best, h.distance); }
            return best - Mathf.Min(z.x, z.y) / 2f - .30f;
        }
        /// <summary>The way out from under the craft that does not run into its wheels, doors or stores; straight to the loader if there is one.</summary>
        readonly Dictionary<string, (float t, float a)> asides = new();
        Vector3 Aside(Part m, Hardpoint s, Vector3 at, Vector3 nose, Vector3 to)
        {
            if (asides.TryGetValue(s.Key, out var was) && (Busy || Time.time - was.t < 5f)) return Quaternion.AngleAxis(was.a, Up) * to; float len = Hardpoints.Length(m), rad = Mathf.Min(Hardpoints.Size(m).size.x, Hardpoints.Size(m).size.y) * .3f, pick = 0;
            foreach (var k in new[] { 0f, 20f, -20f, 40f, -40f, 60f, -60f, 80f, -80f })
            {
                var d = Quaternion.AngleAxis(k, Up) * to; bool hit = false; foreach (var h in Physics.CapsuleCastAll(at - nose * (len / 2 - rad), at + nose * (len / 2 - rad), rad, d, 1.4f, 1 << 0, QueryTriggerInteraction.Ignore)) { if (h.distance <= 0) continue; var q = h.collider.GetComponentInParent<Part>(); if (q == null || q.vessel != s.parent.vessel || q == s.held || q == m) continue; hit = true; break; }
                if (!hit) { pick = k; break; }
            }
            asides[s.Key] = (Time.time, pick); return Quaternion.AngleAxis(pick, Up) * to;
        }
        /// <summary>The part's frame, or where a raised launcher has swung it.</summary>
        /// <summary>The heavy crane loads a launcher standing straight up; the small one cannot reach over the top.</summary>
        float LoadAngle(Part p) => heavy ? Mathf.Min(90f, p.FindModuleImplementing<BDArmory.WeaponMounts.ModuleTurret>()?.maxPitch ?? 90f) : 35f;
        static float? assume;      // the angle a launcher will be raised to, while its reach is worked out
        static Pose Frame(Hardpoint h)
        {
            var p = h.parent.transform; var t = h.parent.FindModuleImplementing<MissileTurret>(); var f = t != null ? h.parent.FindModelTransform(t.finalTransformName) : null;
            var live = f != null ? h.parent.FindModelTransform("restPose") : null;      // resizable launchers mark it themselves
            var pf = f == null ? null : live != null ? h.parent : h.parent.partInfo.partPrefab; var f0 = live != null ? live : pf != null ? pf.FindModelTransform(t.finalTransformName) : null;
            if (f0 == null) return new Pose(p.position, p.rotation);
            var q0 = Quaternion.Inverse(pf.transform.rotation) * f0.rotation; var p0 = pf.transform.InverseTransformPoint(f0.position);        // at rest, in part space
            var turned = assume != null ? f.parent.rotation * Quaternion.Euler(-assume.Value, 0, 0) : f.rotation; var rot = turned * Quaternion.Inverse(q0); return new Pose(f.position - rot * p0, rot);
        }

        // ---------------- working
        IEnumerator Work()
        {
            Busy = working = true; Events[nameof(Stop)].active = true; var t = target; var erect = t.FindPartModuleImplementing<ModuleELEErector>(); float was = 0; string end = "Ready";
            var rel = t.transform.position - part.transform.position; bool here() => !stop && t != null && t.loaded && !vessel.packed && !t.packed && (t.transform.position - part.transform.position - rel).magnitude < .6f && part.State != PartStates.DEAD;
            if (erect != null && crane)
            {
                was = erect.launchAngle; erect.launchAngle = LoadAngle(erect.part); erect.raised = true; status = "Raising launcher"; float to = Time.time + 20f;
                while (here() && !erect.Up && Time.time < to) yield return null;
            }
            var opened = new List<ModuleAnimateGeneric>(); foreach (var p in jobs.Where(j => j.slot.parent != null).Select(j => j.slot.parent).Distinct()) p.FindModuleImplementing<ModuleELERails>()?.ForLoading(); if (!crane) foreach (var p in jobs.Where(j => j.slot.parent != null).Select(j => j.slot.parent).Distinct()) { var bay = p.FindModuleImplementing<ModuleCargoBay>(); var door = bay == null ? null : p.Modules.OfType<ModuleAnimateGeneric>().ElementAtOrDefault(0); if (door != null && Mathf.Abs(door.animTime - bay.closedPosition) < .1f && !door.IsMoving()) { door.Toggle(); opened.Add(door); } }
            if (opened.Count > 0) { status = "Opening bay doors"; float to = Time.time + 12f; yield return null; while (here() && opened.Any(d => d != null && d.IsMoving()) && Time.time < to) yield return null; }
            while (jobs.Count > 0 && here())
            {
                var j = jobs.Dequeue(); Part up = j.rack.held, down = j.slot.held; if (up == null && down == null || j.slot.parent == null) continue;
                doing = j; status = up != null ? $"Loading {up.partInfo.title}" : $"Unloading {down.partInfo.title}";
                IEnumerator run = Trip(j, up, down, here); while (run.MoveNext()) yield return run.Current;
                if (!here()) break;
                Done++;
            }
            if (!here()) { end = stop ? "Stopped" : "Stopped: a vehicle moved"; Say(end); }
            doing = null; Drop(); jobs.Clear(); working = false; foreach (var d in opened) if (d != null && t != null && t.loaded) d.Toggle();
            if (erect != null && crane) { status = "Lowering launcher"; erect.raised = false; float to = Time.time + 20f; while (erect != null && erect.Angle > 0f && Time.time < to) yield return null; if (erect != null) { erect.launchAngle = was; } }
            foreach (var s in settle) if (s.rack.parent != null && s.slot.parent != null) { Ready(s.slot.held, s.rack); var x = Hardpoints.Exchange(s.rack, s.slot); while (x.MoveNext()) { Brace(); yield return x.Current; } Brace(); }
            settle.Clear(); foreach (var g in standIns) if (g != null) Destroy(g); standIns.Clear(); Show(veiled);
            Busy = false; Events[nameof(Stop)].active = false; status = end;
            if (end == "Ready") Say($"Loading finished: {Done} munition{(Done == 1 ? "" : "s")} moved");
        }

        // a raised launcher only takes parts when it is flat again; until then copies stand in for them
        readonly List<Job> settle = new(); readonly List<GameObject> standIns = new(); readonly List<Renderer> veiled = new();

        IEnumerator Trip(Job j, Part up, Part down, Func<bool> here)
        {
            var part0 = Rest(up ?? down); if (heavy) Cargo(part0); float half = Mathf.Min(Hardpoints.Size(part0).size.x, Hardpoints.Size(part0).size.y) / 2f;
            bool later = Frame(j.slot).rotation != j.slot.parent.transform.rotation && Quaternion.Angle(Frame(j.slot).rotation, j.slot.parent.transform.rotation) > .5f;
            Func<Pose> rk(Part m, int i) => () => RackWay(m, j.rack)[i]; Func<Pose> sl(Part m, int i) => () => Way(m, j.slot)[i];
            var way0 = Way(part0, j.slot); int n = way0.Count - 1; float h = half; bool tube = j.slot.axial && !Open(part0, j.slot, way0[0].position, way0[0].rotation * Hardpoints.NoseOf(part0));
            // go and fetch
            if (up != null)
            {
                yield return Swing(rk(up, 0), h, here); if (!here()) yield break;
                Hold(up); for (int i = 1; i < 3; i++) { yield return Go(rk(up, i - 1), rk(up, i), h, here); if (!here()) yield break; }
                yield return Arc(rk(up, 2), sl(up, n), h, here); if (!here()) yield break;
            }
            else { bool deep = heavy && tube && n > 1; yield return Swing(sl(down, deep ? 1 : n), h, here); if (!here()) yield break; if (deep) { mouth = sl(down, 1); yield return Go(sl(down, 1), sl(down, 0), h, here); if (!here()) yield break; } }      // the empty bar goes down to the nose
            GameObject swap = null;
            if (up != null)
            {
                if (crew != null) { var g = crew.Gate(here); while (g.MoveNext()) yield return g.Current; if (!here()) yield break; }
                for (int i = n; i > 0; i--) { if (i == 1 && crew != null && !tube) { var g = crew.Gate(here, 4f); while (g.MoveNext()) yield return g.Current; if (!here()) yield break; }
                    mouth = tube && i == 1 ? sl(up, 1) : null; yield return Go(sl(up, i), sl(up, i - 1), h, here); if (!here()) yield break; }
                if (down != null) Veil(down);        // the exchange: the new one is home, the old one leaves on the boom
                swap = load; load = null;
                if (heavy && tube && n > 1 && down == null) { mouth = sl(up, 1); yield return Go(sl(up, 0), sl(up, 1), h, here); if (!here()) { if (swap != null) standIns.Add(swap); yield break; } }      // and comes back up after letting go
            }
            if (down != null) { if (up == null) Hold(down); else { load = Copy(down); if (heavy) Cargo(Rest(down)); } }
            if (later) { if (swap != null) { var f = j.slot.parent.FindModelTransform(j.slot.parent.FindModuleImplementing<MissileTurret>().finalTransformName); swap.transform.SetParent(f, true); standIns.Add(swap); } if (hidden != null) { veiled.AddRange(off); off.Clear(); hidden = null; } settle.Add(j); }
            else
            {
                if (down != null && up == null) { }       // the part leaves the pylon only when it reaches the rack
                else { Ready(down, j.rack); var x = Hardpoints.Exchange(j.rack, j.slot); while (x.MoveNext()) { Brace(); yield return x.Current; } Brace(); Unhide(); if (swap != null) Destroy(swap); if (down != null) { Show(veiled); Hide(down); } }
            }
            if (down != null)
            {
                for (int i = 0; i < n; i++) { mouth = tube && i == 0 ? sl(down, 1) : null; yield return Go(sl(down, i), sl(down, i + 1), h, here); if (!here()) yield break; }
                yield return Arc(sl(down, n), rk(down, 2), h, here); if (!here()) yield break;
                for (int i = 2; i > 0; i--) { yield return Go(rk(down, i), rk(down, i - 1), h, here); if (!here()) yield break; }
                if (up == null && !later) { Ready(down, j.rack); var x = Hardpoints.Exchange(j.rack, j.slot); while (x.MoveNext()) { Brace(); yield return x.Current; } Brace(); }
                if (later) { load.transform.SetParent(part.transform, true); standIns.Add(load); load = null; if (hidden != null) { veiled.AddRange(off); off.Clear(); hidden = null; } }
                Drop();
            }
        }

        /// <summary>In the rack, out of its row, and up clear of everything.</summary>
        List<Pose> RackWay(Part m, Hardpoint r)
        {
            r = For(m, r); m = Rest(m);
            var fit = Hardpoints.Fit(m, r); var rot = part.transform.rotation * fit.rotation; var at = part.transform.TransformPoint(fit.position + fit.rotation * Hardpoints.Size(m).center); var l = part.transform.InverseTransformPoint(at);
            float s = Mathf.Sign(l.x); bool top = topRow != 0 && -r.at.z > topRow; float x = rackExit.x == 0 || top ? l.x : rackExit.y > 0 ? 0f : l.x + s * rackExit.x;
            var b = new Vector3(x, l.y, l.z); var c = new Vector3(x, l.y, -Mathf.Max(rackExit.z, -l.z + .3f));
            return new() { new Pose(at, rot), new Pose(part.transform.TransformPoint(b), rot), new Pose(part.transform.TransformPoint(c), rot) };
        }

        /// <summary>Time for the arm; it stands still while the crew takes cover.</summary>
        float Dt => crew != null && crew.Alarm ? 0 : Time.deltaTime;
        Pose now, barAt; float grip;
        IEnumerator Go(Func<Pose> a, Func<Pose> b, float half, Func<bool> here)
        {
            float d = (a().position - b().position).magnitude; float turn = Quaternion.Angle(a().rotation, b().rotation); if (d < .01f && turn < .5f) yield break; float dur = Mathf.Max(Mathf.Max(.6f, turn / 11f), d / (mouth != null ? speed * .8f : speed)), t = 0; var from = a();
            while (t < 1 && here()) { t = Mathf.Min(1, t + Dt / dur); float u = t * t * (3 - 2 * t); var p = a(); var q = b(); Carry(new Pose(Vector3.Lerp(p.position, q.position, u), Quaternion.Slerp(p.rotation, q.rotation, u)), half, mouth?.Invoke()); yield return null; }
            mouth = null;
        }
        /// <summary>Swings round the turntable instead of cutting across the vehicle.</summary>
        IEnumerator Arc(Func<Pose> a, Func<Pose> b, float half, Func<bool> here)
        {
            float t = 0, dur = 0;
            while (t < 1 && here())
            {
                var p = a(); var q = b(); var up = Up; var c = Pivot; Vector3 pa = p.position - c, qa = q.position - c; float ha = Vector3.Dot(pa, up), hb = Vector3.Dot(qa, up); Vector3 fa = pa - up * ha, fb = qa - up * hb; float ang = Vector3.SignedAngle(fa, fb, up);
                if (dur == 0) dur = Mathf.Max(1.5f, Mathf.Max(Mathf.Abs(ang) * Mathf.Deg2Rad * Mathf.Max(fa.magnitude, fb.magnitude) * .7f, Mathf.Abs(ha - hb)) / speed);
                t = Mathf.Min(1, t + Dt / dur); bool rise = heavy && hb > ha + 2f; float u = t * t * (3 - 2 * t), k = rise ? 1 - u : u, v = Mathf.Clamp01(k * 1.25f), w = Mathf.Clamp01((k - .35f) / .65f); w = w * w * (3 - 2 * w); if (rise) { v = 1 - v; w = 1 - w; }      // turns first, then comes down; going up it lifts first, then turns
                var dir = Quaternion.AngleAxis(ang * v, up) * fa.normalized;
                Carry(new Pose(c + dir * Mathf.Lerp(fa.magnitude, fb.magnitude, u) + up * Mathf.Lerp(ha, hb, w), Quaternion.Slerp(p.rotation, q.rotation, u)), half); yield return null;
            }
        }
        /// <summary>Moves the empty boom.</summary>
        IEnumerator Swing(Func<Pose> to, float half, Func<bool> here)
        {
            if (now.rotation == default) { var h0 = pitch.position + pitch.forward * aLen; if (heavy) { var q = new Pose(h0, to().rotation); h0 -= Hang(q) - h0; }      // the bar starts at the tip, wherever the munition will hang from
                now = new Pose(part.transform.InverseTransformPoint(crane ? h0 - Up * 1.5f : h0 + Up * (half + .24f)), Quaternion.Inverse(part.transform.rotation) * to().rotation); }
            var start = now; yield return Arc(() => new Pose(part.transform.TransformPoint(start.position), part.transform.rotation * start.rotation), to, half, here);
        }
        void Carry(Pose p, float half, Pose? stay = null)
        {
            var hang = stay ?? p; barAt = new Pose(part.transform.InverseTransformPoint(p.position), Quaternion.Inverse(part.transform.rotation) * p.rotation); now = new Pose(part.transform.InverseTransformPoint(hang.position), Quaternion.Inverse(part.transform.rotation) * hang.rotation); grip = half; working = true;
            if (load != null) { load.transform.rotation = p.rotation; load.transform.position = p.position - p.rotation * loadMid; }
            Aim();
        }

        // ---------------- the boom itself
        void Aim()
        {
            var at = part.transform.TransformPoint(now.position); hookRot = part.transform.rotation * now.rotation; hook = at; var d = part.transform.InverseTransformDirection(Tip(new Pose(at, hookRot), grip) - Pivot); float flat = new Vector2(d.x, d.y).magnitude;
            aYaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; aPitch = Mathf.Atan2(-d.z, flat) * Mathf.Rad2Deg; aLen = d.magnitude; Pose();
        }
        /// <summary>A long boom has more sections, each inside the one before.</summary>
        readonly List<Transform> more = new();
        void More()
        {
            if (more.Count > 0 || ext2 == null) return; var on = ext2; var mesh = ext2.Find("ext2Mesh"); if (mesh == null) return;
            for (int left = Mathf.CeilToInt((extended - retracted) / section) - 2; left > 0; left--)
            {
                var g = new GameObject("boomExt" + (more.Count + 3)) { layer = ext2.gameObject.layer }.transform; g.SetParent(on, false); float k = Mathf.Pow(.86f, more.Count + 1);
                var c = Instantiate(mesh.gameObject, g, false); c.name = mesh.name; c.transform.localPosition = Vector3.Scale(mesh.localPosition, new Vector3(k, k, 1)); c.transform.localScale = Vector3.Scale(mesh.localScale, new Vector3(k, k, 1)); more.Add(g); on = g;
            }
        }
        void Pose()
        {
            if (yaw == null || pitch == null) return;
            yaw.localRotation = Quaternion.Euler(0, aYaw, 0); pitch.localRotation = Quaternion.Euler(-aPitch, 0, 0);
            float e = Mathf.Clamp(aLen - retracted, -.4f, extended - retracted + .5f); More(); float each = e / (2 + more.Count); if (ext1 != null) ext1.localPosition = ext1At + Vector3.forward * each; if (ext2 != null) ext2.localPosition = ext2At + Vector3.forward * each; foreach (var x in more) x.localPosition = Vector3.forward * each;
            if (head == null) return;
            if (!working) { head.localRotation = Quaternion.identity; head.localPosition = head0; if (cables != null) foreach (var c in cables) c.gameObject.SetActive(false); return; }
            var nose = Vector3.forward; var m = load != null ? loadNose : nose; var ahead = hookRot * m;
            if (heavy) HeavyHead(new Pose(part.transform.TransformPoint(barAt.position), part.transform.rotation * barAt.rotation));
            else if (crane)
            {
                // spreader bar over the munition, on two slings from the hook line
                var up = Vector3.ProjectOnPlane(Up, ahead).normalized; head.rotation = Quaternion.LookRotation(ahead, up); head.position = hook + up * (grip * .45f + .28f);        // grip is measured over the fins, the bar sits on the body
                var tip = pitch.position + pitch.forward * aLen; cables ??= Enumerable.Range(0, 4).Select(_ => Rope()).ToArray();
                var e1 = head.position + ahead * .75f; var e2 = head.position - ahead * .75f; Line(cables[0], tip, e1); Line(cables[1], tip, e2); bool slides = load != null && mouth != null;
                if (slides) { var mid = load.transform.position + load.transform.rotation * loadMid; Line(cables[2], head.position, mid + load.transform.rotation * loadNose * loadLength * .42f); }     // let down on the winch
                else Line(cables[2], e1, hook + ahead * .75f, load != null);
                Line(cables[3], e2, hook - ahead * .75f, load != null && !slides);
            }
            else head.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(ahead, Up), Up);
        }
        Transform Rope()
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); DestroyImmediate(g.GetComponent<Collider>()); g.name = "loaderSling"; rope ??= new Material(Shader.Find("KSP/Diffuse")) { color = new Color(.12f, .12f, .13f) };
            g.GetComponent<Renderer>().sharedMaterial = rope; g.transform.SetParent(part.transform, false); return g.transform;
        }
        static void Line(Transform t, Vector3 a, Vector3 b, bool on = true) { t.gameObject.SetActive(on); if (!on) return; t.position = (a + b) / 2; t.rotation = Quaternion.FromToRotation(Vector3.up, b - a); t.localScale = new Vector3(.022f, (b - a).magnitude / 2, .022f); }

        public void LateUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || yaw == null) return;
            if (working) { if (now.rotation != default) Aim(); return; }
            if (aYaw == stowYaw && aLen == stowLength && aPitch == stowPitch) return;
            // home: pull in, lift, turn
            aLen = Mathf.MoveTowards(aLen, stowLength, speed * Time.deltaTime); bool turned = Mathf.Abs(Mathf.DeltaAngle(aYaw, stowYaw)) < .5f;
            aPitch = Mathf.MoveTowards(aPitch, turned ? stowPitch : Mathf.Max(stowPitch, crane ? 35f : 25f), 25f * Time.deltaTime);
            if (aPitch > (crane ? 30f : 20f) || turned) aYaw = turned ? stowYaw : Mathf.MoveTowardsAngle(aYaw, stowYaw, 35f * Time.deltaTime);
            if (Mathf.Abs(aYaw - stowYaw) > 1f && Mathf.Abs(Mathf.DeltaAngle(aYaw, stowYaw)) < .5f) aYaw = stowYaw;
            now = default; Pose();
        }

        // ---------------- the munition's looks on the boom
        Vector3 loadMid, loadNose; float loadLength;
        /// <summary>A raised launcher tips the model inside its missile and leaves the part lying: then the untipped one is measured and copied.</summary>
        static Part Rest(Part m) { var pre = m.partInfo?.partPrefab; return pre != null && pre != m && Vector3.Angle(Hardpoints.NoseOf(m), Hardpoints.NoseOf(pre)) > 1f ? pre : m; }
        void Hold(Part m) { load = Copy(m); Hide(m); }
        GameObject Copy(Part m)
        {
            var q = Rest(m); loadMid = Hardpoints.Size(q).center; loadNose = Hardpoints.NoseOf(q); loadLength = Hardpoints.Length(q); var g = Hardpoints.Looks(q);
            if (hiddenNow.Contains(m)) foreach (var r in g.GetComponentsInChildren<Renderer>(true)) if (r is MeshRenderer || r is SkinnedMeshRenderer) r.enabled = true;
            return g;
        }
        readonly HashSet<Part> hiddenNow = new();
        void Hide(Part m) { Unhide(); hidden = m; hiddenNow.Add(m); foreach (var r in m.FindModelComponents<Renderer>()) if (r.enabled) { r.enabled = false; off.Add(r); } }
        void Veil(Part m) { hiddenNow.Add(m); foreach (var r in m.FindModelComponents<Renderer>()) if (r.enabled) { r.enabled = false; veiled.Add(r); } }
        void Unhide() { Show(off); hidden = null; }
        void Show(List<Renderer> l) { foreach (var r in l) if (r != null) r.enabled = true; l.Clear(); hiddenNow.Clear(); }
        void Drop() { if (load != null) Destroy(load); load = null; Unhide(); }
    }

    static class UpAxisExtension { public static Vector3 ToFloat(this Vector3d v) => (Vector3)v; }
}
