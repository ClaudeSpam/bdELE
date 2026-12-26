using System.Collections.Generic;
using UnityEngine;

using BDArmory.UI;
using BDArmory.Utils;

namespace BDArmory.Avionics.Orbital
{
    /// <summary>List of our satellites: at work or not, and when each can next look at the chosen place. Also what the Scout has close by.</summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class SpaceWindow : MonoBehaviour
    {
        public static bool Show; static Rect rect = new(240, 120, 430, 330); int idx = -1; Vector2 scroll; readonly Dictionary<System.Guid, string> pass = new(); float next; int turn; List<string> near = new();
        ModuleELESatellite holder; Vessel mark;
        void Start() { idx = GUIUtils.RegisterGUIRect(new Rect()); }
        void OnDestroy() { Hold(null, null); if (idx >= 0) GUIUtils.SetGUIRectVisible(idx, false); }
        static bool Place(out double lat, out double lon, out string name)
        {
            var wm = BDArmorySetup.Instance != null ? BDArmorySetup.Instance.ActiveWeaponManager : null; if (wm != null && wm.designatedGPSCoords != Vector3d.zero) { lat = wm.designatedGPSCoords.x; lon = wm.designatedGPSCoords.y; name = "the GPS target"; return true; }
            var v = FlightGlobals.ActiveVessel; lat = v.latitude; lon = v.longitude; name = "this place"; if (v.altitude < 70000) return true; lat = SpaceCenter.Instance.Latitude; lon = SpaceCenter.Instance.Longitude; name = "the space centre"; return true;
        }
        void Update()
        {
            if (idx >= 0) { GUIUtils.SetGUIRectVisible(idx, Show); if (Show) GUIUtils.UpdateGUIRect(rect, idx); } var c = Constellation.Instance; if (!Show || c == null || Time.time < next || FlightGlobals.ActiveVessel == null) return; next = Time.time + .5f;
            if (c.sats.Count > 0) { turn = (turn + 1) % c.sats.Count; var s = c.sats[turn]; if (s.v != null && Place(out var la, out var lo, out _)) { double now = Planetarium.GetUniversalTime(); pass[s.v.id] = s.kind == "Scout" ? "" : !Constellation.NextPass(s, FlightGlobals.GetHomeBody(), la, lo, out var a, out var b) ? "no pass in two days" : a - now < 15 ? $"in view for {(b - now) / 60:0} min" : $"in view in {(a - now) / 60:0} min for {(b - a) / 60:0} min"; } }
            Near();
        }
        /// <summary>What an inspector near the active craft can tell about craft around it.</summary>
        void Near()
        {
            near.Clear(); var me = FlightGlobals.ActiveVessel; var m = me.FindPartModuleImplementing<ModuleELESatellite>(); if (m == null || m.kind != "Scout" || !m.works) return;
            foreach (var v in FlightGlobals.Vessels) { if (v == null || v == me || v.mainBody != me.mainBody || v.LandedOrSplashed || v.altitude < 70000 || v.vesselType == VesselType.Flag) continue; float d = (float)(v.GetWorldPos3D() - me.CoMD).magnitude; if (d > 150000 || near.Count > 11) continue; double t = v.loaded ? v.totalMass : v.protoVessel.protoPartSnapshots.Count; var s = Constellation.Instance.sats.Find(q => q.v == v); near.Add($"{v.vesselName}: {(d > 2000 ? $"{d / 1000:0.0} km" : $"{d:0} m")}, {(v.obt_velocity - me.obt_velocity).magnitude:0.0} m/s, " + (v.vesselType == VesselType.Debris ? "debris" : d < 5000 && s != null ? $"{s.kind} satellite of team {s.team}, {(s.works ? "at work" : "dead")}" : v.loaded ? $"{t:0.0} t" : $"{t:0} parts")); }
        }
        void OnGUI() { if (!Show || !BDArmorySetup.GAME_UI_ENABLED || !HighLogic.LoadedSceneIsFlight) return; var old = GUI.skin; GUI.skin = ELETheme.Skin; rect = GUI.Window(784512, rect, Draw, "Satellites"); GUI.skin = old; }
        void Draw(int id)
        {
            if (GUI.Button(new Rect(rect.width - 20, 2, 18, 18), "×", ELETheme.Close)) Show = false; var c = Constellation.Instance; if (c == null || FlightGlobals.ActiveVessel == null) return; Place(out _, out _, out var where); float y = 26, w = rect.width - 16;
            var v = FlightGlobals.ActiveVessel; float err = c.NavError(Constellation.PlayerTeam, v.CoMD, v.mainBody, out int n); GUI.Label(new Rect(8, y, w, 18), $"Passes over {where}. Navigation: {n} in view{(err > 0 ? $", GPS weapons up to {err:0} m off" : "")}", ELETheme.Small); y += 20;
            scroll = GUI.BeginScrollView(new Rect(8, y, w, rect.height - y - 8), scroll, new Rect(0, 0, w - 18, c.sats.Count * 38 + near.Count * 17 + 60)); float q = 0;
            if (c.sats.Count == 0) { GUI.Label(new Rect(0, q, w, 18), "No satellites in orbit yet.", ELETheme.Body); q += 20; }
            foreach (var s in c.sats) { if (s.v == null) continue; pass.TryGetValue(s.v.id, out var p); GUI.Label(new Rect(0, q, w, 18), $"{s.v.vesselName}   {(!s.works ? "not working" : !s.linked ? "no link home" : "at work")}", ELETheme.Body); GUI.Label(new Rect(0, q + 17, w, 18), $"{s.v.orbit.PeA / 1000:0} x {s.v.orbit.ApA / 1000:0} km, {s.v.orbit.inclination:0}°   {p}", ELETheme.Small); q += 38; }
            if (near.Count > 0) { GUI.Label(new Rect(0, q, w, 18), "Close to this inspector", ELETheme.Body); q += 18; foreach (var l in near) { GUI.Label(new Rect(0, q, w, 17), l, ELETheme.Small); q += 17; } var t = v.targetObject?.GetVessel(); if (t != null && t.loaded && GUI.Button(new Rect(0, q + 2, 220, 20), holder != null ? "Let go" : $"Hold 40 m from {t.vesselName}", ELETheme.Button)) { if (holder != null) Hold(null, null); else Hold(v.FindPartModuleImplementing<ModuleELESatellite>(), t); } }
            GUI.EndScrollView(); GUI.DragWindow(new Rect(0, 0, rect.width - 24, 22));
        }
        /// <summary>The inspector's jets keep it 40 m from the target, on the side where it already is.</summary>
        void Hold(ModuleELESatellite m, Vessel t) { if (holder != null && held != null) held.OnFlyByWire -= Jets; holder = m; mark = t; held = m != null ? m.vessel : null; if (held != null) { held.OnFlyByWire += Jets; held.ActionGroups.SetGroup(KSPActionGroup.RCS, true); } }
        Vessel held;
        void Jets(FlightCtrlState c)
        {
            if (holder == null || mark == null || !mark.loaded || held == null || held.packed) { return; } var d = mark.CoM - held.CoM; var want = (d - d.normalized * 40) * .02f; if (want.magnitude > 3) want = want.normalized * 3; var e = Quaternion.Inverse(held.ReferenceTransform.rotation) * (want + (Vector3)(mark.obt_velocity - held.obt_velocity)); if (e.magnitude < .03f) return;
            c.X = Mathf.Clamp(-e.x * 4, -1, 1); c.Y = Mathf.Clamp(-e.z * 4, -1, 1); c.Z = Mathf.Clamp(-e.y * 4, -1, 1);
        }
    }
}
