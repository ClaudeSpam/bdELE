using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    /// <summary>Named sets of munitions per craft design. Kept in PluginData so they carry over between saves.</summary>
    public static class Loadouts
    {
        static string File => Path.Combine(KSPUtil.ApplicationRootPath, "GameData/BDArmoryAvionics/PluginData/Loadouts.cfg");
        static ConfigNode all; static ConfigNode All => all ??= ConfigNode.Load(File) ?? new ConfigNode();
        static ConfigNode Craft(string craft) => All.GetNodes("CRAFT").FirstOrDefault(n => n.GetValue("name") == craft);
        public static List<string> Names(string craft) => Craft(craft)?.GetNodes("LOADOUT").Select(n => n.GetValue("name")).ToList() ?? new();
        public static Dictionary<string, string> Get(string craft, string name)
        {
            var d = new Dictionary<string, string>(); var n = Craft(craft)?.GetNodes("LOADOUT").FirstOrDefault(q => q.GetValue("name") == name);
            if (n != null) foreach (var s in n.GetNodes("ON")) d[s.GetValue("at")] = s.GetValue("munition") ?? "";
            return d;
        }
        public static void Save(string craft, string name, IEnumerable<KeyValuePair<string, string>> set)
        {
            Remove(craft, name, false); var c = Craft(craft); if (c == null) { c = All.AddNode("CRAFT"); c.AddValue("name", craft); }
            var l = c.AddNode("LOADOUT"); l.AddValue("name", name); foreach (var k in set) { var o = l.AddNode("ON"); o.AddValue("at", k.Key); o.AddValue("munition", k.Value); } Write();
        }
        public static void Remove(string craft, string name, bool write = true)
        {
            var c = Craft(craft); if (c == null) return; var keep = c.GetNodes("LOADOUT").Where(n => n.GetValue("name") != name).ToList(); c.RemoveNodes("LOADOUT"); foreach (var k in keep) c.AddNode(k); if (write) Write();
        }
        static void Write() { Directory.CreateDirectory(Path.GetDirectoryName(File)); All.Save(File); }

        static bool For(string part, bool air) { var m = PartLoader.getPartInfoByName(part)?.partPrefab.FindModuleImplementing<MissileLauncher>(); return m != null && (air ? m.engageAir && m.missileType == "missile" && m.homingType.ToLower().Contains("aam") : m.engageGround && !m.homingType.ToLower().Contains("aam")); }
        /// <summary>A set made from what is on the craft and in stock: air targets, ground targets, or as it was built.</summary>
        public static Dictionary<string, string> Preset(string kind, List<Hardpoint> slots, Dictionary<string, int> stock)
        {
            var d = new Dictionary<string, string>(); var left = new Dictionary<string, int>(stock);
            foreach (var s in slots)
            {
                var now = s.held != null ? s.held.partInfo.name : "";
                if (kind == "As built") { if (s.asBuilt != "") d[s.Key] = s.asBuilt; continue; }
                bool air = kind == "Air to air"; if (now != "" && For(now, air)) continue;
                var pick = left.Where(k => k.Value > 0 && For(k.Key, air)).Select(k => k.Key).FirstOrDefault(); if (pick == null) continue; left[pick]--; d[s.Key] = pick;
            }
            return d;
        }
    }

    /// <summary>The loader's window: what is on the rack, what hangs on the craft, what you want there instead.</summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class LoadingPanel : MonoBehaviour
    {
        const int WindowID = 71730341; static ModuleELELoader loader; static Rect rect = new(120, 120, 460, 470);
        readonly Dictionary<string, string> want = new(); Vessel shown; string note = "", setName = ""; Vector2 scroll; float next; bool hideUI;
        List<Vessel> near = new(); List<Hardpoint> slots = new(), rack = new(); List<ModuleELECrate> crates = new(); float gap;

        public static void Open(ModuleELELoader l) => loader = loader == l ? null : l;
        void Start() { GameEvents.onHideUI.Add(Off); GameEvents.onShowUI.Add(On); }
        void OnDestroy() { GameEvents.onHideUI.Remove(Off); GameEvents.onShowUI.Remove(On); loader = null; }
        void Off() => hideUI = true; void On() => hideUI = false;
        public static string Mission(Part p) => p == null ? "" : p.partInfo.title;

        void Update()
        {
            if (loader == null || Time.time < next) return; next = Time.time + .5f;
            near = loader.Nearby(); if (loader.target == null || !near.Contains(loader.target) && !loader.Busy) loader.target = near.FirstOrDefault();
            if (loader.target != shown) { want.Clear(); shown = loader.target; note = ""; }
            slots = shown != null ? loader.Slots(shown) : new(); rack = loader.Rack(); crates = loader.Crates(); gap = crates.Count > 0 ? 0 : loader.CrateGap();
        }
        void OnGUI() { if (loader == null || hideUI) return; rect = AvionicsCore.DrawWindow(WindowID, rect, Draw, loader.heavy ? "Heavy missile loader" : loader.crane ? "Reload crane" : "Munitions loader", ELETheme.Skin); }

        static string Short(string t, int n) => t.Length > n ? t.Substring(0, n - 1) + "…" : t;
        void Draw(int id)
        {
            float w = rect.width - 16, y = 24; void L(float x, float yy, float ww, string t, Color c, GUIStyle s = null) => ELETheme.Label(new Rect(x, yy, ww, 18), t, s ?? AvionicsDraw.Label, c);
            bool B(float x, float yy, float ww, string t, bool on = true) { GUI.enabled = on; bool r = GUI.Button(new Rect(x, yy, ww, 22), t, ELETheme.Button); GUI.enabled = true; return r; }
            if (GUI.Button(new Rect(rect.width - 24, 3, 18, 16), "x", ELETheme.Button)) { loader = null; return; }
            bool idle = !loader.Busy; int at = near.IndexOf(shown);
            L(8, y + 3, 60, "Craft", ELETheme.Muted); if (B(60, y, 24, "<", idle && near.Count > 1)) loader.target = near[(at + near.Count - 1) % near.Count]; L(92, y + 3, w - 130, shown != null ? Short(shown.vesselName, 44) : loader.NoTarget, ELETheme.Text); if (B(w - 16, y, 24, ">", idle && near.Count > 1)) loader.target = near[(at + 1) % near.Count]; y += 28;
            var stock = rack.Where(r => r.held != null).GroupBy(r => r.held.partInfo.name).ToDictionary(g => g.Key, g => g.Count());
            L(8, y, w, "On the rack: " + (stock.Count == 0 ? "empty" : string.Join(", ", stock.Select(k => $"{k.Value} x {Short(Hardpoints.Title(k.Key), 24)}"))), AvionicsDraw.Friendly); y += 22;
            if (crates.Count > 0 || gap >= 0) { L(8, y + 3, w - 180, crates.Count > 0 ? "Crates: " + Short(string.Join(", ", crates.Select(c => $"{c.count} x {Short(Hardpoints.Title(c.munition), 18)}")), 44) : $"Crate {gap:0.0} m out of reach", ELETheme.Text); if (B(w - 170, y, 88, "Restock", idle && crates.Count > 0)) note = loader.Restock(); if (B(w - 78, y, 86, "Clear rack", idle && crates.Count > 0 && stock.Count > 0)) note = loader.ClearRack(); y += 26; }
            if (loader.heavy) { L(8, y + 3, 40, "Rails", ELETheme.Muted); for (int i = 1; i <= 4; i++) { GUI.enabled = idle; if (GUI.Button(new Rect(20 + i * 34, y, 30, 22), i.ToString(), loader.Rails == i ? ELETheme.Selected : ELETheme.Button)) note = loader.SetRails(i); GUI.enabled = true; } L(200, y + 3, w - 200, $"missiles up to {loader.Room:0.0} m wide", ELETheme.Text); y += 26; }
            var view = new Rect(8, y, w, rect.height - y - 128); GUI.Box(view, "", ELETheme.Skin.box); scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, w - 18, slots.Count * 24 + 4)); float r0 = 2; int no = 0;
            foreach (var s in slots)
            {
                no++; var now = s.held != null ? s.held.partInfo.name : ""; bool ch = want.TryGetValue(s.Key, out var wish) && wish != now; if (!ch) wish = now;
                L(4, r0 + 3, 24, no.ToString(), ELETheme.Muted); L(28, r0 + 3, 170, now == "" ? "empty" : Short(Hardpoints.Title(now), 28), now == "" ? AvionicsDraw.Unknown : ELETheme.Text);
                var opts = new List<string> { now }; opts.AddRange(stock.Keys.Where(k => k != now)); if (now != "") opts.Add("");
                if (GUI.Button(new Rect(204, r0, w - 226, 22), ch ? wish == "" ? "take off" : "to " + Short(Hardpoints.Title(wish), 26) : "keep", ch ? ELETheme.Selected : ELETheme.Button) && idle) want[s.Key] = opts[(opts.IndexOf(wish) + 1) % opts.Count];
                r0 += 24;
            }
            GUI.EndScrollView(); y = rect.height - 122; float q = (w - 12) / 4;
            void Set(Dictionary<string, string> d) { want.Clear(); foreach (var k in d) want[k.Key] = k.Value; note = d.Count == 0 ? "Nothing on the rack for that" : "Check the list, then press Start"; }
            if (B(8, y, q, "Fill empty", idle && shown != null)) note = loader.Fill();
            if (B(8 + q + 4, y, q, "Air to air", idle && shown != null)) Set(Loadouts.Preset("Air to air", slots, stock)); if (B(8 + 2 * (q + 4), y, q, "Strike", idle && shown != null)) Set(Loadouts.Preset("Strike", slots, stock)); if (B(8 + 3 * (q + 4), y, q, "As built", idle && shown != null)) Set(Loadouts.Preset("As built", slots, stock)); y += 26;
            string craft = shown != null ? shown.vesselName : ""; var names = Loadouts.Names(craft); float x = 8;
            foreach (var n in names.Take(4)) { if (B(x, y, 72, Short(n, 10), idle)) { if (Event.current.button == 1) Loadouts.Remove(craft, n); else Set(Loadouts.Get(craft, n)); } x += 75; }
            setName = GUI.TextField(new Rect(w - 142, y, 80, 22), setName, 16); Hub.TextFocused |= false; if (B(w - 58, y, 66, "Save set", setName != "" && slots.Count > 0)) { Loadouts.Save(craft, setName, slots.Select(s => new KeyValuePair<string, string>(s.Key, want.TryGetValue(s.Key, out var v) ? v : s.held != null ? s.held.partInfo.name : ""))); note = $"Saved \"{setName}\" for {craft}"; setName = ""; } y += 26;
            if (loader.Busy) { if (B(8, y, q * 2, "Stop")) loader.Stop(); } else { if (B(8, y, q * 2, "Start", want.Count > 0)) { note = loader.Order(want); want.Clear(); } if (B(8 + 2 * (q + 2), y, q * 2, "Unload onto the rack", shown != null)) note = loader.Unload(); } y += 26;
            L(8, y, w, loader.Busy ? $"{loader.status} ({loader.jobs.Count} to follow)" : note, loader.Busy ? AvionicsDraw.LockBox : ELETheme.Text); GUI.DragWindow(new Rect(0, 0, 10000, 22));
        }
    }
}
