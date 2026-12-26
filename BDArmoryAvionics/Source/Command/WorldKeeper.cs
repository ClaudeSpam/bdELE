using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BDArmory.Extensions;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>A craft somewhere on the planet that you can take over: where it is and how to build it if it is only a number so far.</summary>
    public class JumpTarget
    {
        public string name = "", path = ""; public double lat, lon, alt, speed; public float course; public bool ship;
        public Action<uint> made;                  // before the world is saved: which craft it became
        public Action<Vessel, Vector3> ready;      // in the new place, the moment its physics start
    }

    /// <summary>An aeroplane of yours that was in the air when you jumped away. KSP deletes such a craft, so it is put aside whole and waits for you.</summary>
    public class HeldCraft { public string name = ""; public uint id; public double lat, lon, alt, ut; public Vector3 way; public float course; public ConfigNode node; }

    /// <summary>
    /// Keeps the world tidy and lets you change craft across the map. Wreckage goes after five minutes of game time, a craft standing about unused after thirty.
    /// Never touched: the craft you fly, craft you marked to keep, flags, everything in space, other planets, and craft that belong to the traffic, the fleets or a base.
    /// </summary>
    [KSPScenario(ScenarioCreationOptions.AddToAllGames, GameScenes.SPACECENTER, GameScenes.FLIGHT, GameScenes.TRACKSTATION)]
    public class WorldKeeper : ScenarioModule
    {
        public static float WreckSeconds => Instance != null ? Instance.wreckMinutes * 60 : 300;
        public static WorldKeeper Instance; public static readonly List<Func<uint, bool>> Owners = new(); public static readonly List<Func<object, JumpTarget>> Makers = new();
        public bool on = true; public float wreckMinutes = 5, craftMinutes = 30; public readonly HashSet<uint> keep = new(); public readonly List<HeldCraft> held = new(); readonly Dictionary<uint, double> since = new(), broken = new(); float next; double warned = -1;
        static CelestialBody Home => FlightGlobals.GetHomeBody(); static readonly CultureInfo C = CultureInfo.InvariantCulture;
        public override void OnAwake() { base.OnAwake(); Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public override void OnSave(ConfigNode n)
        {
            base.OnSave(n); n.AddValue("on", on); n.AddValue("wreckMinutes", wreckMinutes); n.AddValue("craftMinutes", craftMinutes); foreach (var k in keep) n.AddValue("keep", k); foreach (var q in since) n.AddValue("since", q.Key + "," + q.Value.ToString("R", C)); foreach (var q in broken) n.AddValue("broken", q.Key + "," + q.Value.ToString("R", C));
            foreach (var h in held) { var c = n.AddNode("HELD"); c.AddValue("name", h.name); c.AddValue("id", h.id); c.AddValue("lat", h.lat.ToString("R", C)); c.AddValue("lon", h.lon.ToString("R", C)); c.AddValue("alt", h.alt.ToString("R", C)); c.AddValue("ut", h.ut.ToString("R", C)); c.AddValue("way", ConfigNode.WriteVector(h.way)); c.AddValue("course", h.course); c.AddNode("VESSEL", h.node); }
        }
        public override void OnLoad(ConfigNode n)
        {
            base.OnLoad(n); n.TryGetValue("on", ref on); n.TryGetValue("wreckMinutes", ref wreckMinutes); n.TryGetValue("craftMinutes", ref craftMinutes); keep.Clear(); held.Clear(); since.Clear(); broken.Clear(); foreach (var s in n.GetValues("keep")) if (uint.TryParse(s, out uint u)) keep.Add(u); Times(n, "since", since); Times(n, "broken", broken);
            foreach (ConfigNode c in n.GetNodes("HELD")) { var h = new HeldCraft { node = c.GetNode("VESSEL") }; if (h.node == null) continue; c.TryGetValue("name", ref h.name); c.TryGetValue("id", ref h.id); c.TryGetValue("lat", ref h.lat); c.TryGetValue("lon", ref h.lon); c.TryGetValue("alt", ref h.alt); c.TryGetValue("ut", ref h.ut); c.TryGetValue("way", ref h.way); c.TryGetValue("course", ref h.course); held.Add(h); }
        }
        static void Times(ConfigNode n, string key, Dictionary<uint, double> to) { foreach (var s in n.GetValues(key)) { var a = s.Split(','); if (a.Length == 2 && uint.TryParse(a[0], out uint u) && double.TryParse(a[1], NumberStyles.Float, C, out double t)) to[u] = t; } }

        // ---- tidying up
        /// <summary>Somebody else counts this craft: a flight, a fleet, a base. They take it away themselves.</summary>
        public static bool Managed(uint id)
        {
            if (AirTraffic.Instance != null && AirTraffic.Instance.flights.Exists(f => f.vessel == id)) return true; var s = FactionsScenario.Instance; if (s != null && (s.flights.Exists(f => f.vessels.Contains(id)) || s.bases.Exists(b => b.defenses.Exists(d => d.vesselId == id)))) return true;
            foreach (var o in Owners) try { if (o(id)) return true; } catch (Exception e) { Debug.LogWarning("[ELE Keeper] " + e.Message); } return false;
        }
        /// <summary>Marks a craft that was shot down as wreckage although some of it still stands.</summary>
        public static void Wreck(Vessel v) { if (Instance != null && v != null && !Instance.broken.ContainsKey(v.persistentId)) Instance.broken[v.persistentId] = Planetarium.GetUniversalTime(); }
        static bool Scrap(Vessel v) => v.vesselType == VesselType.Debris || v.vesselName != null && v.vesselName.EndsWith(" Debris");
        static bool Free(Vessel v) => v.mainBody == Home && v.vesselType != VesselType.Flag && v.vesselType != VesselType.SpaceObject && v.vesselType != VesselType.DeployedScienceController && v.vesselType != VesselType.DeployedSciencePart && v.altitude < v.mainBody.atmosphereDepth && (v.LandedOrSplashed || v.situation == Vessel.Situations.FLYING || v.situation == Vessel.Situations.PRELAUNCH);
        void Update()
        {
            if (!on || Time.realtimeSinceStartup < next || !HighLogic.LoadedSceneIsFlight || !FlightGlobals.ready || FlightGlobals.ActiveVessel == null) return; next = Time.realtimeSinceStartup + 5; try { Tidy(); } catch (Exception e) { Debug.LogError("[ELE Keeper] " + e); next += 30; }
        }
        public void Tidy()
        {
            double ut = Planetarium.GetUniversalTime(); var me = FlightGlobals.ActiveVessel; var all = FlightGlobals.Vessels.Where(v => v != null && v.state != Vessel.State.DEAD).ToList(); var alive = new HashSet<uint>(all.Select(v => v.persistentId)); foreach (var d in new[] { since, broken }) foreach (var k in d.Keys.Where(k => !alive.Contains(k) || d[k] > ut + 1).ToList()) d.Remove(k); keep.RemoveWhere(k => !alive.Contains(k) && !held.Exists(h => h.id == k));
            var scrap = new List<Vessel>(); var old = new List<Vessel>(); double soon = double.MaxValue;
            foreach (var v in all)
            {
                uint id = v.persistentId; if (v == me || keep.Contains(id) || !Free(v)) { since.Remove(id); if (v == me) broken.Remove(id); continue; }
                if (Scrap(v) && !broken.ContainsKey(id)) broken[id] = ut; if (broken.TryGetValue(id, out double b)) { if (ut - b > wreckMinutes * 60) scrap.Add(v); continue; }
                if (Managed(id) || !v.LandedOrSplashed && v.loaded) { since.Remove(id); continue; }       // still flying: somebody is using it
                if (!since.TryGetValue(id, out double s)) { since[id] = ut; continue; } double left = craftMinutes * 60 - (ut - s); if (left <= 0) old.Add(v); else soon = Math.Min(soon, left);
            }
            if (scrap.Count > 0) { foreach (var v in scrap) Remove(v); Debug.Log($"[ELE Keeper] {scrap.Count} pieces of wreckage cleared"); }
            if (old.Count > 0)
            {
                try { GamePersistence.SaveGame("before world clean-up", HighLogic.SaveFolder, SaveMode.OVERWRITE); } catch (Exception e) { Debug.LogError("[ELE Keeper] no safety save, nothing cleared: " + e.Message); return; }
                string names = string.Join(", ", old.Select(v => v.vesselName).Take(4)); foreach (var v in old) Remove(v); ScreenMessages.PostScreenMessage($"World cleaned: {names}{(old.Count > 4 ? $" and {old.Count - 4} more" : "")}", 8, ScreenMessageStyle.UPPER_CENTER); Debug.Log($"[ELE Keeper] cleared after {craftMinutes} min unused: {string.Join(", ", old.Select(v => v.vesselName))}");
            }
            else if (soon < 120 && ut - warned > 600) { warned = ut; ScreenMessages.PostScreenMessage("Unused craft are cleared in two minutes. To keep one: Live traffic, click it, Keep", 10, ScreenMessageStyle.UPPER_CENTER); }
        }
        /// <summary>Takes a craft out of the world; whoever sits in it goes home.</summary>
        public static void Remove(Vessel v)
        {
            if (v == null || v == FlightGlobals.ActiveVessel) return; var crew = v.GetVesselCrew().ToList(); Materializer.despawning.Add(v.persistentId); v.Die(); foreach (var k in crew) if (k != null) { k.rosterStatus = ProtoCrewMember.RosterStatus.Available; k.seat = null; }
        }

        // ---- to another craft
        static readonly Dictionary<uint, Action<Vessel, Vector3>> waiting = new(); static readonly Dictionary<uint, float> headings = new(); static bool leaving;
        static void Tell(string t) => ScreenMessages.PostScreenMessage(t, 5, ScreenMessageStyle.UPPER_CENTER);
        static Vector3 Dir(Vector3 up, float course) { var north = Vector3.ProjectOnPlane(Home.transform.up, up).normalized; return Quaternion.AngleAxis(course, up) * north; }
        public static bool Can => HighLogic.LoadedSceneIsFlight && FlightGlobals.ready && !leaving && FlightGlobals.ActiveVessel != null && !Materializer.Busy && !BaseDefense.Spawning && (VesselSpawning.SingleVesselSpawning.Instance == null || !VesselSpawning.SingleVesselSpawning.Instance.vesselsSpawning);
        /// <summary>What can be done with a mark on the map: a craft, one put aside, or a flight or fleet that is only a number.</summary>
        public static bool Knows(object o) => o is Vessel || o is HeldCraft || o is TrafficFlight || Makers.Count > 0 && o != null && !(o is AirFlight);
        public static void Go(object o)
        {
            if (!Can) { Tell("A craft is being made just now. Try again in a few seconds"); return; }
            try
            {
                if (o is TrafficFlight f) { if (f.Real && f.v != null) o = f.v; else { o = AirTraffic.Target(f); } } else if (!(o is Vessel) && !(o is HeldCraft) && !(o is JumpTarget)) foreach (var m in Makers) { var t = m(o); if (t != null) { o = t; break; } }
                if (o is Vessel v) { if (v == FlightGlobals.ActiveVessel) { if (MapView.MapIsEnabled) MapView.ExitMapView(); return; } if (v.loaded && !v.packed) { FlightGlobals.ForceSetActiveVessel(v); FlightInputHandler.ResumeVesselCtrlState(v); if (MapView.MapIsEnabled) MapView.ExitMapView(); return; } Leave(v.persistentId, v.latitude, v.longitude, v.altitude, null, null); }
                else if (o is HeldCraft h) Leave(h.id, h.lat, h.lon, h.alt, h, null); else if (o is JumpTarget j) Build(j); else Tell("That one cannot be taken over");
            }
            catch (Exception e) { leaving = false; Debug.LogError("[ELE Keeper] " + e); Tell("Could not switch: " + e.Message); }
        }
        static void Build(JumpTarget j)
        {
            if (!System.IO.File.Exists(j.path)) { Tell($"No craft file for {j.name}"); return; } var v = VesselSpawning.VesselSpawner.SpawnVesselFromCraftFile(j.path, new Vector3d(j.lat, j.lon, Math.Max(j.alt, 1)), 0, 0, 0, out _); if (v == null) { Tell($"{j.name} could not be made"); return; }
            v.vesselName = j.name; v.vesselType = j.ship ? VesselType.Ship : VesselType.Plane; j.made?.Invoke(v.persistentId); if (j.ready != null) waiting[v.persistentId] = j.ready; headings[v.persistentId] = j.course; Leave(v.persistentId, j.lat, j.lon, j.alt, null, j);
        }
        /// <summary>Saves the world as it should be when we arrive and has KSP open it with the other craft in front.</summary>
        static void Leave(uint id, double lat, double lon, double alt, HeldCraft back, JumpTarget j)
        {
            leaving = true; var k = Instance; var there = Home.GetWorldSurfacePosition(lat, lon, alt); double ut = Planetarium.GetUniversalTime(); var drop = new HashSet<uint>();
            foreach (var v in FlightGlobals.Vessels.ToList())
            {
                if (v == null || v.persistentId == id || v.mainBody != Home || v.LandedOrSplashed || v.altitude > Home.atmosphereDepth || Home.GetPressure(v.altitude) < 1 || v.vesselType == VesselType.Flag) continue; if ((v.GetWorldPos3D() - there).magnitude < v.vesselRanges.flying.load * .8) continue;     // near enough to stay real
                uint q = v.persistentId; drop.Add(q); var f = AirTraffic.Instance?.flights.Find(t => t.vessel == q); if (f != null) { AirTraffic.Instance.Unreal(f); continue; } if (Managed(q) || Scrap(v) || !v.loaded) continue; bool crew = v.GetCrewCount() > 0; if (!crew && v.FindPartModuleImplementing<ModuleCommand>() == null) continue; if (!crew && v.FindPartModuleImplementing<Weapons.Missiles.MissileBase>() != null && v.ActiveController().WM == null) continue;
                Vector3 up = v.upAxis, north = Vector3.ProjectOnPlane(Home.transform.up, up).normalized, east = Vector3.Cross(up, north), s = v.srf_velocity; var n = new ConfigNode("VESSEL"); v.BackupVessel().Save(n); k.held.RemoveAll(o => o.id == q); k.held.Add(new HeldCraft { id = q, name = v.vesselName, lat = v.latitude, lon = v.longitude, alt = v.altitude, ut = ut, node = n, way = new Vector3(Vector3.Dot(s, east), Vector3.Dot(s, north), Vector3.Dot(s, up)), course = Mathf.Repeat(Mathf.Atan2(Vector3.Dot(s, east), Vector3.Dot(s, north)) * Mathf.Rad2Deg, 360) });
            }
            if (back != null) k.held.Remove(back); var g = HighLogic.CurrentGame.Updated(); var list = g.flightState.protoVessels; list.RemoveAll(p => drop.Contains(p.persistentId));
            if (back != null) { var p = new ProtoVessel(back.node, g); list.RemoveAll(o => o.persistentId == p.persistentId); foreach (var c in p.GetVesselCrew()) c.rosterStatus = ProtoCrewMember.RosterStatus.Assigned; Place(p, back.lat, back.lon, back.alt, back.way, null); list.Add(p); headings[p.persistentId] = back.course; id = p.persistentId; }
            int at = list.FindIndex(p => p.persistentId == id); if (at < 0) { leaving = false; if (back != null) k.held.Add(back); Tell("KSP does not know that craft any more"); return; }
            if (j != null) { float r = j.course * Mathf.Deg2Rad; Place(list[at], j.lat, j.lon, j.alt, new Vector3(Mathf.Sin(r), Mathf.Cos(r), 0) * (float)j.speed, j.course); if (j.ship) { list[at].situation = Vessel.Situations.SPLASHED; list[at].splashed = true; } }
            GamePersistence.SaveGame(g, "persistent", HighLogic.SaveFolder, SaveMode.OVERWRITE); Debug.Log($"[ELE Keeper] to {list[at].vesselName}, {k.held.Count} put aside, {drop.Count} not taken along"); FlightDriver.StartAndFocusVessel("persistent", at);
        }
        /// <summary>way: east, north, up in m/s over the ground.</summary>
        static void Place(ProtoVessel p, double lat, double lon, double alt, Vector3 way, float? course)
        {
            Vector3d at = Home.GetWorldSurfacePosition(lat, lon, alt); Vector3 up = Home.GetSurfaceNVector(lat, lon), north = Vector3.ProjectOnPlane(Home.transform.up, up).normalized, east = Vector3.Cross(up, north); Vector3d vel = Home.getRFrmVel(at) + (Vector3d)(east * way.x + north * way.y + up * way.z);
            var o = new Orbit(0, 0, 0, 0, 0, 0, 0, Home); o.UpdateFromStateVectors((at - Home.position).xzy, vel.xzy, Home, Planetarium.GetUniversalTime()); p.orbitSnapShot = new OrbitSnapshot(o); p.latitude = lat; p.longitude = lon; p.altitude = alt; p.landed = p.splashed = false; p.landedAt = p.displaylandedAt = ""; p.situation = Vessel.Situations.FLYING; if (course.HasValue) p.rotation = Quaternion.Inverse(Home.bodyTransform.rotation) * Quaternion.LookRotation(-up, Dir(up, course.Value));
        }

        /// <summary>Arrived: hands the craft to whoever ordered it.</summary>
        void Start() { leaving = false; if (HighLogic.LoadedSceneIsFlight) StartCoroutine(Arrive()); else { waiting.Clear(); headings.Clear(); } }
        IEnumerator Arrive()
        {
            if (waiting.Count == 0 && headings.Count == 0) yield break; float t = Time.realtimeSinceStartup; while ((!FlightGlobals.ready || FlightGlobals.ActiveVessel == null || FlightGlobals.ActiveVessel.packed) && Time.realtimeSinceStartup - t < 60) yield return new WaitForFixedUpdate();
            var v = FlightGlobals.ActiveVessel; if (v == null) { waiting.Clear(); headings.Clear(); yield break; } headings.TryGetValue(v.persistentId, out float c); waiting.TryGetValue(v.persistentId, out var go); waiting.Clear(); headings.Clear(); if (go != null) try { go(v, Dir(v.upAxis, c)); } catch (Exception e) { Debug.LogError("[ELE Keeper] " + e); }
            Tell($"You have {v.vesselName}"); Debug.Log($"[ELE Keeper] arrived: {v.vesselName}, {v.altitude:0} m, {v.srfSpeed:0} m/s");
        }
    }
}
