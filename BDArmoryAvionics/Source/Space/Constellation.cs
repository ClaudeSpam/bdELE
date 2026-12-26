using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

using BDArmory.Competition;
using BDArmory.UI;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics.Orbital
{
    /// <summary>A craft seen from orbit, and where it was at that moment.</summary>
    public class Sighting { public string name, by, team; public double lat, lon, ut; public bool ship; }

    /// <summary>
    /// What the satellites do for their team. Places come from the real orbits, so a satellite far from the craft you fly works too, and only
    /// while it is really overhead. Feeds the data link that is already there: sightings and launches become tracks, a relay becomes a path.
    /// </summary>
    [KSPScenario(ScenarioCreationOptions.AddToAllGames, GameScenes.FLIGHT, GameScenes.TRACKSTATION, GameScenes.SPACECENTER)]
    public class Constellation : ScenarioModule
    {
        public class Sat { public Vessel v; public string kind, team; public bool works, linked; public ModuleELESatellite live; public Vector3d pos; }
        public static Constellation Instance;
        public readonly List<Sat> sats = new(); public readonly Dictionary<Guid, Sighting> seen = new(); public readonly Dictionary<string, double> basesSeen = new(); readonly HashSet<string> navOpen = new();
        readonly Dictionary<Guid, bool> isSat = new(); readonly HashSet<int> handled = new(); readonly Dictionary<Vessel, float> warned = new(); float nextList, nextLook, nextNav; int turn;
        public const float EyeUp = 45, RadarUp = 25, RadarTop = 72, WatchUp = 5, NavUp = 8, EyeReach = 700000, RadarReach = 700000; public const int NavFull = 4;

        public override void OnAwake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }
        public override void OnLoad(ConfigNode n)
        {
            var ci = CultureInfo.InvariantCulture; foreach (var t in n.GetValues("navigation")) navOpen.Add(t);
            foreach (var q in n.GetNodes("SEEN")) try { seen[new Guid(q.GetValue("id"))] = new Sighting { name = q.GetValue("name"), by = q.GetValue("by"), team = q.GetValue("team"), lat = double.Parse(q.GetValue("lat"), ci), lon = double.Parse(q.GetValue("lon"), ci), ut = double.Parse(q.GetValue("ut"), ci), ship = q.GetValue("ship") == "True" }; } catch (Exception e) { Debug.LogWarning("[ELE.Space]: a sighting could not be read: " + e.Message); }
            foreach (var q in n.GetNodes("BASE")) if (q.GetValue("site") is string s && double.TryParse(q.GetValue("ut"), NumberStyles.Float, ci, out var u)) basesSeen[s] = u;
        }
        public override void OnSave(ConfigNode n)
        {
            var ci = CultureInfo.InvariantCulture; foreach (var t in navOpen) n.AddValue("navigation", t);
            foreach (var kv in seen) { var q = n.AddNode("SEEN"); var s = kv.Value; q.AddValue("id", kv.Key); q.AddValue("name", s.name); q.AddValue("by", s.by); q.AddValue("team", s.team); q.AddValue("lat", s.lat.ToString("R", ci)); q.AddValue("lon", s.lon.ToString("R", ci)); q.AddValue("ut", s.ut.ToString("R", ci)); q.AddValue("ship", s.ship); }
            foreach (var kv in basesSeen) { var q = n.AddNode("BASE"); q.AddValue("site", kv.Key); q.AddValue("ut", kv.Value.ToString("R", ci)); }
        }

        public static string PlayerTeam { get { var f = FactionsScenario.Instance != null ? FactionsScenario.Instance.factions.Find(q => q.IsPlayer) : null; return f != null ? f.team : "A"; } }
        public static string NewName(string kind) { int n = 1; while (FlightGlobals.Vessels.Exists(v => v != null && v.vesselName == $"{kind} {n}")) n++; return $"{kind} {n}"; }
        public static string Describe(string kind) => kind switch
        {
            "Eye" => "Picture satellite. Sees craft and bases below it, in daylight only and close to straight down.",
            "Radar" => "Radar satellite. Finds craft on land and sea by day and night, off to both sides of its track but not straight below.",
            "Relay" => "Relay satellite. Joins units beyond the horizon to the data link while it sees both ends.",
            "Nav" => "Navigation satellite. Four at work open the service: from then on GPS weapons are only fully accurate where four are in view.",
            "Watch" => "Launch warning satellite. Sees the heat of burning missiles over the whole half of the planet below it.",
            _ => "Inspector. Reports on craft in orbit within 150 km and holds its place beside one when close."
        };

        static string TeamOf(Vessel v)
        {
            if (v.loaded) { var wm = v.FindPartModuleImplementing<BDArmory.Control.MissileFire>(); return wm != null ? wm.teamString : null; }
            foreach (var p in v.protoVessel.protoPartSnapshots) foreach (var m in p.modules) if (m.moduleName == "MissileFire") return m.moduleValues.GetValue("teamString") ?? ""; return null;
        }
        static bool Known(string t) => !string.IsNullOrEmpty(t);
        void List()
        {
            sats.Clear(); foreach (var v in FlightGlobals.Vessels)
            {
                if (v == null || v.vesselType == VesselType.Debris && !v.loaded || v.vesselType == VesselType.Flag || v.isEVA) continue;
                if (v.loaded) { var m = v.FindPartModuleImplementing<ModuleELESatellite>(); if (m != null && m.free) sats.Add(new Sat { v = v, kind = m.kind, team = m.team, works = m.works, live = m }); continue; }
                if (v.protoVessel == null) continue; if (!isSat.TryGetValue(v.id, out var yes)) isSat[v.id] = yes = IsSat(v); if (!yes) continue;
                foreach (var p in v.protoVessel.protoPartSnapshots) foreach (var m in p.modules) if (m.moduleName == nameof(ModuleELESatellite) && m.moduleValues.GetValue("free") == "True") { var pre = PartLoader.getPartInfoByName(p.partName)?.partPrefab.FindModuleImplementing<ModuleELESatellite>(); if (pre != null) sats.Add(new Sat { v = v, kind = pre.kind, team = m.moduleValues.GetValue("team"), works = m.moduleValues.GetValue("works") == "True" }); }
            }
            foreach (var s in sats) { if (s.live != null) s.works = s.live.works; s.linked = !CommNet.CommNetScenario.CommNetEnabled || s.v.connection == null || s.v.connection.IsConnected; }
            foreach (var g in sats.Where(s => s.works && s.kind == "Nav").GroupBy(s => s.team)) if (g.Count() >= NavFull && Known(g.Key) && navOpen.Add(g.Key) && g.Key == PlayerTeam) ScreenMessages.PostScreenMessage("Navigation service open: four satellites at work", 8);
        }

        readonly Dictionary<Guid, double> due = new(); float nextRaise;
        /// <summary>The last burn of a satellite nobody is near: done at the top of its transfer orbit, paid for with its own fuel.</summary>
        void RaiseAway()
        {
            double now = Planetarium.GetUniversalTime(); foreach (var v in FlightGlobals.Vessels)
            {
                if (v == null || v.loaded || v.protoVessel == null || v.orbit == null || !isSat.TryGetValue(v.id, out var yes) && !(isSat[v.id] = yes = IsSat(v)) || !yes) continue;
                foreach (var p in v.protoVessel.protoPartSnapshots) foreach (var m in p.modules)
                {
                    if (m.moduleName != nameof(ModuleELESatellite) || m.moduleValues.GetValue("raise") != "True") continue; if (!due.TryGetValue(v.id, out var at)) { due[v.id] = now + v.orbit.timeToAp; continue; } if (now < at) continue; due.Remove(v.id);
                    var b = v.mainBody; Vector3d r = v.orbit.getRelativePositionAtUT(at), u = v.orbit.getOrbitalVelocityAtUT(at), w = Vector3d.Exclude(r.normalized, u).normalized * Math.Sqrt(b.gravParameter / r.magnitude); double dv = (w - u).magnitude, wet = p.mass, ve = 9.81 * 290; var f = p.resources.Find(q => q.resourceName == "MonoPropellant"); if (f == null) continue; wet += f.amount * .004; double use = wet * (1 - Math.Exp(-dv / ve)) / .004;
                    m.moduleValues.SetValue("raise", "False"); if (use > f.amount) { ScreenMessages.PostScreenMessage($"{v.vesselName}: not enough fuel for the last burn", 6); continue; }
                    f.amount -= use; v.orbit.UpdateFromStateVectors(r, w, b, at); v.orbit.Init(); v.orbit.UpdateFromUT(now); m.moduleValues.SetValue("works", m.moduleValues.GetValue("unfolded") == "1" ? "True" : "False"); ScreenMessages.PostScreenMessage($"{v.vesselName}: in its orbit, {v.orbit.PeA / 1000:0} x {v.orbit.ApA / 1000:0} km", 6); Debug.Log($"[ELE.Space]: {v.vesselName} raised on rails, {dv:0} m/s, {use:0} units");
                }
            }
        }
        static bool IsSat(Vessel v) => v.protoVessel.protoPartSnapshots.Exists(p => p.partName.StartsWith("ELE.Sat") && p.partName != "ELE.SatLifter");

        void Update()
        {
            if (Time.time >= nextRaise && FlightGlobals.fetch != null) { nextRaise = Time.time + 2; RaiseAway(); }
            if (!HighLogic.LoadedSceneIsFlight || !FlightGlobals.ready) return; float now = Time.time; if (now >= nextList) { nextList = now + 4; List(); } if (sats.Count == 0 && navOpen.Count == 0) return;
            if (now >= nextLook) { nextLook = now + .5f; Places(); Look(); }
            if (now >= nextNav) { nextNav = now + .25f; if (navOpen.Count > 0) Navigation(); }
        }
        void Places() { for (int i = 0; i < sats.Count; i++) if (sats[i].v != null) sats[i].pos = sats[i].v.loaded ? sats[i].v.CoMD : sats[i].v.GetWorldPos3D(); }

        /// <summary>Height of a satellite above the horizon as seen from a place, in degrees; negative below it.</summary>
        public static double Elevation(Vector3d at, Vector3d sat, CelestialBody b, out double range) { var d = sat - at; range = d.magnitude; return range < 1 ? 90 : 90 - Vector3d.Angle(d, at - b.position); }
        /// <summary>Can this satellite see the ground there at this moment?</summary>
        public static bool CanSee(string kind, Vector3d at, Vector3d sat, CelestialBody b)
        {
            double e = Elevation(at, sat, b, out var far); if (kind == "Eye") return e > EyeUp && far < EyeReach && Vector3d.Angle(Planetarium.fetch.Sun.position - at, at - b.position) < 86; if (kind == "Radar") return e > RadarUp && e < RadarTop && far < RadarReach; return kind == "Watch" ? e > WatchUp : kind == "Nav" ? e > NavUp : e > 2;
        }

        /// <summary>Unloaded craft and bases, a few per call. What was seen stays on the map with its age.</summary>
        void Look()
        {
            var vs = FlightGlobals.Vessels; double ut = Planetarium.GetUniversalTime(); bool any = sats.Exists(s => s.works && s.linked && (s.kind == "Eye" || s.kind == "Radar") && s.team == PlayerTeam); if (!any) return; string mine = PlayerTeam;
            for (int k = 0; k < 12 && vs.Count > 0; k++)
            {
                turn = (turn + 1) % vs.Count; var v = vs[turn]; if (v == null || v.vesselType <= VesselType.Unknown || v.vesselType == VesselType.Flag || v.isEVA || !(v.LandedOrSplashed)) continue;
                foreach (var s in sats) if (s.works && s.linked && s.team == mine && (s.kind == "Eye" || s.kind == "Radar") && s.v.mainBody == v.mainBody && CanSee(s.kind, v.GetWorldPos3D(), s.pos, v.mainBody))
                    { var t = TeamOf(v); if (t == mine) break; seen[v.id] = new Sighting { name = s.kind == "Eye" ? v.vesselName : v.Splashed ? "Ship" : "Vehicle", by = s.v.vesselName, team = s.kind == "Eye" ? t ?? "" : "", lat = v.latitude, lon = v.longitude, ut = ut, ship = v.Splashed }; break; }
            }
            var f = FactionsScenario.Instance; var home = FlightGlobals.GetHomeBody(); if (f != null) foreach (var b in f.bases) { if (basesSeen.TryGetValue(b.site, out var u) && ut - u < 60) continue; var at = home.GetWorldSurfacePosition(b.lat, b.lon, b.alt); foreach (var s in sats) if (s.works && s.linked && s.team == mine && (s.kind == "Eye" || s.kind == "Radar") && s.v.mainBody == home && CanSee(s.kind, at, s.pos, home)) { basesSeen[b.site] = ut; break; } }
            if (seen.Count > 150) foreach (var id in seen.OrderBy(q => q.Value.ut).Take(30).Select(q => q.Key).ToList()) seen.Remove(id);
        }
        /// <summary>For the missions: has a satellite of ours looked at this base since then?</summary>
        public static bool Looked(string site, double since) => Instance != null && Instance.basesSeen.TryGetValue(site, out var u) && u >= since;

        /// <summary>Called by the data link after the units have found each other: a relay that sees a cut-off unit and a linked one joins them.</summary>
        public static void Link(TeamNetwork net)
        {
            var me = Instance; if (me == null || me.sats.Count == 0) return; if (C4ISRSettings.LinkModel == LinkModel.CommNet && CommNet.CommNetScenario.CommNetEnabled) return;     // there KSP's own relay antennas do it
            foreach (var s in me.sats)
            {
                if (!s.works || s.kind != "Relay" || s.v == null || s.team != net.team.Name) continue; bool one = false; int hops = 9;
                foreach (var n in net.nodes) if (n.connected && Over(s, n.vessel)) { one = true; hops = Math.Min(hops, n.hops); } if (!one) continue;
                foreach (var n in net.nodes) if (!n.connected && n.LinkEnabled && Over(s, n.vessel)) DataLinkNetwork.SetLink(n, true, LinkPath.Relay, hops + 2, .8f, 2 * (s.pos - n.vessel.CoMD).magnitude / 299792458.0);
            }
        }
        static bool Over(Sat s, Vessel v) => v != null && s.v.mainBody == v.mainBody && Elevation(v.CoMD, s.pos, v.mainBody, out _) > 2;

        /// <summary>Called by the data link while it puts the picture together: what the satellites see of the craft around.</summary>
        public static void Feed(TeamNetwork net, float now)
        {
            var me = Instance; if (me == null || me.sats.Count == 0) return; bool link = net.ConnectedCount > 0; if (!link) return;
            foreach (var s in me.sats)
            {
                if (!s.works || !s.linked || s.v == null || s.team != net.team.Name) continue;
                if (s.kind == "Eye" || s.kind == "Radar")
                    foreach (var v in FlightGlobals.VesselsLoaded) { if (v == null || v == s.v || v.packed || v.mainBody != s.v.mainBody || v.vesselType <= VesselType.Unknown || v.isEVA || v.radarAltitude > (s.kind == "Eye" ? 12000 : 300) || !CanSee(s.kind, v.CoMD, s.pos, v.mainBody)) continue; var t = DataLinkNetwork.Report(net, v, v.CoM, v.Splashed || v.Landed ? v.srf_velocity : v.obt_velocity - (Vector3d)v.mainBody.getRFrmVel(v.CoMD), null, null, now); if (t != null) t.bySat = true; }
                else if (s.kind == "Watch")
                    foreach (var w in BDATargetManager.FiredMissiles)
                    {
                        var m = w as MissileBase; if (m == null || m.vessel == null || m.MissileState != MissileBase.MissileStates.Boost && m.MissileState != MissileBase.MissileStates.Cruise || m.part.mass + m.part.GetResourceMass() < .35f || s.v.mainBody != m.vessel.mainBody || !CanSee("Watch", m.vessel.CoMD, s.pos, m.vessel.mainBody)) continue; if (m.Team != null && m.Team.Name == s.team) continue;
                        var t = DataLinkNetwork.Report(net, m.vessel, m.vessel.CoM, m.vessel.srf_velocity, null, null, now); if (t == null) continue; t.bySat = true; t.isMissile = true; if (m.Team != null) { t.team = m.Team; t.hostile = net.team.IsEnemy(m.Team); }
                        if (!me.warned.ContainsKey(m.vessel)) { me.warned[m.vessel] = now; if (s.team == PlayerTeam && FlightGlobals.ActiveVessel != null) { var d = m.vessel.CoM - FlightGlobals.ActiveVessel.CoM; ScreenMessages.PostScreenMessage($"LAUNCH SEEN FROM ORBIT: {d.magnitude / 1000:0} km {Compass(d, FlightGlobals.ActiveVessel)}", 6, ScreenMessageStyle.UPPER_CENTER); } }
                    }
            }
            if (me.warned.Count > 60) foreach (var k in me.warned.Keys.Where(k => k == null).ToList()) me.warned.Remove(k);
        }
        static string Compass(Vector3 d, Vessel v) { var n = Vector3.ProjectOnPlane(v.mainBody.transform.up, v.upAxis).normalized; var e = Vector3.Cross(v.upAxis, n); float a = Mathf.Atan2(Vector3.Dot(d, e), Vector3.Dot(d, n)) * Mathf.Rad2Deg; return new[] { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" }[((int)Mathf.Round(a / 45) + 8) % 8]; }

        /// <summary>How far off a GPS weapon of this team may land here, in metres. 0 with four in view, or if the team never had the service.</summary>
        public float NavError(string team, Vector3d at, CelestialBody b, out int view)
        {
            view = 0; if (team == null || !navOpen.Contains(team)) return 0; foreach (var s in sats) if (s.works && s.kind == "Nav" && s.team == team && s.v != null && s.v.mainBody == b && CanSee("Nav", at, s.pos, b)) view++; return view >= NavFull ? 0 : new[] { 60f, 40f, 22f, 9f }[view];
        }
        void Navigation()
        {
            var l = BDATargetManager.FiredMissiles; if (l.Count == 0) { if (handled.Count > 0) handled.Clear(); return; }
            for (int i = 0; i < l.Count; i++)
            {
                var m = l[i] as MissileBase; if (m == null || m.vessel == null || m.TargetingMode != MissileBase.TargetingModes.Gps || !m.HasFired || m.TimeIndex < .3f || !handled.Add(m.GetInstanceID())) continue;
                var b = m.vessel.mainBody; float e = NavError(m.Team?.Name, m.vessel.CoMD, b, out int n); if (e <= 0) continue; var o = UnityEngine.Random.insideUnitCircle * e; double k = 180 / Math.PI / b.Radius; var d = new Vector3d(o.y * k, o.x * k / Math.Max(.05, Math.Cos(m.vessel.latitude * Math.PI / 180)), 0);
                m.targetGPSCoords += d; if (m.gpsSet) m.assignedGPSCoords += (Vector3)d; Debug.Log($"[ELE.Space]: {m.vessel.vesselName}: {n} navigation satellites in view, aim off by {o.magnitude:0} m");
            }
        }

        /// <summary>The next stretch of time in which a satellite sees a place. Follows the real orbit up to two days ahead.</summary>
        public static bool NextPass(Sat s, CelestialBody b, double lat, double lon, out double from, out double until)
        {
            from = until = -1; if (s.v == null || s.v.mainBody != b) return false; double now = Planetarium.GetUniversalTime(); var e = SpaceUtil.Env(b); Vector3d r = s.v.GetWorldPos3D() - b.position, v = s.v.obt_velocity; if (!s.v.loaded) v = s.v.orbit.GetVel(); var at = b.GetWorldSurfacePosition(lat, lon, 0) - b.position; var sun = (Planetarium.fetch.Sun.position - b.position).normalized; double step = Math.Max(10, s.v.orbit.period / 200), end = 2 * b.solarDayLength;
            for (double t = 0; t < end; t += step)
            {
                var x = r; var y = v; e.Kepler(ref x, ref y, t); var g = e.Turn(at, t); var d = x - g; double el = 90 - Vector3d.Angle(d, g), far = d.magnitude; bool ok = s.kind == "Eye" ? el > EyeUp && far < EyeReach && Vector3d.Angle(sun, g) < 86 : s.kind == "Radar" ? el > RadarUp && el < RadarTop && far < RadarReach : el > (s.kind == "Watch" ? WatchUp : s.kind == "Nav" ? NavUp : 2);
                if (ok && from < 0) from = now + t; if (!ok && from >= 0) { until = now + t; return true; }
            }
            if (from >= 0) until = now + end; return from >= 0;
        }

        public delegate bool ToScreen(Vector3d world, out Vector2 p);
        /// <summary>On the map overlay: satellites, and what they have seen.</summary>
        public static void Draw(ToScreen to, CelestialBody body, string team)
        {
            var me = Instance; if (me == null) return; double now = Planetarium.GetUniversalTime();
            foreach (var s in me.sats) if (s.v != null && s.team == team && s.v.mainBody == body && to(s.pos, out var p)) { var c = s.works ? AvionicsDraw.Friendly : AvionicsDraw.Neutral; AvionicsDraw.Line(p + new Vector2(-9, 0), p + new Vector2(-3, 0), 3, c); AvionicsDraw.Line(p + new Vector2(3, 0), p + new Vector2(9, 0), 3, c); AvionicsDraw.Box(p, 3, 1.5f, c); }
            if (team == PlayerTeam) foreach (var q in me.seen.Values) { double age = now - q.ut; if (age > 21600 || !to(body.GetWorldSurfacePosition(q.lat, q.lon, 0), out var p)) continue; var c = AvionicsDraw.Unknown; c.a = Mathf.Lerp(1, .25f, (float)(age / 21600)); AvionicsDraw.Box(p, 4, 1.5f, c); if (C4ISRSettings.OverlayLabels) AvionicsDraw.ColorLabel(new Rect(p.x + 7, p.y - 7, 190, 14), $"{q.name}  {Ago(age)}", AvionicsDraw.LabelSmall, c); }
        }
        public static string Ago(double s) => s < 60 ? $"{s:0} s ago" : s < 3600 ? $"{s / 60:0} min ago" : $"{s / 3600:0.0} h ago";
    }
}
