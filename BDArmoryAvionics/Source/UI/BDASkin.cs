using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

using BDArmory.Radar;
using BDArmory.UI;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Puts BDArmory's own windows (weapon manager, settings, radar, RWR, target camera, AI, spawner, scores, team and target pickers...)
    /// in the ELE look. BDArmory reads one shared skin plus a set of styles it builds once, so both are replaced, and windows that
    /// use Unity's current skin get ours for as long as they draw.
    /// </summary>
    static class BDASkin
    {
        static GUISkin applied, source, scopesFor;
        static readonly Color Warn = new(0.98f, 0.62f, 0.25f), Bad = new(0.96f, 0.36f, 0.36f);

        /// <summary>Our skin, sized for BDArmory's fixed 20-pixel rows: smaller labels and toggles, centred window titles.</summary>
        static GUISkin Skin
        {
            get
            {
                var from = ELETheme.Skin;
                if (applied != null && source == from) return applied;
                if (applied != null) Object.Destroy(applied);
                source = from;
                applied = Object.Instantiate(from);
                applied.hideFlags = HideFlags.HideAndDontSave;
                applied.window = new GUIStyle(from.window) { alignment = TextAnchor.UpperCenter };
                applied.window.padding.left = applied.window.padding.right = 8;
                applied.label = new GUIStyle(from.label) { fontSize = 12, clipping = TextClipping.Overflow };
                applied.label.normal.textColor = ELETheme.Text;
                applied.toggle = new GUIStyle(from.toggle) { fontSize = 12 };
                return applied;
            }
        }

        /// <summary>Called before BDArmory draws: rebuilds when the accent colour changed (that makes a new skin).</summary>
        public static void Ensure()
        {
            var setup = BDArmorySetup.Instance;
            if (setup == null) return;
            if (scopesFor != ELETheme.Skin) { scopesFor = ELETheme.Skin; Scopes(); }
            if (applied != null && source == ELETheme.Skin && BDArmorySetup.BDGuiSkin == applied) return;
            BDArmorySetup.BDGuiSkin = Skin;
            LoadedVesselSwitcher.VSPUISkin = Skin;
            AccessTools.Method(typeof(BDArmorySetup), "ConfigureStyles").Invoke(setup, null);
        }

        // ---- Radar and RWR screens: BDArmory's grids are close to invisible, so both are drawn new in the accent colour. ----

        static void Scopes()
        {
            LateIcons();
            var a = ELETheme.Accent;
            Color back = new(0.015f, 0.024f, 0.028f, 0.96f);
            // same geometry as BDArmory's: contacts are placed on a full-size circle, or a 4 x 4 grid for forward radars
            Set("omniBgTexture", (x, y) =>
            {
                float r = Mathf.Sqrt(x * x + y * y), v = 0f;
                for (int i = 1; i <= 4; i++) v = Mathf.Max(v, Line(r - i * 0.248f, i == 4 ? 0.9f : i == 2 ? 0.5f : 0.22f));
                if (r < 0.99f && r > 0.05f) v = Mathf.Max(v, Line(Mathf.Min(Mathf.Abs(x), Mathf.Abs(y)), 0.28f));
                if (r > 0.93f && r < 0.99f) { float ang = Mathf.Repeat(Mathf.Atan2(x, y) * Mathf.Rad2Deg + 15f, 30f) - 15f; v = Mathf.Max(v, Line(ang * Mathf.Deg2Rad * r, 0.6f)); }
                return Color.Lerp(r > 1f ? new Color(back.r, back.g, back.b, 0.5f) : back, a, v);
            });
            Set("radialBgTexture", (x, y) =>
            {
                float v = Mathf.Max(Line(Mathf.Abs(x) - 0.996f, 0.8f), Line(Mathf.Abs(y) - 0.996f, 0.8f));
                foreach (float g in new[] { -0.5f, 0f, 0.5f }) v = Mathf.Max(v, Mathf.Max(Line(x - g, 0.25f), Line(y - g, 0.25f)));
                if (Mathf.Abs(x) < 0.25f && Mathf.Abs(y) < 0.25f) v = 0f;
                return Color.Lerp(back, a, v);
            });
        }

        /// <summary>BDArmory looks its radar icons up once, as its classes start. KSP Retooled starts them before textures are loaded, so the icons stay empty: look them up again.</summary>
        static void LateIcons()
        {
            foreach (var (type, field, file) in new[]
            {
                (typeof(VesselRadarData), "rollIndicatorTexture", "radarRollIndicator"), (typeof(VesselRadarData), "scanTexture", "omniRadarScanTexture"),
                (typeof(VesselRadarData), "IRscanTexture", "omniIRSTScanTexture"), (typeof(VesselRadarData), "lockIcon", "lockedRadarIcon"),
                (typeof(VesselRadarData), "lockIconActive", "lockedRadarIconActive"), (typeof(VesselRadarData), "radarContactIcon", "radarContactIcon"),
                (typeof(VesselRadarData), "friendlyContactIcon", "friendlyContactIcon"), (typeof(VesselRadarData), "irContactIcon", "irContactIcon"),
                (typeof(VesselRadarData), "friendlyIRContactIcon", "friendlyIRContactIcon"),
                (typeof(RadarWarningReceiver), "rwrDiamondTexture", "rwrDiamond"), (typeof(RadarWarningReceiver), "rwrMissileTexture", "rwrMissileIcon"),
            })
            {
                var f = AccessTools.Field(type, field);
                if (f == null || f.GetValue(null) as Texture2D != null) continue;
                var t = GameDatabase.Instance.GetTexture(BDArmorySetup.textureDir + file, false);
                if (t != null) f.SetValue(null, t); else Debug.LogWarning("[ELE] BDArmory icon not found: " + file);
            }
        }

        static float Line(float d, float strength) => strength * Mathf.Clamp01(1.6f - Mathf.Abs(d) * 256f);

        static void Set(string field, System.Func<float, float, Color> f)
        {
            const int n = 512;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) px[y * n + x] = f((x + 0.5f) / n * 2 - 1, (y + 0.5f) / n * 2 - 1);
            t.SetPixels(px); t.Apply(true, true);
            AccessTools.Field(typeof(VesselRadarData), field)?.SetValue(null, t);
        }

        /// <summary>
        /// BDArmory bug: a warning receiver on a plane that was just destroyed still gets launch warnings and throws,
        /// which stops the launching missile's motor from lighting.
        /// </summary>
        [HarmonyPatch(typeof(RadarWarningReceiver), "ReceiveLaunchWarning")]
        static class Patch_DeadReceiver
        {
            static bool Prefix(RadarWarningReceiver __instance) => __instance != null && __instance.part != null && __instance.vessel != null;
        }

        [HarmonyPatch(typeof(BDArmorySetup), "ConfigureStyles")]
        static class Patch_Styles
        {
            static void Prefix() { BDArmorySetup.BDGuiSkin = Skin; }

            static void Postfix(BDArmorySetup __instance)
            {
                var accent = Color.Lerp(ELETheme.Accent, Color.white, 0.25f);
                foreach (var f in typeof(BDArmorySetup).GetFields(BindingFlags.Instance | BindingFlags.NonPublic))
                {
                    if (f.FieldType != typeof(GUIStyle) || f.GetValue(__instance) is not GUIStyle s) continue;
                    string n = f.Name;
                    if (!n.StartsWith("redError") && n != "settingsTitleStyle") s.fontSize = n.StartsWith("targetMode") ? 9 : n == "waterMarkStyle" ? 10 : 12;
                    if (n.StartsWith("redError") || n.StartsWith("ripple") || n == "textFieldStyle") continue;
                    s.normal.textColor = n.EndsWith("Red") ? Bad
                        : n.EndsWith("Orange") || n == "targetModeStyleSelected" ? Warn
                        : n.EndsWith("Blue") || n == "settingsTitleStyle" || n == "kspTitleLabel" ? accent
                        : n.EndsWith("Gray") || n == "waterMarkStyle" ? ELETheme.Muted
                        : ELETheme.Text;
                }
                BDArmorySetup.ButtonStyle = new GUIStyle(ELETheme.Button);
                BDArmorySetup.SelectedButtonStyle = new GUIStyle(ELETheme.Selected);
                BDArmorySetup.CloseButtonStyle = new GUIStyle(ELETheme.Close);
                BDArmorySetup.CloseButtonStyleDark = new GUIStyle(ELETheme.Close);
            }
        }

        /// <summary>Every BDArmory OnGUI that opens a window draws with our skin. Restored afterwards, even after an error.</summary>
        [HarmonyPatch]
        static class Patch_Windows
        {
            static IEnumerable<MethodBase> TargetMethods()
            {
                foreach (var n in new[] { "UI.BDArmorySetup", "UI.BDAEditorAnalysisWindow", "UI.BDAEditorArmorWindow", "UI.BDAEditorCategory", "UI.BDAmmoSelector", "UI.BDArmoryAIGUI",
                    "UI.BDTargetSelector", "UI.BDTeamSelector", "UI.BDTISetup", "UI.CourseBuilderGUI", "UI.LoadedVesselSwitcher", "UI.RemoteOrchestrationWindow", "UI.ScoreWindow",
                    "UI.VesselSpawnerWindow", "UI.TeamColorConfig", "VesselSpawning.CustomTemplateSpawning", "VesselSpawning.VesselMover", "Weapons.WeaponGroupWindow",
                    "Weapons.Missiles.WeaponNameWindow", "Radar.RadarWarningReceiver", "Radar.VesselRadarData", "Targeting.ModuleTargetingCamera", "Control.ModuleWingCommander", "Evolution.EvolutionWindow" })
                {
                    var m = AccessTools.DeclaredMethod(AccessTools.TypeByName("BDArmory." + n), "OnGUI");
                    if (m != null) yield return m;
                }
            }

            static void Prefix(out GUISkin __state)
            {
                __state = GUI.skin;
                if (HighLogic.LoadedScene == GameScenes.LOADING || HighLogic.LoadedScene == GameScenes.LOADINGBUFFER) return; // the game skin has no styles yet
                Ensure(); GUI.skin = Skin;
            }
            static void Finalizer(GUISkin __state) => GUI.skin = __state;
        }
    }
}
