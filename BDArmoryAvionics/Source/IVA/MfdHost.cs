using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

using BDArmory.Control;
using BDArmory.Radar;
using BDArmory.Settings;
using BDArmory.Targeting;
using BDArmory.UI;
using BDArmory.Utils;

namespace BDArmory.Avionics
{
    /// <summary>
    /// One cockpit screen that works by touch. The pages are ordinary GUI code on a 640 by 640 sheet: drawn into a texture, and
    /// the mouse is carried from the glass to the sheet, so BDArmory's own windows and ELE's run on it unchanged.
    /// </summary>
    public class MfdScreen
    {
        public const int Size = 640;
        public readonly RenderTexture rt = new(Size, Size, 24) { name = "ELE cockpit screen" };
        public readonly MfdPages pages;
        public Transform glass; public InternalProp prop;
        public float shown = -10;                   // when the screen last had this page up (Raster Prop Monitor screens have others)
        public float nextDraw; public Vector2 at;
        Vector3[] v; Vector2[] uv; int[] tri;
        public bool Alive => prop != null && glass != null;

        public MfdScreen(InternalProp p, Transform t) { prop = p; glass = t; rt.Create(); pages = new MfdPages(this); if (t != null) { var m = t.GetComponent<MeshFilter>(); if (m != null && m.sharedMesh != null && m.sharedMesh.isReadable) { v = m.sharedMesh.vertices; uv = m.sharedMesh.uv; tri = m.sharedMesh.triangles; } } }

        /// <summary>Where a ray meets the glass, in sheet coordinates with y down.</summary>
        public bool Hit(Ray ray, out Vector2 p, out float dist)
        {
            p = default; dist = float.MaxValue; if (v == null || uv.Length != v.Length) return false;
            var o = glass.InverseTransformPoint(ray.origin); var d = glass.InverseTransformVector(ray.direction); bool any = false;
            for (int i = 0; i + 2 < tri.Length; i += 3)
            {
                Vector3 a = v[tri[i]], e1 = v[tri[i + 1]] - a, e2 = v[tri[i + 2]] - a, h = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, h); if (Mathf.Abs(det) < 1e-12f) continue;
                var s = (o - a) / det; float u = Vector3.Dot(s, h); if (u < 0 || u > 1) continue; var q = Vector3.Cross(s, e1); float w = Vector3.Dot(d, q); if (w < 0 || u + w > 1) continue; float t = Vector3.Dot(e2, q); if (t < 0 || t > dist) continue;
                dist = t; any = true; var c = uv[tri[i]] + (uv[tri[i + 1]] - uv[tri[i]]) * u + (uv[tri[i + 2]] - uv[tri[i]]) * w; p = new Vector2(Mathf.Repeat(c.x, 1.0001f) * Size, (1 - Mathf.Repeat(c.y, 1.0001f)) * Size);
            }
            return any;
        }
        public void Free() { if (rt != null) { rt.Release(); UnityEngine.Object.Destroy(rt); } pages.Closed(); }
    }

    /// <summary>Draws the cockpit screens and carries the mouse to them.</summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class MfdHost : MonoBehaviour
    {
        public static MfdHost Instance;
        public static bool Drawing;                 // a screen is being drawn, so nothing may drag or move windows
        public static bool Painting { get; private set; } static Vector2 Hover;
        [HarmonyPatch(typeof(Event), nameof(Event.mousePosition), MethodType.Getter)] static class HoverPoint { static void Postfix(ref Vector2 __result) { if (Painting) __result = GUIUtility.ScreenToGUIPoint(Hover); } }
        static readonly List<MfdScreen> all = new();
        readonly List<MfdScreen> due = new();
        MfdScreen over, held; int guard = -1;
        public static Vector2? TestMouse; public static EventType TestEvent = EventType.Ignore;     // a test's mouse
        static Vector2 Mouse => TestMouse ?? (Vector2)Input.mousePosition;

        public static MfdScreen Add(InternalProp p, Transform glass) { var s = new MfdScreen(p, glass); all.Add(s); return s; }
        public static IEnumerable<MfdScreen> All => all;

        public static bool Inside => CameraManager.Instance != null && (CameraManager.Instance.currentCameraMode == CameraManager.CameraMode.IVA || CameraManager.Instance.currentCameraMode == CameraManager.CameraMode.Internal);
        static Camera Eye => InternalCamera.Instance != null ? InternalCamera.Instance.GetComponent<Camera>() ?? InternalCamera.Instance.GetComponentInChildren<Camera>() : null;

        void Awake() { Instance = this; guard = GUIUtils.RegisterGUIRect(new Rect()); }
        void OnDestroy() { foreach (var s in all) s.Free(); all.Clear(); MfdWindows.Reset(); if (guard >= 0) GUIUtils.SetGUIRectVisible(guard, false); if (Instance == this) Instance = null; }

        void Update()
        {
            for (int i = all.Count - 1; i >= 0; i--) if (!all[i].Alive) { all[i].Free(); all.RemoveAt(i); }
            due.Clear(); var was = over; over = null; var cam = Inside ? Eye : null; float now = Time.unscaledTime;
            bool flat = FlatWindowUnderMouse();
            if (cam != null && !MapView.MapIsEnabled)
            {
                var ray = cam.ScreenPointToRay(Mouse); float best = 4f; var near = new List<(float d, MfdScreen s)>();
                foreach (var s in all)
                {
                    if (!s.glass.gameObject.activeInHierarchy || now - s.shown > .6f) continue;
                    var to = s.glass.position - cam.transform.position; float d = to.magnitude; if (d > 6f || Vector3.Dot(to, cam.transform.forward) < -.3f) continue;
                    near.Add((d, s)); if (!flat && d < 5f && s.Hit(ray, out var p, out float t) && t < best) { best = t; over = s; s.at = p; }
                }
                if (held != null) over = held;
                int n = 0; foreach (var (d, s) in near.OrderBy(x => x.d)) if (s == over || TestMouse == null && now >= s.nextDraw && n++ < 3) { due.Add(s); s.nextDraw = now + (d < 2.2f ? .08f : .4f); s.pages.Prepare(); }
                if (over != null) { due.Remove(over); due.Insert(0, over); }
            }
            if (over != null || was != null)
            {   // the left mouse button is also BDArmory's trigger
                var m = new Vector2(Mouse.x, Screen.height - Mouse.y); GUIUtils.UpdateGUIRect(new Rect(m.x - 30, m.y - 30, 60, 60), guard); GUIUtils.SetGUIRectVisible(guard, over != null);
            }
            if (!Input.GetMouseButton(0)) held = null;
            MfdWindows.Tick();
        }

        /// <summary>An ordinary window lies over the cockpit there and gets the mouse.</summary>
        static bool FlatWindowUnderMouse()
        {
            if (TestMouse == null && UIDock.MouseOverWindow()) return true; if (!BDArmorySetup.GAME_UI_ENABLED) return false; var m = new Vector2(Mouse.x, Screen.height - Mouse.y); var wm = BDArmorySetup.Instance != null ? BDArmorySetup.Instance.ActiveWeaponManager : null;
            return BDArmorySetup.windowBDAToolBarEnabled && !MfdWindows.Shows("PANEL") && BDArmorySetup.WindowRectToolbar.Contains(m) || MfdWindows.Pod != null && !MfdWindows.Shows("POD") && BDArmorySetup.WindowRectTargetingCam.Contains(m)
                || wm != null && (wm.vesselRadarData != null && wm.vesselRadarData.guiEnabled && !MfdWindows.Shows("RADAR") && BDArmorySetup.WindowRectRadar.Contains(m) || wm.rwr != null && wm.rwr.rwrEnabled && wm.rwr.displayRWR && !MfdWindows.Shows("RWR") && BDArmorySetup.WindowRectRwr.Contains(m));
        }

        void OnGUI()
        {
            var e = Event.current;
            if (e.type == EventType.Layout || e.type == EventType.Repaint) { if (due.Count > 0) foreach (var s in due) Sheet(s, e); if (e.type == EventType.Repaint && TestEvent != EventType.Ignore && TestMouse != null) { e.type = TestEvent; TestEvent = EventType.Ignore; Handle(e); e.type = EventType.Repaint; } return; }
            Handle(e);
        }
        void Handle(Event e)
        {
            if (over == null || e.type == EventType.Used || e.type == EventType.Ignore) return;
            if (e.type == EventType.MouseDown) held = over;
            var target = over; Sheet(target, e);
            if (e.type == EventType.MouseUp) { held = null; target.pages.Released(); }
            else if (e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) e.Use();
        }

        /// <summary>Runs a screen's page for this event. The sheet is shifted so that the real mouse position falls on the touched point.</summary>
        void Sheet(MfdScreen s, Event e)
        {
            var mouse = new Vector2(Mathf.Round(e.mousePosition.x), Mathf.Round(e.mousePosition.y));
            var shift = s == over ? mouse - new Vector2(Mathf.Round(s.at.x), Mathf.Round(s.at.y)) : mouse + new Vector2(4000, 0);
            bool paint = e.type == EventType.Repaint; if (paint) shift = Vector2.zero;   // Unity's own drawing starts at the corner of the texture; HoverPoint puts the mouse right
            var was = GUI.matrix; var skin = GUI.skin; var old = RenderTexture.active; Drawing = true; Painting = paint; Hover = s == over ? s.at : new Vector2(-4000, -4000);
            try
            {
                if (paint) { RenderTexture.active = s.rt; GL.PushMatrix(); GL.Clear(true, true, new Color(.012f, .02f, .024f)); GL.LoadPixelMatrix(0, MfdScreen.Size, MfdScreen.Size, 0); }
                GUI.matrix = Matrix4x4.Translate(shift); s.pages.Draw();
            }
            catch (ExitGUIException) { }
            catch (Exception x) { s.pages.Failed(x); }
            finally { GUI.matrix = was; GUI.skin = skin; if (paint) { GL.PopMatrix(); RenderTexture.active = old; } Drawing = Painting = false; }
        }
    }

    /// <summary>Windows that are being shown on a cockpit screen: BDArmory's by calling their own drawing code, ELE's by taking them from UIDock.</summary>
    public static class MfdWindows
    {
        public class Win { public string key, title; public Func<bool> ready; public Action<int> draw; public Func<Rect> rect; public float wanted = -10; public bool dark = true; }
        static readonly Dictionary<string, Win> bda = new();
        static readonly Dictionary<string, string> why = new();

        // ELE windows: name in UIDock.Windows, window number, title
        public static readonly (string name, int id, string title)[] Ele = {
            ("TargetList", 71730302, "TARGETS"), ("GPS", 71730303, "GPS TARGETS"), ("Radar3D", 71730301, "3D RADAR"), ("Console", 71730310, "C2 CONSOLE"), ("IADS", 71730312, "AIR DEFENCE"), ("Link", 71730313, "DATA LINK"),
            ("EW", 71730333, "ELECTRONIC WAR"), ("LM", 71730334, "LOITER DRONES"), ("Feeds", 71730345, "CAMERA FEEDS"), ("Theatre", 71730340, "THEATRE"), ("Airfields", 71730360, "AIRFIELDS"), ("ATC", 71730361, "TOWER"),
            ("AAR", 71730332, "FIGHT REPORT"), ("Stealth", 71730393, "STEALTH"), ("C4ISRSettings", 71730314, "C2 SETTINGS") };
        class Taken { public GUI.WindowFunction func; public Rect rect; public float at = -10, wanted = -10; public bool opened; }
        static readonly Dictionary<int, Taken> taken = new();

        static MethodInfo M(Type t, string n) => AccessTools.Method(t, n);
        static MissileFire WM => BDArmorySetup.Instance != null ? BDArmorySetup.Instance.ActiveWeaponManager : null;
        public static ModuleTargetingCamera Pod { get { var v = FlightGlobals.ActiveVessel; if (v == null) return null; ModuleTargetingCamera first = null; foreach (var c in v.FindPartModulesImplementing<ModuleTargetingCamera>()) { if (c.cameraEnabled && ModuleTargetingCamera.activeCam == c) return c; if (first == null && c.cameraEnabled) first = c; } return first; } }

        static void Ensure()
        {
            if (bda.Count > 0) return;
            void Put(string key, string title, Type t, string method, Func<object> on, Func<Rect> r, Func<bool> ready) { var m = M(t, method); if (m == null) { Debug.LogWarning("[ELE MFD] no " + method); return; } var arg = new object[1]; bda[key] = new Win { key = key, title = title, rect = r, ready = ready, draw = id => { arg[0] = id; try { m.Invoke(on(), arg); } catch (TargetInvocationException x) { throw x.InnerException ?? x; } } }; }
            Put("PANEL", "WEAPON MANAGER", typeof(BDArmorySetup), "WindowBDAToolbar", () => BDArmorySetup.Instance, () => BDArmorySetup.WindowRectToolbar, () => WM != null);
            Put("SETTINGS", "BDARMORY SETTINGS", typeof(BDArmorySetup), "WindowSettings", () => BDArmorySetup.Instance, () => BDArmorySetup.WindowRectSettings, () => true);
            Put("RADAR", "RADAR", typeof(VesselRadarData), "WindowRadar", () => WM.vesselRadarData, () => BDArmorySetup.WindowRectRadar, () => WM != null && WM.vesselRadarData != null && WM.vesselRadarData.guiEnabled);
            Put("RWR", "WARNING RECEIVER", typeof(RadarWarningReceiver), "WindowRwr", () => WM.rwr, () => BDArmorySetup.WindowRectRwr, () => WM != null && WM.rwr != null && WM.rwr.rwrEnabled);
            Put("POD", "TARGETING CAMERA", typeof(ModuleTargetingCamera), "WindowTargetCam", () => Pod, () => BDArmorySetup.WindowRectTargetingCam, () => Pod != null && TargetingCamera.ReadyForUse);
            Put("AI", "AI PILOT", typeof(BDArmoryAIGUI), "WindowAIGUI", () => BDArmoryAIGUI.Instance, () => BDArmorySetup.WindowRectAI, () => BDArmoryAIGUI.Instance != null);
            Put("CRAFTS", "CRAFTS AND TEAMS", typeof(LoadedVesselSwitcher), "WindowVesselSwitcher", () => LoadedVesselSwitcher.Instance, () => BDArmorySetup.WindowRectVesselSwitcher, () => LoadedVesselSwitcher.Instance != null);
        }
        public static Win Get(string key) { Ensure(); return bda.TryGetValue(key, out var w) ? w : null; }

        /// <summary>Is this BDArmory window up on a cockpit screen right now? Then its copy on the flat screen is not needed.</summary>
        public static bool Shows(string key) => MfdHost.Inside && bda.TryGetValue(key, out var w) && Time.unscaledTime - w.wanted < .8f;
        public static bool Takes(int id) => MfdHost.Inside && taken.TryGetValue(id, out var t) && Time.unscaledTime - t.wanted < .8f;
        /// <summary>Windows drawn to fit the glass, so that their writing stays readable; the size on the flat screen is left alone.</summary>
        static GUI.WindowFunction Fit(int id, GUI.WindowFunction f, ref Rect r)
        {
            if (id == 71730301) { r.size = new Vector2(560, 560); return i => { var was = AvionicsSettings.Radar3DRect.size; AvionicsSettings.Radar3DRect.size = new Vector2(560, 560); try { f(i); } finally { AvionicsSettings.Radar3DRect.size = was; } }; }
            if (id == 71730310) { r.size = new Vector2(900, 860); return i => { var was = C4ISRSettings.ConsoleRect.size; C4ISRSettings.ConsoleRect.size = new Vector2(900, 860); try { f(i); } finally { C4ISRSettings.ConsoleRect.size = was; } }; }
            return f;
        }
        public static void Offer(int id, GUI.WindowFunction f, Rect r) { f = Fit(id, f, ref r); var t = taken[id]; t.func = f; t.rect = r; t.at = Time.unscaledTime; }

        /// <summary>Asks for an ELE window; it is there from the next frame on.</summary>
        public static bool Want(string name, out GUI.WindowFunction f, out Rect r)
        {
            f = null; r = default; var e = Ele.FirstOrDefault(x => x.name == name); if (e.name == null) return false;
            if (!taken.TryGetValue(e.id, out var t)) taken[e.id] = t = new Taken();
            var w = UIDock.Windows.FirstOrDefault(x => x.name == name); bool fresh = Time.unscaledTime - t.wanted > .8f; t.wanted = Time.unscaledTime;
            if (w.get != null && !w.get()) { if (!fresh && t.opened && t.func != null) { t.func = null; return false; } w.set(true); t.opened = true; }
            f = t.func; r = t.rect; return f != null;
        }

        /// <summary>Closes the windows that only a cockpit screen had opened, once it no longer shows them.</summary>
        public static void Tick() { foreach (var e in Ele) if (taken.TryGetValue(e.id, out var t) && t.opened && Time.unscaledTime - t.wanted > .8f) { t.opened = false; t.func = null; UIDock.Windows.FirstOrDefault(x => x.name == e.name).set?.Invoke(false); } }
        public static void Reset() { foreach (var e in Ele) if (taken.TryGetValue(e.id, out var t) && t.opened) UIDock.Windows.FirstOrDefault(x => x.name == e.name).set?.Invoke(false); taken.Clear(); }

        const float Away = 100000f;
        // BDArmory keeps running the window's code, which its own state depends on, but out of sight
        [HarmonyPatch(typeof(BDArmorySetup), "OnGUI")] static class HideBar { static void Prefix(out Vector2? __state) { __state = null; if (Shows("PANEL")) { __state = BDArmorySetup.WindowRectToolbar.position; BDArmorySetup.WindowRectToolbar.x += Away; } } static void Finalizer(Vector2? __state) { if (__state != null) BDArmorySetup.WindowRectToolbar.position = __state.Value; } }
        [HarmonyPatch(typeof(VesselRadarData), "OnGUI")] static class HideRadar { static void Prefix(out Vector2? __state) { __state = null; if (Shows("RADAR")) { __state = BDArmorySetup.WindowRectRadar.position; BDArmorySetup.WindowRectRadar.x += Away; } } static void Finalizer(Vector2? __state) { if (__state != null) BDArmorySetup.WindowRectRadar.position = __state.Value; } }
        [HarmonyPatch(typeof(RadarWarningReceiver), "OnGUI")] static class HideRwr { static void Prefix(out Vector2? __state) { __state = null; if (Shows("RWR")) { __state = BDArmorySetup.WindowRectRwr.position; BDArmorySetup.WindowRectRwr.x += Away; } } static void Finalizer(Vector2? __state) { if (__state != null) BDArmorySetup.WindowRectRwr.position = __state.Value; } }
        [HarmonyPatch(typeof(ModuleTargetingCamera), "OnGUI")] static class HidePod { static void Prefix(out Vector2? __state) { __state = null; if (Shows("POD")) { __state = BDArmorySetup.WindowRectTargetingCam.position; BDArmorySetup.WindowRectTargetingCam.x += Away; } } static void Finalizer(Vector2? __state) { if (__state != null) BDArmorySetup.WindowRectTargetingCam.position = __state.Value; } }
        [HarmonyPatch(typeof(GUIUtils), nameof(GUIUtils.DragWindow))] static class NoDrag { static bool Prefix() => !MfdHost.Drawing; }
        [HarmonyPatch(typeof(GUI), nameof(GUI.DragWindow), new Type[0])] static class NoDrag2 { static bool Prefix() => !MfdHost.Drawing; }
        [HarmonyPatch(typeof(GUI), nameof(GUI.DragWindow), typeof(Rect))] static class NoDrag3 { static bool Prefix() => !MfdHost.Drawing; }
        [HarmonyPatch(typeof(GUIUtils), "RepositionWindow")] static class NoMove { static bool Prefix() => !MfdHost.Drawing; }
    }
}
