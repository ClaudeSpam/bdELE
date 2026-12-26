using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace BDArmory.Avionics
{
    /// <summary>Puts the radar site on the game's loading screen in place of the picture on the moon. The studio logos before it stay, and so do the tips.</summary>
    [KSPAddon(KSPAddon.Startup.Instantly, true)]
    public class RadarSiteLoading : MonoBehaviour
    {
        void Start()
        {
            var file = KSPUtil.ApplicationRootPath + "GameData/BDArmoryAvionics/PluginData/loading.jpg"; var l = LoadingScreen.Instance; if (l == null || l.Screens == null || l.Screens.Count == 0 || !File.Exists(file)) return;
            var t = new Texture2D(2, 2, TextureFormat.RGB24, false); if (!ImageConversion.LoadImage(t, File.ReadAllBytes(file))) { Destroy(t); return; } t.name = "ELE radar site"; t.wrapMode = TextureWrapMode.Clamp;
            int from = Mathf.Min(3, l.Screens.Count - 1); bool shown = false;
            for (int i = from; i < l.Screens.Count; i++) { shown |= l.Screens[i].activeScreen != null; l.Screens[i].screens = new Object[] { t }; l.Screens[i].activeScreen = t; }
            // the picture may already be up by the time mods start
            if (shown && HarmonyLib.AccessTools.Field(typeof(LoadingScreen), "screenImage")?.GetValue(l) is RawImage r) r.texture = t;
            Debug.Log($"[ELE] loading screen: radar site on {l.Screens.Count - from} of {l.Screens.Count} screens, already up: {shown}");
        }
    }
}
