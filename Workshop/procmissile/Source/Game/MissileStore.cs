// Missile Foundry: keeps finished missiles, as an editable design, as a part of its own, or both. The player picks which.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using KSP.UI.Screens;
using UnityEngine;
namespace MissileFoundry
{
    public static class MissileStore
    {
        static string Root { get { return Path.Combine(KSPUtil.ApplicationRootPath, "GameData/MissileFoundry"); } }
        static string Designs { get { return Path.Combine(Root, "PluginData/Designs"); } }
        static string Parts { get { return Path.Combine(Root, "MyMissiles"); } }
        public static string Slug(string name) { var b = new StringBuilder(); foreach (char c in DesignText.CleanName(name).ToLowerInvariant()) { if (c < 128 && char.IsLetterOrDigit(c)) b.Append(c); else if (c > 127) b.Append(((int)c).ToString("x")); else if (b.Length > 0 && b[b.Length - 1] != '-') b.Append('-'); } return b.ToString().Trim('-'); }
        static string PartName(string name) { return "foundry-" + Slug(name); }

        // ---- designs
        public static List<MissileDesign> Mine() { var o = new List<MissileDesign>(); if (!Directory.Exists(Designs)) return o; foreach (var f in Directory.GetFiles(Designs, "*.missile").OrderBy(q => q)) { var d = DesignText.Read(File.ReadAllText(f).Trim()); if (d != null) o.Add(d); else Debug.LogWarning("[MissileFoundry] cannot read design " + f); } return o; }
        static string DesignFile(string name) { return Path.Combine(Designs, Slug(name) + ".missile"); }
        public static bool HasDesign(string name) { return File.Exists(DesignFile(name)); }
        public static void SaveDesign(MissileDesign d) { Directory.CreateDirectory(Designs); File.WriteAllText(DesignFile(d.name), DesignText.Write(d)); }
        public static void DeleteDesign(MissileDesign d) { if (HasDesign(d.name)) File.Delete(DesignFile(d.name)); }

        // ---- parts
        public static bool HasPart(string name) { return PartLoader.getPartInfoByName(PartName(name)) != null || File.Exists(Path.Combine(Parts, Slug(name) + ".cfg")); }
        /// <summary>Writes the part file and adds the part to the running game. done(true) = in the parts list now, done(false) = there after a restart.</summary>
        public static IEnumerator SavePart(MissileDesign d, string category, Action<bool> done)
        {
            Directory.CreateDirectory(Parts); string file = Path.Combine(Parts, Slug(d.name) + ".cfg"), name = PartName(d.name); var s = MissileSpec.Of(d);
            File.WriteAllText(file, "// Made in the Missile Foundry editor. Delete this file to remove the part.\n" + MissileSpec.PartFile(d, name, d.name, category, true, "Made in the Missile Foundry. " + s.about + ". " + d.Length.ToString("0.0") + " m long, " + (s.mass * 1000).ToString("0") + " kg."));
            AvailablePart ap = null; try { ap = Register(file); } catch (Exception e) { Debug.LogError("[MissileFoundry] " + d.name + " is saved, but could not be added to the running game: " + e); }
            if (ap == null) { done(false); yield break; }
            if (ap.partPrefab.DragCubes.Cubes.Count == 0) yield return PartLoader.Instance.StartCoroutine(DragCubeSystem.Instance.SetupDragCubeCoroutine(ap.partPrefab));
            if (ap.partPrefab.gameObject.activeSelf) ap.partPrefab.gameObject.SetActive(false);
            if (EditorPartList.Instance) EditorPartList.Instance.Refresh(); Debug.Log("[MissileFoundry] added part " + ap.name + " to " + category); done(true);
        }
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        /// <summary>Runs KSP's own part loading steps for one file.</summary>
        static AvailablePart Register(string file)
        {
            UrlDir dir = null; foreach (var q in GameDatabase.Instance.root.AllDirectories) if (q.url == "MissileFoundry/MyMissiles") dir = q; if (dir == null) { Debug.LogWarning("[MissileFoundry] the MyMissiles folder was not there when the game started"); return null; }
            var uf = new UrlDir.UrlFile(dir, new FileInfo(file)); dir.files.Add(uf); var uc = uf.configs.FirstOrDefault(q => q.type == "PART"); if (uc == null) { Debug.LogError("[MissileFoundry] no part found in " + file); return null; }
            var pl = PartLoader.Instance; var T = typeof(PartLoader); var parse = T.GetMethods(F).First(q => q.Name == "ParsePart"); var args = new object[parse.GetParameters().Length]; args[0] = uc; args[1] = uc.config; // Retooled has a third, optional helper
            var ap = parse.Invoke(pl, args) as AvailablePart; if (ap == null || ap.partPrefab == null) return null; string cat = null; if (ap.partConfig.TryGetValue("bdacategory", ref cat)) ap.partConfig.SetValue("autobdacategory", cat, true);
            var add = T.GetMethod("AddCompiledPart", F);
            if (add != null)
            {   // Retooled copies the part for its icon in the background: let that finish first
                var waiting = T.GetField("pendingIcons", F); var icons = waiting != null ? waiting.GetValue(pl) as IDictionary : null; var copy = icons != null && icons.Contains(ap) ? icons[ap] : null; var wait = copy != null ? copy.GetType().GetMethod("WaitForCompletion", F) : null; if (wait != null) wait.Invoke(copy, null);
                add.Invoke(pl, new object[] { ap });
            }
            else { T.GetMethod("CompilePartInfo", F).Invoke(pl, new object[] { ap, ap.partPrefab }); if (FlightGlobals.fetch) FlightGlobals.PersistentLoadedPartIds.Remove(ap.partPrefab.persistentId); PartLoader.LoadedPartsList.Add(ap); }
            ((IDictionary)T.GetField("APFinderByName", F).GetValue(pl))[ap.name] = ap; if (ap.iconPrefab) ((IDictionary)T.GetField("APFinderByIcon", F).GetValue(pl))[ap.iconPrefab] = ap; return ap;
        }
    }
}
