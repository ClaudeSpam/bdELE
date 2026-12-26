using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using KSP.UI.Screens;
using UnityEngine;
using BDArmory.Avionics;
using BDArmory.UI;
using ELEFleet.Core;

namespace ELEFleet
{
    /// <summary>Draws the fleets on any map: the caller says where a place is on the screen.</summary>
    public static class Plot
    {
        static World W => FleetScenario.W; static float seenAt = -9; static readonly HashSet<int> seen = new HashSet<int>();
        static bool Friend(Group g) => W.player != "" && !W.Hostile(g.faction, W.player) && (g.faction == W.player || g.civil);
        /// <summary>Own ships and merchants always; an enemy fleet only within 45 km of something of ours, or when she is real and on the data link.</summary>
        public static bool Known(Group g)
        {
            if (Friend(g) || g.civil) return true; if (Time.realtimeSinceStartup - seenAt > 3) { seenAt = Time.realtimeSinceStartup; seen.Clear(); foreach (var e in W.groups) { if (e.civil || Friend(e)) continue; if (W.groups.Any(o => o.faction == W.player && Nav.Dist(o.pos, e.pos) < 45000) || W.ports.Any(p => p.faction == W.player && Nav.Dist(p.pos, e.pos) < 45000)) seen.Add(e.id); else if (HighLogic.LoadedSceneIsFlight && FlightGlobals.ActiveVessel != null && Nav.Dist(new Geo(FlightGlobals.ActiveVessel.latitude, FlightGlobals.ActiveVessel.longitude), e.pos) < 45000) seen.Add(e.id); } } return seen.Contains(g.id);
        }
        public static Color Tint(Group g) => W.Hostile(g.faction, W.player) ? AvionicsDraw.Hostile : g.civil ? AvionicsDraw.Neutral : g.faction == W.player ? AvionicsDraw.Friendly : AvionicsDraw.Unknown;
        public static readonly List<(Vector2 p, Group g)> spots = new List<(Vector2, Group)>();

        public static void Fleet(Func<Geo, (Vector2, bool)> at, Rect? clip)
        {
            if (W == null || W.grid == null || !AvionicsDraw.Begin()) return; double ut = Planetarium.GetUniversalTime(); spots.Clear(); var labels = new List<(Vector2, string, Color)>();
            foreach (var p in W.ports) { var (q, ok) = at(p.pos); if (!ok) continue; var c = p.faction == "" ? AvionicsDraw.Neutral : W.Hostile(p.faction, W.player) ? AvionicsDraw.Hostile : AvionicsDraw.Friendly; AvionicsDraw.Circle(q, 4, 1.5f, c, 10); labels.Add((q + new Vector2(6, -6), p.name, c * .8f)); }
            foreach (var g in W.groups)
            {
                if (!Known(g)) continue; var pos = W.Where(g, ut); var c = Tint(g); bool sel = g == FleetWindow.Selected; var (q, ok) = at(pos);
                if (g.track != null && (sel || !g.civil && g.faction == W.player)) { bool had = false; Vector2 last = default; double s0 = g.track.S(ut), step = Math.Max(12000, (g.track.Length - s0) / 60); for (double s = s0; ; s += step) { bool end = s >= g.track.Length; var (a, on) = at(g.track.Pos(Math.Min(s, g.track.Length))); if (on && had && (a - last).magnitude < 400) AvionicsDraw.DashedLine(last, a, sel ? 1.8f : 1f, c * (sel ? 1f : .55f), 5, 4); last = a; had = on; if (end) break; } }
                if (!ok) continue; spots.Add((q, g)); if (g.civil) AvionicsDraw.Triangle(q, 4, (float)g.course, 1.3f, c); else { AvionicsDraw.Triangle(q, 7, (float)g.course, 2, c); AvionicsDraw.Circle(q, 9, 1.2f, c, 14); } if (sel) AvionicsDraw.Box(q, 13, 1.5f, AvionicsDraw.LockBox); if (!g.civil || sel) labels.Add((q + new Vector2(12, -7), g.name, c));
            }
            AvionicsDraw.End(); foreach (var (p, t, c) in labels) if (clip == null || clip.Value.Contains(p + new Vector2(20, 7))) AvionicsDraw.ShadowLabel(new Rect(p.x, p.y, 170, 14), t, AvionicsDraw.LabelSmall, c);
        }
        public static Group Pick(Vector2 m, float reach = 14) { Group b = null; float best = reach * reach; foreach (var (p, g) in spots) { float d = (p - m).sqrMagnitude; if (d < best) { best = d; b = g; } } return b; }
    }

    /// <summary>The fleet window: chart, list, orders and switches. Works in flight, at the space centre and in the tracking station.</summary>
    public class FleetWindow : MonoBehaviour
    {
        static World W => FleetScenario.W; public static Group Selected; static bool show; static Rect rect = new Rect(140, 70, 980, 640); static ApplicationLauncherButton button; static Texture2D chart, icon; static SeaGrid drawn; const int Id = 0x454C46;
        static double lat, lon = -74, span = 60; static bool others, options; Vector2 scroll, side; readonly HashSet<int> ticked = new HashSet<int>(); enum Pick { None, Move, Patrol, Escort, Strike, Blockade, Merge } static Pick pick; readonly List<Geo> corners = new List<Geo>(); bool drag; bool locked;

        IEnumerator Start()
        {
            while (!ApplicationLauncher.Ready) yield return null; if (icon == null) { icon = new Texture2D(38, 38, TextureFormat.ARGB32, false); var px = new Color[38 * 38]; for (int y = 0; y < 38; y++) for (int x = 0; x < 38; x++) { bool hull = y > 9 && y < 17 && x > 3 + (17 - y) * .8f && x < 35 - (17 - y) * .5f, house = y >= 17 && y < 24 && x > 13 && x < 25, mast = y >= 24 && y < 32 && x > 18 && x < 21, sea = y > 4 && y < 7; px[y * 38 + x] = hull || house || mast ? new Color(.85f, .92f, .95f) : sea ? new Color(.36f, .79f, .88f) : Color.clear; } icon.SetPixels(px); icon.Apply(); }
            button = ApplicationLauncher.Instance.AddModApplication(() => show = true, () => show = false, null, null, null, null, ApplicationLauncher.AppScenes.FLIGHT | ApplicationLauncher.AppScenes.MAPVIEW | ApplicationLauncher.AppScenes.SPACECENTER | ApplicationLauncher.AppScenes.TRACKSTATION, icon); if (show) button.SetTrue(false);
        }
        void OnDestroy() { if (button != null && ApplicationLauncher.Instance != null) ApplicationLauncher.Instance.RemoveModApplication(button); button = null; pick = Pick.None; if (locked) InputLockManager.RemoveControlLock("ELEFleet"); }

        void OnGUI()
        {
            if (W == null) return; if (Selected != null && !W.groups.Contains(Selected)) { Selected = null; pick = Pick.None; }
            if (MapView.MapIsEnabled && W.set.map) MapDraw(); if (!show || HighLogic.LoadedSceneIsFlight && !BDArmorySetup.GAME_UI_ENABLED) { Lock(false); return; } GUI.skin = ELETheme.Skin; rect = GUI.Window(Id, rect, Draw, "Naval command"); rect.x = Mathf.Clamp(rect.x, 40 - rect.width, Screen.width - 40); rect.y = Mathf.Clamp(rect.y, 0, Screen.height - 40); if (Event.current.type == EventType.Repaint) Lock(rect.Contains(Event.current.mousePosition));
        }
        void Lock(bool on) { if (on == locked) return; locked = on; if (on) InputLockManager.SetControlLock(ControlTypes.CAMERACONTROLS | ControlTypes.MAP_UI | ControlTypes.KSC_FACILITIES | ControlTypes.TRACKINGSTATION_UI, "ELEFleet"); else InputLockManager.RemoveControlLock("ELEFleet"); }

        // ---- KSP's map view ----
        static bool Screened(Geo g, out Vector2 p)
        {
            p = default; var cam = PlanetariumCamera.Camera; var body = FleetScenario.Home; if (cam == null || body == null || body.scaledBody == null) return false; Vector3 s = ScaledSpace.LocalToScaledSpace(body.GetWorldSurfacePosition(g.lat, g.lon, 0)), c = body.scaledBody.transform.position; if (Vector3.Dot(s - c, cam.transform.position - s) < 0) return false; var q = cam.WorldToScreenPoint(s); if (q.z < 0) return false; p = new Vector2(q.x, Screen.height - q.y); return true;
        }
        void MapDraw()
        {
            var e = Event.current; if (e.type == EventType.Repaint) { var m = GUI.matrix; GUI.matrix = Matrix4x4.identity; Plot.Fleet(g => { bool ok = Screened(g, out var p); return (p, ok); }, null); GUI.matrix = m; return; }
            if (e.type != EventType.MouseDown || e.button != 0 || show && rect.Contains(e.mousePosition) || C4ISRCore.MouseOverC4ISRWindow(e.mousePosition)) return; var hit = Plot.Pick(e.mousePosition); if (hit == null && pick == Pick.None) return; if (FlightGlobals.currentMainBody == FleetScenario.Home && C2MapOverlay.MouseGeo(out var w)) { Click(new Geo(w.x, w.y), hit); e.Use(); } else if (hit != null) { Selected = hit; e.Use(); }
        }

        // ---- the window ----
        void Draw(int id)
        {
            if (GUI.Button(new Rect(rect.width - 26, 4, 20, 18), "x")) { show = false; button?.SetFalse(false); }
            GUILayout.BeginArea(new Rect(8, 26, 232, rect.height - 34)); List(); GUILayout.EndArea(); var m = new Rect(246, 26, rect.width - 246 - 248, rect.height - 60); Chart(m);
            GUI.Label(new Rect(m.x, m.yMax + 4, m.width, 24), pick != Pick.None ? Hint() : W.grid == null ? "Sea chart is " + FleetScenario.ChartState : $"{W.groups.Count} groups, {W.groups.Sum(g => g.ships.Count)} ships, {FleetFlight.hands.Count} real   |   {FleetScenario.Cost:0.00} ms per second   {FleetFlight.Doing}");
            GUILayout.BeginArea(new Rect(rect.width - 242, 26, 234, rect.height - 34)); side = GUILayout.BeginScrollView(side); if (options || Selected == null) Options(); else Orders(Selected); GUILayout.EndScrollView(); GUILayout.EndArea(); GUI.DragWindow(new Rect(0, 0, rect.width - 30, 24));
        }
        static string Hint() => pick == Pick.Move ? "Click where she shall go" : pick == Pick.Patrol ? "Click the corners of the patrol, right click to finish (one click: circle round it)" : pick == Pick.Blockade ? "Click an enemy port" : pick == Pick.Strike ? "Click an enemy group or port" : pick == Pick.Merge ? "Click the group to join (within 25 km)" : "Click the group to escort";

        void List()
        {
            GUILayout.BeginHorizontal(); others = GUILayout.Toggle(others, "Merchants"); options = GUILayout.Toggle(options, "Switches"); GUILayout.EndHorizontal();
            if (HighLogic.LoadedSceneIsFlight && FlightGlobals.ActiveVessel != null && FlightGlobals.ActiveVessel.Splashed && !W.groups.Any(g => g.ships.Any(s => s.vessel == FlightGlobals.ActiveVessel.persistentId))) { if (GUILayout.Button("New task force from my ship")) FleetFlight.Enlist(FlightGlobals.ActiveVessel, null); if (Selected != null && Selected.faction == W.player && !Selected.civil && GUILayout.Button("My ship joins " + Selected.name)) FleetFlight.Enlist(FlightGlobals.ActiveVessel, Selected); }
            scroll = GUILayout.BeginScrollView(scroll); foreach (var g in W.groups) { if (g.civil && !others || !Plot.Known(g)) continue; GUI.contentColor = Plot.Tint(g); if (GUILayout.Button($"{(g == Selected ? "> " : "")}{g.name}{(g.live ? " *" : "")}\n<size=10>{Task(g)}</size>")) { Selected = g; ticked.Clear(); options = false; lat = g.pos.lat; lon = g.pos.lon; pick = Pick.None; } GUI.contentColor = Color.white; }
            GUILayout.Space(6); GUILayout.Label("Log"); foreach (var l in W.log.Take(14)) GUILayout.Label("<size=10>" + l + "</size>"); GUILayout.EndScrollView();
        }
        static string Task(Group g)
        {
            string t = g.target >= 0 ? W.By(g.target)?.name ?? "" : g.dest; string s; switch (g.order) { case Order.Station: s = g.InPort ? "in port, " + g.at : "on station"; break; case Order.Trade: s = g.InPort ? "loading in " + g.at : "bound for " + g.dest; break; case Order.Return: s = "going home to " + g.dest; break; case Order.Move: s = "under way"; break; case Order.Patrol: s = "patrol"; break; default: s = g.order.ToString().ToLower() + " " + t; break; } if (g.waiting) s += " (plotting)"; if (g.Held) s += " (waits for you: own craft move only when loaded)"; return s;
        }

        void Orders(Group g)
        {
            double ut = Planetarium.GetUniversalTime(); bool mine = g.faction == W.player && !g.civil; GUILayout.Label($"<b>{g.name}</b>  {g.faction}\n{Task(g)}\n{g.pos}   course {g.course:000}, {(g.live ? FleetFlight.Lead(g)?.v.srfSpeed ?? 0 : g.Speed) * 1.944:0} kn"); if (g.track != null) GUILayout.Label($"arrives in {KSPUtil.PrintTimeCompact(Math.Max(0, g.track.Arrive - ut), false)}, {(g.track.Length - g.track.S(ut)) / 1000:0} km");
            foreach (var s in g.ships.ToList()) { GUILayout.BeginHorizontal(); if (mine) { bool a = ticked.Contains(s.id), b = GUILayout.Toggle(a, "", GUILayout.Width(18)); if (a != b) if (b) ticked.Add(s.id); else ticked.Remove(s.id); } GUILayout.Label($"{s.name} <size=10>{s.c?.name} {s.hp * 100:0}% hull{(s.c != null && s.c.civil ? "" : $", {s.ammo * 100:0}% ammo")}{(s.vessel != 0 ? " *" : "")}</size>"); if (s.own && GUILayout.Button("Release", GUILayout.Width(60))) FleetFlight.Release(g, s); GUILayout.EndHorizontal(); }
            if (!mine) return; bool auto = GUILayout.Toggle(g.auto, "Admiral decides"); if (auto != g.auto) { g.auto = auto; g.next = ut; if (auto && g.until > 1e17) g.until = ut; }
            GUILayout.BeginHorizontal(); But("Move", Pick.Move); But("Patrol", Pick.Patrol); GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); But("Escort", Pick.Escort); But("Blockade", Pick.Blockade); GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); But("Strike", Pick.Strike); if (GUILayout.Button("Return to base")) W.Give(g, Order.Return, ut); GUILayout.EndHorizontal(); if (GUILayout.Button("Stop and hold station")) W.Give(g, Order.Station, ut);
            GUILayout.Label("Weapons"); GUILayout.BeginHorizontal(); foreach (Roe r in Enum.GetValues(typeof(Roe))) if (GUILayout.Toggle(g.roe == r, r == Roe.Hold ? "Hold" : r == Roe.Return ? "Return" : "Free")) g.roe = r; GUILayout.EndHorizontal();
            GUILayout.Label("Formation"); GUILayout.BeginHorizontal(); if (GUILayout.Button("<", GUILayout.Width(24))) g.shape = (Shape)(((int)g.shape + 4) % 5); GUILayout.Label(g.shape.ToString()); if (GUILayout.Button(">", GUILayout.Width(24))) g.shape = (Shape)(((int)g.shape + 1) % 5); GUILayout.EndHorizontal(); GUILayout.Label($"Spacing {g.gap:0} m"); g.gap = Math.Round(GUILayout.HorizontalSlider((float)g.gap, 200, 1500) / 50) * 50; g.zigzag = GUILayout.Toggle(g.zigzag, "Zig-zag under threat");
            GUILayout.BeginHorizontal(); var t = g.ships.Where(s => ticked.Contains(s.id)).ToList(); GUI.enabled = t.Count > 0 && t.Count < g.ships.Count; if (GUILayout.Button("Detach ticked")) { var n = W.Split(g, t, "Task Force " + (W.nextId++ % 90 + 1), ut); if (n.InPort || g.track == null) n.order = Order.Station; FleetFlight.Regroup(); Selected = n; ticked.Clear(); } GUI.enabled = true; But("Join", Pick.Merge); GUILayout.EndHorizontal();
        }
        void But(string text, Pick p) { if (GUILayout.Toggle(pick == p, text, GUI.skin.button) != (pick == p)) { pick = pick == p ? Pick.None : p; corners.Clear(); } }

        void Options()
        {
            var s = W.set; GUILayout.Label("<b>Switches</b>"); s.on = GUILayout.Toggle(s.on, "Naval world on"); s.battles = GUILayout.Toggle(s.battles, "Fleets fight far from you"); s.inPort = GUILayout.Toggle(s.inPort, "Ships lie at the berths"); s.map = GUILayout.Toggle(s.map, "Show on the maps");
            GUILayout.Label($"Merchant ships: {s.traffic}"); s.traffic = (int)GUILayout.HorizontalSlider(s.traffic, 0, 100); GUILayout.Label($"Fleets of each side: {s.fleets}"); s.fleets = (int)GUILayout.HorizontalSlider(s.fleets, 0, 8); GUILayout.Label($"Most real ships at once: {s.maxReal}"); s.maxReal = (int)GUILayout.HorizontalSlider(s.maxReal, 0, 16); GUILayout.Label($"Ships become real within {s.showKm:0} km" + (HighLogic.LoadedSceneIsFlight && FlightGlobals.ActiveVessel != null && FlightGlobals.ActiveVessel.vesselRanges.splashed.load * .9f < s.showKm * 1000 ? $"\n(physics range allows {FlightGlobals.ActiveVessel.vesselRanges.splashed.load * .0009f:0.0} km)" : "")); s.showKm = Math.Round(GUILayout.HorizontalSlider((float)s.showKm, 5, 150));
            GUILayout.Label($"Chart: {FleetScenario.ChartState}\nShip classes: {(W.classes.Count == 0 ? "none installed" : string.Join(", ", W.classes.Values.Select(c => c.name).ToArray()))}\nCost now: {FleetScenario.Cost:0.00} ms in a second");
        }

        // ---- the chart ----
        static void Paint()
        {
            drawn = W.grid; if (chart == null) chart = new Texture2D(SeaGrid.W, SeaGrid.H, TextureFormat.RGB24, false) { wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; var px = new Color32[SeaGrid.W * SeaGrid.H]; for (int i = 0; i < px.Length; i++) { float a = drawn.alt[i]; Color c = a > 0 ? Color.Lerp(new Color(.24f, .27f, .20f), new Color(.45f, .43f, .36f), a / 3000) : a > -25 ? new Color(.16f, .33f, .38f) : Color.Lerp(new Color(.08f, .22f, .30f), new Color(.03f, .08f, .15f), -a / 1200); px[(SeaGrid.H - 1 - i / SeaGrid.W) * SeaGrid.W + i % SeaGrid.W] = c; } chart.SetPixels32(px); chart.Apply(false);
        }
        void Chart(Rect m)
        {
            var e = Event.current; if (W.grid == null) { GUI.Box(m, "Sea chart is " + FleetScenario.ChartState); return; } if (drawn != W.grid || chart == null) Paint(); double high = span * m.height / m.width; lat = Math.Max(-89 + high / 2, Math.Min(89 - high / 2, lat)); if (high > 178) lat = 0;
            if (e.type == EventType.Repaint)
            {
                GUI.DrawTextureWithTexCoords(m, chart, new Rect((float)((lon - span / 2 + 180) / 360), (float)((lat - high / 2 + 90) / 180), (float)(span / 360), (float)(high / 180)), false);
                Plot.Fleet(g => { var p = new Vector2(m.center.x + (float)(Nav.Turn(lon, g.lon) / span * m.width), m.center.y - (float)((g.lat - lat) / span * m.width)); return (p, m.Contains(p)); }, m);
            }
            if (!m.Contains(e.mousePosition)) { if (e.type == EventType.MouseUp) drag = false; return; } var at = new Geo(lat - (e.mousePosition.y - m.center.y) / m.width * span, Nav.Lon(lon + (e.mousePosition.x - m.center.x) / m.width * span));
            if (e.type == EventType.ScrollWheel) { span = Math.Max(4, Math.Min(200, span * (e.delta.y > 0 ? 1.25 : .8))); e.Use(); } else if (e.type == EventType.MouseDown && e.button == 1) { if (pick == Pick.Patrol && corners.Count > 0) Finish(); pick = Pick.None; e.Use(); }
            else if (e.type == EventType.MouseDown && e.button == 0) { var hit = Plot.Pick(e.mousePosition); if (pick != Pick.None || hit != null) Click(at, hit); else drag = true; e.Use(); } else if (e.type == EventType.MouseDrag && drag) { lon = Nav.Lon(lon - e.delta.x / m.width * span); lat += e.delta.y / m.width * span; e.Use(); } else if (e.type == EventType.MouseUp) drag = false;
        }
        void Finish() { if (Selected != null) W.Give(Selected, Order.Patrol, Planetarium.GetUniversalTime(), corners.ToList()); corners.Clear(); pick = Pick.None; }
        void Click(Geo at, Group hit)
        {
            if (pick == Pick.None || Selected == null) { if (hit != null) { Selected = hit; options = false; ticked.Clear(); } return; } double ut = Planetarium.GetUniversalTime(); var g = Selected; var port = W.ports.Where(p => W.Hostile(p.faction, g.faction)).OrderBy(p => Nav.Dist(p.pos, at)).FirstOrDefault(p => Nav.Dist(p.pos, at) < Math.Max(30000, span * 400)); void Msg(string s) => ScreenMessages.PostScreenMessage(s, 4f, ScreenMessageStyle.UPPER_CENTER); if (hit == g) hit = null;
            switch (pick)
            {
                case Pick.Move: case Pick.Patrol: if (!W.grid.Nearest(at, g.Need, 40000, out var sea)) { Msg("No deep water there"); return; } if (pick == Pick.Move) { W.Give(g, Order.Move, ut, new[] { sea }); break; } corners.Add(sea); if (corners.Count < 8) return; Finish(); return;
                case Pick.Escort: if (hit == null || W.Hostile(hit, g)) { Msg("Click a friendly or neutral group"); return; } W.Give(g, Order.Escort, ut, target: hit.id); break;
                case Pick.Strike: if (hit != null && W.Hostile(hit, g)) W.Give(g, Order.Strike, ut, target: hit.id); else if (port != null) W.Give(g, Order.Strike, ut, port: port.name); else { Msg("No enemy there"); return; } break;
                case Pick.Blockade: if (port == null) { Msg("No enemy port there"); return; } W.Give(g, Order.Blockade, ut, port: port.name); break;
                case Pick.Merge: if (hit == null || !W.Merge(g, hit, ut)) { Msg("Must be a group of your navy within 25 km"); return; } FleetFlight.Regroup(); Selected = hit; break;
            }
            pick = Pick.None;
        }
    }
    [KSPAddon(KSPAddon.Startup.Flight, false)] public class FleetWindowFlight : FleetWindow { }
    [KSPAddon(KSPAddon.Startup.SpaceCentre, false)] public class FleetWindowCentre : FleetWindow { }
    [KSPAddon(KSPAddon.Startup.TrackingStation, false)] public class FleetWindowTracking : FleetWindow { }
}
