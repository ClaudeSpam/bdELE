using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BDArmory.Competition;
using BDArmory.Extensions;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>A kind of aeroplane that takes part in the traffic: one ELE_AIR_TRAFFIC node in any cfg file. A craft that is not installed is left out.</summary>
    public class TrafficType
    {
        public string craft = "", role = "Airliner", shows = "", path; public bool civil = true; public float speed = 190, altitude = 7000, weight = 1; public string[] names = { "KSA" };
        public static List<TrafficType> Load()
        {
            var o = new List<TrafficType>(); foreach (var n in GameDatabase.Instance.GetConfigNodes("ELE_AIR_TRAFFIC"))
            {
                var t = new TrafficType { craft = n.GetValue("craft") ?? "" }; n.TryGetValue("role", ref t.role); n.TryGetValue("shows", ref t.shows); n.TryGetValue("civil", ref t.civil); n.TryGetValue("speed", ref t.speed); n.TryGetValue("altitude", ref t.altitude); n.TryGetValue("weight", ref t.weight);
                string names = n.GetValue("callsigns"); if (!string.IsNullOrEmpty(names)) t.names = names.Split(',').Select(s => s.Trim()).ToArray(); if (t.shows == "") t.shows = t.craft.Replace("ELE ", "");
                string root = KSPUtil.ApplicationRootPath, save = HighLogic.SaveFolder ?? ""; foreach (var d in new[] { Path.Combine(root, "saves", save, "Ships", "SPH"), Path.Combine(root, "Ships", "SPH"), Path.Combine(root, "saves", save, "Ships", "VAB") }) { string f = Path.Combine(d, t.craft + ".craft"); if (t.path == null && File.Exists(f)) t.path = f; }
                if (t.path != null) o.Add(t); else Debug.Log($"[ELE Traffic] {t.craft}: craft not installed, left out");
            }
            return o;
        }
    }

    /// <summary>One flight. Nobody near: a place on a line, worked out from the clock. Somebody near: a real aeroplane with a pilot.</summary>
    public class TrafficFlight
    {
        public int id; public string craft = "", call = "", from = "", to = "", faction = "", role = "", note = ""; public bool civil = true, silent, warned; public double t0, startAlt, altitude = 7000, speed = 190; public uint vessel; public readonly List<Vector2d> pts = new();
        internal TrafficType type; internal double length = -1, retry; internal float asked = -1, close, parkedAt = -1; internal int parts; internal Vessel v; double[] legs;
        public bool Real => vessel != 0; public double Arrives => t0 + Length / speed;
        static double Arc(Vector2d a, Vector2d b, CelestialBody k) => Vector3d.Angle(k.GetSurfaceNVector(a.x, a.y), k.GetSurfaceNVector(b.x, b.y)) * Math.PI / 180 * k.Radius;
        public double Length { get { if (length < 0) { var k = AirTraffic.Home; legs = new double[Math.Max(0, pts.Count - 1)]; length = 0; for (int i = 0; i < legs.Length; i++) length += legs[i] = Arc(pts[i], pts[i + 1], k); } return length; } }
        public void Changed() => length = -1;
        /// <summary>Where the numbers say it is.</summary>
        public void Where(double ut, out double lat, out double lon, out double alt, out float course)
        {
            var k = AirTraffic.Home; double all = Length, s = Math.Max(0, Math.Min(all, (ut - t0) * speed)), d = s; int i = 0; while (i < legs.Length - 1 && d > legs[i]) { d -= legs[i]; i++; }
            Vector3d a = k.GetRelSurfaceNVector(pts[i].x, pts[i].y), b = k.GetRelSurfaceNVector(pts[Math.Min(i + 1, pts.Count - 1)].x, pts[Math.Min(i + 1, pts.Count - 1)].y); double f = legs.Length > 0 && legs[i] > 1 ? d / legs[i] : 0, w = Vector3d.Angle(a, b) * Math.PI / 180, si = Math.Sin(w);
            Vector3d n = si < 1e-9 ? a : (a * Math.Sin((1 - f) * w) + b * Math.Sin(f * w)) / si; n = n.normalized; lat = Math.Asin(Math.Max(-1, Math.Min(1, n.y))) * 180 / Math.PI; lon = Math.Atan2(n.z, n.x) * 180 / Math.PI;
            Vector3d north = Vector3d.Exclude(n, Vector3d.up).normalized, way = Vector3d.Exclude(n, b - a).normalized, east = new Vector3d(-Math.Sin(lon * Math.PI / 180), 0, Math.Cos(lon * Math.PI / 180)); course = Mathf.Repeat((float)(Math.Atan2(Vector3d.Dot(way, east), Vector3d.Dot(way, north)) * 180 / Math.PI), 360);
            alt = Math.Min(altitude, Math.Min(startAlt + s * .09, Math.Max(0, all - s) * .07)); alt = Math.Max(alt, 0);
        }
        public ConfigNode Save()
        {
            var c = CultureInfo.InvariantCulture; var n = new ConfigNode("FLIGHT"); n.AddValue("id", id); n.AddValue("craft", craft); n.AddValue("call", call); n.AddValue("from", from); n.AddValue("to", to); n.AddValue("faction", faction); n.AddValue("role", role); n.AddValue("civil", civil); n.AddValue("silent", silent);
            n.AddValue("t0", t0.ToString("R", c)); n.AddValue("startAlt", startAlt.ToString("R", c)); n.AddValue("altitude", altitude.ToString("R", c)); n.AddValue("speed", speed.ToString("R", c)); n.AddValue("vessel", vessel); foreach (var p in pts) n.AddValue("point", p.x.ToString("R", c) + "," + p.y.ToString("R", c)); return n;
        }
        public static TrafficFlight Load(ConfigNode n)
        {
            var c = CultureInfo.InvariantCulture; var f = new TrafficFlight(); n.TryGetValue("id", ref f.id); n.TryGetValue("craft", ref f.craft); n.TryGetValue("call", ref f.call); n.TryGetValue("from", ref f.from); n.TryGetValue("to", ref f.to); n.TryGetValue("faction", ref f.faction); n.TryGetValue("role", ref f.role); n.TryGetValue("civil", ref f.civil); n.TryGetValue("silent", ref f.silent);
            n.TryGetValue("t0", ref f.t0); n.TryGetValue("startAlt", ref f.startAlt); n.TryGetValue("altitude", ref f.altitude); n.TryGetValue("speed", ref f.speed); n.TryGetValue("vessel", ref f.vessel); foreach (var s in n.GetValues("point")) { var a = s.Split(','); if (a.Length == 2 && double.TryParse(a[0], NumberStyles.Float, c, out double x) && double.TryParse(a[1], NumberStyles.Float, c, out double y)) f.pts.Add(new Vector2d(x, y)); } return f.pts.Count > 1 ? f : null;
        }
    }

    [KSPScenario(ScenarioCreationOptions.AddToAllGames, GameScenes.SPACECENTER, GameScenes.FLIGHT, GameScenes.TRACKSTATION)]
    public class AirTraffic : ScenarioModule
    {
        public static AirTraffic Instance; public static CelestialBody Home => FlightGlobals.GetHomeBody();
        public readonly List<TrafficFlight> flights = new(); public readonly List<string> news = new(); public bool on = true; public int civil = 40, military = 14, maxReal = 3; int nextId = 1; float tickAt; List<TrafficType> types; readonly System.Random dice = new(); public static TrafficFlight Hunting;
        public override void OnAwake() { base.OnAwake(); Instance = this; Hunting = null; }
        void OnDestroy() { if (Instance == this) Instance = null; }
        public override void OnSave(ConfigNode n) { base.OnSave(n); Store(); n.AddValue("on", on); n.AddValue("civil", civil); n.AddValue("military", military); n.AddValue("maxReal", maxReal); n.AddValue("nextId", nextId); foreach (var f in flights) n.AddNode(f.Save()); }
        public override void OnLoad(ConfigNode n) { base.OnLoad(n); n.TryGetValue("on", ref on); n.TryGetValue("civil", ref civil); n.TryGetValue("military", ref military); n.TryGetValue("maxReal", ref maxReal); n.TryGetValue("nextId", ref nextId); flights.Clear(); foreach (var x in n.GetNodes("FLIGHT")) { var f = TrafficFlight.Load(x); if (f != null) flights.Add(f); } }
        void News(string t) { news.Insert(0, $"{KSPUtil.PrintTimeCompact(Planetarium.GetUniversalTime() % 21600, false)}  {t}"); if (news.Count > 20) news.RemoveAt(20); }

        /// <summary>The numbers follow the real aeroplane, so a saved game or a scene change picks the flight up where it was.</summary>
        void Store() { foreach (var f in flights) if (f.Real && f.v != null && f.v.state != Vessel.State.DEAD) Follow(f); }
        void Follow(TrafficFlight f)
        {
            var v = f.v; var rest = new List<Vector2d> { new(v.latitude, v.longitude) }; var p = SmartPilot.Of(v)?.mission; if (p != null && p.kind == MissionKind.Route && p.points.Count > 0) for (int i = Mathf.Clamp(p.index, 0, p.points.Count - 1); i < p.points.Count; i++) rest.Add(p.points[i]); rest.Add(f.pts[f.pts.Count - 1]); f.pts.Clear(); f.pts.AddRange(rest); f.startAlt = v.altitude; f.t0 = Planetarium.GetUniversalTime(); f.Changed();
        }

        /// <summary>A flight that is only a number, ready to be taken over by the player.</summary>
        public static JumpTarget Target(TrafficFlight f)
        {
            if (f.type == null) return null; double ut = Planetarium.GetUniversalTime(); f.Where(ut, out double la, out double lo, out double al, out float co); al = Math.Max(al, Math.Max(0, Home.TerrainAltitude(la, lo)) + 900);
            return new JumpTarget { name = $"{f.call} ({f.type.shows})", path = f.type.path, lat = la, lon = lo, alt = al, speed = f.speed, course = co, made = id => { f.vessel = id; f.v = null; f.asked = -1; f.startAlt = Math.Max(f.startAlt, al); }, ready = (v, dir) => { int i = f.id; var me = Instance?.flights.Find(q => q.id == i); if (me == null) return; me.type ??= f.type; v.ActionGroups.SetGroup(KSPActionGroup.Gear, false); v.ActionGroups.SetGroup(KSPActionGroup.Brakes, false); foreach (var e in v.FindPartModulesImplementing<ModuleEngines>()) if (!e.EngineIgnited && e.part.FindModuleImplementing<Weapons.Missiles.MissileBase>() == null) e.Activate(); FlightInputHandler.state.mainThrottle = .7f; Instance.Made(me, v, dir, false); } };
        }
        /// <summary>The player leaves: the real aeroplane becomes a number again and flies on.</summary>
        public void Unreal(TrafficFlight f) { if (f.v != null) Follow(f); f.v = null; f.vessel = 0; f.parts = 0; if (Hunting == f) Hunting = null; }

        void Update()
        {
            if (Time.realtimeSinceStartup < tickAt || Home == null) return; tickAt = Time.realtimeSinceStartup + 1; try { Tick(); } catch (Exception e) { Debug.LogError("[ELE Traffic] " + e); tickAt = Time.realtimeSinceStartup + 15; }
        }

        void Tick()
        {
            double ut = Planetarium.GetUniversalTime(); types ??= TrafficType.Load(); if (types.Count == 0) return;
            foreach (var f in flights.ToList()) { f.type ??= types.Find(t => t.craft == f.craft); if (f.type == null) { flights.Remove(f); continue; } if (f.Real) Live(f, ut); else if (ut > f.Arrives + 60 || !on) flights.Remove(f); }
            if (!on) return; var ports = Airports.All(Home).Where(p => p.site == null || p.site.length <= 0 || p.site.length > 700).ToList(); int made = 0; while (made < 6 && flights.Count(f => f.civil) < civil && Launch(ports, true, ut)) made++; while (made < 9 && flights.Count(f => !f.civil) < military && Launch(ports, false, ut)) made++;
            if (HighLogic.LoadedSceneIsFlight) { Near(ut); Hunt(ut); }
        }

        double Next() => dice.NextDouble();
        bool Launch(List<Airports.Port> ports, bool civ, double ut)
        {
            var kinds = types.Where(t => t.civil == civ).ToList(); if (kinds.Count == 0 || ports.Count == 0) return false; double w = Next() * kinds.Sum(t => t.weight); var ty = kinds[kinds.Count - 1]; foreach (var t in kinds) { w -= t.weight; if (w <= 0) { ty = t; break; } }
            string side = ""; var from = ports[dice.Next(ports.Count)]; if (!civ && FactionsScenario.Instance != null && FactionsScenario.Instance.bases.Count > 0) { var b = FactionsScenario.Instance.bases[dice.Next(FactionsScenario.Instance.bases.Count)]; side = b.faction; from = ports.OrderBy(p => (p.At(0) - Home.GetWorldSurfacePosition(b.lat, b.lon, 0)).sqrMagnitude).First(); }
            var f = new TrafficFlight { id = nextId++, craft = ty.craft, type = ty, role = ty.role, civil = civ, faction = side, from = from.name, speed = ty.speed * (.92 + Next() * .16), altitude = ty.altitude * (.8 + Next() * .4) }; f.call = $"{ty.names[dice.Next(ty.names.Length)]} {dice.Next(10, 990)}"; f.pts.Add(new Vector2d(from.lat, from.lon));
            bool point = ty.role == "Airliner" || ty.role == "Cargo"; if (point && ports.Count > 1) { var others = ports.Where(p => p != from && (p.At(0) - from.At(0)).magnitude > 25000).ToList(); if (others.Count == 0) point = false; else { var to = others[dice.Next(others.Count)]; f.to = to.name; f.pts.Add(new Vector2d(to.lat, to.lon)); } } else point = false;
            if (!point) { f.to = from.name; double a = Next() * 2 * Math.PI, d = 3 + Next() * 7, c = Math.Max(.2, Math.Cos(from.lat * Math.PI / 180)); Vector2d mid = new(Math.Max(-80, Math.Min(80, from.lat + Math.Cos(a) * d)), from.lon + Math.Sin(a) * d / c); double h = Next() * Math.PI, l = 1 + Next() * 1.5; Vector2d x = new(mid.x + Math.Cos(h) * l, mid.y + Math.Sin(h) * l / c), y = new(mid.x - Math.Cos(h) * l, mid.y - Math.Sin(h) * l / c); int laps = ty.role == "Fighter" ? 3 : 6; for (int i = 0; i < laps; i++) { f.pts.Add(x); f.pts.Add(y); } f.pts.Add(new Vector2d(from.lat, from.lon)); }
            f.t0 = ut - (flights.Count(q => q.civil == civ) < (civ ? civil : military) * .7 ? Next() * .85 * f.Length / f.speed : 0); f.silent = civ && dice.Next(25) == 0; flights.Add(f); return true;      // the first ones are already on their way
        }

        // ---- numbers into aeroplanes and back
        void Near(double ut)
        {
            var me = FlightGlobals.ActiveVessel; if (me == null || me.mainBody != Home || TimeWarp.CurrentRate > 1.01f || !FlightGlobals.ready || me.altitude > 40000) return; int real = flights.Count(f => f.Real || f.asked > 0);
            foreach (var f in flights.Where(q => !q.Real)) { if (f.asked > 0) { if (Time.time - f.asked > 90) { f.asked = -1; f.retry = ut + 600; Debug.LogWarning($"[ELE Traffic] {f.call}: could not be made"); } continue; }
                if (real >= maxReal || ut < f.retry) continue; f.Where(ut, out double la, out double lo, out double al, out float co); if (al < 1500 || al - Math.Max(0, Home.TerrainAltitude(la, lo)) < 1000 || (Home.GetWorldSurfacePosition(la, lo, al) - me.CoMD).magnitude > AICommander.MaterializeKm * 1000 * .9) continue; real++; Make(f, ut); }
        }
        void Make(TrafficFlight f, double ut)
        {
            f.Where(ut, out double la, out double lo, out double al, out _); f.Where(ut + 60, out double la2, out double lo2, out _, out _); f.asked = Time.time; Materializer.Request(new AirFlight { id = -f.id, craft = f.craft, path = f.type.path, mission = FlightMission.CAP, lat = la, lon = lo, alt = al, tLat = la2, tLon = lo2, speed = (float)f.speed, faction = f.faction, made = (v, dir) => Made(f, v, dir) });
        }
        void Made(TrafficFlight f, Vessel v, Vector3 dir, bool hold = true)
        {
            f.asked = -1; f.v = v; f.vessel = v.persistentId; f.parts = v.parts.Count; v.vesselName = $"{f.call} ({f.type.shows})"; v.vesselType = VesselType.Plane; if (hold && v.GetComponent<SpawnHold>() == null) SpawnHold.Attach(v, dir, (float)f.speed); var wm = v.ActiveController().WM; var side = FactionsScenario.FactionByName(f.faction);
            if (wm != null) { if (f.civil || side == null) { var t = BDTeam.Get("CIVIL"); t.Neutral = true; wm.SetTeam(t); } else { wm.SetTeam(side.BDTeam); Nations.Dress(v, side); } } Plan(f, v); Debug.Log($"[ELE Traffic] {f.call} is real: {v.parts.Count} parts, {f.from} to {f.to}");
        }
        static void Plan(TrafficFlight f, Vessel v)
        {
            var p = SmartPilot.Of(v); if (p == null || !p.Flies) return; var m = new FlightPlan { from = f.from, to = f.to, altitude = (float)f.altitude, speed = (float)f.speed, fire = false, kind = f.pts.Count > 2 ? MissionKind.Route : MissionKind.Transport }; if (m.kind == MissionKind.Route) { double s = (Planetarium.GetUniversalTime() - f.t0) * f.speed; int i = 0; for (; i < f.pts.Count - 2; i++) { double leg = Over(f.pts[i], f.pts[i + 1]); if (s < leg) break; s -= leg; } for (int k = i + 1; k < f.pts.Count - 1; k++) m.points.Add(f.pts[k]); if (m.points.Count == 0) m.kind = MissionKind.Transport; } p.Begin(m); if (m.kind == MissionKind.Route) m.from = m.to = f.to;
        }
        static double Over(Vector2d a, Vector2d b) => Vector3d.Angle(Home.GetSurfaceNVector(a.x, a.y), Home.GetSurfaceNVector(b.x, b.y)) * Math.PI / 180 * Home.Radius;

        void Live(TrafficFlight f, double ut)
        {
            if (f.v == null || f.v.persistentId != f.vessel) f.v = FlightGlobals.Vessels.Find(q => q != null && q.persistentId == f.vessel); var v = f.v; if (!HighLogic.LoadedSceneIsFlight) return;
            if (v == null || v.state == Vessel.State.DEAD) { News($"{f.call} was lost near {f.to}"); flights.Remove(f); return; } if (f.parts == 0) f.parts = v.parts.Count; if (v.loaded && v.parts.Count < f.parts * .55f) { News($"{f.call} ({f.type.shows}) was brought down"); WorldKeeper.Wreck(v); flights.Remove(f); return; }        // the wreck stays
            var me = FlightGlobals.ActiveVessel; if (me == null || me == v) return; double d = (me.CoMD - v.CoMD).magnitude; var p = SmartPilot.Of(v);
            if (!f.warned && d < 400 && !me.LandedOrSplashed) { f.close += 1; if (f.close > 10) { f.warned = true; if (f.silent) { f.silent = false; News($"{f.call} identified by {me.vesselName}"); Radio(f, "sorry, our radio was out. We follow your orders"); } else Radio(f, f.civil ? "we see you on our wing. Do you want us to follow or to land?" : "good morning. Keep your distance, please"); } }
            if (p != null && p.mission != null && p.mission.step == MissionStep.Parked) { if (f.parkedAt < 0) f.parkedAt = Time.time; if (Time.time - f.parkedAt > 240 && f.civil) { f.parkedAt = -1; var ports = Airports.All(Home).Where(q => q.name != f.to).ToList(); if (ports.Count > 0) { var n = ports[dice.Next(ports.Count)]; f.from = f.to; f.to = n.name; f.pts.Clear(); f.pts.Add(new Vector2d(v.latitude, v.longitude)); f.pts.Add(new Vector2d(n.lat, n.lon)); f.t0 = ut; f.startAlt = 0; f.Changed(); f.warned = false; Plan(f, v); } } }
            if (d < AICommander.DematerializeKm * 1000 && v.loaded) return; bool down = v.LandedOrSplashed; Follow(f); if (Hunting == f) Hunting = null; Materializer.despawning.Add(v.persistentId); v.Die(); f.v = null; f.vessel = 0; f.parts = 0; f.retry = ut + 20; if (down) flights.Remove(f);
        }
        static void Radio(TrafficFlight f, string t) => ScreenMessages.PostScreenMessage($"{f.call}: {t}", 6, ScreenMessageStyle.UPPER_CENTER);

        // ---- orders over the radio
        public static bool Obeys(TrafficFlight f) => f.Real && f.v != null && !f.silent && (f.civil || (FactionsScenario.FactionByName(f.faction)?.IsPlayer ?? true));
        public static void Order(TrafficFlight f, int what)
        {
            var p = SmartPilot.Of(f.v); if (p == null) return; if (!Obeys(f)) { ScreenMessages.PostScreenMessage($"{f.call} does not answer", 4, ScreenMessageStyle.UPPER_CENTER); return; }
            if (what == 0) { p.Player(PilotJob.Formation, FlightGlobals.ActiveVessel); Radio(f, "following you"); } else if (what == 1) { var a = Airports.Nearest(f.v); if (a == null) return; f.to = a.name; f.pts.Clear(); f.pts.Add(new Vector2d(f.v.latitude, f.v.longitude)); f.pts.Add(new Vector2d(a.lat, a.lon)); f.startAlt = f.v.altitude; f.t0 = Planetarium.GetUniversalTime(); f.Changed(); Plan(f, f.v); Radio(f, $"landing at {a.name}"); } else { Plan(f, f.v); Radio(f, $"going on to {f.to}"); }
        }
        /// <summary>Your own pilot flies to a flight and settles on its wing.</summary>
        public static void Intercept(TrafficFlight f) { Hunting = f; huntAt = 0; } static float huntAt;
        void Hunt(double ut)
        {
            var f = Hunting; if (f == null || Time.time < huntAt) return; huntAt = Time.time + 5; var me = FlightGlobals.ActiveVessel; var p = SmartPilot.Of(me); if (p == null || !p.Flies || !flights.Contains(f)) { Hunting = null; ScreenMessages.PostScreenMessage("Interception over", 4, ScreenMessageStyle.UPPER_CENTER); return; }
            if (f.Real && f.v != null && (f.v.CoMD - me.CoMD).magnitude < 6000) { p.Player(PilotJob.Formation, f.v); Hunting = null; return; } double la, lo, al; float co; if (f.Real && f.v != null) { la = f.v.latitude; lo = f.v.longitude; al = f.v.altitude; } else { f.Where(ut, out la, out lo, out al, out co); double far = (Home.GetWorldSurfacePosition(la, lo, al) - me.CoMD).magnitude; f.Where(ut + Math.Min(900, far / Math.Max(150, me.srfSpeed)), out la, out lo, out al, out co); }
            var m = p.mission; if (m == null || m.why != "intercept") { m = new FlightPlan { kind = MissionKind.Route, altitude = (float)Math.Max(1000, al), speed = (float)f.speed * 1.35f }; m.points.Add(new Vector2d(la, lo)); m.repeat = true; p.Begin(m); m.why = "intercept"; } else { if (m.paused) { Hunting = null; return; } m.points[0] = new Vector2d(la, lo); m.altitude = (float)Math.Max(1000, al); }
        }
    }
}
