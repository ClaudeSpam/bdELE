using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using KSP.UI.Screens;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Groups in KSP's own window for opening a craft. Every craft is looked over (its parts, not its name) and put on a shelf: fighters,
    /// tanks, warships, pallets and so on. Click a group to see only that; empty groups are not shown. Works with the search field.
    /// </summary>
    public class CraftShelf : MonoBehaviour
    {
        public static CraftShelf Instance;
        static readonly (string head, string[] kinds)[] Tree =
        {
            ("Aircraft", new[] { "Fighters", "Bombers", "Transports and tankers", "Helicopters", "Drones", "Other aircraft" }),
            ("Ground", new[] { "Infantry", "Tanks", "Troop carriers and scouts", "Artillery", "Air defence", "Missile launchers", "Engineers", "Loaders and cranes", "Airfield vehicles", "Trucks and rovers" }),
            ("Navy", new[] { "Warships", "Submarines", "Merchant ships", "Boats" }),
            ("Supplies", new[] { "Crates and pallets" }),
            ("Bases", new[] { "Silos and stations" }),
            ("Missiles", new[] { "Missiles" }),
            ("Space and other", new[] { "Rockets", "Everything else" }),
        };
        static readonly string[] Sorts = { "Name", "Newest", "Parts", "Mass", "Cost" };
        static string pick = "All"; static int sort; static readonly HashSet<string> shut = new(), stars = new(); static readonly Dictionary<string, string> moved = new(), known = new(); static bool read;
        static string FileName => Path.Combine(KSPUtil.ApplicationRootPath, "GameData/BDArmoryAvionics/PluginData/craftshelf.cfg");

        CraftBrowserDialog dlg; RectTransform list; TMP_FontAsset font; Material fontMat; bool moving; Button star, move, order; readonly List<GameObject> rows = new();
        static readonly AccessTools.FieldRef<CraftBrowserDialog, CraftEntry> chosen = AccessTools.FieldRefAccess<CraftBrowserDialog, CraftEntry>("selectedEntry");
        static readonly AccessTools.FieldRef<CraftBrowserDialog, List<CraftEntry>> crafts = AccessTools.FieldRefAccess<CraftBrowserDialog, List<CraftEntry>>("craftList");

        // ---- what kind of craft is it
        static bool Has(HashSet<string> m, params string[] any) => any.Any(m.Contains);
        public static string KindOf(CraftEntry e)
        {
            string name = e.craftName ?? ""; if (moved.TryGetValue(name, out var own)) return own;
            string key = e.fullFilePath + "|" + (e.craftProfileInfo?.saveMD5 ?? "") + "|" + e.partCount; if (known.TryGetValue(key, out var k)) return k;
            try { k = Judge(name, e.craftProfileInfo); } catch (Exception x) { Debug.LogWarning($"[ELE Shelf] {name}: {x.Message}"); k = "Everything else"; }
            return known[key] = k;
        }
        static string Judge(string name, CraftProfileInfo i)
        {
            var m = new HashSet<string>(i?.partModules ?? new List<string>()); var parts = i?.partNames ?? new List<string>();
            foreach (var n in parts.Distinct()) { var a = PartLoader.getPartInfoByName(n); if (a?.partPrefab != null) foreach (PartModule q in a.partPrefab.Modules) if (q != null) m.Add(q.moduleName); }
            string low = name.ToLowerInvariant(); float mass = i?.totalMass ?? 0;
            bool wheels = Has(m, "ModuleWheelBase", "ModuleELETracks", "ModuleELETank"), engine = Has(m, "ModuleEngines", "ModuleEnginesFX"), wings = Has(m, "ModuleLiftingSurface", "ModuleControlSurface", "SyncModuleControlSurface", "ModuleELEFlap") || m.Any(q => q.StartsWith("FAR")), arms = Has(m, "MissileLauncher", "ModuleWeapon", "BDModularGuidance"), crew = Has(m, "ModuleCommand");
            if (Has(m, "ModuleELECivilShip")) return "Merchant ships";
            if (Has(m, "ModuleELESubControl", "ModuleELEBallast")) return "Submarines";
            if (Has(m, "ModuleELEShipHull", "ModuleELEOneHull", "ModuleELEAmphibHull", "ModuleELEHull")) return Has(m, "ModuleWeapon", "ModuleELEVLS", "ModuleELECarrier") || Has(m, "MissileFire") ? "Warships" : "Boats";
            if (Has(m, "ModuleELECrate")) return "Crates and pallets";
            if (Has(m, "ModuleELESilo") || low.Contains("launch site") || low.Contains("station") && !engine) return "Silos and stations";
            if (Has(m, "ModuleELEGunship", "ModuleHeliRotor") || m.Any(q => q.IndexOf("rotor", StringComparison.OrdinalIgnoreCase) >= 0 && !q.StartsWith("ModuleRobotic")) && !wings) return "Helicopters";
            if (Has(m, "ModuleELEWingman")) return "Drones";
            if (Has(m, "ModuleELESquad")) return "Infantry";
            if (parts.Count == 1 && Has(m, "ModuleELETracks") && parts[0] is string one)
            {
                one = one.Replace('_', '.'); if (one.Contains("Carrier") || one.Contains("Scout")) return "Troop carriers and scouts"; if (one.Contains("Artillery") || one.Contains("RocketTruck")) return "Artillery"; if (one.Contains("Engineer")) return "Engineers";
                if (one.Contains("SAMTruck") || one.Contains("LRTruck") || one.Contains("AirDefence")) return "Air defence"; if (one.Contains("StrikeTruck") || one.Contains("MissileTruck")) return "Missile launchers";
            }
            if (Has(m, "ModuleELETank", "ModuleELETracks")) return "Tanks";
            if (Has(m, "ModuleELELoader", "ModuleELELifter", "ModuleELEPalletBed")) return "Loaders and cranes";
            if (Has(m, "ModuleELETug", "ModuleELEFireTruck", "ModuleELEFueler")) return "Airfield vehicles";
            if (Has(m, "ModuleELEErector", "ModuleELECarrier")) return Has(m, "ModuleRadar") && !low.Contains("lr-240") || low.Contains("sam ") ? "Air defence" : "Missile launchers";
            if (wheels && !engine && Has(m, "ModuleRadar", "MissileTurret")) return "Air defence";
            if (!crew && Has(m, "MissileLauncher", "ModuleFoundryMissile", "MissileFoundryMissile") && parts.Count <= 4) return "Missiles";
            if (wings && engine && (wheels || Has(m, "BDModulePilotAI")))
            {
                if (low.Contains("bomber")) return "Bombers";
                if (Has(m, "ModuleELERamp", "ModuleELEBogie", "FuelBoom") || i != null && i.shipSize.magnitude > 60 && !arms) return "Transports and tankers";
                if (arms || Has(m, "MissileFire", "ModuleELERails")) return mass > 60 ? "Bombers" : "Fighters";
                return "Other aircraft";
            }
            if (wheels && !engine) return arms ? "Missile launchers" : "Trucks and rovers";
            if (engine) return "Rockets";
            return "Everything else";
        }

        // ---- which ones are shown
        static bool Recent(CraftEntry e) { try { return (DateTime.Now - File.GetLastWriteTime(e.fullFilePath)).TotalDays < 3; } catch { return false; } }
        static string HeadOf(string kind) => Tree.FirstOrDefault(t => t.kinds.Contains(kind)).head;
        static bool Fits(CraftEntry e, string p) => p == "All" || (p == "Favourites" ? stars.Contains(e.craftName) : p == "Newest" ? Recent(e) : p.StartsWith("#") ? HeadOf(KindOf(e)) == p.Substring(1) : KindOf(e) == p);
        public static bool Fits(CraftEntry e) => Instance == null || Fits(e, pick);

        static void Read()
        {
            if (read) return; read = true; try { var n = File.Exists(FileName) ? ConfigNode.Load(FileName) : null; if (n == null) return; foreach (var s in n.GetValues("star")) stars.Add(s); foreach (var s in n.GetValues("shut")) shut.Add(s); foreach (ConfigNode q in n.GetNodes("MOVED")) moved[q.GetValue("craft") ?? ""] = q.GetValue("to") ?? "Everything else"; int.TryParse(n.GetValue("sort"), out sort); sort = Mathf.Clamp(sort, 0, Sorts.Length - 1); } catch (Exception x) { Debug.LogWarning("[ELE Shelf] " + x.Message); }
        }
        static void Write()
        {
            try { var n = new ConfigNode("SHELF"); n.AddValue("sort", sort); foreach (var s in stars) n.AddValue("star", s); foreach (var s in shut) n.AddValue("shut", s); foreach (var q in moved) { var c = n.AddNode("MOVED"); c.AddValue("craft", q.Key); c.AddValue("to", q.Value); } Directory.CreateDirectory(Path.GetDirectoryName(FileName)); n.Save(FileName); } catch (Exception x) { Debug.LogWarning("[ELE Shelf] " + x.Message); }
        }

        // ---- the panel under the folder list
        IEnumerator Start()
        {
            Read(); Instance = this; dlg = GetComponent<CraftBrowserDialog>(); yield return null; yield return null;
            var dir = GetComponent<DirectoryController>()?.DirectoryStructureScrollView; if (dir == null) yield break; var area = (RectTransform)dir.transform; var any = GetComponentsInChildren<TextMeshProUGUI>(true).FirstOrDefault(t => t.font != null); if (any == null) yield break; font = any.font; fontMat = any.fontSharedMaterial;
            float h = area.rect.height, keep = Mathf.Min(92, h * .3f); var pan = Box("ELE groups", area.parent, new Color(0, 0, 0, .28f)); pan.anchorMin = area.anchorMin; pan.anchorMax = area.anchorMax; pan.pivot = area.pivot; pan.offsetMin = area.offsetMin; pan.offsetMax = area.offsetMax - new Vector2(0, keep + 4); area.offsetMin += new Vector2(0, h - keep);
            var le = pan.gameObject.AddComponent<LayoutElement>(); le.ignoreLayout = true;
            var view = Box("view", pan, new Color(0, 0, 0, .01f)); view.anchorMin = Vector2.zero; view.anchorMax = Vector2.one; view.offsetMin = new Vector2(2, 28); view.offsetMax = new Vector2(-2, -2); view.gameObject.AddComponent<RectMask2D>();
            list = new GameObject("list", typeof(RectTransform)).GetComponent<RectTransform>(); list.SetParent(view, false); list.anchorMin = new Vector2(0, 1); list.anchorMax = Vector2.one; list.pivot = new Vector2(.5f, 1); list.offsetMin = list.offsetMax = Vector2.zero; var v = list.gameObject.AddComponent<VerticalLayoutGroup>(); v.childControlHeight = v.childControlWidth = true; v.childForceExpandHeight = false; v.spacing = 1; list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sc = view.gameObject.AddComponent<ScrollRect>(); sc.content = list; sc.viewport = view; sc.horizontal = false; sc.scrollSensitivity = 24; sc.movementType = ScrollRect.MovementType.Clamped;
            star = Low(pan, 0, "Favourite", () => { var c = chosen(dlg); if (c == null) return; if (!stars.Remove(c.craftName)) stars.Add(c.craftName); Write(); Show(); });
            move = Low(pan, 1, "Move to...", () => { if (chosen(dlg) == null) return; moving = !moving; Show(); });
            order = Low(pan, 2, "", () => { sort = (sort + 1) % Sorts.Length; Write(); Sort(); Show(); });
            Show(); Sort(); Filter();
        }
        void OnDestroy() { if (Instance == this) Instance = null; }
        RectTransform Box(string n, Transform p, Color c) { var g = new GameObject(n, typeof(RectTransform)); g.layer = p.gameObject.layer; var r = g.GetComponent<RectTransform>(); r.SetParent(p, false); g.AddComponent<Image>().color = c; return r; }
        TextMeshProUGUI Text(RectTransform p, string s, float left, TextAlignmentOptions al, Color c, float size) { var g = new GameObject("text", typeof(RectTransform)); g.layer = p.gameObject.layer; var r = g.GetComponent<RectTransform>(); r.SetParent(p, false); var t = g.AddComponent<TextMeshProUGUI>(); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(left, 0); r.offsetMax = new Vector2(-6, 0); t.font = font; t.fontSharedMaterial = fontMat; t.fontSize = size; t.text = s; t.color = c; t.alignment = al; t.raycastTarget = false; t.enableWordWrapping = false; t.overflowMode = TextOverflowModes.Ellipsis; return t; }
        Button Low(RectTransform pan, int i, string s, Action a) { var r = Box("b" + i, pan, new Color(.33f, .36f, .4f, 1)); r.anchorMin = new Vector2(i / 3f, 0); r.anchorMax = new Vector2((i + 1) / 3f, 0); r.offsetMin = new Vector2(2, 2); r.offsetMax = new Vector2(-2, 25); Text(r, s, 6, TextAlignmentOptions.Center, Color.white, 12); var b = r.gameObject.AddComponent<Button>(); b.onClick.AddListener(() => a()); return b; }
        void Row(string text, int n, string to, float left, bool head) { bool on = pick == to; var r = Box("row " + to, list, on ? new Color(.36f, .5f, .2f, .95f) : head ? new Color(.25f, .28f, .32f, .9f) : new Color(.17f, .19f, .22f, .75f)); r.gameObject.AddComponent<LayoutElement>().preferredHeight = 20; Text(r, text, left, TextAlignmentOptions.Left, on ? Color.white : head ? new Color(1, .78f, .2f) : new Color(.86f, .88f, .9f), 13); Text(r, n.ToString(), 6, TextAlignmentOptions.Right, new Color(.7f, .85f, .4f), 12); r.gameObject.AddComponent<Button>().onClick.AddListener(() => Pick(to)); rows.Add(r.gameObject); }
        static void Label(Button b, string s, bool on = false) { if (b == null) return; b.GetComponentInChildren<TextMeshProUGUI>().text = s; b.GetComponent<Image>().color = on ? new Color(.36f, .5f, .2f, 1) : new Color(.33f, .36f, .4f, 1); }

        public void Pick(string to)
        {
            if (moving) { var c = chosen(dlg); if (c != null && Tree.Any(t => t.kinds.Contains(to))) { moved[c.craftName] = to; moving = false; Write(); Show(); Filter(); } else if (c == null) { moving = false; Show(); } else if (to.StartsWith("#")) { if (!shut.Remove(to)) shut.Add(to); Show(); } return; }
            if (to.StartsWith("#") && pick == to) { if (!shut.Remove(to)) shut.Add(to); Write(); } else if (to.StartsWith("#")) shut.Remove(to);
            pick = to; Show(); Filter();
        }
        public void Show()
        {
            if (list == null) return; foreach (var g in rows) Destroy(g); rows.Clear(); var all = (crafts(dlg) ?? new List<CraftEntry>()).Where(e => e != null).ToList(); int N(string p) => all.Count(e => Fits(e, p));
            if (!moving) { Row("All craft", all.Count, "All", 8, true); if (stars.Count > 0) Row("Favourites", N("Favourites"), "Favourites", 8, true); Row("Last three days", N("Newest"), "Newest", 8, true); }
            foreach (var (head, kinds) in Tree) { int n = N("#" + head); if (n == 0 && !moving) continue; bool open = moving || !shut.Contains("#" + head); if (kinds.Length == 1) { Row(kinds[0], n, moving ? kinds[0] : "#" + head, 8, true); continue; } Row((open ? "-  " : "+  ") + head, n, "#" + head, 8, true); if (open) foreach (var k in kinds) { int c = N(k); if (c > 0 || moving) Row(k, c, k, 24, false); } }
            var s = chosen(dlg); Label(star, s != null && stars.Contains(s.craftName) ? "Unfavourite" : "Favourite"); Label(move, moving ? "Pick a group" : "Move to...", moving); Label(order, "Sort: " + Sorts[sort]);
        }
        /// <summary>Hides what is not in the chosen group; KSP's own search is asked again so that both hold.</summary>
        void Filter() { foreach (var e in crafts(dlg) ?? new List<CraftEntry>()) if (e != null) e.gameObject.SetActive(Fits(e)); if (CraftSearch.Instance != null && !string.IsNullOrWhiteSpace(CraftSearch.Instance.searchField?.text)) CraftSearch.Instance.SearchStart(); if (CraftBrowserDialog.ScrollView != null) CraftBrowserDialog.ScrollView.verticalNormalizedPosition = 1; }
        void Sort()
        {
            var l = (crafts(dlg) ?? new List<CraftEntry>()).Where(e => e != null).ToList(); if (sort == 0) l = l.OrderBy(e => e.craftName, StringComparer.CurrentCultureIgnoreCase).ToList(); else l = l.OrderByDescending(e => sort == 1 ? Age(e) : sort == 2 ? e.partCount : sort == 3 ? e.craftProfileInfo?.totalMass ?? 0 : e.craftProfileInfo?.totalCost ?? 0).ToList(); for (int i = 0; i < l.Count; i++) l[i].transform.SetSiblingIndex(i);
        }
        static double Age(CraftEntry e) { try { return File.GetLastWriteTime(e.fullFilePath).ToOADate(); } catch { return 0; } }
        public void Renewed() { if (list == null) return; Sort(); Show(); Filter(); }
    }

    [HarmonyPatch(typeof(CraftBrowserDialog), "Start")]
    static class Patch_ShelfOpen { static void Postfix(CraftBrowserDialog __instance) { if (__instance.GetComponent<CraftShelf>() == null) __instance.gameObject.AddComponent<CraftShelf>(); } }
    [HarmonyPatch(typeof(CraftBrowserDialog), "UpdateCraftListUI")]
    static class Patch_ShelfList { static void Postfix(CraftBrowserDialog __instance) { __instance.GetComponent<CraftShelf>()?.Renewed(); } }
    [HarmonyPatch(typeof(CraftBrowserDialog), "OnSelectionChanged")]
    static class Patch_ShelfChoice { static void Postfix(CraftBrowserDialog __instance) { var s = __instance.GetComponent<CraftShelf>(); if (s != null) s.Invoke(nameof(CraftShelf.Show), .05f); } }
    [HarmonyPatch(typeof(CraftSearch), "CraftMatchesSearch")]
    static class Patch_ShelfSearch { static void Postfix(CraftEntry craft, ref bool __result) { if (__result && craft != null && !CraftShelf.Fits(craft)) __result = false; } }
}
