using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using UnityEngine;
using BDArmory.Avionics;
using ELEFleet.Core;

namespace ELEFleet
{
    /// <summary>Keeps the sea world with the save, makes the chart, and lets time pass in every scene.</summary>
    [KSPScenario(ScenarioCreationOptions.AddToAllGames, GameScenes.SPACECENTER, GameScenes.FLIGHT, GameScenes.TRACKSTATION, GameScenes.EDITOR)]
    public class FleetScenario : ScenarioModule
    {
        public static FleetScenario Instance; public static World W => Instance?.world; public static CelestialBody Home => FlightGlobals.GetHomeBody();
        public World world = new World(); readonly List<Port> civil = new List<Port>(); float next, nextPorts;
        public static double Cost;                      // milliseconds of main thread in a second, smoothed
        static double spent; static float costAt; static readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();
        public static void Begin() => watch.Restart(); public static void End() { spent += watch.Elapsed.TotalMilliseconds; if (Time.realtimeSinceStartup - costAt < 5) return; Cost = spent / Math.Max(1, Time.realtimeSinceStartup - costAt); spent = 0; costAt = Time.realtimeSinceStartup; }

        // the chart is the same for every save, so it outlives them
        static SeaGrid chart; static SeaGrid.Maker maker; static bool looked, preparing; static volatile bool prepared; static string ChartFile => KSPUtil.ApplicationRootPath + "GameData/ELEFleet/PluginData/chart_" + Home.bodyName + ".bin";
        public static string ChartState => chart != null ? prepared ? "ready" : "being read" : maker != null ? $"being drawn from the terrain, {maker.Progress * 100:0} %" : "waiting for the terrain";

        public override void OnAwake() { Instance = this; } void OnDestroy() { if (Instance == this) Instance = null; }

        public static void Pack(Bag b, ConfigNode n) { foreach (var v in b.vals) n.AddValue(v.Key, v.Value); foreach (var k in b.kids) Pack(k, n.AddNode(k.name)); }
        public static Bag Unpack(ConfigNode n) { var b = new Bag(n.name); foreach (ConfigNode.Value v in n.values) b.Set(v.name, v.value); foreach (ConfigNode k in n.nodes) b.kids.Add(Unpack(k)); return b; }

        public override void OnSave(ConfigNode node)
        {
            try { FleetFlight.Store(); var b = new Bag("WORLD"); world.Save(b); foreach (var p in civil) { var k = b.Kid("PORT"); k.Set("name", p.name); k.Set("pos", p.pos); } Pack(b, node.AddNode("WORLD")); } catch (Exception e) { Debug.LogError("[ELEFleet] save: " + e); }
        }
        public override void OnLoad(ConfigNode node)
        {
            world = new World(); civil.Clear(); Catalog.Fill(world);
            try { var n = node.GetNode("WORLD"); if (n != null) { var b = Unpack(n); world.Load(b); foreach (var k in b.Kids("PORT")) civil.Add(new Port { name = k.S("name"), pos = Bag.G(k.S("pos")), civil = true }); } } catch (Exception e) { Debug.LogError("[ELEFleet] load: " + e); }
        }
        void Start()
        {
            if (world.classes.Count == 0) Catalog.Fill(world); world.Shell = Shell; world.Say = s => { Debug.Log("[ELEFleet] " + s); if (world.set.on && HighLogic.LoadedScene != GameScenes.EDITOR && s.IndexOf("in port", StringComparison.Ordinal) < 0) ScreenMessages.PostScreenMessage(s, 5f, ScreenMessageStyle.UPPER_LEFT); };
            if (!HighLogic.LoadedSceneIsFlight) StartCoroutine(Clean());
        }

        /// <summary>Real ships left in the save by a flight turn back into numbers; crew go back to the roster.</summary>
        System.Collections.IEnumerator Clean()
        {
            yield return new WaitForSeconds(1.5f); foreach (var g in world.groups) { g.live = false; foreach (var s in g.ships) if (s.vessel != 0 && !s.own) { Remove(s.vessel); s.vessel = 0; } }
        }
        public static void Remove(uint id)
        {
            var v = FlightGlobals.Vessels.FirstOrDefault(q => q != null && q.persistentId == id); if (v == null) return; try { ShipConstruction.RecoverVesselFromFlight(v.protoVessel, HighLogic.CurrentGame.flightState, true); } catch (Exception e) { Debug.LogWarning("[ELEFleet] removing " + v.vesselName + ": " + e.Message); if (v != null) v.Die(); }
        }

        static void Shell(Group g, Port p, double dose) { var b = FactionsScenario.BaseAt(p.name) ?? FactionsScenario.BaseAt(p.name == "KSC" ? "Runway" : p.name); if (b == null) return; b.health = Mathf.Max(0, b.health - (float)dose * .15f); BaseLogistics.UpdateStatus(b); }

        void Update()
        {
            if (HighLogic.CurrentGame == null || Home == null) return; Begin();
            try { Chart(); if (Time.realtimeSinceStartup >= next) { next = Time.realtimeSinceStartup + 2f; if (prepared) { world.grid = chart; Ports(); world.Tick(Planetarium.GetUniversalTime()); } } } catch (Exception e) { next = Time.realtimeSinceStartup + 30; Debug.LogError("[ELEFleet] " + e); }
            End();
        }

        void Chart()
        {
            if (chart != null || !world.set.on) return; var b = Home; if (HighLogic.LoadedSceneIsFlight ? !FlightGlobals.ready || FlightGlobals.currentMainBody != b : HighLogic.LoadedScene != GameScenes.SPACECENTER) return; if (!b.ocean || b.pqsController == null) return; Nav.R = b.Radius;
            Func<double, double, double> h = (la, lo) => b.TerrainAltitude(la, lo, true); if (!looked) { looked = true; chart = SeaGrid.Load(ChartFile, SeaGrid.Mark(h)); if (chart != null) { Prepare(); return; } maker = new SeaGrid.Maker(h); Debug.Log("[ELEFleet] drawing the sea chart"); }
            if (maker == null || !maker.Work(3)) return; chart = maker.grid; maker = null; chart.mark = SeaGrid.Mark(h); int land = chart.alt.Count(a => a > 0); Debug.Log($"[ELEFleet] chart ready, {100.0 * land / chart.alt.Length:0} % land"); try { chart.Save(ChartFile); } catch (Exception e) { Debug.LogWarning("[ELEFleet] chart not stored: " + e.Message); } Prepare();
        }
        /// <summary>The slow look over the whole sea happens on another thread.</summary>
        static void Prepare() { if (preparing) return; preparing = true; var c = chart; ThreadPool.QueueUserWorkItem(_ => { try { c.Route(new Geo(0, 0), new Geo(0, 90), 25); c.Main(60); } finally { prepared = true; } }); }

        static readonly string[] Names = { "Port Barrow", "Saltmarsh Haven", "Kerbourg", "Whitecliff", "Jool Harbour", "Port Eve", "Sandspit", "Greyhaven", "Dunmouth", "Laythe Landing", "Ironquay", "Baikerport", "Farshore", "Tern Bay" };
        void Ports()
        {
            if (Time.realtimeSinceStartup < nextPorts) return; nextPorts = Time.realtimeSinceStartup + 20f; var f = FactionsScenario.Instance; world.teams.Clear(); if (f != null) foreach (var q in f.factions) { world.teams[q.name] = q.team; if (q.IsPlayer) world.player = q.name; }
            var now = new List<Port>(); foreach (var b in WarBase.Sites())
            {
                if (b.status == BaseStatus.Destroyed) continue; string n = b.site == "Runway" ? "KSC" : b.site; var pos = new Geo(b.lat, b.lon); if (now.Any(q => q.name == n)) continue; var old = world.PortBy(n); if (old == null || Nav.Dist(old.pos, pos) > 500) old = new Port { name = n, pos = pos }; old.faction = b.faction; if (old.Reached(world.grid)) now.Add(old);
            }
            if (civil.Count == 0) { int i = 0; foreach (var g in world.grid.Coasts(10, 25, now.Select(q => q.Sea(world.grid, 25)).ToList())) civil.Add(new Port { name = Names[i++ % Names.Length], pos = g, civil = true }); }
            now.AddRange(civil); world.ports.Clear(); world.ports.AddRange(now);
        }
    }

    /// <summary>The ELE_NAVAL_SHIP nodes of all mods and the craft files that go with them.</summary>
    public static class Catalog
    {
        public static readonly HashSet<string> Bad = new HashSet<string>();     // would not spawn in this session
        public static void Fill(World w)
        {
            w.classes.Clear(); if (GameDatabase.Instance == null) return;
            foreach (var u in GameDatabase.Instance.GetConfigs("ELE_NAVAL_SHIP").OrderBy(q => q.url.StartsWith("ELEFleet") ? 0 : 1)) { var c = ShipClass.Read(FleetScenario.Unpack(u.config)); if (c == null) continue; c.path = Find(c.craft); if (c.path == "") continue; w.classes[c.craft] = c; }      // a ship mod's own node wins over ours
            Debug.Log($"[ELEFleet] ships: {string.Join(", ", w.classes.Values.Select(c => $"{c.name} ({c.role})").ToArray())}");
        }
        static string Find(string craft)
        {
            var roots = new List<string> { KSPUtil.ApplicationRootPath + "Ships" }; if (!string.IsNullOrEmpty(HighLogic.SaveFolder)) roots.Insert(0, KSPUtil.ApplicationRootPath + "saves/" + HighLogic.SaveFolder + "/Ships");
            foreach (var r in roots) foreach (var d in new[] { "SPH", "VAB" }) { string p = Path.GetFullPath($"{r}/{d}/{craft}.craft"); if (File.Exists(p)) return p; } return "";
        }
    }
}
