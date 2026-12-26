using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using BDArmory.Control;
using BDArmory.VesselSpawning;

namespace BDArmory.Avionics
{
    /// <summary>Room for one squad in the back of a carrier. While they ride they are only a list of names, so the carrier stays one part; with the ramp down you see them sitting there.</summary>
    public class ModuleELESquadBay : PartModule
    {
        [KSPField(isPersistant = true)] public string men = "leader,rifle,mg,at,sniper,medic"; [KSPField(isPersistant = true)] public string squad = ""; [KSPField(isPersistant = true)] public string stock = "";
        [KSPField] public Vector3 seat = new(.60f, -1.45f, -.02f); [KSPField] public float row = .67f; [KSPField] public Vector3 sill = new(0, -3.40f, .42f); [KSPField] public float foot = 1.3f; [KSPField] public Vector3 hatch = Vector3.zero;   // how far behind the sill the ramp meets the ground; where one jumps, in an aircraft
        [KSPField(guiActive = true, guiName = "In the back")] public string status = "";
        public bool Busy { get; private set; } public ModuleELESquad Coming { get; private set; } ModuleELEMover ramp; readonly List<Soldier> sitting = new(); float shut; public int Aboard => men.Split(',').Count(m => m != "");
        Vector3 Up => vessel.upAxis; public Vector3 Back => Vector3.ProjectOnPlane(-part.transform.up, Up).normalized; public bool Open => Door01 > .9f; public bool Flies => hatch != Vector3.zero; public Vector3 Hatch => part.transform.TransformPoint(hatch); public Vector3 Aft => -part.transform.up; ModuleELERamp wide; ModuleELECargoHold hold;
        /// <summary>How far the way out is open, 0 to 1, whichever kind of ramp this craft has.</summary>
        float Door01 => ramp != null ? ramp.Now : wide != null ? Mathf.Clamp01(wide.angle / Mathf.Max(1, wide.levelAngle - 4)) : hold != null ? hold.Now : 1;
        void Swing(bool open) { if (ramp != null) ramp.Go(open); else if (wide != null) { if (open != Door01 > .5f) wide.Toggle(); } else if (hold != null) hold.open = open; }
        /// <summary>A spot on the ground this far behind the ramp.</summary>
        public Vector3 Door(float behind) { var p = part.transform.TransformPoint(sill) + Back * (foot + behind); return Spot.Floor(p, Up, out var g) ? g : p; }
        public override void OnStart(StartState s) { ramp = ModuleELEMover.Find(part, "ramp"); if (ramp == null) { wide = part.FindModuleImplementing<ModuleELERamp>(); hold = part.FindModuleImplementing<ModuleELECargoHold>(); } }
        public bool CanTake(ModuleELESquad q) => Aboard == 0 && !Busy && (Coming == null || Coming == q || Coming.Order != SquadOrder.Load); public void Expect(ModuleELESquad q) { Coming = q; }
        Vector3 Seat(int i) => part.transform.TransformPoint(new Vector3((i % 2 == 0 ? -1 : 1) * seat.x, seat.y - i / 2 * row, seat.z)); Quaternion Turn(int i) => Quaternion.LookRotation(part.transform.right * (i % 2 == 0 ? 1 : -1), -part.transform.forward);
        /// <summary>From the foot of the ramp up into the hull.</summary>
        public void Climb(Soldier s, float dt) { s.climb += dt * 1.1f; Vector3 a = Door(1.2f), b = part.transform.TransformPoint(sill), c = part.transform.TransformPoint(new Vector3(0, seat.y - row, sill.z)); s.at = Spot.Of(s.climb < 1 ? Vector3.Lerp(a, b, s.climb) : Vector3.Lerp(b, c, s.climb - 1)); s.goal = s.at; s.wantYaw = Vector3.SignedAngle(Soldier.North(Up), -Back, Up); s.speed = 1.3f; if (s.climb >= 1.8f) { s.inside = true; s.speed = 0; } }
        public void Take(ModuleELESquad q)
        {
            men = string.Join(",", q.All.Where(s => s.Ok).Select(s => s.role)); squad = q.vessel.vesselName; stock = string.Join(";", q.part.Resources.Cast<PartResource>().Select(r => $"{r.resourceName}:{r.amount:0}")); Coming = null; shut = Time.time + 2.5f; var v = q.vessel; bool mine = v.isActiveVessel; if (mine) FlightGlobals.ForceSetActiveVessel(vessel); StartCoroutine(Off(v));
        }
        IEnumerator Off(Vessel v) { yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate(); if (v != null) { Hardpoints.Quiet = true; v.Die(); yield return null; Hardpoints.Quiet = false; } }

        /// <summary>Paratroops: every squad on this aircraft jumps, one squad after the other.</summary>
        [KSPEvent(guiActive = true, guiName = "Paratroops: jump")] public void JumpNow() { if (vessel.LandedOrSplashed) { GetOut(); return; } var l = vessel.FindPartModulesImplementing<ModuleELESquadBay>().Where(b => b.Flies && b.Aboard > 0 && !b.Busy).ToList(); if (l.Count == 0) return; float h = DropChute.Height(vessel.CoM); if (h < 70) { ScreenMessages.PostScreenMessage("Too low to jump: at least 70 m", 3f, ScreenMessageStyle.UPPER_CENTER); return; } if (vessel.srfSpeed > 180) { ScreenMessages.PostScreenMessage("Too fast to jump: slow down to 180 m/s", 3f, ScreenMessageStyle.UPPER_CENTER); return; } float t = 0; foreach (var b in l) { b.StartCoroutine(b.Jumping(t)); t += 2.6f; } }
        [KSPAction("Paratroops: jump")] public void JumpAction(KSPActionParam p) => JumpNow(); public readonly List<ModuleELESquad> Jumped = new();
        IEnumerator Jumping(float after)
        {
            Busy = true; Swing(true); yield return new WaitForSeconds(after); for (float t = Time.time; !Open && Time.time - t < 15;) yield return new WaitForFixedUpdate(); Vector3 Below() => Hatch - Up * 28; var b = vessel.mainBody; b.GetLatLonAlt(Below(), out double la, out double lo, out double al); Vessel v = null; try { v = VesselSpawner.SpawnVesselFromCraftFile(Path.GetFullPath(Craft), new Vector3d(la, lo, al), 0, 0, 0, out _); } catch (System.Exception x) { Debug.LogError("[ELE squad]: " + x); }
            if (v == null) { Busy = false; yield break; } v.vesselName = squad != "" ? squad : "Infantry Squad"; float t0 = Time.time; bool Up2() => v != null && v.loaded && !v.packed && v.rootPart != null && v.rootPart.started; while (v != null && !Up2() && Time.time - t0 < 20) { if (v.loaded) { v.SetPosition(Below()); v.SetWorldVelocity((Vector3d)vessel.srf_velocity - Krakensbane.GetFrameVelocity()); } yield return new WaitForFixedUpdate(); }
            if (!Up2()) { if (v != null) v.Die(); Busy = false; status = "Could not jump"; yield break; } var q = v.rootPart.FindModuleImplementing<ModuleELESquad>(); q.men = men; v.IgnoreGForces(60); v.SetPosition(Below()); foreach (var s in stock.Split(';')) { var k = s.Split(':'); if (k.Length == 2 && v.rootPart.Resources[k[0]] is PartResource r && double.TryParse(k[1], out double n)) r.amount = System.Math.Min(n, r.maxAmount); }
            var wm = vessel.FindPartModuleImplementing<MissileFire>(); var w2 = v.FindPartModuleImplementing<MissileFire>(); if (wm != null && w2 != null) w2.SetTeam(wm.Team); q.from = g => { g.Jump(this); men = ""; squad = ""; Seats(false); }; q.Told(); Jumped.Add(q); for (t0 = Time.time; q != null && !q.InTheAir && Time.time - t0 < 6;) yield return new WaitForFixedUpdate(); for (t0 = Time.time; q != null && q.InTheAir && q.Jumpers.Any(j => !j.Out) && Time.time - t0 < 12;) yield return new WaitForFixedUpdate(); Busy = false;
        }
        [KSPEvent(guiActive = true, guiName = "Squad: get out")] public void GetOut() => Out(null);
        [KSPAction("Squad: get out")] public void OutAction(KSPActionParam p) => Out(null);
        public bool Out(System.Action<ModuleELESquad> then) { if (Aboard == 0 || Busy || vessel.srfSpeed > 1.5f || !vessel.LandedOrSplashed) { if (Aboard > 0 && vessel.isActiveVessel) ScreenMessages.PostScreenMessage("Stop first", 2f, ScreenMessageStyle.UPPER_CENTER); return false; } StartCoroutine(Leaving(then)); return true; }
        static string Craft => Path.Combine(KSPUtil.ApplicationRootPath, "GameData/BDArmoryAvionics/Parts/Ground/Squad.craft.txt");
        IEnumerator Leaving(System.Action<ModuleELESquad> then)
        {
            Busy = true; Swing(true); while (!Open) yield return new WaitForFixedUpdate(); var at = Door(3); var b = vessel.mainBody; b.GetLatLonAlt(at + Up * 1.5f, out double la, out double lo, out double al); Vessel v = null; try { v = VesselSpawner.SpawnVesselFromCraftFile(Path.GetFullPath(Craft), new Vector3d(la, lo, al), 0, 0, 0, out _); } catch (System.Exception x) { Debug.LogError("[ELE squad]: " + x); }
            if (v == null) { Busy = false; status = "Could not get out"; yield break; } v.vesselName = squad != "" ? squad : "Infantry Squad"; float t0 = Time.time; bool Up2() => v != null && v.loaded && !v.packed && v.rootPart != null && v.rootPart.started;
            while (v != null && !Up2() && Time.time - t0 < 20) { if (v.loaded) { v.SetPosition(Door(3) + Up * .6f); v.SetWorldVelocity(Vector3d.zero); } yield return new WaitForFixedUpdate(); } if (!Up2()) { if (v != null) v.Die(); Busy = false; status = "Could not get out"; yield break; }
            var q = v.rootPart.FindModuleImplementing<ModuleELESquad>(); q.men = men; v.IgnoreGForces(30); v.SetPosition(Door(3) + Up * .55f); foreach (var s in stock.Split(';')) { var k = s.Split(':'); if (k.Length == 2 && v.rootPart.Resources[k[0]] is PartResource r && double.TryParse(k[1], out double n)) r.amount = System.Math.Min(n, r.maxAmount); }
            var wm = vessel.FindPartModuleImplementing<MissileFire>(); var w2 = v.FindPartModuleImplementing<MissileFire>(); if (wm != null && w2 != null) w2.SetTeam(wm.Team); bool ready = false; q.from = g => { int i = 0; foreach (var s in g.All) { s.at = s.goal = Spot.Of(part.transform.TransformPoint(new Vector3(0, seat.y - row * (i / 2), sill.z))); s.yaw = s.wantYaw = Vector3.SignedAngle(Soldier.North(Up), Back, Up); s.leave = 1 + i * .45f; i++; } g.Leaving = this; ready = true; }; q.Told();
            men = ""; Seats(false); for (t0 = Time.time; !ready && Time.time - t0 < 6;) yield return new WaitForFixedUpdate(); squad = ""; if (then != null) then(q); else q.Spread(Door(14)); while (q != null && q.Leaving != null && Time.time - t0 < 20) yield return new WaitForFixedUpdate(); Busy = false; shut = Time.time + 2;
        }
        void Seats(bool on)
        {
            if (!on) { foreach (var s in sitting) s.Gone(); sitting.Clear(); return; } var r = men.Split(',').Where(m => m != "").ToArray(); if (sitting.Count == r.Length) return; Seats(false); for (int i = 0; i < r.Length; i++) sitting.Add(new Soldier(r[i], i % 3 == 1) { act = Soldier.Do.Sit });
        }
        void LateUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null) return; status = Busy ? "Getting out" : Aboard == 0 ? Coming != null && Coming.Order == SquadOrder.Load ? "Squad coming" : "Empty" : $"{(squad == "" ? "Squad" : squad)}, {Aboard} aboard"; bool air = !vessel.LandedOrSplashed; Events[nameof(GetOut)].active = Aboard > 0 && !Busy && !air; Events[nameof(JumpNow)].active = Flies && air && Aboard > 0 && !Busy && vessel.FindPartModulesImplementing<ModuleELESquadBay>().First(b => b.Aboard > 0 && !b.Busy) == this;
            bool near = (FlightCamera.fetch.mainCamera.transform.position - part.transform.position).sqrMagnitude < 150 * 150, see = Aboard > 0 && near && Door01 > .02f; if (see != sitting.Count > 0) Seats(see); for (int i = 0; i < sitting.Count; i++) { sitting[i].seat = Seat(i); sitting[i].seatTurn = Turn(i); sitting[i].Draw(Time.deltaTime, Up, sitting[i].climb++ < 1); }
        }
        void FixedUpdate() { if (!HighLogic.LoadedSceneIsFlight || ramp == null || vessel == null || vessel.packed) return; if (Coming != null) { if (Coming.Order != SquadOrder.Load) Coming = null; else if (!ramp.Out && vessel.srfSpeed < .5f && (Coming.Middle() - part.transform.position).magnitude < 60) ramp.Go(true); } else if (shut > 0 && Time.time > shut && !Busy) { shut = 0; ramp.Go(false); } }
        void OnDestroy() => Seats(false);
    }
}
