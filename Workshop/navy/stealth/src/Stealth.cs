// The stealth destroyer's own modules: quiet running, and the boat bay in her stern.
using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine; using BDArmory.Radar; using BDArmory.Weapons.Missiles; using BDArmory.Avionics;
namespace ELEStealthDestroyer {
  /// <summary>Quiet running: every radar and active sonar off, all lamps out, shaft power held down. Keeps it that way until it is switched off, also when the weapon manager asks for radar.</summary>
  public class ModuleELEQuiet : PartModule {
    [KSPField(isPersistant = true, guiActive = true, guiName = "Quiet running"), UI_Toggle(disabledText = "Off", enabledText = "On", scene = UI_Scene.Flight)] public bool quiet;
    [KSPField] public float quietPower = 8f;                       // MW a shaft while quiet
    [KSPField(guiActive = true, guiName = "Emissions")] public string status = "";
    [KSPField(isPersistant = true)] public string wasOn = ""; [KSPField(isPersistant = true)] public float wasPower = -1; [KSPField(isPersistant = true)] public bool lampsWere = true;
    List<ModuleRadar> radars; List<ModuleELEHoldLights> lamps; ModuleELEShipDrive drive; bool now; float next;
    public override void OnStart(StartState s) { if (!HighLogic.LoadedSceneIsFlight) return; Find(vessel); GameEvents.onVesselWasModified.Add(Find); now = quiet; }
    void OnDestroy() => GameEvents.onVesselWasModified.Remove(Find);
    void Find(Vessel v) { if (v == null || v != vessel) return; radars = v.FindPartModulesImplementing<ModuleRadar>(); lamps = v.FindPartModulesImplementing<ModuleELEHoldLights>(); drive = v.FindPartModuleImplementing<ModuleELEShipDrive>(); }
    static bool Listens(ModuleRadar r) => r.sonarMode == ModuleRadar.SonarModes.passive;   // passive sonar gives nothing away
    [KSPAction("Quiet running", KSPActionGroup.Custom05)] public void QuietAction(KSPActionParam p) => quiet = !quiet;
    void Update() {
      if (!HighLogic.LoadedSceneIsFlight || radars == null || vessel == null || vessel.packed || Time.time < next) return; next = Time.time + .5f;
      if (quiet && !now) {
        now = true; wasOn = string.Join(",", radars.Where(r => r != null && r.radarEnabled && !Listens(r)).Select(r => r.part.flightID.ToString()).ToArray()); lampsWere = lamps.Any(l => l != null && l.on);
        if (drive != null) { wasPower = drive.powerMW; drive.powerMW = Mathf.Min(drive.powerMW, quietPower); }
        vessel.ActionGroups.SetGroup(KSPActionGroup.Light, false); foreach (var l in lamps) if (l != null) l.on = false;
        ScreenMessages.PostScreenMessage("Quiet running: radars and lights off", 4, ScreenMessageStyle.UPPER_CENTER); }
      else if (!quiet && now) {
        now = false; var ids = wasOn.Split(','); foreach (var r in radars) if (r != null && ids.Contains(r.part.flightID.ToString()) && !r.radarEnabled) r.EnableRadar(); wasOn = "";
        if (drive != null && wasPower > 0) drive.powerMW = wasPower; wasPower = -1; foreach (var l in lamps) if (l != null) l.on = lampsWere;
        ScreenMessages.PostScreenMessage("Quiet running ended", 4, ScreenMessageStyle.UPPER_CENTER); }
      int on = 0; for (int i = 0; i < radars.Count; i++) { var r = radars[i]; if (r == null || !r.radarEnabled || Listens(r)) continue; if (quiet) r.DisableRadar(); else on++; }
      status = quiet ? "Silent" : on == 0 ? "Radars off" : on == 1 ? "1 radar sending" : on + " radars sending"; }
  }
  /// <summary>Stern bay. Opens the gate, lets the boat run down the slip and clear of the ship; later winches it back in from close astern. Part y forward, minus z up.</summary>
  public class ModuleELEBoatBay : PartModule {
    [KSPField] public Vector3 cradle = Vector3.zero;               // where the boat's origin rests, in part space
    [KSPField] public float slope = 5f, gateY = -6f, clear = 6f, reach = 25f, speed = 2.2f; [KSPField] public string animationName = "SternGate";
    [KSPField(guiActive = true, guiName = "Boat")] public string status = "";
    [KSPField(isPersistant = true)] public bool aboard = true; [KSPField] public string boatPart = "ELE.StlBoat", boatModel = "StlBoat";
    ModuleAnimateGeneric gate; bool busy; Transform dummy;
    public override void OnStart(StartState s) { gate = part.FindModulesImplementing<ModuleAnimateGeneric>().FirstOrDefault(a => a.animationName == animationName); var m = part.transform.Find("model"); if (m != null) foreach (Transform t in m) if (t.name.Contains(boatModel)) dummy = t; Show(); Tell(); }
    void Show() { if (dummy != null) dummy.gameObject.SetActive(aboard); }
    void Tell() => status = busy ? "Moving" : aboard ? "In the bay" : "Away";
    static void Say(string s) => ScreenMessages.PostScreenMessage(s, 5, ScreenMessageStyle.UPPER_CENTER);
    IEnumerator Gate(bool open) { if (gate == null) yield break; float want = open ? 1 : 0; if (Mathf.Abs(gate.animTime - want) > .02f && gate.animSwitch == open) gate.Toggle(); float t = Time.time; while (Mathf.Abs(gate.animTime - want) > .02f && Time.time - t < 15) yield return new WaitForFixedUpdate(); }
    [KSPAction("Launch or recover boat")] public void BoatAction(KSPActionParam p) { if (aboard) Launch(); else Recover(); }
    [KSPEvent(guiActive = true, guiName = "Launch boat", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 20)] public void Launch() { if (busy) return; if (!aboard) { Say("There is no boat in the bay"); return; } if (vessel.srfSpeed > 6) { Say("Slow down to 6 m/s first"); return; } StartCoroutine(Out()); }
    [KSPEvent(guiActive = true, guiName = "Recover boat", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 40)] public void Recover() {
      if (busy) return; if (aboard) { Say("The bay is full"); return; } Vessel best = null; float d = reach; Vector3 mouth = part.transform.TransformPoint(new Vector3(0, gateY - 4, cradle.z));
      foreach (var v in FlightGlobals.VesselsLoaded) if (v != vessel && !v.packed && v.rootPart != null && v.rootPart.FindModuleImplementing<ModuleELEBoat>() != null) { float k = (v.rootPart.transform.position - mouth).magnitude; if (k < d) { d = k; best = v; } }
      if (best == null) { Say($"Bring the boat within {reach:0} m of the stern gate"); return; } if ((best.srf_velocity - vessel.srf_velocity).magnitude > 5) { Say("The boat is moving too fast"); return; } StartCoroutine(In(best)); }
    /// <summary>Moves the boat along the slip: y in part space. The slip is straight, then level at the water.</summary>
    Vector3 Path(float y, float waterZ) { float z = cradle.z + (cradle.y - y) * Mathf.Tan(slope * Mathf.Deg2Rad); return new Vector3(cradle.x, y, Mathf.Min(z, waterZ)); }
    float Tilt(float y) => slope * Mathf.InverseLerp(gateY - 5, gateY, y);
    float Water() { var up = vessel.upAxis; double h = FlightGlobals.getAltitudeAtPos((Vector3d)part.transform.position); return (float)h; }      // the sea is this far below the origin, so at part z = +h
    void Carry(Part b, Vector3 at, float tilt, Vector3 along) {
      var t = part.transform; var want = t.rotation * Quaternion.Euler(-tilt, 0, 0); var rb = b.rb; if (rb == null) return; Vector3 to = t.TransformPoint(at) - b.transform.position; var pv = part.rb.GetPointVelocity(b.transform.position);
      (want * Quaternion.Inverse(b.transform.rotation)).ToAngleAxis(out var a, out var ax); if (a > 180) a -= 360;
      rb.velocity = pv + t.TransformDirection(along) + Vector3.ClampMagnitude(to * 4, 3); rb.angularVelocity = part.rb.angularVelocity + (Mathf.Abs(a) < .05f ? Vector3.zero : ax.normalized * Mathf.Clamp(a * Mathf.Deg2Rad * 4, -1, 1)); }
    IEnumerator Out() {
      busy = true; Tell(); yield return Gate(true); var info = PartLoader.getPartInfoByName(boatPart); if (info == null) { busy = false; Tell(); yield break; }
      var b = ModuleMissileRearm.CreatePart(ModuleMissileRearm.PartSnapshot(info.partPrefab), part.transform.TransformPoint(cradle), part.transform.rotation * Quaternion.Euler(-slope, 0, 0), part); float stop = Time.time + 6;
      while (b != null && Time.time < stop && !(b.started && b.vessel != null && b.vessel != vessel && b.rb != null)) { if (b.rb != null) b.rb.isKinematic = true; yield return new WaitForFixedUpdate(); }
      if (b == null || b.rb == null || b.vessel == vessel) { busy = false; Tell(); Say("The boat could not be made ready"); yield break; }
      aboard = false; Show(); var v = b.vessel; v.vesselName = "ELE Ship's Boat"; v.vesselType = VesselType.Ship; foreach (var c in b.GetComponentsInChildren<Collider>()) c.enabled = true; b.rb.isKinematic = false; Touch(b, true); Tank(b, true);
      float y = cradle.y, end = gateY - clear, w = Water(), t0 = Time.time; while (b != null && b.rb != null && y > end && Time.time - t0 < 30) { y -= speed * Time.fixedDeltaTime; v.IgnoreGForces(5); Carry(b, Path(y, w), Tilt(y), Vector3.down * speed); yield return new WaitForFixedUpdate(); }
      if (b != null) Touch(b, false); busy = false; Tell(); Say("Boat away"); }
    IEnumerator In(Vessel v) {
      busy = true; Tell(); yield return Gate(true); var b = v != null ? v.rootPart : null; if (b == null) { busy = false; Tell(); yield break; } Touch(b, true); float w = Water(), t0 = Time.time;
      // first up to the mouth and in line, then up the slip on the winch
      while (b != null && b.rb != null && Time.time - t0 < 40) { var p = part.transform.InverseTransformPoint(b.transform.position); var m = Path(gateY - clear, w); v.IgnoreGForces(5); Carry(b, p + Vector3.ClampMagnitude(m - p, .6f), 0, Vector3.zero); if ((m - p).magnitude < .4f && Quaternion.Angle(b.transform.rotation, part.transform.rotation) < 6) break; yield return new WaitForFixedUpdate(); }
      float y = gateY - clear; while (b != null && b.rb != null && y < cradle.y && Time.time - t0 < 70) { y += speed * .6f * Time.fixedDeltaTime; v.IgnoreGForces(5); Carry(b, Path(y, w), Tilt(y), Vector3.up * speed * .6f); yield return new WaitForFixedUpdate(); }
      if (b == null || (b.transform.position - part.transform.TransformPoint(cradle)).magnitude > 1.2f) { if (b != null) Touch(b, false); busy = false; Tell(); Say("The winch lost the boat"); yield break; }
      if (v == FlightGlobals.ActiveVessel) { FlightGlobals.ForceSetActiveVessel(vessel); FlightInputHandler.SetNeutralControls(); }
      foreach (var k in b.protoModuleCrew.ToArray()) { if (part.protoModuleCrew.Count >= part.CrewCapacity) { Touch(b, false); busy = false; Tell(); Say("No room aboard for the boat's crew"); yield break; } b.RemoveCrewmember(k); part.AddCrewmember(k); }
      Hardpoints.Quiet = true; try { v.Die(); } finally { Hardpoints.Quiet = false; } aboard = true; Show(); GameEvents.onVesselChange.Fire(vessel); busy = false; Tell(); yield return Gate(false); Say("Boat recovered"); }
    static void Tank(Part b, bool open) { foreach (var r in b.Resources) if (r.info.density > 0) r.flowState = open; }     // the ship must not drink the boat's fuel
    /// <summary>On the slip the boat runs on rollers; it does not rub against the ship.</summary>
    void Touch(Part b, bool ignore) { var mine = vessel.parts.Where(p => p != b).SelectMany(p => p.GetComponentsInChildren<Collider>()).Where(c => !c.isTrigger).ToArray(); foreach (var a in b.GetComponentsInChildren<Collider>()) if (!a.isTrigger) foreach (var c in mine) Physics.IgnoreCollision(a, c, ignore); }
  }
  /// <summary>Marks a part as a boat that fits the bay.</summary>
  public class ModuleELEBoat : PartModule { }
}
