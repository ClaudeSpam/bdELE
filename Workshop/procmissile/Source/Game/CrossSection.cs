// Missile Foundry: the cross-section editor. 32 points round one section of the body; pull them into any outline.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace MissileFoundry
{
    public partial class FoundryWindow
    {
        const int N = ShapePoint.Ring; const float Pad = 16; Rect ringRect = new Rect(0, 0, 440, 590); bool showRing, mirX = true, mirY, soft, moved; readonly HashSet<int> picked = new HashSet<int>(); static ShapePoint clip; float zoom = 1, span = 1.4f; Rect view = new Rect(Pad, 84, 408, 300);
        int ringGrab = -1; bool inView, boxing; Vector2 r0; V3[] start; Vector2 ex, ey; int ringOf = -1;
        bool RingOpen { get { return showRing && tab == 0 && sel >= 0 && d != null && sel < d.points.Count && !showPicker && !showSaver; } }
        public void OpenRing() { tab = 0; if (d.points.Count == 0) AddPoint(.5f); sel = Mathf.Clamp(sel, 0, d.points.Count - 1); showRing = true; picked.Clear(); }
        ShapePoint Section { get { return d.points[sel]; } }

        // ---- moving points
        static int Left(int i) { return (N - i) % N; } static int Under(int i) { return (N / 2 - i + N) % N; }
        void MovePicked(float dx, float dy)
        {   // the picked points move, their mirror partners follow, and with Soft on the neighbours come along a little
            var s = Section; var to = new Dictionary<int, Vector3>(); Action<int, float, float, float> Add = (i, x, y, w) => { Vector3 o; if (!to.TryGetValue(i, out o) || o.z < w) to[i] = new Vector3(x * w, y * w, w); };
            foreach (int i in picked) for (int k = soft ? -5 : 0; k <= (soft ? 5 : 0); k++)
                {
                    float w = k == 0 ? 1 : .5f + .5f * Mathf.Cos(Mathf.PI * k / 6f); int j = (i + k + N) % N; if (k != 0 && picked.Contains(j)) continue; Add(j, dx, dy, w); int a = Left(j), b = Under(j), c = Left(b);
                    if (mirX && !picked.Contains(a)) Add(a, -dx, dy, a == j ? w : w * .999f); if (mirY && !picked.Contains(b)) Add(b, dx, -dy, w * .999f); if (mirX && mirY && !picked.Contains(c)) Add(c, -dx, -dy, w * .998f);
                }
            Changing(); foreach (var q in to) { float x = start[q.Key].x + q.Value.x, y = start[q.Key].y + q.Value.y; if (mirX && Left(q.Key) == q.Key) x = 0; if (mirY && Under(q.Key) == q.Key) y = 0; MeshMaker.SetRingPoint(s, q.Key, x, y); }
        }
        V3[] Points() { var o = new V3[N]; for (int i = 0; i < N; i++) o[i] = MeshMaker.RingPoint(Section, i); return o; }
        void Keep3() { start = Points(); }
        void Each(Func<int, V3[], V3> f) { var o = Points(); Changing(); for (int i = 0; i < N; i++) { var q = f(i, o); MeshMaker.SetRingPoint(Section, i, q.x, q.y); } dirtyAll = true; }

        // ---- on the missile itself
        Vector3 OnBody(V3 q) { float r = Grip(Section.t), R = d.diameter / 2; return new Vector3(Section.shift * R + q.x * r, Section.lift * R + q.y * r, (Section.t - .5f) * d.Length); }
        void RingHandles(Action<Vector2, string, float, Color, Texture2D> knob)
        {
            Vector2 last = Screen2(OnBody(Curve(Section, 0))); for (int i = 1; i <= 64; i++) { var q = Screen2(OnBody(Curve(Section, i / 64f))); Look.Line(last, q, Look.Orange, 2); last = q; }
            for (int i = 0; i < N; i++) knob(Screen2(OnBody(MeshMaker.RingPoint(Section, i))), "vx:" + i, picked.Contains(i) ? 6 : 4, picked.Contains(i) ? Look.Orange : Color.white, Look.Dot);
        }
        void RingGrab(int i, Vector2 m)
        {
            if (!Event.current.shift && !picked.Contains(i)) picked.Clear(); picked.Add(i); ringGrab = i; inView = false; r0 = m; Keep3(); moved = false; var c = OnBody(start[i]); float z = .02f, r = Grip(Section.t); var o = Screen2(c); ex = (Screen2(c + new Vector3(z * r, 0, 0)) - o) / z; ey = (Screen2(c + new Vector3(0, z * r, 0)) - o) / z;
        }
        /// <summary>Drags on the missile; true while a ring point is held there.</summary>
        bool RingDrag(Event e, Vector2 m)
        {
            if (ringGrab < 0 || inView) return false; if (e.rawType == EventType.MouseUp) { ringGrab = -1; dirty = dirtyAll = true; return false; } if (e.type != EventType.MouseDrag) return false; e.Use(); var q = m - r0; float det = ex.x * ey.y - ex.y * ey.x, a, b;
            if (Mathf.Abs(det) > .12f * ex.magnitude * ey.magnitude) { a = (q.x * ey.y - q.y * ey.x) / det; b = (ex.x * q.y - ex.y * q.x) / det; } else if (ex.sqrMagnitude > ey.sqrMagnitude) { a = Vector2.Dot(q, ex) / Mathf.Max(100, ex.sqrMagnitude); b = 0; } else { a = 0; b = Vector2.Dot(q, ey) / Mathf.Max(100, ey.sqrMagnitude); } // seen from the side only one direction can be told
            MovePicked(Mathf.Clamp(a, -3, 3), Mathf.Clamp(b, -3, 3)); return true;
        }

        // ---- the window
        static V3 Curve(ShapePoint s, float t) { double a = t * Math.PI * 2; return MeshMaker.Skin(new ShapePoint(s.t, s.wide, s.tall, 0, s.square, s.taper) { dx = s.dx, dy = s.dy, sharp = s.sharp }, (float)Math.Sin(a), (float)Math.Cos(a), 1, 0, 0); }
        float Px { get { return view.height / 2 / (span * zoom); } }
        Vector2 ToView(V3 q) { return new Vector2(view.x + view.width / 2 + q.x * Px, view.y + view.height / 2 - q.y * Px); }
        void Outline(ShapePoint s, Color c, float w) { Vector2 last = ToView(Curve(s, 0)); for (int i = 1; i <= 64; i++) { var q = ToView(Curve(s, i / 64f)); if (view.Contains(last) && view.Contains(q)) Look.Steps(last, q, c, w); last = q; } }
        void Go(int to) { sel = Mathf.Clamp(to, 0, d.points.Count - 1); picked.Clear(); zoom = 1; }
        static readonly string[] ShapeNames = { "Round", "Box", "Diamond", "Triangle", "Hexagon", "Stealth" };
        static readonly float[][] Polygons = { null, new[] { -.9f, .9f, .9f, .9f, .9f, -.9f, -.9f, -.9f }, new[] { 0, 1.1f, 1.25f, 0, 0, -1.1f, -1.25f, 0 }, new[] { 0, 1.15f, 1.15f, -.75f, -1.15f, -.75f }, new[] { -.55f, .95f, .55f, .95f, 1.1f, 0, .55f, -.95f, -.55f, -.95f, -1.1f, 0 }, Presets.Stealth };
        public void Shape(int i) { Changing(); var s = Section; if (i == 0) { float a = s.lift, b = s.shift; s.Round(); s.lift = a; s.shift = b; } else MeshMaker.SetPolygon(s, Polygons[i]); picked.Clear(); dirtyAll = true; }
        void RingWin(int _)
        {
            var e = Event.current; var m = e.mousePosition; var s = Section; float r = Grip(s.t); Header(ringRect, "Cross-section", null); if (Look.Button(new Rect(346, 7, 82, 30), "Close")) { showRing = false; return; }
            if (Look.Button(new Rect(Pad, 48, 34, 30), "<", false, false, sel > 0)) { Go(sel - 1); return; } GUI.Label(new Rect(Pad + 38, 48, 140, 30), "Section " + (sel + 1) + " of " + d.points.Count, Look.Mid); if (Look.Button(new Rect(Pad + 182, 48, 34, 30), ">", false, false, sel < d.points.Count - 1)) { Go(sel + 1); return; }
            if (Look.Button(new Rect(Pad + 228, 48, 92, 30), "Add loop", false, false, d.points.Count < 12)) { AddPoint(sel < d.points.Count - 1 ? (s.t + d.points[sel + 1].t) / 2 : (s.t + d.points[sel - 1].t) / 2); picked.Clear(); return; } if (Look.Button(new Rect(Pad + 326, 48, 82, 30), "Delete", false, false, sel > 0 && sel < d.points.Count - 1)) { RemovePoint(); picked.Clear(); if (d.points.Count == 0) showRing = false; return; }
            if (ringOf != sel || ringGrab < 0 && !boxing && e.type == EventType.Layout) { ringOf = sel; float far = 1; for (int i = 0; i < N; i++) { var q = MeshMaker.RingPoint(s, i); far = Mathf.Max(far, Mathf.Abs(q.y), Mathf.Abs(q.x) * view.height / view.width); } span = far * 1.22f; }
            // grid, axes, the sections before and after, then this one
            Look.Fill(view, Look.Well); float cell = r * span * zoom > .8f ? .5f : r * span * zoom > .3f ? .1f : .05f, step = cell / r * Px; if (step > 3) for (int k = 0; k * step < view.width / 2; k++) foreach (int g in new[] { -1, 1 }) { float x = view.x + view.width / 2 + g * k * step, yy = view.y + view.height / 2 + g * k * step; Look.Fill(new Rect(x, view.y, 1, view.height), k == 0 ? new Color(.35f, .62f, .30f) : new Color(.19f, .22f, .25f)); if (k * step < view.height / 2) Look.Fill(new Rect(view.x, yy, view.width, 1), k == 0 ? new Color(.68f, .28f, .26f) : new Color(.19f, .22f, .25f)); }
            GUI.Label(new Rect(view.x + 6, view.yMax - 22, 200, 20), "One square is " + (cell * 100).ToString("0") + " cm", Look.Small); if (sel > 0) Outline(d.points[sel - 1], new Color(.36f, .42f, .47f), 1); if (sel < d.points.Count - 1) Outline(d.points[sel + 1], new Color(.36f, .42f, .47f), 1); Outline(s, Look.Lime, 2);
            int hot = -1; float near = 13 * 13; var at = new Vector2[N]; for (int i = 0; i < N; i++) { at[i] = ToView(MeshMaker.RingPoint(s, i)); float q = (m - at[i]).sqrMagnitude; if (q < near && view.Contains(m)) { near = q; hot = i; } }
            for (int i = 0; i < N; i++) { if (!view.Contains(at[i])) continue; bool on = picked.Contains(i); float z = i == hot || i == ringGrab ? 7 : on ? 6 : 4.5f; Look.Pic(new Rect(at[i].x - z - 1.5f, at[i].y - z - 1.5f, 2 * z + 3, 2 * z + 3), Look.Dot, Look.Edge); Look.Pic(new Rect(at[i].x - z, at[i].y - z, 2 * z, 2 * z), Look.Dot, on ? Look.Orange : Color.white); if (i % 4 == 0 || on || i == hot) { var o = (at[i] - view.center).normalized * 17; GUI.Label(new Rect(at[i].x + o.x - 15, at[i].y + o.y - 10, 30, 20), i.ToString(), Look.MidSmall); } }
            if (boxing) { var b = Box(m); Look.Fill(b, new Color(1, .6f, .2f, .14f)); }
            if (e.type == EventType.ScrollWheel && view.Contains(m)) { zoom = Mathf.Clamp(zoom * (e.delta.y > 0 ? 1.12f : .89f), .25f, 3); e.Use(); }
            if (e.type == EventType.MouseDown && e.button == 0 && view.Contains(m))
            {
                GUI.FocusControl(null); r0 = m; moved = false; if (hot >= 0) { if (e.shift && picked.Contains(hot)) picked.Remove(hot); else { if (!e.shift && !picked.Contains(hot)) picked.Clear(); picked.Add(hot); ringGrab = hot; inView = true; Keep3(); } } else { if (!e.shift) picked.Clear(); boxing = true; } e.Use();
            }
            if (e.type == EventType.MouseDrag && (boxing || ringGrab >= 0 && inView)) { if (ringGrab >= 0) { var q = (m - r0) / Px; if (moved || (m - r0).sqrMagnitude > 9) { moved = true; MovePicked(q.x, -q.y); } } e.Use(); }
            if (e.rawType == EventType.MouseUp) { if (boxing) { var b = Box(m); for (int i = 0; i < N; i++) if (b.Contains(at[i])) picked.Add(i); boxing = false; } if (ringGrab >= 0 && inView) { ringGrab = -1; inView = false; if (moved) dirty = dirtyAll = true; } }
            // how points move
            float y1 = 392; mirX = Look.Button(new Rect(Pad, y1, 98, 28), "Mirror sides", mirX) ? !mirX : mirX; mirY = Look.Button(new Rect(Pad + 103, y1, 112, 28), "Mirror top", mirY) ? !mirY : mirY; soft = Look.Button(new Rect(Pad + 220, y1, 90, 28), "Soft pull", soft) ? !soft : soft; bool sh = s.sharp > .5f, sh2 = Look.Button(new Rect(Pad + 315, y1, 93, 28), "Sharp edges", sh) ? !sh : sh; if (sh != sh2) { Changing(); s.sharp = sh2 ? 1 : 0; dirtyAll = true; }
            y1 += 36; if (picked.Count > 0)
            {
                var o = Points(); float mx = 0, my = 0; foreach (int i in picked) { mx += o[i].x / picked.Count; my += o[i].y / picked.Count; } GUI.Label(new Rect(Pad, y1, 110, 28), picked.Count == 1 ? "Point " + picked.First() : picked.Count + " points", Look.Label); bool typing = GUIUtility.hotControl == 0; float nx = Number(new Rect(Pad + 112, y1, 140, 28), "across", mx * r), ny = Number(new Rect(Pad + 268, y1, 140, 28), "up", my * r); if (Mathf.Abs(nx - mx * r) > 6e-4f || Mathf.Abs(ny - my * r) > 6e-4f) { Keep3(); MovePicked(nx / r - mx, ny / r - my); if (typing) dirtyAll = true; }
            }
            else GUI.Label(new Rect(Pad, y1, 408, 28), "Drag a point. Drag a box or hold Shift for several.", Look.Small);
            y1 += 36; for (int i = 0; i < 6; i++) if (Look.Button(new Rect(Pad + i * 68.4f, y1, 66, 28), ShapeNames[i])) { Shape(i); return; }
            y1 += 34; if (Look.Button(new Rect(Pad, y1, 98, 28), "Copy")) { clip = s.Clone(); Say("Section copied"); } if (Look.Button(new Rect(Pad + 103, y1, 98, 28), "Paste", false, false, clip != null)) { Changing(); PasteTo(s); dirtyAll = true; } if (Look.Button(new Rect(Pad + 206, y1, 202, 28), "Use on the whole missile")) { Changing(); clip = s.Clone(); foreach (var q in d.points) if (q != s) PasteTo(q); dirtyAll = true; }
            y1 += 34; if (Look.Button(new Rect(Pad, y1, 98, 28), "Turn left")) Turn(1); if (Look.Button(new Rect(Pad + 103, y1, 98, 28), "Turn right")) Turn(-1); if (Look.Button(new Rect(Pad + 206, y1, 98, 28), "Smooth out")) Each((i, o) => (o[(i + N - 1) % N] + o[(i + 1) % N]) * .25f + o[i] * .5f); if (Look.Button(new Rect(Pad + 310, y1, 98, 28), "Even sides")) Each((i, o) => { V3 a = o[i], b = o[Left(i)]; return i == Left(i) ? new V3(0, a.y, 0) : new V3((a.x - b.x) / 2, (a.y + b.y) / 2, 0); });
            GUI.DragWindow(new Rect(0, 0, 340, 42));
        }
        Rect Box(Vector2 m) { return Rect.MinMaxRect(Mathf.Max(view.x, Mathf.Min(m.x, r0.x)), Mathf.Max(view.y, Mathf.Min(m.y, r0.y)), Mathf.Min(view.xMax, Mathf.Max(m.x, r0.x)), Mathf.Min(view.yMax, Mathf.Max(m.y, r0.y))); }
        static void PasteTo(ShapePoint s) { var c = clip.Clone(); c.t = s.t; c.lift = s.lift; c.shift = s.shift; s.wide = c.wide; s.tall = c.tall; s.square = c.square; s.taper = c.taper; s.sharp = c.sharp; s.dx = c.dx; s.dy = c.dy; }
        void Turn(int way) { float a = Mathf.PI * 2 / N * way, sn = Mathf.Sin(a), cs = Mathf.Cos(a); Each((i, o) => { var q = o[(i + way + N) % N]; return new V3(q.x * cs - q.y * sn, q.x * sn + q.y * cs, 0); }); }
        float Number(Rect r, string name, float v) { GUI.Label(new Rect(r.x, r.y, 52, r.height), name, Look.Label); return Look.Number(new Rect(r.x + 54, r.y, r.width - 54, r.height), "ring" + name + sel, v); }
    }
}
