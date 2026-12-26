// The assault ship's own modules: flooding well dock, deck lifts, landing craft with bow ramp. Part space everywhere: x right, y forward, minus z up.
using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine; using BDArmory.Avionics;
namespace ELEAmphib {
  static class Sea {
    public static float Depth(Vessel v, Vector3 w) { var b = v.mainBody; return b.ocean ? (float)(b.Radius - ((Vector3d)w - b.position).magnitude) : -99f; }
    public static void Weigh(PartModule m, float tonnes, float y) { var v = m.vessel; if (!HighLogic.LoadedSceneIsFlight || v == null || v.packed || m.part.rb == null) return; var w = m.part.transform.TransformPoint(new Vector3(0, y, m.part.CoMOffset.z)); m.part.rb.AddForceAtPosition((Vector3)FlightGlobals.getGeeForceAtPosition(w) * tonnes, w, ForceMode.Force); }
    public static void Say(string s) => ScreenMessages.PostScreenMessage(s, 5, ScreenMessageStyle.UPPER_CENTER); }

  /// <summary>Ballast tank at one place in the ship. Its water weighs down there; the hull keeps her afloat.</summary>
  public class ModuleELETrimTank : PartModule {
    [KSPField] public float room = 1500, y; [KSPField(isPersistant = true)] public float water;
    void FixedUpdate() { if (water > .1f) Sea.Weigh(this, water, y); } }

  /// <summary>Water standing in the well. The hull counts the well as closed volume, so this gives the weight of the sea that came in.</summary>
  public class ModuleELEWellWater : PartModule {
    [KSPField] public float width = 12, y0 = -12, y1 = 12, floor = .6f, rate = 240;
    [KSPField(isPersistant = true)] public float water; [KSPField(isPersistant = true)] public float level, at;       // tonnes; metres over the floor; middle of the water
    void FixedUpdate() { if (water > .1f) Sea.Weigh(this, water, at); }
    /// <summary>open: the sea comes and goes over the sill; shut: what is inside stays, and pumps take it out.</summary>
    public void Step(bool open, float sill, float pumps, float dt) {
      var t = part.transform; float a = Mathf.Clamp(Sea.Depth(vessel, t.TransformPoint(new Vector3(0, y0, -floor))), 0, 7), b = Mathf.Clamp(Sea.Depth(vessel, t.TransformPoint(new Vector3(0, y1, -floor))), 0, 7), area = width * (y1 - y0);
      float want = !open ? Mathf.Max(0, water - pumps * dt) : sill > 0 ? (a + b) * .5f * area * (float)vessel.mainBody.oceanDensity : 0;
      water = Mathf.MoveTowards(water, want, rate * dt); level = water / Mathf.Max(1, area); at = (y0 + y1) / 2 + (a + b > .05f ? (y1 - y0) / 6 * (b - a) / (a + b) : 0); } }

  /// <summary>Dock control, on the stern section. Floods the ballast tanks until the well has the asked depth of water, keeps her level, opens and shuts the stern gate.</summary>
  public class ModuleELEWellDock : PartModule {
    [KSPField(isPersistant = true, guiActive = true, guiName = "Well dock"), UI_Toggle(disabledText = "Dry", enabledText = "Flooded", scene = UI_Scene.Flight)] public bool flood;
    [KSPField(isPersistant = true, guiActive = true, guiName = "Water over the sill", guiUnits = " m"), UI_FloatRange(minValue = 1, maxValue = 2.6f, stepIncrement = .1f, scene = UI_Scene.Flight)] public float depth = 2;
    [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Stern gate"), UI_Toggle(disabledText = "Shut", enabledText = "Open", scene = UI_Scene.All)] public bool gateOpen;
    [KSPField(guiActive = true, guiName = "Dock")] public string status = "";
    [KSPField(isPersistant = true)] public float angle;
    [KSPField] public float pumps = 100, maxSpeed = 3, gateAngle = 100, gateSpeed = 12, floor = .6f, sillY = -12;
    Transform gate, rudder, second; Quaternion rest; List<ModuleELETrimTank> tanks; List<ModuleELEWellWater> well; float[] arm; float next;
    public override void OnStart(StartState s) {
      gate = part.FindModelTransform("gate"); rudder = part.FindModelTransform("rudder"); second = part.FindModelTransform("rudderL"); if (gate) { rest = gate.localRotation; Pose(); }
      if (!HighLogic.LoadedSceneIsFlight) return; Find(vessel); GameEvents.onVesselWasModified.Add(Find); }
    void OnDestroy() => GameEvents.onVesselWasModified.Remove(Find);
    void Find(Vessel v) {
      if (v == null || v != vessel) return; tanks = v.FindPartModulesImplementing<ModuleELETrimTank>(); well = v.FindPartModulesImplementing<ModuleELEWellWater>();
      arm = tanks.Select(t => part.transform.InverseTransformPoint(t.part.transform.TransformPoint(new Vector3(0, t.y, 0))).y).ToArray(); float m = arm.Length > 0 ? arm.Average() : 0; for (int i = 0; i < arm.Length; i++) arm[i] = (arm[i] - m) / 65f; }
    void Pose() => gate.localRotation = rest * Quaternion.AngleAxis(angle, Vector3.right);
    [KSPAction("Flood or drain the well", KSPActionGroup.Custom06)] public void FloodAction(KSPActionParam p) => flood = !flood;
    [KSPAction("Stern gate", KSPActionGroup.Custom07)] public void GateAction(KSPActionParam p) => gateOpen = !gateOpen;
    void Update() { if (second && rudder) second.localRotation = rudder.localRotation; }
    void FixedUpdate() {
      if (gate == null) return; float dt = Time.fixedDeltaTime;
      bool fly = HighLogic.LoadedSceneIsFlight; if (fly && (vessel == null || vessel.packed || tanks == null)) return;
      float goal = gateOpen ? gateAngle : 0; if (Mathf.Abs(goal - angle) > .01f) { angle = Mathf.MoveTowards(angle, goal, gateSpeed * dt); Pose(); }
      if (!fly || Time.time < next) return; float step = .1f; next = Time.time + step;
      if ((flood || gateOpen) && vessel.srfSpeed > maxSpeed * (gateOpen && !flood ? 2 : 1)) { if (flood) Sea.Say("Under way: the well is being drained"); flood = false; }
      var me = part.transform; float stern = Sea.Depth(vessel, me.TransformPoint(new Vector3(0, sillY, -floor))), bow = Sea.Depth(vessel, me.TransformPoint(new Vector3(0, sillY + 130, -floor))), tip = stern - bow;
      float held = 0, wet = 0; for (int i = 0; i < tanks.Count; i++) if (tanks[i] != null) held += tanks[i].water;
      if (flood) gateOpen = true;
      float flow = !vessel.Splashed ? 0 : flood ? Mathf.Clamp((depth - stern) * 300, -pumps, pumps) : held > 0 ? -pumps : 0;
      for (int i = 0; i < tanks.Count; i++) {
        var t = tanks[i]; if (t == null || !t.enabled) continue; float share = flow >= 0 ? 1f / tanks.Count : t.water / Mathf.Max(1, held), trim = held > 50 ? Mathf.Clamp(40 * tip * arm[i], -30, 30) : 0;
        t.water = Mathf.Clamp(t.water + (flow * share + trim) * step, 0, t.room); }
      for (int i = 0; i < well.Count; i++) if (well[i] != null && well[i].enabled) { well[i].Step(angle > 5, stern, 40, step); wet += well[i].water; }
      if (!flood && gateOpen && held > 1 && held < 60 && stern < 0) gateOpen = false;                                                       // drained: shut by herself
      status = flood ? (Mathf.Abs(depth - stern) < .15f ? "Flooded, ready for boats" : $"Flooding, {Mathf.Max(0, stern):F1} m over the sill") : held > 1 ? $"Draining, {held:F0} t left" : "Dry"; } }

  /// <summary>Tie-down for one deck of a ship that is a single part: its middle need not be the middle of the part.</summary>
  public class ModuleELEDeckMooring : ModuleELETiedown {
    [KSPField] public float middle; [KSPField] public string label = ""; [KSPField] public bool master = true;
    public override void OnStart(StartState s) { base.OnStart(s); if (label != "") { Fields[nameof(status)].guiName = label; Fields[nameof(auto)].guiName = label + ": auto tie-down"; } Events[nameof(Drop)].active = false; if (!master) Events[nameof(Latch)].active = Events[nameof(Release)].active = false; }
    public override bool Over(Vector3 w, float slack = 0) => base.Over(w - part.transform.up * middle, slack); }

  /// <summary>Keeps landing craft still in the well. Ignores vehicles, so one standing on a landing craft is chained to that craft.</summary>
  public class ModuleELEWellMooring : ModuleELEDeckMooring {
    public override bool Over(Vector3 w, float slack = 0) { if (!base.Over(w, slack)) return false; foreach (var c in ModuleELELandingCraft.All) if (c != null && (c.part.transform.position - w).sqrMagnitude < .25f) return true; return false; } }

  /// <summary>Deck lift between vehicle deck and flight deck. Carries whatever stands on it and lets go of chains first.</summary>
  public class ModuleELEAmphibLift : PartModule {
    [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Lift"), UI_Toggle(disabledText = "Up", enabledText = "Down", scene = UI_Scene.All)] public bool down;
    [KSPField(isPersistant = true)] public float drop;
    [KSPField] public float travel = 6, speed = .7f, halfX = 4.6f, halfY = 5.5f; [KSPField] public Vector3 center; [KSPField] public string deckName = "platform", label = "";
    Transform deck; Vector3 rest; float v; bool was; readonly List<Vessel> riders = new();
    public override void OnStart(StartState s) { deck = part.FindModelTransform(deckName); if (label != "") { Fields[nameof(down)].guiName = label; Events[nameof(Move)].guiName = "Move " + label.ToLower(); Actions[nameof(MoveAction)].guiName = "Move " + label.ToLower(); } if (deck) { rest = deck.localPosition; Pose(); } was = down; }
    void Pose() => deck.localPosition = rest + Vector3.forward * drop;                                                                   // part z points down
    [KSPEvent(guiActive = true, guiActiveEditor = true, guiName = "Move lift", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 25)] public void Move() => down = !down;
    [KSPAction("Move lift")] public void MoveAction(KSPActionParam p) => Move();
    bool On(Vector3 w) { var p = part.transform.InverseTransformPoint(w) - center; float up = -(p.z - drop); return Mathf.Abs(p.x) < halfX && Mathf.Abs(p.y) < halfY && up > -.3f && up < 7; }
    void FixedUpdate() {
      if (deck == null) return; bool fly = HighLogic.LoadedSceneIsFlight; if (fly && (vessel == null || vessel.packed)) return; float dt = Time.fixedDeltaTime, goal = down ? travel : 0;
      if (Mathf.Abs(goal - drop) < 1e-4f) { v = 0; was = down; return; }
      if (fly && was != down) { was = down; Free(); }
      float left = goal - drop, top = Mathf.Min(speed, Mathf.Sqrt(.6f * Mathf.Abs(left)) + .03f); v = Mathf.MoveTowards(v, Mathf.Sign(left) * top, .5f * dt); drop = Mathf.Abs(v * dt) >= Mathf.Abs(left) ? goal : drop + v * dt; Pose();
      if (!fly || part.rb == null) return; if (Time.frameCount % 10 == 0 || riders.Count == 0) Riders();
      var up = -part.transform.forward;
      foreach (var r in riders) if (r != null && !r.packed) foreach (var p in r.parts) if (p.rb != null) { float gap = Vector3.Dot(p.rb.velocity - part.rb.GetPointVelocity(p.rb.worldCenterOfMass), up) + v; p.rb.velocity -= up * (gap * .5f); } }
    void Riders() { riders.Clear(); foreach (var w in FlightGlobals.VesselsLoaded) if (w != vessel && w.rootPart != null && On(w.rootPart.transform.position)) riders.Add(w); }
    void Free() { foreach (var t in ModuleELETiedown.On(vessel).ToArray()) foreach (var l in t.loads.ToArray()) { var r = vessel[l.root]; if (r != null && On(r.transform.position)) t.Free(l); } Riders(); } }

  /// <summary>Landing craft: bow ramp that comes to rest on whatever is below it, and leaving the ship she is carried in.</summary>
  public class ModuleELELandingCraft : PartModule {
    public static readonly List<ModuleELELandingCraft> All = new();
    [KSPField] public float maxAngle = 118, speed = 14; [KSPField(isPersistant = true)] public float angle;
    [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Bow ramp"), UI_Toggle(disabledText = "Up", enabledText = "Down", scene = UI_Scene.All)] public bool down;
    [KSPField(guiActive = true, guiName = "Landing craft")] public string status = "";
    Transform ramp, toe; Quaternion rest; ModuleELEShipDrive drive; bool? free; readonly RaycastHit[] hit = new RaycastHit[12]; int mask;
    bool Free_ => part.parent == null;
    public override void OnStart(StartState s) {
      ramp = part.FindModelTransform("bowramp"); toe = part.FindModelTransform("rampToe"); if (ramp) { rest = ramp.localRotation; Pose(); } mask = LayerUtil.DefaultEquivalent | (1 << 15);
      if (HighLogic.LoadedSceneIsFlight) { All.Add(this); drive = part.FindModuleImplementing<ModuleELEShipDrive>(); } }
    void OnDestroy() => All.Remove(this);
    void Pose() => ramp.localRotation = rest * Quaternion.AngleAxis(angle, Vector3.right);
    [KSPEvent(guiActive = true, guiActiveEditor = true, guiName = "Move bow ramp", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 30)] public void Move() => down = !down;
    [KSPAction("Move bow ramp", KSPActionGroup.Custom01)] public void MoveAction(KSPActionParam p) => Move();
    /// <summary>From the edge of the ramp down to ground, quay or deck; own parts do not count.</summary>
    float Room() {
      if (toe == null) return 99; var up = (Vector3)vessel.upAxis; float best = 99;
      for (int s = -1; s <= 1; s += 2) { int n = Physics.RaycastNonAlloc(toe.position + part.transform.right * (s * 2.2f) + up * 1.5f, -up, hit, 8, mask, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) if (hit[i].distance < best + 1.5f && hit[i].collider.GetComponentInParent<Part>() is var p && (p == null || p != part && p.vessel != null)) best = Mathf.Min(best, hit[i].distance - 1.5f); }
      return best; }
    void FixedUpdate() {
      bool fly = HighLogic.LoadedSceneIsFlight; if (ramp == null || fly && (vessel == null || vessel.packed)) return;
      if (fly) { bool f = Free_; if (free != f) { free = f; foreach (var r in part.Resources) if (r.info.density > 0) r.flowState = f; if (drive != null) drive.enabled = f; Events[nameof(CastOff)].active = !f; status = f ? "Afloat" : "Moored in the ship"; } }
      float goal = down ? maxAngle : 0, step = speed * Time.fixedDeltaTime; if (!down && angle <= 0) return;
      if (fly && down && angle > 45) { float c = Room(); if (c < .02f) goal = Mathf.Max(45, angle - (c < -.03f ? step * .5f : 0)); else if (c < .6f) step *= Mathf.Clamp(c / .6f, .1f, 1); }
      if (fly && down && vessel.srfSpeed > 6 && Free_) { down = false; Sea.Say("Bow ramp closing: too fast"); }
      if (Mathf.Abs(goal - angle) > .001f) { angle = Mathf.MoveTowards(angle, goal, step); Pose(); } }
    [KSPEvent(guiActive = true, guiName = "Cast off", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 30)] public void CastOff() {
      if (Free_ || vessel.packed) return; var ship = vessel; if (Sea.Depth(ship, part.transform.position) < -.6f) { Sea.Say("Flood the well first"); return; }
      foreach (var t in ModuleELETiedown.On(ship).ToArray()) foreach (var l in t.loads.ToArray()) if (l.root == part.flightID) { t.Free(l); Sea.Say("Landing craft cast off"); return; }
      ship.IgnoreGForces(20); var speed = part.parent.Rigidbody.velocity; part.Undock(new DockedVesselInfo { name = "ELE Landing Craft", vesselType = VesselType.Ship, rootPartUId = part.flightID });
      part.vessel.vesselName = "ELE Landing Craft"; part.vessel.IgnoreGForces(20); if (part.rb != null) part.rb.velocity = speed; Sea.Say("Landing craft cast off"); }
    [KSPAction("Cast off")] public void CastOffAction(KSPActionParam p) => CastOff(); }

  /// <summary>A second copy of a model, with its own transform names, on one part: borrows textures from the first copy and keeps each gun's smoke at its own muzzle.</summary>
  public class ModuleELETwin : PartModule {
    [KSPField] public string from = "", to = "";
    Transform Find(string n) { var m = part.transform.Find("model"); if (m != null) foreach (Transform t in m) if (t.name == n || t.name == n + "(Clone)") return t; return null; }
    public override void OnLoad(ConfigNode node) {
      if (HighLogic.LoadedScene != GameScenes.LOADING && part.partInfo != null && part.partInfo.partPrefab != null && part.partInfo.partPrefab != part) return;
      var a = Find(from); var b = Find(to); if (a == null || b == null) { Debug.LogWarning($"[ELE Twin]: no model {(a == null ? from : to)}"); return; }
      var p = a.GetComponentsInChildren<Renderer>(true); var q = b.GetComponentsInChildren<Renderer>(true); for (int i = 0; i < p.Length && i < q.Length; i++) q[i].sharedMaterials = p[i].sharedMaterials;
      var e = a.GetComponentsInChildren<KSPParticleEmitter>(true); var f = b.GetComponentsInChildren<KSPParticleEmitter>(true); for (int i = 0; i < e.Length && i < f.Length; i++) f[i].material = e[i].material; }
    public override void OnStartFinished(StartState s) {
      if (!HighLogic.LoadedSceneIsFlight) return; var g = typeof(BDArmory.Weapons.ModuleWeapon).GetField("gaplessEmitters", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic); if (g == null) return; var root = part.transform.Find("model");
      foreach (var w in part.FindModulesImplementing<BDArmory.Weapons.ModuleWeapon>()) { if (w.fireTransforms == null || w.fireTransforms.Length == 0 || !(g.GetValue(w) is IList l)) continue; var top = w.fireTransforms[0]; while (top.parent != null && top.parent != root) top = top.parent; for (int i = l.Count - 1; i >= 0; i--) if (l[i] is Component c && !c.transform.IsChildOf(top)) l.RemoveAt(i); } } }
}
