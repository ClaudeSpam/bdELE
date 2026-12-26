using System.Collections; using System.Collections.Generic; using System.Globalization; using System.Linq; using UnityEngine;
namespace ELESupercarrier
{
    /// <summary>
    /// The machines on deck: a tractor that tows parked craft to a catapult or lift, a crash crane that clears wrecks over the stern, a fire truck that fights
    /// the ship's fires, and two carts that go out with the deck crew. They are shapes without weight or colliders; what they tow and hoist is real.
    /// Ship space: x right, y forward, z up, deck at 0.
    /// </summary>
    public class ModuleELECarrierGear : PartModule
    {
        [KSPField] public string gear = "", wheels = "", edgeL = "", edgeR = "", blocks = "", stern = "8,-106"; [KSPField] public float see = 420f, towSpeed = 1.6f, hookReach = 6.92f, hookHigh = 6.68f, craneLimit = 40f;
        [KSPField(guiActive = true, guiName = "Tractor", groupName = "gear", groupDisplayName = "Deck gear", groupStartCollapsed = false)] public string status = "Waiting";
        [KSPField(guiActive = true, guiName = "Crash crane", groupName = "gear")] public string craneStatus = "Waiting"; [KSPField(guiActive = true, guiName = "Fire truck", groupName = "gear")] public string fireStatus = "Waiting";
        [KSPField(isPersistant = true, guiActive = true, guiName = "Tow to", groupName = "gear"), UI_ChooseOption(scene = UI_Scene.Flight, options = new[] { "0", "1", "2", "3", "4", "5" }, display = new[] { "Catapult 1", "Catapult 2", "Catapult 3", "Centre lift", "After lift", "Forward lift" })] public string target = "0";

        /// <summary>Stands at a parked craft or drives; for tests and other plugins.</summary>
        public Vector3 Where(string kind) { var u = units.Find(q => q.kind == kind); return u != null ? u.at : new Vector3(0, 0, -99); }
        public class Unit { public string kind; public Vector3 home, at; public float face, homeFace, radius = 1.4f, top = 3f, turn = 45f, speed, roll, spin; public GameObject g; public Transform[] wheel, gun; public float[] size; public Transform hook, cable; public readonly List<Vector3> way = new(); public Vector3 goal; public float goalFace; public bool driven; public ParticleSystem[] spray; public Quaternion[] wheelRest; public bool There => way.Count == 0 && Mathf.Abs(Mathf.DeltaAngle(face, goalFace)) < 2f; }
        public readonly List<Unit> units = new(); Unit tug, truck, crane, trolley, power; ModuleELEFlightDeck deck; ModuleELEDeckCrew crew; ModuleELECarrierHull hull; ModuleELECatapult[] cats; ModuleELEDeckLift[] lifts; Vector2[] left, right; Rect[] solid; float next; bool seen; public bool Seen => seen;
        static float F(string s) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : 0;
        static Vector2[] Points(string s) => s.Split('|').Select(q => q.Split(',')).Where(q => q.Length == 2).Select(q => new Vector2(F(q[0]), F(q[1]))).OrderBy(q => q.x).ToArray();
        static float Edge(Vector2[] e, float y) { if (e.Length == 0) return 0; for (int i = 1; i < e.Length; i++) if (y < e[i].x) return Mathf.Lerp(e[i - 1].y, e[i].y, Mathf.InverseLerp(e[i - 1].x, e[i].x, y)); return e[e.Length - 1].y; }
        static Vector3 Nose(float face) { float f = face * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(f), Mathf.Cos(f), 0); } static float Face(Vector3 d) => Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;

        public override void OnStart(StartState s)
        {
            Events[nameof(Choose)].guiName = "Tractor: next craft"; if (!HighLogic.LoadedSceneIsFlight) return;
            deck = part.FindModuleImplementing<ModuleELEFlightDeck>(); crew = part.FindModuleImplementing<ModuleELEDeckCrew>(); hull = part.FindModuleImplementing<ModuleELECarrierHull>(); cats = part.FindModulesImplementing<ModuleELECatapult>().ToArray(); lifts = part.FindModulesImplementing<ModuleELEDeckLift>().ToArray();
            left = Points(edgeL); right = Points(edgeR); solid = blocks.Split('|').Select(q => q.Split(',')).Where(q => q.Length == 4).Select(q => Rect.MinMaxRect(F(q[0]), F(q[2]), F(q[1]), F(q[3]))).ToArray();
            var size = wheels.Split('|').Select(q => q.Split(':')).Where(q => q.Length == 2).ToDictionary(q => q[0], q => F(q[1]));
            foreach (var q in gear.Split('|').Select(p => p.Split(',')).Where(p => p.Length > 6))      // kind,model,x,y,heading,radius,top speed
            {
                var g = GameDatabase.Instance.GetModel("ELESupercarrier/Parts/" + q[1].Trim()); if (g == null) { Debug.LogWarning("[ELE carrier]: no model " + q[1]); continue; }
                foreach (var c in g.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c); g.name = "deckgear " + q[0]; g.transform.SetParent(part.transform, false); g.SetActive(false); var all = g.GetComponentsInChildren<Transform>(true);
                var u = new Unit { kind = q[0].Trim(), home = new Vector3(F(q[2]), F(q[3])), homeFace = F(q[4]), radius = F(q[5]), top = F(q[6]), g = g, wheel = all.Where(t => t.name.StartsWith("wheel")).ToArray(), gun = all.Where(t => t.name.StartsWith("nozzle")).ToArray(), hook = all.FirstOrDefault(t => t.name == "hook"), cable = all.FirstOrDefault(t => t.name == "cable") };
                u.roll = size.TryGetValue(u.kind, out float r) ? r : .33f; u.at = u.goal = u.home; u.face = u.goalFace = u.homeFace; if (u.kind == "crane") u.turn = 22f; units.Add(u); Place(u);
            }
            Unit K(string k) => units.Find(u => u.kind == k); tug = K("tug"); truck = K("fire"); crane = K("crane"); trolley = K("trolley"); power = K("power"); foreach (var u in units) if (u.gun.Length > 0) u.spray = u.gun.Select(Spray).ToArray();
        }
        void OnDestroy() { Drop(null); Unhook(false); foreach (var u in units) if (u.g != null) Destroy(u.g); if (bar != null) Destroy(bar); }

        // ---------------- finding a way round everything on deck
        const int NX = 27, NY = 90; const float X0 = -26f, Y0 = -106f, Step = 2f; readonly bool[] shut = new bool[NX * NY]; readonly int[] from = new int[NX * NY]; readonly float[] cost = new float[NX * NY]; readonly List<int> open = new();
        static Vector3 Cell(int i) => new(X0 + i % NX * Step, Y0 + i / NX * Step, 0); static int Near(Vector3 p) => Mathf.Clamp(Mathf.RoundToInt((p.x - X0) / Step), 0, NX - 1) + NX * Mathf.Clamp(Mathf.RoundToInt((p.y - Y0) / Step), 0, NY - 1);
        static bool In(Rect r, Vector3 p, float m) => p.x > r.xMin - m && p.x < r.xMax + m && p.y > r.yMin - m && p.y < r.yMax + m;
        /// <summary>Could something this wide stand here? feet: half width of its wheels, for holes and the deck edge.</summary>
        bool Free(Vector3 p, float wide, float feet, Guest self, int lift)
        {
            if (p.x < Edge(left, p.y) + feet || p.x > Edge(right, p.y) - feet || p.y < -110 + feet || p.y > 72) return false; for (int i = 0; i < solid.Length; i++) if (In(solid[i], p, i < 2 ? wide : feet)) return false;
            for (int i = 0; i < lifts.Length; i++) if (i != lift && (lifts[i].depth > .05f || lifts[i].Speed != 0)) { var c = lifts[i].Middle; if (Mathf.Abs(p.x - c.x) < lifts[i].width / 2 + feet && Mathf.Abs(p.y - c.y) < lifts[i].length / 2 + feet) return false; }
            foreach (var g in deck.guests) { if (g == self || !g.Alive) continue; var q = deck.Local(g.v.CoM); if (q.z < -2f || q.z > 9f) continue; float d = Half(g) + wide; q.z = 0; if ((q - p).sqrMagnitude < d * d) return false; }
            return true;
        }
        readonly Dictionary<uint, float> half = new();
        /// <summary>Half the wing span or length across, measured once.</summary>
        float Half(Guest g)
        {
            if (half.TryGetValue(g.v.persistentId, out float h)) return h; var c = deck.Local(g.v.CoM); h = 1f;
            foreach (var p in g.v.parts) foreach (var k in p.GetComponentsInChildren<Collider>()) if (k.enabled && !k.isTrigger) { var b = k.bounds; var l = deck.Local(b.center) - c; l.z = 0; h = Mathf.Max(h, l.magnitude + Mathf.Min(b.extents.x, b.extents.z)); }
            return half[g.v.persistentId] = Mathf.Min(h, 14f);
        }
        /// <summary>Shortest way over a 2 m grid, then with the needless corners taken out. Null when there is none.</summary>
        public List<Vector3> Way(Vector3 a, Vector3 b, float wide, float feet, Guest self, int lift = -1)
        {
            int s = Near(a), e = Near(b); for (int i = 0; i < shut.Length; i++) { var p = Cell(i); shut[i] = (p - a).sqrMagnitude > 16f && (p - b).sqrMagnitude > 9f && !Free(p, wide, feet, self, lift); cost[i] = 1e9f; from[i] = -1; }
            open.Clear(); open.Add(s); cost[s] = 0;
            while (open.Count > 0)
            {
                int m = 0; float best = 1e9f; for (int i = 0; i < open.Count; i++) { float f = cost[open[i]] + (Cell(open[i]) - b).magnitude; if (f < best) { best = f; m = i; } } int c = open[m]; open.RemoveAt(m); if (c == e) break; int cx = c % NX, cy = c / NX;
                for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) { int nx = cx + dx, ny = cy + dy; if (dx == 0 && dy == 0 || nx < 0 || ny < 0 || nx >= NX || ny >= NY) continue; int n = nx + NX * ny; if (shut[n]) continue; float k = cost[c] + Step * (dx != 0 && dy != 0 ? 1.414f : 1f); if (k >= cost[n] - 1e-3f) continue; cost[n] = k; from[n] = c; if (!open.Contains(n)) open.Add(n); }
            }
            if (e != s && from[e] < 0) return null; var way = new List<Vector3> { new(b.x, b.y, 0) }; for (int i = from[e]; i >= 0 && i != s; i = from[i]) way.Insert(0, Cell(i));
            var made = new List<Vector3>(); var at = new Vector3(a.x, a.y, 0); int k0 = 0;
            while (k0 < way.Count) { int far = k0; for (int i = way.Count - 1; i > k0; i--) if (Clear(at, way[i])) { far = i; break; } at = way[far]; made.Add(at); k0 = far + 1; }
            return made;
        }
        bool Clear(Vector3 a, Vector3 b) { int n = Mathf.CeilToInt((b - a).magnitude); for (int i = 0; i <= n; i++) if (shut[Near(Vector3.Lerp(a, b, i / (float)Mathf.Max(1, n)))]) return false; return true; }
        void Send(Unit u, Vector3 to, float face) { to.z = 0; u.goalFace = face; if ((to - u.goal).sqrMagnitude < .3f) return; u.goal = to; u.way.Clear(); u.way.AddRange(Way(u.at, to, u.radius, u.radius, null) ?? new List<Vector3> { to }); }
        void Home(Unit u) { if (u != null) Send(u, u.home, u.homeFace); }

        // ---------------- tractor
        enum Tow { Free, Fetch, Turn, Pull, Last } Tow tow; Guest load; readonly List<Vector3> road = new(); Vector3 end, legFrom; float endFace, ahead, began; GameObject bar; int liftTo = -1; uint chosen;
        Guest Pick() { Guest one = null; foreach (var g in deck.guests) { if (!Towable(g)) continue; if (g.v.persistentId == chosen) return g; one ??= g; } return one; }
        static bool Towable(Guest g) => !g.ignore && g.Alive && !g.v.packed && g.user == null && g.joint != null && g.wheels.Length > 0;
        [KSPEvent(guiActive = true, guiName = "Tractor: next craft", groupName = "gear", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 160f)]
        public void Choose() { var l = deck.guests.Where(Towable).ToList(); if (l.Count == 0) { ModuleELEFlightDeck.Say("No parked craft on deck"); return; } int i = l.FindIndex(g => g.v.persistentId == chosen); var n = l[(i + 1) % l.Count]; chosen = n.v.persistentId; Events[nameof(Choose)].guiName = "Tractor takes: " + n.v.vesselName; }
        [KSPEvent(guiActive = true, guiName = "Tractor: tow", groupName = "gear", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 160f)] public void TowNow() { var why = Begin(Pick(), (int)F(target)); if (why != null) ModuleELEFlightDeck.Say(why); }
        [KSPEvent(guiActive = true, guiName = "Tractor: let go", groupName = "gear", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 160f)] public void LetGo() => Drop("Let go");
        [KSPAction("Tractor: tow")] public void TowAction(KSPActionParam p) => TowNow();
        /// <summary>Null when the tractor is on its way, or else the reason why not.</summary>
        public string Begin(Guest g, int to)
        {
            if (tug == null || vessel.packed || !Works(tug)) return "No tractor"; if (tow != Tow.Free) return "The tractor is busy"; if (g == null) return "No parked craft to tow"; var com = deck.Local(g.v.CoM); com.z = 0; if (deck.Local(g.v.CoM).z < 0) return "Bring it up to the flight deck first"; liftTo = -1; Vector3 before;
            if (to < cats.Length) { var c = cats[to]; if (c.Lost || c.state != ModuleELECatapult.Do.Free || c.raise > 0) return c.title + " is not free"; end = c.start - c.along * 6f; before = c.start - c.along * 17f; endFace = Face(c.along); }
            else { int i = Mathf.Min(to - cats.Length, lifts.Length - 1); var l = lifts[i]; if (l.Lost || l.depth > .05f || l.Speed != 0) return l.title + " is not up"; var m = l.Middle; end = new Vector3(m.x, m.y, 0) + Shift(g, 0); endFace = 0; before = i == 0 ? end - Vector3.up * 14f : new Vector3(7f, end.y, 0); liftTo = i; }
            float wide = Half(g); foreach (var o in deck.guests) if (o != g && o.Alive && !o.ignore) { var q = deck.Local(o.v.CoM); if (Mathf.Abs(q.z) > 9 || q.z < -1) continue; q.z = 0; if ((q - end).magnitude < Mathf.Min(wide, 6f) + Mathf.Min(Half(o), 6f)) return o.v.vesselName + " stands there"; }
            var w = Way(com, before, Mathf.Min(wide, 6.5f), 2.2f, g, liftTo); if (w == null) return "No clear way for " + g.v.vesselName; road.Clear(); road.AddRange(w); road.Add(end); if (to > cats.Length) road.Add(end); load = g; began = Time.time; Mark(Tow.Fetch, "Fetching " + g.v.vesselName);
            float front = 0; foreach (var q in g.wheels) if (q != null) { var r = deck.Local(q.transform.position) - deck.Local(g.v.CoM); r.z = 0; front = Mathf.Max(front, Vector3.Dot(r, Heading(g))); } float tip = front; foreach (var p in g.v.parts) foreach (var k in p.GetComponentsInChildren<Collider>()) if (k.enabled && !k.isTrigger) for (int i = 0; i < 4; i++) { var b = k.bounds; var q = deck.Local(b.center + new Vector3((i & 1) == 0 ? b.extents.x : -b.extents.x, 0, (i & 2) == 0 ? b.extents.z : -b.extents.z)) - deck.Local(g.v.CoM); q.z = 0; tip = Mathf.Max(tip, Vector3.Dot(q, Heading(g))); }
            ahead = Mathf.Min(tip, front + 7f) + 2.4f; noseWheel = front; Send(tug, com + Heading(g) * ahead, Face(Heading(g))); return null;
        }
        float noseWheel;
        /// <summary>A craft's weight centre is not its middle: how far to put it beside the middle of a lift so that nose and tail both fit.</summary>
        Vector3 Shift(Guest g, float face)
        {
            var h = Heading(g); var c = deck.Local(g.v.CoM); float lo = 1e9f, hi = -1e9f; foreach (var p in g.v.parts) foreach (var k in p.GetComponentsInChildren<Collider>()) if (k.enabled && !k.isTrigger && k.GetType().Name != "WheelCollider") { var m = k is MeshCollider q && q.sharedMesh != null ? q.sharedMesh.bounds : k is BoxCollider x ? new Bounds(x.center, x.size) : new Bounds(k.transform.InverseTransformPoint(k.bounds.center), Vector3.zero); for (int i = 0; i < 8; i++) { var e = m.extents; float d = Vector3.Dot(deck.Local(k.transform.TransformPoint(m.center + new Vector3((i & 1) == 0 ? e.x : -e.x, (i & 2) == 0 ? e.y : -e.y, (i & 4) == 0 ? e.z : -e.z))) - c, h); lo = Mathf.Min(lo, d); hi = Mathf.Max(hi, d); } }
            return hi < lo ? Vector3.zero : Nose(face) * (-(lo + hi) / 2);
        }
        Vector3 Heading(Guest g) { var d = part.transform.InverseTransformDirection(g.v.ReferenceTransform.up); d.z = 0; return d.normalized; }
        void Mark(Tow t, string s) { tow = t; status = s; }
        void Drop(string why) { if (load != null) { if (load.user == (object)this) { deck.Release(load); load.user = null; load.freeUntil = 0; if (load.Alive) load.v.ActionGroups.SetGroup(KSPActionGroup.Brakes, true); } load = null; } if (tow == Tow.Free) return; road.Clear(); Mark(Tow.Free, "Waiting"); if (why != null) ModuleELEFlightDeck.Say("Tractor: " + why); if (tug != null) { tug.driven = false; tug.goal = tug.at; Home(tug); } }
        void Towing()
        {
            if (tow == Tow.Free) return; var g = load; if (g == null || !g.Alive || g.v.packed || !Works(tug)) { Drop("the craft is gone"); return; } if (tow != Tow.Fetch && g.user != (object)this) { load = null; Drop(null); return; } if (g.Power) { Drop("its throttle is open"); return; } if (Time.time - began > 400f) { Drop("it took too long"); return; }
            var com = deck.Local(g.v.CoM); com.z = 0;
            if (tow == Tow.Fetch) { if (g.user != null) { load = null; Drop("somebody else has it"); return; } if (!tug.There && Time.time - began < 90f) return; g.user = this; deck.Release(g); g.v.ActionGroups.SetGroup(KSPActionGroup.Brakes, false); legFrom = com; tug.driven = true; Mark(Tow.Turn, "Towing " + g.v.vesselName); }
            bool last = road.Count == 1; var to = road[0]; var leg = to - legFrom; leg.z = 0; var dir = last ? Nose(endFace) : leg.sqrMagnitude < .25f ? Heading(g) : leg.normalized; float off = Vector3.Dot(com - legFrom, new Vector3(dir.y, -dir.x, 0)), left = Vector3.Dot(to - com, dir), turn = Vector3.Angle(Heading(g), dir);
            if (last) off = Vector3.Dot(com - to, new Vector3(dir.y, -dir.x, 0)); if (tow == Tow.Turn) { deck.Push(g, deck.Dir(dir), 0f, 0f, .06f, false); if (turn < 4f) { tow = Tow.Pull; legFrom = last ? to - dir * left : com; } }
            else { deck.Push(g, deck.Dir(dir), Mathf.Clamp(left * .6f, -.5f, towSpeed), off, .06f, false); if (Mathf.Abs(left) < (last ? .12f : .4f) && (!last || Mathf.Abs(off) < .2f)) { if (!last) { road.RemoveAt(0); legFrom = com; tow = Tow.Turn; } else if (turn < 2f) { string n = g.v.vesselName, at = liftTo >= 0 ? lifts[liftTo].title : "the catapult"; g.v.ActionGroups.SetGroup(KSPActionGroup.Brakes, true); if (deck.Hold(g)) { g.user = null; load = null; Drop(null); status = n + " is at " + at; return; } } } }
            var h = Heading(g); tug.at = com + h * ahead; tug.face = Face(h); tug.goalFace = tug.face; tug.speed = Vector3.Dot(part.transform.InverseTransformDirection(g.root.rb.velocity - part.rb.GetPointVelocity(g.v.CoM)), h);
        }

        // ---------------- crash crane
        enum Lift { Free, Drive, Lower, Hoist, Away, Over } Lift job; Vessel wreck; Vector3 grip; float reach, since; Vector3 back => Nose(180);
        [KSPEvent(guiActive = true, guiName = "Crash crane: clear wrecks", groupName = "gear", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 160f)] public void ClearDeck() { var why = Wreck(); if (why != null) ModuleELEFlightDeck.Say(why); }
        static bool IsWreck(Guest g) => g.Alive && !g.v.packed && !g.v.isActiveVessel && g.user == null && (g.v.vesselType == VesselType.Debris || !g.v.IsControllable && g.v.FindPartModuleImplementing<BDArmory.Weapons.Missiles.MissileBase>() == null);
        /// <summary>Null when the crane is on its way, or else the reason why not.</summary>
        public string Wreck()
        {
            if (crane == null || vessel.packed || !Works(crane)) return "No crane"; if (job != Lift.Free) return "The crane is busy"; string why = "No wrecks on deck";
            foreach (var g in deck.guests.Where(IsWreck).OrderBy(q => (deck.Local(q.v.CoM) - crane.at).sqrMagnitude)) { var p = deck.Local(g.v.CoM); if (p.z < -1.5f || p.z > 9f) continue; if (g.v.GetTotalMass() > craneLimit) { why = g.v.vesselName + " is too heavy for the crane"; continue; } p.z = 0; Vector3 d = Stand(p); wreck = g.v; deck.Release(g); g.user = crane; since = Time.time; job = Lift.Drive; craneStatus = "Driving to " + wreck.vesselName; Send(crane, p - d * hookReach, Face(d)); return null; }
            return why;
        }
        /// <summary>The side of the wreck where the crane has most room, the near side first.</summary>
        Vector3 Stand(Vector3 p) { Vector3 best = (p - crane.at).normalized; float most = 1e9f; for (int i = 0; i < 12; i++) { var d = Nose(i * 30f); var q = p - d * hookReach; float k = (q - crane.at).magnitude + (Free(q, 1.8f, 2.4f, deck.Of(wreck), -1) ? 0 : 500f); if (k < most) { most = k; best = d; } } return best; }
        void Unhook(bool home) { if (wreck != null && deck != null) { var g = deck.Of(wreck); if (g != null && g.user == (object)crane) { g.user = null; g.freeUntil = Time.time + 6f; } } wreck = null; job = Lift.Free; craneStatus = "Waiting"; if (home && crane != null) { crane.goal = crane.at; Home(crane); } }
        Vector3 HookAt => crane.at + Nose(crane.face) * hookReach + Nose(crane.face + 90) * .25f;
        void Craning()
        {
            float want = 0; if (job != Lift.Free)
            {
                if (wreck == null || wreck.state == Vessel.State.DEAD || wreck.packed || !Works(crane) || Time.time - since > 300f) { Unhook(true); return; } var com = deck.Local(wreck.CoM);
                switch (job)
                {
                    case Lift.Drive: if (crane.There) { job = Lift.Lower; craneStatus = "Hooking up"; } break;
                    case Lift.Lower: want = hookHigh - 3f - com.z; if (reach > want - .1f) { job = Lift.Hoist; grip = com; craneStatus = "Hoisting"; } break;
                    case Lift.Hoist: grip.z = Mathf.MoveTowards(grip.z, 3.2f, .5f * Time.fixedDeltaTime); { var h = HookAt; grip.x = Mathf.MoveTowards(grip.x, h.x, .4f * Time.fixedDeltaTime); grip.y = Mathf.MoveTowards(grip.y, h.y, .4f * Time.fixedDeltaTime); } Swing(com); want = hookHigh - 3f - com.z; if (grip.z >= 3.15f) { job = Lift.Away; craneStatus = "Taking it to the stern"; var s = stern.Split(','); Send(crane, new Vector3(F(s[0]), F(s[1]), 0), 180f); } break;
                    case Lift.Away: grip = HookAt; grip.z = 3.2f; Swing(com); want = hookHigh - 3f - com.z; if (crane.There && Mathf.Abs(com.x - grip.x) < 1f && Mathf.Abs(com.y - grip.y) < 1f) { foreach (var p in wreck.parts) if (p.rb != null) p.rb.velocity += deck.Dir(back) * 4f; craneStatus = "Over the side"; Unhook(true); } break;
                }
            }
            reach = Mathf.MoveTowards(reach, Mathf.Clamp(want, 0, hookHigh - 2f), .9f * Time.fixedDeltaTime);
        }
        /// <summary>The wreck hangs on the hook: every part gets the speed that brings its middle there.</summary>
        void Swing(Vector3 com) { var v = Vector3.ClampMagnitude((grip - com) * 2.5f, 4f); var w = deck.Dir(v) ; wreck.IgnoreGForces(3); foreach (var p in wreck.parts) if (p.rb != null) { p.rb.velocity = part.rb.GetPointVelocity(p.rb.worldCenterOfMass) + w; p.rb.angularVelocity = part.rb.angularVelocity; } }

        // ---------------- fire truck and carts, twice a second
        bool wet; Vector3 burn;
        void Duties()
        {
            wet = false; if (truck != null)
            {
                if (hull != null && Works(truck) && hull.Burning(out float y, out float size)) { burn = new Vector3(Mathf.Clamp(truck.at.x, 5f, 9f), y, -1f); float s = y > truck.at.y ? 1 : -1; var to = new Vector3(burn.x, Mathf.Clamp(y - s * 9f, -100f, 66f), 0); if (!Free(to, 1.6f, 1.6f, null, -1)) to.x = 13f; if ((truck.goal - to).magnitude > 6f) Send(truck, to, s > 0 ? 0 : 180); if (truck.way.Count == 0) { wet = true; hull.Hose(y, .02f); fireStatus = $"Hosing the fire, {size * 100:0} %"; } else fireStatus = "Driving to a fire"; }
                else { fireStatus = truck.way.Count > 0 ? "Going back" : "Waiting"; Home(truck); }
            }
            var g = crew != null ? crew.current : null; bool aboard = false; Vector3 at = default; if (g != null && g.Alive) { at = deck.Local(g.v.CoM); aboard = at.z > -1.5f && at.z < 8f; at.z = 0; }
            for (int i = 0; i < 2; i++) { var u = i == 0 ? trolley : power; if (u == null) continue; if (!aboard || !Works(u)) { Home(u); continue; } var h = Heading(g); var side = new Vector3(h.y, -h.x, 0) * (i == 0 ? -1 : 1); var to = at + side * 3.6f + h * (i == 0 ? -.5f : 2.5f); if ((u.goal - to).sqrMagnitude > .3f) { u.goal = to; u.way.Clear(); u.way.AddRange(Way(u.at, to, .9f, .9f, g) ?? new List<Vector3> { to }); u.goalFace = Face(h); } }
        }
        /// <summary>The crew waits a little for its carts, but only while somebody is watching.</summary>
        public bool CartsComing(Guest g) => seen && crew != null && crew.current == g && (trolley != null && trolley.way.Count > 0 || power != null && power.way.Count > 0 || Time.time - asked < 1f); float asked = -9; public void Ask() => asked = Time.time;
        bool Works(Unit u) => u != null && part.State != PartStates.DEAD && (hull == null || hull.Holds(u.at.y));

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || deck == null || part.rb == null) return; if (vessel.packed) { if (tow != Tow.Free) Drop(null); if (job != Lift.Free) Unhook(true); return; }
            if (Time.time > next) { next = Time.time + .5f; var c = FlightCamera.fetch != null ? part.transform.InverseTransformPoint(FlightCamera.fetch.transform.position) : new Vector3(1e6f, 0, 0); seen = Mathf.Max(0, Mathf.Abs(c.y) - 100f) + Mathf.Abs(c.x) + Mathf.Abs(c.z) < see; foreach (var u in units) { bool on = seen && Works(u); if (u.g.activeSelf != on) u.g.SetActive(on); } Duties(); }
            for (int i = 0; i < units.Count; i++) Drive(units[i], Time.fixedDeltaTime); Towing(); Craning();
        }
        /// <summary>Steers for the next point; slows for corners, and turns on the spot at the end.</summary>
        void Drive(Unit u, float dt)
        {
            if (u.driven) return; if (u.way.Count == 0) { u.speed = 0; u.face = Mathf.MoveTowardsAngle(u.face, u.goalFace, u.turn * dt); return; }
            var d = u.way[0] - u.at; d.z = 0; float far = d.magnitude, off = Mathf.Abs(Mathf.DeltaAngle(u.face, Face(d))); float want = off > 50f ? 0 : u.top * (1 - off / 60f); if (u.way.Count == 1) want = Mathf.Min(want, .3f + far * .8f); u.speed = Mathf.MoveTowards(u.speed, want, 1.6f * dt); if (far > .05f) u.face = Mathf.MoveTowardsAngle(u.face, Face(d), u.turn * dt);
            float step = u.speed * dt; if (far <= Mathf.Max(step, .15f)) { u.at = new Vector3(u.way[0].x, u.way[0].y, 0); u.way.RemoveAt(0); } else u.at += d / far * step;
        }

        // ---------------- what can be seen
        void Place(Unit u) { u.g.transform.localPosition = new Vector3(u.at.x, u.at.y, -u.at.z); u.g.transform.localRotation = Quaternion.LookRotation(Nose(u.face), Vector3.back); }
        void LateUpdate()
        {
            if (!seen || deck == null) { if (bar != null && bar.activeSelf) bar.SetActive(false); return; } float dt = Time.deltaTime;
            foreach (var u in units)
            {
                Place(u); if (u.speed != 0) { u.spin = (u.spin + u.speed * dt / u.roll * Mathf.Rad2Deg) % 360f; var q = Quaternion.Euler(u.spin, 0, 0); foreach (var w in u.wheel) w.localRotation = q; }
                if (u.spray != null) for (int i = 0; i < u.gun.Length; i++) { bool on = wet && u == truck; if (on) { var aim = part.transform.TransformPoint(new Vector3(burn.x, burn.y, 0)) - u.gun[i].position; u.gun[i].rotation = Quaternion.Slerp(u.gun[i].rotation, Quaternion.LookRotation(aim + deck.Up * aim.magnitude * .35f, deck.Up), 3 * dt); } else u.gun[i].localRotation = Quaternion.Slerp(u.gun[i].localRotation, Quaternion.identity, 2 * dt); if (u.spray[i] != null) { if (on) { var f = u.spray[i].forceOverLifetime; var d = -7f * deck.Up; f.x = d.x; f.y = d.y; f.z = d.z; } var em = u.spray[i].emission; if (em.enabled != on) em.enabled = on; } }
            }
            if (crane != null && crane.hook != null) { crane.hook.localPosition = Vector3.down * (reach + hookRest - 4.08f); if (crane.cable != null) crane.cable.localScale = new Vector3(1, Mathf.Max(.05f, (reach + hookRest) / 4.08f), 1); }
            bool towed = tow is Tow.Turn or Tow.Pull && load != null && load.Alive; if (towed && bar == null) { bar = GameObject.CreatePrimitive(PrimitiveType.Cylinder); DestroyImmediate(bar.GetComponent<Collider>()); bar.name = "towbar"; bar.transform.SetParent(part.transform, false); var r = tug.g.GetComponentInChildren<Renderer>(true); if (r != null) bar.GetComponent<Renderer>().sharedMaterial = r.sharedMaterial; }
            if (bar != null) { if (bar.activeSelf != towed) bar.SetActive(towed); if (towed) { var h = Heading(load); var c = deck.Local(load.v.CoM); c.z = 0; Vector3 a = c + h * noseWheel + Vector3.forward * .35f, b = c + h * (ahead - 1.85f) + Vector3.forward * .5f; var m = (a + b) / 2; var d = b - a; bar.transform.localPosition = new Vector3(m.x, m.y, -m.z); bar.transform.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(d.x, d.y, -d.z)); bar.transform.localScale = new Vector3(.09f, d.magnitude / 2, .09f); } }
        }
        const float hookRest = .8f;      // the hook hangs this far under the head wheel when it is wound in
        ParticleSystem Spray(Transform gun)
        {
            var g = new GameObject("spray"); g.transform.SetParent(gun, false); g.transform.localPosition = new Vector3(0, .32f, .74f); var p = g.AddComponent<ParticleSystem>(); var m = p.main; m.startLifetime = 1.6f; m.startSpeed = 13f; m.startSize = .35f; m.maxParticles = 260; m.simulationSpace = ParticleSystemSimulationSpace.Local; m.startColor = new Color(.92f, .96f, 1f, .5f);
            var s = p.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 3f; s.radius = .03f; var e = p.emission; e.rateOverTime = 130; e.enabled = false; var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, .35f, 1, 3f)); var f = p.forceOverLifetime; f.enabled = true; f.space = ParticleSystemSimulationSpace.World; var r = g.GetComponent<ParticleSystemRenderer>(); var sh = Shader.Find("KSP/Particles/Alpha Blended") ?? Shader.Find("Legacy Shaders/Particles/Alpha Blended"); if (sh != null) r.sharedMaterial = new Material(sh) { mainTexture = Dot() }; return p;
        }
        static Texture2D dot; public static Texture2D Dot() { if (dot != null) return dot; dot = new Texture2D(32, 32, TextureFormat.ARGB32, false); for (int x = 0; x < 32; x++) for (int y = 0; y < 32; y++) { float d = new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f; dot.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - d))); } dot.Apply(); return dot; }
    }

    /// <summary>Fire at the muzzles of the close-in guns while they shoot. Reads the BDArmory guns, changes nothing about them.</summary>
    public class ModuleELECarrierFlash : PartModule
    {
        class Muzzle { public BDArmory.Weapons.ModuleWeapon gun; public ParticleSystem fire; public Light glow; public bool on; } readonly List<Muzzle> all = new();
        public override void OnStart(StartState s)
        {
            if (!HighLogic.LoadedSceneIsFlight) return; var sh = Shader.Find("KSP/Particles/Additive") ?? Shader.Find("Legacy Shaders/Particles/Additive"); if (sh == null) return; var mat = new Material(sh) { mainTexture = ModuleELECarrierGear.Dot() };
            foreach (var w in part.FindModulesImplementing<BDArmory.Weapons.ModuleWeapon>())
            {
                var t = part.FindModelTransform(w.fireTransformName); if (t == null) continue; var g = new GameObject("muzzle fire"); g.transform.SetParent(t, false); var p = g.AddComponent<ParticleSystem>(); var m = p.main; m.startLifetime = new ParticleSystem.MinMaxCurve(.03f, .07f); m.startSpeed = 14f; m.startSize = new ParticleSystem.MinMaxCurve(.25f, .6f); m.maxParticles = 24; m.simulationSpace = ParticleSystemSimulationSpace.Local; m.startColor = new Color(1f, .75f, .35f, .9f);
                var c = p.shape; c.shapeType = ParticleSystemShapeType.Cone; c.angle = 5f; c.radius = .04f; var e = p.emission; e.rateOverTime = 180; e.enabled = false; g.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat; var l = g.AddComponent<Light>(); l.type = LightType.Point; l.range = 14f; l.color = new Color(1f, .75f, .4f); l.enabled = false; all.Add(new Muzzle { gun = w, fire = p, glow = l });
            }
        }
        void Update() { for (int i = 0; i < all.Count; i++) { var m = all[i]; if (m.gun == null || m.fire == null) continue; bool on = m.gun.timeFired > 0 && Time.time - m.gun.timeFired < .06f; if (on != m.on) { m.on = on; var e = m.fire.emission; e.enabled = on; m.glow.enabled = on; } if (on) m.glow.intensity = Random.Range(1.2f, 2.4f); } }
    }
}
