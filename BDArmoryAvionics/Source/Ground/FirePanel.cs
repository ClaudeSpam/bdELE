using System.Collections.Generic;
using System.Linq;
using UnityEngine;

using BDArmory.UI;

namespace BDArmory.Avionics
{
    /// <summary>The artillery computer's window: guns on the left with what they are doing, the target and the kind of fire on the right.</summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class FirePanel : MonoBehaviour
    {
        const int Id = 71730378; static bool show, high, leave, armed; static Rect rect = new(880, 90, 520, 372); static readonly HashSet<Vessel> off = new(); static Vector3d at; static bool has; static string name = ""; static Fires kind = Fires.Effect; static int rounds = 4; Vector2 s1, s2; Rect drawn; float next; readonly Dictionary<Vessel, Lay.Answer> can = new(); static string told = "";
        static Vector3 Point { get { var b = FlightGlobals.currentMainBody; return b.GetWorldSurfacePosition(at.x, at.y, at.z); } }
        public static void Open() => show = true; static Rect seen; public static bool Over(Vector2 m) => show && seen.Contains(m);
        public static void Target(Vector3 p, string n) { var b = FlightGlobals.currentMainBody; b.GetLatLonAlt(p, out double la, out double lo, out double al); at = new Vector3d(la, lo, al); has = true; name = n; show = true; armed = false; told = ""; }
        static List<Vessel> Guns() => GroundForce.Units.Where(u => !u.Gone && u.squad == null && FireComputer.Gun(u.v) != null).Select(u => u.v).ToList();
        void Start() { off.Clear(); has = false; armed = false; }

        void Update()
        {
            if (!show) return; if (has && Time.time > next) { next = Time.time + 1; can.Clear(); foreach (var v in Guns()) can[v] = FireComputer.Check(FireComputer.Gun(v), Point, high); }
            if (!armed || MapView.MapIsEnabled) return; if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) { armed = false; return; } var m = Input.mousePosition; if (!Input.GetMouseButtonUp(0) || drawn.Contains(new Vector2(m.x, Screen.height - m.y))) return;
            if (Physics.Raycast(FlightCamera.fetch.mainCamera.ScreenPointToRay(m), out var h, 40000, (1 << 0) | (1 << 15), QueryTriggerInteraction.Ignore)) Target(h.point, "Picked point");
        }
        void OnGUI()
        {
            if (!show || !BDArmorySetup.GAME_UI_ENABLED || FlightGlobals.ActiveVessel == null) return; rect = AvionicsCore.DrawWindow(Id, rect, Draw, "Artillery computer", ELETheme.Skin); float k = BDArmory.Settings.BDArmorySettings.UI_SCALE_ACTUAL; drawn = seen = new Rect(rect.x, rect.y, rect.width * k, rect.height * k);
            if (has && Event.current.type == EventType.Repaint && !MapView.MapIsEnabled) { var q = FlightCamera.fetch.mainCamera.WorldToScreenPoint(Point); if (q.z > 0) ELETheme.Label(new Rect(q.x - 80, Screen.height - q.y - 9, 160, 18), "+ Target", new GUIStyle(ELETheme.Small) { alignment = TextAnchor.MiddleCenter }, C2UI.LinkWeak); }
        }
        void Draw(int id)
        {
            const float L = 240; if (GUI.Button(new Rect(rect.width - 26, 4, 20, 18), "×", ELETheme.Close)) { show = false; armed = false; } var guns = Guns(); var box = new Rect(10, 30, L - 10, rect.height - 40); GUI.Box(box, "", ELETheme.Skin.box); s1 = GUI.BeginScrollView(box, s1, new Rect(0, 0, box.width - 18, guns.Count * 58 + 4)); float y = 2;
            if (guns.Count == 0) ELETheme.Label(new Rect(8, 8, box.width - 20, 40), "No howitzer or rocket truck here.", ELETheme.Small, ELETheme.Muted);
            foreach (var v in guns)
            {
                var g = FireComputer.Gun(v); bool on = !off.Contains(v); var r = new Rect(2, y, box.width - 22, 56); if (GUI.Button(r, "", GUIStyle.none)) { if (on) off.Add(v); else off.Remove(v); } if (on) ELETheme.Fill(r, new Color(ELETheme.Accent.r, ELETheme.Accent.g, ELETheme.Accent.b, .16f)); ELETheme.Label(new Rect(8, y + 2, r.width - 12, 18), v.vesselName, ELETheme.Body, on ? ELETheme.Text : ELETheme.Muted);
                string lay = !has ? "no target" : !can.TryGetValue(v, out var a) ? "" : !a.ok ? "out of reach" : $"{(Point - v.CoM).magnitude / 1000:0.0} km, {a.time:0} s flight, barrel {a.up:0}°"; ELETheme.Label(new Rect(8, y + 19, r.width - 12, 17), lay, ELETheme.Small, lay == "out of reach" ? C2UI.LinkLost : ELETheme.Muted); ELETheme.Label(new Rect(8, y + 36, r.width - 12, 17), FireComputer.Jobs.TryGetValue(g, out var j) ? j.state : "free", ELETheme.Small, j != null && !j.ended ? C2UI.LinkWeak : ELETheme.Muted); y += 58;
            }
            GUI.EndScrollView(); float x = L + 8, w = rect.width - x - 10; ELETheme.Label(new Rect(x, 30, w, 18), armed ? "Click the ground. Right click cancels." : has ? $"Target: {name}" : "No target yet", ELETheme.Body, armed ? ELETheme.Accent : ELETheme.Text);
            if (GUI.Button(new Rect(x, 52, w, 24), "Pick on the ground", armed ? ELETheme.Selected : ELETheme.Button)) armed = !armed; var foes = GroundForce.Foes.Where(f => f != null).ToList(); var fb = new Rect(x, 80, w, 72); GUI.Box(fb, "", ELETheme.Skin.box); s2 = GUI.BeginScrollView(fb, s2, new Rect(0, 0, w - 18, foes.Count * 24 + 2)); y = 1; if (foes.Count == 0) ELETheme.Label(new Rect(6, 4, w - 20, 18), "Nobody has been spotted.", ELETheme.Small, ELETheme.Muted);
            foreach (var f in foes) { if (GUI.Button(new Rect(1, y, w - 20, 22), f.vesselName, ELETheme.Button)) Target(f.CoM, f.vesselName); y += 24; } GUI.EndScrollView();
            float q = (w - 5) / 2; void K(int i, string s, Fires f) { if (GUI.Button(new Rect(x + i % 2 * (q + 5), 158 + i / 2 * 26, q, 23), s, kind == f ? ELETheme.Selected : ELETheme.Button)) kind = f; } K(0, "One round", Fires.One); K(1, "Several rounds", Fires.Effect); K(2, "Land together", Fires.Together); if (GUI.Button(new Rect(x + q + 5, 184, q, 23), "Steep path", high ? ELETheme.Selected : ELETheme.Button)) { high = !high; next = 0; }
            ELETheme.Label(new Rect(x, 213, 110, 20), kind == Fires.One ? "1 round each" : $"{rounds} rounds each", ELETheme.Small, ELETheme.Text); if (GUI.Button(new Rect(x + 112, 212, 26, 22), "-", ELETheme.Button)) rounds = Mathf.Max(1, rounds - 1); if (GUI.Button(new Rect(x + 141, 212, 26, 22), "+", ELETheme.Button)) rounds = Mathf.Min(12, rounds + 1); if (GUI.Button(new Rect(x, 238, w, 23), "Drive off afterwards", leave ? ELETheme.Selected : ELETheme.Button)) leave = !leave;
            var use = guns.Where(v => !off.Contains(v)).ToList(); GUI.enabled = has && use.Count > 0; if (GUI.Button(new Rect(x, 266, q, 28), "Fire", ELETheme.Button)) { int n = FireComputer.Order(use, Point, kind, rounds, high, leave); told = n == 0 ? "No gun can reach it" : n < use.Count ? $"{n} of {use.Count} can reach it" : ""; } GUI.enabled = FireComputer.Jobs.Count > 0; if (GUI.Button(new Rect(x + q + 5, 266, q, 28), "Stop", ELETheme.Button)) foreach (var g in FireComputer.Jobs.Keys.ToList()) FireComputer.Stop(g);
            GUI.enabled = true; ELETheme.Label(new Rect(x, 299, w, 18), told != "" ? told : "Move the aim 50 m", ELETheme.Small, told != "" ? C2UI.LinkWeak : ELETheme.Muted); float d = (w - 15) / 4; var st = new[] { ("North", 50, 0), ("South", -50, 0), ("East", 0, 50), ("West", 0, -50) }; for (int i = 0; i < 4; i++) { GUI.enabled = has; if (GUI.Button(new Rect(x + i * (d + 5), 320, d, 23), st[i].Item1, ELETheme.Button)) { FireComputer.Adjust(st[i].Item2, st[i].Item3); var p = Point; Vector3 up = FlightGlobals.getUpAxis(p), n = Soldier.North(up); var b = FlightGlobals.currentMainBody; b.GetLatLonAlt(p + n * st[i].Item2 + Vector3.Cross(up, n) * st[i].Item3, out double la, out double lo, out _); at = new Vector3d(la, lo, System.Math.Max(0, b.TerrainAltitude(la, lo))); next = 0; } } GUI.enabled = true; GUI.DragWindow(new Rect(0, 0, rect.width - 30, 26));
        }
    }
}
