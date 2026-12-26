// Shared source: compiled into ELEStealthDestroyer and ELEAmphib. KSP uses whichever loads first, so build both together and use nothing here that only one of them has.
// A whole ship as one part. Inside: watertight compartments, hull strength, ship's systems with a place and a state of their own, fire, damage control,
// and breaking up: the ship keeps the half with her middle, the lost half becomes a real wreck part. Part space: x right, y forward, minus z up.
using System; using System.Reflection; using System.Collections; using System.Collections.Generic; using System.Globalization; using System.Linq; using HarmonyLib; using UnityEngine;
using BDArmory.Avionics; using BDArmory.Control; using BDArmory.Radar; using BDArmory.Weapons; using BDArmory.Weapons.Missiles;
#if AMPHIB
namespace ELEAmphib {
#else
namespace ELEStealthDestroyer {
#endif
  [KSPAddon(KSPAddon.Startup.Instantly, true)] public class Hooks : MonoBehaviour { void Awake() => new Harmony(typeof(Hooks).Namespace).PatchAll(typeof(Hooks).Assembly); }
  [HarmonyPatch(typeof(DynamicDamage), nameof(DynamicDamage.Bullet))] static class Patch_OneHullShell { static void Postfix(Part p, Vector3 point, Vector3 dir, float caliber, float speed, float mass) { var h = ModuleELEOneHull.Of(p); if (h != null) h.Shell(point, dir, caliber / 1000f, .5f * Mathf.Max(.01f, mass) * speed * speed); } }
  [HarmonyPatch(typeof(DynamicDamage), nameof(DynamicDamage.Blast))] static class Patch_OneHullBlast { static void Postfix(Part p, Vector3 hitPoint, float power, float distance, int shielded) { var h = ModuleELEOneHull.Of(p); if (h != null) h.Blast(hitPoint, power / (1 + 3f * shielded), distance); } }

  public class ModuleELEOneHull : PartModule, IPartMassModifier {
    /// <summary>sections, bow to stern: name,y front,y back,tonnes,com x,com y,com z,model+model|...   systems: name,kind,index,section,x,y,z,half x,half y,half z|...</summary>
    [KSPField] public string sections = "", systems = "", wreckPart = "ELE.StlWreck", keel = "Mid"; [KSPField] public bool wreck; [KSPField] public int perSection = 2; [KSPField] public float tough = 14, pumpShare = .0012f;      // tough: square metres of holes that cost a compartment all its strength
    [KSPField(isPersistant = true)] public string state = ""; [KSPField(isPersistant = true)] public int first = 0, last = -1;
    [KSPField(guiActive = true, guiName = "Damage")] public string status = "None";
    class Section { public string name; public float y1, y0, mass; public Vector3 com; public string[] models; }
    class Hole { public Vector3 at; public float area; }
    class Room { public int section; public float y0, y1, half, low, high, volume, water, side, own, strength = 1, fire; public readonly List<Hole> holes = new(); public float Fill => volume > 0 ? water / volume : 0; }
    class Sys { public string name, kind; public int index, section; public Bounds box; public float health = 1; public bool off; }
    readonly List<Section> sec = new(); readonly List<Room> rooms = new(); readonly List<Sys> sys = new();
    static readonly Dictionary<Part, ModuleELEOneHull> known = new(); public static ModuleELEOneHull Of(Part p) => p != null && known.TryGetValue(p, out var h) ? h : null;
    const float Air = .92f; static readonly CultureInfo C = CultureInfo.InvariantCulture; static float F(string s) => float.TryParse(s, NumberStyles.Float, C, out float f) ? f : 0;
    string whole; bool hurt, breaking, ready; float total, next; ModuleELEShipHull hull; ModuleELEShipDrive drive; ModuleGenerator[] gens; ModuleRadar[] radars; ModuleWeapon[] guns; PartModule[] mags, docks, lifts; FieldInfo[] stock; readonly List<(PartModule m, FieldInfo f, int section)> own = new(); MissileFire wm; float thrust0, rudder0, power0;
    public float Flooded;      // 0 dry .. 1 full; read by ShipDamage for the fleet AI
    BDArmory.Damage.HitpointTracker hp;
    /// <summary>BDArmory's single pool of hitpoints must not end the ship: it follows the hull's strength and never runs out. She is lost by flooding and breaking.</summary>
    void Keep() { if (hp == null) return; float s = 0; int n = 0; foreach (var r in rooms) if (Mine(r.section)) { s += r.strength; n++; } hp.Hitpoints = hp.GetMaxHitpoints() * (.4f + .6f * (n > 0 ? s / n : 1)); }

    public float GetModuleMass(float d, ModifierStagingSituation s) { if (last < 0 || sec.Count == 0) return 0; float m = 0; for (int i = 0; i < sec.Count; i++) if (i < first || i > last) m += sec[i].mass; return -Mathf.Min(m, d * .98f); }
    public ModifierChangeWhen GetModuleMassChangeWhen() => ModifierChangeWhen.CONSTANTLY;

    // ---------------- setting up
    public override void OnStart(StartState st) {
      foreach (var q in sections.Split('|').Select(a => a.Split(',')).Where(a => a.Length > 7)) sec.Add(new Section { name = q[0].Trim(), y1 = F(q[1]), y0 = F(q[2]), mass = F(q[3]), com = new Vector3(F(q[4]), F(q[5]), F(q[6])), models = q[7].Trim().Split('+') });
      foreach (var q in systems.Split('|').Select(a => a.Split(',')).Where(a => a.Length > 9)) sys.Add(new Sys { name = q[0].Trim(), kind = q[1].Trim(), index = (int)F(q[2]), section = sec.FindIndex(k => k.name == q[3].Trim()), box = new Bounds(new Vector3(F(q[4]), F(q[5]), F(q[6])), 2 * new Vector3(F(q[7]), F(q[8]), F(q[9]))) });
      if (last < 0 && !wreck) { first = 0; last = sec.Count - 1; }
      hull = part.FindModuleImplementing<ModuleELEShipHull>(); if (hull == null || sec.Count == 0) return; whole = hull.frames; Rooms(); Load();
      if (!HighLogic.LoadedSceneIsFlight) return; known[part] = this; hp = part.FindModuleImplementing<BDArmory.Damage.HitpointTracker>();
      drive = part.FindModuleImplementing<ModuleELEShipDrive>(); if (drive != null) { thrust0 = drive.maxThrust; rudder0 = drive.rudderAngle; power0 = part.partInfo.partPrefab.FindModuleImplementing<ModuleELEShipDrive>().powerMW; }
      gens = part.FindModulesImplementing<ModuleGenerator>().ToArray(); radars = part.FindModulesImplementing<ModuleRadar>().ToArray(); guns = part.FindModulesImplementing<ModuleWeapon>().ToArray(); PartModule[] Named(string end) => part.Modules.Cast<PartModule>().Where(m => m.moduleName.EndsWith(end)).ToArray(); mags = Named("Magazine"); stock = mags.Select(m => m.GetType().GetField("rounds")).ToArray(); docks = Named("WellDock"); lifts = Named("DeckLift");
      // water taken in on purpose: takes room, is no damage
      foreach (var m in Named("TrimTank").Concat(Named("WellWater"))) { var t = m.GetType(); var f = t.GetField("water"); if (f == null) continue; float y = t.GetField("y") is FieldInfo a ? (float)a.GetValue(m) : t.GetField("y0") is FieldInfo b && t.GetField("y1") is FieldInfo c ? ((float)b.GetValue(m) + (float)c.GetValue(m)) / 2 : 0; own.Add((m, f, sec.FindIndex(k => y <= k.y1 && y >= k.y0))); } Own();
      wm = part.FindModuleImplementing<MissileFire>();
      ready = true; if (wreck || first > 0 || last < sec.Count - 1) Shape(); }
    void Own() { if (own.Count == 0) return; foreach (var r in rooms) r.own = 0; foreach (var (m, f, s) in own) { if (m == null || s < 0) continue; if (!Mine(s)) { f.SetValue(m, 0f); m.enabled = false; continue; } foreach (var r in rooms) if (r.section == s) r.own += (float)f.GetValue(m) / perSection; } }
    void OnDestroy() { if (part != null) known.Remove(part); }
    static float Area(List<(float y, Vector2[] p)> f, float y, out float half, out float low, out float high) {
      half = 0; low = 99; high = -99; int i = 1; while (i < f.Count - 1 && f[i].y < y) i++; var a = f[i - 1]; var b = f[i]; float t = Mathf.Clamp01((y - a.y) / Mathf.Max(.01f, b.y - a.y)), s = 0; Vector2 o = default;
      for (int k = 0; k < Mathf.Min(a.p.Length, b.p.Length); k++) { var q = Vector2.Lerp(a.p[k], b.p[k], t); half = Mathf.Max(half, q.x); low = Mathf.Min(low, q.y); high = Mathf.Max(high, q.y); if (k > 0) s += (q.x + o.x) * Mathf.Abs(q.y - o.y); o = q; } return s; }
    static List<(float y, Vector2[] p)> Parse(string s) => s.Split('|').Where(q => q.Contains(':')).Select(q => q.Split(':')).Select(q => (F(q[0]), q[1].Split(';').Select(k => k.Split(',')).Select(k => new Vector2(F(k[0]), F(k[1]))).ToArray())).OrderBy(q => q.Item1).ToList();
    void Rooms() {
      var f = Parse(whole); for (int s = 0; s < sec.Count; s++) for (int k = 0; k < perSection; k++) {
          float len = (sec[s].y1 - sec[s].y0) / perSection; var r = new Room { section = s, y1 = sec[s].y1 - k * len, y0 = sec[s].y1 - (k + 1) * len, low = 99, high = -99 };
          for (int i = 0; i < 8; i++) { r.volume += Area(f, r.y0 + (i + .5f) * len / 8, out float h, out float lo, out float hi) * len / 8; r.half = Mathf.Max(r.half, h); r.low = Mathf.Min(r.low, lo); r.high = Mathf.Max(r.high, hi); } rooms.Add(r); }
      total = rooms.Sum(r => r.volume); }
    bool Mine(int s) => s >= first && s <= last;
    /// <summary>Shows and floats only the sections this part still is.</summary>
    void Shape() {
      var model = part.transform.Find("model"); if (model != null) for (int i = 0; i < sec.Count; i++) foreach (Transform t in model) if (sec[i].models.Any(m => t.name.Contains("/" + m + "(") || t.name.EndsWith("/" + m) || t.name == m || t.name == m + "(Clone)")) t.gameObject.SetActive(Mine(i));
      if (last < first || last < 0) return; float top = sec[first].y1 + .01f, end = sec[last].y0 - .01f; var f = Parse(whole); var keep = f.Where(q => q.y > end + .05f && q.y < top - .05f).ToList();
      Vector2[] At(float y) { int i = 1; while (i < f.Count - 1 && f[i].y < y) i++; float t = Mathf.Clamp01((y - f[i - 1].y) / Mathf.Max(.01f, f[i].y - f[i - 1].y)); return f[i - 1].p.Select((q, k) => Vector2.Lerp(q, f[i].p[k], t)).ToArray(); }
      keep.Add((end, At(end))); keep.Add((top, At(top))); hull.frames = string.Join("|", keep.Select(q => q.y.ToString("0.###", C) + ":" + string.Join(";", q.p.Select(v => v.x.ToString("0.###", C) + "," + v.y.ToString("0.###", C)).ToArray())).ToArray()); hull.OnStart(StartState.Flying);
      float m = 0; var c = Vector3.zero; for (int i = first; i <= last; i++) { m += sec[i].mass; c += sec[i].com * sec[i].mass; } part.CoMOffset = c / Mathf.Max(1, m); if (part.rb != null) part.rb.centerOfMass = part.CoMOffset; }

    // ---------------- hits
    Room RoomAt(float y) { Room b = null; float d = 1e9f; foreach (var r in rooms) if (Mine(r.section)) { float k = Mathf.Max(0, Mathf.Max(r.y0 - y, y - r.y1)); if (k < d) { d = k; b = r; } } return b; }
    void Open(Vector3 at, float area) {
      var r = RoomAt(at.y); if (r == null) return; hurt = true; r.strength = Mathf.Max(0, r.strength - area / tough); if (-at.z > r.high + .3f) return;      // a hit on the deckhouse lets no water in
      at.x = Mathf.Clamp(at.x, -r.half, r.half); at.z = -Mathf.Clamp(-at.z, r.low, r.high); var same = r.holes.Find(q => (q.at - at).sqrMagnitude < 2.2f); if (same != null) same.area += area; else if (r.holes.Count < 8) r.holes.Add(new Hole { at = at, area = area }); else r.holes[0].area += area; }
    public void Shell(Vector3 point, Vector3 dir, float calibre, float energy) {
      if (!ready || breaking) return; Keep(); hurt = true; float a = ShipDamage.Shell(part, calibre, energy); if (a <= 0) return; var at = part.transform.InverseTransformPoint(point); var d = part.transform.InverseTransformDirection(dir.normalized); Open(at, a);
      float reach = calibre * 24, spread = calibre * 6;                                                                                            // goes in this far, splinters around its way
      foreach (var s in sys) { if (!Mine(s.section) || s.health <= 0) continue; float best = 1e9f; for (float k = 0; k <= reach; k += .5f) best = Mathf.Min(best, Mathf.Sqrt(s.box.SqrDistance(at + d * k))); if (best < spread) Hurt(s, Mathf.Clamp(calibre * 2.2f, .01f, .45f) * (1 - best / Mathf.Max(.01f, spread))); }
      if (calibre > .05f) Burn(at.y, calibre * .8f); }
    public void Blast(Vector3 point, float tnt, float distance) {
      if (!ready || breaking) return; Keep(); hurt = true; if (tnt <= .05f) return; var at = part.transform.InverseTransformPoint(point); float a = ShipDamage.Burst(part, tnt, distance); if (a > 2e-4f) Open(at, a);
      float reach = .95f * Mathf.Pow(tnt, 1 / 3f) - distance * .8f; if (reach < .3f) return;
      foreach (var s in sys) { if (!Mine(s.section) || s.health <= 0) continue; float d = Mathf.Sqrt(s.box.SqrDistance(at)); if (d < reach) Hurt(s, Mathf.Clamp01(.25f + reach * .16f) * (1 - d / reach)); } if (reach > 1) Burn(at.y, Mathf.Min(.6f, reach * .09f)); }
    void Burn(float y, float much) { var r = RoomAt(y); if (r != null && r.Fill < .6f) { r.fire = Mathf.Min(1, r.fire + much); hurt = true; } }
    void Hurt(Sys s, float much) {
      if (much < .005f) return; float was = s.health; s.health = Mathf.Max(0, s.health - much); hurt = true; if (was >= .3f && s.health < .3f) Say(s.name + " is out of action");
      if (s.kind == "magazine" && was > .2f && s.health <= .2f && s.index < mags.Length && (float)stock[s.index].GetValue(mags[s.index]) >= 1) StartCoroutine(CookOff(s)); }
    IEnumerator CookOff(Sys s) {
      yield return new WaitForSeconds(1.5f); if (part == null || !Mine(s.section) || s.health > .2f) yield break; float n = (float)stock[s.index].GetValue(mags[s.index]); stock[s.index].SetValue(mags[s.index], 0f); if (n < 1) yield break;
      Say(s.name + " has blown up"); FXMonger.Explode(part, part.transform.TransformPoint(s.box.center), 1); var at = s.box.center; Open(new Vector3(0, at.y, at.z), 2 + n * .7f); var r = RoomAt(at.y); if (r != null) { r.strength -= .1f * n; r.fire = 1; }
      foreach (var o in sys) if (o != s && Mine(o.section)) { float d = Mathf.Sqrt(o.box.SqrDistance(at)), reach = 4 + n; if (d < reach) Hurt(o, .9f * (1 - d / reach)); } }

    // ---------------- the sea, fire and the crew
    void Say(string s) { if (vessel != null && vessel.isActiveVessel) ScreenMessages.PostScreenMessage(s, 5, ScreenMessageStyle.UPPER_CENTER); }
    void FixedUpdate() {
      if (!ready || !hurt || breaking || vessel == null || vessel.packed || part.rb == null) return; float dt = Time.fixedDeltaTime; var body = vessel.mainBody; var t = part.transform; Vector3 up = vessel.upAxis;
      bool crew = !wreck && (vessel.isActiveVessel || part.protoModuleCrew.Count > 0);
      if (body.ocean && vessel.altitude < 500) {
        float rho = (float)body.oceanDensity, g = (float)FlightGlobals.getGeeForceAtPosition(t.position).magnitude, heel = Vector3.Dot(up, t.right), pumps = crew ? total * pumpShare : 0; int wet = 0; for (int i = 0; i < rooms.Count; i++) if (rooms[i].water > .1f) wet++;
        for (int i = 0; i < rooms.Count; i++) {
          var r = rooms[i]; if (!Mine(r.section)) continue; float cap = Mathf.Max(0, r.volume * rho * Air - r.own);
          for (int k = 0; k < r.holes.Count; k++) { var h = r.holes[k]; float d = (float)(body.Radius - ((Vector3d)t.TransformPoint(h.at) - body.position).magnitude); if (d <= 0 || r.water >= cap) continue; float into = .6f * h.area * Mathf.Sqrt(2 * g * d) * rho * dt * (1 - r.Fill * .8f); r.water += into; r.side += (h.at.x / Mathf.Max(1, r.half) - r.side) * Mathf.Min(1, into / Mathf.Max(5, r.water)); }
          if (r.water <= 0) continue; r.water = Mathf.Clamp(r.water - pumps / Mathf.Max(1, wet) * dt, 0, cap);
          if (r.strength < .6f && r.Fill > .5f) for (int j = i - 1; j <= i + 1; j += 2) if (j >= 0 && j < rooms.Count && Mine(rooms[j].section) && rooms[j].Fill < r.Fill) { float move = r.volume * .004f * (.6f - r.strength) / .6f * dt; r.water -= move; rooms[j].water += move; }      // weak bulkheads give way
          float side = Mathf.Clamp(r.side * (1 - r.Fill) * .45f - heel * 1.6f * (1 - r.Fill), -.7f, .7f) * r.half; part.rb.AddForceAtPosition(-up * (r.water * g), t.TransformPoint(new Vector3(side, (r.y0 + r.y1) / 2, -Mathf.Lerp(r.low, r.high, r.Fill * .5f + .08f))), ForceMode.Force); } }
      if (Time.time < next) return; next = Time.time + .5f; Second(crew, .5f); }
    void Second(bool crew, float dt) {
      Own(); bool any = false; Room weak = null; float work = crew ? .010f * dt : 0, hose = crew ? .02f * dt : 0;
      foreach (var r in rooms) {
        if (!Mine(r.section)) continue; if (r.Fill > .6f) r.fire = 0;
        if (r.fire > 0) { float k = Mathf.Min(hose, r.fire); r.fire = Mathf.Clamp01(r.fire - k + (r.fire > .25f ? .006f : -.01f) * dt); hose -= k; foreach (var s in sys) if (s.health > 0 && s.box.center.y < r.y1 && s.box.center.y > r.y0) Hurt(s, .02f * r.fire * dt + (r.fire > .5f ? .004f : 0)); }
        for (int i = r.holes.Count - 1; i >= 0; i--) { var h = r.holes[i]; if (work > 0 && h.area < 1.5f) { float k = Mathf.Min(work, h.area); h.area -= k; work -= k; } if (h.area <= 1e-4f) r.holes.RemoveAt(i); }
        any |= r.holes.Count > 0 || r.water > .1f || r.fire > 0 || r.strength < .999f; if (r.strength < .12f + .35f * r.Fill && (weak == null || r.strength < weak.strength)) weak = r; }
      Sys fix = null; foreach (var s in sys) { if (!Mine(s.section)) continue; any |= s.health < .999f; if (crew && s.health < .6f && RoomAt(s.box.center.y) is Room q && q.fire <= 0 && q.Fill < .3f && (fix == null || s.health > fix.health)) fix = s; }
      if (fix != null) fix.health += .006f * dt;                                                                                                   // the crew patches one thing at a time, to 60 percent
      Keep(); Effects(); hurt = any; Tell(); if (weak != null && last > first && !wreck || weak != null && last > first && weak.Fill > .5f) StartCoroutine(Break(weak)); }
    float Health(string kind, int index = -1) { float h = 0; int n = 0; foreach (var s in sys) if (s.kind == kind && (index < 0 || s.index == index)) { h += Mine(s.section) ? s.health : 0; n++; } return n == 0 ? 1 : h / n; }
    void Effects() {
      if (wreck) return;
      if (drive != null) { float e = Health("engine"); drive.maxThrust = thrust0 * e; if (drive.powerMW > power0 * e) drive.powerMW = Mathf.Max(.01f, power0 * e); float r = Health("steering"); drive.rudderAngle = r < .15f ? 0 : rudder0 * r; }
      bool power = Health("power") >= .3f; foreach (var g in gens) if (g != null) g.enabled = power;
      for (int i = 0; i < radars.Length; i++) if (radars[i] != null && radars[i].radarEnabled && Health("radar", i) < .3f) radars[i].DisableRadar();
      for (int i = 0; i < guns.Length; i++) if (guns[i] != null) { bool ok = Health("gun", guns[i].turretID) >= .3f; if (!ok && guns[i].enabled) guns[i].DisableWeapon(); if (guns[i].enabled != ok) guns[i].enabled = guns[i].isEnabled = ok; }
      for (int i = 0; i < mags.Length; i++) if (mags[i] != null) mags[i].enabled = Health("magazine", i) >= .3f;
      for (int i = 0; i < docks.Length; i++) if (docks[i] != null) docks[i].enabled = Health("dock", i) >= .3f; for (int i = 0; i < lifts.Length; i++) if (lifts[i] != null) lifts[i].enabled = Health("lift", i) >= .3f;
      if (wm != null && wm.guardMode && Health("control") < .25f) { wm.ToggleGuardMode(); Say("Operations room is out: guard mode off"); } }
    void Tell() { float w = 0, v = 0; foreach (var r in rooms) if (Mine(r.section)) { w += r.water; v += r.volume; } Flooded = v > 0 ? w / v : 0; float f = Flooded, fire = 0; int o = 0; foreach (var r in rooms) if (Mine(r.section)) fire = Mathf.Max(fire, r.fire); foreach (var s in sys) if (!Mine(s.section) || s.health < .3f) o++; status = !hurt ? "None" : $"{f * 100:0} % flooded" + (fire > 0 ? ", on fire" : "") + (o > 0 ? $", {o} systems out" : ""); }

    // ---------------- breaking up
    IEnumerator Break(Room r) {
      breaking = true; int mid = Mathf.Max(0, sec.FindIndex(s => s.name == keel)); bool foreSide = (r.y0 + r.y1) / 2 > (sec[r.section].y0 + sec[r.section].y1) / 2; int j = foreSide ? r.section - 1 : r.section; j = Mathf.Clamp(j, first, last - 1);      // joint j is between section j and j+1
      int a = first, b = j, c = j + 1, d = last; if (mid <= j) { a = j + 1; b = last; c = first; d = j; }                                          // a..b is lost, c..d stays
      Say(wreck ? "The wreck breaks up" : "Her back is broken!"); var info = PartLoader.getPartInfoByName(wreckPart); Part p = null;
      if (info != null) {
        p = ModuleMissileRearm.CreatePart(ModuleMissileRearm.PartSnapshot(info.partPrefab), part.transform.position, part.transform.rotation, part); float end = Time.time + 6;
        while (p != null && Time.time < end && !(p.started && p.vessel != null && p.vessel != vessel && p.rb != null)) { if (p.rb != null) p.rb.isKinematic = true; if (part == null) yield break; p.transform.SetPositionAndRotation(part.transform.position, part.transform.rotation); yield return new WaitForFixedUpdate(); } }
      if (part == null || part.rb == null) yield break; vessel.IgnoreGForces(20);
      if (p != null && p.rb != null && p.vessel != vessel) {
        var h = p.FindModuleImplementing<ModuleELEOneHull>(); p.vessel.vesselName = vessel.vesselName + " wreck"; p.vessel.vesselType = VesselType.Debris; p.vessel.IgnoreGForces(20); p.vessel.SetRotation(part.transform.rotation); p.vessel.SetPosition(part.transform.position, true);
        if (h != null) h.Become(this, a, b); foreach (var k in p.GetComponentsInChildren<Collider>(true)) { k.enabled = true; foreach (var q in part.GetComponentsInChildren<Collider>(true)) Physics.IgnoreCollision(k, q, true); }
        p.rb.isKinematic = false; p.rb.velocity = part.rb.velocity; p.rb.angularVelocity = part.rb.angularVelocity; }
      else Debug.LogWarning("[ELE OneHull]: no wreck part, the lost half simply sinks from sight");
      FXMonger.Explode(part, part.transform.TransformPoint(new Vector3(0, sec[j].y0, 0)), .8f); first = c; last = d; Shape(); Own();
      foreach (var k in part.children.ToArray()) { float y = part.transform.InverseTransformPoint(k.transform.position).y; if (y > sec[first].y1 || y < sec[last].y0) k.decouple(); }      // missiles, boats and cargo of the lost half come loose
      foreach (var q in rooms) if (Mine(q.section) && Mathf.Abs((q.y0 + q.y1) / 2 - sec[j].y0) < 12) { q.strength = Mathf.Max(q.strength, .5f); q.holes.Add(new Hole { at = new Vector3(0, sec[j].y0, -(q.low + 1)), area = .8f }); }
      Effects(); Tell(); hurt = true; breaking = false; }
    /// <summary>The new wreck takes over its sections with all water, holes and damage.</summary>
    void Become(ModuleELEOneHull from, int a, int b) {
      first = a; last = b; for (int i = 0; i < rooms.Count && i < from.rooms.Count; i++) { var r = rooms[i]; var q = from.rooms[i]; if (!Mine(r.section)) continue; r.water = q.water; r.side = q.side; r.strength = Mathf.Max(.4f, q.strength); r.fire = q.fire; r.holes.Clear(); r.holes.AddRange(q.holes.Select(k => new Hole { at = k.at, area = k.area })); q.water = 0; q.fire = 0; q.holes.Clear(); }
      float y = a == 0 ? sec[b].y0 : sec[a].y1; var e = RoomAt(y); if (e != null) e.holes.Add(new Hole { at = new Vector3(0, y, -(e.low + 1)), area = 3 }); Shape(); hurt = true; }

    // ---------------- save, load, damage board
    public override void OnSave(ConfigNode node) { if (rooms.Count > 0) { state = hurt ? string.Join("|", rooms.Select(r => string.Format(C, "{0:0.0},{1:0.00},{2:0.000},{3:0.00}", r.water, r.side, r.strength, r.fire) + string.Concat(r.holes.Select(h => string.Format(C, ",{0:0.0},{1:0.0},{2:0.0},{3:0.000}", h.at.x, h.at.y, h.at.z, h.area)).ToArray())).ToArray()) + "#" + string.Join(",", sys.Select(s => s.health.ToString("0.00", C)).ToArray()) : ""; node.SetValue("state", state, true); } }
    void Load() {
      if (string.IsNullOrEmpty(state) || !state.Contains("#")) return; var a = state.Split('#'); var r = a[0].Split('|'); for (int i = 0; i < r.Length && i < rooms.Count; i++) { var v = r[i].Split(',').Select(F).ToArray(); if (v.Length < 4) continue; rooms[i].water = v[0]; rooms[i].side = v[1]; rooms[i].strength = v[2]; rooms[i].fire = v[3]; for (int k = 4; k + 3 < v.Length; k += 4) rooms[i].holes.Add(new Hole { at = new Vector3(v[k], v[k + 1], v[k + 2]), area = v[k + 3] }); }
      var h = a[1].Split(','); for (int i = 0; i < h.Length && i < sys.Count; i++) sys[i].health = F(h[i]); hurt = true; }
    bool board; Rect win = new(60, 120, 460, 10); static Texture2D dot;
    [KSPEvent(guiActive = true, guiName = "Damage board")] public void Board() => board = !board;
    [KSPAction("Damage board")] public void BoardAction(KSPActionParam p) => Board();
    void OnGUI() { if (!board || !ready || vessel == null || !vessel.isActiveVessel) return; GUI.skin = HighLogic.Skin; win = GUILayout.Window(GetInstanceID(), win, Draw, "Damage board"); }
    void Bar(Rect r, float v, Color c) { if (dot == null) { dot = new Texture2D(1, 1); dot.SetPixel(0, 0, Color.white); dot.Apply(); } var o = GUI.color; GUI.color = new Color(.12f, .14f, .16f, 1); GUI.DrawTexture(r, dot); GUI.color = c; GUI.DrawTexture(new Rect(r.x, r.yMax - r.height * Mathf.Clamp01(v), r.width, r.height * Mathf.Clamp01(v)), dot); GUI.color = o; }
    void Draw(int id) {
      GUILayout.Label("Compartments, stern to bow: blue is water, the line on top is hull strength, orange is fire"); var a = GUILayoutUtility.GetRect(440, 70); float w = a.width / rooms.Count;
      for (int i = 0; i < rooms.Count; i++) { var r = rooms[rooms.Count - 1 - i]; var b = new Rect(a.x + i * w + 1, a.y + 8, w - 2, 60); if (!Mine(r.section)) continue; Bar(b, r.Fill, new Color(.25f, .5f, .85f)); Bar(new Rect(b.x, a.y, b.width * Mathf.Clamp01(r.strength), 6), 1, r.strength > .5f ? new Color(.45f, .75f, .45f) : new Color(.85f, .3f, .2f)); if (r.fire > 0) Bar(new Rect(b.center.x - 3, b.y, 6, b.height), r.fire, new Color(1, .55f, .1f)); }
      foreach (var s in sys) { GUILayout.BeginHorizontal(); GUILayout.Label(s.name, GUILayout.Width(220)); GUILayout.Label(!Mine(s.section) ? "lost" : s.health < .3f ? $"out ({s.health * 100:0} %)" : $"{s.health * 100:0} %"); GUILayout.EndHorizontal(); }
      GUI.DragWindow(); }
  }
}
