using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BDArmory.UI;
using KSP.UI.Screens;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>The live traffic map: every aeroplane and ship, civil and military. Works in flight, at the space centre and in the tracking station, and marks the same traffic on KSP's own map.</summary>
    public class TrafficMap : MonoBehaviour
    {
        class Blip { public double lat, lon, alt; public float course, speed; public string name, line; public Color c; public bool ship, civil, real; public TrafficFlight f; public object src; }
        static readonly Color Civil = new(1, .84f, .1f), Ship = new(.45f, .85f, 1), Mil = new(.55f, .95f, .55f), Foe = new(1, .42f, .3f), Own = new(1, .55f, .95f); static bool show, air = true, sea = true, civ = true, mil = true, onMap = true; static string find = ""; static Rect rect = new(120, 60, 1080, 660); static double lat, lon = -74, span = 70; static object picked; static ApplicationLauncherButton button; static Texture2D chart, plane, icon; static readonly List<Blip> blips = new(); float at; bool drag, locked; Vector2 scroll; const int Id = 0x454C54;
        static CelestialBody Home => FlightGlobals.GetHomeBody(); static AirTraffic T => AirTraffic.Instance;

        IEnumerator Start()
        {
            if (plane == null) { plane = Draw(64); icon = Draw(38); } StartCoroutine(Chart()); while (!ApplicationLauncher.Ready) yield return null;
            button = ApplicationLauncher.Instance.AddModApplication(() => show = true, () => show = false, null, null, null, null, ApplicationLauncher.AppScenes.FLIGHT | ApplicationLauncher.AppScenes.MAPVIEW | ApplicationLauncher.AppScenes.SPACECENTER | ApplicationLauncher.AppScenes.TRACKSTATION, icon); if (show) button.SetTrue(false);
        }
        void OnDestroy() { if (button != null && ApplicationLauncher.Instance != null) ApplicationLauncher.Instance.RemoveModApplication(button); button = null; Lock(false); }
        void Lock(bool on) { if (on == locked) return; locked = on; if (on) InputLockManager.SetControlLock(ControlTypes.CAMERACONTROLS | ControlTypes.MAP_UI | ControlTypes.KSC_FACILITIES | ControlTypes.TRACKINGSTATION_UI, "ELETraffic"); else InputLockManager.RemoveControlLock("ELETraffic"); }

        /// <summary>A little aeroplane seen from above, nose up.</summary>
        static Texture2D Draw(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.ARGB32, false); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { int hit = 0; for (int k = 0; k < 4; k++) { float X = Mathf.Abs((x + .25f + (k & 1) * .5f) / n * 2 - 1), Y = (y + .25f + (k >> 1) * .5f) / n * 2 - 1; bool body = X < .11f * Mathf.Clamp01((1 - Y) * 5) && Y > -.88f && Y < .96f, wing = X < .94f && Y < .30f - X * .62f && Y > .02f - X * .46f, tail = X < .36f && Y < -.62f - X * .5f && Y > -.80f - X * .35f; if (body || wing || tail) hit++; } t.SetPixel(x, y, new Color(1, 1, 1, hit / 4f)); } t.Apply(); return t;
        }

        /// <summary>The picture of the planet: read from the ground heights once, a little every frame, then kept in a file.</summary>
        static bool making; static float done; IEnumerator Chart()
        {
            if (chart != null || making) yield break; const int W = 1024, H = 512; string file = Path.Combine(KSPUtil.ApplicationRootPath, "GameData/BDArmoryAvionics/PluginData/Traffic/" + Home.name + ".png"); if (File.Exists(file)) { chart = new Texture2D(2, 2) { wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp }; if (ImageConversion.LoadImage(chart, File.ReadAllBytes(file)) && chart.width == W) yield break; Destroy(chart); chart = null; }
            making = true; try { var px = new Color32[W * H]; var body = Home; var watch = new System.Diagnostics.Stopwatch(); for (int y = 0; y < H; y++) { watch.Start(); for (int x = 0; x < W; x++) { double h = body.TerrainAltitude((y + .5) / H * 180 - 90, (x + .5) / W * 360 - 180, true); float k = Mathf.Clamp01((float)Math.Abs(h) / (h < 0 ? 1500 : 4500)); px[y * W + x] = h < 0 ? Color.Lerp(new Color(.25f, .47f, .52f), new Color(.14f, .33f, .40f), k) : Color.Lerp(new Color(.36f, .47f, .38f), new Color(.66f, .64f, .56f), k); if (watch.ElapsedMilliseconds >= 3) { done = (y + x / (float)W) / H; watch.Reset(); yield return null; watch.Start(); } } }
                chart = new Texture2D(W, H, TextureFormat.RGB24, false) { wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp }; chart.SetPixels32(px); chart.Apply(); try { Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllBytes(file, ImageConversion.EncodeToPNG(chart)); } catch (Exception e) { Debug.LogWarning("[ELE Traffic] map not kept: " + e.Message); } }
            finally { making = false; }
        }

        // ---- everything that moves
        static Type fleet; static bool looked; static object F(object o, string n) { if (o == null) return null; var t = o.GetType(); return t.GetField(n)?.GetValue(o) ?? t.GetProperty(n)?.GetValue(o, null); }
        static Color Side(string faction, bool civil) { if (civil) return Civil; var f = FactionsScenario.FactionByName(faction); var me = FactionsScenario.Instance?.factions.Find(q => q.IsPlayer); return f != null && me != null && f != me && f.BDTeam.IsEnemy(me.BDTeam) ? Foe : Mil; }
        static void Gather()
        {
            blips.Clear(); double ut = Planetarium.GetUniversalTime(); if (Home == null) return;
            if (air && T != null) foreach (var f in T.flights) { if (f.civil ? !civ : !mil) continue; if (f.type == null) continue; var b = new Blip { f = f, src = f, civil = f.civil, name = f.silent ? "No radio" : f.call, line = $"{f.type.shows}  {f.from} - {f.to}", c = f.silent ? Color.white : Side(f.faction, f.civil), real = f.Real, speed = (float)f.speed }; f.Where(ut, out b.lat, out b.lon, out b.alt, out b.course); if (f.Real && f.v != null) { b.lat = f.v.latitude; b.lon = f.v.longitude; b.alt = f.v.altitude; b.speed = (float)f.v.srfSpeed; b.course = Way(f.v); } blips.Add(b); }
            if (air && mil && FactionsScenario.Instance != null) foreach (var w in FactionsScenario.Instance.flights) { if (w.state == FlightState.Done || w.state == FlightState.Materialized || !AICommander.Detected(w)) continue; blips.Add(new Blip { src = w, lat = w.lat, lon = w.lon, alt = w.alt, speed = w.speed, name = w.Callsign, line = $"{w.alive}x {w.craft}, {w.mission}", c = Side(w.faction, false), course = Course(w.lat, w.lon, w.tLat, w.tLon) }); }
            if (HighLogic.LoadedSceneIsFlight) foreach (var v in FlightGlobals.VesselsLoaded) if (v != null && v.mainBody == Home && !v.isEVA && v.vesselType != VesselType.Debris && v.vesselType != VesselType.Flag && (v == FlightGlobals.ActiveVessel || !v.Landed && v.srfSpeed > 20) && !(T != null && T.flights.Exists(f => f.vessel == v.persistentId))) { bool ship = v.Splashed; if (ship ? sea : air) blips.Add(new Blip { src = v, ship = ship, lat = v.latitude, lon = v.longitude, alt = v.altitude, course = Way(v), speed = (float)v.srfSpeed, name = v == FlightGlobals.ActiveVessel ? "You" : v.vesselName, line = v.vesselName, c = v == FlightGlobals.ActiveVessel ? new Color(1, .3f, .9f) : Mil, real = true }); }
            if (WorldKeeper.Instance != null) foreach (var h in WorldKeeper.Instance.held) blips.Add(new Blip { src = h, lat = h.lat, lon = h.lon, alt = h.alt, course = h.course, speed = h.way.magnitude, name = h.name, line = "yours, waiting in the air where you left it", c = Own, real = false });
            if (HighLogic.LoadedSceneIsFlight) foreach (var v in FlightGlobals.Vessels) if (v != null && !v.loaded && v.mainBody == Home && v.altitude < Home.atmosphereDepth && v.vesselType != VesselType.Debris && v.vesselType != VesselType.Flag && v.vesselType != VesselType.SpaceObject && !WorldKeeper.Managed(v.persistentId)) blips.Add(new Blip { src = v, ship = v.Splashed, lat = v.latitude, lon = v.longitude, alt = v.altitude, name = v.vesselName, line = "standing, far away", c = Own });
            if (!sea) return; if (!looked) { looked = true; fleet = AssemblyLoader.loadedAssemblies.Select(a => a.assembly.GetType("ELEFleet.FleetScenario")).FirstOrDefault(t => t != null); } if (fleet == null) return;
            try { const BindingFlags any = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic; var w = fleet.GetField("W", any)?.GetValue(null) ?? fleet.GetProperty("W", any)?.GetValue(null, null); if (w == null || F(w, "groups") is not IEnumerable gs) return; MethodInfo where = null;
                foreach (var g in gs) { bool c = F(g, "civil") is true; if (c ? !civ : !mil) continue; where ??= w.GetType().GetMethods().First(m => m.Name == "Where" && m.GetParameters().Length == 2 && m.GetParameters()[1].ParameterType == typeof(double)); var p = where.Invoke(w, new[] { g, (object)ut }); string to = F(g, "dest") as string; int n = (F(g, "ships") as ICollection)?.Count ?? 1; blips.Add(new Blip { src = g, ship = true, civil = c, lat = Convert.ToDouble(F(p, "lat")), lon = Convert.ToDouble(F(p, "lon")), course = Convert.ToSingle(F(g, "course")), speed = Convert.ToSingle(F(g, "Speed")), name = F(g, "name") as string ?? "Ship", line = $"{(c ? "Merchant" : F(g, "faction") + " navy")}, {n} ship{(n > 1 ? "s" : "")}{(string.IsNullOrEmpty(to) ? "" : ", for " + to)}", c = c ? Ship : Side(F(g, "faction") as string, false), real = F(g, "live") is true }); } }
            catch (Exception e) { fleet = null; Debug.LogWarning("[ELE Traffic] ships not shown: " + e.Message); }
        }
        static float Way(Vessel v) { Vector3 up = v.upAxis, n = Vector3.ProjectOnPlane(v.mainBody.transform.up, up).normalized, e = Vector3.Cross(up, n), s = v.srfSpeed > 2 ? (Vector3)v.srf_velocity : v.ReferenceTransform.up; return Mathf.Repeat(Mathf.Atan2(Vector3.Dot(s, e), Vector3.Dot(s, n)) * Mathf.Rad2Deg, 360); }
        static float Course(double a, double o, double b, double p) { double r = Math.PI / 180, d = (p - o) * r; return Mathf.Repeat((float)(Math.Atan2(Math.Sin(d) * Math.Cos(b * r), Math.Cos(a * r) * Math.Sin(b * r) - Math.Sin(a * r) * Math.Cos(b * r) * Math.Cos(d)) / r), 360); }
        static double Turn(double a, double b) { double d = (b - a) % 360; if (d > 180) d -= 360; if (d < -180) d += 360; return d; }
        void Update() { if ((show || onMap && MapView.MapIsEnabled) && Time.realtimeSinceStartup > at) { at = Time.realtimeSinceStartup + (blips.Count > 150 ? 1f : .5f); Gather(); if (HighLogic.LoadedSceneIsFlight) Borders.Crossing(); } if (chart != null && Home != null) Borders.Tick(Home, chart); Borders.Globe.Show(MapView.MapIsEnabled || HighLogic.LoadedScene == GameScenes.TRACKSTATION); }

        // ---- drawing
        static void Mark(Blip b, Vector2 p, float size)
        {
            var old = GUI.color; var m = GUI.matrix; if (b.src == picked) { GUI.color = new Color(1, 1, 1, .25f); GUI.DrawTexture(new Rect(p.x - 15, p.y - 15, 30, 30), AvionicsDraw.GlowTexture); }
            if (b.ship) { if (AvionicsDraw.Begin()) { AvionicsDraw.Triangle(p, size * .42f, b.course, 1.8f, b.c); AvionicsDraw.End(); } } else { GUIUtility.RotateAroundPivot(b.course, p); GUI.color = new Color(0, 0, 0, .65f); GUI.DrawTexture(new Rect(p.x - size * .5f - 1, p.y - size * .5f - 1, size + 2, size + 2), plane); GUI.color = b.c; GUI.DrawTexture(new Rect(p.x - size * .5f, p.y - size * .5f, size, size), plane); GUI.matrix = m; } GUI.color = old;
        }
        void OnGUI()
        {
            if (Home == null) return; if (onMap && MapView.MapIsEnabled) { if (Event.current.type == EventType.Repaint) OnKspMap(); if (HighLogic.LoadedSceneIsFlight) MapPick(); } if (!show || HighLogic.LoadedSceneIsFlight && !BDArmorySetup.GAME_UI_ENABLED) { Lock(false); return; }
            GUI.skin = ELETheme.Skin; rect = GUI.Window(Id, rect, Window, "Live traffic"); rect.x = Mathf.Clamp(rect.x, 60 - rect.width, Screen.width - 60); rect.y = Mathf.Clamp(rect.y, 0, Screen.height - 40); Lock(rect.Contains(Event.current.mousePosition));
        }
        // ---- a click on a mark of KSP's map opens a little card with the switch button
        static object card; static Vector2 cardAt; static readonly int CardId = "ELETrafficCard".GetHashCode(); Rect cardRect;
        static bool OnScreen(Blip b, out Vector2 p) { p = default; var cam = PlanetariumCamera.Camera; if (cam == null || Home.scaledBody == null) return false; Vector3 s = ScaledSpace.LocalToScaledSpace(Home.GetWorldSurfacePosition(b.lat, b.lon, 0)), c = Home.scaledBody.transform.position; if (Vector3.Dot(s - c, cam.transform.position - s) < 0) return false; var q = cam.WorldToScreenPoint(s); p = new Vector2(q.x, Screen.height - q.y); return q.z > 0; }
        void MapPick()
        {
            var e = Event.current; var b = card == null ? null : blips.Find(q => q.src == card); if (b == null) card = null; else { GUI.skin = ELETheme.Skin; cardRect = new Rect(Mathf.Clamp(cardAt.x + 16, 0, Screen.width - 270), Mathf.Clamp(cardAt.y - 20, 0, Screen.height - 170), 260, 10); cardRect = GUILayout.Window(CardId, cardRect, _ => CardWindow(b), b.name, GUILayout.Width(260)); }
            if (e.type != EventType.MouseDown || e.button != 0 || GUIUtility.hotControl != 0 || card != null && cardRect.Contains(e.mousePosition) || show && rect.Contains(e.mousePosition)) return; Blip best = null; float d = 15 * 15; foreach (var q in blips) if (OnScreen(q, out var p) && (p - e.mousePosition).sqrMagnitude is float r && r < d) { d = r; best = q; } card = best?.src; if (best != null) { cardAt = e.mousePosition; picked = best.src; }
        }
        void CardWindow(Blip b) { GUILayout.Label($"{b.line}\n{(b.ship ? "" : $"{b.alt:0} m, ")}{b.speed:0} m/s, course {b.course:000}"); Take(b); if (GUILayout.Button("Close")) card = null; }
        /// <summary>Take it over, or keep it from being cleared.</summary>
        void Take(Blip b)
        {
            if (!HighLogic.LoadedSceneIsFlight || b.src as Vessel == FlightGlobals.ActiveVessel && b.src is Vessel) return; if (WorldKeeper.Knows(b.src)) { GUI.enabled = WorldKeeper.Can; if (GUILayout.Button("Switch to it")) { card = null; WorldKeeper.Go(b.src); } GUI.enabled = true; }
            var k = WorldKeeper.Instance; if (k != null && b.src is Vessel v && !WorldKeeper.Managed(v.persistentId)) { bool on = k.keep.Contains(v.persistentId); if (GUILayout.Toggle(on, "Keep it (never cleared)") != on) { if (on) k.keep.Remove(v.persistentId); else k.keep.Add(v.persistentId); } }
        }
        void OnKspMap()
        {
            var cam = PlanetariumCamera.Camera; if (cam == null || Home.scaledBody == null || FlightGlobals.currentMainBody != Home && HighLogic.LoadedSceneIsFlight) return; var m = GUI.matrix; GUI.matrix = Matrix4x4.identity; Vector3 c = Home.scaledBody.transform.position; foreach (var b in blips) { Vector3 s = ScaledSpace.LocalToScaledSpace(Home.GetWorldSurfacePosition(b.lat, b.lon, 0)); if (Vector3.Dot(s - c, cam.transform.position - s) < 0) continue; var q = cam.WorldToScreenPoint(s); if (q.z < 0 || b.src is Vessel) continue; Mark(b, new Vector2(q.x, Screen.height - q.y), 13); } GUI.matrix = m;
        }
        void Window(int id)
        {
            if (GUI.Button(new Rect(rect.width - 26, 4, 20, 18), "x")) { show = false; button?.SetFalse(false); }
            GUILayout.BeginArea(new Rect(8, 26, 236, rect.height - 34)); Side(); GUILayout.EndArea(); MapArea(new Rect(250, 26, rect.width - 258, rect.height - 34)); GUI.DragWindow(new Rect(0, 0, rect.width - 30, 24));
        }
        void Side()
        {
            GUILayout.BeginHorizontal(); air = GUILayout.Toggle(air, "Air", GUILayout.Width(100)); sea = GUILayout.Toggle(sea, "Sea", GUILayout.Width(100)); GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); civ = GUILayout.Toggle(civ, "Civil", GUILayout.Width(100)); mil = GUILayout.Toggle(mil, "Military", GUILayout.Width(100)); GUILayout.EndHorizontal(); onMap = GUILayout.Toggle(onMap, "Show on KSP's map too"); Borders.Shown = GUILayout.Toggle(Borders.Shown, "Borders"); GUILayout.BeginHorizontal(); GUILayout.Label("Find", GUILayout.Width(34)); find = GUILayout.TextField(find); GUILayout.EndHorizontal();
            var b = blips.Find(q => q.src == picked); if (b != null) Card(b); scroll = GUILayout.BeginScrollView(scroll, false, true, GUIStyle.none, GUI.skin.verticalScrollbar);
            foreach (var q in blips.Where(q => Hit(q)).OrderByDescending(q => q.real).ThenBy(q => q.name).Take(60)) { GUI.contentColor = q.c; if (GUILayout.Button($"{q.name}{(q.real ? "  near you" : "")}\n<size=10>{q.line}</size>", GUILayout.Width(208))) { picked = q.src; lat = q.lat; lon = q.lon; } GUI.contentColor = Color.white; }
            if (T != null) { GUILayout.Space(8); if (T.news.Count > 0) GUILayout.Label("<b>News</b>"); foreach (var n in T.news.Take(8)) GUILayout.Label("<size=10>" + n + "</size>"); GUILayout.Space(6); T.on = GUILayout.Toggle(T.on, "Air traffic on"); GUILayout.Label($"Civil flights: {T.civil}"); T.civil = (int)GUILayout.HorizontalSlider(T.civil, 0, 150); GUILayout.Label($"Military flights: {T.military}"); T.military = (int)GUILayout.HorizontalSlider(T.military, 0, 60); GUILayout.Label($"Most real planes at once: {T.maxReal}"); T.maxReal = (int)GUILayout.HorizontalSlider(T.maxReal, 0, 8); }
            var wk = WorldKeeper.Instance; if (wk != null) { GUILayout.Space(8); wk.on = GUILayout.Toggle(wk.on, "Clear the world by itself"); GUILayout.Label($"Wreckage after {wk.wreckMinutes:0} min"); wk.wreckMinutes = Mathf.Round(GUILayout.HorizontalSlider(wk.wreckMinutes, 1, 30)); GUILayout.Label($"Unused craft after {wk.craftMinutes:0} min"); wk.craftMinutes = Mathf.Round(GUILayout.HorizontalSlider(wk.craftMinutes, 5, 240) / 5) * 5; }
            GUILayout.EndScrollView();
        }
        static bool Hit(Blip q) => find == "" || (q.name + " " + q.line).IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0;
        void Card(Blip b)
        {
            GUILayout.BeginVertical(GUI.skin.box); GUILayout.Label($"<b>{b.name}</b>\n{b.line}\n{(b.ship ? "" : $"{b.alt:0} m, ")}{b.speed:0} m/s, course {b.course:000}"); var f = b.f; if (f != null && f.type != null) GUILayout.Label($"arrives in {KSPUtil.PrintTimeCompact(Math.Max(0, f.Arrives - Planetarium.GetUniversalTime()), false)}");
            Take(b); if (HighLogic.LoadedSceneIsFlight && FlightGlobals.ActiveVessel != null) { var me = FlightGlobals.ActiveVessel; GUILayout.Label($"{(Home.GetWorldSurfacePosition(b.lat, b.lon, b.alt) - me.CoMD).magnitude / 1000:0.0} km from you, bearing {Course(me.latitude, me.longitude, b.lat, b.lon):000}");
                if (f != null) { if (SmartPilot.Of(me) is SmartPilot p && p.Flies && GUILayout.Button(AirTraffic.Hunting == f ? "Stop intercepting" : "Intercept: my pilot flies there")) { if (AirTraffic.Hunting == f) AirTraffic.Hunting = null; else AirTraffic.Intercept(f); } if (f.Real) { GUILayout.BeginHorizontal(); if (GUILayout.Button("Follow me")) AirTraffic.Order(f, 0); if (GUILayout.Button("Land")) AirTraffic.Order(f, 1); if (GUILayout.Button("Go on")) AirTraffic.Order(f, 2); GUILayout.EndHorizontal(); } } }
            GUILayout.EndVertical();
        }
        void MapArea(Rect m)
        {
            var e = Event.current; double high = span * m.height / m.width; lat = high > 178 ? 0 : Math.Max(-89 + high / 2, Math.Min(89 - high / 2, lat)); Vector2 P(double la, double lo) => new(m.center.x + (float)(Turn(lon, lo) / span * m.width), m.center.y - (float)((la - lat) / span * m.width));
            if (e.type == EventType.Repaint)
            {
                if (chart != null) GUI.DrawTextureWithTexCoords(m, chart, new Rect((float)((lon - span / 2 + 180) / 360), (float)((lat - high / 2 + 90) / 180), (float)(span / 360), (float)(high / 180)), false); else GUI.Box(m, $"Drawing the map: {done * 100:0}%"); GUI.BeginClip(m, Vector2.zero, Vector2.zero, false); Vector2 off = m.position; if (Borders.Shown && Borders.Picture != null) { GUI.DrawTextureWithTexCoords(new Rect(0, 0, m.width, m.height), Borders.Picture, new Rect((float)((lon - span / 2 + 180) / 360), (float)((lat - high / 2 + 90) / 180), (float)(span / 360), (float)(high / 180)), true); foreach (var c in Borders.Countries) { var q = P(c.lat, c.lon) - off; if (c.cells > 0 && q.x > 0 && q.y > 0 && q.x < m.width && q.y < m.height) AvionicsDraw.ShadowLabel(new Rect(q.x - 90, q.y - 24, 180, 18), c.name, AvionicsDraw.Label, Color.Lerp(c.c, Color.white, .45f)); } }
                foreach (var a in Airports.All(Home)) { var q = P(a.lat, a.lon) - off; if (q.x < 0 || q.y < 0 || q.x > m.width || q.y > m.height) continue; if (AvionicsDraw.Begin()) { AvionicsDraw.Circle(q, 4, 1.6f, Color.white, 12); AvionicsDraw.End(); } if (span < 60) AvionicsDraw.ShadowLabel(new Rect(q.x + 6, q.y - 7, 170, 14), a.name, AvionicsDraw.LabelSmall, Color.white); }
                var sel = blips.Find(b => b.src == picked)?.f; if (sel != null && AvionicsDraw.Begin()) { for (int i = 0; i + 1 < sel.pts.Count; i++) { Vector2 a = P(sel.pts[i].x, sel.pts[i].y) - off, b = P(sel.pts[i + 1].x, sel.pts[i + 1].y) - off; if ((a - b).magnitude < m.width) AvionicsDraw.Line(a, b, 1.6f, new Color(1, .5f, .9f, .8f)); } AvionicsDraw.End(); }
                float size = Mathf.Clamp(26 - (float)span * .08f, 13, 24); foreach (var b in blips) { if (!Hit(b)) continue; var q = P(b.lat, b.lon) - off; if (q.x < -10 || q.y < -10 || q.x > m.width + 10 || q.y > m.height + 10) continue; Mark(b, q, b.src == picked ? size * 1.3f : size); if (span < 25 || b.src == picked || b.src is Vessel) AvionicsDraw.ShadowLabel(new Rect(q.x + 10, q.y - 6, 160, 14), b.name, AvionicsDraw.LabelSmall, b.c); }
                GUI.EndClip(); AvionicsDraw.ShadowLabel(new Rect(m.x + 8, m.yMax - 20, 400, 16), $"{blips.Count(b => !b.ship)} aircraft, {blips.Count(b => b.ship)} ships", AvionicsDraw.Label, Color.white);
            }
            if (e.type == EventType.MouseUp) drag = false; if (!m.Contains(e.mousePosition)) return;
            if (e.type == EventType.ScrollWheel) { span = Math.Max(3, Math.Min(300, span * (e.delta.y > 0 ? 1.25 : .8))); e.Use(); }
            else if (e.type == EventType.MouseDown && e.button == 0) { Blip best = null; float d = 16 * 16; foreach (var b in blips) { if (!Hit(b)) continue; float q = (P(b.lat, b.lon) - e.mousePosition).sqrMagnitude; if (q < d) { d = q; best = b; } } if (best != null) picked = best.src; else drag = true; e.Use(); }
            else if (e.type == EventType.MouseDrag && drag) { lon += -e.delta.x / m.width * span; if (lon > 180) lon -= 360; if (lon < -180) lon += 360; lat += e.delta.y / m.width * span; e.Use(); }
        }
    }
    [KSPAddon(KSPAddon.Startup.Flight, false)] public class TrafficMapFlight : TrafficMap { }
    [KSPAddon(KSPAddon.Startup.SpaceCentre, false)] public class TrafficMapCentre : TrafficMap { }
    [KSPAddon(KSPAddon.Startup.TrackingStation, false)] public class TrafficMapTracking : TrafficMap { }
}
