using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

using BDArmory.Control;
using BDArmory.Extensions;
using BDArmory.CounterMeasure;
using BDArmory.Radar;
using BDArmory.Settings;
using BDArmory.Targeting;
using BDArmory.UI;
using BDArmory.Weapons;

namespace BDArmory.Avionics
{
    /// <summary>What a cockpit screen shows. Five groups along the bottom, up to four pages in each down the right side.</summary>
    public class MfdPages
    {
        public static readonly string[] Groups = { "WPN", "RADAR", "CAM", "SYS", "ELE" };
        static readonly string[][] Tabs = { new[] { "FIGHT", "PANEL", "GUARD", "DEFND" }, new[] { "SCOPE", "TRGTS", "WARN", "GPS" }, new[] { "VIEW", "POD", "3D", "MAP" }, new[] { "DAMG", "ENGN", "AUTO", "AI", "FLY" }, new[] { "MENU", "LIST", "C2", "WAR", "WING" } };
        public int group; readonly int[] tab = new int[5];
        public string top, bottom;                  // key names printed at the edge by screens with keys there
        public Func<int, Rect> groupAt, tabAt;
        public Action<int> topKey, bottomKey;       // touching those names
        public bool native;                         // the screen draws this page itself; only the names are ours
        public void Show(string window) { Go(4, 1); listed = window; }

        readonly MfdScreen scr; Vessel vessel => scr.prop != null && scr.prop.part != null ? scr.prop.part.vessel : FlightGlobals.ActiveVessel;
        static MissileFire WM => BDArmorySetup.Instance != null ? BDArmorySetup.Instance.ActiveWeaponManager : null;
        public MfdPages(MfdScreen s) { scr = s; }

        // ---------------- keys: arrows move a marker between the buttons, ENTER presses the marked one ----------------
        readonly List<Rect> spots = new(); readonly List<string> names = new(); List<Rect> last = new(); public List<string> Names = new();
        int mark = -1, press = -1; float markUntil; string error; float errorUntil; Vector2 scroll; string scrolling = ""; bool zoomed;
        public void Failed(Exception x) { if (error != x.Message) Debug.LogWarning("[ELE MFD] " + x); error = x.Message; errorUntil = Time.unscaledTime + 3; }

        /// <summary>For tests: the middle of a button.</summary>
        public bool Where(string name, out Vector2 at) { int i = Names.FindIndex(n => n.StartsWith(name)); at = i < 0 ? default : last[i].center; return i >= 0; }

        /// <summary>0 up, 1 down, 2 enter, 3 escape, 4 home, 5 right, 6 left, 7 next page, 8 previous page.</summary>
        public void Key(int k)
        {
            markUntil = Time.unscaledTime + 6;
            if (k == 7 || k == 8) { Tab((tab[group] + (k == 7 ? 1 : Tabs[group].Length - 1)) % Tabs[group].Length); return; }
            if (k == 4) { Tab(0); return; }
            if (k == 3) { listed = null; mark = -1; return; }
            if (k == 2) { if (mark >= 0) press = mark; return; }
            if (scrolling != "" && (k == 0 || k == 1)) { scroll.y = Mathf.Max(0, scroll.y + (k == 0 ? -90 : 90)); return; }
            if (last.Count == 0) return; if (mark < 0 || mark >= last.Count) { mark = 0; return; }
            var dir = k == 0 ? Vector2.down : k == 1 ? Vector2.up : k == 5 ? Vector2.right : Vector2.left; int best = -1; float score = 1e9f; var c = last[mark].center;
            for (int i = 0; i < last.Count; i++) { if (i == mark) continue; var d = last[i].center - c; float along = Vector2.Dot(d, dir); if (along < 4) continue; float s = along + 2.5f * Mathf.Abs(Vector2.Dot(d, new Vector2(dir.y, -dir.x))); if (s < score) { score = s; best = i; } }
            if (best >= 0) mark = best;
        }
        public void Go(int g, int t = -1) { if (g != group) { mark = -1; listed = null; } group = g; if (t >= 0) tab[g] = t; Fresh(); }
        public void Tab(int t) { tab[group] = t; listed = null; Fresh(); }
        void Fresh() { zoomed = false; scroll = Vector2.zero; scr.nextDraw = 0; mark = -1; }
        public string Page => Tabs[group][tab[group]];

        // ---------------- looks ----------------
        static GUIStyle big, mid, small, btn, tabs; static Texture2D flat;
        static readonly Color cBack = new(.05f, .075f, .085f), cEdge = new(.16f, .24f, .27f), cText = new(.88f, .93f, .94f), cDim = new(.52f, .62f, .65f), cGo = new(.30f, .95f, .52f), cWarn = new(1f, .70f, .22f), cBad = new(1f, .32f, .25f);
        static void Styles()
        {
            if (big != null && flat != null) return; flat = Texture2D.whiteTexture; var f = ELETheme.Body.font;
            GUIStyle S(int size, TextAnchor a, FontStyle b = FontStyle.Normal) => new() { font = f, fontSize = size, alignment = a, fontStyle = b, clipping = TextClipping.Clip, wordWrap = false, richText = true, normal = { textColor = Color.white } };
            big = S(26, TextAnchor.MiddleLeft, FontStyle.Bold); mid = S(19, TextAnchor.MiddleLeft); small = S(16, TextAnchor.MiddleLeft); btn = S(18, TextAnchor.MiddleCenter, FontStyle.Bold); tabs = S(17, TextAnchor.MiddleCenter, FontStyle.Bold);
        }
        static void Fill(Rect r, Color c) { if (Event.current.type != EventType.Repaint) return; var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, flat); GUI.color = o; }
        static void Edge(Rect r, Color c, float w = 2) { Fill(new Rect(r.x, r.y, r.width, w), c); Fill(new Rect(r.x, r.yMax - w, r.width, w), c); Fill(new Rect(r.x, r.y, w, r.height), c); Fill(new Rect(r.xMax - w, r.y, w, r.height), c); }
        static void Say(Rect r, string s, GUIStyle st, Color c) { if (Event.current.type != EventType.Repaint) return; var o = GUI.contentColor; GUI.contentColor = c; GUI.Label(r, s, st); GUI.contentColor = o; }

        bool Spot(Rect r, string name) { int i = spots.Count; spots.Add(r); names.Add(name); if (i == mark && Time.unscaledTime < markUntil) Edge(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Color.white, 3); if (press == i && Event.current.type == EventType.Repaint) { press = -1; return true; } return false; }
        bool Btn(Rect r, string s, bool on = false, Color? tint = null, bool able = true)
        {
            var c = tint ?? cGo; bool hot = able && r.Contains(Event.current.mousePosition);
            Fill(r, on ? new Color(c.r * .30f, c.g * .30f, c.b * .30f) : hot ? new Color(.11f, .16f, .18f) : cBack); Edge(r, on ? c : hot ? cDim : cEdge, on ? 3 : 2); Say(r, s, btn, !able ? cEdge : on ? c : cText);
            bool k = Spot(r, s), hit = GUI.Button(r, GUIContent.none, GUIStyle.none); if ((k || hit) && able) { scr.nextDraw = 0; return true; } return false;
        }
        static void Bar(Rect r, float k, Color c) { Fill(r, cBack); Fill(new Rect(r.x + 2, r.y + 2, (r.width - 4) * Mathf.Clamp01(k), r.height - 4), c); Edge(r, cEdge, 1); }

        // ---------------- frame ----------------
        const float RightW = 92; float y0, y1; Rect body;
        public void Draw()
        {
            Styles(); if (native) { Labels(top, 0, topKey); Labels(bottom, 608, bottomKey); return; } GUI.skin = ELETheme.Skin; bool lay = Event.current.type == EventType.Layout; if (lay || Event.current.type == EventType.Repaint) { spots.Clear(); names.Clear(); }
            y0 = 6; y1 = MfdScreen.Size;
            if (top != null) { Fill(new Rect(0, 0, 640, 32), cBack); Fill(new Rect(0, 32, 640, 2), cEdge); y0 = 38; }
            if (bottom != null) { y1 = 606; Fill(new Rect(0, 608, 640, 32), cBack); Fill(new Rect(0, 606, 640, 2), cEdge); }
            Labels(top, 0, topKey); Labels(bottom, 608, bottomKey);
            for (int i = 0; i < 5; i++)
            {
                var r = groupAt != null ? groupAt(i) : new Rect(6 + i * 106, y1 - 38, 102, 34); bool on = group == i; Fill(r, on ? new Color(.10f, .30f, .17f) : cBack); Fill(new Rect(r.x, r.y, r.width, 3), on ? cGo : cEdge); Say(r, Groups[i], tabs, on ? cGo : cDim);
                if (Spot(r, Groups[i]) | GUI.Button(r, GUIContent.none, GUIStyle.none)) Go(i);
            }
            for (int i = 0; i < Tabs[group].Length; i++)
            {
                var r = tabAt != null ? tabAt(i) : new Rect(640 - RightW + 4, y0 + i * 46, RightW - 8, 40); bool on = tab[group] == i; Fill(r, on ? new Color(.10f, .30f, .17f) : cBack); Fill(new Rect(r.xMax - 3, r.y, 3, r.height), on ? cGo : cEdge); Say(r, Tabs[group][i], tabs, on ? cGo : cText);
                if (Spot(r, Tabs[group][i]) | GUI.Button(r, GUIContent.none, GUIStyle.none)) Tab(i);
            }
            body = new Rect(8, y0, 640 - RightW - 10, (groupAt != null ? groupAt(0).y : y1 - 38) - y0 - 6); scrolling = "";
            if (vessel == null || vessel != FlightGlobals.ActiveVessel) Middle("STANDBY", "this craft is not the one being flown");
            else switch (Page)
                {
                    case "FIGHT": Fight(); break;
                    case "PANEL": Window("PANEL", "NO WEAPON MANAGER", "put one on this craft"); break;
                    case "GUARD": Guard(); break;
                    case "DEFND": Defend(); break;
                    case "SCOPE": Scope(); break;
                    case "TRGTS": Targets(); break;
                    case "WARN": Warn(); break;
                    case "GPS": EleWindow("GPS"); break;
                    case "VIEW": View(); break;
                    case "POD": PodPage(); break;
                    case "3D": EleWindow("Radar3D"); break;
                    case "MAP": Map(); break;
                    case "DAMG": Damage(); break;
                    case "ENGN": Engines(); break;
                    case "AUTO": Auto(); break;
                    case "AI": Ai(); break;
                    case "FLY": Fly(); break;
                    case "WING": Wing(); break;
                    case "MENU": Host(body, "hub", new Rect(0, 0, Hub.Width, Hub.Height), _ => Hub.Draw(Hub.Width, Hub.Height, () => { }), "ENHANCED LETHALITY"); break;
                    case "LIST": List(); break;
                    case "C2": EleWindow("Console"); break;
                    case "WAR": EleWindow("EW"); break;
                }
            if (error != null && Time.unscaledTime < errorUntil) Say(new Rect(12, body.yMax - 24, body.width, 22), error, small, cBad); else error = null;
            if (Event.current.type == EventType.Repaint) { last = new List<Rect>(spots); Names = new List<string>(names); }
        }
        static readonly int[] keyCol = { 1, 7, 12, 18, 23, 29, 34 };
        static void Labels(string s, float y, Action<int> press) { if (s == null) return; var p = s.Split(','); for (int i = 0; i < p.Length && i < 7; i++) { bool on = p[i].StartsWith("*"); var t = on ? p[i].Substring(1) : p[i]; var r = new Rect(keyCol[i] * 16 - 8, y + 2, t.Length * 14 + 16, 28); Say(r, t, small, on ? cWarn : cText); if (press != null && GUI.Button(new Rect(r.x - 6, y, Mathf.Max(r.width, 80), 32), GUIContent.none, GUIStyle.none)) press(i); } }
        void Middle(string a, string b) { Say(new Rect(body.x, body.center.y - 40, body.width, 34), a, Centre(big), cWarn); Say(new Rect(body.x, body.center.y, body.width, 26), b, Centre(small), cDim); }
        static readonly Dictionary<GUIStyle, GUIStyle> centred = new(); static GUIStyle Centre(GUIStyle s) { if (!centred.TryGetValue(s, out var c)) centred[s] = c = new GUIStyle(s) { alignment = TextAnchor.MiddleCenter }; return c; }

        // ---------------- BDArmory's and ELE's own windows ----------------
        /// <summary>A window, scaled to the width of the page; scrolls if it is taller.</summary>
        void Host(Rect at, string key, Rect win, Action<int> draw, string title, bool dark = true)
        {
            if (win.width < 40) win.width = 400; if (win.height < 40) win.height = 100; float s = Mathf.Min(at.width / win.width, 1.7f); if (win.height * s > at.height && win.height * s < at.height * 1.25f) s = at.height / win.height;
            bool small = s < .97f; if (small && zoomed) s = 1.2f; float vw = Mathf.Min(at.width, win.width * s), vh = Mathf.Min(at.height, win.height * s), overX = win.width * s - vw, overY = win.height * s - vh; var here = new Rect(at.x + (at.width - vw) / 2, at.y, vw, vh);
            if (small || overY > 1)
            {   // too big for the glass: keys at the right move it, or show it close up
                scrolling = overY > 1 ? key : ""; if (Event.current.type == EventType.ScrollWheel && at.Contains(Event.current.mousePosition)) scroll.y += Event.current.delta.y * 18;
                float bx = 640 - RightW + 4, bw = RightW - 8, half = (bw - 4) / 2, by = tabAt != null ? tabAt(3).yMax + 14 : y0 + 192;
                if (small && Btn(new Rect(bx, by, bw, 38), zoomed ? "FIT" : "CLOSER", zoomed)) { zoomed = !zoomed; scroll = Vector2.zero; } if (small) by += 44;
                if (overY > 1) { if (Btn(new Rect(bx, by, half, 38), "\u25B2")) scroll.y -= 140; if (Btn(new Rect(bx + half + 4, by, half, 38), "\u25BC")) scroll.y += 140; by += 44; }
                if (overX > 1) { if (Btn(new Rect(bx, by, half, 38), "\u25C4")) scroll.x -= 200; if (Btn(new Rect(bx + half + 4, by, half, 38), "\u25BA")) scroll.x += 200; }
                if (overY > 1) { float len = vh * vh / (win.height * s); Fill(new Rect(at.xMax + 1, here.y + (vh - len) * Mathf.Clamp01(scroll.y / overY), 4, len), cDim); }
            }
            scroll = new Vector2(Mathf.Clamp(scroll.x, 0, overX), Mathf.Clamp(scroll.y, 0, overY));
            var m = GUI.matrix; var skin = GUI.skin; int depth = 0;
            try
            {
                GUI.matrix = m * Matrix4x4.TRS(new Vector3(here.x, here.y, 0), Quaternion.identity, new Vector3(s, s, 1));
                GUI.BeginGroup(new Rect(0, 0, vw / s, vh / s)); depth++; GUI.BeginGroup(new Rect(-scroll.x / s, -scroll.y / s, win.width, win.height)); depth++;
                Fill(new Rect(0, 0, win.width, win.height), new Color(.045f, .055f, .065f)); if (dark) Say(new Rect(8, 1, win.width - 40, 20), title, ELETheme.Small, cDim);
                draw(0);
            }
            finally { while (depth-- > 0) GUI.EndGroup(); GUI.matrix = m; GUI.skin = skin; }
        }
        void Window(string key, string no, string hint, Rect? at = null)
        {
            var w = MfdWindows.Get(key); if (w == null) { Middle("NOT AVAILABLE", key); return; }
            w.wanted = Time.unscaledTime; if (!w.ready()) { Middle(no, hint); return; }
            GUI.skin = key == "AI" || key == "CRAFTS" || key == "PANEL" || key == "SETTINGS" ? BDArmorySetup.BDGuiSkin : null; Host(at ?? body, key, w.rect(), w.draw, w.title, key != "PANEL" && key != "SETTINGS" && key != "AI");
        }
        void EleWindow(string name) { if (!MfdWindows.Want(name, out var f, out var r)) { Middle("STARTING", ""); return; } GUI.skin = ELETheme.Skin; Host(body, name, r, id => f(id), MfdWindows.Ele.First(x => x.name == name).title); }

        // ---------------- weapons ----------------
        bool trigger;
        public void Released() { if (trigger) { trigger = false; Guns(false); } }
        public void Closed() { Released(); if (cam != null) { cam.Release(); UnityEngine.Object.Destroy(cam); cam = null; } }
        internal static void Guns(bool on) { var wm = WM; if (wm == null) return; var p = new KSPActionParam(KSPActionGroup.None, on ? KSPActionType.Activate : KSPActionType.Deactivate); if (on) wm.AGFireGunsToggle(p); else foreach (var g in wm.vessel.FindPartModulesImplementing<ModuleWeapon>()) g.AGFireToggle(p); }
        internal static bool Shoots(IBDWeapon w) { if (w == null) return false; var c = w.GetWeaponClass(); return c == WeaponClasses.Gun || c == WeaponClasses.Rocket || c == WeaponClasses.DefenseLaser; }

        void Weapon(int i) => Pick(WM, i);
        internal static void Pick(MissileFire wm, int i)
        {
            var w = wm.weaponArray[i];
            // BDArmory only counts a gun's rounds once it is switched on, and drops a gun that seems empty
            if (Shoots(w)) foreach (var g in wm.vessel.FindPartModulesImplementing<ModuleWeapon>()) if (g.ammoCount <= 0) { var d = PartResourceLibrary.Instance.GetDefinition(g.ammoName); if (d != null) { g.part.GetConnectedResourceTotals(d.id, out double have, out double _); g.ammoCount = have; } }
            wm.CycleWeapon(i);
        }

        int listPage; float fired;
        void Fight()
        {
            var wm = WM; if (wm == null) { Middle("NO WEAPON MANAGER", "put one on this craft"); return; }
            float x = body.x, y = body.y, w = body.width; var sw = wm.selectedWeapon; string state = BDAShortcuts.State(wm, out var col);
            Say(new Rect(x, y, w, 32), sw == null || wm.weaponIndex <= 0 ? "NO WEAPON PICKED" : sw.GetShortName(), big, sw == null ? cDim : cText);
            if (sw?.GetWeaponModule() is ModuleWeapon g) Say(new Rect(x, y, w - 4, 32), $"{g.ammoCount:F0} rounds", Right(mid), cGo); else if (sw != null) Say(new Rect(x, y, w - 4, 32), $"{Left(wm, sw)} left", Right(mid), cGo);
            Say(new Rect(x, y + 32, w, 24), state, small, col); y += 62;
            float c = (w - 18) / 4; Rect Q(int i, float yy, float h = 44) => new(x + i * (c + 6), yy, c, h);
            bool radar = wm.radars.Any(r => r != null && r.radarEnabled); var pod = MfdWindows.Pod;
            if (Btn(Q(0, y), wm.isArmed ? "ARMED" : "SAFE", wm.isArmed, cBad)) wm.ToggleArm();
            if (Btn(Q(1, y), "GUARD", wm.guardMode, cWarn)) wm.ToggleGuardMode();
            if (Btn(Q(2, y), "RADAR", radar, null, wm.radars.Count > 0)) Radar(wm, !radar);
            if (Btn(Q(3, y), "POD", pod != null, null, vessel.FindPartModuleImplementing<ModuleTargetingCamera>() != null)) PodSwitch(pod);
            y += 54;
            var list = new List<int>(); if (wm.weaponArray != null) for (int i = 1; i < wm.weaponArray.Length; i++) if (wm.weaponArray[i] != null) list.Add(i);
            float foot = body.yMax - 124; int rows = Mathf.Max(1, (int)((foot - y) / 42)), per = rows * 2, pages = Mathf.Max(1, (list.Count + per - 1) / per); listPage = Mathf.Clamp(listPage, 0, pages - 1); if (pages > 1) { per -= 1; pages = (list.Count + per - 1) / per; listPage = Mathf.Clamp(listPage, 0, pages - 1); }
            float half = (w - 6) / 2; int k = 0; foreach (int i in list.Skip(listPage * per).Take(per)) { var r = new Rect(x + k % 2 * (half + 6), y + k / 2 * 42, half, 38); k++; var a = wm.weaponArray[i]; if (Btn(r, a.GetShortName() + (Shoots(a) ? "" : $"  x{Left(wm, a)}"), i == wm.weaponIndex)) Weapon(i); }
            if (list.Count == 0) Say(new Rect(x, y, w, 30), "nothing left to fire", mid, cDim);
            if (pages > 1 && Btn(new Rect(x + half + 6, y + (rows - 1) * 42, half, 38), $"MORE  {listPage + 1}/{pages}")) listPage = (listPage + 1) % pages;
            // foot: target line, countermeasures, trigger
            y = foot; var t = AvionicsContacts.Selected; Say(new Rect(x, y, w, 26), t == null ? "no target selected" : $"{(t.radarLocked ? "LOCKED  " : "")}{t.name}   {t.range / 1000:0.0} km", small, t == null ? cDim : t.radarLocked ? cWarn : t.IFFColor); y += 28;
            float fw = 150, b = (w - fw - 18) / 3; Rect F(int i, int j) => new(x + i * (b + 6), y + j * 48, b, 44);
            if (Btn(F(0, 0), "NEXT TGT")) AvionicsContacts.Cycle(1); if (Btn(F(1, 0), "LOCK", t != null && t.radarLocked, cWarn, t != null)) { if (!radar) Radar(wm, true); if (t.radarLocked) AvionicsContacts.Unlock(t); else { AvionicsContacts.Lock(t); if (wm.vesselRadarData != null) wm.vesselRadarData.SlaveTurrets(); } }
            if (Btn(F(2, 0), "NO WPN", wm.weaponIndex <= 0)) wm.CycleWeapon(0);
            var kinds = cms.Where(c => Droppers(c.t).Any()).Select(c => c.t).ToList(); foreach (var d in new[] { CMDropper.CountermeasureTypes.Flare, CMDropper.CountermeasureTypes.Chaff }) if (kinds.Count < 2 && !kinds.Contains(d)) kinds.Add(d);
            for (int i = 0; i < 2; i++) { var kind = kinds[i]; int left = Count(kind); if (Btn(F(i, 1), left > 0 ? $"{kind.ToString().ToUpper()} {left}" : kind.ToString().ToUpper(), false, null, left > 0)) Drop(kind); }
            var jam = vessel.FindPartModulesImplementing<ModuleECMJammer>(); bool jams = jam.Any(j => j.jammerEnabled); if (Btn(F(2, 1), "JAMMER", jams, cWarn, jam.Count > 0)) foreach (var j in jam) if (jams) j.DisableJammer(); else j.EnableJammer();
            var fire = new Rect(body.xMax - fw, y, fw, 92); bool can = sw != null && wm.weaponIndex > 0 && !wm.guardMode, hot = trigger || Time.unscaledTime - fired < .4f; Fill(fire, hot ? cBad : new Color(can ? .35f : .08f, .06f, .05f)); Edge(fire, can ? cBad : cEdge, 4); Say(fire, wm.guardMode ? "GUARD\nFIRES" : can ? "FIRE" : "PICK\nWEAPON", Centre(big), hot ? Color.black : can ? Color.white : cDim);
            bool key = Spot(fire, "FIRE"); if (can && (key || Event.current.type == EventType.MouseDown && fire.Contains(Event.current.mousePosition)))
            {
                if (Shoots(sw)) { Guns(true); trigger = true; if (key) burst = Time.time + 1.2f; } else { fired = Time.unscaledTime; wm.AGFire(new KSPActionParam(KSPActionGroup.None, KSPActionType.Activate)); }
            }
        }
        float burst;
        static readonly Dictionary<GUIStyle, GUIStyle> righted = new(); static GUIStyle Right(GUIStyle s) { if (!righted.TryGetValue(s, out var c)) righted[s] = c = new GUIStyle(s) { alignment = TextAnchor.MiddleRight }; return c; }
        static int Left(MissileFire wm, IBDWeapon w) { int n = 0; string s = w.GetShortName(); foreach (var m in wm.vessel.FindPartModulesImplementing<Weapons.Missiles.MissileBase>()) if (m.GetShortName() == s && !m.HasFired) n += m is Weapons.Missiles.MissileLauncher l && l.multiLauncher != null && l.multiLauncher.isClusterMissile == false && l.multiLauncher.missileSpawner != null ? Mathf.Max(1, (int)l.multiLauncher.missileSpawner.ammoCount) : 1; return Mathf.Max(n, 1); }
        void Radar(MissileFire wm, bool on) { foreach (var r in wm.radars.ToList()) if (r != null) { if (on) r.EnableRadar(); else r.DisableRadar(); } }
        void PodSwitch(ModuleTargetingCamera pod) { if (pod != null) pod.DisableCamera(); else vessel.FindPartModuleImplementing<ModuleTargetingCamera>()?.EnableCamera(); }

        void Guard()
        {
            var wm = WM; if (wm == null) { Middle("NO WEAPON MANAGER", "put one on this craft"); return; }
            float x = body.x, y = body.y, w = body.width, h = 46;
            if (Btn(new Rect(x, y, w, 56), wm.guardMode ? "GUARD IS ON" : "GUARD IS OFF", wm.guardMode, cWarn)) wm.ToggleGuardMode(); y += 60; Say(new Rect(x, y, w, 24), BDAShortcuts.State(wm, out var col), small, col); y += 30;
            void Step(string name, string val, Action<int> f) { Say(new Rect(x, y, 200, h), name, mid, cDim); if (Btn(new Rect(x + w - 260, y, 60, h - 6), "-")) f(-1); Say(new Rect(x + w - 196, y, 128, h - 6), val, Centre(mid), cText); if (Btn(new Rect(x + w - 60, y, 60, h - 6), "+")) f(1); y += h; }
            float Range(float v, int d) { float s = v >= 50000 ? 10000 : v >= 10000 ? 5000 : v >= 2000 ? 1000 : 250; if (d < 0 && v <= 2000) s = 250; return Mathf.Clamp(v + d * s, 500, 200000); }
            Step("Looks out to", $"{wm.guardRange / 1000:0.##} km", d => wm.guardRange = Mathf.Min(Range(wm.guardRange, d), BDArmorySettings.MAX_GUARD_VISUAL_RANGE)); Step("Guns out to", $"{wm.gunRange / 1000:0.##} km", d => wm.gunRange = Mathf.Min(Range(wm.gunRange, d), wm.maxGunRange));
            Step("Scan angle", $"{wm.guardAngle:0}", d => wm.guardAngle = Mathf.Clamp(wm.guardAngle + d * 30, 30, 360)); Step("Missiles a target", $"{wm.maxMissilesOnTarget:0}", d => wm.maxMissilesOnTarget = Mathf.Clamp(wm.maxMissilesOnTarget + d, 1, MissileFire.maxAllowableMissilesOnTarget)); Step("Targets for turrets", $"{wm.multiTargetNum:0}", d => wm.multiTargetNum = Mathf.Clamp(wm.multiTargetNum + d, 1, 10));
            y += 6; Say(new Rect(x, y, w, 22), "MAY SHOOT AT", small, cDim); y += 26; float c = (w - 18) / 4;
            if (Btn(new Rect(x, y, c, 44), "AIR", wm.engageAir)) wm.ToggleEngageAir(); if (Btn(new Rect(x + c + 6, y, c, 44), "MISSILE", wm.engageMissile)) wm.ToggleEngageMissile(); if (Btn(new Rect(x + 2 * (c + 6), y, c, 44), "GROUND", wm.engageSrf)) wm.ToggleEngageSrf(); if (Btn(new Rect(x + 3 * (c + 6), y, c, 44), "SEA", wm.engageSLW)) wm.ToggleEngageSLW();
            y += 52; if (y + 44 < body.yMax) { Say(new Rect(x, y, 200, 44), "Team", mid, cDim); if (Btn(new Rect(x + w - 260, y, 260, 42), wm.Team?.Name ?? "?")) wm.NextTeam(); }
        }

        IEnumerable<CMDropper> Droppers(CMDropper.CountermeasureTypes t) => vessel.FindPartModulesImplementing<CMDropper>().Where(d => d.cmType == t);
        int Count(CMDropper.CountermeasureTypes t) { int n = 0; foreach (var d in Droppers(t)) n += Mathf.Max(0, d.cmCount); return n; }
        void Drop(CMDropper.CountermeasureTypes t) { foreach (var d in Droppers(t)) d.DropCM(); }
        static readonly (CMDropper.CountermeasureTypes t, string name)[] cms = { (CMDropper.CountermeasureTypes.Flare, "FLARES"), (CMDropper.CountermeasureTypes.Chaff, "CHAFF"), (CMDropper.CountermeasureTypes.Smoke, "SMOKE"), (CMDropper.CountermeasureTypes.Decoy, "DECOYS"), (CMDropper.CountermeasureTypes.Bubbles, "BUBBLES") };
        readonly Dictionary<CMDropper.CountermeasureTypes, int> full = new();
        void Defend()
        {
            float x = body.x, y = body.y, w = body.width; var th = ThreatWarning.Threats; var topT = ThreatWarning.Top;
            Say(new Rect(x, y, w, 32), topT == null ? "NO THREATS" : $"{th.Count} THREAT{(th.Count == 1 ? "" : "S")}: {topT.Kind}", big, topT == null ? cGo : topT.Color); y += 40;
            var fit = cms.Where(c => Droppers(c.t).Any()).ToList(); if (fit.Count == 0) { Say(new Rect(x, y, w, 26), "no countermeasures on this craft", small, cDim); y += 32; }
            foreach (var (t, name) in fit) { int n = Count(t); Say(new Rect(x, y, 130, 48), name, mid, cText); full.TryGetValue(t, out int max); if (n > max) full[t] = max = n; max = Mathf.Max(1, max); Bar(new Rect(x + 130, y + 14, w - 340, 20), n / (float)max, n < max * .25f ? cWarn : cGo); Say(new Rect(x + w - 204, y, 60, 48), n.ToString(), Centre(mid), n == 0 ? cBad : cText); if (Btn(new Rect(x + w - 136, y + 2, 136, 44), "DROP", false, null, n > 0)) Drop(t); y += 52; }
            if (fit.Count > 1 && Btn(new Rect(x, y, w, 50), "DROP EVERYTHING", false, cBad)) foreach (var (t, _) in fit) Drop(t); if (fit.Count > 1) y += 58;
            var jam = vessel.FindPartModulesImplementing<ModuleECMJammer>(); if (jam.Count > 0) { bool on = jam.Any(j => j.jammerEnabled); if (Btn(new Rect(x, y, w, 48), on ? "JAMMER IS ON" : "JAMMER IS OFF", on, cWarn)) foreach (var j in jam) if (on) j.DisableJammer(); else j.EnableJammer(); y += 56; }
            foreach (var t in th.Take(Mathf.Max(0, (int)((body.yMax - y) / 26)))) { Say(new Rect(x, y, w, 24), t.Kind, small, t.Color); y += 26; }
        }

        // ---------------- radar ----------------
        void Scope()
        {
            var wm = WM; if (wm == null) { Middle("NO WEAPON MANAGER", "put one on this craft"); return; }
            float x = body.x, y = body.y, w = body.width, c = (w - 18) / 4; bool on = wm.radars.Any(r => r != null && r.radarEnabled), ir = wm.irsts.Any(r => r != null && r.irstEnabled); var t = AvionicsContacts.Selected; Rect Q(int i) => new(x + i * (c + 6), y, c, 42);
            if (Btn(Q(0), "RADAR", on, null, wm.radars.Count > 0)) Radar(wm, !on); if (Btn(Q(1), "IRST", ir, null, wm.irsts.Count > 0)) foreach (var r in wm.irsts.ToList()) if (r != null) { if (ir) r.DisableIRST(); else r.EnableIRST(); }
            if (Btn(Q(2), "NEXT TGT")) AvionicsContacts.Cycle(1); if (Btn(Q(3), "LOCK", t != null && t.radarLocked, cWarn, t != null)) { if (t.radarLocked) AvionicsContacts.Unlock(t); else AvionicsContacts.Lock(t); }
            Window("RADAR", wm.radars.Count + wm.irsts.Count == 0 ? "NO RADAR FITTED" : "RADAR IS OFF", wm.radars.Count + wm.irsts.Count == 0 ? "" : "press RADAR to switch it on", new Rect(x, y + 48, w, body.height - 48));
        }
        void Warn()
        {
            var wm = WM; var top = ThreatWarning.Top; Say(new Rect(body.x, body.y, body.width, 30), top == null ? "NO THREATS" : top.Kind, big, top == null ? cGo : top.Color);
            Window("RWR", "NO WARNING RECEIVER", wm != null && wm.rwr != null ? "it is switched off on the part" : "fit one to see enemy radars and missiles", new Rect(body.x, body.y + 36, body.width, body.height - 36));
        }
        int pickPage;
        void Targets()
        {
            float x = body.x, y = body.y, w = body.width; var own = (Vector3)vessel.CoM; var all = AvionicsContacts.Contacts.Where(c => c.vessel != vessel && !c.isMissile).OrderBy(c => c.iff == IFF.Friendly).ThenBy(c => (c.position - own).sqrMagnitude).ToList(); var sel = AvionicsContacts.Selected;
            int rows = Mathf.Max(1, (int)((body.height - 90) / 46)), pages = Mathf.Max(1, (all.Count + rows - 1) / rows); pickPage = Mathf.Clamp(pickPage, 0, pages - 1); Say(new Rect(x, y, w, 30), $"{all.Count(c => c.iff == IFF.Hostile)} HOSTILE   {all.Count(c => c.iff == IFF.Friendly)} FRIENDLY", big, cText); y += 36;
            if (all.Count == 0) Say(new Rect(x, y + 20, w, 30), "nothing on the sensors", Centre(mid), cDim);
            foreach (var c in all.Skip(pickPage * rows).Take(rows)) { var r = new Rect(x, y, w, 42); bool on = sel != null && c.Key == sel.Key; Fill(r, on ? new Color(.10f, .22f, .26f) : cBack); Fill(new Rect(r.x, r.y, 5, r.height), c.IFFColor); Say(new Rect(r.x + 14, r.y, w - 190, 42), c.name ?? "unknown", mid, on ? Color.white : cText); Say(new Rect(r.xMax - 180, r.y, 172, 42), $"{(c.radarLocked ? "LOCK  " : "")}{(c.position - own).magnitude / 1000:0.0} km", Right(mid), c.radarLocked ? cWarn : cDim); if (Spot(r, "target") | GUI.Button(r, GUIContent.none, GUIStyle.none)) AvionicsContacts.Select(c); y += 46; }
            y = body.yMax - 46; float b = (w - 24) / 5; Rect Q(int i) => new(x + i * (b + 6), y, b, 44); bool has = sel != null;
            if (Btn(Q(0), "LOCK", has && sel.radarLocked, cWarn, has)) { if (sel.radarLocked) AvionicsContacts.Unlock(sel); else AvionicsContacts.Lock(sel); } if (Btn(Q(1), "LOOK", false, null, has && MfdWindows.Pod != null)) { AvionicsContacts.SlewCamera(sel); Go(2, 1); } if (Btn(Q(2), "GPS", false, null, has)) { AvionicsContacts.MakeGPS(sel); } if (Btn(Q(3), "NEXT")) AvionicsContacts.Cycle(1); if (Btn(Q(4), $"{pickPage + 1}/{pages}", false, null, pages > 1)) pickPage = (pickPage + 1) % pages;
        }

        // ---------------- cameras ----------------
        RenderTexture cam; int camAt; float fov = 40, range = 20000; float camNext;
        /// <summary>Camera pictures are taken between frames, not while the page is drawn.</summary>
        public void Prepare()
        {
            if (trigger && burst > 0 && Time.time > burst) { burst = 0; Released(); }
            if (Page != "VIEW" || vessel == null || Time.unscaledTime < camNext) return; camNext = Time.unscaledTime + .07f; var src = CamFeed.Sources(vessel); if (src.Count == 0) return; camAt = (camAt % src.Count + src.Count) % src.Count;
            if (cam == null) { cam = new RenderTexture(512, 512, 24); cam.Create(); } var a = RenderTexture.active; CamFeed.Render(src[camAt], fov, cam); RenderTexture.active = a;
        }
        void View()
        {
            var src = CamFeed.Sources(vessel); if (src.Count == 0) { Middle("NO CAMERA", "fit a Hullcam or a targeting pod"); return; }
            float x = body.x, y = body.y, w = body.width, c = (w - 18) / 4; var pic = new Rect(x, y, w, body.height - 50); if (cam != null && Event.current.type == EventType.Repaint) GUI.DrawTexture(pic, cam, ScaleMode.ScaleAndCrop, false); Edge(pic, cEdge); var m = pic.center; Fill(new Rect(m.x - 40, m.y - 1, 30, 2), cGo); Fill(new Rect(m.x + 10, m.y - 1, 30, 2), cGo); Fill(new Rect(m.x - 1, m.y - 40, 2, 30), cGo); Fill(new Rect(m.x - 1, m.y + 10, 2, 30), cGo);
            Fill(new Rect(pic.x, pic.y, pic.width, 28), new Color(0, 0, 0, .55f)); Say(new Rect(pic.x + 8, pic.y, w, 28), $"{src[camAt % src.Count].name}    {camAt + 1} of {src.Count}    x{60 / fov:0.#}", small, cGo); y = body.yMax - 44; Rect Q(int i) => new(x + i * (c + 6), y, c, 44);
            if (Btn(Q(0), "CAMERA -")) camAt--; if (Btn(Q(1), "CAMERA +")) camAt++; if (Btn(Q(2), "ZOOM -")) fov = Mathf.Min(70, fov * 1.6f); if (Btn(Q(3), "ZOOM +")) fov = Mathf.Max(.5f, fov / 1.6f); camAt = (camAt % src.Count + src.Count) % src.Count;
        }
        void PodPage()
        {
            var pod = MfdWindows.Pod; bool fit = vessel.FindPartModuleImplementing<ModuleTargetingCamera>() != null; if (!fit) { Middle("NO TARGETING POD", "fit one to look at and mark targets"); return; }
            float x = body.x, y = body.y, w = body.width, c = (w - 12) / 3; if (Btn(new Rect(x, y, c, 42), pod != null ? "POD ON" : "POD OFF", pod != null)) PodSwitch(pod); var t = AvionicsContacts.Selected; if (Btn(new Rect(x + c + 6, y, c, 42), "TO TARGET", false, null, t != null && pod != null)) AvionicsContacts.SlewCamera(t); if (Btn(new Rect(x + 2 * (c + 6), y, c, 42), "NEXT TGT")) AvionicsContacts.Cycle(1);
            Window("POD", "POD IS OFF", "press POD OFF to switch it on", new Rect(x, y + 48, w, body.height - 48));
        }
        void Map()
        {
            float x = body.x, w = body.width, r = Mathf.Min(w, body.height - 54) / 2 - 18; var o = new Vector2(body.center.x, body.y + r + 22); Vector3 up = vessel.upAxis, f = Vector3.ProjectOnPlane(vessel.ReferenceTransform.up, up).normalized; if (f.sqrMagnitude < .1f) f = Vector3.ProjectOnPlane(-vessel.ReferenceTransform.forward, up).normalized; var rt = Vector3.Cross(up, f); var north = Vector3.ProjectOnPlane(vessel.mainBody.transform.up, up).normalized;
            for (int i = 1; i <= 3; i++) Ring(o, r * i / 3, cEdge); Fill(new Rect(o.x - r, o.y, 2 * r, 1), cEdge); Fill(new Rect(o.x, o.y - r, 1, 2 * r), cEdge); var n = new Vector2(Vector3.Dot(north, rt), -Vector3.Dot(north, f)) * (r + 10); Say(new Rect(o.x + n.x - 12, o.y + n.y - 12, 24, 24), "N", Centre(small), cBad); Fill(new Rect(o.x - 3, o.y - 9, 6, 18), Color.white);
            Contact hit = null; foreach (var c in AvionicsContacts.Contacts) { if (c.vessel == vessel) continue; var d = c.position - (Vector3)vessel.CoM; var p = new Vector2(Vector3.Dot(d, rt), -Vector3.Dot(d, f)) / range * r; if (p.magnitude > r) continue; p += o; bool on = c.Key == AvionicsContacts.SelectedKey; float s = c.isMissile ? 4 : 7; Fill(new Rect(p.x - s, p.y - s, 2 * s, 2 * s), c.IFFColor); if (on) { Edge(new Rect(p.x - 14, p.y - 14, 28, 28), Color.white); Say(new Rect(p.x + 18, p.y - 12, 200, 24), c.name, small, Color.white); } if (GUI.Button(new Rect(p.x - 16, p.y - 16, 32, 32), GUIContent.none, GUIStyle.none)) hit = c; }
            if (hit != null) AvionicsContacts.Select(hit); float y = body.yMax - 44, b = (w - 12) / 3; if (Btn(new Rect(x, y, b, 44), "CLOSER")) range = Mathf.Max(1250, range / 2); Say(new Rect(x + b + 6, y, b, 44), $"{range / 1000:0.##} km", Centre(mid), cText); if (Btn(new Rect(x + 2 * (b + 6), y, b, 44), "WIDER")) range = Mathf.Min(320000, range * 2);
        }
        static Texture2D ringTex; static void Ring(Vector2 o, float r, Color c)
        {
            if (Event.current.type != EventType.Repaint) return; if (ringTex == null) { const int N = 256; ringTex = new Texture2D(N, N, TextureFormat.ARGB32, true) { hideFlags = HideFlags.HideAndDontSave }; var px = new Color[N * N]; for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { float d = new Vector2(i - 127.5f, j - 127.5f).magnitude; px[j * N + i] = new Color(1, 1, 1, Mathf.Clamp01(1.6f - Mathf.Abs(d - 125.5f))); } ringTex.SetPixels(px); ringTex.Apply(); }
            var k = GUI.color; GUI.color = c * 1.3f; GUI.DrawTexture(new Rect(o.x - r, o.y - r, 2 * r, 2 * r), ringTex); GUI.color = k;
        }

        // ---------------- the craft ----------------
        int rowAt; List<(string n, float hp, float t)> worst = new(); float worstNext;
        void Damage()
        {
            if (Time.unscaledTime > worstNext && Event.current.type == EventType.Repaint)
            {
                worstNext = Time.unscaledTime + .5f; worst.Clear(); foreach (var p in vessel.parts) { float f = 1; var hp = p.Modules.GetModule("HitpointTracker"); if (hp != null && hp.Fields.GetValue("Hitpoints") is float a && hp.Fields.GetValue("maxHitPoints") is float m && m > 0) f = a / m; worst.Add((p.partInfo.title, f, (float)(p.temperature / p.maxTemp))); }
                worst = worst.OrderBy(q => q.hp).ThenByDescending(q => q.t).ToList();
            }
            float x = body.x, y = body.y, w = body.width; int hurt = worst.Count(q => q.hp < .98f), rows = (int)((body.height - 92) / 30); Say(new Rect(x, y, w, 32), hurt == 0 ? "NO DAMAGE" : $"{hurt} PART{(hurt == 1 ? "" : "S")} HIT", big, hurt == 0 ? cGo : cWarn); Say(new Rect(x, y, w, 32), $"crew {vessel.GetCrewCount()}", Right(mid), cDim); y += 40; rowAt = Mathf.Clamp(rowAt, 0, Mathf.Max(0, worst.Count - rows));
            foreach (var (n, hp, t) in worst.Skip(rowAt).Take(rows)) { var c = hp < .33f ? cBad : hp < .75f ? cWarn : cGo; Say(new Rect(x, y, w - 210, 28), n, small, hp < .98f ? cText : cDim); Bar(new Rect(x + w - 200, y + 6, 120, 16), hp, c); Say(new Rect(x + w - 74, y, 74, 28), t > .6f ? "HOT" : $"{hp * 100:0}%", Right(small), t > .6f ? cBad : c); y += 30; }
            y = body.yMax - 44; float b = (w - 6) / 2; if (Btn(new Rect(x, y, b, 44), "BACK", false, null, rowAt > 0)) rowAt -= rows; if (Btn(new Rect(x + b + 6, y, b, 44), "MORE", false, null, rowAt + rows < worst.Count)) rowAt += rows;
        }
        float Share(string res, out double have) { have = 0; var d = PartResourceLibrary.Instance.GetDefinition(res); if (d == null) return 0; vessel.GetConnectedResourceTotals(d.id, out have, out double m); return m > 0 ? (float)(have / m) : 0; }
        void Engines()
        {
            float x = body.x, y = body.y, w = body.width; Say(new Rect(x, y, w, 32), $"{vessel.srfSpeed:0} m/s   MACH {vessel.mach:0.00}", big, cText); Say(new Rect(x, y + 32, w, 26), $"{vessel.altitude:0} m   climb {vessel.verticalSpeed:0} m/s   {vessel.geeForce:0.0} g", mid, cDim); y += 66;
            foreach (var (n, r) in new[] { ("FUEL", "LiquidFuel"), ("POWER", "ElectricCharge") }) { float k = Share(r, out double a); Say(new Rect(x, y, 90, 32), n, mid, cDim); Bar(new Rect(x + 90, y + 4, w - 190, 24), k, k < .2f ? cWarn : cGo); Say(new Rect(x + w - 92, y, 92, 32), $"{a:0}", Right(mid), cText); y += 38; }
            Say(new Rect(x, y, 90, 32), "THRUST", mid, cDim); Bar(new Rect(x + 90, y + 4, w - 190, 24), vessel.ctrlState.mainThrottle, cGo); Say(new Rect(x + w - 92, y, 92, 32), $"{vessel.ctrlState.mainThrottle * 100:0}%", Right(mid), cText); y += 44;
            var en = vessel.FindPartModulesImplementing<ModuleEngines>(); var bl = vessel.FindPartModulesImplementing<ModuleEngineBlock>(); var ro = vessel.FindPartModulesImplementing<ModuleHeliRotor>();
            foreach (var b in bl.Take(2)) { Say(new Rect(x, y, w, 26), b.status, small, b.running ? cGo : cDim); y += 26; } foreach (var r in ro.Take(1)) { Say(new Rect(x, y, w, 26), "Rotor: " + r.status, small, cGo); y += 26; } foreach (var g in en.GroupBy(e => e.part.partInfo.title).Take(4)) { Say(new Rect(x, y, w - 110, 26), $"{g.Count()} x {g.Key}", small, g.Any(e => e.EngineIgnited) ? cGo : cDim); Say(new Rect(x, y, w, 26), g.Any(e => e.EngineIgnited) ? $"{g.Sum(e => e.finalThrust):0} kN" : "off", Right(small), cText); y += 26; }
            y = body.yMax - 94; float c = (w - 12) / 3; Rect Q(int i) => new(x + i % 3 * (c + 6), y + i / 3 * 50, c, 44); var ag = vessel.ActionGroups; var tr = vessel.FindPartModuleImplementing<ModuleELETruck>(); bool run = bl.Any(b => b.running) || en.Any(e => e.EngineIgnited) || tr != null && tr.running;
            if (Btn(Q(0), "ENGINES", run, null, tr != null || bl.Count + en.Count > 0)) { if (tr != null) tr.running = !run; foreach (var b in bl) if (run) b.StopEngine(); else b.StartEngine(); if (bl.Count == 0) foreach (var e in en) if (run) e.Shutdown(); else e.Activate(); }
            void G(int i, string n, KSPActionGroup g) { if (Btn(Q(i), n, ag[g])) ag.ToggleGroup(g); } G(1, "GEAR", KSPActionGroup.Gear); G(2, "BRAKES", KSPActionGroup.Brakes); G(3, "LIGHTS", KSPActionGroup.Light); G(4, "SAS", KSPActionGroup.SAS); G(5, "RCS", KSPActionGroup.RCS);
        }
        void Auto()
        {
            var fc = ModuleVTOLAssist.For(vessel); if (fc == null) { Middle("NO FLIGHT COMPUTER", "this page works a VTOL's autopilot; see AI for the AI pilot"); return; }
            float x = body.x, y = body.y, w = body.width; bool on = fc.mode == VTOLMode.Auto; if (Btn(new Rect(x, y, w, 56), on ? "AUTOPILOT IS ON" : "AUTOPILOT IS OFF", on, cWarn)) { if (on) fc.Disengage("off"); else fc.EngageAP(); } y += 74;
            void Step(string name, string val, string now, Action<int> f) { Say(new Rect(x, y, 130, 46), name, mid, cDim); Say(new Rect(x + 130, y, 130, 46), now, small, cDim); if (Btn(new Rect(x + w - 260, y, 60, 46), "-")) f(-1); Say(new Rect(x + w - 196, y, 132, 46), val, Centre(mid), cText); if (Btn(new Rect(x + w - 60, y, 60, 46), "+")) f(1); y += 56; }
            Step("HEIGHT", $"{fc.apAlt:0} m", $"now {(fc.apAGL ? vessel.radarAltitude : vessel.altitude):0}", d => fc.apAlt = Mathf.Max(fc.apAGL ? 3 : -50, fc.apAlt + d * 25)); Step("SPEED", $"{fc.apSpeed:0} m/s", $"now {vessel.srfSpeed:0}", d => fc.apSpeed = Mathf.Max(0, fc.apSpeed + d * 5)); Step("HEADING", $"{fc.apHeading:000}", "", d => fc.apHeading = Mathf.Repeat(fc.apHeading + d * 10, 360));
            y += 8; float b = (w - 6) / 2; if (Btn(new Rect(x, y, b, 50), "HOVER HERE")) fc.EngageAP(true); if (Btn(new Rect(x + b + 6, y, b, 50), fc.apAGL ? "ABOVE GROUND" : "ABOVE SEA")) { double gr = vessel.altitude - vessel.radarAltitude; fc.apAlt = (float)Math.Round(fc.apAGL ? fc.apAlt + gr : Math.Max(3, fc.apAlt - gr)); fc.apAGL = !fc.apAGL; }
        }
        void Ai()
        {
            var ai = vessel.FindPartModulesImplementing<BDGenericAIBase>().FirstOrDefault(); if (ai == null) { Middle("NO AI PILOT", "fit one and it can fly or drive this craft for you"); return; }
            if (Btn(new Rect(body.x, body.y, body.width, 46), ai.pilotEnabled ? "AI PILOT IS FLYING" : "AI PILOT IS OFF", ai.pilotEnabled, cWarn)) ai.TogglePilot(); Window("AI", "NOT AVAILABLE", "", new Rect(body.x, body.y + 54, body.width, body.height - 54));
        }

        /// <summary>Flight display: horizon with a climb ladder, speed and height tapes, heading, g, angle of attack, and where the craft is really going.</summary>
        void Fly()
        {
            var tf = vessel.ReferenceTransform; Vector3 up = vessel.upAxis, nose = tf.up, top = -tf.forward, side = tf.right, vel = vessel.srf_velocity;
            float pitch = 90 - Vector3.Angle(nose, up), bank = Mathf.Atan2(Vector3.Dot(side, up), Vector3.Dot(top, up)) * Mathf.Rad2Deg, spd = (float)vessel.srfSpeed, agl = (float)vessel.radarAltitude; var north = Vector3.ProjectOnPlane(vessel.mainBody.transform.up, up).normalized; float hdg = (Vector3.SignedAngle(north, Vector3.ProjectOnPlane(nose, up), up) + 360) % 360;
            const float px = 9f; var box = new Rect(body.x + 74, body.y + 40, body.width - 148, body.height - 78); var c = box.center; float a = bank * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a); Vector2 T(float x, float y) => new(c.x + x * ca - y * sa, c.y + x * sa + y * ca);
            Fill(box, new Color(.11f, .30f, .48f)); if (AvionicsDraw.Begin())
            {
                // the ground, column by column: right for every bank, also upside down
                var soil = new Color(.30f, .22f, .12f); for (float x = box.x + 2; x < box.xMax + 2; x += 4) { float X = x - c.x, k = Mathf.Abs(ca) < .02f ? .02f : ca, h = Mathf.Clamp(c.y + pitch * px / k + X * sa / k, box.y, box.yMax); if (ca >= 0) { if (h < box.yMax) AvionicsDraw.Line(new Vector2(x, h), new Vector2(x, box.yMax), 4.2f, soil); } else if (h > box.y) AvionicsDraw.Line(new Vector2(x, box.y), new Vector2(x, h), 4.2f, soil); }
                for (int d = -85; d <= 85; d += 5) { float y = (pitch - d) * px; if (Mathf.Abs(y) > 132) continue; float w = d == 0 ? 150 : d % 10 == 0 ? 52 : 26; var col = d == 0 ? Color.white : cText; AvionicsDraw.Line(T(-w, y), T(-16, y), d == 0 ? 3 : 2, col); AvionicsDraw.Line(T(16, y), T(w, y), d == 0 ? 3 : 2, col); }
                AvionicsDraw.Line(new Vector2(c.x - 60, c.y), new Vector2(c.x - 22, c.y), 5, cWarn); AvionicsDraw.Line(new Vector2(c.x + 22, c.y), new Vector2(c.x + 60, c.y), 5, cWarn); AvionicsDraw.Line(new Vector2(c.x - 22, c.y), new Vector2(c.x, c.y + 14), 4, cWarn); AvionicsDraw.Line(new Vector2(c.x + 22, c.y), new Vector2(c.x, c.y + 14), 4, cWarn);
                if (spd > 15) { var l = new Vector2(Vector3.Dot(vel, side), -Vector3.Dot(vel, top)) / Mathf.Max(1, Vector3.Dot(vel, nose)) * Mathf.Rad2Deg * px; if (l.magnitude < 125 && Vector3.Dot(vel, nose) > 0) { var o = c + l; AvionicsDraw.Circle(o, 9, 2.5f, cGo); AvionicsDraw.Line(o + new Vector2(-22, 0), o + new Vector2(-9, 0), 2.5f, cGo); AvionicsDraw.Line(o + new Vector2(9, 0), o + new Vector2(22, 0), 2.5f, cGo); AvionicsDraw.Line(o + new Vector2(0, -18), o + new Vector2(0, -9), 2.5f, cGo); } }
                foreach (float t in new[] { -60f, -30f, 0, 30f, 60f }) { float q = t * Mathf.Deg2Rad; var o = new Vector2(Mathf.Sin(q), -Mathf.Cos(q)); AvionicsDraw.Line(c + o * 146, c + o * 156, 3, cText); } { var o = new Vector2(Mathf.Sin(-a), -Mathf.Cos(a)); AvionicsDraw.Line(c + o * 134, c + o * 145, 5, cWarn); }
                AvionicsDraw.End();
            }
            for (int d = -80; d <= 80; d += 10) { float y = (pitch - d) * px; if (d == 0 || Mathf.Abs(y) > 126) continue; var p = T(70, y); Say(new Rect(p.x - 20, p.y - 12, 40, 24), $"{Mathf.Abs(d)}", Centre(small), cText); }
            void Tape(Rect r, float v, float step, float gap, string unit) { Fill(r, cBack); GUI.BeginGroup(r); float m = r.height / 2; for (int i = Mathf.CeilToInt((v - m / gap * step) / step); i * step < v + m / gap * step; i++) { if (i < 0 && unit == "m/s") continue; float y = m - (i * step - v) / step * gap; Fill(new Rect(0, y - 1, 9, 2), cDim); Say(new Rect(12, y - 12, r.width - 12, 24), $"{i * step:0}", small, cDim); } GUI.EndGroup(); var b = new Rect(r.x, r.center.y - 17, r.width, 34); Fill(b, Color.black); Edge(b, cGo); Say(b, $"{v:0}", Centre(mid), cGo); Edge(r, cEdge, 1); Say(new Rect(r.x, r.yMax + 2, r.width, 24), unit, Centre(small), cDim); }
            Tape(new Rect(body.x, box.y, 68, box.height), spd, 20, 44, "m/s"); Tape(new Rect(body.xMax - 68, box.y, 68, box.height), (float)vessel.altitude, 100, 44, "m");
            var hd = new Rect(box.x, body.y, box.width, 34); Fill(hd, cBack); GUI.BeginGroup(hd); for (int d = Mathf.CeilToInt((hdg - 45) / 10) * 10; d < hdg + 45; d += 10) { float x = hd.width / 2 + (d - hdg) * hd.width / 90; int n = (d + 360) % 360; Say(new Rect(x - 24, 2, 48, 26), n % 90 == 0 ? "NESW"[n / 90].ToString() : $"{n:000}", Centre(small), n % 90 == 0 ? cWarn : cDim); } GUI.EndGroup(); var hb = new Rect(hd.center.x - 30, hd.y, 60, 34); Fill(hb, Color.black); Edge(hb, cGo); Say(hb, $"{hdg:000}", Centre(mid), cGo);
            float aoa = spd > 10 ? Vector3.SignedAngle(nose, Vector3.ProjectOnPlane(vel, side), side) : 0; Say(new Rect(box.x, box.yMax + 4, box.width, 28), $"M {vessel.mach:0.00}    {vessel.geeForce:0.0} g    AOA {aoa:0}    THR {vessel.ctrlState.mainThrottle * 100:0}%", Centre(mid), cText);
            Say(new Rect(box.xMax - 130, box.yMax - 30, 124, 26), $"{vessel.verticalSpeed:+0;-0;0} m/s", Right(small), cText); Say(new Rect(box.x + 6, box.yMax - 30, 140, 26), agl < 3000 ? $"GROUND {agl:0}" : "", small, agl < 100 && !vessel.LandedOrSplashed && !vessel.ActionGroups[KSPActionGroup.Gear] ? cBad : cGo);
            if (!vessel.LandedOrSplashed && agl < 1500 && vessel.verticalSpeed < -8 && agl / -vessel.verticalSpeed < 7) { var w = new Rect(c.x - 100, c.y + 60, 200, 44); Fill(w, Color.black); Edge(w, cBad, 3); Say(w, "PULL UP", Centre(big), cBad); }
        }

        /// <summary>The flight: every drone and every craft of your side near by, what it is doing, and orders for the drones.</summary>
        int pickedDrone;
        void Wing()
        {
            float x = body.x, y = body.y, w = body.width; var mine = vessel.ActiveController().WM; ModuleELEWingman.All.RemoveAll(m => m == null || m.vessel == null); var drones = ModuleELEWingman.All.Where(m => m.vessel != vessel).OrderBy(m => (m.vessel.CoMD - vessel.CoMD).sqrMagnitude).Take(5).ToList();
            var crewed = FlightGlobals.VesselsLoaded.Where(v => v != vessel && !v.isEVA && ModuleELEWingman.All.All(m => m.vessel != v) && v.ActiveController().WM is MissileFire o && mine != null && o.Team == mine.Team).OrderBy(v => (v.CoMD - vessel.CoMD).sqrMagnitude).Take(5).ToList();
            if (drones.Count + crewed.Count == 0) { Middle("NOBODY ON YOUR WING", "drones and craft of your side show here"); return; } pickedDrone = Mathf.Clamp(pickedDrone, 0, Mathf.Max(0, drones.Count - 1));
            void Row(Vessel v, string what, bool on, Action hit) { var r = new Rect(x, y, w, 50); Fill(r, on ? new Color(.10f, .24f, .15f) : cBack); Edge(r, on ? cGo : cEdge, on ? 2 : 1); v.GetConnectedResourceTotals(PartResourceLibrary.Instance.GetDefinition("LiquidFuel").id, out double f, out double m); float k = m > 0 ? (float)(f / m) : 1; Say(new Rect(x + 10, y + 2, w - 190, 24), v.vesselName, mid, cText); Say(new Rect(x + 10, y + 25, w - 190, 22), what, small, cDim); Say(new Rect(x + w - 176, y + 2, 166, 24), $"{(v.CoMD - vessel.CoMD).magnitude / 1000:0.0} km", Right(small), cText); Bar(new Rect(x + w - 130, y + 30, 120, 12), k, k < .25f ? cWarn : cGo); if (hit != null && (Spot(r, v.vesselName) | GUI.Button(r, GUIContent.none, GUIStyle.none))) hit(); y += 54; }
            int rows = (int)((body.height - (drones.Count > 0 ? 102 : 0)) / 54); for (int i = 0; i < drones.Count && rows > 0; i++, rows--) { int n = i; Row(drones[i].vessel, drones[i].note, i == pickedDrone, () => pickedDrone = n); } foreach (var v in crewed) if (rows-- > 0) Row(v, v.FindPartModulesImplementing<BDGenericAIBase>().FirstOrDefault() is BDGenericAIBase g && g.pilotEnabled ? g.currentStatus : v.LandedOrSplashed ? "On the ground" : "No AI pilot", false, null);
            if (drones.Count == 0) return; var d = drones[pickedDrone]; y = body.yMax - 94; float b = (w - 12) / 3; var o2 = new[] { (DroneOrder.Auto, "BY ITSELF"), (DroneOrder.Close, "FORM UP"), (DroneOrder.Attack, "ATTACK"), (DroneOrder.Cover, "COVER ME"), (DroneOrder.Scout, "SCOUT"), (DroneOrder.Home, "GO HOME") };
            for (int i = 0; i < 6; i++) if (Btn(new Rect(x + i % 3 * (b + 6), y + i / 3 * 50, b, 44), o2[i].Item2, d.order == o2[i].Item1)) d.Give(o2[i].Item1);
        }

        // ---------------- every other window ----------------
        string listed;
        void List()
        {
            if (listed != null)
            {
                if (Btn(new Rect(640 - RightW + 4, (tabAt != null ? tabAt(3).yMax : y0 + 184) + 152, RightW - 8, 40), "BACK", false, cWarn)) { listed = null; scroll = Vector2.zero; return; }
                if (listed.StartsWith("b:")) Window(listed.Substring(2), "NOT AVAILABLE", ""); else EleWindow(listed); return;
            }
            float x = body.x, y = body.y, w = body.width, c = (w - 6) / 2; int i = 0; bool B(string s) { var r = new Rect(x + i % 2 * (c + 6), y + i / 2 * 43, c, 38); i++; return Btn(r, s); }
            void Set(string s) { listed = s; scroll = Vector2.zero; } if (B("BDARMORY SETTINGS")) Set("b:SETTINGS"); if (B("CRAFTS AND TEAMS")) Set("b:CRAFTS"); foreach (var e in MfdWindows.Ele) if (B(e.title)) Set(e.name);
        }
    }
}
