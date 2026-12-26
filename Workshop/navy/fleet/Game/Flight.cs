using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BDArmory.Avionics;
using BDArmory.Competition;
using BDArmory.Control;
using BDArmory.Extensions;
using BDArmory.Targeting;
using BDArmory.VesselSpawning;
using ELEFleet.Core;

namespace ELEFleet
{
    /// <summary>One ship that is a real craft now.</summary>
    public class Hand
    {
        public Ship s; public Group g; public Vessel v; public BDModuleSurfaceAI ai; public MissileFire wm; public ModuleELEShipDrive drive; public int parts0, guns0; public double hp0, ammo0; public bool moored, home; public Berth berth; public float askAt; public readonly List<Geo> exit = new List<Geo>();
        public float heading = -1, speed = -1, sentAt; public Geo sent; public double error; public int seenParts; public Fire.Shot? shot; public double release; public bool holding;
        public bool air0 = true, srf0 = true, slw0 = true, guard0; public float cruise0, max0, salvo0;
        public Geo Pos => new Geo(v.latitude, v.longitude); public double Length => s.c?.length ?? Math.Max(v.vesselSize.x, Math.Max(v.vesselSize.y, v.vesselSize.z)); public double Draught => s.c?.draught ?? 4;
        /// <summary>The player has the ship: his C2 order counts, or he steers by hand.</summary>
        public bool Taken => C2Tasking.OrderFor(v) != null || v == FlightGlobals.ActiveVessel && (ai == null || !ai.pilotEnabled);
    }

    /// <summary>
    /// Flight scene: makes real ships of the groups near the player and numbers of them again, keeps them in formation through BDArmory's surface AI and shares out the targets through its weapon manager.
    /// Works once a second and only for ships that are real.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class FleetFlight : MonoBehaviour
    {
        static FleetFlight me; public static readonly Dictionary<uint, Hand> hands = new Dictionary<uint, Hand>(); static HashSet<uint> before; public static bool Spawning => before != null; public static string Doing = "";
        /// <summary>True for a craft that was not there before the ship now being made.</summary>
        public static bool Foreign(Vessel v) => before != null && v != null && v != FlightGlobals.ActiveVessel && !before.Contains(v.persistentId);
        static World W => FleetScenario.W; static CelestialBody Body => FleetScenario.Home; readonly List<uint> wrecks = new List<uint>(); readonly Dictionary<string, List<Berth>> berths = new Dictionary<string, List<Berth>>(); readonly Dictionary<int, float> later = new Dictionary<int, float>(); float berthsAt, nextLook, nextSteer, nextFight, readyAt; bool adopted; static readonly List<Formation.Other> near = new List<Formation.Other>();

        internal static FleetFlight It => me;
        void Awake() { FleetJump.Hook(); me = this; hands.Clear(); before = null; KeepStation.On.Clear(); }
        void OnDestroy() { if (me == this) { if (Spawning && SingleVesselSpawning.Instance != null) SingleVesselSpawning.Instance.vesselsSpawning = false; Store(); foreach (var h in hands.Values) if (h.g != null) h.g.live = false; me = null; hands.Clear(); before = null; KeepStation.On.Clear(); } }

        void Update()
        {
            if (W == null || !FlightGlobals.ready || W.grid == null || HighLogic.LoadedScene != GameScenes.FLIGHT) return; if (readyAt == 0) readyAt = Time.time + 4; if (Time.time < readyAt) return; if (Time.time < nextLook && Time.time < nextSteer && Time.time < nextFight) return;
            FleetScenario.Begin(); try
            {
                if (!adopted) Adopt(); if (Time.time >= nextSteer) { nextSteer = Time.time + 1; Watch(); if (hands.Count > 0) foreach (var g in W.groups) if (g.live) Steer(g); }
                if (Time.time >= nextFight) { nextFight = Time.time + 3; if (hands.Count > 0) Fight(); } if (Time.time >= nextLook) { nextLook = Time.time + 2; Look(); }
            }
            catch (Exception e) { nextSteer = nextFight = nextLook = Time.time + 10; Debug.LogError("[ELEFleet] " + e); }
            FleetScenario.End();
        }

        // ---- from the save ----
        void Adopt()
        {
            adopted = true; foreach (var g in W.groups.ToList()) { g.live = false; foreach (var s in g.ships.ToList()) { if (s.vessel == 0) continue; var v = FlightGlobals.Vessels.FirstOrDefault(q => q != null && q.persistentId == s.vessel); if (s.own) { if (v == null) g.ships.Remove(s); continue; } if (v != null && v.loaded && v.parts.Count > 0) { Take(g, s, v); hands[v.persistentId].moored = s.berth != ""; } else { if (v != null) FleetScenario.Remove(s.vessel); s.vessel = 0; } } }
        }

        /// <summary>Writes the state of the real ships back into the numbers; called before every save.</summary>
        public static void Store()
        {
            if (W == null) return; foreach (var h in hands.Values) { if (h.v == null || h.v.state == Vessel.State.DEAD) continue; Count(h); }
            foreach (var g in W.groups) if (g.live) { var l = Lead(g); if (l != null && l.v != null) g.pos = l.Pos; }
        }
        static void Count(Hand h) { if (h.parts0 > 0 && h.v.loaded) h.s.hp = h.hp0 * Math.Min(1, h.v.parts.Count / (double)h.parts0); if (h.wm != null && h.guns0 > 0) h.s.ammo = h.ammo0 * Math.Min(1, h.wm.CountWeapons() / (double)h.guns0); }
        static Hand Of(Ship s) => s.vessel != 0 && hands.TryGetValue(s.vessel, out var h) ? h : null;
        public static Hand Lead(Group g) { foreach (var s in g.ships) { var h = Of(s); if (h != null && !h.moored) return h; } foreach (var s in g.ships) { var h = Of(s); if (h != null) return h; } return null; }

        // ---- who is near ----
        static double Range(out double away)
        {
            var v = FlightGlobals.ActiveVessel; var r = v.vesselRanges.GetSituationRanges(Vessel.Situations.SPLASHED); double a = Math.Min(W.set.showKm * 1000, r.load * .9); away = Math.Min(a * 1.25, Math.Max(a * 1.03, r.unload * .95)); return a;
        }
        void Look()
        {
            var me = FlightGlobals.ActiveVessel; if (me == null) return; bool here = me.mainBody == Body && AICommander.InTheatre(me); double range = Range(out double away); var at = new Geo(me.latitude, me.longitude); double ut = Planetarium.GetUniversalTime();
            // craft of the player: real whenever KSP has them loaded
            foreach (var g in W.groups) foreach (var s in g.ships) if (s.own && Of(s) == null && s.vessel != 0) { var v = FlightGlobals.VesselsLoaded.FirstOrDefault(q => q != null && q.persistentId == s.vessel); if (v != null && !v.packed && v.LandedOrSplashed) Take(g, s, v); }
            foreach (var h in hands.Values.ToList()) if (!h.s.own && h.v != me && !Spawning) { double d = here ? (h.v.CoMD - me.CoMD).magnitude : 1e9; bool left = h.g.InPort != h.moored && !h.moored && d > 3000; if (d > away && ut > h.g.alert - 1700 || left || !W.set.on || TimeWarp.CurrentRate >= 50 && !h.moored) Number(h); }
            for (int i = wrecks.Count - 1; i >= 0; i--) { var v = FlightGlobals.Vessels.FirstOrDefault(q => q != null && q.persistentId == wrecks[i]); if (v == null || (v.CoMD - me.CoMD).magnitude > away) { if (v != null && v != me) SpawnUtils.RemoveVessel(v); wrecks.RemoveAt(i); } }
            if (!here || !W.set.on || Spawning || Materializer.Busy || BaseDefense.Spawning || TimeWarp.CurrentRate > 1.01f || SingleVesselSpawning.Instance == null || SingleVesselSpawning.Instance.vesselsSpawning) return; int real = hands.Values.Count(h => !h.s.own); if (real >= W.set.maxReal) return;
            foreach (var g in W.groups.Select(g => (g, d: Nav.Dist(W.Where(g, ut), at))).Where(q => q.d < range + 5000 || q.g.InPort && q.d < 60000).OrderBy(q => q.d))
                foreach (var s in g.g.ships)
                {
                    if (s.own || s.vessel != 0 || s.c == null || Catalog.Bad.Contains(s.cls) || later.TryGetValue(s.id, out float t) && Time.time < t) continue;
                    if (g.g.InPort) { if (!W.set.inPort) continue; var b = Berth(g.g, s, at); if (b == null || Nav.Dist(new Geo(b.lat, b.lon), at) > Math.Min(range, 7000)) { later[s.id] = Time.time + 10; continue; } s.berth = b.name; StartCoroutine(Make(g.g, s, new Geo(b.lat, b.lon), b.heading, 0, true)); return; }
                    var lead = Lead(g.g); var hulls = g.g.Hulls; var slots = Formation.Slots(g.g.shape, hulls, g.g.gap); var place = Nav.Slot(lead?.Pos ?? g.g.pos, lead != null ? Head(lead.v) : g.g.course, slots[g.g.ships.IndexOf(s)]); if (Nav.Dist(place, at) > range) { later[s.id] = Time.time + 6; continue; }
                    double course = lead != null ? Head(lead.v) : g.g.course; if (!Room(ref place, course, s.c, range)) { later[s.id] = Time.time + 20; continue; } StartCoroutine(Make(g.g, s, place, course, lead != null ? lead.v.srfSpeed : g.g.Speed, false)); return;
                }
        }

        List<Berth> BerthsOf(string port) { if (berths.TryGetValue(port, out var l) && Time.time < berthsAt) return l; if (Time.time >= berthsAt) { berths.Clear(); berthsAt = Time.time + 30; } try { l = Harbour.Berths(port) ?? new List<Berth>(); } catch (Exception e) { Debug.LogWarning("[ELEFleet] berths of " + port + ": " + e.Message); l = new List<Berth>(); } return berths[port] = l; }
        /// <summary>A free berth of the right kind, long and deep enough; null leaves the ship in the roads as a number.</summary>
        Berth Berth(Group g, Ship s, Geo at)
        {
            var p = W.PortBy(g.at); if (p == null || p.civil || Nav.Dist(p.pos, at) > 25000) return null; var all = BerthsOf(p.name); if (all.Count == 0) return null; string[] kinds; switch (s.c.role) { case Role.Carrier: kinds = new[] { "Carrier" }; break; case Role.Amphib: kinds = new[] { "Carrier", "Warship" }; break; case Role.Tanker: kinds = new[] { "Tanker" }; break; case Role.Destroyer: case Role.Submarine: kinds = new[] { "Warship" }; break; default: kinds = new[] { "Container" }; break; }
            var used = new HashSet<string>(W.groups.Where(q => q.at == g.at).SelectMany(q => q.ships).Where(q => q != s && q.berth != "" && q.vessel != 0).Select(q => q.berth)); if (s.berth != "" && !used.Contains(s.berth)) { var mine = all.FirstOrDefault(b => b.name == s.berth); if (mine != null && Free(mine, s.c)) return mine; }
            return all.Where(b => kinds.Contains(b.kind) && !used.Contains(b.name) && b.length >= s.c.length * .9 && b.depth >= s.c.draught && Free(b, s.c)).OrderBy(b => Array.IndexOf(kinds, b.kind)).ThenBy(b => b.length).FirstOrDefault();
        }
        /// <summary>Nobody lies alongside there. The two sides of one pier are 38 m apart, so only the berth's own strip counts.</summary>
        static bool Free(Berth b, ShipClass c) { var at = new Geo(b.lat, b.lon); foreach (var v in FlightGlobals.VesselsLoaded) { if (v == null || !v.Splashed) continue; double half = (c.length + Mathf.Max(v.vesselSize.x, Mathf.Max(v.vesselSize.y, v.vesselSize.z))) * .5 + 10; if (Nav.InLane(at, b.heading, new Geo(v.latitude, v.longitude), 25, -half, half)) return false; } return true; }
        string PortNear(Geo p) => W.ports.OrderBy(q => Nav.Dist(q.pos, p)).FirstOrDefault()?.name ?? "";
        /// <summary>The sea gate nearest to a berth: ships go out and come in through it.</summary>
        Geo? GateOf(string port, Geo berth) { var l = BerthsOf(port).Where(b => b.kind == "SeaGate").Select(b => new Geo(b.lat, b.lon)).ToList(); int i = Nav.Gate(berth, l); return i < 0 ? (Geo?)null : l[i]; }
        /// <summary>A real ship whose group has arrived sails to the gate of a free berth; there the harbour takes her over and lays her alongside, bow to the sea.</summary>
        void Enter(Group g, Hand h)
        {
            if (h.berth == null) { if (Time.time < h.askAt || !W.set.inPort) return; h.askAt = Time.time + 10; h.exit.Clear(); var b = Berth(g, h.s, h.Pos); if (b == null) return; var gate = GateOf(g.at, new Geo(b.lat, b.lon)); if (!gate.HasValue) return; h.berth = b; h.s.berth = b.name; h.exit.Add(gate.Value); return; }
            if (h.exit.Count > 0) return; if (!Free(h.berth, h.s.c)) { h.berth = null; h.s.berth = ""; return; } var to = h.berth; h.berth = null; h.moored = true; KeepStation.On.Remove(h.v); if (h.ai != null && h.ai.pilotEnabled) h.ai.DeactivatePilot(); StartCoroutine(Settle(h.v, new Geo(to.lat, to.lon), to.heading, 0));
        }
        static bool Clear(Geo p, double room) { Vector3d w = Body.GetWorldSurfacePosition(p.lat, p.lon, 0); foreach (var v in FlightGlobals.VesselsLoaded) if (v != null && (v.CoMD - w).magnitude < room + v.vesselSize.magnitude * .5) return false; return true; }
        static double Depth(Geo p) => -Body.TerrainAltitude(p.lat, p.lon, true);
        /// <summary>Deep water under the whole length, nobody within reach, not in the player's face; looks round the slot if the slot itself is taken.</summary>
        static bool Room(ref Geo p, double course, ShipClass c, double range)
        {
            var me = FlightGlobals.ActiveVessel; double shy = Math.Min(1500, range * .45), need = c.Sub ? 40 : c.draught + 6; for (int i = 0; i < 17; i++)
            {
                var q = i == 0 ? p : Nav.Go(p, course + 180 + (i % 8) * 45, i < 9 ? 500 : 1100); bool deep = true; foreach (var (x, y) in new[] { (0.0, 0.0), (0, 1), (0, -1), (1, 0), (-1, 0), (0, 3) }) if (Depth(Nav.Slot(q, course, new V2(x * 120, y * c.length * .7))) < need) { deep = false; break; }
                if (deep && Clear(q, c.length * .5 + 130) && ((Vector3d)Body.GetWorldSurfacePosition(q.lat, q.lon, 0) - me.CoMD).magnitude > shy) { p = q; return true; }
            }
            return false;
        }
        static void Axes(Vessel v, out Vector3 up, out Vector3 north, out Vector3 east) { up = v.upAxis; north = Vector3.ProjectOnPlane(v.mainBody.transform.up, up).normalized; east = Vector3.Cross(up, north); }
        static float Head(Vessel v) { Axes(v, out _, out var n, out var e); var f = v.ReferenceTransform.up; return (float)Nav.Norm(Mathf.Atan2(Vector3.Dot(f, e), Vector3.Dot(f, n)) * Mathf.Rad2Deg); }
        static V2 Way(Vessel v) { Axes(v, out _, out var n, out var e); Vector3 s = v.srf_velocity; return new V2(Vector3.Dot(s, e), Vector3.Dot(s, n)); }

        // ---- numbers to craft ----
        IEnumerator Make(Group g, Ship s, Geo p, double heading, double speed, bool moor)
        {
            before = new HashSet<uint>(FlightGlobals.Vessels.Where(q => q != null).Select(q => q.persistentId)); Doing = "bringing up " + s.name; var sp = SingleVesselSpawning.Instance; sp.vesselSpawnSuccess = false; sp.spawnFailureReason = SpawnFailureReason.None; sp.vesselsSpawning = true; Vessel v = null; var routine = sp.StartCoroutine(sp.SpawnVessel(s.c.path, p.lat, p.lon, .5, (float)heading, 0f)); float t = Time.time;
            while (Time.time - t < 45 && !sp.vesselSpawnSuccess && sp.spawnFailureReason == SpawnFailureReason.None) { yield return null; if (Time.time - t > 12 && !FlightGlobals.Vessels.Any(q => Foreign(q))) break; }
            sp.vesselsSpawning = false; if (sp.vesselSpawnSuccess) v = Materializer.LatestSpawned(); if (v == null || before.Contains(v.persistentId))
            {
                v = null; if (routine != null) sp.StopCoroutine(routine); foreach (var q in FlightGlobals.Vessels.Where(q => Foreign(q) && q.parts.Count > 1).ToList()) SpawnUtils.RemoveVessel(q);
                Debug.LogWarning($"[ELEFleet] {s.name} ({s.cls}) could not be made: {sp.spawnFailureReason}"); fails.TryGetValue(s.cls, out int n); fails[s.cls] = n + 1; if (n >= 1) Catalog.Bad.Add(s.cls); later[s.id] = Time.time + 60; Doing = ""; yield return new WaitForSeconds(3); before = null; yield break;
            }
            if (W == null || !W.groups.Contains(g) || !g.ships.Contains(s)) { SpawnUtils.RemoveVessel(v); before = null; Doing = ""; yield break; }      // sunk by numbers in the meantime cannot happen to a real group, but orders can change it
            yield return Settle(v, p, heading, speed); if (v == null) { before = null; Doing = ""; yield break; }
            try { Take(g, s, v); var h = hands[v.persistentId]; h.moored = moor; Dress(h); } catch (Exception e) { Debug.LogError("[ELEFleet] " + e); }
            Debug.Log($"[ELEFleet] {s.name} of {g.name} is real, {v.parts.Count} parts, {Time.time - t:0.0} s"); yield return new WaitForSeconds(3); before = null; Doing = ""; nextLook = Time.time + 1;
        }
        readonly Dictionary<string, int> fails = new Dictionary<string, int>();

        /// <summary>Lays her on her waterline on the right heading and gives her way.</summary>
        internal static IEnumerator Settle(Vessel v, Geo p, double heading, double speed)
        {
            var yard = v.FindPartModuleImplementing<ModuleELEShipyard>(); var b = v.mainBody; if (yard != null) yard.done = true; Vector3 ahead = default; if (yard != null) for (int i = 0; i < 12 && v != null; i++)
            {
                Vector3d at = b.GetWorldSurfacePosition(p.lat, p.lon, 0), n = b.GetSurfaceNVector(p.lat, p.lon); Vector3 up = n, north = Vector3.ProjectOnPlane(b.transform.up, up).normalized, east = Vector3.Cross(up, north); ahead = north * (float)Math.Cos(heading * Nav.D2R) + east * (float)Math.Sin(heading * Nav.D2R);
                var part = yard.part; var root0 = v.rootPart.transform; Quaternion root = Quaternion.LookRotation(-up, ahead) * Quaternion.Inverse(Quaternion.Inverse(root0.rotation) * part.transform.rotation); Vector3 mine = Quaternion.Inverse(root0.rotation) * (part.transform.position - root0.position);
                foreach (var q in v.parts) if (q.collisionEnhancer != null) q.collisionEnhancer.framesToSkip = 10; v.IgnoreGForces(120); v.SetRotation(root); v.SetPosition(at + n * (yard.aboveWater + .15) - (Vector3d)(root * mine)); v.SetWorldVelocity(Vector3d.zero); foreach (var q in v.parts) if (q.rb != null) q.rb.angularVelocity = Vector3.zero; v.Landed = false; v.landedAt = ""; v.Splashed = true; yield return new WaitForFixedUpdate();
            }
            if (v == null) yield break; if (ahead == default) { Axes(v, out _, out var no, out var ea); ahead = no * (float)Math.Cos(heading * Nav.D2R) + ea * (float)Math.Sin(heading * Nav.D2R); } v.IgnoreGForces(120); if (speed > .5) foreach (var q in v.parts) if (q.rb != null) q.rb.velocity += ahead * (float)speed;
        }

        internal static void Take(Group g, Ship s, Vessel v)
        {
            var c = v.ActiveController(); var h = new Hand { s = s, g = g, v = v, wm = c?.WM, ai = c?.SurfaceAI ?? v.FindPartModuleImplementing<BDModuleSurfaceAI>(), drive = v.FindPartModuleImplementing<ModuleELEShipDrive>(), parts0 = v.parts.Count, seenParts = v.parts.Count, hp0 = Math.Max(.05, s.hp), ammo0 = s.ammo }; s.vessel = v.persistentId; if (h.wm != null) { h.guns0 = h.wm.CountWeapons(); h.air0 = h.wm.engageAir; h.srf0 = h.wm.engageSrf; h.slw0 = h.wm.engageSLW; h.guard0 = h.wm.guardMode; h.salvo0 = h.wm.maxMissilesOnTarget; } if (h.ai != null) { h.cruise0 = h.ai.CruiseSpeed; h.max0 = h.ai.MaxSpeed; }
            hands[v.persistentId] = h; g.live = true;
        }
        /// <summary>Name, side, paint, lights, crew at the helm, and the damage and spent ammunition she had as a number. Not for craft of the player.</summary>
        internal static void Dress(Hand h)
        {
            var s = h.s; var v = h.v; v.vesselName = $"{s.name} ({s.c.name})"; v.vesselType = VesselType.Ship; var f = FactionsScenario.FactionByName(h.g.faction); if (f != null) { try { Nations.Dress(v, f); } catch (Exception e) { Debug.LogWarning("[ELEFleet] paint: " + e.Message); } if (h.wm != null) h.wm.SetTeam(f.BDTeam); }
            v.ActionGroups.SetGroup(KSPActionGroup.Light, h.g.civil); if (h.drive != null) h.drive.powerMW = Mathf.Max(2, h.drive.powerMW * (float)(.4 + .6 * s.hp));
            if (s.ammo < .97 && !s.c.civil) foreach (var p in v.parts) foreach (var r in p.Resources) if (r.resourceName != "LiquidFuel" && r.resourceName != "Oxidizer" && r.resourceName != "MonoPropellant" && r.resourceName != "ElectricCharge") r.amount *= Math.Max(0, s.ammo);
            if (h.ai == null) Debug.LogWarning($"[ELEFleet] {s.cls} has no surface AI, she can only lie still");
        }

        // ---- craft to numbers ----
        void Number(Hand h)
        {
            Count(h); if (h.g.live && Lead(h.g) == h) h.g.pos = h.Pos; Drop(h, false); if (h.v != null) { if (h.v.loaded) SpawnUtils.RemoveVessel(h.v); else FleetScenario.Remove(h.v.persistentId); } h.s.vessel = 0; later[h.s.id] = Time.time + 15;
        }
        /// <summary>Lets go of a craft; one of the player gets her old settings back.</summary>
        static void Drop(Hand h, bool restore)
        {
            var k = hands.FirstOrDefault(q => q.Value == h).Key; hands.Remove(k); if (h.v != null) KeepStation.On.Remove(h.v); if (h.g.live && Lead(h.g) == null) { h.g.live = false; double ut = Planetarium.GetUniversalTime(); if (h.g.track != null && !h.g.Held) h.g.track.Sync(h.g.track.Project(h.g.pos, h.g.track.S(ut)), ut, h.g.Cruise); }
            if (!restore || h.v == null || !h.v.loaded) return; if (h.drive != null) h.drive.astern = false; if (h.ai != null) { h.ai.CruiseSpeed = h.cruise0; h.ai.MaxSpeed = h.max0; h.ai.ReleaseCommand(); } if (h.wm != null) { Gates(h.wm, h.air0, h.srf0, h.slw0); h.wm.maxMissilesOnTarget = h.salvo0; if (h.wm.guardMode != h.guard0) h.wm.ToggleGuardMode(); }
        }

        // ---- the player's own craft ----
        public static bool Enlist(Vessel v, Group into)
        {
            if (v == null || W == null || !v.LandedOrSplashed || W.groups.Any(g => g.ships.Any(s => s.vessel == v.persistentId))) return false; var wm = v.ActiveController().WM; if (v.FindPartModuleImplementing<BDModuleSurfaceAI>() == null) { ScreenMessages.PostScreenMessage(v.vesselName + " has no BDArmory surface AI and cannot follow orders", 5f); return false; } string file = v.vesselName; W.classes.TryGetValue(file, out var c); if (c == null && v.FindPartModuleImplementing<ModuleELEShipHull>() != null) c = W.classes.Values.Where(q => !q.civil).OrderBy(q => Math.Abs(q.length - Math.Max(v.vesselSize.y, v.vesselSize.z))).FirstOrDefault();
            var ship = new Ship { id = W.nextId++, name = v.vesselName, cls = c?.craft ?? v.vesselName, c = c, own = true, vessel = v.persistentId }; double ut = Planetarium.GetUniversalTime(); if (into == null) { into = W.Add("Task Force " + (W.nextId++ % 90 + 1), W.player, false, new Geo(v.latitude, v.longitude), ship); into.next = into.round = ut; into.roe = Roe.Return; } else { into.ships.Add(ship); into.Sort(); }
            if (v.loaded) Take(into, ship, v); return true;
        }
        public static void Release(Group g, Ship s) { var h = Of(s); if (h != null) Drop(h, true); g.ships.Remove(s); if (g.ships.Count == 0) W.groups.Remove(g); }
        /// <summary>After ships changed their group.</summary>
        public static void Regroup() { foreach (var g in W.groups) { foreach (var s in g.ships) { var h = Of(s); if (h != null) h.g = g; } g.live = Lead(g) != null; } }

        // ---- every second: losses ----
        void Watch()
        {
            double ut = Planetarium.GetUniversalTime(); foreach (var h in hands.Values.ToList())
            {
                bool gone = h.v == null || h.v.state == Vessel.State.DEAD; if (!gone && !h.v.loaded) { if (h.s.own) Drop(h, false); else Number(h); continue; } int parts = gone ? 0 : h.v.parts.Count; bool dead = gone || parts < h.parts0 * .35 || !h.v.isCommandable && parts < h.parts0 || h.s.c != null && !h.s.c.Sub && h.v.altitude < -h.Length * .25;
                if (parts < h.seenParts) { h.seenParts = parts; h.g.alert = ut + 1800; }
                if (dead) { string by = h.wm != null && h.wm.incomingThreatVessel != null ? h.wm.incomingThreatVessel.vesselName : ""; if (!gone && !h.s.own) wrecks.Add(h.v.persistentId); Drop(h, false); W.Lose(h.g, h.s, ut, by); continue; }
                if ((int)(Time.time) % 20 == 0) { Count(h); if (!h.s.own) foreach (var p in h.v.parts) foreach (var r in p.Resources) if ((r.resourceName == "LiquidFuel" || r.resourceName == "ElectricCharge") && r.amount < r.maxAmount * .5) r.amount = r.maxAmount * .9; }      // supply at sea
            }
            foreach (var g in W.groups) if (g.live) { var l = Lead(g); if (l != null) { g.pos = l.Pos; g.course = Head(l.v); if (g.track != null) g.track.Sync(g.track.Project(g.pos, g.track.S(ut)), ut, Math.Max(1, g.Cruise)); } }
        }

        // ---- every second: station keeping ----
        void Steer(Group g)
        {
            var lead = Lead(g); if (lead == null) return; double ut = Planetarium.GetUniversalTime(); var o = lead.Pos; double heading = lead.heading < 0 ? Head(lead.v) : lead.heading, speed = 0; bool threat = ut < g.alert, march = false;
            var q = g.target >= 0 ? W.By(g.target) : null; var ql = q != null && q.live ? Lead(q) : null; double cruise = Math.Max(1, g.Cruise), flank = Math.Max(cruise, g.Flank);
            if (g.civil && threat) { var foe = Foe(lead, 20000); if (g.Guide.hp < .6) speed = 0; else { speed = flank; heading = foe != null ? Nav.Bearing(new Geo(foe.latitude, foe.longitude), o) : g.track != null ? g.track.Course(g.track.S(ut)) : heading; march = true; } }      // run, or stop when it is no use
            else if (g.order == Order.Escort && ql != null) { var slot = Nav.Slot(ql.Pos, Head(ql.v), new V2(-1400, 900)); Formation.Keep(new V2(0, 0), Nav.Local(o, slot), Head(ql.v), ql.v.srfSpeed, flank, out heading, out speed); }
            else if (g.order == Order.Strike && q != null && Nav.Dist(o, q.pos) < 40000) { double d = Nav.Dist(o, q.pos), b = Nav.Bearing(o, q.pos), r = 12000; heading = d > r ? b : d < r * .5 ? b + 130 : b + 80; speed = flank * .9; march = true; }       // close to range, then show the broadside
            else if (g.track != null) { double s = g.track.S(ut); var ahead = g.track.Pos(s + 2500); heading = Nav.Bearing(o, ahead); speed = g.order == Order.Strike ? flank * .9 : cruise; if (g.track.Length - s < 1200) speed *= .6; march = true; if (g.zigzag && threat && !g.civil) heading += Formation.ZigZag(ut); }
            var real = g.ships.Select(Of).Where(h => h != null && !h.moored && h.exit.Count == 0).ToList(); if (march && real.Count > 1) { double late = real.Where(h => h != lead).Max(h => h.error); if (late > g.gap * 2) speed *= .6; }       // wait for the stragglers
            foreach (var h in g.ships.Select(Of).Where(h => h != null).ToList())
            {
                if (h.moored) { if (g.InPort) { if (h.ai != null && h.ai.pilotEnabled && !h.s.own) h.ai.DeactivatePilot(); continue; } h.moored = false; h.exit.Clear(); var gate = GateOf(PortNear(h.Pos), h.Pos); if (gate.HasValue) h.exit.Add(gate.Value); }
                if (g.InPort && !h.s.own && h.s.c != null && h.v != FlightGlobals.ActiveVessel) { Enter(g, h); if (h.moored) continue; } else if (h.berth != null) { h.berth = null; h.exit.Clear(); }
                if (h.Taken || h.ai == null) { KeepStation.On.Remove(h.v); continue; } if (!h.ai.pilotEnabled) { if (h.v == FlightGlobals.ActiveVessel) continue; Helm(h); }
                double hd = heading, sp = speed, top = Math.Max(2, (h.s.c?.flank ?? h.max0) * (.4 + .6 * h.s.hp)); var at = h.Pos;
                if (h.exit.Count > 0) { if (Nav.Dist(at, h.exit[0]) < (h.berth != null ? 200 : 120)) h.exit.RemoveAt(0); else { hd = Nav.Bearing(at, h.exit[0]); sp = 4; } }
                else if (h != lead) { var hulls = g.Hulls; if (g.shape == Shape.Screen || g.shape == Shape.Convoy || g.shape == Shape.Column || g.shape == Shape.Abreast || g.shape == Shape.Wedge) { var slot = SlotOf(g, h, lead, hulls); var e = Nav.Local(o, slot); var me2 = Nav.Local(o, at); h.error = (e - me2).Len; Formation.Keep(me2, e, speed > .5 ? heading : Head(lead.v), Math.Min(speed, lead.v.srfSpeed + 2), top, out hd, out sp); } }
                Safe(h, ref hd, ref sp); Send(h, hd, sp, top); bool close = h.shot.HasValue && h.s.c != null && (h.s.c.Sub || real.Count == 1) && g.order != Order.Move && g.order != Order.Return && !g.civil; if (close) KeepStation.On.Remove(h.v); else KeepStation.On.Add(h.v);       // submarines and lone hunters fight their own way
                if (h.s.c != null && h.s.c.Sub && !h.s.own) { var sub = ModuleELESubControl.Of(h.v); if (sub != null) { double deep = Depth(Nav.Go(at, hd, 400)); sub.order = h.exit.Count > 0 || deep < 45 ? 0 : (float)Math.Min(60, deep - 30); } }
            }
        }
        readonly Dictionary<int, (string key, V2[] slots)> plans = new Dictionary<int, (string, V2[])>();
        /// <summary>Slots are given out once and again only when the group changes, so nobody swaps places without need.</summary>
        Geo SlotOf(Group g, Hand h, Hand lead, Formation.Hull[] hulls)
        {
            string key = g.shape + ":" + g.gap + ":" + lead.s.id + ":" + string.Join(",", g.ships.Select(s => s.id + (Of(s) != null ? "r" : "")).ToArray()); if (!plans.TryGetValue(g.id, out var p) || p.key != key)
            {
                var slots = Formation.Slots(g.shape, hulls, g.gap); int k = g.ships.IndexOf(lead.s); var shift = slots[k]; for (int i = 0; i < slots.Length; i++) slots[i] -= shift; double c = Head(lead.v); V2 f = V2.Head(c), r = V2.Head(c + 90); if (k == 0) Formation.Reform(slots, hulls, g.ships.Select((s, i) => { var q = Of(s); if (q == null) return slots[i]; var e = Nav.Local(lead.Pos, q.Pos); return new V2(V2.Dot(e, r), V2.Dot(e, f)); }).ToList()); plans[g.id] = p = (key, slots);
            }
            return Nav.Slot(lead.Pos, Head(lead.v), p.slots[g.ships.IndexOf(h.s)]);
        }

        /// <summary>Keeps clear of every ship within three kilometres and of shoal water ahead.</summary>
        static void Safe(Hand h, ref double hd, ref double sp)
        {
            near.Clear(); var o = h.Pos; foreach (var v in FlightGlobals.VesselsLoaded) { if (v == null || v == h.v || !v.LandedOrSplashed || v.isEVA || v.parts.Count < 3 || (v.CoM - h.v.CoM).sqrMagnitude > 9e6f || v.Landed && !v.Splashed) continue; float len = Mathf.Max(v.vesselSize.x, Mathf.Max(v.vesselSize.y, v.vesselSize.z)); near.Add(new Formation.Other { pos = Nav.Local(o, new Geo(v.latitude, v.longitude)), vel = Way(v), room = len * .5 + 25, standsOn = len > h.Length }); }
            if (h.exit.Count > 0 && Nav.Dist(o, h.exit[0]) < 1200) { foreach (var v in FlightGlobals.VesselsLoaded) if (v != null && v != h.v && v.Splashed && !v.isEVA && v.parts.Count > 2 && Nav.InLane(o, hd, new Geo(v.latitude, v.longitude), 25, 0, h.Length * .5 + 200)) { sp = 0; break; } return; }      // in the fairway: straight on, or wait
            if (sp > .5) Formation.Avoid(new V2(0, 0), near, h.Length * .5 + 25, ref hd, ref sp); double need = h.Draught + 4; if (sp < .5) return;
            bool Deep(double c) { foreach (double d in new[] { 350.0, 700, 1300 }) if (Depth(Nav.Go(o, c, d + h.Length)) < need) return false; return true; } if (h.exit.Count > 0 || Deep(hd)) return; foreach (double t in new[] { 25.0, -25, 50, -50, 80, -80, 115, -115, 180 }) if (Deep(hd + t)) { hd += t; sp = Math.Min(sp, 7); return; } sp = Math.Min(sp, 2);
        }
        static void Helm(Hand h) { h.ai.SurfaceTypeName = h.s.c != null && h.s.c.Sub ? "Submarine" : "Water"; h.ai.ChooseOptionsUpdated(null, null); h.v.ActiveController().SetActiveAI(h.ai); if (!h.ai.pilotEnabled) h.ai.ActivatePilot(); }
        /// <summary>Course and speed as a point two kilometres ahead for BDArmory's fly-to order; sent again only when it matters.</summary>
        static void Send(Hand h, double hd, double sp, double top)
        {
            hd = Nav.Norm(hd); h.ai.MaxSpeed = (float)top; h.ai.CruiseSpeed = (float)Math.Max(.1, sp); Engines(h); var o = h.Pos; bool stop = sp < .3; if (stop && h.speed < .3f && h.speed >= 0) return;
            if (!stop && h.speed >= .3f && Math.Abs(Nav.Turn(hd, h.heading)) < 3 && Time.time - h.sentAt < 40 && Nav.Dist(o, h.sent) > 1300) return; h.heading = (float)hd; h.speed = (float)sp; h.sentAt = Time.time; h.sent = stop ? o : Nav.Go(o, hd, 2000 + 60 * sp); h.ai.CommandFlyTo(new Vector3((float)h.sent.lat, (float)h.sent.lon, 0));
        }
        /// <summary>BDArmory gives a negative throttle to slow down; a ship's drive wants the engines put astern instead.</summary>
        static void Engines(Hand h) { if (h.drive == null || h.v == null) return; if (!wired.TryGetValue(h.v, out var f)) { var d = h.drive; var v = h.v; f = s => { if (d == null || !hands.TryGetValue(v.persistentId, out var k) || k.ai == null || !k.ai.pilotEnabled) return; bool back = s.mainThrottle < -.05f && v.srfSpeed > .3; d.astern = back; s.mainThrottle = back ? Mathf.Min(1, -s.mainThrottle) : Mathf.Clamp01(s.mainThrottle); }; wired[h.v] = f; } h.v.OnFlyByWire -= f; h.v.OnFlyByWire += f; }       // last in the row
        static readonly Dictionary<Vessel, FlightInputCallback> wired = new Dictionary<Vessel, FlightInputCallback>();

        static Vessel Foe(Hand h, double m) { Vessel b = null; double best = m; foreach (var v in FlightGlobals.VesselsLoaded) { if (v == null || v == h.v) continue; var wm = v.ActiveController()?.WM; if (wm == null || wm.Team == null) continue; var f = FactionsScenario.FactionByName(h.g.faction); if (f != null && !f.BDTeam.IsEnemy(wm.Team)) continue; double d = (v.CoM - h.v.CoM).magnitude; if (d < best) { best = d; b = v; } } return b; }

        // ---- every three seconds: command of the battle ----
        static void Gates(MissileFire wm, bool air, bool srf, bool slw) { if (wm.engageAir != air) wm.ToggleEngageAir(); if (wm.engageSrf != srf) wm.ToggleEngageSrf(); if (wm.engageSLW != slw) wm.ToggleEngageSLW(); }
        readonly Dictionary<BDTeam, Dictionary<int, Fire.Shot>> orders = new Dictionary<BDTeam, Dictionary<int, Fire.Shot>>();
        void Fight()
        {
            double ut = Planetarium.GetUniversalTime(); wired.Keys.Where(v => v == null).ToList().ForEach(v => wired.Remove(v));
            foreach (var h in hands.Values) { if (h.g.civil && h.wm == null) { if (Foe(h, 6000) != null && W.teams.ContainsKey(h.g.faction)) h.g.alert = ut + 300; continue; } if (h.wm != null && (h.wm.underFire || h.wm.underAttack || h.wm.missileIsIncoming)) h.g.alert = ut + 1800; }
            foreach (var team in hands.Values.Where(h => h.wm != null && !h.moored && h.v != null && h.wm.Team != null).GroupBy(h => h.wm.Team))
            {
                var ours = team.ToList(); var origin = ours[0]; Vector3 up = origin.v.upAxis, north = Vector3.ProjectOnPlane(origin.v.mainBody.transform.up, up).normalized, east = Vector3.Cross(up, north); V2 At(Vector3 p) { p -= origin.v.CoM; return new V2(Vector3.Dot(p, east), Vector3.Dot(p, north)); }
                // the picture every ship shares over the data link
                var net = DataLinkNetwork.For(team.Key); var seen = new List<(TargetInfo ti, Vessel v, V2 pos, V2 vel)>(); if (net != null) foreach (var t in net.tracks.Values) { if (!t.hostile || t.isMissile || t.vessel == null || t.targetInfo == null) continue; seen.Add((t.targetInfo, t.vessel, At(t.position), new V2(Vector3.Dot(t.velocity, east), Vector3.Dot(t.velocity, north)))); }
                var aims = new List<Fire.Aim>(); var info = new Dictionary<int, TargetInfo>(); foreach (var t in seen) if (t.v.LandedOrSplashed) { hands.TryGetValue(t.v.persistentId, out var known); int id = (int)(t.v.persistentId & 0x7fffffff); if (info.ContainsKey(id)) continue; info[id] = t.ti; aims.Add(new Fire.Aim { id = id, pos = t.pos, worth = known?.s.c?.strength ?? Mathf.Clamp(t.v.parts.Count / 8f, 1, 12), defence = known?.s.c?.airDefence ?? (t.v.ActiveController()?.WM != null ? 3 : 0) }); }
                var guns = new List<Fire.Gun>(); foreach (var h in ours) if (h.g.Fires(ut) && !h.Taken && h.wm.HasWeaponsAndAmmo()) guns.Add(new Fire.Gun { id = h.s.id, pos = At(h.v.CoM), power = Math.Max(1, h.s.Power), range = Math.Max(h.wm.gunRange, net?.Node(h.v)?.maxMissileRange ?? 15000) });
                orders.TryGetValue(team.Key, out var old); var now = Fire.Share(guns, aims, old); orders[team.Key] = now;
                foreach (var h in ours)
                {
                    if (h.v == FlightGlobals.ActiveVessel && h.Taken) continue; bool free = h.g.Fires(ut); var p = At(h.v.CoM); if (!h.s.own || h.g.roe != Roe.Hold) if (!h.wm.guardMode) h.wm.ToggleGuardMode();
                    if (free && now.TryGetValue(h.s.id, out var shot))
                    {
                        if (!h.shot.HasValue || h.shot.Value.target != shot.target)
                        {
                            // salvoes of several ships are timed to arrive together: the near ones wait for the far ones
                            var aim = aims.First(a => a.id == shot.target); double d = (aim.pos - p).Len, far = guns.Where(g => now.TryGetValue(g.id, out var x) && x.target == shot.target).Max(g => (g.pos - aim.pos).Len); h.release = ut + (d > 8000 ? Math.Min(40, (far - d) / 280) : 0);
                        }
                        h.shot = shot; h.wm.maxMissilesOnTarget = Mathf.Clamp(shot.salvo, 1, 8); h.holding = ut < h.release && !h.wm.missileIsIncoming; if (!h.holding && info.TryGetValue(shot.target, out var ti) && ti != null && h.wm.currentTarget != ti) h.wm.SetOverrideTarget(ti);
                    }
                    else { h.shot = null; h.holding = false; }
                    Gates(h.wm, free, free && !h.holding, free);         // missiles coming in are always shot at, whatever the orders
                }
                // air defence by sector: the ship on whose side they come takes them first; inside 12 km everybody helps himself
                foreach (var g in ours.Where(h => h.g.Fires(ut) && !h.Taken).GroupBy(h => h.g))
                {
                    var l = g.ToList(); var pos = l.Select(h => At(h.v.CoM)).ToList(); var mid = new V2(pos.Average(q => q.x), pos.Average(q => q.y)); var busy = new HashSet<int>();
                    foreach (var t in seen.Where(t => !t.v.LandedOrSplashed && (t.pos - mid).Len > 12000 && (t.pos - mid).Len < 60000 && V2.Dot(t.vel, mid - t.pos) > 0).OrderBy(t => (t.pos - mid).Len)) { int k = Core.Fire.Sector(pos, mid, t.pos); if (k < 0 || !busy.Add(k) || l[k].shot.HasValue && (t.pos - mid).Len > 30000) continue; if (l[k].wm.currentTarget != t.ti) l[k].wm.SetOverrideTarget(t.ti); }
                }
            }
            // a ship that is badly hurt or has nothing left to fire goes home by herself; the rest fight on
            foreach (var h in hands.Values.ToList())
            {
                if (h.home || h.g.civil || h.s.own || h.moored || h.g.order == Core.Order.Return || h.g.InPort) continue; Count(h); bool spent = h.s.hp < .5 || h.wm != null && h.guns0 > 0 && !h.wm.HasWeaponsAndAmmo(); if (!spent) continue; h.home = true; var g = h.g; if (g.ships.Count > 1) { g = W.Split(g, new[] { h.s }, h.s.name, ut); g.auto = true; Regroup(); } W.Note(ut, $"{h.s.name} is {(h.s.hp < .5 ? "badly damaged" : "out of ammunition")} and makes for home"); W.Give(g, Core.Order.Return, ut, auto: true);
            }
        }
    }
}
