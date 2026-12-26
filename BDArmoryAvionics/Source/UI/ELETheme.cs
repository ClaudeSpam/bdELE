using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// The look of every ELE window: dark glass panels, a thin accent line, flat buttons. All textures are generated once
    /// (no image files). Four accent colours; everything rebuilds when you change it.
    /// </summary>
    public static class ELETheme
    {
        public static readonly string[] AccentNames = { "Phosphor", "Ice", "Amber", "Crimson" };
        static readonly Color[] Accents = { new(0.36f, 0.86f, 0.56f), new(0.38f, 0.78f, 0.96f), new(0.98f, 0.73f, 0.27f), new(0.95f, 0.36f, 0.38f) };

        public static Color Accent => Accents[Mathf.Clamp(AvionicsSettings.Accent, 0, Accents.Length - 1)];
        public static readonly Color Text = new(0.88f, 0.92f, 0.93f);
        public static readonly Color Muted = new(0.55f, 0.62f, 0.65f);
        public static readonly Color Panel = new(0.047f, 0.058f, 0.068f, 0.95f);
        public static readonly Color Raised = new(0.105f, 0.125f, 0.142f, 0.97f);

        static int built = -1;
        static GUISkin skin;
        static GUIStyle button, selected, close, fieldStyle, card, title, body, small, value, nav, navOn, row;

        static void Ensure()
        {
            int want = Mathf.Clamp(AvionicsSettings.Accent, 0, Accents.Length - 1);
            if (built == want && skin != null) return;
            built = want;
            Build();
        }

        public static GUISkin Skin { get { Ensure(); return skin; } }
        public static GUIStyle Button { get { Ensure(); return button; } }
        public static GUIStyle Selected { get { Ensure(); return selected; } }
        public static GUIStyle Close { get { Ensure(); return close; } }
        public static GUIStyle Field { get { Ensure(); return fieldStyle; } }
        /// <summary>A raised panel inside a window.</summary>
        public static GUIStyle Card { get { Ensure(); return card; } }
        public static GUIStyle Title { get { Ensure(); return title; } }
        public static GUIStyle Body { get { Ensure(); return body; } }
        public static GUIStyle Small { get { Ensure(); return small; } }
        public static GUIStyle Value { get { Ensure(); return value; } }
        public static GUIStyle Nav { get { Ensure(); return nav; } }
        public static GUIStyle NavOn { get { Ensure(); return navOn; } }
        public static GUIStyle Row { get { Ensure(); return row; } }

        static void Build()
        {
            var a = Accent;
            if (skin != null) Object.Destroy(skin);
            skin = Object.Instantiate(HighLogic.Skin);
            skin.hideFlags = HideFlags.HideAndDontSave;

            // window: title band and accent line are part of the texture's unstretched top
            var win = Rounded(32, 48, 5, Panel, new Color(0.23f, 0.28f, 0.31f, 1f), (x, y, c) =>
                y < 21 ? Color.Lerp(new Color(0.12f, 0.145f, 0.165f, 0.98f), new Color(0.085f, 0.102f, 0.118f, 0.98f), y / 21f)
                : y == 21 ? new Color(a.r, a.g, a.b, 0.75f) : c);
            var w = new GUIStyle(skin.window) { border = new RectOffset(8, 8, 24, 8), padding = new RectOffset(8, 8, 24, 8), overflow = new RectOffset(0, 0, 0, 0), contentOffset = Vector2.zero, alignment = TextAnchor.UpperLeft, fontSize = 12, fontStyle = FontStyle.Bold, clipping = TextClipping.Clip, wordWrap = false };
            w.padding.top = 4; w.padding.left = 9;
            All(w, win, Text); w.onNormal.textColor = w.focused.textColor = Color.white; // the focused window's title is brighter
            w.normal.textColor = Muted;
            skin.window = w;

            var idle = Rounded(16, 16, 3, Raised, new Color(0.2f, 0.24f, 0.27f, 1f));
            var hover = Rounded(16, 16, 3, new Color(0.15f, 0.18f, 0.205f, 1f), new Color(a.r, a.g, a.b, 0.6f));
            var down = Rounded(16, 16, 3, new Color(a.r * 0.35f, a.g * 0.35f, a.b * 0.35f, 1f), a);
            var on = Rounded(16, 16, 3, new Color(a.r * 0.24f, a.g * 0.24f, a.b * 0.24f, 1f), new Color(a.r, a.g, a.b, 0.85f));
            var onHover = Rounded(16, 16, 3, new Color(a.r * 0.32f, a.g * 0.32f, a.b * 0.32f, 1f), a);
            var bright = Color.Lerp(a, Color.white, 0.45f);

            button = Flat(skin.button, idle, hover, down, Text, Color.white);
            selected = Flat(skin.button, on, onHover, down, bright, Color.white);
            close = Flat(skin.button, Clear, Rounded(16, 16, 3, new Color(0.45f, 0.12f, 0.12f, 1f), new Color(0.9f, 0.3f, 0.3f, 1f)), down, Muted, Color.white);
            close.padding = new RectOffset(0, 0, 0, 0);
            skin.button = button;

            var fieldTex = Rounded(16, 16, 3, new Color(0.025f, 0.032f, 0.038f, 1f), new Color(0.2f, 0.24f, 0.27f, 1f));
            var fieldOn = Rounded(16, 16, 3, new Color(0.025f, 0.032f, 0.038f, 1f), a);
            fieldStyle = new GUIStyle(skin.textField) { border = new RectOffset(5, 5, 5, 5), padding = new RectOffset(6, 6, 2, 2), fontSize = 12, alignment = TextAnchor.MiddleLeft, overflow = new RectOffset(0, 0, 0, 0) };
            All(fieldStyle, fieldTex, Text); fieldStyle.focused.background = fieldStyle.onFocused.background = fieldOn; fieldStyle.focused.textColor = fieldStyle.onFocused.textColor = Color.white;
            skin.textField = fieldStyle; skin.textArea = new GUIStyle(fieldStyle) { alignment = TextAnchor.UpperLeft, wordWrap = true };

            card = new GUIStyle(skin.box) { border = new RectOffset(5, 5, 5, 5), overflow = new RectOffset(0, 0, 0, 0), fontSize = 12 };
            All(card, Rounded(16, 16, 4, new Color(0.075f, 0.09f, 0.105f, 0.96f), new Color(0.16f, 0.19f, 0.215f, 1f)), Text);
            skin.box = card;

            // thin scrollbars and sliders
            var track = Rounded(12, 12, 5, new Color(0.03f, 0.038f, 0.045f, 1f), new Color(0.12f, 0.145f, 0.165f, 1f));
            var thumb = Rounded(12, 12, 5, new Color(0.3f, 0.36f, 0.4f, 1f), new Color(0.3f, 0.36f, 0.4f, 1f));
            var knob = Rounded(12, 12, 5, a, a);
            skin.verticalScrollbar = Bar(skin.verticalScrollbar, track, 9, 0); skin.verticalScrollbarThumb = Bar(skin.verticalScrollbarThumb, thumb, 9, 0);
            skin.horizontalScrollbar = Bar(skin.horizontalScrollbar, track, 0, 9); skin.horizontalScrollbarThumb = Bar(skin.horizontalScrollbarThumb, thumb, 0, 9);
            skin.horizontalSlider = Bar(skin.horizontalSlider, track, 0, 8); skin.horizontalSliderThumb = Bar(skin.horizontalSliderThumb, knob, 12, 12);
            skin.horizontalSliderThumb.margin = new RectOffset(0, 0, 0, 0); skin.horizontalSliderThumb.overflow = new RectOffset(0, 0, 2, 2);

            title = Lab(14, FontStyle.Bold, TextAnchor.MiddleLeft, Text);
            body = Lab(12, FontStyle.Normal, TextAnchor.MiddleLeft, Text);
            small = Lab(11, FontStyle.Normal, TextAnchor.MiddleLeft, Muted);
            value = Lab(12, FontStyle.Bold, TextAnchor.MiddleRight, bright);
            nav = Flat(skin.button, Clear, Solid(new Color(0.12f, 0.145f, 0.165f, 1f)), Solid(new Color(0.16f, 0.19f, 0.215f, 1f)), Muted, Color.white);
            nav.alignment = TextAnchor.MiddleLeft; nav.padding = new RectOffset(14, 4, 0, 0); nav.fontSize = 13;
            navOn = new GUIStyle(nav); All(navOn, Bar3(a), Color.white);
            row = Flat(skin.button, Clear, Solid(new Color(1f, 1f, 1f, 0.045f)), Solid(new Color(1f, 1f, 1f, 0.09f)), Text, Color.white);
            row.alignment = TextAnchor.MiddleLeft; row.padding = new RectOffset(6, 40, 0, 0);
        }

        static GUIStyle Lab(int size, FontStyle fs, TextAnchor anchor, Color c)
        {
            var s = new GUIStyle(skin.label) { fontSize = size, fontStyle = fs, alignment = anchor, wordWrap = false, clipping = TextClipping.Clip, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0), richText = false };
            s.normal.textColor = c; return s;
        }

        static void All(GUIStyle s, Texture2D t, Color c)
        {
            foreach (var st in new[] { s.normal, s.hover, s.active, s.focused, s.onNormal, s.onHover, s.onActive, s.onFocused }) { st.background = t; st.textColor = c; }
        }

        static GUIStyle Flat(GUIStyle from, Texture2D n, Texture2D h, Texture2D d, Color text, Color hoverText)
        {
            var s = new GUIStyle(from) { border = new RectOffset(5, 5, 5, 5), padding = new RectOffset(5, 5, 1, 1), overflow = new RectOffset(0, 0, 0, 0), contentOffset = Vector2.zero, fontSize = 12, fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip, wordWrap = false };
            All(s, n, text);
            s.hover.background = s.onHover.background = h; s.hover.textColor = s.onHover.textColor = hoverText;
            s.active.background = s.onActive.background = d; s.active.textColor = s.onActive.textColor = Color.white;
            return s;
        }

        static GUIStyle Bar(GUIStyle from, Texture2D t, float width, float height)
        {
            var s = new GUIStyle(from) { border = new RectOffset(5, 5, 5, 5), padding = new RectOffset(0, 0, 0, 0), overflow = new RectOffset(0, 0, 0, 0), fixedWidth = width, fixedHeight = height };
            All(s, t, Text); return s;
        }

        // ---- Textures ----

        static Texture2D clear;
        static Texture2D Clear => clear != null ? clear : clear = Solid(new Color(0, 0, 0, 0));

        static Texture2D New(int w, int h) => new(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };

        static Texture2D Solid(Color c)
        {
            var t = New(4, 4); var px = new Color[16]; for (int i = 0; i < 16; i++) px[i] = c;
            t.SetPixels(px); t.Apply(); return t;
        }

        /// <summary>Selected navigation entry: tinted, with an accent bar on its left edge.</summary>
        static Texture2D Bar3(Color a)
        {
            var t = New(16, 4);
            for (int x = 0; x < 16; x++) for (int y = 0; y < 4; y++) t.SetPixel(x, y, x < 3 ? a : new Color(a.r, a.g, a.b, 0.16f));
            t.Apply(); return t;
        }

        /// <summary>Rounded box with a one-pixel border; edit(x, y from the top, colour) can repaint the inside.</summary>
        static Texture2D Rounded(int w, int h, float r, Color fill, Color border, System.Func<int, int, Color, Color> edit = null)
        {
            var t = New(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float dx = Mathf.Max(r - px, px - (w - r), 0), dy = Mathf.Max(r - py, py - (h - r), 0);
                    // distance inside the outline
                    float inside = dx > 0 && dy > 0 ? r - Mathf.Sqrt(dx * dx + dy * dy) : Mathf.Min(Mathf.Min(px, w - px), Mathf.Min(py, h - py));
                    var c = edit != null ? edit(x, y, fill) : fill;
                    c = Color.Lerp(border, c, Mathf.Clamp01(inside - 0.5f));
                    c.a *= Mathf.Clamp01(inside + 0.5f);
                    t.SetPixel(x, h - 1 - y, c);
                }
            t.Apply(); return t;
        }

        // ---- Small widgets ----

        public static void Fill(Rect r, Color c) { if (Event.current.type != EventType.Repaint) return; var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o; }

        public static void Meter(Rect r, float frac, Color c)
        {
            Fill(r, new Color(1, 1, 1, 0.09f));
            Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(frac), r.height), c);
        }

        public static void Label(Rect r, string text, GUIStyle style, Color c) => AvionicsDraw.ColorLabel(r, text, style, c);

        /// <summary>The on/off pill at the right end of a row.</summary>
        public static void Pill(Rect rowRect, bool on)
        {
            if (Event.current.type != EventType.Repaint) return;
            var r = new Rect(rowRect.xMax - 34, rowRect.y + (rowRect.height - 14) / 2, 28, 14);
            (on ? Selected : Button).Draw(r, false, false, false, false);
            Fill(new Rect(on ? r.xMax - 12 : r.x + 2, r.y + 2, 10, 10), on ? Accent : Muted);
        }
    }
}
