// Missile Foundry: the editor. Drag points on the real missile, or use the windows; both change the same design.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace MissileFoundry
{
    [KSPAddon(KSPAddon.Startup.EditorAny, false)]
    public partial class FoundryWindow : MonoBehaviour
    {
        public static ModuleFoundryMissile Target; public static FoundryWindow Me; const string LockA = "MissileFoundry", LockB = "MissileFoundryKeys";
        MissileDesign d; int tab, sel = -1, fin, slot, id; bool dirty, dirtyAll, locked, mouseLock, pushed; string snap; readonly List<string> undo = new List<string>(); float S = 1;
        Rect main = new Rect(26, 60, 560, 816), info = new Rect(0, 60, 340, 366), bar, picker = new Rect(0, 0, 1160, 690), saver = new Rect(0, 0, 640, 690); bool showPicker, showSaver, mine; Vector2 scroll; string message; float messageTill;
        Texture2D cut, small; Thumb.Fit cutFit, smallFit; class Card { public MissileDesign d; public Texture2D pic; public MissileSpec s; } List<Card> cards; string saveName = "", saveError; int saveHow, saveWhere; Texture2D savePic; bool saving;
        static readonly string[] Tabs = { "Body", "Nose", "Fins", "Motor", "Warhead", "Seeker", "Paint", "Stages", "Flight", "Rules" }; static readonly int[] Order = { 0, 1, 2, 3, 7, 4, 5, 8, 9, 6 };

        public static void Open(ModuleFoundryMissile m) { if (Me == null) return; if (Target != null && Target != m) Me.Finish(); Target = m; Me.Begin(); }
        void Begin() { d = DesignText.Copy(Target.D); undo.Clear(); sel = d.points.Count > 0 ? Mathf.Min(1, d.points.Count - 1) : -1; fin = 0; asking = null; showPicker = showSaver = false; dirtyAll = true; dirty = true; }
        void Finish() { if (Target != null) { Flush(true); GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship); } Target = null; showPicker = showSaver = false; Lock(false); MouseLock(false); GUIUtility.keyboardControl = 0; }
        void Awake() { Me = this; id = GetInstanceID(); }
        void OnDestroy() { Target = null; Lock(false); MouseLock(false); if (Me == this) Me = null; foreach (var t in new[] { cut, small, savePic }) if (t) Destroy(t); FreeCards(); }
        void Lock(bool on) { if (on == locked) return; locked = on; if (EditorLogic.fetch == null) return; if (on) EditorLogic.fetch.Lock(true, true, true, LockA); else EditorLogic.fetch.Unlock(LockA); }
        void MouseLock(bool on) { if (on == mouseLock) return; mouseLock = on; if (on) InputLockManager.SetControlLock(ControlTypes.CAMERACONTROLS | ControlTypes.KEYBOARDINPUT, LockB); else InputLockManager.RemoveControlLock(LockB); }
        void Update() { if (Target == null) { if (d != null && (locked || mouseLock)) { Lock(false); MouseLock(false); showPicker = showSaver = false; } return; } if (Target.part == null || EditorLogic.fetch == null) { Target = null; return; } Lock(true); if (dirty) Flush(dirtyAll); }
        void Flush(bool all) { if (Target == null || d == null) return; if (dirty || all) { DesignText.Tidy(d); sel = Mathf.Min(sel, d.points.Count - 1); fin = Mathf.Clamp(fin, 0, Mathf.Max(0, d.fins.Count - 1)); Target.Apply(d, !all); Draw(); } dirty = dirtyAll = false; if (all && EditorLogic.fetch.ship != null && EditorLogic.fetch.ship.Contains(Target.part)) GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship); }
        /// <summary>Before a change: keep the old design once per drag or click, so Undo goes back a whole step.</summary>
        void Changing() { if (!pushed && snap != null) { undo.Add(snap); if (undo.Count > 80) undo.RemoveAt(0); pushed = true; } dirty = true; }
        void Say(string t) { message = t; messageTill = Time.realtimeSinceStartup + 8; }
        public MissileDesign Current { get { return d; } }
        public void Load(MissileDesign n) { snap = DesignText.Write(d); pushed = false; Changing(); d = DesignText.Copy(n); sel = d.points.Count > 2 ? 1 : d.points.Count - 1; fin = 0; dirtyAll = true; }
        void Undo() { if (undo.Count == 0) return; d = DesignText.Read(undo[undo.Count - 1]); undo.RemoveAt(undo.Count - 1); dirty = dirtyAll = true; }

        // ---------------- pictures
        float[] Cuts() { float a = d.motor, b = a + (d.Stepped ? d.step : 0), c = b + d.warhead, e = c + d.seeker; return new[] { 0, b, c, e, e + d.nose }; }
        static readonly Color[] SectionColour = { new Color(.48f, .57f, .63f), new Color(.88f, .54f, .18f), new Color(.36f, .66f, .80f), new Color(.60f, .64f, .67f) };
        void Draw() { var c = Cuts(); cut = Thumb.Draw(d, 528, 120, z => SectionColour[z < c[1] ? 0 : z < c[2] ? 1 : z < c[3] ? 2 : 3], out cutFit, cut); small = Thumb.Draw(d, 300, 56, z => new Color(.40f, .46f, .50f), out smallFit, small, 5, true); }
        static void PicAt(Rect r, Texture t) { if (t) GUI.DrawTexture(r, t); }

        // ---------------- points on the real missile
        Camera Cam { get { return EditorLogic.fetch != null && EditorLogic.fetch.editorCamera != null ? EditorLogic.fetch.editorCamera : Camera.main; } }
        Vector2 Screen2(Vector3 local) { var p = Cam.WorldToScreenPoint(Target.Body.TransformPoint(local)); return new Vector2(p.x, Screen.height - p.y) / S; }
        Vector3 Mid(float t, ShapePoint p) { float R = d.diameter / 2; return new Vector3(p.shift * R, p.lift * R, (t - .5f) * d.Length); }
        float Grip(float t) { return Mathf.Max(d.diameter * .16f, d.RadiusAt(t * d.Length)); }
        int grab = -1; string grabWhat, lit; Vector2 grabAt; float g0, g1; Vector2 gx, gy;
        ShapePoint At(float t) { return MeshMaker.At(d.points, t); }
        void AddPoint(float t)
        {
            Changing(); if (d.points.Count == 0) { d.points.Add(new ShapePoint(0, 1, 1)); d.points.Add(new ShapePoint(1, 1, 1)); }
            if (d.points.Count >= 12) { Say("A missile can have 12 shape points"); return; } var q = At(t).Clone(); q.t = t; int i = d.points.FindIndex(z => z.t > t); d.points.Insert(i, q); sel = i; dirtyAll = true;
        }
        void RemovePoint() { if (sel <= 0 || sel >= d.points.Count - 1) return; Changing(); d.points.RemoveAt(sel); sel = Mathf.Clamp(sel, 1, d.points.Count - 1); if (d.points.Count == 2 && d.points.All(p => p.wide == 1 && p.tall == 1 && p.lift == 0 && p.shift == 0 && p.square == 2 && p.taper == 0 && p.dx == null && p.sharp == 0)) { d.points.Clear(); sel = -1; } dirtyAll = true; }
        /// <summary>The widest place to put a new point.</summary>
        float Gap() { if (d.points.Count < 2) return .5f; float best = 0, at = .5f; for (int i = 0; i + 1 < d.points.Count; i++) { float w = d.points[i + 1].t - d.points[i].t; if (w > best) { best = w; at = (d.points[i].t + d.points[i + 1].t) / 2; } } return at; }
        bool Over(Vector2 m) { return main.Contains(m) || info.Contains(m) || bar.Contains(m) || showPicker && picker.Contains(m) || RingOpen && ringRect.Contains(m) || showSaver && saver.Contains(m); }
        void Handles()
        {
            var e = Event.current; var m = e.mousePosition; bool free = !Over(m) && !showPicker && !showSaver; if (Cam == null || Target.Body == null) return; if (tab != 0 || showPicker || showSaver) { grab = -1; return; }
            Vector2 prev = Screen2(Mid(0, At(0))); for (int i = 1; i <= 24; i++) { var q = Screen2(Mid(i / 24f, At(i / 24f))); Look.Line(prev, q, new Color(Look.Lime.r, Look.Lime.g, Look.Lime.b, .55f), 2); prev = q; }
            var pts = d.points; string hot = null; float close = 1e9f; Action<Vector2, string, float, Color, Texture2D> Knob = (p, what, r, c, tex) => { float far = (m - p).sqrMagnitude; if (free && grab < 0 && ringGrab < 0 && far < (r + 5) * (r + 5) && far < close) { hot = what; close = far; } if (what == lit || grab >= 0 && grabWhat == what) r += 2; Look.Pic(new Rect(p.x - r - 2, p.y - r - 2, 2 * r + 4, 2 * r + 4), Look.Dot, Look.Edge); Look.Pic(new Rect(p.x - r, p.y - r, 2 * r, 2 * r), tex, c); };
            int n = pts.Count; if (n < 2) Knob(Screen2(Mid(.5f, At(.5f))), "add:.5", 11, Look.Lime, Look.Plus);
            else for (int i = 0; i + 1 < n; i++) { float t = (pts[i].t + pts[i + 1].t) / 2; if (n < 12 && pts[i + 1].t - pts[i].t > .08f) Knob(Screen2(Mid(t, At(t))), "add:" + t.ToString(System.Globalization.CultureInfo.InvariantCulture), 9, Look.Lime, Look.Plus); }
            for (int i = 0; i < n; i++) if (i != sel) Knob(Screen2(Mid(pts[i].t, pts[i])), "pt:" + i, 9, Look.Lime, Look.Dot);
            if (RingOpen) RingHandles(Knob);
            else if (sel >= 0 && sel < n)
            {
                var p = pts[sel]; var c = Mid(p.t, p); float r = Grip(p.t), off = d.diameter * .22f; Vector3 up = c + new Vector3(0, r * p.tall + off, 0), dn = c - new Vector3(0, r * p.tall + off, 0), rt = c + new Vector3(r * p.wide + off, 0, 0), lf = c - new Vector3(r * p.wide + off, 0, 0); var o = Screen2(c);
                foreach (var q in new[] { up, dn, rt, lf }) Look.Line(o, Screen2(q), Color.white, 2); Knob(Screen2(rt), "wide:+", 9, Look.Orange, Look.Dot); Knob(Screen2(lf), "wide:-", 9, Look.Orange, Look.Dot); Knob(Screen2(up), "tall:+", 9, Look.Lime, Look.Dot); Knob(Screen2(dn), "tall:-", 9, Look.Lime, Look.Dot); Knob(o, "pt:" + sel, 11, Color.white, Look.Dot);
                string say = grab >= 0 && grabWhat.StartsWith("wide") || hot != null && hot.StartsWith("wide") ? "Width " + (2 * r * p.wide).ToString("0.00") + " m" : grab >= 0 && grabWhat.StartsWith("pt") ? "At " + (p.t * 100).ToString("0") + " %, up " + (p.lift * d.diameter / 2).ToString("0.00") + " m" : "Height " + (2 * r * p.tall).ToString("0.00") + " m"; var at = Screen2(up); Look.Fill(new Rect(at.x - 62, at.y - 44, 124, 26), new Color(.106f, .125f, .14f, .92f)); GUI.Label(new Rect(at.x - 62, at.y - 44, 124, 26), say, Look.Mid);
            }
            if (e.type == EventType.Repaint) lit = hot; // the nearest one wins; it is drawn bigger from the next frame on
            if (e.type == EventType.MouseDown && e.button == 0 && free && hot != null)
            {
                e.Use(); GUI.FocusControl(null); if (hot.StartsWith("add:")) { AddPoint(float.Parse(hot.Substring(4), System.Globalization.CultureInfo.InvariantCulture)); hot = "pt:" + sel; }
                if (hot.StartsWith("vx:")) { RingGrab(int.Parse(hot.Substring(3)), m); return; } if (hot.StartsWith("pt:")) sel = int.Parse(hot.Substring(3)); grab = sel; grabWhat = hot; grabAt = m; var p = d.points[sel]; var c = Mid(p.t, p); float R = d.diameter / 2, r = Grip(p.t), z = .01f, sg = hot.EndsWith("-") ? -1 : 1; var o = Screen2(c);
                if (hot.StartsWith("pt:")) { g0 = p.t; g1 = p.lift; gx = (Screen2(c + new Vector3(0, 0, z * d.Length)) - o) / z; gy = (Screen2(c + new Vector3(0, z * R, 0)) - o) / z; } else if (hot.StartsWith("wide")) { g0 = p.wide; gx = (Screen2(c + new Vector3(sg * z * r, 0, 0)) - o) / z; } else { g0 = p.tall; gx = (Screen2(c + new Vector3(0, sg * z * r, 0)) - o) / z; }
            }
            if (RingDrag(e, m)) return;
            if (e.type == EventType.MouseDrag && grab >= 0 && grab < d.points.Count)
            {
                e.Use(); var p = d.points[grab]; var q = m - grabAt;
                if (grabWhat.StartsWith("pt:"))
                {   // along the body moves the point, across it lifts the section
                    float det = gx.x * gy.y - gx.y * gy.x; float a, b; if (Mathf.Abs(det) > .15f * gx.magnitude * gy.magnitude) { a = (q.x * gy.y - q.y * gy.x) / det; b = (gx.x * q.y - gx.y * q.x) / det; } else { a = Vector2.Dot(q, gx) / Mathf.Max(100, gx.sqrMagnitude); b = 0; }
                    if (Mathf.Abs(b) < .06f) b = 0; Changing(); if (grab > 0 && grab < d.points.Count - 1) p.t = Mathf.Clamp(g0 + a, d.points[grab - 1].t + .02f, d.points[grab + 1].t - .02f); p.lift = Mathf.Clamp(g1 + b, -2, 2);
                }
                else if (gx.sqrMagnitude > 16) { float v = Mathf.Clamp(g0 + Vector2.Dot(q, gx) / gx.sqrMagnitude, .15f, 4); Changing(); if (grabWhat.StartsWith("wide")) p.wide = v; else p.tall = v; }
            }
            if (e.rawType == EventType.MouseUp && grab >= 0) { grab = -1; dirty = dirtyAll = true; }
        }

        // ---------------- windows
        void OnGUI()
        {
            if (Target == null || d == null || Target.part == null) return; Look.Ready(); S = Mathf.Clamp(Screen.height / 1080f, .7f, 2.5f); GUI.matrix = Matrix4x4.Scale(new Vector3(S, S, 1)); float W = Screen.width / S, H = Screen.height / S; var e = Event.current; GUI.depth = -20;
            if (e.type == EventType.MouseDown || e.type == EventType.KeyDown) { snap = DesignText.Write(d); pushed = false; } bool up = e.rawType == EventType.MouseUp;
            if (info.x == 0) { info.x = W - 366; picker.x = Mathf.Max(20, (W - picker.width) / 2); picker.y = 70; saver.x = (W - saver.width) / 2; saver.y = 90; } bar = new Rect(W - 636, H - 108, 610, 54);
            Handles(); main = GUI.Window(id, main, MainWin, "", Look.Win); info = GUI.Window(id + 1, info, InfoWin, "", Look.Win); GUI.Window(id + 2, bar, BarWin, "", Look.Win); if (RingOpen) { if (ringRect.x == 0) { ringRect.x = W - ringRect.width - 26; ringRect.y = Mathf.Min(434, H - 700); } ringRect = Keep(GUI.Window(id + 5, ringRect, RingWin, "", Look.Win), W, H); } if (showPicker) picker = GUI.Window(id + 3, picker, PickWin, "", Look.Win); if (showSaver) saver = GUI.Window(id + 4, saver, SaveWin, "", Look.Win);
            main = Keep(main, W, H); info = Keep(info, W, H); picker = Keep(picker, W, H); saver = Keep(saver, W, H); if (up && (dirty || pushed)) { dirty = dirtyAll = true; } if (e.type == EventType.Repaint) MouseLock(Over(e.mousePosition) || grab >= 0);
            if (message != null && Time.realtimeSinceStartup < messageTill) { var r = new Rect(W / 2 - 320, 18, 640, 34); Look.Fill(r, new Color(.106f, .125f, .14f, .95f)); GUI.Label(r, message, Look.Mid); }
        }
        static Rect Keep(Rect r, float W, float H) { r.x = Mathf.Clamp(r.x, 40 - r.width, W - 40); r.y = Mathf.Clamp(r.y, 0, Mathf.Max(0, H - 42)); return r; }
        void Header(Rect w, string a, string b) { Look.Fill(new Rect(2, 2, w.width - 4, 40), Look.Head); GUI.Label(new Rect(14, 2, 200, 40), a, Look.Big); if (b != null) GUI.Label(new Rect(20 + Look.Big.CalcSize(new GUIContent(a)).x, 2, 260, 40), b, Look.Label); }
        float y; float w0 = 528; Rect Row(float h = 35) { var r = new Rect(16, y, w0, h); y += h; return r; }
        float V(string name, float v, float lo, float hi, float scale = 1, string fmt = "0.00", string unit = "m") { float n = Look.Slide(Row(), name + tab + fin + sel + slot, name, v, lo, hi, scale, fmt, unit); if (Mathf.Abs(n - v) > 1e-5f) { Changing(); if (GUIUtility.hotControl == 0) dirtyAll = true; } return n; }
        void Title(string t) { y += 6; GUI.Label(Row(26), t, Look.Bold); }
        T Pick<T>(string[] names, T now) where T : struct { var r = Row(36); int i = (int)(object)now, n = Look.Pick(new Rect(r.x, r.y + 3, r.width, 30), names, i); if (n != i) { Changing(); dirtyAll = true; } return (T)(object)n; }
        bool Tick(Rect r, string name, bool v) { bool n = Look.Button(r, name, v) ? !v : v; if (n != v) { Changing(); dirtyAll = true; } return n; }

        void MainWin(int _)
        {
            Header(main, "Missile Foundry", d.name); if (Look.Button(new Rect(376, 7, 76, 30), "Undo", false, false, undo.Count > 0)) Undo(); if (Look.Button(new Rect(460, 7, 86, 30), "Designs", showPicker)) { showPicker = !showPicker; showSaver = false; if (showPicker) FillCards(); }
            GUI.Box(new Rect(14, 54, 532, 172), "", Look.Box); var pic = new Rect(16, 58, 528, 120); PicAt(pic, cut); var c = Cuts(); string[] nm = { "Motor and fuel", "Warhead", "Seeker", "Nose" }; if (d.tail == TailStyle.Bomb) nm[0] = "Body";
            for (int i = 0; i < 4; i++) { float a = pic.x + cutFit.X(c[i + 1]), b = pic.x + cutFit.X(c[i]), wide = Mathf.Max(b - a, 74), mid = (a + b) / 2; Look.Small.alignment = TextAnchor.MiddleCenter; var o = GUI.color; GUI.color = Color.Lerp(SectionColour[i], Color.white, .35f); GUI.Label(new Rect(mid - wide / 2, 180, wide, 20), b - a < 60 && nm[i].Length > 8 ? "" : nm[i], Look.Mid); GUI.color = o; GUI.Label(new Rect(mid - wide / 2, 200, wide, 20), (c[i + 1] - c[i]).ToString("0.00") + " m", Look.MidSmall); Look.Small.alignment = TextAnchor.MiddleLeft; }
            for (int i = 1; i < 4; i++) Divider(i, pic, c);
            for (int i = 0; i < 10; i++) if (Look.Button(new Rect(14 + i % 5 * 107, 234 + i / 5 * 34, 104, 30), Tabs[Order[i]], tab == Order[i])) { tab = Order[i]; asking = null; GUI.FocusControl(null); }
            y = 302; if (!Asking()) switch (tab) { case 0: BodyTab(); break; case 1: NoseTab(); break; case 2: FinTab(); break; case 3: MotorTab(); break; case 4: WarTab(); break; case 5: SeekTab(); break; case 7: StageTab(); break; case 8: FlightTab(); break; case 9: RuleTab(); break; default: PaintTab(); break; }
            GUI.DragWindow(new Rect(0, 0, 370, 42));
        }
        int split = -1;
        void Divider(int i, Rect pic, float[] c)
        {
            var e = Event.current; float x = pic.x + cutFit.X(c[i]); var r = new Rect(x - 6, pic.y + 48, 12, 24); bool on = split == i || split < 0 && new Rect(x - 9, pic.y, 18, pic.height).Contains(e.mousePosition); Look.Fill(new Rect(x - 1, pic.y + 5, 2, pic.height - 8), Color.white); Look.Fill(r, on ? Look.Lime : Color.white);
            if (e.type == EventType.MouseDown && e.button == 0 && on && split < 0) { split = i; e.Use(); }
            if (e.type == EventType.MouseDrag && split == i) { e.Use(); float z = cutFit.Z(e.mousePosition.x - pic.x), was = c[i], lo = c[i - 1] + .1f + (i == 1 && d.Stepped ? d.step + .1f : 0), hi = c[i + 1] - .1f; if (hi < lo) return; float m = Mathf.Clamp(z, lo, hi) - was; Changing(); if (i == 1) { d.motor += m; d.warhead -= m; } else if (i == 2) { d.warhead += m; d.seeker -= m; } else { d.seeker += m; d.nose -= m; } }
            if (e.rawType == EventType.MouseUp && split == i) { split = -1; dirty = dirtyAll = true; }
        }
        void BodyTab()
        {
            Title("Whole body"); float L = d.Length, n = V("Length", L, .8f, 9); if (Mathf.Abs(n - L) > 1e-4f) { float k = n / L; d.motor *= k; d.warhead *= k; d.seeker *= k; d.nose *= k; d.step *= k; }
            float D0 = d.diameter; d.diameter = V("Diameter", d.diameter, .08f, 1.2f); if (d.diameter != D0) { float k = d.diameter / D0; d.noseDiameter *= k; foreach (var f in d.fins) { f.span *= k; } foreach (var g in d.stages) g.diameter *= k; }
            y += 8; var r = Row(32); int c = d.points.Count; GUI.Label(new Rect(r.x, r.y, 300, 30), c < 2 ? "Shape points" : sel < 0 ? c + " shape points" : "Shape point " + (sel + 1) + " of " + c, Look.Bold); if (Look.Button(new Rect(r.xMax - 206, r.y, 104, 30), "Add point", false, false, c < 12)) AddPoint(Gap()); if (Look.Button(new Rect(r.xMax - 96, r.y, 96, 30), "Remove", false, false, sel > 0 && sel < c - 1)) RemovePoint();
            if (sel < 0 || sel >= d.points.Count) { y += 6; GUI.Label(new Rect(16, y, w0, 60), "The body is round. Add a point, or click the + on the missile, then drag it to give the body any shape you like.", Look.Note); y += 50; if (Look.Button(Row(32), "Edit the points round a section", false, true)) OpenRing(); return; }
            var p = d.points[sel]; float R = Grip(p.t); if (sel > 0 && sel < d.points.Count - 1) p.t = V("Position", p.t, d.points[sel - 1].t + .02f, d.points[sel + 1].t - .02f, 100, "0", "%"); else { var q = Row(); GUI.Label(q, sel == 0 ? "Tail end" : "Tip of the nose", Look.Label); }
            p.wide = V("Width", p.wide, .2f, 3, 2 * R); p.tall = V("Height", p.tall, .2f, 3, 2 * R); p.lift = V("Up or down", p.lift, -1.5f, 1.5f, d.diameter / 2); if (!same) p.shift = V("Left or right", p.shift, -1.5f, 1.5f, d.diameter / 2); p.square = V("Square corners", p.square, 2, 7, 1, "0.0", ""); p.taper = V("Wider at bottom", p.taper, -.6f, .6f, 100, "0", "%");
            y += 8; r = Row(30); bool s = Look.Button(new Rect(r.x, r.y, 180, 30), "Left and right match", same) ? !same : same; if (s != same) { same = s; if (same) { Changing(); foreach (var q in d.points) q.shift = 0; dirtyAll = true; } }
            if (Look.Button(new Rect(r.x + 188, r.y, 170, 30), "Copy to all points")) { Changing(); foreach (var q in d.points) { q.wide = p.wide; q.tall = p.tall; q.square = p.square; q.taper = p.taper; q.sharp = p.sharp; q.dx = p.dx == null ? null : (float[])p.dx.Clone(); q.dy = p.dy == null ? null : (float[])p.dy.Clone(); } dirtyAll = true; } if (Look.Button(new Rect(r.x + 366, r.y, 162, 30), "Make round")) { Changing(); p.Round(); dirtyAll = true; }
            y += 6; if (Look.Button(Row(32), showRing ? "Close the cross-section editor" : "Edit the points round this section", false, !showRing)) showRing = !showRing;
        }
        bool same = true;
        void NoseTab()
        {
            Title("Shape"); d.noseStyle = Pick(new[] { "Rounded", "Cone", "Glass eye", "Chisel", "Probe" }, d.noseStyle); d.nose = V("Length", d.nose, d.diameter * .4f, 3); y += 6;
            Title("Slimmer front"); d.noseDiameter = V("Front diameter", d.noseDiameter, d.diameter * .4f, d.diameter); if (d.Stepped) d.step = V("Step length", d.step, .05f, 1.2f); else GUI.Label(Row(26), "Make the front thinner than the body for a stepped look. Real stages are in the Stages tab.", Look.Small);
        }
        void FinTab()
        {
            var r = Row(40); int n = d.fins.Count; for (int i = 0; i < n; i++) if (Look.Button(new Rect(r.x + i * 82, r.y + 6, 78, 30), "Set " + (i + 1), i == fin)) fin = i;
            if (Look.Button(new Rect(r.xMax - 174, r.y + 6, 82, 30), "Add set", false, false, n < 4)) { Changing(); d.fins.Add(new FinSet { at = n == 0 ? .02f : .45f, root = d.diameter * 1.6f, tip = d.diameter * .7f, span = d.diameter, sweep = d.diameter * .8f, moves = !d.fins.Exists(q => q.moves) }); fin = n; dirtyAll = true; }
            if (Look.Button(new Rect(r.xMax - 86, r.y + 6, 86, 30), "Remove", false, false, n > 0)) { Changing(); d.fins.RemoveAt(fin); fin = Mathf.Max(0, fin - 1); dirtyAll = true; return; } if (d.fins.Count == 0 || fin >= d.fins.Count) { GUI.Label(Row(60), "No fins. Without steering fins it can hardly turn.", Look.Label); return; }
            var f = d.fins[fin]; f.style = Pick(new[] { "Blade fins", "Grid fins" }, f.style); f.count = Mathf.RoundToInt(V("How many", f.count, 1, 8, 1, "0", "")); f.at = V("Position", f.at, 0, .95f, 100, "0", "%"); f.root = V("Length at body", f.root, .05f, Mathf.Max(.6f, d.Length * .5f)); if (f.style == FinStyle.Blade) { f.tip = V("Length at tip", f.tip, .02f, Mathf.Max(.4f, d.Length * .35f)); f.sweep = V("Swept back", f.sweep, -.4f, Mathf.Max(.6f, d.Length * .4f)); } else f.tip = V("Depth", f.tip, .04f, .4f); f.span = V("Reach", f.span, .04f, Mathf.Max(.5f, d.diameter * 3)); f.roll = V("Turned", f.roll, -180, 180, 1, "0", "deg"); f.spread = V("Spread over", f.spread, 40, 360, 1, "0", "deg");
            y += 6; r = Row(30); f.moves = Tick(new Rect(r.x, r.y, 170, 30), "Steering fins", f.moves); f.tipColour = Tick(new Rect(r.x + 178, r.y, 170, 30), "Painted tips", f.tipColour);
        }
        float VS(string name, string key, float v, float lo, float hi, float scale = 1, string fmt = "0.00", string unit = "m", float h = 33) { float n = Look.Slide(Row(h), name + tab + key, name, v, lo, hi, scale, fmt, unit); if (Mathf.Abs(n - v) > 1e-5f) { Changing(); if (GUIUtility.hotControl == 0) dirtyAll = true; } return n; }
        static readonly string[] Slots = { "Body", "Second", "Bands", "Nose", "Dark", "Metal", "Glass" };
        static readonly int[][] Schemes = { new[] { 0xDDDEDB, 0x8F969B, 0xD9772B, 0x4A4F54 }, new[] { 0xDDDEDB, 0xA5ABAF, 0xB8402F, 0x4A4F54 }, new[] { 0x6F7A56, 0x59634A, 0xD9AE33, 0xB9A98A }, new[] { 0x5C646B, 0x454C53, 0xC9A23A, 0x2F3439 }, new[] { 0x3B3F44, 0x54595F, 0xC8452C, 0x24272A }, new[] { 0xC4C9CA, 0x4D6C8C, 0xD9772B, 0x4A4F54 }, new[] { 0xB9A98A, 0x8C7B5C, 0x4A4F54, 0x6B5D45 }, new[] { 0xD9772B, 0xDDDEDB, 0x33363A, 0xDDDEDB } };
        static float[] Rgb(int h) { return new[] { (h >> 16 & 255) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f }; }
        void PaintTab()
        {
            Title("Ready-made paint"); var r = Row(44); for (int i = 0; i < Schemes.Length; i++) { var q = new Rect(r.x + i * 66.4f, r.y + 2, 60, 38); if (GUI.Button(q, "", Look.Btn)) { Changing(); for (int k = 0; k < 4; k++) d.colours[k] = Rgb(Schemes[i][k]); dirtyAll = true; } for (int k = 0; k < 4; k++) { var c = Rgb(Schemes[i][k]); Look.Fill(new Rect(q.x + 5 + k * 12.5f, q.y + 6, 12.5f, 26), new Color(c[0], c[1], c[2])); } }
            Title("Your own colours"); r = Row(38); slot = Look.Pick(new Rect(r.x, r.y + 2, r.width, 30), Slots, slot); var col = d.colours[slot]; col[0] = V("Red", col[0], 0, 1, 255, "0", ""); col[1] = V("Green", col[1], 0, 1, 255, "0", ""); col[2] = V("Blue", col[2], 0, 1, 255, "0", ""); r = Row(26); Look.Fill(new Rect(r.x + 122, r.y + 4, r.width - 214, 18), new Color(col[0], col[1], col[2])); y += 6; d.stencilAt = V("Lettering at", d.stencilAt, 0, .8f, 100, "0", "%"); y += 6; r = Row(30); d.twoTone = Tick(new Rect(r.x, r.y, 260, 30), "Paint the motor in Second", d.twoTone);
        }
        static string Dist(float m) { return m < 1000 ? m.ToString("0") + " m" : (m / 1000).ToString(m < 10000 ? "0.0" : "0") + " km"; }
        void InfoWin(int _)
        {
            Header(info, "How it will fly", null); var p = Target.Spec.phys; float yy = 50; Action<string, string> St = (a, b) => { GUI.Label(new Rect(16, yy, 200, 26), a, Look.Label); GUI.Label(new Rect(140, yy, 184, 26), b, Look.Right); yy += 27; }; bool bomb = d.tail == TailStyle.Bomb;
            St("Weight", p.mass < 1000 ? p.mass.ToString("0") + " kg" : (p.mass / 1000).ToString("0.00") + " t"); St(d.tail == TailStyle.Jet ? "Cruise speed" : "Top speed, estimated", bomb ? "falls" : p.topSpeed.ToString("0") + " m/s"); St("Range, estimated", bomb ? "glides" : Dist(p.range)); St(d.Carries ? "Warheads" : d.yield > 0 ? "Nuclear yield" : "Blast, as TNT", d.Carries ? d.loadCount + (d.loadYield > 0 && d.loadKind != 2 ? " of " + MissileSpec.Size(d.loadYield) : "") : d.yield > 0 ? MissileSpec.Size(d.yield) : p.tnt.ToString("0") + " kg"); St("Engines", Motors()); St("Turns at up to", p.turnG.ToString("0") + " g");
            var r = new Rect(20, yy + 4, 300, 56); PicAt(r, small); float x = r.x + smallFit.X(p.centreOfMass); Look.Fill(new Rect(x - 1.5f, r.y, 3, 56), new Color(1, .82f, .25f)); x = r.x + smallFit.X(p.centreOfLift); Look.Fill(new Rect(x - 1.5f, r.y, 3, 56), new Color(.35f, .75f, 1)); yy += 62; var o = GUI.color; GUI.color = new Color(1, .82f, .25f); GUI.Label(new Rect(20, yy, 150, 20), "Weight", Look.Mid); GUI.color = new Color(.45f, .8f, 1); GUI.Label(new Rect(170, yy, 150, 20), "Lift", Look.Mid);
            string bad = MissileSpec.Problem(d, p); GUI.color = bad == null ? Look.Lime : new Color(1, .65f, .3f); Look.Mid.wordWrap = true; GUI.Label(new Rect(10, yy + 20, 320, 40), bad ?? "Stable: flies nose first", Look.Mid); Look.Mid.wordWrap = false; GUI.color = o; GUI.DragWindow(new Rect(0, 0, 400, 42));
        }
        void BarWin(int _)
        {
            GUI.Label(new Rect(16, 12, 384, 30), "BDArmory: " + Target.Spec.about, Look.Label); if (Look.Button(new Rect(406, 12, 80, 30), "Done")) { Finish(); return; } if (Look.Button(new Rect(494, 12, 100, 30), "Save as...", false, true)) OpenSave();
        }

        // ---------------- designs
        void FreeCards() { if (cards != null) foreach (var c in cards) if (c.pic) Destroy(c.pic); cards = null; }
        void FillCards() { FreeCards(); scroll = Vector2.zero; Thumb.Fit f; cards = (mine ? MissileStore.Mine() : Presets.All()).Select(q => new Card { d = q, pic = Thumb.Draw(q, 330, 92, null, out f, null, 5, true), s = MissileSpec.Of(q) }).ToList(); }
        void PickWin(int _)
        {
            Header(picker, "Designs", null); bool was = mine; if (Look.Button(new Rect(780, 7, 110, 30), "Ready made", !mine)) mine = false; if (Look.Button(new Rect(898, 7, 110, 30), "My designs", mine)) mine = true; if (Look.Button(new Rect(1064, 7, 82, 30), "Close")) { showPicker = false; return; } if (was != mine || cards == null) FillCards();
            if (cards.Count == 0) { GUI.Label(new Rect(20, 60, 900, 40), "Nothing here yet. Use Save as... and keep it as a design to edit later.", Look.Label); GUI.DragWindow(new Rect(0, 0, 770, 42)); return; }
            var view = new Rect(12, 52, 1138, 626); scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, 1118, Mathf.Ceil(cards.Count / 3f) * 206), false, false);
            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i]; var r = new Rect(4 + i % 3 * 372, 4 + i / 3 * 206, 360, 196); GUI.Box(r, "", c.d.name == d.name ? Look.BoxOn : Look.Box); PicAt(new Rect(r.x + 15, r.y + 8, 330, 92), c.pic); GUI.Label(new Rect(r.x + 14, r.y + 104, 230, 24), c.d.name, Look.Big); GUI.Label(new Rect(r.x + 14, r.y + 127, 330, 22), c.s.about, Look.Small); var p = c.s.phys;
                GUI.Label(new Rect(r.x + 14, r.y + 156, 200, 30), p.mass.ToString("0") + " kg, " + (c.d.tail == TailStyle.Bomb ? "glides" : Dist(p.range)), Look.Label); if (Look.Button(new Rect(r.x + 226, r.y + 156, 122, 30), "Use this one", false, true)) { Load(c.d); showPicker = false; } if (mine && Look.Button(new Rect(r.x + 262, r.y + 104, 86, 26), "Delete")) { MissileStore.DeleteDesign(c.d); cards = null; break; }
            }
            GUI.EndScrollView(); GUI.DragWindow(new Rect(0, 0, 770, 42));
        }
        // ---------------- saving: the player picks how and where
        public void OpenSave() { Flush(true); showSaver = true; showPicker = false; saveName = d.name; saveError = null; saveWhere = Target.Spec.category == "Bombs" ? 1 : Target.Spec.category == "Torpedoes" ? 2 : 0; Thumb.Fit f; savePic = Thumb.Draw(d, 600, 112, null, out f, savePic, 8, true); }
        static readonly string[] Where = { "Missiles", "Bombs", "Torpedoes" };
        void SaveWin(int _)
        {
            Header(saver, "Save as", null); PicAt(new Rect(20, 50, 600, 112), savePic); GUI.Label(new Rect(20, 172, 100, 34), "Name", Look.Label); saveName = GUI.TextField(new Rect(120, 172, 500, 34), saveName, 32, Look.FieldLeft); GUI.Label(new Rect(20, 216, 500, 26), "How do you want to keep it?", Look.Bold);
            string[] a = { "Its own part", "A design to edit later", "Both" }, b = { "One solid part in the VAB and SPH parts list. The shape is locked.", "Stays in My designs and opens in this editor again.", "A finished part, plus a copy you can keep changing." };
            for (int i = 0; i < 3; i++) { var r = new Rect(20, 246 + i * 74, 600, 66); if (GUI.Button(r, "", i == saveHow ? Look.BoxOn : Look.Box)) saveHow = i; Look.Pic(new Rect(r.x + 14, r.y + 23, 20, 20), i == saveHow ? Look.Dot : Look.Ring, i == saveHow ? Look.Lime : Look.Dim); GUI.Label(new Rect(r.x + 48, r.y + 9, 500, 24), a[i], Look.Big); GUI.Label(new Rect(r.x + 48, r.y + 33, 540, 22), b[i], Look.Small); }
            float yy = 476; if (saveHow != 1) { GUI.Label(new Rect(20, yy, 500, 26), "Where should the part go in BDArmory?", Look.Bold); saveWhere = Look.Pick(new Rect(20, yy + 32, 600, 34), Where, saveWhere); }
            string note = saveError; bool warn = note != null; if (note == null && saveHow != 0 && MissileStore.HasDesign(saveName)) note = "This replaces your saved design with the same name."; if (note == null && saveHow != 1 && saveWhere == 2 && d.guide != Guide.Torpedo) note = "It will be listed under Torpedoes, but it still flies through the air."; if (note != null) { var o = GUI.color; if (warn) GUI.color = new Color(1, .75f, .5f); GUI.Label(new Rect(20, yy + 80, 600, 44), note, Look.Note); GUI.color = o; }
            if (Look.Button(new Rect(410, 644, 100, 32), "Cancel")) { showSaver = false; return; } if (Look.Button(new Rect(520, 644, 100, 32), saving ? "Saving" : "Save", false, true, !saving)) Save(saveName, saveHow, Where[saveWhere]); GUI.DragWindow(new Rect(0, 0, 640, 42));
        }
        /// <summary>how: 0 own part, 1 design, 2 both.</summary>
        public bool Save(string name, int how, string category)
        {
            if (MissileStore.Slug(name).Length == 0 || name.Trim().Length == 0) { saveError = "Give it a name first."; return false; } if (how != 1 && MissileStore.HasPart(name)) { saveError = "There is already a part called " + DesignText.CleanName(name) + ". Craft may be using it, so pick another name."; return false; }
            try
            {
                d.name = DesignText.CleanName(name); dirty = dirtyAll = true; Flush(true); var copy = DesignText.Copy(d); if (how != 0) MissileStore.SaveDesign(copy); if (how == 1) { showSaver = false; Say(d.name + " is in My designs"); return true; }
                saving = true; StartCoroutine(MissileStore.SavePart(copy, category, ok => { saving = false; showSaver = false; Say(ok ? copy.name + " is now in the parts list, under BDArmory, " + category : copy.name + " is saved. It will be in the parts list after you restart the game"); })); return true;
            }
            catch (Exception e) { saving = false; saveError = "Could not save: " + e.Message; Debug.LogError("[MissileFoundry] " + e); return false; }
        }
    }
}
