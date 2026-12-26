using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BDArmory.Competition;
using BDArmory.Control;
using BDArmory.Extensions;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>Every airport a pilot can be sent to: the space centre, drawn runways, bases, and all Kerbal Konstructs runways. The ends of a distant runway are only known once its model is loaded, on the way in.</summary>
    public static class Airports
    {
        public class Port { public string name; public double lat, lon; public CelestialBody body; internal KKBridge.Site site; public Vector3d At(double alt) => body.GetWorldSurfacePosition(lat, lon, alt); }
        static readonly Dictionary<string, Runway> learned = new(); static List<Port> list = new(); static float listAt = -99, lookAt;
        static bool IsRunway(KKBridge.Site s) => s.name != null && s.body != null && s.category.IndexOf("runway", StringComparison.OrdinalIgnoreCase) >= 0;

        public static List<Port> All(CelestialBody body)
        {
            if (Time.realtimeSinceStartup - listAt < 15f && list.Count > 0 && list[0].body == body) return list; listAt = Time.realtimeSinceStartup; list = new List<Port>();
            foreach (var r in Runways.All(body, null)) if (!list.Any(p => p.name == r.name)) list.Add(new Port { name = r.name, body = body, lat = (r.latA + r.latB) / 2, lon = (r.lonA + r.lonB) / 2 });
            foreach (var s in KKBridge.Sites()) if (s.body == body && IsRunway(s) && !list.Any(p => p.name == s.name || Apart(p, s.lat, s.lon) < 3000)) list.Add(new Port { name = s.name, body = body, lat = s.lat, lon = s.lon, site = s });
            return list;
        }
        static double Apart(Port p, double lat, double lon) => (p.At(0) - p.body.GetWorldSurfacePosition(lat, lon, 0)).magnitude;
        public static Port Find(CelestialBody b, string name) => All(b).FirstOrDefault(p => p.name == name);
        public static Port Nearest(Vessel v) => All(v.mainBody).OrderBy(p => (p.At(v.altitude) - v.CoMD).sqrMagnitude).FirstOrDefault();
        /// <summary>Runways of loaded Kerbal Konstructs airfields that nobody else has listed.</summary>
        public static IEnumerable<Runway> Learned(CelestialBody body) => learned.Values.Where(r => r.body == body);

        /// <summary>Measures runways within reach of the craft, once each.</summary>
        public static void Look(Vessel v)
        {
            if (Time.time < lookAt) return; lookAt = Time.time + 3f; foreach (var s in KKBridge.Sites())
            {
                if (s.body != v.mainBody || !IsRunway(s) || learned.ContainsKey(s.name) || (s.body.GetWorldSurfacePosition(s.lat, s.lon, s.alt) - v.CoMD).magnitude > 24000) continue;
                if (!KKBridge.RunwayEnds(s, out double a, out double b, out double c, out double d)) continue; var r = new Runway { name = s.name, body = s.body, latA = a, lonA = b, latB = c, lonB = d };
                if (Runways.All(s.body, null).Any(q => ((q.A + q.B) * .5 - (r.A + r.B) * .5).magnitude < 1500)) continue; learned[s.name] = r; Debug.Log($"[ELE Pilot] runway {s.name}: {(r.B - r.A).magnitude:0} m");
            }
        }
        public static bool Known(Port p) => p != null && Runways.All(p.body, null).Any(r => ((r.A + r.B) * .5 - p.At(r.Elevation)).magnitude < 4500);
    }

    public enum MissionKind { Cap, Route, Transport }
    public enum MissionStep { Depart, Going, OnStation, Fighting, Refuelling, Home, Landing, Parked }

    /// <summary>What an aeroplane is out there for. The pilot does everything between the parking place and the parking place.</summary>
    public class FlightPlan
    {
        public MissionKind kind; public MissionStep step; public string from = "", to = "", why = "";
        public double lat, lon; public float altitude = 5000, speed, legHeading, legLength = 12000, engage = 30000, chase = 45000, minutes = 30, wait = 120; public bool repeat, paused, fire = true;
        public readonly List<Vector2d> points = new(); public int index; public float onStation;
        internal float since; internal double cooled;
        static readonly CultureInfo C = CultureInfo.InvariantCulture;
        static readonly string[] Kept = { "from", "to", "lat", "lon", "altitude", "speed", "legHeading", "legLength", "engage", "chase", "minutes", "wait", "repeat", "paused", "fire", "index", "onStation" };
        public ConfigNode Save() { var n = new ConfigNode("MISSION"); n.AddValue("kind", kind.ToString()); n.AddValue("step", step.ToString()); foreach (var k in Kept) n.AddValue(k, Convert.ToString(typeof(FlightPlan).GetField(k).GetValue(this), C)); foreach (var p in points) n.AddValue("point", p.x.ToString("R", C) + "," + p.y.ToString("R", C)); return n; }
        public static FlightPlan Load(ConfigNode n)
        {
            var m = new FlightPlan(); Enum.TryParse(n.GetValue("kind"), out m.kind); Enum.TryParse(n.GetValue("step"), out m.step);
            foreach (var k in Kept) { var f = typeof(FlightPlan).GetField(k); var s = n.GetValue(k); if (s == null) continue; try { f.SetValue(m, Convert.ChangeType(s, f.FieldType, C)); } catch { } }
            foreach (var s in n.GetValues("point")) { var a = s.Split(','); if (a.Length == 2 && double.TryParse(a[0], NumberStyles.Float, C, out double x) && double.TryParse(a[1], NumberStyles.Float, C, out double y)) m.points.Add(new Vector2d(x, y)); } return m;
        }
        public string Title => kind == MissionKind.Cap ? "Combat air patrol" : kind == MissionKind.Route ? "Patrol route" : $"{from} to {to}";
    }

    public partial class SmartPilot
    {
        public FlightPlan mission; float missT, foeT; double stLat, stLon; float stHeading, stLeg; bool stBack;

        protected override void OnSave(ConfigNode node) { base.OnSave(node); if (mission != null) node.AddNode(mission.Save()); }
        protected override void OnLoad(ConfigNode node) { base.OnLoad(node); var n = node.GetNode("MISSION"); if (n != null) mission = FlightPlan.Load(n); }

        /// <summary>An order from the player: the mission waits until it is told to go on.</summary>
        public bool Player(PilotJob j, Vessel with = null) { if (mission != null) mission.paused = true; return Order(j, with); }

        public void Begin(FlightPlan m)
        {
            if (!Flies) { Say("This craft has no wings or no engine"); return; } mission = m; m.paused = false; m.index = 0; m.onStation = 0; m.since = Time.time; if (m.from.Length == 0) m.from = Airports.Nearest(vessel)?.name ?? "KSC"; if (m.kind != MissionKind.Transport || m.to.Length == 0) m.to = m.from; Resume();
        }
        public void Resume()
        {
            var m = mission; if (m == null) return; m.paused = false; m.since = Time.time;
            if (vessel.LandedOrSplashed) { Go(MissionStep.Depart); Order(PilotJob.TakeOff); } else if (m.step == MissionStep.Home || m.step == MissionStep.Landing) { Go(MissionStep.Home); Order(PilotJob.Route); } else { Go(MissionStep.Going); Order(PilotJob.Route); }
        }
        public void EndMission() { mission = null; if (job == PilotJob.Route || job == PilotJob.Station) Order(PilotJob.Cruise); }
        void Go(MissionStep s) { if (mission.step != s) Debug.Log($"[ELE Mission] {vessel.vesselName} {mission.kind}: {mission.step} > {s} {mission.why}"); mission.step = s; mission.since = Time.time; if ((s == MissionStep.Going || s == MissionStep.OnStation) && mission.kind != MissionKind.Transport) foreach (var r in vessel.FindPartModulesImplementing<BDArmory.Radar.ModuleRadar>()) if (!r.radarEnabled && r.canScan) r.EnableRadar(); }

        /// <summary>Wait here: a long oval round this place.</summary>
        public void HoldHere() { if (!Player(PilotJob.Station)) return; stLat = vessel.latitude; stLon = vessel.longitude; stHeading = Heading(); stLeg = a.Agile ? 5000 : 8000; stBack = false; }

        float Cruise() { float v = mission != null && mission.speed > 1 ? mission.speed : a.Agile ? 230f : 190f; return Mathf.Max(v, a.Stall(s.rho, s.mass, s.g) * 1.6f); }
        Vector3 To(double lat, double lon) => Vector3.ProjectOnPlane((Vector3)(vessel.mainBody.GetWorldSurfacePosition(lat, lon, vessel.altitude) - vessel.CoMD), vessel.up);
        static float Bearing(Vessel v, Vector3 d) { Vector3 n = Vector3.ProjectOnPlane((Vector3)(v.mainBody.position + v.mainBody.transform.up * (float)v.mainBody.Radius) - v.CoM, v.up); return Mathf.Repeat(Vector3.SignedAngle(n, d, v.up), 360f); }
        /// <summary>Metres still to fly along the ground.</summary>
        static double Over(CelestialBody b, double lat1, double lon1, double lat2, double lon2) => Vector3d.Angle(b.GetSurfaceNVector(lat1, lon1), b.GetSurfaceNVector(lat2, lon2)) * Math.PI / 180 * b.Radius;

        /// <summary>The place this leg leads to.</summary>
        void Leg(out double lat, out double lon, out bool airport)
        {
            var m = mission; airport = m.step == MissionStep.Home || m.step == MissionStep.Landing || m.kind == MissionKind.Transport; lat = m.lat; lon = m.lon; if (airport) { var p = Airports.Find(vessel.mainBody, m.to) ?? Airports.Nearest(vessel); if (p != null) { lat = p.lat; lon = p.lon; } } else if (m.kind == MissionKind.Route && m.points.Count > 0) { var q = m.points[Mathf.Clamp(m.index, 0, m.points.Count - 1)]; lat = q.x; lon = q.y; }
        }

        /// <summary>Flying from place to place.</summary>
        void FlyRoute()
        {
            var m = mission; if (m == null) { Track(); return; } Leg(out double lat, out double lon, out bool port); double left = Over(vessel.mainBody, vessel.latitude, vessel.longitude, lat, lon); heading = Bearing(vessel, To(lat, lon)); speed = Cruise(); altitude = m.altitude;
            if (port) { float ground = Mathf.Max(0, (float)vessel.mainBody.TerrainAltitude(lat, lon)); altitude = Mathf.Min(altitude, ground + 1500f + Mathf.Max(0, (float)left - 22000f) * .07f); if (left < 30000) speed = Mathf.Min(speed, a.Stall(s.rho, s.mass, s.g) * 2.1f); }
            Track(); status = $"{(port ? $"To {(m.kind == MissionKind.Transport || m.step == MissionStep.Home ? m.to : "")}" : m.kind == MissionKind.Cap ? "To the patrol area" : $"To point {m.index + 1} of {m.points.Count}")}, {left / 1000:F0} km, {altitude:F0} m";
        }
        /// <summary>Up and down a long oval.</summary>
        void FlyStation()
        {
            Vector3 mid = To(stLat, stLon), way = Course(stHeading), end = mid + way * (stBack ? -stLeg : stLeg); float R = Mathf.Max(1500f, s.V * s.V / 5f); if (Vector3.Dot(end, stBack ? -way : way) < R * .5f && mid.magnitude < stLeg * 1.6f + R) stBack = !stBack; end = mid + way * (stBack ? -stLeg : stLeg);
            heading = Bearing(vessel, end); if (mission != null) { altitude = mission.altitude; speed = Cruise(); } else speed = Mathf.Max(a.Agile ? 180f : 140f, a.Stall(s.rho, s.mass, s.g) * 1.7f); Track();
            status = mission != null ? $"On patrol, {mission.onStation / 60:F0} of {mission.minutes:F0} min" : $"Waiting here at {altitude:F0} m";
        }

        void Update()
        {
            if (vessel == null || !vessel.loaded || vessel.packed || !HighLogic.LoadedSceneIsFlight || Time.time < missT) return; missT = Time.time + .5f; if (vessel.isActiveVessel || mission != null) Airports.Look(vessel); if (mission == null || mission.paused || off) return;
            try { MissionTick(.5f); } catch (Exception e) { Debug.LogError($"[ELE Mission] {vessel.vesselName}: {e}"); mission.paused = true; }
        }

        void MissionTick(float dt)
        {
            if (!Flies) { mission.paused = true; mission.why = "cannot fly any more"; return; } var m = mission; var ai = AI; var wm = vessel.ActiveController().WM; bool down = vessel.LandedOrSplashed; float t = Time.time - m.since; if (!down) { fuelT -= dt; if (fuelT <= 0) { fuelT = 3; fuel = Fuel(); } }
            bool low = fuel < PilotSettings.Bingo && fuel > 0; void Fly(PilotJob j) { if (job != j) Order(j); }
            void Station() { Go(MissionStep.OnStation); stLat = m.lat; stLon = m.lon; stHeading = m.legHeading; stLeg = m.legLength * .5f; Fly(PilotJob.Station); }
            void Back(string why) { m.why = why; if (m.kind != MissionKind.Transport) m.to = m.from; Go(MissionStep.Home); Order(PilotJob.Route); if (why != "") Say($"{vessel.vesselName}: {why}, going home"); }
            switch (m.step)
            {
                case MissionStep.Depart:
                    if (!down && (job == PilotJob.None || job == PilotJob.Cruise) && vessel.radarAltitude > 90) { Go(MissionStep.Going); Order(PilotJob.Route); } else if (down && job == PilotJob.None && t > 8) { m.since = Time.time; Order(PilotJob.TakeOff); } break;
                case MissionStep.Going:
                    {
                        Fly(PilotJob.Route); if (low && m.kind != MissionKind.Transport) { Fuel0(); break; } Leg(out double la, out double lo, out _); double left = Over(vessel.mainBody, vessel.latitude, vessel.longitude, la, lo);
                        if (m.kind == MissionKind.Cap) { if (left < m.legLength * .5f + 4000) Station(); else Hunt(); }
                        else if (m.kind == MissionKind.Route) { if (left < Mathf.Max(1500, s.V * 8)) { m.index++; if (m.index >= m.points.Count) { if (m.repeat) m.index = 0; else { m.index = 0; Back(""); } } } else Hunt(); }
                        else if (left < 20000) { m.why = ""; Go(MissionStep.Home); } break;
                    }
                case MissionStep.OnStation: m.onStation += dt; Fly(PilotJob.Station); if (low) { Fuel0(); break; } if (wm != null && m.fire && !wm.Ready()) { Back("out of weapons"); break; } if (m.onStation > m.minutes * 60) { Back("patrol finished"); break; } Hunt(); break;
                case MissionStep.Fighting:
                    {
                        if (low) { Quiet(); Fuel0(); break; } bool far = Over(vessel.mainBody, vessel.latitude, vessel.longitude, m.lat, m.lon) > m.chase + m.legLength * .5f && m.kind == MissionKind.Cap; var foe = wm != null ? GroundCrewDuty.Threat(vessel, wm, m.engage * 1.3f) : null; if (foe != null && !far) foeT = Time.time;
                        if (wm == null || ai == null || !wm.Ready() || far || Time.time - foeT > 12f) { if (wm != null && wm.missileIsIncoming) break; Quiet(); m.why = far ? "chased far enough" : ""; Go(MissionStep.Going); Order(PilotJob.Route); m.cooled = Time.time + (far ? 40 : 4); } break;
                    }
                case MissionStep.Refuelling: if (job != PilotJob.Refuel) { fuel = Fuel(); if (fuel < PilotSettings.Bingo * 1.5f) Back("could not take fuel"); else { Go(MissionStep.Going); Order(PilotJob.Route); } } break;
                case MissionStep.Home:
                    {
                        Fly(PilotJob.Route); var p = Airports.Find(vessel.mainBody, m.to) ?? Airports.Nearest(vessel); if (p == null) break; double left = Over(vessel.mainBody, vessel.latitude, vessel.longitude, p.lat, p.lon);
                        if (left < 20000 && Airports.Known(p)) { if (Order(PilotJob.Land)) Go(MissionStep.Landing); } else if (left < 6000) { m.why = "looking for the runway"; stLat = p.lat; stLon = p.lon; stHeading = 90; stLeg = 5000; } break;
                    }
                case MissionStep.Landing: if (down && job == PilotJob.None && vessel.srfSpeed < 1) { Go(MissionStep.Parked); m.onStation = 0; if (m.kind == MissionKind.Transport && m.repeat) (m.from, m.to) = (m.to, m.from); if (!m.repeat) { Say($"{vessel.vesselName}: mission complete"); mission = null; } } else if (!down && job != PilotJob.Land && t > 5) { Go(MissionStep.Home); } break;
                case MissionStep.Parked:
                    {
                        if (t < m.wait || Turnaround.Working(vessel)) break; float have = Fuel(); bool dry = have > 0 && have < PilotSettings.Bingo * 1.5f, bare = wm != null && m.fire && m.kind != MissionKind.Transport && !wm.Ready(); m.why = dry ? "waiting for fuel" : bare ? "waiting for weapons" : "";
                        if (!dry && !bare) { m.index = 0; Resume(); } else if (t > 900) { m.paused = true; Say($"{vessel.vesselName}: {m.why}, patrols stop until you press resume"); } break;
                    }
            }
            void Fuel0() { var tk = PilotSettings.AutoRefuel && CanTakeFuel ? Tankers(vessel).FirstOrDefault() : null; if (tk != null && (tk.CoMD - vessel.CoMD).magnitude < 60000 && Order(PilotJob.Refuel, tk)) Go(MissionStep.Refuelling); else Back("low on fuel"); }
            void Quiet() { if (wm != null && wm.guardMode) wm.ToggleGuardMode(); }
            void Hunt()
            {
                if (m.kind == MissionKind.Transport || !m.fire || wm == null || ai == null || Time.time < m.cooled || !wm.Ready()) return; var foe = GroundCrewDuty.Threat(vessel, wm, m.engage); if (foe == null) return;
                if (m.kind == MissionKind.Cap && Over(vessel.mainBody, foe.latitude, foe.longitude, m.lat, m.lon) > m.chase + m.legLength * .5f) return; foeT = Time.time; m.why = foe.vesselName; Go(MissionStep.Fighting); Order(PilotJob.None); if (!ai.pilotEnabled) ai.ActivatePilot(); ai.ReleaseCommand(false); if (!wm.guardMode) wm.ToggleGuardMode(); Say($"{vessel.vesselName}: engaging {foe.vesselName}");
            }
        }
    }
}
