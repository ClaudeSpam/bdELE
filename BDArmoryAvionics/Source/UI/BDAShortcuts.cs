using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

using BDArmory.Control;
using BDArmory.Settings;
using BDArmory.UI;
using BDArmory.VesselSpawning;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Additions around BDArmory's own weapon manager, which stays as it is: a bar under it that opens every other window by its
    /// full name, a line that says what guard mode is doing or what a shot still needs, and hints on its short buttons.
    /// </summary>
    static class BDAShortcuts
    {
        const int WindowId = 0x0E1E5C;
        const float H = 86;
        static MissileFire wm;
        static readonly MethodInfo toggleSettings = AccessTools.Method(typeof(BDArmorySetup), "ToggleWindowSettings");

        public static void ToggleSettings() => toggleSettings.Invoke(BDArmorySetup.Instance, null);

        [HarmonyPatch(typeof(BDArmorySetup), "OnGUI")]
        static class Patch_Bar
        {
            static void Postfix()
            {
                if (!AvionicsSettings.WeaponBar || !BDArmorySetup.GAME_UI_ENABLED || !BDArmorySetup.windowBDAToolBarEnabled || !HighLogic.LoadedSceneIsFlight || UIDock.Clean) return;
                wm = BDArmorySetup.Instance.ActiveWeaponManager;
                if (wm == null) return;
                // BDArmory left its scaling on, around the weapon manager's corner, so this lines up at any size
                var r = BDArmorySetup.WindowRectToolbar; float s = BDArmorySettings.UI_SCALE_ACTUAL;
                bool below = r.y + (r.height + 4 + H) * s <= Screen.height;
                var bar = new Rect(r.x, below ? r.yMax + 4 : r.y - H - 4, r.width, H);
                GUI.Window(WindowId, bar, Draw, "", ELETheme.Card);
                BDArmory.Utils.GUIUtils.UseMouseEventInRect(bar);
            }
        }

        static void Draw(int id)
        {
            var c = What(out var col);
            ELETheme.Label(new Rect(10, 4, BDArmorySetup.WindowRectToolbar.width - 20, 20), c, ELETheme.Body, col);
            int i = 0; float w = (BDArmorySetup.WindowRectToolbar.width - 20 + 4) / 6;
            bool B(string label, bool on) { var r = new Rect(10 + i % 6 * w, 28 + i / 6 * 26, w - 4, 23); i++; return GUI.Button(r, label, on ? ELETheme.Selected : ELETheme.Button); }

            bool radar = wm.radars.Any(x => x != null && x.radarEnabled);
            if (B("GPS", AvionicsSettings.ShowGPSManager)) AvionicsSettings.ShowGPSManager = !AvionicsSettings.ShowGPSManager;
            bool own = wm.radars.Count > 0, linked = !own && AutoDataLink.Links(wm.vesselRadarData) > 0;    // no radar of its own: the button shows the team's picture
            GUI.enabled = own || linked;
            if (B("Radar", linked ? RadarWindow.Shown(wm.vesselRadarData) : radar)) if (linked) RadarWindow.Set(wm.vessel, !RadarWindow.Shown(wm.vesselRadarData)); else foreach (var x in wm.radars.ToList()) if (x != null) { if (radar) x.DisableRadar(); else x.EnableRadar(); }
            GUI.enabled = true;
            if (B("3D radar", AvionicsSettings.ShowRadar3D)) AvionicsSettings.ShowRadar3D = !AvionicsSettings.ShowRadar3D;
            if (B("Targets", AvionicsSettings.ShowTargetList)) AvionicsSettings.ShowTargetList = !AvionicsSettings.ShowTargetList;
            GUI.enabled = wm.rwr != null;
            if (B("Warnings", wm.rwr != null && wm.rwr.displayRWR)) wm.rwr.displayRWR = !wm.rwr.displayRWR;
            GUI.enabled = true;
            if (B("AI pilot", BDArmoryAIGUI.windowBDAAIGUIEnabled) && BDArmoryAIGUI.Instance != null) BDArmoryAIGUI.Instance.ToggleAIGUI();
            if (B("Crafts", BDArmorySetup.showVesselSwitcherGUI) && LoadedVesselSwitcher.Instance != null) LoadedVesselSwitcher.Instance.SetVisible(!BDArmorySetup.showVesselSwitcherGUI);
            if (B("Spawner", BDArmorySetup.showVesselSpawnerGUI) && VesselSpawnerWindow.Instance != null) VesselSpawnerWindow.Instance.SetVisible(!BDArmorySetup.showVesselSpawnerGUI);
            if (B("Mover", BDArmorySetup.showVesselMoverGUI) && VesselMover.Instance != null) VesselMover.Instance.SetVisible(!BDArmorySetup.showVesselMoverGUI);
            if (B("Scores", ScoreWindow.Instance != null && ScoreWindow.Instance.IsVisible) && ScoreWindow.Instance != null) ScoreWindow.Instance.SetVisible(!ScoreWindow.Instance.IsVisible);
            if (B("Settings", BDArmorySetup.windowSettingsEnabled)) ToggleSettings();
            if (B("Find...", false)) Hub.OpenBDArmory();
        }

        /// <summary>What guard mode is doing, or what the chosen weapon still needs before it can be fired by hand.</summary>
        /// <summary>What the weapon manager is doing or still needs, in a line.</summary>
        public static string State(MissileFire m, out Color col) { var was = wm; wm = m; try { return What(out col); } finally { wm = was; } }

        static string What(out Color col)
        {
            col = ELETheme.Muted;
            if (wm.guardMode)
            {
                var t = wm.currentTarget != null ? wm.currentTarget.Vessel : null;
                if (t == null) return $"Guard is on: no target found within {wm.guardRange / 1000:0.#} km";
                col = AvionicsDraw.Hostile;
                return $"Guard: on {t.GetDisplayName()}, {(t.CoM - wm.vessel.CoM).magnitude / 1000:0.0} km, with {(wm.selectedWeapon != null ? wm.selectedWeapon.GetShortName() : "no weapon")}";
            }
            if (wm.selectedWeapon == null || wm.weaponIndex <= 0) return "Pick a weapon in the Weapons list, or turn guard mode on";
            string need = null;
            if (wm.selectedWeapon is MissileBase m)
                need = m.TargetingMode switch
                {
                    MissileBase.TargetingModes.Radar when wm.vesselRadarData == null || !wm.vesselRadarData.locked => "a radar lock: turn the radar on and click a contact",
                    MissileBase.TargetingModes.Inertial when (wm.vesselRadarData == null || !wm.vesselRadarData.locked) && !wm.irsts.Any(x => x != null && x.irstEnabled) => "a target: lock one with the radar, or turn an IRST on",
                    MissileBase.TargetingModes.Heat when !wm.heatTarget.exists => "a heat lock: point it at the target",
                    MissileBase.TargetingModes.Laser when !wm.laserPointDetected => "a laser point from a targeting camera",
                    MissileBase.TargetingModes.Gps when wm.designatedGPSCoords == Vector3d.zero => "a GPS target: press GPS and choose one",
                    MissileBase.TargetingModes.AntiRad when !wm.antiRadTargetAcquired => "an enemy radar that is switched on",
                    _ => null
                };
            col = new Color(0.98f, 0.62f, 0.25f);
            if (need != null) return $"{wm.selectedWeapon.GetShortName()} needs {need}";
            if (!wm.isArmed) return $"{wm.selectedWeapon.GetShortName()} is ready, but the trigger is safe: click it to arm";
            col = AvionicsDraw.Friendly;
            return $"{wm.selectedWeapon.GetShortName()} is ready to fire";
        }

        // ---- hints on the weapon manager's short buttons ----

        [HarmonyPatch(typeof(BDArmorySetup), "WindowBDAToolbar")]
        static class Patch_Hints
        {
            static void Postfix(BDArmorySetup __instance)
            {
                if (Event.current.type != EventType.Repaint) return;
                var m = Event.current.mousePosition; float width = BDArmorySetup.WindowRectToolbar.width;
                if (m.y < 4 || m.y > 30 || m.x < 4 || m.x > width - 4) return;
                string hint = null; float right = width - 4;
                bool In(float w, string text) { right -= w; if (hint == null && m.x >= right && m.x < right + w) hint = text; return true; }
                In(26, "All BDArmory settings");
                if (__instance.hasVesselSwitcher) In(26, "Crafts: switch craft, teams, guard");
                if (__instance.hasVesselSpawner) In(26, "Spawner: put crafts in the world");
                if (__instance.hasVesselMover) In(26, "Mover: pick a craft up and place it");
                if (BDArmorySettings.EVOLUTION_ENABLED && __instance.hasEvolution) In(26, "Evolution");
                In(52, "Explains what every control does"); In(26, "Type numbers instead of sliders");
                if (hint == null && m.x < 30) hint = "Fold the window up";
                if (hint == null) return;
                var size = ELETheme.Small.CalcSize(new GUIContent(hint));
                var r = new Rect(Mathf.Clamp(m.x - size.x / 2 - 6, 4, width - size.x - 18), 32, size.x + 14, 20);
                ELETheme.Fill(r, new Color(0.03f, 0.04f, 0.05f, 1f)); ELETheme.Label(new Rect(r.x + 6, r.y, r.width, 20), hint, ELETheme.Small, Color.white);
            }
        }
    }

    /// <summary>BDArmory's settings, so that they can be searched. A setting that sets off something else when it changes is left to BDArmory's own window.</summary>
    static class BDASettings
    {
        public class Item { public string section, label; public FieldInfo field; public bool isSwitch, plain; public float min, max, step; }
        public static readonly (string key, string name)[] Sections = { ("GAMEPLAY", "Gameplay"), ("GRAPHICS_UI", "Graphics and windows"), ("SLIDER", "Damage and sliders"), ("BATTLEDAMAGE_TOGGLE", "Battle damage"), ("RADAR", "Radar"), ("GAME_MODES", "Game modes"), ("COMPETITION", "Competition"), ("OTHER", "Other"), ("GM", "Game master"), ("DEBUG", "Debugging") };
        static List<Item> items;

        public static List<Item> All
        {
            get
            {
                if (items != null) return items;
                items = new List<Item>();
                foreach (var l in BDASettingsMap.Rows.Split('\n'))
                {
                    var p = l.Trim().Split('|'); if (p.Length < 8) continue;
                    var f = typeof(BDArmorySettings).GetField(p[1], BindingFlags.Static | BindingFlags.Public); if (f == null) continue;
                    bool sw = p[3] == "b"; if (sw != (f.FieldType == typeof(bool)) || !sw && f.FieldType != typeof(float) && f.FieldType != typeof(int)) continue;
                    float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
                    string label = p[2].Length > 0 ? KSP.Localization.Localizer.Format(p[2]) : ""; int cut = label.IndexOfAny(new[] { ':', '<' }); if (cut > 0) label = label.Substring(0, cut); label = label.Trim();
                    if (label.Length == 0 || label[0] == '#') { label = p[1].Replace('_', ' ').ToLowerInvariant(); label = char.ToUpperInvariant(label[0]) + label.Substring(1); }
                    items.Add(new Item { section = p[0], label = label, field = f, isSwitch = sw, min = F(p[4]), max = F(p[5]), step = F(p[6]), plain = p[7] == "1" });
                }
                return items;
            }
        }

        public static float Get(Item i) => Convert.ToSingle(i.field.GetValue(null));
        public static void Set(Item i, float v)
        {
            if (i.step > 0) v = Mathf.Round(v / i.step) * i.step;
            v = Mathf.Clamp(v, i.min, i.max);
            i.field.SetValue(null, i.field.FieldType == typeof(int) ? (object)Mathf.RoundToInt(v) : v);
        }

        /// <summary>Opens BDArmory's settings window with only this section unfolded.</summary>
        public static void Open(string section)
        {
            foreach (var (key, _) in Sections) typeof(BDArmorySettings).GetField(key.EndsWith("_TOGGLE") ? key : key + "_SETTINGS_TOGGLE")?.SetValue(null, key == section || key == "GRAPHICS_UI" && section == "DEBUG"); // debugging sits inside graphics
            if (!BDArmorySetup.windowSettingsEnabled) BDAShortcuts.ToggleSettings();
        }
    }
}
