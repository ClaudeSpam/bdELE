using System.Collections.Generic;
using System.Linq;
using UnityEngine;

using BDArmory.UI;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Leading troops the way a strategy game does it. The camera goes free over the field; drag a box to pick, right click to send. What the right click does follows from what is under it:
    /// ground is move, an enemy is attack, your own carrier is get in. Dragging the right click sets which way they face. Shift adds to the list of orders instead of replacing it.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class FieldCommand : MonoBehaviour
    {
        class Step { public string what; public Vector3d at; public Vessel v; public Vector3 face; }
        public static bool On { get; private set; } static FieldCommand me; const string Lock = "ELEField"; public static readonly HashSet<GroundUnit> Picked = new(); static readonly HashSet<GroundUnit>[] groups = new HashSet<GroundUnit>[10]; static readonly Dictionary<GroundUnit, Queue<Step>> plans = new(); static readonly List<(Vector3d at, float till, Color c)> marks = new();
        Vector3d centre; float yaw, pitch = 48, dist = 28, wantDist = 28; Vector2 down, turn; bool boxing, sending; Vector3 sendAt; Vessel sendOn; string arm = ""; float clickAt, groupAt; int lastGroup = -1; Rect bar; Vector3 camPos; Quaternion camRot;
        static readonly Color Go = new(.45f, .95f, .55f), Hit = new(1, .42f, .3f), Ride = new(.45f, .8f, 1);

        void Start() { me = this; On = false; Picked.Clear(); plans.Clear(); marks.Clear(); for (int i = 0; i < 10; i++) groups[i] = new HashSet<GroundUnit>(); }
        void OnDestroy() { if (On) Enter(false); me = null; }
        public static void Enter(bool on)
        {
            if (on == On || me == null) return; var fc = FlightCamera.fetch; if (fc == null || on && (MapView.MapIsEnabled || CameraManager.Instance.currentCameraMode != CameraManager.CameraMode.Flight)) { if (on) { ScreenMessages.PostScreenMessage("Leave the map or cockpit first", 2f, ScreenMessageStyle.UPPER_CENTER); GroundPanel.Raise(); } return; } On = on;
            if (on)
            {
                var t = fc.mainCamera.transform; me.camPos = t.localPosition; me.camRot = t.localRotation; Picked.RemoveWhere(u => u.Gone); var u0 = GroundForce.Of(FlightGlobals.ActiveVessel) ?? GroundForce.Units.OrderBy(u => (u.At - FlightGlobals.ActiveVessel.CoM).sqrMagnitude).FirstOrDefault(); if (Picked.Count == 0 && u0 != null) Picked.Add(u0); var c = u0 != null ? u0.At : (Vector3)FlightGlobals.ActiveVessel.CoM; me.centre = Spot.Of(c); var up = FlightGlobals.getUpAxis(c); me.yaw = Vector3.SignedAngle(Soldier.North(up), Vector3.ProjectOnPlane(t.forward, up), up);
                fc.DeactivateUpdate(); InputLockManager.SetControlLock(ControlTypes.ALL_SHIP_CONTROLS | ControlTypes.CAMERACONTROLS | ControlTypes.CAMERAMODES | ControlTypes.STAGING | ControlTypes.GROUPS_ALL | ControlTypes.VESSEL_SWITCHING | ControlTypes.MAP_TOGGLE | ControlTypes.EVA_INPUT, Lock);
            }
            else { InputLockManager.RemoveControlLock(Lock); me.arm = ""; me.boxing = me.sending = false; var t = fc.mainCamera.transform; t.localPosition = me.camPos; t.localRotation = me.camRot; fc.ActivateUpdate(); if (FlightGlobals.ActiveVessel != null && FlightGlobals.ActiveVessel.state != Vessel.State.DEAD) fc.SetTargetVessel(FlightGlobals.ActiveVessel); GroundPanel.Raise(); }
        }

        // ---------------- orders
        static void Plan(GroundUnit u, Step s, bool add) { if (!plans.TryGetValue(u, out var q)) plans[u] = q = new Queue<Step>(); if (!add) { q.Clear(); Do(u, s); } else if (q.Count == 0 && Idle(u)) Do(u, s); else q.Enqueue(s); }
        static bool Idle(GroundUnit u) => u.squad != null ? u.squad.Order is SquadOrder.Hold or SquadOrder.Cover : u.drive == null && u.target == null;
        static void Do(GroundUnit u, Step s)
        {
            u.job?.units.Remove(u); u.job = null; u.did = ""; var p = Spot.At(s.at); if (u.squad != null) foreach (var g in u.squad.part.FindModulesImplementing<BDArmory.Weapons.ModuleWeapon>()) FireComputer.Stop(g);
            switch (s.what) { case "Move": u.Move(p); break; case "Attack": if (s.v != null) u.Attack(s.v); else u.Attack(p); break; case "Load": if (u.squad != null) { var b = s.v?.FindPartModulesImplementing<ModuleELESquadBay>().FirstOrDefault(q => q.CanTake(u.squad)); if (b == null || !u.squad.Load(b)) ScreenMessages.PostScreenMessage("No room in there", 2f, ScreenMessageStyle.UPPER_CENTER); } break; case "Suppress": if (u.squad != null) { u.squad.Hold(); u.squad.Look(p - u.At); FireComputer.Suppress(u.squad, p, 60); } else FireComputer.Order(new[] { u.v }, p, Fires.Effect, 4, false); break; }
            if (s.face != Vector3.zero) faces[u] = s.face; else faces.Remove(u);
        }
        static readonly Dictionary<GroundUnit, Vector3> faces = new();
        /// <summary>Sends everybody picked. Several units spread out side by side, across the way they will face.</summary>
        public static void Send(string what, Vector3 p, Vessel v, Vector3 face, bool add)
        {
            var l = Picked.Where(u => !u.Gone).ToList(); if (l.Count == 0) return; var up = FlightGlobals.getUpAxis(p); Vector3 mid = Vector3.zero; foreach (var u in l) mid += u.At; mid /= l.Count; var f = face != Vector3.zero ? face : Vector3.ProjectOnPlane(p - mid, up).normalized; var side = Vector3.Cross(up, f); l = l.OrderBy(u => Vector3.Dot(u.At - mid, side)).ToList(); float x = 0; var at = new List<float>(); foreach (var u in l) { float w = u.squad != null ? 16 : 20; at.Add(x + w / 2); x += w; }
            for (int i = 0; i < l.Count; i++) { var q = p + side * (what is "Move" or "Attack" && v == null ? at[i] - x / 2 : 0); if (Spot.Floor(q + up * 8, up, out var g)) q = g; Plan(l[i], new Step { what = what == "Load" && l[i].squad == null ? "Move" : what, at = Spot.Of(q), v = v, face = face }, add); }
            marks.Add((Spot.Of(p), Time.unscaledTime + 1.2f, what == "Move" ? Go : what == "Load" ? Ride : Hit));
        }
        void Now(string o) { foreach (var u in Picked.Where(u => !u.Gone).ToList()) { if (plans.TryGetValue(u, out var q)) q.Clear(); u.job?.units.Remove(u); u.job = null; u.did = ""; if (u.squad != null) foreach (var g in u.squad.part.FindModulesImplementing<BDArmory.Weapons.ModuleWeapon>()) FireComputer.Stop(g); switch (o) { case "Stop": u.Hold(); break; case "Cover": u.Cover(); break; case "Fall back": u.Back(null); break; case "Get out": u.bay?.Out(null); break; case "Smoke": if (u.squad != null) u.squad.Smoke(); else foreach (var c in u.v.FindPartModulesImplementing<BDArmory.CounterMeasure.CMDropper>()) c.DropCM(); break; } } }
        static string Next(string[] a, string s) => a[(System.Array.IndexOf(a, s) + 1) % a.Length];

        void FixedUpdate()
        {
            foreach (var u in plans.Keys.ToList()) { if (u.Gone) { plans.Remove(u); faces.Remove(u); continue; } if (!Idle(u)) continue; if (plans[u].Count > 0) Do(u, plans[u].Dequeue()); else if (faces.TryGetValue(u, out var f)) { u.squad?.Look(f); faces.Remove(u); } }
        }

        // ---------------- hands
        static bool Key(KeyCode k) => Input.GetKeyDown(k); static bool Ctrl => Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl); static bool Shift => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        Vector2 Mouse => new(Input.mousePosition.x, Screen.height - Input.mousePosition.y); bool OverBar => bar.Contains(Mouse) || FirePanel.Over(Mouse) || GroundPanel.Over(Mouse);
        bool Under(out Vector3 p, out Vessel v)
        {
            p = default; v = null; var cam = FlightCamera.fetch.mainCamera; float best = 26; foreach (var w in GroundForce.Foes.Concat(GroundForce.Units.Where(u => !u.Gone).Select(u => u.v))) { if (w == null) continue; var q = cam.WorldToScreenPoint(GroundForce.Of(w)?.At ?? (Vector3)w.CoM); if (q.z < 0) continue; float d = new Vector2(q.x - Input.mousePosition.x, q.y - Input.mousePosition.y).magnitude; if (d < best) { best = d; v = w; p = w.CoM; } }
            if (Physics.Raycast(cam.ScreenPointToRay(Input.mousePosition), out var h, 20000, (1 << 0) | (1 << 15), QueryTriggerInteraction.Ignore)) { var hv = h.collider.GetComponentInParent<Part>()?.vessel; if (hv != null) v = hv; if (v == null) p = h.point; return true; } return v != null;
        }
        GroundUnit At(Vector2 m) { var cam = FlightCamera.fetch.mainCamera; GroundUnit got = null; float best = 34; foreach (var u in GroundForce.Units) { if (u.Gone) continue; var q = cam.WorldToScreenPoint(u.At + (Vector3)u.v.upAxis); if (q.z < 0) continue; float d = (new Vector2(q.x, Screen.height - q.y) - m).magnitude; if (d < best) { best = d; got = u; } } return got; }

        void Update()
        {
            if (!On) return; if (MapView.MapIsEnabled || FlightDriver.Pause || !FlightGlobals.ready) { if (MapView.MapIsEnabled) Enter(false); return; } if (Key(KeyCode.Escape)) { if (arm != "") arm = ""; else { Enter(false); return; } } float dt = Time.unscaledDeltaTime;
            // camera
            var c = Spot.At(centre); var up = FlightGlobals.getUpAxis(c); var f = Quaternion.AngleAxis(yaw, up) * Soldier.North(up); var r = Vector3.Cross(up, f); float pace = dist * (Shift ? 2.2f : 1.1f) * dt; Vector3 mv = Vector3.zero; if (!Ctrl) { if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) mv += f; if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) mv -= f; if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) mv += r; if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) mv -= r; }
            if (Input.GetKey(KeyCode.Q)) yaw -= 80 * dt; if (Input.GetKey(KeyCode.E)) yaw += 80 * dt; if (Input.GetMouseButton(2)) { yaw += Input.GetAxis("Mouse X") * 4; pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 3, 12, 85); } if (!OverBar) wantDist = Mathf.Clamp(wantDist * Mathf.Pow(.86f, Input.mouseScrollDelta.y), 8, 900); dist = Mathf.Lerp(dist, wantDist, 1 - Mathf.Exp(-10 * dt));
            if (Key(KeyCode.Space) && Picked.Count > 0) { Vector3 m0 = Vector3.zero; foreach (var u in Picked) m0 += u.At; c = m0 / Picked.Count; } c += mv * pace; var b = FlightGlobals.currentMainBody; b.GetLatLonAlt(c, out double la, out double lo, out _); c = b.GetWorldSurfacePosition(la, lo, System.Math.Max(0, b.TerrainAltitude(la, lo))); centre = Spot.Of(c);
            // picking
            Picked.RemoveWhere(u => u.Gone); if (Input.GetMouseButtonDown(0) && !OverBar) { if (arm != "") { if (Under(out var p, out var v)) Send(arm, p, v, Vector3.zero, Shift); if (!Shift) arm = ""; } else { down = Mouse; boxing = true; } }
            if (boxing && Input.GetMouseButtonUp(0))
            {
                boxing = false; var m = Mouse; if (!Ctrl && !Shift) Picked.Clear(); if ((m - down).magnitude < 8) { var u = At(m); if (u != null) { if (Time.unscaledTime - clickAt < .35f) { foreach (var o in GroundForce.Units) if (!o.Gone && o.squad != null == (u.squad != null) && (u.squad != null || o.v.rootPart.partInfo == u.v.rootPart.partInfo)) Picked.Add(o); } else if (!Picked.Remove(u)) Picked.Add(u); clickAt = Time.unscaledTime; } }
                else { var box = Rect.MinMaxRect(Mathf.Min(down.x, m.x), Mathf.Min(down.y, m.y), Mathf.Max(down.x, m.x), Mathf.Max(down.y, m.y)); foreach (var u in GroundForce.Units) { if (u.Gone) continue; var q = FlightCamera.fetch.mainCamera.WorldToScreenPoint(u.At); if (q.z > 0 && box.Contains(new Vector2(q.x, Screen.height - q.y))) Picked.Add(u); } }
            }
            // sending
            if (Input.GetMouseButtonDown(1) && !OverBar) { if (arm != "") arm = ""; else if (Picked.Count > 0 && Under(out sendAt, out sendOn)) { sending = true; turn = Mouse; } }
            if (sending && Input.GetMouseButtonUp(1)) { sending = false; Vector3 face = Vector3.zero; if ((Mouse - turn).magnitude > 24 && Under(out var p2, out _)) face = Vector3.ProjectOnPlane(p2 - sendAt, up).normalized; string what = "Move"; if (sendOn != null) { var u = GroundForce.Of(sendOn); bool own = u != null && GroundForce.Units.Contains(u); what = !own && GroundForce.Foes.Contains(sendOn) ? "Attack" : (own && u.bay != null && !Picked.Contains(u) || !own && sendOn.FindPartModuleImplementing<ModuleELESquadBay>() != null) && Picked.Any(q => q.squad != null) ? "Load" : "Move"; } Send(what, sendAt, what == "Move" ? null : sendOn, face, Shift); }
            // keys
            for (int i = 1; i <= 9; i++) if (Key(KeyCode.Alpha0 + i)) { if (Ctrl) { groups[i].Clear(); foreach (var u in Picked) groups[i].Add(u); } else { groups[i].RemoveWhere(u => u.Gone); if (groups[i].Count == 0) continue; Picked.Clear(); foreach (var u in groups[i]) Picked.Add(u); if (lastGroup == i && Time.unscaledTime - groupAt < .4f) centre = Spot.Of(groups[i].First().At); lastGroup = i; groupAt = Time.unscaledTime; } }
            if (Key(KeyCode.F)) arm = "Attack"; if (Key(KeyCode.G)) arm = "Suppress"; if (Key(KeyCode.X)) Now("Stop"); if (Key(KeyCode.C)) Now("Cover"); if (Key(KeyCode.B)) Now("Fall back"); if (Key(KeyCode.V)) Now("Smoke"); if (Key(KeyCode.R)) Now("Get out"); if (Key(KeyCode.Tab)) { Picked.Clear(); foreach (var u in GroundForce.Units) if (!u.Gone) Picked.Add(u); }
        }
        void LateUpdate()
        {
            if (!On || FlightCamera.fetch == null) return; var c = Spot.At(centre); var up = FlightGlobals.getUpAxis(c); var f = Quaternion.AngleAxis(yaw, up) * Soldier.North(up); var look = Quaternion.AngleAxis(pitch, Vector3.Cross(up, f)) * f; var at = c + up - look * dist; if (Physics.Raycast(at + up * 400, -up, out var h, 401.5f, 1 << 15, QueryTriggerInteraction.Ignore)) at = h.point + up * 1.5f; var t = FlightCamera.fetch.mainCamera.transform; t.position = at; t.rotation = Quaternion.LookRotation(c + up - at, up);
        }

        // ---------------- drawing
        static GUIStyle mid; static System.Nullable<Vector2> On2(Vector3 p) { var q = FlightCamera.fetch.mainCamera.WorldToScreenPoint(p); return q.z > 0 ? new Vector2(q.x, Screen.height - q.y) : (Vector2?)null; }
        static void Box(Rect r, Color c, float w = 2) { ELETheme.Fill(new Rect(r.x, r.y, r.width, w), c); ELETheme.Fill(new Rect(r.x, r.yMax - w, r.width, w), c); ELETheme.Fill(new Rect(r.x, r.y, w, r.height), c); ELETheme.Fill(new Rect(r.xMax - w, r.y, w, r.height), c); }
        static void Dots(Vector3 a, Vector3 b, Color c) { float n = Mathf.Clamp((b - a).magnitude / 4, 2, 60); for (int i = 0; i <= n; i++) if (On2(Vector3.Lerp(a, b, i / n)) is Vector2 q) ELETheme.Fill(new Rect(q.x - 1.5f, q.y - 1.5f, 3, 3), c); }
        void OnGUI()
        {
            if (!On || !BDArmorySetup.GAME_UI_ENABLED || FlightCamera.fetch == null) return; mid ??= new GUIStyle(ELETheme.Small) { alignment = TextAnchor.MiddleCenter }; GUI.skin = ELETheme.Skin;
            if (Event.current.type == EventType.Repaint)
            {
                foreach (var u in GroundForce.Units) { if (u.Gone) continue; bool on = Picked.Contains(u); var up = (Vector3)u.v.upAxis; if (On2(u.At + up * (u.squad != null ? 1.6f : 3.2f)) is not Vector2 q) continue; float hp = u.Health; ELETheme.Fill(new Rect(q.x - 22, q.y, 44, 5), new Color(0, 0, 0, .7f)); ELETheme.Fill(new Rect(q.x - 21, q.y + 1, 42 * hp, 3), hp > .6f ? Go : hp > .3f ? C2UI.LinkWeak : Hit); if (on) { Box(new Rect(q.x - 26, q.y - 4, 52, 13), Go, 1.5f); ELETheme.Label(new Rect(q.x - 90, q.y - 22, 180, 17), u.v.vesselName, mid, Color.white); if (u.squad != null) foreach (var s in u.squad.All) if (s.Ok && !s.inside && On2(Spot.At(s.at)) is Vector2 g) ELETheme.Fill(new Rect(g.x - 5, g.y, 10, 2), Go); }
                    if (on && plans.TryGetValue(u, out var pl)) { var a = u.At; foreach (var s in pl) { var z = Spot.At(s.at); Dots(a, z, s.what == "Move" ? Go : s.what == "Load" ? Ride : Hit); a = z; } } }
                foreach (var v in GroundForce.Foes) if (v != null && On2(v.CoM + v.upAxis * 3) is Vector2 q) { Box(new Rect(q.x - 7, q.y - 7, 14, 14), Hit); ELETheme.Label(new Rect(q.x - 90, q.y - 24, 180, 16), v.vesselName, mid, Hit); }
                marks.RemoveAll(m => Time.unscaledTime > m.till); foreach (var m in marks) if (On2(Spot.At(m.at)) is Vector2 q) { float k = 8 + (m.till - Time.unscaledTime) * 14; Box(new Rect(q.x - k, q.y - k * .6f, 2 * k, 1.2f * k), m.c); }
                if (boxing && (Mouse - down).magnitude > 8) { var r = Rect.MinMaxRect(Mathf.Min(down.x, Mouse.x), Mathf.Min(down.y, Mouse.y), Mathf.Max(down.x, Mouse.x), Mathf.Max(down.y, Mouse.y)); ELETheme.Fill(r, new Color(.45f, .95f, .55f, .12f)); Box(r, Go, 1); } if (sending && (Mouse - turn).magnitude > 24 && Under(out var p2, out _)) Dots(sendAt, p2, Go); if (arm != "") ELETheme.Label(new Rect(Mouse.x + 16, Mouse.y + 8, 260, 20), arm == "Attack" ? "Attack here" : "Fire on this place", ELETheme.Body, Hit);
            }
            // the bar at the bottom: who is picked, what they can do, how they fight
            float W = Mathf.Min(Screen.width - 20, 940), H = 118; bar = new Rect((Screen.width - W) / 2, Screen.height - H - 8, W, H); GUI.Box(bar, "", ELETheme.Skin.window); float x = bar.x + 10, y = bar.y + 8; var l = Picked.Where(u => !u.Gone).ToList(); var sq = l.Where(u => u.squad != null).Select(u => u.squad).ToList();
            ELETheme.Label(new Rect(x, y, 210, 20), l.Count == 0 ? "Nobody picked" : l.Count == 1 ? l[0].v.vesselName : $"{l.Count} units picked", ELETheme.Body, ELETheme.Text); ELETheme.Label(new Rect(x, y + 20, 210, 36), l.Count == 0 ? "Drag a box over your troops" : l.Count == 1 ? l[0].Show : $"{sq.Count} squads, {l.Count - sq.Count} vehicles", ELETheme.Small, ELETheme.Muted);
            float X = x + 220, w = (bar.xMax - X - 10 - 7 * 5) / 8; int i = 0; void B(string s, string key, System.Action a, bool can = true, bool on = false) { GUI.enabled = can; if (GUI.Button(new Rect(X + i++ * (w + 5), y, w, 28), $"{s} [{key}]", on ? ELETheme.Selected : ELETheme.Button)) a(); GUI.enabled = true; } bool any = l.Count > 0;
            B("Attack", "F", () => arm = "Attack", any, arm == "Attack"); B("Suppress", "G", () => arm = "Suppress", any, arm == "Suppress"); B("Cover", "C", () => Now("Cover"), any); B("Stop", "X", () => Now("Stop"), any); B("Retreat", "B", () => Now("Fall back"), any); B("Smoke", "V", () => Now("Smoke"), any); B("Get out", "R", () => Now("Get out"), l.Any(u => u.bay != null && u.bay.Aboard > 0)); B("All", "Tab", () => { Picked.Clear(); foreach (var u in GroundForce.Units) if (!u.Gone) Picked.Add(u); });
            y += 36; i = 0; w = (bar.xMax - X - 10 - 4 * 5) / 5; void M(string name, System.Func<ModuleELESquad, string> get, System.Action<ModuleELESquad, string> set, string[] all) { var now = sq.Count > 0 ? get(sq[0]) : all[0]; bool same = sq.All(q => get(q) == now); GUI.enabled = sq.Count > 0; if (GUI.Button(new Rect(X + i++ * (w + 5), y, w, 28), $"{name}: {(same ? now : "mixed")}", ELETheme.Button)) { var n = Next(all, now); foreach (var q in sq) set(q, n); } GUI.enabled = true; }
            M("Fire", q => q.fire, (q, n) => q.fire = n, ModuleELESquad.Fires); M("Stance", q => q.stance, (q, n) => q.stance = n, ModuleELESquad.Stances); M("Shape", q => q.shape, (q, n) => q.shape = n, ModuleELESquad.Shapes); M("Advance", q => q.way0, (q, n) => q.way0 = n, ModuleELESquad.Ways); M("Pace", q => q.quiet ? "Quiet" : "Normal", (q, n) => q.quiet = n == "Quiet", new[] { "Normal", "Quiet" });
            y += 36; ELETheme.Label(new Rect(bar.x + 10, y, W - 330, 18), "Right click sends, drag it to set the facing. Shift queues. Ctrl+1 to 9 saves a group. WASD, wheel and middle mouse move the view.", ELETheme.Small, ELETheme.Muted); if (GUI.Button(new Rect(bar.xMax - 312, y - 2, 96, 24), "Artillery", ELETheme.Button)) FirePanel.Open(); if (GUI.Button(new Rect(bar.xMax - 211, y - 2, 96, 24), "Large map", ELETheme.Button)) GroundPanel.Toggle(); if (GUI.Button(new Rect(bar.xMax - 110, y - 2, 100, 24), "Leave [Esc]", ELETheme.Button)) Enter(false);
        }
    }
}
