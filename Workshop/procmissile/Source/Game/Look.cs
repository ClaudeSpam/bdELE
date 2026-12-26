// Missile Foundry: colours, buttons and sliders of the editor windows.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
namespace MissileFoundry
{
    static class Look
    {
        public static readonly Color Lime = C(0xB9D532), Orange = C(0xE08A2E), Panel = C(0x2B3035), Head = C(0x3A4147), Well = C(0x1B2024), Edge = C(0x11161A), Key = C(0x4A535B), KeyHot = C(0x59646D), Dim = C(0x9AA4AB), Text = C(0xDFE3E6);
        static Color C(int h) { return new Color((h >> 16 & 255) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f); }
        public static Texture2D White, Dot, Ring, Plus; static Texture2D panel, key, keyHot, lime, orange, off, well, wellOn;
        public static GUIStyle Win, Label, Small, Bold, Big, Right, Mid, MidSmall, Btn, BtnOn, BtnGo, BtnOff, Field, FieldLeft, Track, Thumb, Box, BoxOn, Note;
        static Texture2D Round(Color fill, Color edge, int r)
        {
            int n = 2 * r + 4; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp }; float c = n / 2f;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float dx = Mathf.Max(0, Mathf.Abs(x + .5f - c) - (c - r)), dy = Mathf.Max(0, Mathf.Abs(y + .5f - c) - (c - r)), d = r - Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Clamp01(d + .5f); d = Mathf.Min(d, Mathf.Min(Mathf.Min(x, n - 1 - x), Mathf.Min(y, n - 1 - y)) + .5f); var q = Color.Lerp(edge, fill, Mathf.Clamp01(d - .8f)); q.a = a * fill.a; t.SetPixel(x, y, q); }
            t.Apply(); return t;
        }
        static Texture2D Disc(int n, float hole, bool plus) { var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave }; float c = n / 2f; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float px = x + .5f - c, py = y + .5f - c, d = Mathf.Sqrt(px * px + py * py), a = Mathf.Clamp01(c - d); if (hole > 0) a *= Mathf.Clamp01(d - c * hole); if (plus) a = Mathf.Max(a, (Mathf.Abs(px) < 1.6f && Mathf.Abs(py) < c * .5f || Mathf.Abs(py) < 1.6f && Mathf.Abs(px) < c * .5f) ? 1 : 0); t.SetPixel(x, y, new Color(1, 1, 1, a)); } t.Apply(); return t; }
        static GUIStyle St(Texture2D bg, Color text, int size, TextAnchor a, bool bold = false, int border = 6) { var s = new GUIStyle { fontSize = size, alignment = a, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, border = bg ? new RectOffset(border, border, border, border) : new RectOffset(), clipping = TextClipping.Clip, font = GUI.skin.font }; foreach (var q in new[] { s.normal, s.hover, s.active, s.focused, s.onNormal, s.onHover, s.onActive, s.onFocused }) { q.background = bg; q.textColor = text; } return s; }
        public static void Ready()
        {
            if (White) return; White = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave }; White.SetPixel(0, 0, Color.white); White.Apply(); Dot = Disc(32, 0, false); Ring = Disc(32, .72f, false); Plus = Disc(32, .8f, true);
            panel = Round(Panel, Edge, 7); key = Round(Key, Edge, 4); keyHot = Round(KeyHot, Edge, 4); lime = Round(Lime, Edge, 4); orange = Round(Orange, Edge, 4); off = Round(C(0x343B41), Edge, 4); well = Round(Well, Edge, 4); wellOn = Round(C(0x3C4526), Lime, 4);
            var dark = C(0x1C2208); Win = St(panel, Text, 15, TextAnchor.UpperLeft, false, 8); Label = St(null, C(0xC3CAD0), 15, TextAnchor.MiddleLeft); Small = St(null, Dim, 13, TextAnchor.MiddleLeft); Bold = St(null, Color.white, 15, TextAnchor.MiddleLeft, true); Big = St(null, Color.white, 16, TextAnchor.MiddleLeft, true); Right = St(null, Color.white, 15, TextAnchor.MiddleRight, true); Mid = St(null, Text, 14, TextAnchor.MiddleCenter); MidSmall = St(null, Dim, 13, TextAnchor.MiddleCenter);
            Btn = St(key, C(0xEEF1F3), 14, TextAnchor.MiddleCenter); Btn.hover.background = keyHot; BtnOn = St(lime, dark, 14, TextAnchor.MiddleCenter, true); BtnGo = St(orange, C(0x201204), 14, TextAnchor.MiddleCenter, true); BtnOff = St(off, C(0x6F7A82), 14, TextAnchor.MiddleCenter);
            Field = St(well, Color.white, 14, TextAnchor.MiddleRight); Field.padding = new RectOffset(6, 7, 0, 0); FieldLeft = St(well, Color.white, 15, TextAnchor.MiddleLeft); FieldLeft.padding = new RectOffset(10, 8, 0, 0); Track = St(null, Text, 1, TextAnchor.MiddleLeft); Thumb = St(null, Text, 1, TextAnchor.MiddleLeft); Thumb.fixedWidth = 14; Thumb.fixedHeight = 24;
            Box = St(well, Text, 14, TextAnchor.MiddleLeft); BoxOn = St(wellOn, Text, 14, TextAnchor.MiddleLeft); Note = St(null, Dim, 13, TextAnchor.UpperLeft); Note.wordWrap = true;
        }
        public static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, White); GUI.color = o; }
        public static void Pic(Rect r, Texture t, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, t); GUI.color = o; }
        public static void Line(Vector2 a, Vector2 b, Color c, float w) { var m = GUI.matrix; var d = b - a; float l = d.magnitude; if (l < .5f) return; GUI.matrix = m * Matrix4x4.TRS(a, Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg), Vector3.one); Fill(new Rect(0, -w / 2, l, w), c); GUI.matrix = m; }
        /// <summary>A slanted line for use inside a window, where Unity hides turned pictures: made of small upright pieces.</summary>
        public static void Steps(Vector2 a, Vector2 b, Color c, float w)
        {
            if (Event.current.type != EventType.Repaint) return; int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Min(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y)))); float h = w / 2;
            for (int i = 0; i < n; i++) { var p = Vector2.Lerp(a, b, i / (float)n); var q = Vector2.Lerp(a, b, (i + 1f) / n); Fill(Rect.MinMaxRect(Mathf.Min(p.x, q.x) - h, Mathf.Min(p.y, q.y) - h, Mathf.Max(p.x, q.x) + h, Mathf.Max(p.y, q.y) + h), c); }
        }
        public static bool Button(Rect r, string t, bool on = false, bool go = false, bool can = true) { if (!can) { GUI.Label(r, t, BtnOff); return false; } return GUI.Button(r, t, on ? BtnOn : go ? BtnGo : Btn); }

        static string editing, buffer;
        /// <summary>Name, slider and a number you can also type. scale turns the stored value into the shown one.</summary>
        public static float Slide(Rect r, string id, string name, float v, float lo, float hi, float scale = 1, string fmt = "0.00", string unit = "m")
        {
            GUI.Label(new Rect(r.x, r.y, 118, r.height), name, Label); var t = new Rect(r.x + 122, r.y, r.width - 122 - 92, r.height); float my = t.y + t.height / 2, f = Mathf.Clamp01((v - lo) / Mathf.Max(1e-6f, hi - lo)), x = t.x + 7 + (t.width - 14) * f;
            Fill(new Rect(t.x, my - 3, t.width, 6), Well); Fill(new Rect(t.x, my - 3, x - t.x, 6), Lime * .8f); Pic(new Rect(x - 8, my - 8, 16, 16), Dot, Color.white); float nv = GUI.HorizontalSlider(new Rect(t.x, my - 12, t.width, 24), v, lo, hi, Track, Thumb); if (Mathf.Abs(nv - v) > 1e-6f) v = nv;
            var fr = new Rect(r.xMax - 82, r.y + 4, 82, r.height - 8); GUI.SetNextControlName(id); string shown = (v * scale).ToString(fmt, CultureInfo.InvariantCulture) + (unit.Length > 0 ? " " + unit : ""); bool focus = GUI.GetNameOfFocusedControl() == id; if (focus && editing != id) { editing = id; buffer = shown; } if (!focus && editing == id) editing = null;
            string s = GUI.TextField(fr, focus ? buffer : shown, 12, Field); if (focus && s != buffer) { buffer = s; float p; var num = s.Replace(unit.Length > 0 ? unit : " ", "").Trim(); if (float.TryParse(num, NumberStyles.Float, CultureInfo.InvariantCulture, out p)) v = Mathf.Clamp(p / scale, Mathf.Min(lo, v), Mathf.Max(hi, v)); }
            if (focus && Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter)) GUI.FocusControl(null); return v;
        }
        /// <summary>A number in metres that can be typed.</summary>
        public static float Number(Rect r, string id, float v)
        {
            GUI.SetNextControlName(id); string shown = v.ToString("0.000", CultureInfo.InvariantCulture) + " m"; bool focus = GUI.GetNameOfFocusedControl() == id; if (focus && editing != id) { editing = id; buffer = shown; } if (!focus && editing == id) editing = null; string s = GUI.TextField(r, focus ? buffer : shown, 12, Field); float p;
            if (focus && s != buffer) { buffer = s; if (float.TryParse(s.Replace("m", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out p)) v = p; } if (focus && Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter)) GUI.FocusControl(null); return v;
        }
        /// <summary>A row of choices; returns the picked one.</summary>
        public static int Pick(Rect r, string[] names, int now) { float w = (r.width - 6 * (names.Length - 1)) / names.Length; for (int i = 0; i < names.Length; i++) if (Button(new Rect(r.x + i * (w + 6), r.y, w, r.height), names[i], i == now)) now = i; return now; }
    }
}
