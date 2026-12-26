using System; using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine;
namespace BDArmory.Avionics
{
    /// <summary>
    /// Fuel tanker. Two of its crew get out: one runs the hose to the parked craft and plugs it in, the other works the pump. The hose lies where
    /// the kerbal walked. They are light models without physics, the same ones the munitions loader uses.
    /// </summary>
    public class ModuleELEFueler : PartModule
    {
        [KSPField] public float rate = 45f, hose = 25f;
        [KSPField(guiActive = true, guiName = "Refuelling")] public string status = "Ready";
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Automatic"), UI_Toggle(enabledText = "On", disabledText = "Off")] public bool auto = true;
        public bool Busy { get; private set; } public double Given { get; private set; } public Vessel Target { get; private set; } public int Out => walkers.Count(w => w != null); public float HoseOut { get; private set; }
        static readonly string[] fuels = { "LiquidFuel", "Oxidizer", "MonoPropellant" }; Transform reel; float turned, look; bool stop; GameObject root; readonly List<Walker> walkers = new(); readonly HashSet<uint> done = new();
        Vector3 Up => (Vector3)vessel.upAxis;
        public override void OnStart(StartState s) { reel = part.FindModelTransform("fuelReel"); Events[nameof(Stop)].active = false; }
        void OnDestroy() => Away();

        [KSPEvent(guiActive = true, guiName = "Refuel nearest craft", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 40f)] public void Refuel() { var v = Thirsty(true).FirstOrDefault(); if (Busy) Say("Already refuelling"); else if (v == null) Say(Why()); else Begin(v); }
        [KSPEvent(guiActive = true, guiName = "Stop refuelling", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 40f)] public void Stop() => stop = true;
        [KSPAction("Refuel nearest craft")] public void RefuelAction(KSPActionParam p) => Refuel();
        static void Say(string s) => ScreenMessages.PostScreenMessage(s, 4f, ScreenMessageStyle.UPPER_CENTER);
        public void Begin(Vessel v) { if (Busy) return; Target = v; stop = false; StartCoroutine(Job()); }

        /// <summary>How much of what the tanker has the craft could still take.</summary>
        public double Room(Vessel v) { double n = 0; foreach (var f in fuels) if (Have(vessel, f) > 1) n += Need(v, f); return n; }
        static double Have(Vessel v, string f) { double n = 0; foreach (var p in v.parts) if (p.Resources.Contains(f)) n += p.Resources[f].amount; return n; }
        static double Need(Vessel v, string f) { double n = 0; foreach (var p in v.parts) if (p.Resources.Contains(f) && p.Resources[f].flowState) n += p.Resources[f].maxAmount - p.Resources[f].amount; return n; }
        IEnumerable<Vessel> Near() => FlightGlobals.VesselsLoaded.Where(v => v != null && v != vessel && !v.isEVA && !v.packed && v.LandedOrSplashed && v.srfSpeed < .5 && v.vesselType != VesselType.Debris && v.FindPartModuleImplementing<ModuleELEFueler>() == null && (v.CoM - vessel.CoM).magnitude < hose + 25f);
        public List<Vessel> Thirsty(bool any) => Near().Where(v => Room(v) > (any ? 1 : 20) && (any || !done.Contains(v.persistentId)) && Port(v, out var at, out _) && Vector3.Distance(at, Reel) < hose).OrderBy(v => (v.CoM - vessel.CoM).sqrMagnitude).ToList();
        string Why()
        {
            if (vessel.srfSpeed > .5) return "Stop the tanker first"; if (fuels.All(f => Have(vessel, f) < 1)) return "The tanker is empty"; var l = Near().ToList(); if (l.Count == 0) return "No parked craft nearby"; var t = l.Where(v => Room(v) > 1).ToList(); if (t.Count == 0) return "Everything nearby is full";
            float best = t.Min(v => Port(v, out var p, out _) ? Vector3.Distance(p, Reel) - hose : 99f); return best < 90 ? $"The hose is too short, drive {best:0.0} m closer" : "No tank to plug into";
        }
        public Vector3 Reel => reel != null ? reel.position : part.transform.position;

        /// <summary>The best place to plug in: on a fuel tank, low enough to reach, on the side of the tanker.</summary>
        public bool Port(Vessel v, out Vector3 at, out Vector3 away)
        {
            at = away = Vector3.zero; float best = 1e9f; var from = Reel; bool ok = false;
            foreach (var p in v.parts) { var t = p.FindModelTransform("GroundFuelPort"); if (t == null) continue; at = t.position; away = Vector3.ProjectOnPlane(t.forward, Up).normalized; return true; }   // a real fuel point beats a guess
            foreach (var p in v.parts)
            {
                if (!fuels.Any(f => p.Resources.Contains(f) && p.Resources[f].maxAmount > 5)) continue; var mid = p.transform.TransformPoint(p.CoMOffset); var dir = Vector3.ProjectOnPlane(from - mid, Up); if (dir.sqrMagnitude < .01f) continue; dir.Normalize();
                foreach (var a in new[] { 0f, 35f, -35f, 70f, -70f }) foreach (var z in new[] { .55f, .85f, 1.2f, 1.8f })
                {
                    var d = Quaternion.AngleAxis(a, Up) * dir; var g = Floor(mid, v); var o = g + Up * z + d * 8f; var hits = Physics.RaycastAll(o, -d, 9f, 1 << 0, QueryTriggerInteraction.Ignore).OrderBy(q => q.distance); var h = hits.FirstOrDefault(q => q.collider.GetComponentInParent<Part>()?.vessel == v); if (h.collider == null || h.collider.GetComponentInParent<Part>() != p) continue;
                    var stand = Floor(h.point + d * .3f, v); float score = Vector3.Distance(h.point, from) + 4f * Mathf.Max(0, Vector3.Dot(h.point - stand, Up) - .75f); if (score < best) { best = score; at = h.point; away = d; ok = true; }
                }
            }
            return ok;
        }
        internal Vector3 Floor(Vector3 p, Vessel skip = null)
        {
            var up = Up; float best = 1e9f; Vector3 at = p; foreach (var h in Physics.RaycastAll(p + up * .8f, -up, 14f, (1 << 0) | (1 << 15), QueryTriggerInteraction.Ignore)) { if (h.collider.gameObject.layer == 0 && h.collider.GetComponentInParent<Part>() != null) continue; if (h.distance < best) { best = h.distance; at = h.point; } } return at;
        }

        void Update()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed) return;
            if (!Busy && auto && Time.time > look) { look = Time.time + 3f; done.RemoveWhere(id => { var v = FlightGlobals.VesselsLoaded.FirstOrDefault(q => q.persistentId == id); return v == null || v.srfSpeed > 3; }); if (vessel.srfSpeed < .3 && Friend(out var t)) Begin(t); }
        }
        bool Friend(out Vessel t)
        {
            var mine = Team(vessel); t = Thirsty(false).FirstOrDefault(v => { var o = Team(v); return mine == null || o == null || o == mine; }); return t != null;
        }
        internal static string Team(Vessel v) => v.FindPartModuleImplementing<BDArmory.Control.MissileFire>()?.Team?.Name;

        /// <summary>Runs only while the crew can work, so cover and first aid do not use up the time for a step.</summary>
        float clock; bool Alarm => walkers.Any(w => w.brain.Alarm);
        IEnumerator Job()
        {
            Busy = true; Events[nameof(Stop)].active = true; var v = Target; var rel = v.transform.position - part.transform.position; bool still() => v != null && v.loaded && !v.packed && !vessel.packed && part.State != PartStates.DEAD && (v.transform.position - part.transform.position - rel).magnitude < .6f; bool here() => !stop && still(); Given = 0; string end = "Ready";
            if (!Port(v, out var at, out var away)) { Busy = false; yield break; }
            ModuleELEBoarding.Flap(v, true); var vt = v.transform; var pl = vt.InverseTransformPoint(at); var al = vt.InverseTransformDirection(away); Vector3 plug() => vt.TransformPoint(pl); Vector3 outw() => vt.TransformDirection(al);
            root = new GameObject("fuelCrew"); root.transform.SetParent(part.transform, false); Walker a = null, b = null; status = "Crew getting out";
            try { a = new Walker(this, false, root.transform); b = new Walker(this, true, root.transform); } catch (Exception e) { Debug.Log("[ELEFueler] no crew: " + e.Message); }
            if (a != null && b != null)
            {
                walkers.Add(a); a.Jump(Door(at, out var g1), g1, false); yield return new WaitForSeconds(.7f); walkers.Add(b); b.Jump(Door(at, out var g2), g2, false);
                var tail = part.transform.TransformPoint(new Vector3(0, -6.55f, 0)); var hold = Floor(tail); var pump = Floor(part.transform.TransformPoint(new Vector3(.86f, -6.5f, 0))); b.goal = part.transform.InverseTransformPoint(pump); a.goal = part.transform.InverseTransformPoint(hold); float to = clock + 20f; while (here() && !a.Near(.2f) && clock < to) yield return null;
                status = "Running out the hose"; a.hose = true; a.trail.Clear(); a.trail.Add(part.transform.InverseTransformPoint(hold)); var stand = Floor(plug() + outw() * .30f); a.goal = part.transform.InverseTransformPoint(stand); to = clock + 45f; b.pump = true;
                while (here() && !a.Near(.18f) && clock < to) yield return null; a.work = () => plug(); status = "Plugging in"; float t = 0; while (here() && t < 1.4f) { if (!a.brain.Busy) t += Time.deltaTime; yield return null; } a.plugged = here();
            }
            if (here())
            {
                status = "Pumping"; double all = Math.Max(1, fuels.Sum(f => Math.Min(Need(v, f), Have(vessel, f))));
                while (here()) { if (a != null && Alarm) { status = "Pump stopped, crew taking cover"; yield return null; continue; } double got = 0; foreach (var f in fuels) got += Pump(v, f, rate * Time.deltaTime); Given += got; status = $"Pumping, {Math.Min(100, Given / all * 100):0} %"; if (got < 1e-4) break; yield return null; }
                if (here()) { done.Add(v.persistentId); Say($"{v.vesselName} refuelled: {Given:0} units"); } else end = stop ? "Stopped" : "Stopped: something moved";
            }
            else end = stop ? "Stopped" : "Stopped: something moved";
            if (a != null && b != null && still())
            {
                status = "Taking the hose in"; a.plugged = false; yield return new WaitForSeconds(.5f); a.work = null; a.back = true; float to = clock + 45f; while (still() && a.trail.Count > 1 && clock < to) yield return null; a.hose = false; a.back = false; b.pump = false; status = "Crew getting in";
                foreach (var w in new[] { a, b }) { Door(plugSafe(), out var g); w.goal = part.transform.InverseTransformPoint(g); } to = clock + 20f; foreach (var w in new[] { a, b }) { while (still() && !w.Near(.35f) && clock < to) yield return null; var s = Door(plugSafe(), out var g); w.Jump(g, s, true); yield return new WaitForSeconds(.7f); }
                Vector3 plugSafe() => v != null ? plug() : at;
            }
            Away(); ModuleELEBoarding.Flap(v, false); status = end; Busy = false; Events[nameof(Stop)].active = false; Target = null; look = Time.time + 3f;
        }
        double Pump(Vessel v, string f, double most)
        {
            double n = Math.Min(most, Math.Min(Have(vessel, f), Need(v, f))); if (n <= 1e-6) return 0; double left = n, need = Need(v, f); foreach (var p in v.parts) if (p.Resources.Contains(f) && p.Resources[f].flowState) { var r = p.Resources[f]; double x = n * (r.maxAmount - r.amount) / need; r.amount = Math.Min(r.maxAmount, r.amount + x); }
            double have = Have(vessel, f); foreach (var p in vessel.parts) if (p.Resources.Contains(f)) { var r = p.Resources[f]; left = n * r.amount / have; r.amount = Math.Max(0, r.amount - left); } return n;
        }
        Vector3 Door(Vector3 near, out Vector3 ground)
        {
            Transform best = null; float d = 1e9f; foreach (var n in new[] { "airlockLeft", "airlockRight" }) { var t = part.FindModelTransform(n); if (t != null && (t.position - near).sqrMagnitude < d) { d = (t.position - near).sqrMagnitude; best = t; } }
            var p = best != null ? best.position : part.transform.position; var side = Vector3.ProjectOnPlane(Vector3.ProjectOnPlane(p - part.transform.position, part.transform.up), Up).normalized; ground = Floor(p + side * .5f); return Floor(p) + Up * .8f - side * .35f;
        }
        void Away() { foreach (var w in walkers) w.brain.Gone(); walkers.Clear(); if (root != null) Destroy(root); root = null; HoseOut = 0; }
        void LateUpdate()
        {
            if (walkers.Count == 0 || vessel == null) return; float dt = Mathf.Min(Time.deltaTime, .05f); if (!walkers.Any(w => w.brain.Busy)) clock += Time.deltaTime; if (walkers.Count == 2 && walkers[0].brain.Down && !walkers[1].brain.Busy) walkers[0].Swap(walkers[1]); foreach (var w in walkers) w.Tick(dt); float l = walkers[0].Length; if (reel != null) { reel.localRotation = Quaternion.AngleAxis(l / .30f * Mathf.Rad2Deg, Vector3.right); } HoseOut = l;
        }
        public string Note() => string.Join("; ", walkers.Select(w => w.Note())) + $"; hose {HoseOut:0.0} m";

        class Walker
        {
            public Vector3 goal; public bool hose, pump, plugged, back; public Func<Vector3> work; public readonly List<Vector3> trail = new(); public float Length;
            public CrewBrain brain; Vector3? dropped; readonly ModuleELEFueler f; LoaderCrew.Rig rig; Vector3 at, a, b; float yaw, walk, hop = -1, side = 1, bend; bool vanish, gone; Mesh tube; GameObject line, nozzle; static Material rubber, steel;
            public Walker(ModuleELEFueler m, bool her, Transform p) { f = m; rig = new LoaderCrew.Rig(her); rig.root.transform.SetParent(p, false); brain = new CrewBrain(P, Team(m.vessel), P.position); if (!her) { var s = Shader.Find("KSP/Diffuse"); if (rubber == null) rubber = new Material(s) { color = new Color(.05f, .05f, .055f) }; if (steel == null) steel = new Material(s) { color = new Color(.85f, .45f, .08f) }; line = new GameObject("fuelHose"); line.transform.SetParent(p, false); line.AddComponent<MeshFilter>().mesh = tube = new Mesh { name = "hose" }; tube.MarkDynamic(); line.AddComponent<MeshRenderer>().sharedMaterial = rubber; nozzle = GameObject.CreatePrimitive(PrimitiveType.Cylinder); DestroyImmediate(nozzle.GetComponent<Collider>()); nozzle.transform.SetParent(p, false); nozzle.transform.localScale = new Vector3(.075f, .10f, .075f); nozzle.GetComponent<Renderer>().sharedMaterial = steel; } }
            Transform P => f.part.transform; Vector3 W(Vector3 v) => P.TransformPoint(v); Vector3 L(Vector3 v) => P.InverseTransformPoint(v);
            /// <summary>The other one takes over this job, the hose stays where it is.</summary>
            public void Swap(Walker o) { if (hop >= 0 || o.hop >= 0) return; if (hose && dropped == null) Drop(); (rig, o.rig) = (o.rig, rig); (brain, o.brain) = (o.brain, brain); (at, o.at) = (o.at, at); (yaw, o.yaw) = (o.yaw, yaw); (walk, o.walk) = (o.walk, walk); }
            void Drop() { dropped = plugged && work != null ? L(work()) : at; bend = 0; }
            public bool Near(float d) => hop < 0 && dropped == null && !brain.Busy && Vector3.ProjectOnPlane(W(at) - W(goal), f.Up).magnitude < d;
            public void Jump(Vector3 x, Vector3 y, bool away) { a = L(x); b = L(y); hop = 0; vanish = away; at = a; goal = b; }
            public string Note() => $"{brain.Note} at {at.x:0.0},{at.y:0.0} goal {goal.x:0.0},{goal.y:0.0} hose {hose} plugged {plugged}";
            float Heading(Vector3 d) { var up = f.Up; d = Vector3.ProjectOnPlane(d, up); return d.sqrMagnitude < 1e-6f ? yaw : Vector3.SignedAngle(Vector3.ProjectOnPlane(P.up, up), d, up); }
            public void Tick(float dt)
            {
                if (gone) return; var up = f.Up; var pos = W(at); Vector3 face = Vector3.zero; float go = 0, lift = 0; bool air = false; Vector3? lh = null, rh = null;
                if (hop >= 0) { hop += dt / .65f; float u = Mathf.Min(1, hop); pos = Vector3.Lerp(W(a), W(b), u); lift = Mathf.Sin(u * Mathf.PI) * (vanish ? .45f : .28f); face = W(b) - W(a); air = true; at = L(pos); if (hop >= 1) { hop = -1; if (vanish) { gone = true; rig.root.SetActive(false); if (line != null) line.SetActive(false); if (nozzle != null) nozzle.SetActive(false); return; } } }
                else
                {
                    if (brain.Tick(dt, true, rig, ref pos, ref yaw, ref walk, up, Heading, Steer, p => f.Floor(p))) { at = L(pos); if (hose && dropped == null) Drop(); Lying(up); return; }
                    if (dropped != null && Vector3.ProjectOnPlane((plugged ? W(goal) : W(dropped.Value)) - pos, up).magnitude < .2f) dropped = null;
                    var work = dropped == null ? this.work : null; var g = dropped != null ? plugged ? W(goal) : W(dropped.Value) : back && trail.Count > 0 ? W(trail[trail.Count - 1]) : W(goal); var d = Vector3.ProjectOnPlane(g - pos, up); float far = d.magnitude; if (back && dropped == null && far < .25f && trail.Count > 1) trail.RemoveAt(trail.Count - 1);
                    if (far > .06f && work == null) { var dir = back ? d / far : Steer(pos, d / far, far); go = Mathf.Min((hose ? 1.25f : 1.6f) * brain.Pace, far * 5); pos += dir * Mathf.Min(go * dt, far); face = dir; }
                    var fl = f.Floor(pos); pos += up * Mathf.Clamp(Vector3.Dot(fl - pos, up), -3 * dt, 3 * dt); at = L(pos); if (hose && dropped == null && !back && trail.Count > 0 && (at - trail[trail.Count - 1]).magnitude > .5f) trail.Add(at);
                }
                bool held = hose && dropped == null; var wk = held ? work : null; if (wk != null) face = wk() - pos; if (pump && go < .1f) face = P.up; yaw = Mathf.MoveTowardsAngle(yaw, Heading(face), 400 * dt); var fwd = Quaternion.AngleAxis(yaw, up) * Vector3.ProjectOnPlane(P.up, up).normalized; var right = Vector3.Cross(up, fwd); walk += go * dt / .36f * Mathf.PI * 2; float amp = air ? 0 : Mathf.Clamp01(go / 1.1f); bend = Mathf.MoveTowards(bend, wk != null ? 1 : 0, dt * 2.5f);
                var foot = pos + up * (lift + Mathf.Abs(Mathf.Sin(walk)) * .018f * amp); Vector3 grip = foot + up * .34f + fwd * .16f + right * .06f, aim = fwd; if (wk != null) { var w = wk(); grip = Vector3.Lerp(grip, w, bend); aim = (w - (foot + up * .4f)).normalized; }
                if (held) { rh = grip; lh = plugged ? (Vector3?)null : grip - aim * .10f - right * .03f; }
                else if (pump && go < .1f) { rh = foot + up * (.50f + .02f * Mathf.Sin(Time.time * 5)) + fwd * .22f + right * .06f; lh = foot + up * .36f + fwd * .2f - right * .08f; }
                rig.Pose(foot, Quaternion.LookRotation(fwd, up), lh, rh, walk, amp, air, 6 * amp + (hose && go > .1f ? 8 : 0) + 6 * bend, pump ? 8 : 0);
                if (hose && !held) { Lying(up); return; } if (line == null) return; line.SetActive(hose); nozzle.SetActive(hose); if (!hose) { Length = 0; return; } nozzle.transform.position = grip - aim * .085f; nozzle.transform.rotation = Quaternion.FromToRotation(Vector3.up, aim); Hose(grip - aim * .18f, foot, up, fwd);
            }
            /// <summary>The hose while nobody holds it: on the ground, or still in the aircraft.</summary>
            void Lying(Vector3 up)
            {
                if (line == null || !hose || dropped == null) return; line.SetActive(true); nozzle.SetActive(true); var e = plugged && this.work != null ? this.work() : W(dropped.Value) + up * .06f; var foot = plugged ? W(goal) : W(dropped.Value); var aim = plugged ? (e - foot - up * .4f).normalized : Vector3.ProjectOnPlane(foot - (trail.Count > 1 ? W(trail[trail.Count - 2]) : f.Reel), up).normalized; if (aim == Vector3.zero) aim = P.up;
                nozzle.transform.position = e - aim * .085f; nozzle.transform.rotation = Quaternion.FromToRotation(Vector3.up, aim); Hose(e - aim * .18f, foot, up, aim);
            }
            readonly List<Vector3> pts = new(), vs = new(), ns = new(); readonly List<int> tr = new();
            /// <summary>A round hose from the reel over the tail to the ground, along the way walked, and up to the hand.</summary>
            void Hose(Vector3 hand, Vector3 foot, Vector3 up, Vector3 fwd)
            {
                pts.Clear(); var r = f.Reel; pts.Add(r - P.up * .28f); pts.Add(P.TransformPoint(new Vector3(0, -6.12f, .02f))); pts.Add(P.TransformPoint(new Vector3(0, -6.32f, .55f))); for (int i = 0; i < trail.Count; i++) { var w = W(trail[i]); if (Vector3.ProjectOnPlane(w - foot, up).magnitude < .45f && i > 0) continue; pts.Add(w + up * .035f + Vector3.Cross(up, fwd) * (.10f * Mathf.Sin(i * .9f) * Mathf.Min(1, i / 3f))); }
                pts.Add(foot - fwd * .30f + up * .05f); pts.Add(foot - fwd * .02f + up * .16f + Vector3.Cross(up, fwd) * .16f); pts.Add(hand);
                vs.Clear(); ns.Clear(); tr.Clear(); int n = pts.Count, k = 0; Length = 0; const int S = 7; for (int i = 0; i < n - 1; i++) { Vector3 p0 = pts[Mathf.Max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(n - 1, i + 2)]; Length += (p2 - p1).magnitude; int m = i == n - 2 ? 4 : 3; for (int q = 0; q < m; q++) { float t = q / 3f; var c = Cat(p0, p1, p2, p3, t); var d = (Cat(p0, p1, p2, p3, t + .05f) - c).normalized; if (d == Vector3.zero) d = up; var x = Vector3.Cross(d, Mathf.Abs(Vector3.Dot(d, up)) > .95f ? fwd : up).normalized; var y = Vector3.Cross(x, d); for (int s = 0; s < S; s++) { float an = s * Mathf.PI * 2 / S; var e = x * Mathf.Cos(an) + y * Mathf.Sin(an); vs.Add(line.transform.InverseTransformPoint(c + e * .028f)); ns.Add(line.transform.InverseTransformDirection(e)); } if (k > 0) for (int s = 0; s < S; s++) { int A = (k - 1) * S + s, B = (k - 1) * S + (s + 1) % S; tr.Add(A); tr.Add(A + S); tr.Add(B); tr.Add(B); tr.Add(A + S); tr.Add(B + S); } k++; } }
                tube.Clear(); tube.SetVertices(vs); tube.SetNormals(ns); tube.SetTriangles(tr, 0); tube.RecalculateBounds();
            }
            static Vector3 Cat(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
            Vector3 Steer(Vector3 p, Vector3 dir, float far)
            {
                var up = f.Up; foreach (var x in new[] { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 120f, -120f }) { var d = Quaternion.AngleAxis(x * side, up) * dir; bool hit = false; foreach (var h in Physics.SphereCastAll(p + up * .42f, .15f, d, Mathf.Min(.6f, far), 1 << 0, QueryTriggerInteraction.Ignore)) if (h.distance > 0) { hit = true; break; } if (!hit) { if (x != 0) side = Mathf.Sign(x) * side; return d; } } return dir;
            }
        }
    }
}
