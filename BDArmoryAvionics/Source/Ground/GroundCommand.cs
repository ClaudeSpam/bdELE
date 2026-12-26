using System.Collections.Generic;
using System.Linq;
using KSP.UI.Screens;
using UnityEngine;
using BDArmory.Control;
using BDArmory.Extensions;
using BDArmory.UI;

namespace BDArmory.Avionics
{
    /// <summary>A squad or a vehicle that can be given orders.</summary>
    public class GroundUnit
    {
        public Vessel v; public MissileFire wm; public ModuleELESquad squad; public ModuleELESquadBay bay; public TruckDriver drive; public Objective job; public string did = "", line = ""; public Vessel target; public float seen = -99, full; bool halted; float asked, haltAt = -99;
        public bool Gone => v == null || v.state == Vessel.State.DEAD || !v.loaded || v.parts.Count == 0; public Vector3 At => squad != null && squad.All.Count > 0 ? squad.Middle() : (Vector3)v.CoM; Vector3 Up => v.upAxis;
        public float Health { get { if (squad != null) return squad.Fit / (float)ModuleELESquad.Full; float h = 0; foreach (var p in v.parts) if (p != null) h += p.Damage(); full = Mathf.Max(full, h); return full > 0 ? h / full : 1; } }
        /// <summary>Long guns, rockets and missile launchers stand back; the rest goes forward.</summary>
        public bool Far { get; private set; } public bool Scout { get; private set; } public bool Air { get; private set; }
        public GroundUnit(Vessel v)
        {
            this.v = v; wm = v.FindPartModuleImplementing<MissileFire>(); squad = v.FindPartModuleImplementing<ModuleELESquad>(); bay = v.FindPartModuleImplementing<ModuleELESquadBay>(); string n = v.rootPart.partInfo.name.Replace('_', '.'); Scout = n.Contains("Scout"); Air = n.Contains("SAMTruck") || n.Contains("LRTruck") || n.Contains("AirDefence");
            Far = Air || n.Contains("StrikeTruck") || n.Contains("Artillery") || n.Contains("RocketTruck") || v.FindPartModuleImplementing<ModuleELECarrier>() != null;
        }
        public static bool Is(Vessel v) => v != null && v.loaded && !v.packed && v.Landed && v.rootPart != null && v.FindPartModuleImplementing<MissileFire>() != null && (v.FindPartModuleImplementing<ModuleELESquad>() != null || v.FindPartModuleImplementing<ModuleELETracks>() != null);
        public void Guard(bool on) { if (wm != null && wm.guardMode != on) wm.ToggleGuardMode(); }
        void Stop() { if (drive != null) drive.Finish(); drive = null; target = null; halted = false; }
        public void Hold() { did = "hold"; line = "Holding"; if (squad != null) { squad.Hold(); return; } Stop(); Guard(true); v.ActionGroups.SetGroup(KSPActionGroup.Brakes, true); }
        public void Move(Vector3 to, string say = "Moving") { line = say; if (squad != null) { squad.Move(to); return; } target = null; halted = false; Guard(true); foreach (var m in v.rootPart.FindModulesImplementing<ModuleELEMover>()) if (m.id is "spade" or "legs" or "mast" or "ramp") m.Go(false); drive = TruckDriver.Send(v, to, Vector3.ProjectOnPlane(to - At, Up).normalized); }
        public void Attack(Vessel t) { line = "Attacking " + t.vesselName; if (squad != null) { squad.Attack(t); return; } target = t; Guard(true); Close(t); }
        public void Attack(Vector3 to) { if (squad != null) { squad.Attack(to); line = "Attacking"; } else Move(to, "Attacking"); }
        public void Cover() { line = "Taking cover"; if (squad != null) squad.TakeCover(); else { Hold(); line = "Smoke out, holding"; foreach (var c in v.FindPartModulesImplementing<BDArmory.CounterMeasure.CMDropper>()) c.DropCM(); } }
        public void Back(Vector3? to) { line = "Falling back"; if (squad != null) { squad.FallBack(to); return; } var e = GroundForce.Nearest(this); Vector3 away = e != null ? Vector3.ProjectOnPlane(At - (Vector3)e.CoM, Up).normalized : -Vector3.ProjectOnPlane(v.ReferenceTransform.up, Up).normalized; foreach (var c in v.FindPartModulesImplementing<BDArmory.CounterMeasure.CMDropper>()) c.DropCM(); Move(to ?? At + away * 600, "Falling back"); }
        float Reach => Far ? 6000 : Scout ? 1100 : 900;
        void Close(Vessel t) { Vector3 d = Vector3.ProjectOnPlane(At - (Vector3)t.CoM, Up); if (d.magnitude > Reach) { asked = Time.time; drive = TruckDriver.Send(v, (Vector3)t.CoM + d.normalized * Reach * .85f, -d.normalized); } }
        /// <summary>Once a second.</summary>
        public void Tick()
        {
            var e = wm?.currentTarget?.Vessel; if (e != null && e.LandedOrSplashed) seen = Time.time; if (squad != null) { line = squad.Doing; return; } if (drive != null && (drive.There || drive.Stuck)) { bool bad = drive.Stuck; Stop(); line = bad ? "Stuck" : "In place"; Guard(true); if (!bad) foreach (var m in v.rootPart.FindModulesImplementing<ModuleELEMover>()) if (m.id is "spade" or "legs" or "mast") m.Go(true); }
            if (target != null) { if (target.state == Vessel.State.DEAD || target.parts.Count == 0) { Stop(); line = "Target destroyed"; } else if (drive == null && Time.time - asked > 15) Close(target); }
            // a crew stops to shoot, but not for ever: after a while it closes in some more
            if (drive != null && !Far && line != "Falling back") { bool fight = Time.time - seen < 8 && e != null && (e.CoM - v.CoM).magnitude < 1500; if (halted && Time.time - haltAt > 14 || !halted && Time.time - haltAt < 30) fight = false; if (fight != halted) { halted = fight; if (fight) haltAt = Time.time; drive.wait = fight; v.ActionGroups.SetGroup(KSPActionGroup.Brakes, fight); } }
        }
        public string Show => squad != null ? line : line + (drive != null ? halted ? ", halted to fight" : ", " + drive.note : "") + (bay != null && bay.Aboard > 0 ? $", {bay.Aboard} aboard" : "");
    }

    public enum Aim { Attack, Hold, FallBack }

    /// <summary>One thing the ground commander has been told to get done, and the units it uses for it.</summary>
    public class Objective
    {
        public Aim aim; public Vector3d at, from; public readonly List<GroundUnit> units = new(); public string state = "Starting"; public int began; float born = Time.time, clear; int leg; float legT;
        public bool Done; Vector3 Up => FlightGlobals.getUpAxis(Spot.At(at));
        public Objective(Aim a, Vector3 to, IEnumerable<GroundUnit> u) { aim = a; at = Spot.Of(to); foreach (var g in u) { g.job?.units.Remove(g); g.job = this; g.did = ""; units.Add(g); } began = units.Count; Vector3 m = Vector3.zero; foreach (var g in units) m += g.At; from = Spot.Of(units.Count > 0 ? m / units.Count : to); }
        static void Do(GroundUnit g, string key, System.Action act) { if (g.did == key) return; g.did = key; act(); }
        void Turn(Aim a, Vector3 to, string why) { aim = a; at = Spot.Of(to); state = why; born = Time.time; clear = 0; leg = 0; foreach (var g in units) g.did = ""; }
        public void Tick()
        {
            units.RemoveAll(g => g.Gone); if (units.Count == 0) { Done = true; return; } Vector3 to = Spot.At(at), start = Spot.At(from), dir = Vector3.ProjectOnPlane(to - start, Up); dir = dir.magnitude > 5 ? dir.normalized : Soldier.North(Up); var side = Vector3.Cross(Up, dir); float now = Time.time - born;
            var squads = units.Where(g => g.squad != null).ToList(); var cars = units.Where(g => g.squad == null).ToList(); var front = cars.Where(g => !g.Far).ToList(); float Dist(GroundUnit g) => Vector3.ProjectOnPlane(g.At - to, Up).magnitude;
            // too much lost: the commander breaks off by himself
            if (aim == Aim.Attack && began > 1 && units.Sum(g => g.Health) < began * .4f && now > 10) { Turn(Aim.FallBack, start, "Losses too high, pulling back"); return; }
            if (aim == Aim.Attack)
            {
                // infantry rides if it is far and somebody has room
                foreach (var g in squads.ToList()) if (Dist(g) > 450 && g.squad.Order != SquadOrder.Load && !g.squad.UnderFire) { var c = front.Where(k => k.bay != null && k.bay.CanTake(g.squad) && (k.At - g.At).magnitude < 400).OrderBy(k => (k.At - g.At).sqrMagnitude).FirstOrDefault(); if (c != null) { c.Hold(); c.did = "wait"; g.squad.Load(c.bay); g.did = "load"; } }
                bool loading = squads.Any(g => g.squad.Order == SquadOrder.Load) && now < 120; int i = 0; state = loading ? "Squads mounting up" : "Moving up";
                foreach (var g in front)
                {
                    if (g.bay != null && (g.bay.Coming != null && g.bay.Coming.Order == SquadOrder.Load || g.bay.Busy)) { i++; continue; } if (loading && !g.Scout) { i++; continue; } float back = g.Scout ? 700 : g.bay != null && g.bay.Aboard > 0 ? 330 : g.bay != null ? 240 : 130; var spot = to - dir * back + side * ((i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 45f); i++;
                    bool near = (g.At - spot).magnitude < 60, hot = g.v.srfSpeed < 1.5f && Time.time - g.seen < 6 && Dist(g) < 420; if (g.bay != null && g.bay.Aboard > 0 && (near && g.drive == null || hot)) { var goal = to; if (hot) g.Hold(); g.did = "drop"; g.bay.Out(q => { q.Attack(goal); GroundForce.Join(this, q.vessel, "assault"); }); continue; }
                    if (g.did == "drop") continue; Do(g, "up", () => g.Move(spot, "Attacking"));
                }
                foreach (var g in cars.Where(g => g.Far)) if (Dist(g) > 9000 && !g.Air) Do(g, "range", () => g.Move(to - dir * 7000, "Moving into range")); else Do(g, "fire", g.Hold);
                foreach (var g in squads) if (g.squad.Order != SquadOrder.Load && !loading) Do(g, "assault", () => g.Attack(to)); else if (g.squad.Order == SquadOrder.Hold && g.did == "load") g.did = "";
                bool foe = GroundForce.Foes.Any(f => (f.CoM - to).magnitude < 600), here = units.Any(g => Dist(g) < (g.squad != null ? 60 : 300)); if (units.Any(g => Time.time - g.seen < 8)) state = "In contact"; clear = here && !foe ? clear + 1 : 0; if (clear > 12) Turn(Aim.Hold, to, "Objective taken, digging in");
            }
            else if (aim == Aim.Hold)
            {
                if (now > 8 && state != "Objective taken, digging in" || now > 30) state = units.Any(g => Time.time - g.seen < 8) ? "Holding, in contact" : "Holding"; int i = 0; var e = GroundForce.Foes.OrderBy(f => (f.CoM - to).sqrMagnitude).FirstOrDefault(); if (e != null) { dir = Vector3.ProjectOnPlane(e.CoM - to, Up).normalized; side = Vector3.Cross(Up, dir); }
                foreach (var g in squads) { var p = to + dir * 25 + side * ((i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 35f); i++; if (g.did == "") Do(g, "to", () => g.Move(p)); else if (g.did == "to" && g.squad.Order == SquadOrder.Hold) Do(g, "dig", g.Cover); }
                i = 0; foreach (var g in cars) { var p = to - dir * (g.Far ? 260 : g.Scout ? -60 : 20) + side * ((i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 40f + 18); i++; Do(g, "to", () => { if ((g.At - p).magnitude > 60) g.Move(p, "Taking position"); else g.Hold(); }); if (g.bay != null && g.bay.Aboard > 0 && g.drive == null && !g.bay.Busy) g.bay.Out(q => { q.Move(to + dir * 30); GroundForce.Join(this, q.vessel, "to"); }); }
            }
            else
            {
                // half goes while the other half shoots
                if (leg == 0) { state = "Falling back, first half"; for (int i = 0; i < units.Count; i++) { var g = units[i]; if (g.squad != null || g.Far || i % 2 == 0) { var p = to + side * (i - units.Count * .5f) * 30f; Do(g, "back", () => g.Back(p)); } else Do(g, "cover", g.Cover); } leg = 1; legT = Time.time; }
                else if (leg == 1 && (Time.time - legT > 40 || units.Where(g => g.did == "back").All(g => g.squad != null || g.drive == null))) { leg = 2; state = "Falling back, second half"; for (int i = 0; i < units.Count; i++) { var g = units[i]; var p = to + side * (i - units.Count * .5f) * 30f; Do(g, g.did == "back" ? "back" : "back2", () => g.Back(p)); } legT = Time.time; }
                else if (leg == 2 && (units.All(g => Dist(g) < 200) || Time.time - legT > 240)) Turn(Aim.Hold, to, "Regrouped");
            }
        }
    }

    /// <summary>Knows every ground unit on your side and what the enemy has shown of itself, and runs the objectives.</summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class GroundForce : MonoBehaviour
    {
        public static readonly List<GroundUnit> Units = new(); public static readonly List<Vessel> Foes = new(); public static readonly List<Objective> Jobs = new(); static readonly Dictionary<Vessel, float> spotted = new(); static float next; static BDArmory.Competition.BDTeam side;
        void Start() { Units.Clear(); Foes.Clear(); Jobs.Clear(); spotted.Clear(); next = 0; side = null; }
        void FixedUpdate() { if (Time.time < next || !FlightGlobals.ready) return; next = Time.time + 1; try { Refresh(); foreach (var u in Units) u.Tick(); foreach (var j in Jobs.ToList()) j.Tick(); Jobs.RemoveAll(j => j.Done); } catch (System.Exception e) { Debug.LogError("[ELE ground]: " + e); } }
        public static Vessel Nearest(GroundUnit u) => Foes.Where(f => f != null).OrderBy(f => (f.CoM - u.At).sqrMagnitude).FirstOrDefault();
        public static GroundUnit Of(Vessel v) { var u = Units.Find(q => q.v == v); if (u == null && GroundUnit.Is(v)) { u = new GroundUnit(v); Units.Add(u); } return u; }
        public static void Join(Objective j, Vessel v, string did) { var u = Of(v); if (u == null) return; u.job?.units.Remove(u); u.job = j; u.did = did; if (!j.units.Contains(u)) j.units.Add(u); }
        public static void Give(Aim a, Vector3 at, IEnumerable<GroundUnit> u) { var l = u.Where(g => !g.Gone).ToList(); if (l.Count == 0) return; Jobs.Add(new Objective(a, at, l)); next = 0; }
        static void Refresh()
        {
            var own = FlightGlobals.ActiveVessel?.FindPartModuleImplementing<MissileFire>()?.Team; if (own != null) side = own; Units.RemoveAll(u => u.Gone || side != null && u.wm != null && u.wm.Team != side); foreach (var v in FlightGlobals.VesselsLoaded) if (GroundUnit.Is(v)) { var w = v.FindPartModuleImplementing<MissileFire>(); side ??= w.Team; if (w.Team == side) Of(v); }
            void See(Vessel v) { if (v != null && v.loaded && v.LandedOrSplashed && v.state != Vessel.State.DEAD) spotted[v] = Time.time; } foreach (var u in Units) { See(u.wm?.currentTarget?.Vessel); if (u.squad != null) See(u.squad.Sees); }
            var net = DataLinkNetwork.For(side); if (net != null) foreach (var t in net.tracks.Values) if (t.hostile && !t.isMissile && Time.time - t.lastSeen < 10) See(t.vessel); Foes.Clear(); foreach (var k in spotted.Keys.ToList()) if (k == null || k.state == Vessel.State.DEAD || k.parts.Count == 0 || Time.time - spotted[k] > 60) spotted.Remove(k); else { var w = k.FindPartModuleImplementing<MissileFire>(); if (w != null && w.Team != side) Foes.Add(k); }
        }
    }

    /// <summary>The orders window: units on the left, a small map on the right, orders below. Pick units, pick an order, click the ground or the map.</summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class GroundPanel : MonoBehaviour
    {
        const int Id = 71730377; static bool show; static Rect rect = new(90, 90, 760, 476); static readonly HashSet<GroundUnit> picked = new(); static string arm = ""; static float span = 2500; static bool follow = true; static Vector3d centre; Vector2 scroll; ApplicationLauncherButton button; bool locked; static Texture2D icon; static Rect drawn; public static bool Over(Vector2 m) => show && drawn.Contains(m);
        static readonly string[] Pointed = { "Move", "Attack", "Load in", "Fire on", "Objective: attack", "Objective: hold", "Objective: fall back" };
        public static void Open(Vessel v = null) { show = true; if (v != null) { var u = GroundForce.Of(v); if (u != null) { picked.Clear(); picked.Add(u); } } } public static bool Showing => show; public static void Toggle() => show = !show; public static void Raise() { foreach (var p in FindObjectsOfType<GroundPanel>()) if (p.button != null) p.button.SetFalse(false); }
        System.Collections.IEnumerator Start() { picked.Clear(); arm = ""; if (icon == null) icon = Helmet(38); while (!ApplicationLauncher.Ready) yield return null; button = ApplicationLauncher.Instance.AddModApplication(() => FieldCommand.Enter(true), () => { FieldCommand.Enter(false); show = false; arm = ""; }, null, null, null, null, ApplicationLauncher.AppScenes.FLIGHT | ApplicationLauncher.AppScenes.MAPVIEW, icon); }
        void OnDestroy() { if (button != null && ApplicationLauncher.Instance != null) ApplicationLauncher.Instance.RemoveModApplication(button); Lock(false); }
        static Texture2D Helmet(int n) { var t = new Texture2D(n, n, TextureFormat.ARGB32, false); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float X = (x + .5f) / n * 2 - 1, Y = (y + .5f) / n * 2 - 1; bool dome = Y > -.08f && X * X / .56f + (Y + .08f) * (Y + .08f) / .52f < 1, rim = Mathf.Abs(X) < .86f && Y <= -.08f && Y > -.26f, strap = Mathf.Abs(Mathf.Abs(X) - .52f + (-.26f - Y) * .5f) < .07f && Y <= -.26f && Y > -.72f; t.SetPixel(x, y, dome || rim || strap ? new Color(.86f, .9f, .86f, 1) : Color.clear); } t.Apply(); return t; }
        void Lock(bool on) { if (on == locked) return; locked = on; if (on) InputLockManager.SetControlLock(ControlTypes.CAMERACONTROLS | ControlTypes.MAP_UI, "ELEGround"); else InputLockManager.RemoveControlLock("ELEGround"); }

        // ---------------- orders
        static List<GroundUnit> Sel { get { picked.RemoveWhere(u => u.Gone); return picked.ToList(); } }
        static void Now(string o) { arm = ""; foreach (var u in Sel) { u.job?.units.Remove(u); u.job = null; u.did = ""; switch (o) { case "Hold": u.Hold(); break; case "Take cover": u.Cover(); break; case "Fall back": u.Back(null); break; case "Get out": u.bay?.Out(null); break; } } }
        static void At(string o, Vector3 p, Vessel v)
        {
            if (o == "Fire on") { FirePanel.Target(p, v != null ? v.vesselName : "Picked point"); return; } var s = Sel; if (o.StartsWith("Objective")) { GroundForce.Give(o.EndsWith("attack") ? Aim.Attack : o.EndsWith("hold") ? Aim.Hold : Aim.FallBack, p, s.Count > 0 ? s : GroundForce.Units.ToList()); return; } int i = 0; var up = FlightGlobals.getUpAxis(p);
            foreach (var u in s)
            {
                u.job?.units.Remove(u); u.job = null; u.did = ""; var q = p + Vector3.Cross(up, Soldier.North(up)) * ((i + 1) / 2 * (i % 2 == 0 ? 1 : -1) * 25f); i++;
                if (o == "Move") u.Move(q); else if (o == "Attack") { if (v != null) u.Attack(v); else u.Attack(q); } else if (o == "Load in" && u.squad != null) { var b = v?.FindPartModuleImplementing<ModuleELESquadBay>() ?? GroundForce.Units.Where(c => c.bay != null && c.bay.CanTake(u.squad)).OrderBy(c => (c.At - p).sqrMagnitude).FirstOrDefault()?.bay; if (b == null || !u.squad.Load(b)) ScreenMessages.PostScreenMessage("No carrier with room there", 3f, ScreenMessageStyle.UPPER_CENTER); }
            }
        }
        void Update()
        {
            if (arm == "" || !show || MapView.MapIsEnabled) return; if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) { arm = ""; return; } if (!Input.GetMouseButtonUp(0)) return; var m = Input.mousePosition; if (drawn.Contains(new Vector2(m.x, Screen.height - m.y)) || UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()) return;
            if (Physics.Raycast(FlightCamera.fetch.mainCamera.ScreenPointToRay(m), out var h, 20000, (1 << 0) | (1 << 15), QueryTriggerInteraction.Ignore)) { At(arm, h.point, h.collider.GetComponentInParent<Part>()?.vessel); if (!Input.GetKey(KeyCode.LeftShift)) arm = ""; }
        }

        // ---------------- drawing
        void OnGUI()
        {
            if (!show || !BDArmorySetup.GAME_UI_ENABLED || FlightGlobals.ActiveVessel == null) { Lock(false); return; } rect = AvionicsCore.DrawWindow(Id, rect, Draw, "Ground forces", ELETheme.Skin); float k = BDArmory.Settings.BDArmorySettings.UI_SCALE_ACTUAL; drawn = new Rect(rect.x, rect.y, rect.width * k, rect.height * k); Lock(drawn.Contains(Event.current.mousePosition)); if (Event.current.type == EventType.Repaint && !MapView.MapIsEnabled) Marks();
        }
        /// <summary>Name tags over your units and a mark on each objective, in the world.</summary>
        void Marks()
        {
            var cam = FlightCamera.fetch.mainCamera; void Tag(Vector3 p, string s, Color c) { var q = cam.WorldToScreenPoint(p); if (q.z > 0 && q.z < 6000) ELETheme.Label(new Rect(q.x - 80, Screen.height - q.y - 9, 160, 18), s, new GUIStyle(ELETheme.Small) { alignment = TextAnchor.MiddleCenter }, c); }
            foreach (var u in GroundForce.Units) if (!u.Gone) Tag(u.At + (Vector3)u.v.upAxis * (u.squad != null ? 2f : 4f), u.v.vesselName, picked.Contains(u) ? ELETheme.Accent : ELETheme.Text); foreach (var j in GroundForce.Jobs) { var p = Spot.At(j.at); Tag(p + FlightGlobals.getUpAxis(p) * 3, $"▼ {(j.aim == Aim.FallBack ? "Fall back" : j.aim.ToString())}", C2UI.LinkWeak); }
        }
        void Draw(int id)
        {
            const float L = 300; float H = rect.height; var units = GroundForce.Units; if (GUI.Button(new Rect(rect.width - 26, 4, 20, 18), "×", ELETheme.Close)) { show = false; arm = ""; if (button != null) button.SetFalse(false); }
            // units
            if (GUI.Button(new Rect(10, 30, 92, 22), "All", ELETheme.Button)) { picked.Clear(); foreach (var u in units) picked.Add(u); } if (GUI.Button(new Rect(106, 30, 92, 22), "Squads", ELETheme.Button)) { picked.Clear(); foreach (var u in units) if (u.squad != null) picked.Add(u); } if (GUI.Button(new Rect(202, 30, 98, 22), "Vehicles", ELETheme.Button)) { picked.Clear(); foreach (var u in units) if (u.squad == null) picked.Add(u); }
            var box = new Rect(10, 58, L - 10, H - 58 - 138); GUI.Box(box, "", ELETheme.Skin.box); scroll = GUI.BeginScrollView(box, scroll, new Rect(0, 0, box.width - 18, units.Count * 40 + 4)); float y = 2;
            if (units.Count == 0) ELETheme.Label(new Rect(8, 8, box.width - 20, 40), "No ground units here yet. Launch a squad or a vehicle.", ELETheme.Small, ELETheme.Muted);
            foreach (var u in units.ToList()) { if (u.Gone) continue; bool on = picked.Contains(u); var r = new Rect(2, y, box.width - 22, 38); if (on) ELETheme.Fill(r, new Color(ELETheme.Accent.r, ELETheme.Accent.g, ELETheme.Accent.b, .16f)); ELETheme.Label(new Rect(8, y + 2, r.width - 66, 18), u.v.vesselName, ELETheme.Body, on ? ELETheme.Accent : ELETheme.Text); ELETheme.Label(new Rect(8, y + 19, r.width - 12, 17), u.Show, ELETheme.Small, ELETheme.Muted); float hp = u.Health; ELETheme.Meter(new Rect(r.width - 54, y + 9, 50, 5), hp, hp > .6f ? C2UI.LinkGood : hp > .3f ? C2UI.LinkWeak : C2UI.LinkLost);
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { if (Event.current.clickCount == 2) FlightGlobals.SetActiveVessel(u.v); else if (Event.current.control || Event.current.shift) { if (!picked.Remove(u)) picked.Add(u); } else { picked.Clear(); picked.Add(u); } Event.current.Use(); } y += 40; }
            GUI.EndScrollView(); Map(new Rect(L + 8, 30, rect.width - L - 18, H - 30 - 138));
            // orders
            float by = H - 130, w = (rect.width - 20 - 7 * 5) / 8f; ELETheme.Label(new Rect(10, by, 700, 18), arm != "" ? $"{arm}: click the ground or the map. Right click or Esc cancels." : picked.Count == 0 ? "Pick units above. Ctrl adds more, double click jumps to one. Objectives without a pick use everybody." : $"{Sel.Count} picked", ELETheme.Small, arm != "" ? ELETheme.Accent : ELETheme.Muted); float x = 10;
            foreach (var o in new[] { "Move", "Attack", "Hold", "Take cover", "Load in", "Get out", "Fall back", "Fire on" }) { bool can = o == "Fire on" ? units.Any(u => u.squad == null && FireComputer.Gun(u.v) != null) : o == "Load in" ? picked.Any(u => u.squad != null) : o == "Get out" ? picked.Any(u => u.bay != null && u.bay.Aboard > 0) : picked.Count > 0; GUI.enabled = can; if (GUI.Button(new Rect(x, by + 22, w, 26), o, arm == o ? ELETheme.Selected : ELETheme.Button)) { if (Pointed.Contains(o)) arm = arm == o ? "" : o; else Now(o); } x += w + 5; } GUI.enabled = true;
            ELETheme.Label(new Rect(10, by + 54, 130, 24), "Commander", ELETheme.Body, ELETheme.Text); x = 110; foreach (var o in Pointed.Skip(4)) { GUI.enabled = units.Count > 0; if (GUI.Button(new Rect(x, by + 54, 130, 24), o.Substring(11, 1).ToUpper() + o.Substring(12), arm == o ? ELETheme.Selected : ELETheme.Button)) arm = arm == o ? "" : o; x += 135; } GUI.enabled = true;
            if (GroundForce.Jobs.Count > 0) { var j = GroundForce.Jobs[GroundForce.Jobs.Count - 1]; ELETheme.Label(new Rect(10, by + 86, 560, 34), string.Join("\n", GroundForce.Jobs.Skip(Mathf.Max(0, GroundForce.Jobs.Count - 2)).Select(q => $"{(q.aim == Aim.FallBack ? "Fall back" : q.aim.ToString())}: {q.state}, {q.units.Count} units")), ELETheme.Small, ELETheme.Text); if (GUI.Button(new Rect(rect.width - 140, by + 88, 130, 24), "Cancel objectives", ELETheme.Button)) { foreach (var u in units) { u.job = null; u.Hold(); } GroundForce.Jobs.Clear(); } }
            GUI.DragWindow(new Rect(0, 0, rect.width - 30, 26));
        }
        void Map(Rect r)
        {
            GUI.Box(r, "", ELETheme.Skin.box); var units = GroundForce.Units.Where(u => !u.Gone).ToList(); if (follow || centre == default) centre = Spot.Of(FlightGlobals.ActiveVessel.CoM); Vector3 c = Spot.At(centre), up = FlightGlobals.getUpAxis(c), n = Soldier.North(up), e = Vector3.Cross(up, n); float k = Mathf.Min(r.width, r.height) * .5f / span; var ev = Event.current;
            Vector2 P(Vector3 w) { var d = w - c; return new Vector2(r.center.x + Vector3.Dot(d, e) * k, r.center.y - Vector3.Dot(d, n) * k); } Vector3 Back(Vector2 q) { var w = c + e * ((q.x - r.center.x) / k) + n * ((r.center.y - q.y) / k); return Surface(w); }
            if (ev.type == EventType.Repaint)
            {
                float step = span > 6000 ? 5000 : span > 2500 ? 2000 : span > 1200 ? 1000 : 500; for (float g = step; g < span * 1.6f; g += step) foreach (var s in new[] { 1, -1 }) { float gx = r.center.x + g * k * s, gy = r.center.y + g * k * s; if (gx > r.x && gx < r.xMax) ELETheme.Fill(new Rect(gx, r.y, 1, r.height), new Color(1, 1, 1, .05f)); if (gy > r.y && gy < r.yMax) ELETheme.Fill(new Rect(r.x, gy, r.width, 1), new Color(1, 1, 1, .05f)); } ELETheme.Fill(new Rect(r.center.x, r.y, 1, r.height), new Color(1, 1, 1, .08f)); ELETheme.Fill(new Rect(r.x, r.center.y, r.width, 1), new Color(1, 1, 1, .08f)); ELETheme.Label(new Rect(r.x + 6, r.yMax - 20, 200, 16), $"One square is {step / 1000:0.#} km, north is up", ELETheme.Small, ELETheme.Muted);
                var used = new List<Rect>(); void Dot(Vector3 w, Color col, float size, string name) { var q = P(w); if (!r.Contains(q)) return; ELETheme.Fill(new Rect(q.x - size * .5f - 1, q.y - size * .5f - 1, size + 2, size + 2), new Color(0, 0, 0, .7f)); ELETheme.Fill(new Rect(q.x - size * .5f, q.y - size * .5f, size, size), col); if (name != "") { var at = new Rect(q.x + size * .5f + 3, q.y - 8, 130, 16); for (int n = 0; n < 8 && used.Exists(o => o.Overlaps(at)); n++) at.y += 15; used.Add(at); ELETheme.Label(at, name, ELETheme.Small, col); } }
                foreach (var j in GroundForce.Jobs) Dot(Spot.At(j.at), C2UI.LinkWeak, 10, j.aim == Aim.FallBack ? "Fall back" : j.aim.ToString()); foreach (var f in GroundForce.Foes) if (f != null) Dot(f.CoM, new Color(1, .42f, .3f), 8, f.vesselName); foreach (var u in units) Dot(u.At, picked.Contains(u) ? Color.white : C2UI.LinkGood, u.squad != null ? 6 : 9, picked.Contains(u) || units.Count < 9 ? u.v.vesselName : "");
            }
            if (GUI.Button(new Rect(r.xMax - 78, r.y + 4, 22, 20), "+", ELETheme.Button)) span = Mathf.Max(300, span / 1.6f); if (GUI.Button(new Rect(r.xMax - 54, r.y + 4, 22, 20), "-", ELETheme.Button)) span = Mathf.Min(20000, span * 1.6f); if (GUI.Button(new Rect(r.xMax - 30, r.y + 4, 26, 20), "◎", follow ? ELETheme.Selected : ELETheme.Button)) follow = true;
            if (!r.Contains(ev.mousePosition)) return; if (ev.type == EventType.ScrollWheel) { span = Mathf.Clamp(span * (ev.delta.y > 0 ? 1.15f : .87f), 300, 20000); ev.Use(); } else if (ev.type == EventType.MouseDrag && ev.button == 1) { follow = false; centre = Spot.Of(c - e * (ev.delta.x / k) + n * (ev.delta.y / k)); ev.Use(); }
            else if (ev.type == EventType.MouseDown && ev.button == 0) { var q = ev.mousePosition; if (arm != "") { var f = GroundForce.Foes.Concat(units.Select(u => u.v)).Where(v => v != null).OrderBy(v => (P(v.CoM) - q).sqrMagnitude).FirstOrDefault(); if (f != null && (P(f.CoM) - q).magnitude > 12) f = null; At(arm, f != null && arm != "Move" ? (Vector3)f.CoM : Back(q), f); if (!ev.shift) arm = ""; } else { var u = units.OrderBy(v => (P(v.At) - q).sqrMagnitude).FirstOrDefault(); if (u != null && (P(u.At) - q).magnitude < 14) { if (!ev.control && !ev.shift) picked.Clear(); picked.Add(u); } } ev.Use(); }
        }
        static Vector3 Surface(Vector3 w) { var b = FlightGlobals.currentMainBody; b.GetLatLonAlt(w, out double la, out double lo, out _); return b.GetWorldSurfacePosition(la, lo, System.Math.Max(0, b.TerrainAltitude(la, lo))); }
    }
}
