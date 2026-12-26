using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BDArmory.Competition;
using BDArmory.Control;
using BDArmory.Extensions;
using BDArmory.Targeting;
using BDArmory.UI;
using BDArmory.Weapons;
using BDArmory.Weapons.Missiles;
using UnityEngine;

namespace BDArmory.Avionics
{
    public enum ShotState { Planned, Away, Hit, Stopped, Failed }

    /// <summary>One weapon, or one bomber's trip, in the plan.</summary>
    public class PlannedShot
    {
        public uint vessel, part; public string from = "", weapon = "", target = "", note = ""; public double lat, lon, alt, launchUT, hitUT; public float flight, tnt; public bool nuclear, sortie, real; public ShotState state;
        [NonSerialized] public Vessel flying; [NonSerialized] public Vector3d last; [NonSerialized] public bool seen;
        public void Save(ConfigNode n) { var c = CultureInfo.InvariantCulture; foreach (var f in typeof(PlannedShot).GetFields().Where(f => !f.IsNotSerialized)) n.AddValue(f.Name, Convert.ToString(f.GetValue(this), c)); }
        public static PlannedShot Load(ConfigNode n)
        {
            var s = new PlannedShot(); var c = CultureInfo.InvariantCulture; foreach (var f in typeof(PlannedShot).GetFields().Where(f => !f.IsNotSerialized)) { var v = n.GetValue(f.Name); if (v == null) continue; try { f.SetValue(s, f.FieldType.IsEnum ? Enum.Parse(f.FieldType, v) : Convert.ChangeType(v, f.FieldType, c)); } catch { } }
            return s;
        }
    }

    /// <summary>Something that can take part: a silo, submarine, ship, launcher or bomber of your side, wherever it is.</summary>
    public class Shooter
    {
        public Vessel v; public string name, kind; public double lat, lon; public bool here, bomber; public readonly List<Arm> arms = new();
        public class Arm { public uint part; public string title; public float speed, tnt; public bool nuclear; }
    }

    /// <summary>
    /// One attack from many places that lands at one moment. Every weapon gets its own launch time, worked out backwards from the moment of impact.
    /// Craft near you fire for real, through BDArmory. Craft far away are only numbers in KSP, so their part is reckoned: the weapon is used up, flies its time, and may be stopped by the base's air defence.
    /// </summary>
    [KSPScenario(ScenarioCreationOptions.AddToAllGames, GameScenes.SPACECENTER, GameScenes.FLIGHT, GameScenes.TRACKSTATION)]
    public class StrikeScenario : ScenarioModule
    {
        public static StrikeScenario Instance; public readonly List<PlannedShot> shots = new(); public readonly List<string> log = new(); public readonly HashSet<uint> spent = new(); public bool running; public double impactUT; float next;
        static double UT => Planetarium.GetUniversalTime();
        public override void OnAwake() { Instance = this; }
        void OnDestroy() { GameEvents.onVesselGoOffRails.Remove(Awake_); if (Instance == this) Instance = null; }
        void Start() => GameEvents.onVesselGoOffRails.Add(Awake_);
        public override void OnSave(ConfigNode n) { n.AddValue("running", running); n.AddValue("impactUT", impactUT.ToString("R", CultureInfo.InvariantCulture)); foreach (var s in shots) s.Save(n.AddNode("SHOT")); foreach (var p in spent) n.AddValue("spent", p); foreach (var l in log.Skip(Math.Max(0, log.Count - 12))) n.AddValue("log", l); }
        public override void OnLoad(ConfigNode n)
        {
            shots.Clear(); spent.Clear(); log.Clear(); bool.TryParse(n.GetValue("running"), out running); double.TryParse(n.GetValue("impactUT"), NumberStyles.Any, CultureInfo.InvariantCulture, out impactUT);
            foreach (var c in n.GetNodes("SHOT")) shots.Add(PlannedShot.Load(c)); foreach (var s in n.GetValues("spent")) if (uint.TryParse(s, out var u)) spent.Add(u); log.AddRange(n.GetValues("log"));
        }
        /// <summary>A craft that fired while it was far away shows it when you get there: the used weapon is gone.</summary>
        void Awake_(Vessel v) { if (spent.Count == 0 || v == null) return; foreach (var p in v.parts.Where(p => spent.Contains(p.flightID)).ToList()) { spent.Remove(p.flightID); p.Die(); } }
        public void Say(string s) { log.Add($"{KSPUtil.PrintDateCompact(UT, true)}  {s}"); if (log.Count > 40) log.RemoveAt(0); ScreenMessages.PostScreenMessage(s, 5f, ScreenMessageStyle.UPPER_CENTER); Debug.Log("[ELE Strike] " + s); }

        // ---------------- who can take part ----------------
        public static string MyTeam { get { var wm = FlightGlobals.ActiveVessel != null ? FlightGlobals.ActiveVessel.ActiveController().WM : null; if (wm?.Team != null) return wm.Team.Name; var f = FactionsScenario.Instance?.factions.FirstOrDefault(q => q.IsPlayer); return f != null ? f.team : null; } }
        static string TeamOf(string s) { try { return s == null ? null : BDTeam.Deserialize(s)?.Name; } catch { return null; } }
        static bool Gps(MissileLauncher m) => m != null && (m.targetingType ?? "").ToLowerInvariant() == "gps";
        static bool Bomb(MissileLauncher m) => m.boostTime <= 0 && m.cruiseTime <= 0 || (m.homingType ?? "").ToLowerInvariant().Contains("agmballistic") && m.thrust <= 0;
        static Shooter.Arm ArmOf(Part prefab, uint id)
        {
            var m = prefab.FindModuleImplementing<MissileLauncher>(); if (!Gps(m)) return null; PartModule nk = null; foreach (PartModule q in prefab.Modules) if (q.moduleName == "BDModuleNuke") nk = q; var ex = prefab.FindModuleImplementing<BDExplosivePart>();
            return new Shooter.Arm { part = id, title = prefab.partInfo != null ? prefab.partInfo.title : prefab.name, speed = Mathf.Clamp(m.optimumAirspeed, 150f, 2400f), nuclear = nk != null, tnt = nk != null ? nk.Fields.GetValue<float>("yield") * 1e6f : ex != null ? ex.tntMass : 50f };
        }
        public List<Shooter> Shooters()
        {
            var all = new List<Shooter>(); string team = MyTeam; var body = FlightGlobals.GetHomeBody(); var used = new HashSet<uint>(shots.Select(s => s.part)); used.UnionWith(spent);
            foreach (var v in FlightGlobals.Vessels)
            {
                if (v == null || v.mainBody != body || v.isEVA || v.vesselType == VesselType.Debris || v.vesselType == VesselType.Flag) continue; Shooter s = new() { v = v, name = v.vesselName, lat = v.latitude, lon = v.longitude, here = v.loaded && !v.packed }; string t; bool wings = false, hull = false, silo = false; int wheels = 0;
                if (v.loaded)
                {
                    var wm = v.ActiveController().WM; if (wm == null) continue; t = wm.Team?.Name;
                    foreach (var p in v.parts) { Kind(p.partInfo, ref wings, ref hull, ref silo, ref wheels); var m = p.FindModuleImplementing<MissileLauncher>(); if (m == null || m.HasFired || p.partInfo == null) continue; var a = ArmOf(p.partInfo.partPrefab, p.flightID); if (a != null) { a.tnt = Mathf.Max(a.tnt, .1f); s.arms.Add(a); s.bomber |= Bomb(m); } }
                }
                else
                {
                    if (v.protoVessel == null) continue; string raw = null; foreach (var p in v.protoVessel.protoPartSnapshots) { foreach (var m in p.modules) if (m.moduleName == "MissileFire") raw = m.moduleValues.GetValue("team") ?? ""; Kind(p.partInfo, ref wings, ref hull, ref silo, ref wheels); if (p.partInfo?.partPrefab == null) continue; var a = ArmOf(p.partInfo.partPrefab, p.flightID); if (a != null) { s.arms.Add(a); s.bomber |= Bomb(p.partInfo.partPrefab.FindModuleImplementing<MissileLauncher>()); } }
                    if (raw == null) continue; t = TeamOf(raw);
                }
                if (team != null && t != null && t != team || s.arms.Count == 0) continue; s.arms.RemoveAll(a => used.Contains(a.part)); if (!wings) s.bomber = false;
                s.kind = silo ? "Silo" : hull ? v.altitude < -8 || v.vesselName.ToLowerInvariant().Contains("sub") ? "Submarine" : "Ship" : wings ? "Aircraft" : wheels > 2 ? "Launcher" : "Site"; all.Add(s);
            }
            return all.OrderBy(s => s.kind).ThenBy(s => s.name).ToList();
        }
        static void Kind(AvailablePart p, ref bool wings, ref bool hull, ref bool silo, ref int wheels) { var q = p?.partPrefab; if (q == null) return; if (q.name.Contains("Silo")) silo = true; if (q.FindModuleImplementing<ModuleLiftingSurface>() is ModuleLiftingSurface l && l.deflectionLiftCoeff > .8f) wings = true; if (q.FindModuleImplementing<ModuleELEHull>() != null) hull = true; if (q.FindModuleImplementing<ModuleWheelBase>() != null || q.name.Contains("Truck") || q.name.Contains("Trailer")) wheels += 3; }

        // ---------------- the plan ----------------
        public static double Far(double la, double lo, double lb, double lp) { var b = FlightGlobals.GetHomeBody(); double r = Math.PI / 180, x = Math.Sin((lb - la) * r / 2), y = Math.Sin((lp - lo) * r / 2); return 2 * b.Radius * Math.Asin(Math.Min(1, Math.Sqrt(x * x + Math.Cos(la * r) * Math.Cos(lb * r) * y * y))); }
        /// <summary>Seconds from launch to impact. A missile is slow at first; a bomber flies there at cruise speed.</summary>
        public static float Flight(Shooter s, Shooter.Arm a, double lat, double lon) { double d = Far(s.lat, s.lon, lat, lon); return (float)(s.bomber ? d / 190 + 90 : d / (a.speed * .9) + 12 + (s.kind == "Silo" ? 14 : 0)); }
        public bool Assign(Shooter s, string target, double lat, double lon, double alt)
        {
            if (running) return false; var a = s.arms.FirstOrDefault(); if (a == null) return false;
            shots.Add(new PlannedShot { vessel = s.v.persistentId, part = a.part, from = s.name, weapon = a.title, target = target, lat = lat, lon = lon, alt = alt, nuclear = a.nuclear, tnt = a.tnt, flight = Flight(s, a, lat, lon), sortie = s.bomber }); s.arms.RemoveAt(0); Times(); return true;
        }
        public float Longest => shots.Count == 0 ? 0 : shots.Max(s => s.flight);
        void Times() { foreach (var s in shots) s.launchUT = impactUT - s.flight; }
        /// <summary>Starts the clock. The one with the longest way goes first; everything lands together.</summary>
        public void Begin(float wait) { if (running || shots.Count == 0) return; impactUT = UT + wait + Longest; foreach (var s in shots) { s.state = ShotState.Planned; s.hitUT = impactUT; s.note = ""; } Times(); running = true; Say($"Strike started: {shots.Count} weapons, all land in {Clock(impactUT - UT)}"); }
        public void Stop() { if (!running) { shots.Clear(); return; } int n = shots.RemoveAll(s => s.state == ShotState.Planned); running = shots.Any(s => s.state == ShotState.Away); Say(n > 0 ? $"Strike called off: {n} weapons stay home" : "Everything is already on its way"); }
        public static string Clock(double s) { int t = (int)Math.Max(0, s); return t >= 3600 ? $"{t / 3600}:{t / 60 % 60:00}:{t % 60:00}" : $"{t / 60}:{t % 60:00}"; }

        void Update()
        {
            if (!running || Time.unscaledTime < next) return; next = Time.unscaledTime + .25f; double ut = UT;
            foreach (var s in shots)
            {
                if (s.state == ShotState.Planned && ut >= s.launchUT) Launch(s);
                if (s.state != ShotState.Away) continue; if (s.real) Watch(s); if (s.state == ShotState.Away && !s.real && ut >= s.hitUT) Arrive(s);
            }
            if (shots.All(s => s.state > ShotState.Away)) { running = false; Say($"Strike over: {shots.Count(s => s.state == ShotState.Hit)} of {shots.Count} hit"); }
        }

        void Launch(PlannedShot s)
        {
            var v = FlightGlobals.Vessels.FirstOrDefault(q => q != null && q.persistentId == s.vessel); if (v == null) { s.state = ShotState.Failed; s.note = "lost before launch"; return; }
            if (v.loaded && !v.packed)
            {
                var p = v.parts.FirstOrDefault(q => q.flightID == s.part); var ml = p != null ? p.FindModuleImplementing<MissileLauncher>() : null; if (ml == null) { s.state = ShotState.Failed; s.note = "weapon gone"; return; }
                var geo = new Vector3d(s.lat, s.lon, s.alt);
                if (s.sortie)
                {
                    if (AirOps.PilotOf(v) == null || v.LandedOrSplashed && v == FlightGlobals.ActiveVessel) { Say($"{v.vesselName}: your turn, take off now for {s.target}"); }
                    else { if (v.LandedOrSplashed) SmartPilot.Of(v)?.Order(PilotJob.TakeOff); C2Tasking.Strike(v, geo); }
                    s.state = ShotState.Hit; s.note = "handed to the crew"; return;
                }
                ml.targetGPSCoords = geo; ml.TargetAcquired = true; ml.FireMissile(); s.real = true; s.state = ShotState.Away; Say($"{s.from}: {s.weapon} away to {s.target}"); return;
            }
            spent.Add(s.part); s.real = false; s.state = ShotState.Away; Say($"{s.from}: {(s.sortie ? "bomber on its way" : s.weapon + " away")} to {s.target}");
        }

        /// <summary>Follows a real missile. KSP drops what flies far from you; then its trip is finished on paper.</summary>
        void Watch(PlannedShot s)
        {
            if (s.flying == null && !s.seen) { s.flying = FlightGlobals.Vessels.FirstOrDefault(q => q != null && q.loaded && q.persistentId != s.vessel && q.parts.Any(p => p.flightID == s.part)); s.seen = s.flying != null; if (!s.seen && UT > s.launchUT + 60) { s.state = ShotState.Failed; s.note = "did not leave"; } return; }
            if (s.flying != null && s.flying.loaded && s.flying.state != Vessel.State.DEAD) { s.last = new Vector3d(s.flying.latitude, s.flying.longitude, s.flying.altitude); return; }
            double left = Far(s.last.x, s.last.y, s.lat, s.lon), me = FlightGlobals.ActiveVessel != null ? Far(s.last.x, s.last.y, FlightGlobals.ActiveVessel.latitude, FlightGlobals.ActiveVessel.longitude) : 1e9;
            if (left < 2500) { s.state = ShotState.Hit; s.note = $"hit, {left:0} m off"; return; } if (me > 15000) { s.real = false; s.hitUT = Math.Max(s.hitUT, UT + 5); return; } s.state = ShotState.Failed; s.note = "lost on the way";
        }

        void Arrive(PlannedShot s)
        {
            var sc = FactionsScenario.Instance; var b = sc?.bases.OrderBy(q => Far(q.lat, q.lon, s.lat, s.lon)).FirstOrDefault(); if (b != null && Far(b.lat, b.lon, s.lat, s.lon) > 6000) b = null;
            var team = MyTeam; bool enemy = b != null && FactionsScenario.FactionByName(b.faction)?.team != team; int guns = enemy ? b.defenses.Count(d => d.alive) : 0, together = Math.Max(1, shots.Count(q => q.target == s.target && Math.Abs(q.hitUT - s.hitUT) < 20));
            // defences can only shoot at so much at once: that is why everything should land together
            float stop = Mathf.Clamp01(guns * 1.6f / together) * (s.sortie ? .5f : .7f); if (UnityEngine.Random.value < stop) { s.state = ShotState.Stopped; s.note = "shot down by the base"; Say($"{s.weapon} for {s.target} was shot down"); return; }
            s.state = ShotState.Hit; s.note = "hit";
            if (b != null)
            {
                bool big = s.nuclear || s.tnt > 5000f; b.health = Mathf.Max(0, b.health - (big ? 100f : Mathf.Clamp(s.tnt * .25f, 1f, 30f))); int kill = big ? b.defenses.Count : UnityEngine.Random.value < .5f ? 1 : 0; foreach (var d in b.defenses.Where(d => d.alive).Take(kill)) d.alive = false;
                if (b.hasRunway && (big || s.tnt >= 5f)) b.runwayClosedUntil = Math.Max(b.runwayClosedUntil, UT + (big ? 10 * 21600 : Mathf.Clamp(s.tnt / 10f, .5f, 6f) * 7200)); BaseLogistics.UpdateStatus(b); Say($"{s.target}: hit by {s.weapon}, {b.health:0}% left");
            }
            else Say($"{s.target}: hit by {s.weapon}");
        }
    }

    /// <summary>The strike plan window: a target, who attacks it, and one clock for all.</summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class StrikeWindow : MonoBehaviour
    {
        static string Cut(string t, int n) { if (t == null) return ""; if (t.StartsWith("ELE ")) t = t.Substring(4); return t.Length <= n ? t : t.Substring(0, n - 1) + "…"; }
        public static bool Show; const int ID = 71730441; static Rect rect = new(180, 110, 520, 420); float y, w, scanAt; List<Shooter> who = new(); string target; Vector3d at; float wait = 20f; bool sure; Vector2 scroll, scrollT;
        void OnGUI() { if (!Show || !BDArmorySetup.GAME_UI_ENABLED || StrikeScenario.Instance == null) return; rect = AvionicsCore.DrawWindow(ID, rect, Draw, "Strike plan", ELETheme.Skin); }
        bool Btn(float x, float ww, string t, bool on = false, bool can = true) { GUI.enabled = can; bool r = GUI.Button(new Rect(x, y, ww, 22), t, on ? ELETheme.Selected : ELETheme.Button); GUI.enabled = true; return r; }
        void L(float x, float ww, string t, GUIStyle s) => GUI.Label(new Rect(x, y + 2, ww, 18), t, s);

        IEnumerable<(string name, Vector3d at, bool enemy)> Targets()
        {
            string team = StrikeScenario.MyTeam; var sc = FactionsScenario.Instance; if (sc != null) foreach (var b in sc.bases) { var f = FactionsScenario.FactionByName(b.faction); if (f != null && f.team != team && b.status != BaseStatus.Destroyed) yield return ($"{BaseLogistics.Name(b)} ({b.faction}, {b.health:0}%)", new Vector3d(b.lat, b.lon, b.alt), true); }
            var wm = FlightGlobals.ActiveVessel != null ? FlightGlobals.ActiveVessel.ActiveController().WM : null; if (wm != null) foreach (var g in BDATargetManager.GPSTargetList(wm.Team)) yield return ("GPS: " + g.name, g.gpsCoordinates, false);
        }

        void Draw(int id)
        {
            var S = StrikeScenario.Instance; w = rect.width - 16; if (GUI.Button(new Rect(rect.width - 20, 2, 18, 18), " X", ELETheme.Close)) { Show = false; return; } if (Time.unscaledTime > scanAt) { scanAt = Time.unscaledTime + 2f; who = S.Shooters(); }
            y = 26; if (S.running) { L(8, w, $"All weapons land in {StrikeScenario.Clock(S.impactUT - Planetarium.GetUniversalTime())}", ELETheme.Title); y += 24; }
            else
            {
                L(8, w, "1  Target", ELETheme.Title); y += 20; var ts = Targets().ToList(); if (ts.Count == 0) { L(8, w, "No enemy bases and no GPS marks. Mark a place with the targeting camera.", ELETheme.Small); y += 20; }
                float ht = Mathf.Min(100, 24 * ((ts.Count + 1) / 2)); scrollT = GUI.BeginScrollView(new Rect(8, y, w, ht), scrollT, new Rect(0, 0, w - 18, 24 * ((ts.Count + 1) / 2))); for (int i = 0; i < ts.Count; i++) if (GUI.Button(new Rect(i % 2 * (w - 18) / 2, i / 2 * 24, (w - 18) / 2 - 4, 22), ts[i].name, target == ts[i].name ? ELETheme.Selected : ELETheme.Button)) { target = ts[i].name; at = ts[i].at; } GUI.EndScrollView(); y += ht + 6;
                L(8, w, "2  Who attacks it", ELETheme.Title); y += 20; if (who.Count == 0) { L(8, w, "Nobody. Silos, submarines, launchers and bombers with GPS weapons show up here.", ELETheme.Small); y += 20; }
                foreach (var s in who.Take(9)) { L(8, 78, s.kind, ELETheme.Small); L(88, w - 260, s.name, ELETheme.Body); L(w - 168, 80, $"{s.arms.Count} left", ELETheme.Value); if (Btn(w - 80, 40, "+1", false, target != null && s.arms.Count > 0)) S.Assign(s, target, at.x, at.y, at.z); if (Btn(w - 36, 44, "All", false, target != null && s.arms.Count > 0)) while (s.arms.Count > 0 && S.Assign(s, target, at.x, at.y, at.z)) { } y += 24; }
                y += 4; L(8, w, "3  The plan", ELETheme.Title); y += 20;
            }
            double ut = Planetarium.GetUniversalTime(); float h = Mathf.Min(150, 20 * S.shots.Count); scroll = GUI.BeginScrollView(new Rect(8, y, w, h), scroll, new Rect(0, 0, w - 18, 20 * S.shots.Count)); int k = 0;
            foreach (var s in S.shots.OrderByDescending(q => q.flight)) { float yy = 20 * k++; string when = !S.running && s.state == ShotState.Planned ? $"flies {StrikeScenario.Clock(s.flight)}" : s.state == ShotState.Planned ? $"goes in {StrikeScenario.Clock(s.launchUT - ut)}" : s.state == ShotState.Away ? $"lands in {StrikeScenario.Clock(s.hitUT - ut)}" : s.note; GUI.Label(new Rect(0, yy, w * .40f, 18), Cut(s.from, 28), ELETheme.Body); GUI.Label(new Rect(w * .42f, yy, w * .34f, 18), (s.nuclear ? "Nuclear  " : "") + s.weapon, ELETheme.Small); GUI.Label(new Rect(w * .76f, yy, w * .23f, 18), when, ELETheme.Value); } GUI.EndScrollView(); y += h + 6;
            if (!S.running)
            {
                L(8, 130, $"Start in {wait:0} s", ELETheme.Body); wait = Mathf.Round(GUI.HorizontalSlider(new Rect(140, y + 7, w - 140, 12), wait, 5, 300) / 5) * 5; y += 24; bool any = S.shots.Any(s => s.state == ShotState.Planned);
                if (Btn(8, w * .3f, "Clear", false, S.shots.Count > 0)) { S.shots.Clear(); sure = false; scanAt = 0; } if (Btn(12 + w * .3f, w * .68f, sure ? "Sure? Press again to start the strike" : "Start: everything lands together", sure, any)) { if (sure) { S.Begin(wait); sure = false; } else sure = true; } y += 28;
            }
            else { if (Btn(8, w, "Call off what has not left yet")) S.Stop(); y += 28; }
            foreach (var l in S.log.Skip(Math.Max(0, S.log.Count - 4))) { L(8, w, l, ELETheme.Small); y += 16; }
            if (Event.current.type == EventType.Repaint) rect.height = Mathf.Max(220, y + 12); GUI.DragWindow(new Rect(0, 0, rect.width - 22, 20));
        }
    }
}
