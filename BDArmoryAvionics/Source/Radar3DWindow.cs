using System.Collections.Generic;
using UnityEngine;

using BDArmory.Extensions;
using BDArmory.Radar;
using BDArmory.UI;
using BDArmory.Utils;

namespace BDArmory.Avionics
{
    /// <summary>
    /// 3D radar: a tilted disc at the centre aircraft's altitude, with every contact on a stalk that shows how far above or below it is.
    /// Range and height scale fit themselves to the situation. A list beside the scope names every contact and explains the selected one.
    /// Click selects, double-click locks, right-click centres, drag turns the view, scroll zooms.
    /// </summary>
    public static class Radar3DWindow
    {
        public const int WindowID = 71730301;
        const float PanelW = 204, MinW = 470, MinH = 380, RowH = 32, CardH = 148;

        static bool mouseDownInScope, dragging, doubleClick, optionsOpen;
        static Vector2 dragStart, lastMouse, listScroll;
        static readonly List<(Vector2 pos, string key)> picks = new();
        static readonly Vector2[] ring = new Vector2[65];

        // View, eased towards the settings so changes can be followed by eye
        static float viewRange = 20000, viewYaw, viewElev = 30, viewAlt = 1;
        static Vector2 center;
        static float pxPerMeter, sinE, cosE, sinY, cosY;
        static Vector3 fwd, up, right, origin, bodyPos;
        static double bodyRadius;
        static float originAlt;

        static string centerKey;   // null = own ship, else a contact or group key
        static readonly Dictionary<string, List<Vector3>> trails = new();   // one position a second, relative to the planet
        static float nextTrail;
        const int TrailPoints = 30;
        static readonly Vector2[] trailPts = new Vector2[TrailPoints + 1];
        const float GroupLinkM = 6000f;

        /// <summary>A formation: aircraft of one side flying close together.</summary>
        class Group { public List<Contact> members = new(); public Vector3 centre, velocity; public float spread; public double altMin, altMax; public IFF iff; public string Key => "grp:" + members[0].Key; }
        static readonly List<Group> groups = new();

        static void BuildGroups()
        {
            groups.Clear();
            var pool = new List<Contact>();
            foreach (var c in AvionicsContacts.Contacts)
                if (!c.IsGPS && !c.isMissile && ShowOnScope(c) && (c.iff == IFF.Hostile || c.iff == IFF.Unknown)) pool.Add(c);
            while (pool.Count > 0)
            {
                var g = new Group(); g.members.Add(pool[0]); pool.RemoveAt(0);
                for (int i = 0; i < g.members.Count; i++)
                    for (int j = pool.Count - 1; j >= 0; j--)
                        if (pool[j].iff == g.members[0].iff && (pool[j].position - g.members[i].position).sqrMagnitude < GroupLinkM * GroupLinkM) { g.members.Add(pool[j]); pool.RemoveAt(j); }
                if (g.members.Count < 2) continue;
                g.members.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key)); // stable key while the group holds together
                g.iff = g.members[0].iff; g.altMin = double.MaxValue; g.altMax = double.MinValue;
                foreach (var m in g.members) { g.centre += m.position; g.velocity += m.velocity; g.altMin = System.Math.Min(g.altMin, m.altitude); g.altMax = System.Math.Max(g.altMax, m.altitude); }
                g.centre /= g.members.Count; g.velocity /= g.members.Count;
                foreach (var m in g.members) g.spread = Mathf.Max(g.spread, (m.position - g.centre).magnitude);
                groups.Add(g);
            }
        }

        static Group GroupOf(string key)
        {
            foreach (var g in groups) { if (g.Key == key) return g; foreach (var m in g.members) if (m.Key == key) return g; }
            return null;
        }

        /// <summary>Time for own ship at its current speed to meet a target flying straight (|P + V t| = s t); -1 if it can't.</summary>
        static float InterceptTime(Vector3 rel, Vector3 vel, float speed)
        {
            float a = vel.sqrMagnitude - speed * speed, b = 2 * Vector3.Dot(rel, vel), c = rel.sqrMagnitude;
            if (Mathf.Abs(a) < 1e-3f) return b < 0 ? -c / b : -1;
            float d = b * b - 4 * a * c;
            if (d < 0) return -1;
            float sq = Mathf.Sqrt(d), t1 = (-b - sq) / (2 * a), t2 = (-b + sq) / (2 * a);
            float t = Mathf.Min(t1, t2) > 0 ? Mathf.Min(t1, t2) : Mathf.Max(t1, t2);
            return t > 0 ? t : -1;
        }

        static float Range => AvionicsSettings.Radar3DRanges[AvionicsSettings.Radar3DRangeIndex];

        // ================================================================ window

        public static void Draw(int id)
        {
            ref var rect = ref AvionicsSettings.Radar3DRect;
            if (rect.width < MinW || rect.height < MinH) rect.size = new Vector2(Mathf.Max(rect.width, MinW), Mathf.Max(rect.height, MinH));
            if (GUI.Button(new Rect(rect.width - 20, 2, 18, 18), " X", ELETheme.Close)) { AvionicsSettings.ShowRadar3D = false; return; }

            bool panel = AvionicsSettings.Radar3DPanel;
            Rect scope = new(6, 52, rect.width - 12 - (panel ? PanelW + 6 : 0), rect.height - 74);
            Rect options = new(Mathf.Max(6, scope.xMax - 216), 50, 216, 256);

            Toolbar(rect.width);
            if (centerKey != null && Find(centerKey) == null && GroupOf(centerKey) == null) centerKey = null; // lost track: back to own ship
            TargetListWindow.DrawResizeHandle(ref AvionicsSettings.Radar3DRect, MinW, MinH);
            HandleInput(scope, optionsOpen ? options : default);
            DrawScope(scope);
            if (panel) Panel(new Rect(scope.xMax + 6, scope.y, PanelW, scope.height));
            Label(new Rect(8, rect.height - 19, rect.width - 40, 16), "Click select   Double-click lock   Right-click centre   Drag turn   Scroll zoom", ELETheme.Small, ELETheme.Muted);
            if (optionsOpen) Options(options);
            GUIUtils.DragWindow();
        }

        static bool Btn(Rect r, string text, bool on) => GUI.Button(r, text, on ? ELETheme.Selected : ELETheme.Button);

        static void Toolbar(float width)
        {
            float x = 6, y = 27; const float h = 21;
            if (Btn(new Rect(x, y, 22, h), "–", false)) Zoom(-1);
            Label(new Rect(x + 23, y, 52, h), AvionicsDraw.FormatRange(Range).Replace(".0", ""), AvionicsDraw.LabelCenter, ELETheme.Text, 3);
            if (Btn(new Rect(x + 76, y, 22, h), "+", false)) Zoom(1);
            if (Btn(new Rect(x + 101, y, 42, h), "Auto", AvionicsSettings.Radar3DAuto)) AvionicsSettings.Radar3DAuto = !AvionicsSettings.Radar3DAuto;
            x += 153;
            float e = AvionicsSettings.Radar3DElevation; bool turned = Mathf.Abs(Mathf.DeltaAngle(AvionicsSettings.Radar3DYaw, 0)) > 1;
            if (Btn(new Rect(x, y, 34, h), "3D", !turned && Mathf.Abs(e - 30) < 1)) View(30);
            if (Btn(new Rect(x + 35, y, 34, h), "Top", !turned && e > 89)) View(90);
            if (Btn(new Rect(x + 70, y, 38, h), "Side", !turned && e < 1)) View(0);
            float r = width - 6;
            if (Btn(new Rect(r - 42, y, 42, h), "List", AvionicsSettings.Radar3DPanel)) AvionicsSettings.Radar3DPanel = !AvionicsSettings.Radar3DPanel;
            if (Btn(new Rect(r - 108, y, 63, h), "Options", optionsOpen)) optionsOpen = !optionsOpen;
            x += 118;
            if (centerKey != null && r - 116 - x > 40 && Btn(new Rect(x, y, Mathf.Min(88, r - 116 - x), h), "Back to me", false)) centerKey = null;
        }

        static void View(float elevation) { AvionicsSettings.Radar3DYaw = 0; AvionicsSettings.Radar3DElevation = elevation; }

        static void Zoom(int step)
        {
            AvionicsSettings.Radar3DAuto = false;
            AvionicsSettings.Radar3DRangeIndex = Mathf.Clamp(AvionicsSettings.Radar3DRangeIndex + step, 0, AvionicsSettings.Radar3DRanges.Length - 1);
        }

        static void Options(Rect r)
        {
            ELETheme.Fill(r, new Color(ELETheme.Panel.r, ELETheme.Panel.g, ELETheme.Panel.b, 1f));
            GUI.Box(r, GUIContent.none, ELETheme.Card);
            float y = r.y + 6;
            void Row(ref bool v, string text)
            {
                var row = new Rect(r.x + 4, y, r.width - 8, 22);
                if (GUI.Button(row, text, ELETheme.Row)) v = !v;
                ELETheme.Pill(row, v);
                y += 22;
            }
            Row(ref AvionicsSettings.Radar3DShowTeam, "Contacts from teammates");
            Row(ref AvionicsSettings.Radar3DShowIRST, "Infrared contacts");
            Row(ref AvionicsSettings.Radar3DShowThreats, "Threat directions");
            Row(ref AvionicsSettings.Radar3DTrails, "Trails");
            Row(ref AvionicsSettings.Radar3DPredict, "Where they will be in 30 s");
            Row(ref AvionicsSettings.Radar3DGroups, "Outline formations");
            Row(ref AvionicsSettings.Radar3DIntercept, "Course to meet the selected one");
            Row(ref AvionicsSettings.Radar3DShowDebris, "Fresh wreckage");
            Row(ref AvionicsSettings.WorldContactMarkers, "Markers in the game view");
            Row(ref AvionicsSettings.Radar3DNorthUp, "North up (off: my heading up)");
            Row(ref AvionicsSettings.Radar3DAutoHeight, "Stretch height to fit");
        }

        // ================================================================ contact list

        static int Rank(Contact c) => c.isMissile && c.iff != IFF.Friendly ? 0 : c.iff == IFF.Hostile ? 1 : c.iff == IFF.Unknown && !c.IsGPS ? 2 : c.iff == IFF.Friendly && !c.isMissile ? 3 : c.IsGPS ? 4 : 5;
        static readonly List<Contact> listed = new();

        static void Panel(Rect r)
        {
            // Layout and Repaint must see the same rows, so the list is only rebuilt on Layout.
            if (Event.current.type == EventType.Layout)
            {
                listed.Clear();
                foreach (var c in AvionicsContacts.Contacts) if (ShowOnScope(c)) listed.Add(c);
                listed.Sort((a, b) => { int d = Rank(a) - Rank(b); return d != 0 ? d : a.range.CompareTo(b.range); });
            }
            var sel = AvionicsContacts.Selected;
            Rect list = new(r.x, r.y, r.width, r.height - (sel != null ? CardH + 6 : 0));
            GUI.Box(list, GUIContent.none, ELETheme.Card);
            if (listed.Count == 0) Label(new Rect(list.x + 10, list.y + 8, list.width - 20, 18), "No contacts", ELETheme.Small, ELETheme.Muted);

            Rect view = new(0, 0, list.width - (listed.Count * RowH > list.height - 4 ? 22 : 4), listed.Count * RowH);
            listScroll = GUI.BeginScrollView(new Rect(list.x + 2, list.y + 2, list.width - 4, list.height - 4), listScroll, view);
            for (int i = 0; i < listed.Count; i++)
            {
                var c = listed[i];
                var row = new Rect(0, i * RowH, view.width, RowH);
                bool isSel = c.Key == AvionicsContacts.SelectedKey;
                if (isSel) ELETheme.Fill(row, new Color(1, 1, 1, 0.09f));
                ELETheme.Fill(new Rect(0, row.y + 3, 3, RowH - 6), c.IFFColor);
                var e = Event.current;
                int button = e.button, clicks = e.clickCount;
                if (GUI.Button(row, GUIContent.none, ELETheme.Row))
                {
                    if (button == 1) centerKey = centerKey == c.Key ? null : c.Key;
                    else if (clicks == 2) AvionicsContacts.Lock(c);
                    else AvionicsContacts.Select(c);
                }
                Label(new Rect(9, row.y + 2, view.width - 74, 15), Trim(c.name, 20), ELETheme.Body, isSel ? Color.white : ELETheme.Text);
                Label(new Rect(view.width - 64, row.y + 2, 60, 15), AvionicsDraw.FormatRange(c.range), AvionicsDraw.LabelRight, ELETheme.Text);
                string what = c.radarLocked ? "LOCKED" : c.IsGPS ? "GPS point" : c.isMissile ? "Missile" : c.iff switch { IFF.Hostile => "Hostile", IFF.Friendly => "Friendly", IFF.Neutral => "Neutral", _ => "Unknown" };
                Label(new Rect(9, row.y + 16, 80, 14), what, ELETheme.Small, c.radarLocked ? AvionicsDraw.LockBox : c.IFFColor);
                Label(new Rect(view.width - 114, row.y + 16, 110, 14), c.IsGPS ? "" : Relative(c), AvionicsDraw.LabelRight, ELETheme.Muted);
            }
            GUI.EndScrollView();
            if (sel != null) Card(new Rect(r.x, r.yMax - CardH, r.width, CardH), sel);
        }

        static string Relative(Contact c)
        {
            float d = (float)(c.altitude - AvionicsContacts.Own.altitude);
            return Mathf.Abs(d) < 150 ? "level" : $"{AvionicsDraw.FormatRange(Mathf.Abs(d))} {(d > 0 ? "above" : "below")}";
        }

        static void Card(Rect r, Contact c)
        {
            var own = AvionicsContacts.Own;
            if (own == null) return;
            GUI.Box(r, GUIContent.none, ELETheme.Card);
            Vector3 upO = (Vector3)own.upAxis, to = c.position - (Vector3)own.CoM, flat = Vector3.ProjectOnPlane(to, upO);
            Vector3 north = VectorUtils.GetNorthVector(own.CoM, own.mainBody);
            float brg = Mathf.Repeat(Vector3.SignedAngle(north, flat, upO), 360);
            float y = r.y + 5;
            void Line(string a, string b) { Label(new Rect(r.x + 8, y, 62, 15), a, ELETheme.Small, ELETheme.Muted); Label(new Rect(r.x + 62, y, r.width - 68, 15), b, ELETheme.Body, ELETheme.Text); y += 15; }
            Label(new Rect(r.x + 8, y, r.width - 16, 16), Trim(c.name, 28), ELETheme.Body, c.IFFColor); y += 17;
            Line("Bearing", $"{brg:000}°, {AvionicsDraw.FormatRange(c.range)}");
            Line("Altitude", c.IsGPS ? AvionicsDraw.FormatRange((float)c.altitude) : $"{AvionicsDraw.FormatRange((float)c.altitude)}, {Relative(c)}");
            if (!c.IsGPS)
            {
                float a = c.velocity.sqrMagnitude > 25 ? Vector3.Angle(Vector3.ProjectOnPlane(c.velocity, upO), -flat) : -1; // 0 = straight at us
                Line("Speed", $"{c.velocity.magnitude:0} m/s");
                Line("Flying", a < 0 ? "stationary" : a < 45 ? "toward you" : a > 135 ? "away from you" : "across your nose");
                string meet = "";
                if (AvionicsSettings.Radar3DIntercept && own.srfSpeed > 20)
                {
                    float t = InterceptTime(to, c.velocity, (float)own.srfSpeed);
                    if (t > 0 && t < 900)
                    {
                        Vector3 h = Vector3.ProjectOnPlane(to + c.velocity * t, upO);
                        meet = $"steer {Mathf.Repeat(Vector3.SignedAngle(north, h, upO), 360):000}°, {t:0} s";
                    }
                    else meet = "can't catch it";
                }
                Line("To meet", meet.Length > 0 ? meet : "-");
            }
            float w = (r.width - 16) / 3f, by = r.yMax - 25;
            if (Btn(new Rect(r.x + 5, by, w, 20), c.IsGPS ? "Target" : c.radarLocked ? "Unlock" : "Lock", c.radarLocked)) { if (c.radarLocked) AvionicsContacts.Unlock(c); else AvionicsContacts.Lock(c); }
            if (Btn(new Rect(r.x + 8 + w, by, w, 20), "Centre", centerKey == c.Key)) centerKey = centerKey == c.Key ? null : c.Key;
            if (Btn(new Rect(r.x + 11 + 2 * w, by, w, 20), "Camera", false)) AvionicsContacts.SlewCamera(c);
        }

        // ================================================================ mouse

        static void HandleInput(Rect scope, Rect blocked)
        {
            var e = Event.current;
            bool over = scope.Contains(e.mousePosition) && !blocked.Contains(e.mousePosition);
            if (e.type == EventType.MouseDown && e.button == 1 && over)
            {
                string k = PickKey(e.mousePosition);
                centerKey = k != null && k != "own" && k != centerKey ? k : null; // again, or empty space: own ship
                e.Use();
            }
            else if (e.type == EventType.MouseDown && e.button == 0 && over)
            {
                mouseDownInScope = true; dragging = false; doubleClick = e.clickCount == 2;
                dragStart = lastMouse = e.mousePosition;
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && mouseDownInScope)
            {
                if (!dragging && (e.mousePosition - dragStart).sqrMagnitude > 25) dragging = true;
                if (dragging)
                {
                    Vector2 d = e.mousePosition - lastMouse;
                    AvionicsSettings.Radar3DYaw = Mathf.Repeat(AvionicsSettings.Radar3DYaw + d.x * 0.4f, 360);
                    AvionicsSettings.Radar3DElevation = Mathf.Clamp(AvionicsSettings.Radar3DElevation + d.y * 0.3f, 0, 90);
                    viewYaw = AvionicsSettings.Radar3DYaw; viewElev = AvionicsSettings.Radar3DElevation; // follow the hand exactly
                }
                lastMouse = e.mousePosition;
                e.Use();
            }
            else if (e.type == EventType.MouseUp && mouseDownInScope)
            {
                if (!dragging)
                {
                    var c = Find(PickKey(e.mousePosition));
                    if (c != null) { if (doubleClick) AvionicsContacts.Lock(c); else AvionicsContacts.Select(c); }
                }
                mouseDownInScope = dragging = false;
                e.Use();
            }
            else if (e.type == EventType.ScrollWheel && over) { Zoom(e.delta.y > 0 ? 1 : -1); e.Use(); }
        }

        /// <summary>Called by the core addon when the mouse button is released outside the window.</summary>
        public static void CancelDrag() { mouseDownInScope = false; dragging = false; }

        static string PickKey(Vector2 mouse)
        {
            float best = 20 * 20; string key = null;
            foreach (var p in picks) { float d = (p.pos - mouse).sqrMagnitude; if (d < best) { best = d; key = p.key; } }
            return key;
        }

        static Contact Find(string key)
        {
            if (key == null) return null;
            foreach (var c in AvionicsContacts.Contacts) if (c.Key == key) return c;
            return null;
        }

        // ---- Debris ages: only debris that appears after the scene loads is shown, for DebrisShowTime seconds ----
        const float DebrisShowTime = 5f, DebrisFadeTime = 2f, DebrisBurstTime = 0.7f;
        static readonly Dictionary<uint, float> debrisSeen = new(); // persistentId -> time first seen (-inf = was already there)
        static float lastLevelTime = float.MaxValue;
        static bool baselined;

        static void UpdateDebrisAges()
        {
            // New scene (or reload): forget everything and treat the debris already lying around as old.
            if (Time.timeSinceLevelLoad < lastLevelTime) { debrisSeen.Clear(); baselined = false; }
            lastLevelTime = Time.timeSinceLevelLoad;
            foreach (var v in FlightGlobals.Vessels)
            {
                if (v == null || v.vesselType != VesselType.Debris || debrisSeen.ContainsKey(v.persistentId)) continue;
                debrisSeen[v.persistentId] = baselined ? Time.time : float.NegativeInfinity;
            }
            baselined = true;
        }


        static void UpdateTrails(Vessel own)
        {
            if (Time.time < nextTrail) return;
            nextTrail = Time.time + 1f;
            Vector3 body = own.mainBody.position;
            var live = new HashSet<string>();
            void Add(string k, Vector3 pos)
            {
                live.Add(k);
                if (!trails.TryGetValue(k, out var l)) trails[k] = l = new List<Vector3>();
                l.Add(pos - body);
                if (l.Count > TrailPoints) l.RemoveAt(0);
            }
            foreach (var c in AvionicsContacts.Contacts) if (!c.IsGPS) Add(c.Key, c.position);
            Add("own", own.CoM);
            var dead = new List<string>();
            foreach (var k in trails.Keys) if (!live.Contains(k)) dead.Add(k);
            foreach (var k in dead) trails.Remove(k);
        }

        static void DrawTrail(string key, Color col)
        {
            if (!trails.TryGetValue(key, out var l) || l.Count < 2) return;
            int n = 0;
            for (int i = 0; i < l.Count; i++) trailPts[n++] = Project(Loc(l[i] + bodyPos));
            for (int i = 1; i < n; i++) CLine(trailPts[i - 1], trailPts[i], 1, new Color(col.r, col.g, col.b, col.a * i / n));
        }

        /// <summary>Selected missile's max range against the selected contact, as a dashed ring around own ship.</summary>
        static void DrawRmaxRing(Vessel own, Vector3 ownLocal)
        {
            var wm = AvionicsContacts.WM;
            var m = wm != null ? wm.CurrentMissile : null;
            var c = AvionicsContacts.Selected;
            if (m == null || c == null || c.IsGPS) return;
            var est = MissileEstimator.Estimate(m, own.CoM, own.Velocity(), c.position, c.velocity, withMaxRange: true, targetId: c.vessel != null ? c.vessel.persistentId : 0);
            if (!est.valid || est.maxRange <= 0) return;
            Color col = est.canReach ? AvionicsDraw.Friendly : AvionicsDraw.Unknown;
            col.a = 0.6f;
            for (int i = 0; i <= 64; i++)
            {
                float t = i * Mathf.PI * 2 / 64;
                ring[i] = Project(new Vector3(ownLocal.x + Mathf.Cos(t) * est.maxRange, 0, ownLocal.z + Mathf.Sin(t) * est.maxRange));
            }
            for (int i = 0; i < 64; i += 2) CLine(ring[i], ring[i + 1], 1.5f, col);
        }


        // ================================================================ projection

        // Everything drawn on the scope is clipped to it.
        static Rect clip;
        static bool Edge(float p, float q, ref float t0, ref float t1)
        {
            if (Mathf.Abs(p) < 1e-6f) return q >= 0;
            float r = q / p;
            if (p < 0) { if (r > t1) return false; if (r > t0) t0 = r; }
            else { if (r < t0) return false; if (r < t1) t1 = r; }
            return true;
        }
        static bool Clip(ref Vector2 a, ref Vector2 b)
        {
            float t0 = 0, t1 = 1; Vector2 d = b - a;
            if (!Edge(-d.x, a.x - clip.xMin, ref t0, ref t1) || !Edge(d.x, clip.xMax - a.x, ref t0, ref t1)
                || !Edge(-d.y, a.y - clip.yMin, ref t0, ref t1) || !Edge(d.y, clip.yMax - a.y, ref t0, ref t1)) return false;
            Vector2 a0 = a; a = a0 + d * t0; b = a0 + d * t1;
            return true;
        }
        static void CLine(Vector2 a, Vector2 b, float w, Color c) { if (Clip(ref a, ref b)) AvionicsDraw.Line(a, b, w, c); }
        static void CDashed(Vector2 a, Vector2 b, float w, Color c, float dash = 4, float gap = 4) { if (Clip(ref a, ref b)) AvionicsDraw.DashedLine(a, b, w, c, dash, gap); }
        static void CRing(float x, float z, float r, float w, Color c, int n = 64, bool dashed = false)
        {
            for (int i = 0; i <= n; i++) { float t = i * Mathf.PI * 2 / n; ring[i] = Project(new Vector3(x + Mathf.Cos(t) * r, 0, z + Mathf.Sin(t) * r)); }
            for (int i = 0; i < n; i += dashed ? 2 : 1) CLine(ring[i], ring[i + 1], w, c);
        }

        static Vector2 Project(Vector3 local)
        {
            float xr = local.x * cosY - local.z * sinY, zr = local.x * sinY + local.z * cosY;
            return new Vector2(center.x + xr * pxPerMeter, center.y - (zr * sinE + local.y * viewAlt * cosE) * pxPerMeter);
        }

        static Vector3 ToLocal(Vector3 dir) => new(Vector3.Dot(dir, right), Vector3.Dot(dir, up), Vector3.Dot(dir, fwd));

        /// <summary>World position to scope position. Height is the difference in altitude, so the planet's curve doesn't make far contacts look low.</summary>
        static Vector3 Loc(Vector3 world)
        {
            var l = ToLocal(world - origin);
            l.y = (float)((world - bodyPos).magnitude - bodyRadius) - originAlt;
            return l;
        }

        static float Flat(Vector3 l) => Mathf.Sqrt(l.x * l.x + l.z * l.z);

        // ================================================================ labels

        static readonly List<Rect> used = new();
        static bool Free(Rect r)
        {
            if (r.xMin < clip.xMin || r.xMax > clip.xMax || r.yMin < clip.yMin || r.yMax > clip.yMax) return false;
            foreach (var u in used) if (u.Overlaps(r)) return false;
            return true;
        }

        /// <summary>Puts a label beside a point where it covers nothing else. A label that must show takes the best spot anyway.</summary>
        static bool Place(Vector2 p, string a, string b, Color col, bool must, float gap = 12)
        {
            var st = AvionicsDraw.Label;
            float w = st.CalcSize(new GUIContent(a)).x, h = b == null ? 14 : 27;
            if (b != null) w = Mathf.Max(w, st.CalcSize(new GUIContent(b)).x);
            w += 2;
            Rect r = default; bool ok = false;
            for (int i = 0; i < 6 && !ok; i++)
            {
                r = i switch
                {
                    0 => new Rect(p.x + gap, p.y - h / 2, w, h), 1 => new Rect(p.x - gap - w, p.y - h / 2, w, h),
                    2 => new Rect(p.x + gap, p.y - h - 4, w, h), 3 => new Rect(p.x + gap, p.y + 4, w, h),
                    4 => new Rect(p.x - w / 2, p.y - gap - h, w, h), _ => new Rect(p.x - w / 2, p.y + gap, w, h),
                };
                ok = Free(r);
            }
            if (!ok)
            {
                if (!must) return false;
                r = new Rect(Mathf.Clamp(p.x + gap, clip.xMin + 2, clip.xMax - w - 2), Mathf.Clamp(p.y - h / 2, clip.yMin + 2, clip.yMax - h - 2), w, h);
            }
            used.Add(r);
            AvionicsDraw.ShadowLabel(new Rect(r.x, r.y, w, 14), a, st, col);
            if (b != null) AvionicsDraw.ShadowLabel(new Rect(r.x, r.y + 13, w, 14), b, st, ELETheme.Text);
            return true;
        }

        static void Label(Rect r, string text, GUIStyle style, Color c, float dy = 0) { r.y += dy; AvionicsDraw.ColorLabel(r, text, style, c); }
        static string Trim(string s, int n) => s == null ? "" : s.Length <= n ? s : s.Substring(0, n - 8) + "…" + s.Substring(s.Length - 7); // keep the end: that is where numbers are

        // ================================================================ scope

        /// <summary>Range that holds the selected contact and the nearest few that matter; keeps the current step until it is clearly wrong.</summary>
        static void AutoRange()
        {
            if (!AvionicsSettings.Radar3DAuto || dragging) return;
            float need = 0; int n = 0;
            foreach (var c in AvionicsContacts.Contacts) // nearest first
            {
                if (!ShowOnScope(c)) continue;
                bool sel = c.Key == AvionicsContacts.SelectedKey;
                if (!sel && (c.IsGPS || c.iff == IFF.Friendly || n >= 6)) continue;
                n++;
                need = Mathf.Max(need, Flat(Loc(c.position)));
            }
            var steps = AvionicsSettings.Radar3DRanges;
            int want = 0;
            if (n == 0) want = 3; else while (want < steps.Length - 1 && steps[want] < need * 1.1f) want++;
            int now = AvionicsSettings.Radar3DRangeIndex;
            if (want > now || n == 0 || need * 1.35f < steps[Mathf.Max(0, now - 1)]) AvionicsSettings.Radar3DRangeIndex = want;
        }

        static void DrawScope(Rect scope)
        {
            if (Event.current.type != EventType.Repaint) return;
            var own = AvionicsContacts.Own;
            picks.Clear(); used.Clear();
            clip = scope;
            if (!AvionicsDraw.Begin()) return;
            AvionicsDraw.FilledRect(scope, new Color(0.02f, 0.03f, 0.036f, 0.96f));
            if (own == null || AvionicsContacts.WM == null)
            {
                AvionicsDraw.End();
                Label(new Rect(scope.x, scope.center.y - 8, scope.width, 20), "This craft has no weapon manager", AvionicsDraw.LabelCenter, ELETheme.Muted);
                return;
            }

            // ---- Centre and orientation
            UpdateTrails(own);
            BuildGroups();
            var cc = Find(centerKey);
            var cg = cc == null ? GroupOf(centerKey) : null;
            if (cg != null) centerKey = cg.Key; // the lead can change as members come and go
            bodyPos = own.mainBody.position; bodyRadius = own.mainBody.Radius;
            origin = cg != null ? cg.centre : cc != null ? cc.position : (Vector3)own.CoM;
            originAlt = (float)((origin - bodyPos).magnitude - bodyRadius);
            up = (origin - bodyPos).normalized;
            Vector3 north = Vector3.ProjectOnPlane(VectorUtils.GetNorthVector(origin, own.mainBody), up).normalized;
            Vector3 heading = Vector3.ProjectOnPlane(cg != null ? cg.velocity : cc != null ? cc.velocity : own.ReferenceTransform.up, up);
            if (heading.sqrMagnitude < 1e-3f && cc == null && cg == null) heading = Vector3.ProjectOnPlane(-own.ReferenceTransform.forward, up);
            heading = heading.sqrMagnitude < 1e-3f ? north : heading.normalized;
            fwd = AvionicsSettings.Radar3DNorthUp ? north : heading;
            right = Vector3.Cross(up, fwd).normalized;

            AutoRange();
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 9f);
            viewRange = Mathf.Lerp(viewRange, Range, k);
            viewYaw = Mathf.LerpAngle(viewYaw, AvionicsSettings.Radar3DYaw, k);
            viewElev = Mathf.Lerp(viewElev, AvionicsSettings.Radar3DElevation, k);
            float yaw = viewYaw * Mathf.Deg2Rad, elev = viewElev * Mathf.Deg2Rad;
            sinY = Mathf.Sin(yaw); cosY = Mathf.Cos(yaw); sinE = Mathf.Sin(elev); cosE = Mathf.Cos(elev);
            center = scope.center;
            pxPerMeter = Mathf.Min(scope.width * 0.5f - 24, (scope.height * 0.5f - 24) / Mathf.Max(0.55f, sinE)) / viewRange;
            float shown = viewRange;

            // Height scale: tallest stalk about a third of the scope, never squashed
            float tall = 0;
            foreach (var c in AvionicsContacts.Contacts) if (!c.IsGPS && ShowOnScope(c)) { var l = Loc(c.position); if (Flat(l) <= shown) tall = Mathf.Max(tall, Mathf.Abs(l.y)); }
            float wantAlt = !AvionicsSettings.Radar3DAutoHeight ? 1f : Mathf.Clamp(scope.height * 0.32f / Mathf.Max(1f, tall * pxPerMeter), 1f, 5f);
            viewAlt = Mathf.Lerp(viewAlt, wantAlt, k * 0.4f);

            // ---- Disc
            Color a = ELETheme.Accent, faint = new(a.r, a.g, a.b, 0.13f), rim = new(a.r, a.g, a.b, 0.5f);
            float range = Range;
            for (int r = 1; r <= 4; r++) CRing(0, 0, range * r / 4f, r == 4 ? 1.5f : 1f, r == 4 ? rim : faint);
            for (int d = 0; d < 360; d += 30)
            {
                Vector3 dir = Quaternion.AngleAxis(d, up) * north; var l = ToLocal(dir); l.y = 0;
                CLine(Project(l * range * (d % 90 == 0 ? 0.25f : 0.96f)), Project(l * range), 1, d % 90 == 0 ? faint : rim);
            }
            Vector3 h = ToLocal(heading); h.y = 0;
            CLine(Project(Vector3.zero), Project(h * range), 1.5f, new Color(a.r, a.g, a.b, 0.32f));

            // ---- Own ship
            Vector3 me = Loc(own.CoM);
            Vector3 nose = ToLocal(Vector3.ProjectOnPlane(own.ReferenceTransform.up, up)); nose.y = 0;
            nose = nose.sqrMagnitude < 1e-3f ? h : nose.normalized;
            if (AvionicsSettings.Radar3DTrails) DrawTrail("own", new Color(1, 1, 1, 0.35f));
            Vector2 mePt = Project(me);
            if (Flat(me) <= shown)
            {
                if (centerKey != null) { CDashed(Project(new Vector3(me.x, 0, me.z)), mePt, 1, AvionicsDraw.HudText, 3, 3); picks.Add((mePt, "own")); }
                Dart(mePt, Project(me + nose * range * 0.05f) - mePt, 9, Color.white);
            }
            DrawRmaxRing(own, me);

            // ---- Contacts
            string selKey = AvionicsContacts.SelectedKey;
            string hover = clip.Contains(Event.current.mousePosition) ? null : "";
            var labels = new List<(Vector2 pos, Contact c, bool away)>();
            foreach (var c in AvionicsContacts.Contacts)
            {
                if (!ShowOnScope(c)) continue;
                var l = Loc(c.position); float flat = Flat(l);
                bool sel = c.Key == selKey, enemy = c.iff != IFF.Friendly;
                Color col = c.IFFColor;
                if (!enemy && !sel) col.a = 0.8f;
                if (flat > shown * 1.02f)
                {
                    // Out of range: an arrow on the rim in its direction, instead of nothing
                    if (c.IsGPS && !sel) continue;
                    Vector2 rp = Project(new Vector3(l.x, 0, l.z) / flat * shown);
                    rp = new Vector2(Mathf.Clamp(rp.x, scope.xMin + 10, scope.xMax - 10), Mathf.Clamp(rp.y, scope.yMin + 10, scope.yMax - 10));
                    Dart(rp, rp - center, 7, col);
                    picks.Add((rp, c.Key)); labels.Add((rp, c, true));
                    continue;
                }
                Vector2 foot = Project(new Vector3(l.x, 0, l.z)), head = Project(l);
                head = new Vector2(Mathf.Clamp(head.x, scope.xMin + 8, scope.xMax - 8), Mathf.Clamp(head.y, scope.yMin + 8, scope.yMax - 8));
                if (AvionicsSettings.Radar3DTrails && !c.IsGPS) DrawTrail(c.Key, new Color(col.r, col.g, col.b, 0.4f));

                // Stalk down to (or up to) the disc
                Color stalk = new(col.r, col.g, col.b, sel ? 0.95f : 0.45f);
                if (l.y >= 0) CLine(foot, head, sel ? 2 : 1, stalk); else CDashed(foot, head, sel ? 2 : 1, stalk, 3, 3);
                AvionicsDraw.Circle(foot, 2, 1, stalk, 8);
                if (sel) CDashed(Project(new Vector3(me.x, 0, me.z)), foot, 1, new Color(1, 1, 1, 0.3f), 2, 4);

                bool moving = !c.IsGPS && c.velocity.sqrMagnitude > 25;
                Vector2 course = moving ? Project(Loc(c.position + c.velocity.normalized * range * 0.03f)) - Project(l) : Vector2.zero;
                if (AvionicsSettings.Radar3DPredict && moving && (sel || c.isMissile && enemy))
                {
                    Vector2 p30 = Project(Loc(c.position + c.velocity * (c.isMissile ? 5f : 30f)));
                    CDashed(head, p30, 1, new Color(col.r, col.g, col.b, 0.7f), 2, 4);
                    if (clip.Contains(p30)) AvionicsDraw.Circle(p30, 3, 1, col, 8);
                }
                else if (moving && course.sqrMagnitude > 0.01f) CLine(head, head + course.normalized * Mathf.Lerp(10, 26, c.velocity.magnitude / 700f), 1.5f, col);

                // Shape says what it is, colour says whose it is
                if (c.IsGPS) { CLine(head - new Vector2(5, 0), head + new Vector2(5, 0), 1.5f, col); CLine(head - new Vector2(0, 5), head + new Vector2(0, 5), 1.5f, col); }
                else if (c.isMissile) Dart(head, course, 6, col);
                else if (c.iff == IFF.Hostile) AvionicsDraw.Diamond(head, 7, 2, col);
                else if (c.iff == IFF.Friendly) AvionicsDraw.Circle(head, 5, 2, col, 16);
                else AvionicsDraw.Box(head, 5, 2, col);
                if (c.radarLocked) AvionicsDraw.Box(head, c.activeLock ? 12 : 10, c.activeLock ? 2 : 1, AvionicsDraw.LockBox);
                if (sel) AvionicsDraw.Circle(head, 17, 1.5f, Color.white, 28);
                if (c.Key == centerKey) CRing(l.x, l.z, range * 0.04f, 1, Color.white, 24);
                used.Add(new Rect(head.x - 8, head.y - 8, 16, 16));
                picks.Add((head, c.Key)); labels.Add((head, c, false));
            }
            hover ??= PickKey(Event.current.mousePosition);

            // ---- Fresh wreckage: a short burst where something came apart
            if (AvionicsSettings.Radar3DShowDebris)
            {
                UpdateDebrisAges();
                foreach (var v in FlightGlobals.Vessels)
                {
                    if (v == null || v == own || v.vesselType != VesselType.Debris || v.mainBody != own.mainBody) continue;
                    if (!debrisSeen.TryGetValue(v.persistentId, out float born) || Time.time - born > DebrisShowTime) continue;
                    var l = Loc(v.loaded ? (Vector3)v.CoM : (Vector3)v.GetWorldPos3D());
                    if (Flat(l) > shown) continue;
                    float age = Time.time - born; Vector2 p = Project(l);
                    if (!clip.Contains(p)) continue;
                    Color dc = new(1f, 0.72f, 0.35f, 0.9f * (1 - age / DebrisShowTime));
                    CLine(p - new Vector2(3, 3), p + new Vector2(3, 3), 1.5f, dc); CLine(p + new Vector2(-3, 3), p + new Vector2(3, -3), 1.5f, dc);
                    if (age < DebrisBurstTime) AvionicsDraw.Circle(p, 4 + 18 * age / DebrisBurstTime, 2, dc, 20);
                }
            }

            // ---- Formations
            var groupLabels = new List<(Vector2 pos, Group g)>();
            if (AvionicsSettings.Radar3DGroups)
                foreach (var g in groups)
                {
                    var l = Loc(g.centre); if (Flat(l) > shown) continue;
                    float r = Mathf.Max(g.spread * 1.15f, range * 0.04f);
                    Color gc = g.members[0].IFFColor; gc.a = 0.4f;
                    CRing(l.x, l.z, r, 1, gc, 32, true);
                    Vector2 gp = Project(new Vector3(l.x, 0, l.z));
                    picks.Add((gp, g.Key)); groupLabels.Add((gp + new Vector2(0, r * pxPerMeter * sinE + 2), g));
                }

            // ---- Course to meet the selected contact
            var target = AvionicsContacts.Selected;
            if (AvionicsSettings.Radar3DIntercept && target != null && !target.IsGPS && own.srfSpeed > 20)
            {
                float t = InterceptTime(target.position - (Vector3)own.CoM, target.velocity, (float)own.srfSpeed);
                if (t > 0 && t < 900)
                {
                    Vector2 mp = Project(Loc(target.position + target.velocity * t)); Color ic = new(0.4f, 0.9f, 1f, 0.8f);
                    CDashed(mePt, mp, 1, ic, 5, 4);
                    if (clip.Contains(mp)) { CLine(mp - new Vector2(5, 5), mp + new Vector2(5, 5), 2, ic); CLine(mp + new Vector2(-5, 5), mp + new Vector2(5, -5), 2, ic); }
                }
            }

            // ---- Threat directions, on the rim
            var threatLabels = new List<(Vector2 pos, Threat t)>();
            if (AvionicsSettings.Radar3DShowThreats)
                foreach (var t in ThreatWarning.Threats)
                {
                    var l = Loc(t.source != null ? t.source.CoM : t.position) - me; l.y = 0; // reported positions go stale when the game shifts its origin
                    if (l.sqrMagnitude < 1) continue;
                    l.Normalize();
                    bool urgent = t.isMissile || t.type == RadarWarningReceiver.RWRThreatTypes.MissileLaunch;
                    Vector2 outer = Project(l * shown * 1.07f);
                    CLine(Project(l * shown), outer, urgent && Mathf.Repeat(Time.unscaledTime, 0.4f) < 0.2f ? 6 : 3, t.Color);
                    bool dup = false; foreach (var o in threatLabels) dup |= o.t.Kind == t.Kind && (o.pos - outer).sqrMagnitude < 900;
                    if (!dup) threatLabels.Add((outer, t));
                }
            AvionicsDraw.End();

            for (int d = 0; d < 4; d++)
            {
                var l = ToLocal(Quaternion.AngleAxis(d * 90, up) * north); l.y = 0; Vector2 p = Project(l * range * 1.05f);
                used.Add(new Rect(p.x - 6, p.y - 7, 12, 14));
                Label(new Rect(p.x - 10, p.y - 7, 20, 14), "NESW"[d].ToString(), AvionicsDraw.LabelCenter, d == 0 ? Color.white : ELETheme.Muted);
            }
            // ---- Labels, most important first; the rest only where there is room
            labels.Sort((x, y) => Weight(y.c, selKey, hover) - Weight(x.c, selKey, hover));
            foreach (var (pos, c, away) in labels)
            {
                int w = Weight(c, selKey, hover); string dist = AvionicsDraw.FormatRange(c.range);
                if (w >= 3 && !c.IsGPS) Place(pos, Trim(c.name, 22), $"{dist}  {Relative(c)}", c.IFFColor, w >= 4, c.radarLocked || c.Key == selKey ? 20 : 12);
                else if (away) { if (w >= 1) Place(pos, dist, null, c.IFFColor, false); }
                else Place(pos, Trim(c.name, 16), null, c.IFFColor, false);
            }
            threatLabels.Sort((x, y) => x.t.Priority - y.t.Priority);
            for (int i = 0; i < threatLabels.Count && i < 5; i++)
            {
                var t = threatLabels[i].t;
                Place(threatLabels[i].pos, t.Kind + (t.timeToImpact > 0 && t.timeToImpact < 999 ? $" {t.timeToImpact:0} s" : ""), null, t.Color, i == 0 && t.isMissile, 6);
            }
            foreach (var (pos, g) in groupLabels) Place(pos, $"{g.members.Count} together", null, g.members[0].IFFColor, false, 4);
            for (int r = 2; r <= 4; r += 2)
            {
                Vector3 l = (h + ToLocal(Vector3.Cross(up, heading))).normalized; l.y = 0; Vector2 p = Project(l * range * r / 4f);
                var rl = new Rect(p.x + 3, p.y - 13, 50, 14);
                if (Free(rl)) Label(rl, AvionicsDraw.FormatRange(range * r / 4f).Replace(".0", ""), AvionicsDraw.LabelSmall, ELETheme.Muted);
            }

            string who = cg != null ? $"Centred on a group of {cg.members.Count}" : cc != null ? "Centred on " + Trim(cc.name, 24) : "Centred on you";
            Label(new Rect(scope.x + 7, scope.y + 4, scope.width - 14, 14), $"{who}, {AvionicsDraw.FormatRange(originAlt)} up" + (viewAlt > 1.15f ? $"   Height ×{viewAlt:0.0}" : ""), AvionicsDraw.LabelSmall, ELETheme.Muted);
            if (AvionicsContacts.WM.vesselRadarData == null)
                Label(new Rect(scope.x + 7, scope.yMax - 18, scope.width - 14, 14), "No radar or infrared sensor on this craft: only teammates' contacts show", AvionicsDraw.LabelSmall, AvionicsDraw.Unknown);
            else if (Time.time - AvionicsContacts.LastMessageTime < 3)
                Label(new Rect(scope.x + 7, scope.yMax - 18, scope.width - 14, 14), AvionicsContacts.LastMessage, AvionicsDraw.LabelSmall, Color.white);
            DrawWeaponEstimate(scope, own);
        }

        static int Weight(Contact c, string sel, string hover) => c.Key == hover ? 6 : c.Key == sel ? 5 : c.radarLocked ? 4 : c.isMissile ? 0 : c.iff == IFF.Hostile ? 2 : c.IsGPS ? 0 : 1;

        /// <summary>Arrowhead pointing along a screen direction (up when there is none).</summary>
        static void Dart(Vector2 p, Vector2 dir, float size, Color c) =>
            AvionicsDraw.Triangle(p, size, dir.sqrMagnitude < 0.01f ? 0 : Mathf.Atan2(dir.x, -dir.y) * Mathf.Rad2Deg, 2, c);

        /// <summary>Selected missile against the selected contact: predicted time of flight and max range from the flight estimator.</summary>
        static void DrawWeaponEstimate(Rect scope, Vessel own)
        {
            var wm = AvionicsContacts.WM;
            var m = wm != null ? wm.CurrentMissile : null;
            var c = AvionicsContacts.Selected;
            if (m == null || c == null || c.IsGPS) return;
            var est = MissileEstimator.Estimate(m, own.CoM, own.Velocity(), c.position, c.velocity, withMaxRange: true, targetId: c.vessel != null ? c.vessel.persistentId : 0);
            if (!est.valid) return;
            string name = m.GetShortName();
            if (name.Length > 16) name = name.Substring(0, 16);
            string inRange = est.canReach ? "IN RANGE" : "OUT OF RANGE";
            string text = $"{name}  Rmax {AvionicsDraw.FormatRange(est.maxRange)}  " +
                          (est.canReach ? $"TOF {est.timeOfFlight:F0}s  {est.arrivalSpeed:F0} m/s" : "") + $"  {inRange}{(est.approximate ? " (est.)" : "")}";
            AvionicsDraw.ShadowLabel(new Rect(scope.x + 6, scope.y + 18, scope.width - 12, 14), text, AvionicsDraw.LabelSmall, est.canReach ? AvionicsDraw.Friendly : AvionicsDraw.Unknown);
        }

        static bool ShowOnScope(Contact c)
        {
            if (c.IsGPS) return true;
            var s = c.sources;
            if ((s & (ContactSource.Radar | ContactSource.Datalink | ContactSource.TGP)) != 0) return true;
            if ((s & ContactSource.IRST) != 0 && AvionicsSettings.Radar3DShowIRST) return true;
            if ((s & ContactSource.Team) != 0 && AvionicsSettings.Radar3DShowTeam) return true;
            return false;
        }
    }
}
