using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using BDArmory.Control;
using BDArmory.VesselSpawning;

namespace BDArmory.Avionics
{
    /// <summary>A bay for Remora drones over the ramp. They leave backwards, start their engine and fly with their mother ship; close behind the tail she takes them in again.</summary>
    public class ModuleELEStratoDrones : PartModule
    {
        [KSPField] public int room = 4; [KSPField] public float droneMass = 3.2f, catchRange = 400f, catchSpeed = 30f; [KSPField] public string craft = "GameData/BDArmoryAvionics/Parts/Strato/Remora.craft.txt"; [KSPField] public Vector3 door = new(0, -46, 2.0f);       // x, y, height
        [KSPField(isPersistant = true)] public int stored = 4; [KSPField(guiActive = true, guiName = "Drone bay")] public string status = ""; bool busy; string note = ""; ModuleELERamp ramp; public Vessel Last { get; private set; }
        static void Say(string s) => ScreenMessages.PostScreenMessage(s, 4, ScreenMessageStyle.UPPER_CENTER); Vector3 Door => part.transform.TransformPoint(new Vector3(door.x, door.y, -door.z));
        public override void OnStart(StartState s) => ramp = part.FindModuleImplementing<ModuleELERamp>();
        [KSPEvent(guiActive = true, guiName = "Launch a drone")] public void Launch() { if (busy) return; if (stored < 1) { Say("The drone bay is empty"); return; } if (vessel.LandedOrSplashed || DropChute.Height(vessel.CoM) < 300) { Say("Drones start in the air, from 300 m up"); return; } if (vessel.srfSpeed < 110 || vessel.srfSpeed > 280) { Say("Fly between 110 and 280 m/s to launch a drone"); return; } StartCoroutine(Going()); }
        [KSPEvent(guiActive = true, guiName = "Take a drone back")] public void Recover()
        {
            if (busy) return; if (stored >= room) { Say("The drone bay is full"); return; } var v = ModuleELEWingman.All.Where(m => m != null && m.vessel != null && m.vessel.loaded && !m.vessel.packed && m.vessel != vessel && Friend(m.vessel)).Select(m => m.vessel).OrderBy(q => (q.CoM - (Vector3d)Door).sqrMagnitude).FirstOrDefault(); if (v == null) { Say("No drone near"); return; } float d = (float)(v.CoM - (Vector3d)Door).magnitude; if (d > catchRange || !vessel.LandedOrSplashed && (v.srf_velocity - vessel.srf_velocity).magnitude > catchSpeed) { v.FindPartModuleImplementing<ModuleELEWingman>().Give(DroneOrder.Close); Say($"The drone is {d / 1000:0.0} km away: it closes in now, ask again when it is on your wing"); return; } StartCoroutine(Coming(v));
        }
        [KSPAction("Launch a drone")] public void LaunchAction(KSPActionParam p) => Launch(); [KSPAction("Take a drone back")] public void RecoverAction(KSPActionParam p) => Recover();
        bool Friend(Vessel v) { var a = vessel.FindPartModuleImplementing<MissileFire>(); var b = v.FindPartModuleImplementing<MissileFire>(); return a == null || b == null || a.Team == null || b.Team == null || !a.Team.IsEnemy(b.Team); }
        IEnumerator Ramp(int want) { if (ramp == null) yield break; ramp.want = want; float t = Time.time; while (vessel != null && Time.time - t < 12 && (want == 1 ? ramp.angle < ramp.levelAngle - 1 : ramp.angle > 1)) yield return new WaitForFixedUpdate(); }
        IEnumerator Going()
        {
            busy = true; note = "Ramp opening"; yield return Ramp(1); var b = vessel.mainBody; string path = Path.GetFullPath(Path.Combine(KSPUtil.ApplicationRootPath, craft)); Vessel v = null; b.GetLatLonAlt(Door - vessel.upAxis * 6, out double la, out double lo, out double al); try { v = VesselSpawner.SpawnVesselFromCraftFile(path, new Vector3d(la, lo, al), 0, 0, 0, out _); } catch (System.Exception x) { Debug.LogError("[ELE Strato] drone: " + x.Message); }
            if (v == null) { busy = false; note = "Could not launch"; yield break; } v.vesselName = $"Remora {room - stored + 1}"; float t0 = Time.time, slide = 0; bool Ready() => v != null && v.loaded && !v.packed && v.rootPart != null && v.rootPart.started; Vector3 At() => Door - part.transform.up * slide - (Vector3)vessel.upAxis * (2 + slide * .12f); Quaternion Rot() => part.transform.rotation;
            while (v != null && !Ready() && Time.time - t0 < 20) { if (v.loaded) { v.SetRotation(Rot()); v.SetPosition(At()); v.SetWorldVelocity((Vector3d)vessel.srf_velocity - Krakensbane.GetFrameVelocity()); } yield return new WaitForFixedUpdate(); }
            if (!Ready()) { if (v != null) v.Die(); busy = false; note = "Could not launch"; yield break; } stored--; Last = v; v.IgnoreGForces(60); v.ActionGroups.SetGroup(KSPActionGroup.Gear, false); var wm = vessel.FindPartModuleImplementing<MissileFire>(); var w2 = v.FindPartModuleImplementing<MissileFire>(); if (wm != null && w2 != null) w2.SetTeam(wm.Team); foreach (var e in v.FindPartModulesImplementing<ModuleEngines>()) if (!e.EngineIgnited) e.Activate(); v.ctrlState.mainThrottle = 1; note = "Drone going out";
            FlightInputCallback full = c => c.mainThrottle = 1; v.OnFlyByWire += full; float push = 0; while (slide < 35 && Ready() && vessel != null) { push = Mathf.Min(16, push + 9 * Time.fixedDeltaTime); slide += push * Time.fixedDeltaTime; v.SetRotation(Rot()); v.SetPosition(At()); v.SetWorldVelocity((Vector3d)vessel.srf_velocity - Krakensbane.GetFrameVelocity() - (Vector3d)(part.transform.up * push)); yield return new WaitForFixedUpdate(); }
            var w = v != null ? v.FindPartModuleImplementing<ModuleELEWingman>() : null; if (w != null) { w.leadId = vessel.persistentId; w.Give(DroneOrder.Auto); } yield return new WaitForSeconds(3); if (v != null) v.OnFlyByWire -= full; Say("Drone away"); yield return Ramp(0); busy = false; note = "";
        }
        IEnumerator Coming(Vessel v)
        {
            busy = true; note = "Taking a drone in"; bool ground = vessel.LandedOrSplashed; yield return Ramp(1); if (v == null || vessel == null) { busy = false; yield break; } foreach (var m in v.FindPartModulesImplementing<ModuleEngines>()) m.Shutdown(); Vector3 off = part.transform.InverseTransformPoint(v.CoM), end = new Vector3(door.x, door.y + 8, -door.z), wait = end - new Vector3(0, 34, 0); var q0 = Quaternion.Inverse(part.transform.rotation) * v.transform.rotation; float a = Mathf.Max(2, (wait - off).magnitude / 25);
            for (float t = 0; t < a + 8 && v != null && vessel != null && !v.packed; t += Time.fixedDeltaTime) { var p = t < a ? Vector3.Lerp(off, wait, Mathf.SmoothStep(0, 1, t / a)) : Vector3.Lerp(wait, end, Mathf.SmoothStep(0, 1, (t - a) / 8)); v.IgnoreGForces(10); v.SetRotation(part.transform.rotation * Quaternion.Slerp(q0, Quaternion.identity, t / a)); v.SetPosition(part.transform.TransformPoint(p)); v.SetWorldVelocity((Vector3d)vessel.srf_velocity - Krakensbane.GetFrameVelocity()); yield return new WaitForFixedUpdate(); }
            if (v != null) { v.Die(); stored++; Say("Drone aboard"); } yield return Ramp(0); busy = false; note = "";
        }
        public override void OnUpdate() => status = busy ? note : $"{stored} of {room} aboard";
    }
}
