using UnityEngine;

using BDArmory.Extensions;
using BDArmory.UI;

namespace BDArmory.Avionics
{
    /// <summary>
    /// The combat strip: one thin bar along the bottom of the screen (between the staging stack and the navball) with what
    /// you need while flying: target, weapon, radars that see you, wingmen, fuel, G, network. Click an item for its window.
    /// Text is rebuilt four times a second; drawing it allocates nothing.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class HudStrip : MonoBehaviour
    {
        class Cell { public string head, text = ""; public Color c = ELETheme.Text; public float w, meter = -1; public System.Action click; }

        static readonly Cell tgt = new() { head = "TGT", w = 2.3f, click = () => AvionicsSettings.ShowTargetList = !AvionicsSettings.ShowTargetList };
        static readonly Cell wpn = new() { head = "WPN", w = 1.5f };
        static readonly Cell rdr = new() { head = "RWR", w = 1.5f, click = () => LiveStealth.Show = !LiveStealth.Show };
        static readonly Cell fuel = new() { head = "FUEL", w = 0.95f };
        static readonly Cell g = new() { head = "G", w = 0.75f };
        static readonly Cell wing = new() { head = "WING", w = 0.75f, click = Wingman.ToggleBar };
        static readonly Cell net = new() { head = "NET", w = 1.2f, click = () => C4ISRSettings.ShowLink = !C4ISRSettings.ShowLink };
        static readonly Cell[] cells = { tgt, wpn, rdr, fuel, g, wing, net };

        /// <summary>Fuel left 0..1 of the active craft, -1 without tanks.</summary>
        public static float Fuel = -1;
        public static Color FuelColor => Fuel < 0 ? ELETheme.Muted : Fuel < 0.2f ? AvionicsDraw.Hostile : Fuel < 0.35f ? AvionicsDraw.Unknown : ELETheme.Text;
        static readonly Color Orange = new(1f, 0.6f, 0.2f);
        float nextData;

        void Update()
        {
            if (Time.time < nextData) return;
            nextData = Time.time + 0.25f;
            var v = FlightGlobals.ActiveVessel; if (v == null) return;

            double f = 0, m = 0;
            foreach (var p in v.parts) foreach (PartResource r in p.Resources) if (r.resourceName == "LiquidFuel") { f += r.amount; m += r.maxAmount; }
            Fuel = m > 0 ? (float)(f / m) : -1;
            if (!AvionicsSettings.HudStrip) return;
            fuel.text = Fuel < 0 ? "-" : $"{Fuel * 100:F0}%"; fuel.c = FuelColor; fuel.meter = Fuel;

            var c = AvionicsContacts.Selected;
            var wm = v.ActiveController().WM;
            var auto = wm != null && wm.currentTarget != null ? wm.currentTarget.Vessel : null;
            if (c != null) { tgt.text = $"{Clip(c.name, 14)}  {AvionicsDraw.FormatRange(c.range)}{(c.activeLock ? "  LOCK" : c.radarLocked ? "  TRK" : "")}"; tgt.c = c.activeLock ? AvionicsDraw.Hostile : ELETheme.Text; }
            else if (auto != null) { tgt.text = $"{Clip(auto.GetDisplayName(), 14)}  {AvionicsDraw.FormatRange((auto.CoM - v.CoM).magnitude)}"; tgt.c = ELETheme.Text; }
            else { tgt.text = "none"; tgt.c = ELETheme.Muted; }

            if (wm == null) { wpn.text = "-"; wpn.c = ELETheme.Muted; }
            else { wpn.text = Clip(wm.selectedWeaponString, 12) + (wm.guardMode ? "  GUARD" : ""); wpn.c = wm.selectedWeaponString == "None" ? ELETheme.Muted : ELETheme.Text; }

            LiveStealth.Want();
            int det = 0, lck = 0; foreach (var t in LiveStealth.Threats) { if (t.detected) det++; if (t.locked) lck++; }
            rdr.text = LiveStealth.Threats.Count == 0 ? "clear" : lck > 0 ? $"can lock: {lck}" : det > 0 ? $"can see: {det}" : $"{LiveStealth.Threats.Count} unseen by";
            rdr.c = lck > 0 ? AvionicsDraw.Hostile : det > 0 ? Orange : AvionicsDraw.Friendly;

            wing.text = Wingman.FlightCount > 0 ? Wingman.FlightCount.ToString() : "-";
            float gz = CockpitLife.Gz; g.text = $"{gz:F1}"; g.c = Mathf.Abs(gz) > 7 ? AvionicsDraw.Hostile : ELETheme.Text; g.meter = Mathf.Abs(gz) / 10f;
            var n = DataLinkNetwork.PlayerNetwork;
            net.text = n == null ? "-" : $"{n.ConnectedCount}/{n.nodes.Count}  {n.tracks.Count} trk"; net.c = n == null ? ELETheme.Muted : ELETheme.Text;
        }

        static string Clip(string s, int n) => string.IsNullOrEmpty(s) ? "?" : s.Length > n ? s.Substring(0, n) : s;

        void OnGUI()
        {
            if (!AvionicsSettings.HudStrip || !BDArmorySetup.GAME_UI_ENABLED || KillCam.Playing || MapView.MapIsEnabled || FlightGlobals.ActiveVessel == null) return;
            var ev = Event.current.type;
            if (ev == EventType.Layout) return;
            float x0 = 190, x1 = Mathf.Max(x0 + 520, Screen.width * 0.42f), h = 32, y = Screen.height - h - 3;
            var bar = new Rect(x0, y, x1 - x0, h);
            if (ev == EventType.Repaint) ELETheme.Card.Draw(bar, false, false, false, false);
            float total = 0; foreach (var c in cells) total += c.w;
            float x = x0;
            foreach (var c in cells)
            {
                float cw = bar.width * c.w / total; var r = new Rect(x, y, cw, h); x += cw;
                if (c.click != null && GUI.Button(r, GUIContent.none, ELETheme.Row)) c.click();
                if (ev != EventType.Repaint) continue;
                ELETheme.Small.Draw(new Rect(r.x + 8, r.y + 2, cw - 10, 13), Head(c), false, false, false, false);
                ELETheme.Label(new Rect(r.x + 8, r.y + 13, cw - 10, 15), c.text, ELETheme.Body, c.c);
                if (c.meter >= 0) ELETheme.Meter(new Rect(r.x + 8, r.y + 28, cw - 18, 2), c.meter, c.c);
                if (x < x1 - 2) ELETheme.Fill(new Rect(x - 1, y + 6, 1, h - 12), new Color(1, 1, 1, 0.09f));
            }
        }

        static readonly System.Collections.Generic.Dictionary<string, GUIContent> heads = new();
        static GUIContent Head(Cell c) { if (!heads.TryGetValue(c.head, out var g)) heads[c.head] = g = new GUIContent(c.head); return g; }
    }
}
