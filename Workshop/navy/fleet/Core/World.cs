using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace ELEFleet.Core
{
    public enum Role { Carrier, Amphib, Destroyer, Submarine, Container, Tanker, Bulk, Coaster }
    public enum Order { Station, Move, Patrol, Escort, Blockade, Strike, Return, Trade }
    public enum Roe { Hold, Return, Free }

    /// <summary>What an ELE_NAVAL_SHIP node says about a craft.</summary>
    public class ShipClass
    {
        public string craft = "", name = "", path = ""; public Role role = Role.Destroyer; public bool civil; public double length = 80, beam = 12, draught = 3.5, cruise = 9, flank = 15, strength = 5, airDefence, antiShip;
        public bool Heavy => role == Role.Carrier || role == Role.Amphib; public bool Sub => role == Role.Submarine; public int Need => Sub ? 60 : 25;      // metres of water on the chart
        public static ShipClass Read(Bag b) { var c = new ShipClass { craft = b.S("craft"), name = b.S("class", b.S("craft")), role = b.E("role", Role.Destroyer), civil = b.B("civil"), length = b.D("length", 80), beam = b.D("beam", 12), draught = b.D("draught", 3.5), cruise = Math.Max(1, b.D("cruise", 9)), flank = b.D("flank", 14), strength = Math.Max(.5, b.D("strength", 5)), airDefence = b.D("airDefence"), antiShip = b.D("antiShip") }; c.flank = Math.Max(c.cruise, c.flank); return c.craft == "" ? null : c; }
    }

    public class Ship
    {
        public int id; public string cls = "", name = "", berth = ""; public double hp = 1, ammo = 1;
        public uint vessel; public bool own;             // own: a craft of the player; the system steers her but never makes a number of her
        public ShipClass c;
        public double Power => c == null ? 0 : hp * c.antiShip * ammo;
    }

    /// <summary>A fleet, a convoy or a single merchant ship. The first ship is the guide.</summary>
    public class Group
    {
        public int id, target = -1, leg; public string name = "", faction = "", home = "", dest = "", at = ""; public bool civil, auto, zigzag; public readonly List<Ship> ships = new List<Ship>();
        public Order order = Order.Station; public Roe roe = Roe.Free; public Shape shape = Shape.Screen; public double gap = 350, next, until, alert, round; public Geo pos; public double course; public readonly List<Geo> pts = new List<Geo>();
        public Track track; public bool waiting, live, hurt; public int ticket;                     // live: some of her ships are real craft now
        public bool Real(double ut) => live; public Ship Guide => ships.Count > 0 ? ships[0] : null;
        public int Need => ships.Any(s => s.c != null && s.c.Sub) ? 60 : 25;
        public double Cruise => ships.Count == 0 ? 5 : ships.Min(s => (s.c?.cruise ?? 6) * (.4 + .6 * s.hp)); public double Flank => ships.Count == 0 ? 5 : ships.Min(s => (s.c?.flank ?? 8) * (.4 + .6 * s.hp));
        public double Strength => ships.Sum(s => (s.c?.strength ?? 1) * s.hp); public double Full => ships.Sum(s => s.c?.strength ?? 1); public double Ammo => ships.Count == 0 ? 0 : ships.Average(s => s.ammo);
        public bool InPort => at != ""; public bool Held => !live && ships.Any(s => s.own);      // craft of the player sail only as real craft
        public double Speed => track?.v ?? 0;
        public bool Fires(double ut) => !civil && (roe == Roe.Free || roe == Roe.Return && ut < alert);
        /// <summary>Guide first: the biggest warship, or the biggest merchant; submarines last.</summary>
        public void Sort() { var s = ships.OrderBy(q => q.c != null && q.c.Sub ? 1 : 0).ThenByDescending(q => q.c == null ? 0 : (q.c.civil == civil ? 1000 : 0) + (q.c.Heavy ? 500 : 0) + q.c.length).ToList(); ships.Clear(); ships.AddRange(s); }
        public Formation.Hull[] Hulls => ships.Select(s => new Formation.Hull { escort = s.c == null || !s.c.Heavy && s.c.civil == false && !s.c.Sub, sub = s.c != null && s.c.Sub, length = s.c?.length ?? 80 }).ToArray();
    }

    public class Port { public string name = "", faction = ""; public Geo pos; public bool civil; readonly Dictionary<int, Geo> sea = new Dictionary<int, Geo>(); public Geo Sea(SeaGrid g, int need) { if (!sea.TryGetValue(need, out var s)) { if (g == null || !g.Nearest(pos, need, 150000, out s)) s = pos; if (g != null) sea[need] = s; } return s; } public bool Reached(SeaGrid g) => g != null && g.Nearest(pos, 25, 150000, out _); }

    public class Settings { public bool on = true, battles = true, inPort = true, map = true; public int traffic = 24, fleets = 3, maxReal = 6; public double showKm = 40; }

    /// <summary>
    /// Everything that sails on the planet, as numbers. A group on passage costs nothing until somebody asks where it is; the step only looks at arrivals, contacts and orders.
    /// </summary>
    public class World
    {
        public SeaGrid grid; public readonly Dictionary<string, ShipClass> classes = new Dictionary<string, ShipClass>(); public readonly List<Port> ports = new List<Port>(); public readonly List<Group> groups = new List<Group>(); public readonly List<string> log = new List<string>();
        public Dictionary<string, string> teams = new Dictionary<string, string>();                  // faction -> team; an unknown faction is neutral
        public Settings set = new Settings(); public string player = ""; public bool sync;           // sync: work out routes at once (for tests)
        public Action<string> Say; public Action<Group, Port, double> Shell; public Action<Group, Ship, string> Sunk;       // to the game
        public double last = -1, nextFill = -1; public int nextId = 1; uint seed = 2463534242; public long routed; public const double Day = 21600, Sight = 30000;

        // ---- small things ----
        public double Rnd() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return (seed >> 1) / 2147483648.0; }
        T Pick<T>(IList<T> l) => l[Math.Min(l.Count - 1, (int)(Rnd() * l.Count))];
        public Port PortBy(string n) { foreach (var p in ports) if (p.name == n) return p; return null; }
        public Group By(int id) { foreach (var g in groups) if (g.id == id) return g; return null; }
        public bool Hostile(string a, string b) => a != b && teams.TryGetValue(a ?? "", out var x) && teams.TryGetValue(b ?? "", out var y) && x != y;
        public bool Hostile(Group a, Group b) => Hostile(a.faction, b.faction);
        public void Note(double ut, string s) { log.Insert(0, $"d{(long)(ut / Day) + 1} {(int)(ut % Day / 3600)}:{(int)(ut % 3600 / 60):00}  {s}"); if (log.Count > 80) log.RemoveAt(80); Say?.Invoke(s); }
        public Geo Where(Group g, double ut) { if (g.live || g.track == null || g.Held) return g.pos; double s = g.track.S(ut); g.course = g.track.Course(s); return g.pos = g.track.Pos(s); }

        // ---- routes, worked out beside the game ----
        class Job { public int group, ticket, need; public Geo from, to; public double depart, speed; public List<Geo> way; public string key; }
        readonly Queue<Job> ready = new Queue<Job>(), todo = new Queue<Job>(); bool busy; readonly Dictionary<string, List<Geo>> known = new Dictionary<string, List<Geo>>();
        public int Pending { get; private set; }

        public void Go(Group g, Geo to, double depart, double speed)
        {
            g.track = null; g.ticket++; g.at = ""; foreach (var s in g.ships) s.berth = ""; if (grid == null) return; var j = new Job { group = g.id, ticket = g.ticket, need = g.Need, from = g.pos, to = to, depart = depart, speed = speed };
            j.key = $"{SeaGrid.At(j.from)}>{SeaGrid.At(j.to)}:{j.need}"; g.waiting = true;
            if (known.TryGetValue(j.key, out var w)) { j.way = w; Take(j); return; }
            routed++; if (sync) { j.way = grid.Route(j.from, j.to, j.need); Take(j); return; }
            Pending++; lock (todo) { todo.Enqueue(j); if (busy) return; busy = true; } ThreadPool.QueueUserWorkItem(_ => Work());
        }
        /// <summary>One thread at a time works off the list, so that a hundred new routes never take more than one core.</summary>
        void Work() { while (true) { Job j; lock (todo) { if (todo.Count == 0) { busy = false; return; } j = todo.Dequeue(); } try { j.way = grid.Route(j.from, j.to, j.need); } catch (Exception) { j.way = null; } lock (ready) ready.Enqueue(j); } }
        void Take(Job j)
        {
            if (j.way != null) { if (known.Count > 400) known.Clear(); known[j.key] = j.way; } var g = By(j.group); if (g == null || g.ticket != j.ticket) return; g.waiting = false;
            if (j.way == null) { g.order = g.civil ? Order.Trade : Order.Station; g.dest = ""; g.next = j.depart + Day / 4; g.pts.Clear(); return; }
            var way = new List<Geo>(j.way); if (Nav.Dist(way[0], g.pos) > 1) way.Insert(0, g.pos); if (way.Count == 1) way.Add(way[0]); g.track = new Track(way, j.depart, j.speed);
        }
        void Pump() { while (true) { Job j; lock (ready) { if (ready.Count == 0) return; j = ready.Dequeue(); } Pending--; Take(j); } }

        // ---- orders ----
        public void Give(Group g, Order o, double ut, IList<Geo> where = null, int target = -1, string port = "", bool auto = false)
        {
            Where(g, ut); g.order = o; g.auto = auto; g.target = target; g.dest = port ?? ""; g.pts.Clear(); g.leg = 0; g.until = auto ? ut + Day * (1 + 2 * Rnd()) : 1e18; if (where != null) g.pts.AddRange(where); g.track = null; g.ticket++; g.waiting = false; g.next = ut;
            double v = g.Cruise; switch (o)
            {
                case Order.Move: if (g.pts.Count > 0) Go(g, g.pts[0], ut, v); else g.order = Order.Station; break;
                case Order.Patrol: if (g.pts.Count == 1) Ring(g, g.pts[0], 20000); if (g.pts.Count > 0) Go(g, g.pts[0], ut, v); else g.order = Order.Station; break;
                case Order.Blockade: var p = PortBy(g.dest); if (p == null) { g.order = Order.Station; break; } Ring(g, p.Sea(grid, g.Need), 16000); if (g.pts.Count > 0) Go(g, g.pts[0], ut, v); break;
                case Order.Return: if (PortBy(g.dest) == null) g.dest = Nearest(g)?.name ?? ""; var h = PortBy(g.dest); if (h != null) Go(g, h.Sea(grid, g.Need), ut, v); else g.order = Order.Station; break;
                case Order.Trade: if (PortBy(g.dest) != null) Go(g, PortBy(g.dest).Sea(grid, g.Need), ut, v); break;
            }
        }
        void Ring(Group g, Geo c, double r) { g.pts.Clear(); for (int i = 0; i < 5; i++) if (grid != null && grid.Nearest(Nav.Go(c, i * 144 + g.id * 37, r), g.Need, 25000, out var s)) g.pts.Add(s); if (g.pts.Count == 0) g.pts.Add(c); }
        Port Nearest(Group g) { Port b = null; double d = 1e18; foreach (var p in ports) { if (g.civil ? Hostile(p.faction, g.faction) : p.faction != g.faction) continue; double e = Nav.Dist(p.pos, g.pos) * (p.name == g.home ? .5 : 1); if (e < d) { d = e; b = p; } } return b; }
        bool Shut(string port, Group m) { var p = PortBy(port); if (p == null) return false; foreach (var g in groups) if (g.order == Order.Blockade && g.dest == port && !g.civil && Hostile(g, m) && Nav.Dist(g.pos, p.Sea(grid, g.Need)) < 45000) return true; return false; }

        // ---- time ----
        public void Tick(double ut)
        {
            Pump(); if (grid == null || !set.on) { last = ut; return; } if (last < 0 || ut < last - 1) { last = ut; return; } double span = ut - last; if (span <= 0) return; int n = (int)Math.Max(1, Math.Min(60, Math.Ceiling(span / 300))); double t0 = last;
            for (int i = 1; i <= n; i++) { double t = t0 + span * i / n; for (int k = groups.Count - 1; k >= 0; k--) if (k < groups.Count) Advance(groups[k], t); if (set.battles) Contacts(t); if (t >= nextFill) Fill(t); }
            last = ut;
        }

        void Advance(Group g, double t)
        {
            if (g.ships.Count == 0) { groups.Remove(g); return; } if (g.waiting) return; if (g.Held) { g.track = null; return; } if (!g.live) Where(g, t); double when = t;
            if (!g.live && g.track != null) { if (t < g.track.Arrive) { Follow(g, t); return; } when = g.track.Arrive; g.pos = g.track.End; g.track = null; Arrived(g, when); }
            else if (g.live && g.track != null) { Follow(g, t); if (g.track == null || g.track.S(t) < g.track.Length - 700) return; g.track = null; Arrived(g, t); }
            if (g.waiting || g.track != null) return;
            if (g.InPort && !g.civil) { double k = Math.Min(1, Math.Max(0, t - g.round) / (Day * 2)); g.round = t; foreach (var s in g.ships) { if (s.own) continue; s.hp = Math.Min(1, s.hp + k); s.ammo = Math.Min(1, s.ammo + 2 * k); } }
            if (g.civil) { if (t >= g.next) Trade(g, Math.Max(g.next, t - Day)); return; }
            switch (g.order)
            {
                case Order.Patrol: case Order.Blockade: if (g.auto && t > g.until || Spent(g)) { Home(g, t); break; } if (g.pts.Count == 0) { g.order = Order.Station; break; } if (g.pts.Count == 1) break; g.leg = (g.leg + 1) % g.pts.Count; Go(g, g.pts[g.leg], when, g.Cruise); break;
                case Order.Escort: case Order.Strike: Follow(g, t); break;
                case Order.Move: if (g.pts.Count > 0) Go(g, g.pts[0], t, g.Cruise); else g.order = Order.Station; break;      // loaded while the way was being worked out
                case Order.Return: Home(g, t); break;
                default: if (g.auto && t >= g.next && !(g.InPort && g.ships.Any(s => s.hp < .95 || s.ammo < .9))) Plan(g, t); break;
            }
        }
        static bool Spent(Group g) => g.hurt || g.Ammo < .25 || g.Strength < .5 * g.Full;
        void Home(Group g, double t) { bool a = g.auto; Give(g, Order.Return, t, auto: a); }

        void Arrived(Group g, double t)
        {
            switch (g.order)
            {
                case Order.Trade: case Order.Return: g.at = g.dest; g.round = t; g.hurt = false; g.next = t + Day * (g.civil ? .3 + 1.2 * Rnd() : .5 + Rnd()); if (g.order == Order.Return) { g.order = Order.Station; if (g.faction == player && !g.civil) Note(t, $"{g.name} is in port at {g.at}"); } break;
                case Order.Move: g.order = Order.Station; g.next = t + Day; if (!g.auto) Note(t, $"{g.name} is on station at {g.pos}"); break;
            }
        }

        /// <summary>Orders that hang on another group or need looking after under way.</summary>
        void Follow(Group g, double t)
        {
            if (g.order == Order.Trade) { if (g.next < t && g.dest != "" && Shut(g.dest, g)) { g.next = t + Day / 4; string was = g.dest; var p = Choose(g); if (p != null) { if (!g.live) Note(t, $"{g.name} turns away from blockaded {was}"); Give(g, Order.Trade, t, port: p.name, auto: true); g.next = t + Day / 4; } } return; }
            if (g.order != Order.Escort && g.order != Order.Strike) return; if (Spent(g) || g.auto && t > g.until) { Home(g, t); return; }
            var q = g.target >= 0 ? By(g.target) : null; var port = g.dest != "" ? PortBy(g.dest) : null; Geo aim; if (q != null) aim = Where(q, t); else if (port != null && g.order == Order.Strike) aim = port.Sea(grid, g.Need); else { if (!g.auto) Note(t, $"{g.name}: task ended, holding station"); g.order = Order.Station; g.target = -1; g.dest = ""; g.track = null; g.ticket++; g.next = t; return; }
            double d = Nav.Dist(g.pos, aim); bool escort = g.order == Order.Escort;
            if (escort && d < 6000) { g.track = null; if (!g.live) { g.course = q.course; g.pos = Nav.Slot(aim, q.course, new V2(2500, 1500)); } return; }
            if (!escort && d < 15000) { if (q == null && !g.live && t >= g.round) { g.round = Math.Max(g.round, t - 1200) + 600; double dose = g.ships.Sum(s => s.Power) * .5; foreach (var s in g.ships) s.ammo = Math.Max(0, s.ammo - .06); Shell?.Invoke(g, port, dose); } if (q == null || g.live) { g.track = null; return; } }
            if (g.track == null || t >= g.next && Nav.Dist(g.track.End, aim) > Math.Max(4000, d * .15)) { g.next = t + 1200; Geo to = aim; if (q?.track != null) { double lead = Math.Min(Day, d / (g.Flank + .1)); to = q.track.Pos(q.track.S(t + lead)); } Go(g, d < 20000 ? aim : to, t, g.Flank * .9); }
        }

        /// <summary>Takes ships out of a group into a new one with the same standing orders.</summary>
        public Group Split(Group g, IList<Ship> who, string name, double ut) { Where(g, ut); var n = Add(name, g.faction, g.civil, g.pos); foreach (var s in who) if (g.ships.Remove(s)) n.ships.Add(s); n.Sort(); g.Sort(); n.course = g.course; n.home = g.home; n.at = g.at; n.roe = g.roe; n.shape = Shape.Column; n.gap = g.gap; n.live = g.live; n.round = ut; n.next = ut; if (g.ships.Count == 0) groups.Remove(g); return n; }
        public bool Merge(Group from, Group into, double ut) { if (from == into || from.civil != into.civil || from.faction != into.faction || Nav.Dist(Where(from, ut), Where(into, ut)) > 25000) return false; into.ships.AddRange(from.ships); into.live |= from.live; into.Sort(); from.ships.Clear(); groups.Remove(from); return true; }

        // ---- merchants ----
        Port Choose(Group g) { var can = ports.Where(p => p.name != g.at && !Hostile(p.faction, g.faction) && Nav.Dist(p.pos, g.pos) > 30000 && !Shut(p.name, g)).ToList(); if (can.Count == 0) return null; Port b = null; double w = -1; for (int i = 0; i < 3; i++) { var p = Pick(can); double s = Rnd() + 1 / (1 + Nav.Dist(p.pos, g.pos) / 800000); if (s > w) { w = s; b = p; } } return b; }
        void Trade(Group g, double t) { var p = Choose(g); if (p == null) { g.next = t + Day / 2; return; } g.next = t; Give(g, Order.Trade, t, port: p.name, auto: true); }

        // ---- the admiral of a side ----
        void Plan(Group g, double t)
        {
            g.next = t + Day / 4; if (Spent(g)) { Home(g, t); return; } double r = Rnd(); var home = PortBy(g.home) ?? Nearest(g); if (home == null) return;
            if (r < .2) { var c = groups.Where(q => q.civil && q.faction == g.faction && q.track != null).OrderBy(q => Nav.Dist(q.pos, g.pos)).FirstOrDefault(); if (c != null && Nav.Dist(c.pos, g.pos) < 500000) { Give(g, Order.Escort, t, target: c.id, auto: true); return; } }
            else if (r < .33 && g.Strength >= 15) { var p = ports.Where(q => Hostile(q.faction, g.faction)).OrderBy(q => Nav.Dist(q.pos, g.pos)).FirstOrDefault(); if (p != null) { Give(g, Order.Blockade, t, port: p.name, auto: true); return; } }
            else if (r < .5) { var e = groups.Where(q => !q.InPort && Hostile(q, g) && q.Strength < g.Strength * 1.3).OrderBy(q => Nav.Dist(q.pos, g.pos)).FirstOrDefault(); if (e != null && Nav.Dist(e.pos, g.pos) < 600000) { Give(g, Order.Strike, t, target: e.id, auto: true); return; } }
            // on station: off the home port, or half way along the lane to another port
            Geo at = Nav.Go(home.Sea(grid, g.Need), Rnd() * 360, 30000 + 60000 * Rnd()); if (r > .75 && ports.Count > 1) { var p = Pick(ports); double d = Nav.Dist(home.pos, p.pos); at = Nav.Go(home.pos, Nav.Bearing(home.pos, p.pos), Math.Min(d * .5, 400000)); }
            if (!grid.Nearest(at, g.Need, 120000, out at)) return; Give(g, Order.Patrol, t, new[] { at }, auto: true);
        }

        // ---- battles by numbers ----
        void Contacts(double t)
        {
            for (int i = 0; i < groups.Count; i++)
            {
                var a = groups[i]; if (a.civil || a.live || a.InPort || a.faction == "" || a.Held) continue;
                for (int j = 0; j < groups.Count; j++) { var b = groups[j]; if (i == j || b.live || b.InPort || b.Held || !Hostile(a, b) || !b.civil && j < i) continue; if (Math.Abs(a.pos.lat - b.pos.lat) > 3.2 || Nav.Dist(a.pos, b.pos) > Sight) continue; if (!a.Fires(t) && !b.Fires(t)) continue; a.alert = b.alert = t + 1800; double from = Math.Max(Math.Max(a.round, b.round), t - 1200); int k = 0; while (from + 120 <= t && k++ < 10 && a.ships.Count > 0 && b.ships.Count > 0 && !Spent(a) && (b.civil || !Spent(b))) { from += 120; Round(a, b, from); } a.round = b.round = Math.Max(from, t - 120); After(a, b, t); After(b, a, t); }
            }
            groups.RemoveAll(g => g.ships.Count == 0);
        }

        /// <summary>One exchange of salvoes: what is fired, less what the defence stops, falls on the ships by chance. Both sides fire before anyone sinks.</summary>
        public void Round(Group a, Group b, double t)
        {
            double Hit(Group f, Group to) { if (!f.Fires(t) || Spent(f)) return 0; double fire = 0, torp = 0; foreach (var s in f.ships) if (s.ammo > .02) { if (s.c != null && s.c.Sub) torp += s.Power * .5; else fire += s.Power * 1.1; } bool guard = to.ships.Any(s => s.c != null && s.c.role == Role.Destroyer); double stop = to.ships.Sum(s => (s.c?.airDefence ?? 0) * s.hp * (.4 + .6 * s.ammo)) * .4; return Math.Max(fire * .06, fire * (.6 + .8 * Rnd()) - stop * (.7 + .6 * Rnd())) + torp * (guard ? .35 : 1) * (.3 + 1.4 * Rnd()); }
            double x = Hit(a, b), y = Hit(b, a); void Spend(Group f, bool shot) { foreach (var s in f.ships) s.ammo = Math.Max(0, s.ammo - (shot ? .09 : .03)); } Spend(a, x > 0); if (!b.civil) Spend(b, y > 0); Wound(b, x); Wound(a, y);
        }
        void Wound(Group g, double dose) { for (int i = 0; i < 4 && dose > 0; i++) { var afloat = g.ships.Where(s => s.hp > 0).ToList(); if (afloat.Count == 0) return; var s2 = Pick(afloat); double d = i == 3 ? dose : dose * .5; if (s2.c != null && s2.c.Sub) d *= .2; s2.hp -= d / ((s2.c?.strength ?? 2) * 1.6); dose -= d; } }
        void After(Group g, Group foe, double t)
        {
            int had = g.ships.Count; for (int i = g.ships.Count - 1; i >= 0; i--) if (g.ships[i].hp <= .12) Lose(g, g.ships[i], t, foe.name); if (g.ships.Count * 2 <= had) g.hurt = true;
            if (g.ships.Count > 0 && !g.civil && Spent(g) && g.order != Order.Return) { Note(t, $"{g.name} breaks off and makes for home"); Home(g, t); }
        }
        /// <summary>A ship is gone, by numbers or for real.</summary>
        public void Lose(Group g, Ship s, double t, string by) { s.hp = 0; if (!g.ships.Remove(s)) return; g.Sort(); Note(t, $"{s.name} ({g.name}) sunk" + (string.IsNullOrEmpty(by) ? "" : $" by {by}")); Sunk?.Invoke(g, s, by); if (g.ships.Count > 0) nextFill = Math.Max(nextFill, t + Day); else nextFill = Math.Max(nextFill, t + Day * 2); }

        // ---- who sails ----
        static readonly string[] Merchant = { "Amberjack", "Bluewater", "Cormorant", "Dagny", "Eastern Star", "Fulmar", "Gannet", "Harvest Moon", "Iolanthe", "Jebediah's Luck", "Kestrel Bay", "Lodestar", "Marigold", "Northern Light", "Osprey", "Petrel", "Quayside", "Rosalind", "Southern Cross", "Tern", "Ursula", "Valentina", "Westerly", "Yarrow", "Zephyr" };
        static readonly string[] War = { "Resolute", "Vigilant", "Dauntless", "Intrepid", "Steadfast", "Relentless", "Valiant", "Audacious", "Defiant", "Sentinel", "Warspite", "Tenacious", "Fearless", "Implacable", "Trident", "Formidable" };
        public Ship New(ShipClass c) { int id = nextId++; var l = c.civil ? Merchant : War; string n = l[(id * 7) % l.Length]; if (groups.Any(g => g.ships.Any(s => s.name == n))) n += " " + (id % 90 + 10); return new Ship { id = id, cls = c.craft, c = c, name = n }; }
        public Group Add(string name, string faction, bool civil, Geo at, params Ship[] s) { var g = new Group { id = nextId++, name = name, faction = faction, civil = civil, pos = at }; g.ships.AddRange(s); g.Sort(); groups.Add(g); return g; }

        /// <summary>Keeps the wanted number of merchants and fleets at sea; the first time all at once and already under way.</summary>
        public void Fill(double t)
        {
            bool first = nextFill < 0; nextFill = t + Day / 2; if (ports.Count < 2) return; var cargo = classes.Values.Where(c => c.civil).ToList(); var war = classes.Values.Where(c => !c.civil).ToList();
            int have = groups.Where(g => g.civil).Sum(g => g.ships.Count(s => s.c != null && s.c.civil)), room = first ? 400 : 3;
            while (cargo.Count > 0 && have < set.traffic && room-- > 0)
            {
                var p = Pick(ports); string f = p.faction; if (f == "" && Rnd() < .35) f = Pick(ports).faction; var c = Pick(cargo); int n = c.role != Role.Coaster && Rnd() < .2 ? Math.Min(3, set.traffic - have) : 1; var l = new List<Ship>(); for (int i = 0; i < Math.Max(1, n); i++) l.Add(New(c)); have += l.Count;
                if (n > 1 && f != "") { var d = war.Where(q => q.role == Role.Destroyer).ToList(); if (d.Count > 0) l.Add(New(Pick(d))); }
                var g = Add(l.Count > 1 ? "Convoy " + (nextId % 90 + 10) : l[0].name, f, true, p.Sea(grid, 25), l.ToArray()); g.shape = Shape.Convoy; g.roe = Roe.Return; g.auto = true; g.order = Order.Trade; g.at = p.name; g.next = t; if (first) { g.next = t - Rnd() * Day * 3; }
                if (first) { Trade(g, g.next); }
            }
            if (have > set.traffic) { var g = groups.FirstOrDefault(q => q.civil && q.InPort && !q.live && q.ships.All(s => !s.own)); if (g != null) groups.Remove(g); }
            if (war.Count == 0) return;
            foreach (var f in teams.Keys.ToList())
            {
                var bases = ports.Where(p => p.faction == f).ToList(); if (bases.Count == 0) continue; var mine = groups.Where(g => !g.civil && g.faction == f && g.ships.Any(s => !s.own)).ToList(); int more = first ? set.fleets : 1;
                while (mine.Count < set.fleets && more-- > 0)
                {
                    int k = mine.Count; var p = bases[k % bases.Count]; var l = new List<Ship>(); ShipClass R(Role r) { var q = war.Where(c => c.role == r).ToList(); return q.Count == 0 ? null : Pick(q); } void Put(Role r, int n) { for (int i = 0; i < n; i++) { var c = R(r); if (c != null) l.Add(New(c)); } }
                    bool have2(Role r) => mine.Any(g => g.ships.Any(s => s.c != null && s.c.role == r)); string kind;
                    if (R(Role.Carrier) != null && !have2(Role.Carrier)) { Put(Role.Carrier, 1); Put(Role.Destroyer, 3); Put(Role.Submarine, 1); kind = "Carrier Group"; } else if (R(Role.Amphib) != null && !have2(Role.Amphib)) { Put(Role.Amphib, 1); Put(Role.Destroyer, 2); kind = "Landing Group"; } else if (R(Role.Submarine) != null && !have2(Role.Submarine)) { Put(Role.Submarine, 1); kind = "Submarine Patrol"; } else { Put(Role.Destroyer, 3); kind = "Destroyer Squadron"; }
                    if (l.Count == 0) Put(war[0].role, 2); var g2 = Add($"{kind} {nextId % 90 + 1}", f, false, p.Sea(grid, l.Any(s => s.c.Sub) ? 60 : 25), l.ToArray()); g2.home = g2.at = p.name; g2.auto = true; g2.zigzag = true; g2.next = t; g2.round = t; g2.shape = kind == "Destroyer Squadron" ? (Shape)(1 + (int)(Rnd() * 3)) : Shape.Screen; mine.Add(g2); if (first) Plan(g2, t - Rnd() * Day); else Note(t, $"{g2.name} ({f}) commissioned at {p.name}");
                }
                // one new ship at a time for a squadron that lies in port with a gap
                if (!first) { var g = mine.FirstOrDefault(q => q.InPort && !q.live && q.auto && q.ships.Count < 3 && !q.ships.Any(s => s.c == null || s.c.Sub)); var d = war.Where(c => c.role == Role.Destroyer).ToList(); if (g != null && d.Count > 0) { g.ships.Add(New(Pick(d))); g.Sort(); } }
            }
        }

        // ---- save ----
        public void Save(Bag b)
        {
            b.Set("last", last); b.Set("nextFill", nextFill); b.Set("nextId", nextId); b.Set("seed", seed); var o = b.Kid("SETTINGS"); o.Set("on", set.on); o.Set("battles", set.battles); o.Set("inPort", set.inPort); o.Set("map", set.map); o.Set("traffic", set.traffic); o.Set("fleets", set.fleets); o.Set("maxReal", set.maxReal); o.Set("showKm", set.showKm);
            foreach (var g in groups)
            {
                Where(g, last); var n = b.Kid("GROUP"); n.Set("id", g.id); n.Set("name", g.name); n.Set("faction", g.faction); n.Set("civil", g.civil); n.Set("auto", g.auto); n.Set("zigzag", g.zigzag); n.Set("home", g.home); n.Set("dest", g.dest); n.Set("at", g.at); n.Set("order", g.order.ToString()); n.Set("roe", g.roe.ToString()); n.Set("shape", g.shape.ToString()); n.Set("gap", g.gap); n.Set("target", g.target); n.Set("leg", g.leg); n.Set("next", g.next); n.Set("until", g.until); n.Set("alert", g.alert); n.Set("round", g.round); n.Set("hurt", g.hurt); n.Set("pos", g.pos); n.Set("course", g.course);
                foreach (var p in g.pts) n.Set("pt", p); if (g.track != null) { n.Set("t0", g.track.t0); n.Set("s0", g.live ? g.track.S(last) : g.track.s0); if (g.live) n.Set("t1", last); n.Set("v", g.track.v); foreach (var p in g.track.pts) n.Set("way", p); }
                foreach (var s in g.ships) { var k = n.Kid("SHIP"); k.Set("id", s.id); k.Set("cls", s.cls); k.Set("name", s.name); k.Set("berth", s.berth); k.Set("hp", s.hp); k.Set("ammo", s.ammo); k.Set("vessel", s.vessel); k.Set("own", s.own); }
            }
            foreach (var l in log) b.Set("log", l);
        }
        public void Load(Bag b)
        {
            groups.Clear(); log.Clear(); known.Clear(); last = b.D("last", -1); nextFill = b.D("nextFill", -1); nextId = Math.Max(1, b.I("nextId", 1)); seed = (uint)b.D("seed", 2463534242); if (seed == 0) seed = 1; log.AddRange(b.All("log"));
            foreach (var o in b.Kids("SETTINGS")) { set.on = o.B("on", true); set.battles = o.B("battles", true); set.inPort = o.B("inPort", true); set.map = o.B("map", true); set.traffic = o.I("traffic", 24); set.fleets = o.I("fleets", 3); set.maxReal = o.I("maxReal", 6); set.showKm = o.D("showKm", 40); }
            foreach (var n in b.Kids("GROUP"))
            {
                var g = new Group { id = n.I("id"), name = n.S("name"), faction = n.S("faction"), civil = n.B("civil"), auto = n.B("auto"), zigzag = n.B("zigzag"), home = n.S("home"), dest = n.S("dest"), at = n.S("at"), order = n.E("order", Order.Station), roe = n.E("roe", Roe.Free), shape = n.E("shape", Shape.Screen), gap = n.D("gap", 350), target = n.I("target", -1), leg = n.I("leg"), next = n.D("next"), until = n.D("until", 1e18), alert = n.D("alert"), round = n.D("round"), hurt = n.B("hurt"), pos = Bag.G(n.S("pos")), course = n.D("course") };
                foreach (var p in n.All("pt")) g.pts.Add(Bag.G(p)); var way = n.All("way").Select(Bag.G).ToList(); if (way.Count > 1) g.track = new Track(way, n.D("t1", n.D("t0")), n.D("v", 5)) { s0 = n.D("s0") };
                foreach (var k in n.Kids("SHIP")) { var s = new Ship { id = k.I("id"), cls = k.S("cls"), name = k.S("name"), berth = k.S("berth"), hp = k.D("hp", 1), ammo = k.D("ammo", 1), vessel = uint.TryParse(k.S("vessel"), out uint v) ? v : 0, own = k.B("own") }; classes.TryGetValue(s.cls, out s.c); if (s.c == null && !s.own) continue; g.ships.Add(s); }
                if (g.ships.Count > 0) { if (g.pts.Count > 0) g.leg = Math.Min(g.leg, g.pts.Count - 1); groups.Add(g); }
            }
        }
    }
}
