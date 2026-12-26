using System.Collections.Generic;
using System.Linq;
using BDArmory.Control;
using BDArmory.Extensions;
using BDArmory.UI;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>Drives a truck by itself: finds a way round hills, water, buildings and parked craft, then backs its last metres into a straight run beside the place it was sent to.</summary>
    public class TruckDriver : MonoBehaviour
    {
        public Vessel v; public Vector3d goal; public Vector3 along; public bool There, Stuck, tows, wait; public string note = "";
        List<Vector3d> way; int at; bool final, hooked; public float back; float backT; Vector3d from; float wrote, slowT, steer, thr, tried;
        Vector3 W(Vector3d g) => v.mainBody.GetWorldSurfacePosition(g.x, g.y, g.z);
        public static Vector3d Geo(Vessel v, Vector3 p) => new(v.mainBody.GetLatitude(p), v.mainBody.GetLongitude(p), v.mainBody.GetAltitude(p));
        public static TruckDriver Send(Vessel v, Vector3 to, Vector3 facing)
        {
            var d = v.gameObject.GetComponent<TruckDriver>() ?? v.gameObject.AddComponent<TruckDriver>(); d.v = v; d.goal = Geo(v, to); d.along = v.mainBody.transform.InverseTransformDirection(facing); d.There = d.Stuck = d.final = false; d.slowT = d.tried = 0; d.tows = false; d.back = 0; d.backT = 0; d.from = d.goal; d.Plan(); if (!d.hooked) { d.hooked = true; v.OnFlyByWire += d.Drive; } v.ActionGroups.SetGroup(KSPActionGroup.Brakes, false); return d;
        }
        public void Finish() { if (v != null) { if (hooked) v.OnFlyByWire -= Drive; v.ActionGroups.SetGroup(KSPActionGroup.Brakes, true); } hooked = false; Destroy(this); }
        void OnDestroy() { if (hooked && v != null) v.OnFlyByWire -= Drive; }
        Vector3 Face => v.mainBody.transform.TransformDirection(along);
        void Plan() { Vector3 stage = W(goal) - Face * 26f; at = 0; way = (stage - (Vector3)v.CoM).magnitude > 20f ? TaxiRoute.Find(v, stage, 6f) : new List<Vector3d>(); if (way == null) { way = new List<Vector3d>(); note = "No clear way, going straight"; } way.Add(Geo(v, stage)); }
        /// <summary>First straight back out of the lane it came in by, then on its way.</summary>
        public void BackOut(float metres) { back = metres; backT = 0; from = Geo(v, v.CoM); }
        void Drive(FlightCtrlState c)
        {
            if (back > 0 && !wait && v != null && !v.packed)
            {
                Vector3 u = v.upAxis, f = Vector3.ProjectOnPlane(v.ReferenceTransform.up, u).normalized; float went = Vector3.Dot(W(from) - (Vector3)v.CoM, f), sp = Vector3.Dot(v.srf_velocity, f); backT += Time.fixedDeltaTime; c.wheelSteer = 0; c.wheelThrottle = Mathf.Clamp((-2.2f - sp) * .5f, -.7f, .3f); note = "Backing out";
                if (went >= back || backT > 25f) { back = 0; steer = thr = 0; Plan(); } return;
            }
            if (There || Stuck || wait || v == null || v.packed) { c.wheelThrottle = 0; c.wheelSteer = 0; return; }
            Vector3 up = v.upAxis, me = v.CoM, fwd = Vector3.ProjectOnPlane(v.ReferenceTransform.up, up).normalized, end = W(goal), face = Vector3.ProjectOnPlane(Face, up).normalized; float dt = Time.fixedDeltaTime, vel = Vector3.Dot(v.srf_velocity, fwd), want; Vector3 aim;
            if (!final)
            {
                while (at < way.Count - 1 && Vector3.ProjectOnPlane(W(way[at]) - me, up).magnitude < 9f) at++;
                Vector3 to = Vector3.ProjectOnPlane(W(way[at]) - me, up); if (at == way.Count - 1 && (to.magnitude < 7f || to.magnitude < 14f && Vector3.Dot(to, fwd) < 0)) final = true;
                aim = to; float turn = Vector3.Angle(fwd, to), left = to.magnitude; for (int i = at; i < way.Count - 1 && left < 120; i++) left += (W(way[i + 1]) - W(way[i])).magnitude; want = Mathf.Clamp(turn > 40 ? 3f : turn > 15 ? 6f : 13f, 2.5f, 2.5f + left * .12f); want = Mathf.Min(want, Mathf.Max(0, TaxiRoute.Ahead(v, fwd, 5f, 40f) - 4f) * .5f + 1f);
            }
            else
            {
                Vector3 to = Vector3.ProjectOnPlane(end - me, up); float left = Vector3.Dot(to, face), side = Vector3.Dot(to, Vector3.Cross(up, face)); if (left < .35f) { There = true; v.ActionGroups.SetGroup(KSPActionGroup.Brakes, true); return; }
                aim = face * 7f + Vector3.Cross(up, face) * Mathf.Clamp(side * 1.6f, -7f, 7f); want = Mathf.Clamp(left * .35f, .5f, 3f);
            }
            float off = Vector3.SignedAngle(fwd, aim, up); if (tows) want = Mathf.Min(want, Mathf.Abs(off) > 20f ? 1.6f : 3f); if (!tows && !final && Mathf.Abs(off) > 100f && aim.magnitude < 25f) { want = -2.5f; off = -Mathf.Sign(off) * 40f; }
            steer = Mathf.MoveTowards(steer, Mathf.Clamp(-off / 26f, -1, 1) * (tows ? .7f : 1) / (1 + Mathf.Max(0, vel - 4) * .14f), dt * (tows ? .8f : 2.4f)); float e = want - vel; thr = Mathf.Clamp(thr + e * dt * .25f, tows ? -.2f : -.6f, tows ? .8f : 1f); float t = Mathf.Clamp(thr * .6f + e * .35f, -1, 1);
            c.wheelSteer = steer; c.wheelThrottle = t; bool brake = want < 0 ? vel > .6f || vel < want - 1.2f : vel > want + (tows ? .7f : 1.2f); if (brake != v.ActionGroups[KSPActionGroup.Brakes]) v.ActionGroups.SetGroup(KSPActionGroup.Brakes, brake);
            slowT = v.srfSpeed < .25f ? slowT + dt : Mathf.Max(0, slowT - dt * 2); if (slowT > 9f) { slowT = 0; tried++; if (tried > 3) { Stuck = true; note = "Stuck"; v.ActionGroups.SetGroup(KSPActionGroup.Brakes, true); } else { final = false; Plan(); } }
            if (Time.time > wrote) { wrote = Time.time + 1; note = $"Driving, {Vector3.ProjectOnPlane(end - me, up).magnitude:0} m to go"; }
        }
    }

    /// <summary>
    /// Units that look after themselves. Parked aircraft on guard take off by themselves when the data link shows an enemy aircraft coming, and land again when it is over.
    /// Craft that stand with empty hardpoints or tanks call for resupply: the nearest free loader or fuel tanker drives over, works, and drives back to where it stood.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class GroundCrewDuty : MonoBehaviour
    {
        public class Run { public Vessel truck, client; public ModuleELELoader loader; public ModuleELEFueler fueler; public TruckDriver driver; public Vector3d home; public Vector3 homeFace; public int step, away; public float t; public string note = ""; }
        public static GroundCrewDuty Instance; public static readonly List<Run> Runs = new(); public static readonly Dictionary<uint, float> Up = new(); static readonly Dictionary<uint, float> notBefore = new();
        const float See = 45000f, Reach = 4000f; float next, launch;
        void Awake() { Instance = this; Runs.Clear(); Up.Clear(); notBefore.Clear(); }
        void OnDestroy() { if (Instance == this) Instance = null; }
        static MissileFire WM(Vessel v) => v != null ? v.ActiveController().WM : null;
        static void Say(string s) { ScreenMessages.PostScreenMessage(s, 5f, ScreenMessageStyle.UPPER_CENTER); Debug.Log("[ELE Duty] " + s); }
        void Update() { if (!FlightGlobals.ready || Time.time < next) return; next = Time.time + 1f; PilotSettings.Load(); if (PilotSettings.Scramble) Alert(); if (PilotSettings.Resupply) Calls(); foreach (var r in Runs.ToList()) if (Step(r)) Runs.Remove(r); }

        // ---------------- take off by themselves ----------------
        /// <summary>The nearest hostile aeroplane the side knows of: from its data link, or from the radar tower of the base the craft stands at.</summary>
        internal static Vessel Threat(Vessel v, MissileFire wm, float range)
        {
            var known = DataLinkNetwork.For(wm.Team)?.tracks.Values.Where(t => t.hostile && !t.isMissile && t.vessel != null).Select(t => t.vessel) ?? Enumerable.Empty<Vessel>();
            if (WarBase.RadarFor(v, wm.Team, out Vector3 eye)) known = known.Concat(FlightGlobals.VesselsLoaded.Where(q => q != null && !q.isEVA && q.radarAltitude > 120 && WM(q) is MissileFire o && o.Team != null && o.Team != wm.Team && !wm.Team.IsFriendly(o.Team) && ((Vector3)q.CoM - eye).magnitude < 60000 && Clear(eye, q)));
            return known.Where(q => !q.LandedOrSplashed && (q.CoMD - v.CoMD).magnitude < range).OrderBy(q => (q.CoMD - v.CoMD).sqrMagnitude).FirstOrDefault();
        }
        static bool Clear(Vector3 eye, Vessel q) => !Physics.Linecast(eye + (Vector3)q.upAxis * 14, q.CoM, 1 << 15);
        void Alert()
        {
            foreach (var v in FlightGlobals.VesselsLoaded.ToList())
            {
                if (v == null || v.packed || v == FlightGlobals.ActiveVessel || v.isEVA || v.FindPartModuleImplementing<ModuleELEWingman>() != null) continue; var wm = WM(v); var p = SmartPilot.Of(v); if (wm == null || p == null || p.mission != null && !p.mission.paused || !p.Flies || AirOps.PilotOf(v) == null) continue;
                if (Up.TryGetValue(v.persistentId, out float last))
                {
                    if (v.LandedOrSplashed) { if (Time.time - last > 90f && v.srfSpeed < 1 && p.job != PilotJob.TakeOff) { Up.Remove(v.persistentId); if (!wm.guardMode) wm.ToggleGuardMode(); } continue; }
                    if (p.job == PilotJob.Land || p.job == PilotJob.Refuel) continue; bool armed = wm.Ready(); var foe = armed ? Threat(v, wm, See * 1.4f) : null; if (p.job == PilotJob.TakeOff && v.radarAltitude < 250) { Up[v.persistentId] = Time.time; continue; }
                    if (foe != null) { Up[v.persistentId] = Time.time; if (p.job != PilotJob.None) p.Order(PilotJob.None); var ai = AirOps.PilotOf(v); if (ai != null && !ai.pilotEnabled) ai.ActivatePilot(); ai?.ReleaseCommand(false); if (!wm.guardMode) wm.ToggleGuardMode(); }
                    else if (!armed || Time.time - last > 40f) { if (wm.guardMode) wm.ToggleGuardMode(); if (p.Order(PilotJob.Land)) Say($"{v.vesselName}: {(armed ? "sky is clear" : "out of weapons")}, coming home"); }
                    continue;
                }
                if (!v.LandedOrSplashed || !wm.guardMode || p.job != PilotJob.None || C2Tasking.OrderFor(v) != null || Time.time < launch || !wm.Ready() || Runs.Any(r => r.client == v)) continue; var t = Threat(v, wm, See); if (t == null) continue;
                launch = Time.time + 12f; if (p.Order(PilotJob.TakeOff)) { Up[v.persistentId] = Time.time; Say($"{v.vesselName}: scrambling against {t.vesselName}"); }
            }
        }

        // ---------------- resupply ----------------
        static bool Parked(Vessel v) => v != null && v.loaded && !v.packed && v.LandedOrSplashed && v.srfSpeed < .4 && !v.isEVA;
        static bool Truck(Vessel v) => v.FindPartModuleImplementing<ModuleELELoader>() != null || v.FindPartModuleImplementing<ModuleELEFueler>() != null || v.FindPartModuleImplementing<ModuleELECrate>() != null;
        void Calls() { foreach (var v in FlightGlobals.VesselsLoaded.ToList()) if (v != FlightGlobals.ActiveVessel && Parked(v) && !Truck(v) && WM(v) != null && SmartPilot.Of(v)?.job is null or PilotJob.None) if (!notBefore.TryGetValue(v.persistentId, out float t) || Time.time > t) { notBefore[v.persistentId] = Time.time + 20f; Call(v, false); } }
        static bool SameSide(Vessel a, Vessel b) { var x = WM(a)?.Team; var y = WM(b)?.Team; return x == null || y == null || x == y; }
        static bool Free(Vessel t, Vessel c) => t != c && Parked(t) && t != FlightGlobals.ActiveVessel && SameSide(t, c) && (t.CoM - c.CoM).magnitude < Reach && !Runs.Any(r => r.truck == t);
        /// <summary>Asks for what the craft lacks. Says so when nobody can come.</summary>
        public static bool Call(Vessel v, bool ask)
        {
            if (v == null) return false; bool any = false, arms = Runs.Any(r => r.client == v && r.loader != null), tank = Runs.Any(r => r.client == v && r.fueler != null);
            var empty = Hardpoints.On(v).Where(h => h.held == null && !string.IsNullOrEmpty(h.asBuilt)).ToList();
            if (empty.Count > 0 && !arms) foreach (var l in FlightGlobals.VesselsLoaded.Where(t => t != null && Free(t, v)).Select(t => t.FindPartModuleImplementing<ModuleELELoader>()).Where(l => l != null && !l.Busy).OrderBy(l => (l.vessel.CoM - v.CoM).sqrMagnitude))
            { var stock = l.Stock(); if (!empty.Any(h => stock.ContainsKey(h.asBuilt) && l.Slots(v).Any(s => s.Key == h.Key))) continue; if (Begin(l.vessel, v, l, null)) { any = true; break; } }
            if (!tank) foreach (var f in FlightGlobals.VesselsLoaded.Where(t => t != null && Free(t, v)).Select(t => t.FindPartModuleImplementing<ModuleELEFueler>()).Where(f => f != null && !f.Busy).OrderBy(f => (f.vessel.CoM - v.CoM).sqrMagnitude))
            { double room = f.Room(v), cap = v.parts.Where(p => p.Resources.Contains("LiquidFuel")).Sum(p => p.Resources["LiquidFuel"].maxAmount); if (room < (ask ? 5 : Mathf.Max(20, (float)cap * .35f)) || !f.Port(v, out _, out _)) continue; if (Begin(f.vessel, v, null, f)) { any = true; break; } }
            if (ask && !any) Say(empty.Count > 0 ? "No loader with the right weapons is free within 4 km" : "Nothing is missing, or no fuel truck is free within 4 km"); return any;
        }
        static bool Begin(Vessel truck, Vessel client, ModuleELELoader l, ModuleELEFueler f)
        {
            if (!Spot(truck, client, l, f, out var p, out var face)) { Debug.Log($"[ELE Duty] {truck.vesselName} finds no free place beside {client.vesselName}"); return false; } var r = new Run { truck = truck, client = client, loader = l, fueler = f, home = TruckDriver.Geo(truck, truck.CoM), homeFace = truck.mainBody.transform.InverseTransformDirection(Vector3.ProjectOnPlane(truck.ReferenceTransform.up, truck.upAxis).normalized) };
            r.driver = TruckDriver.Send(truck, p, face); Runs.Add(r); Say($"{client.vesselName} calls for {(l != null ? "weapons" : "fuel")}: {truck.vesselName} is coming"); return true;
        }
        /// <summary>Tries parking places all along both sides of the craft and takes the one from which most of the empty places are in reach.</summary>
        static bool Spot(Vessel truck, Vessel c, ModuleELELoader l, ModuleELEFueler f, out Vector3 best, out Vector3 face)
        {
            best = face = Vector3.zero; float top = 0; Vector3 up = c.upAxis, nose = Vector3.ProjectOnPlane(c.ReferenceTransform.up, up).normalized; if (nose == Vector3.zero) return false; Vector3 right = Vector3.Cross(up, nose), tn = Vector3.ProjectOnPlane(truck.ReferenceTransform.up, up).normalized;
            Vector3 lp = l != null ? l.Pivot : f.Reel; Vector3 off = lp - (Vector3)truck.CoM; var local = new Vector3(Vector3.Dot(off, Vector3.Cross(up, tn)), Vector3.Dot(off, up), Vector3.Dot(off, tn)); float reach = l != null ? l.extended - .3f : f.hose - 3f;
            var need = l != null ? l.Slots(c).Where(h => h.held == null && !string.IsNullOrEmpty(h.asBuilt)).Select(h => h.World).ToList() : new List<Vector3>(); if (f != null && f.Port(c, out var port, out _)) need.Add(port); if (need.Count == 0) return false;
            var size = truck.vesselSize; float hw = 1.7f, hl = Mathf.Max(3f, Mathf.Max(size.x, size.z) * .5f); int mask = 1 | 1 << 15; Vector3 mid = c.CoM; float ground = (float)(truck.altitude - truck.radarAltitude);
            foreach (int way in new[] { 1, -1 }) for (float s = 2.4f; s < 34f; s += .8f) foreach (int side in new[] { 1, -1 }) for (float a = -14f; a <= 14f; a += 1.75f)
                    {
                        Vector3 fc = nose * way, rt = Vector3.Cross(up, fc), at = mid + right * (side * s) + nose * a; if (!Physics.Raycast(at + up * 60f, -up, out var hit, 160f, 1 << 15, QueryTriggerInteraction.Ignore)) continue; float hgt = Mathf.Max(1f, (float)truck.heightFromTerrain > 0 ? truck.heightFromTerrain : 1.4f); at = hit.point + up * hgt;
                        Vector3 pv = at + rt * local.x + up * local.y + fc * local.z; int n = need.Count(h => (h - pv).magnitude < reach && (h - pv).magnitude > 1.8f); if (n == 0) continue; float score = n * 10f - need.Average(h => Mathf.Max(0, (h - pv).magnitude - 4f)) - (way < 0 ? 1.5f : 0); if (score <= top) continue;
                        if (Runs.Any(q => q.truck != truck && q.client == c && q.step == 0 && q.driver != null && ((Vector3)truck.mainBody.GetWorldSurfacePosition(q.driver.goal.x, q.driver.goal.y, q.driver.goal.z) - at).magnitude < 11f)) continue; bool hitAny = false; foreach (var q in Physics.OverlapBox(at + up * .35f, new Vector3(hw, 1.25f, hl), Quaternion.LookRotation(fc, up), mask, QueryTriggerInteraction.Ignore)) { var p = q.GetComponentInParent<Part>(); if (p != null && p.vessel == truck || p == null && q.gameObject.layer == 15 && q.GetComponentInParent<PQSMod>() == null && q.GetComponent<PQ>() != null) continue; if (p == null && q.bounds.size.y < 1.2f) continue; hitAny = true; break; } if (hitAny) continue;
                        // the whole lane up to the place must be free too: a wing is easily hit on the way in
                        foreach (var q in Physics.OverlapBox(at - fc * 13f + up * .5f, new Vector3(hw + .35f, 1.4f, hl + 13f), Quaternion.LookRotation(fc, up), 1, QueryTriggerInteraction.Ignore)) { var p = q.GetComponentInParent<Part>(); if (p != null && p.vessel != truck) { hitAny = true; break; } } if (hitAny) continue;
                        if (Runs.Any(q => q.truck != truck && q.client == c && q.step < 2 && q.driver != null && Vector3.Dot(truck.mainBody.transform.TransformDirection(q.driver.along), fc) > 0 && Mathf.Abs(Vector3.Dot((Vector3)truck.mainBody.GetWorldSurfacePosition(q.driver.goal.x, q.driver.goal.y, q.driver.goal.z) - at, rt)) < 4.8f)) continue;
                        top = score; best = at; face = fc;
                    }
            return top > 0;
        }
        static bool Step(Run r)
        {
            if (r.truck == null || r.truck.state == Vessel.State.DEAD || r.truck == FlightGlobals.ActiveVessel && r.step != 1) { r.driver?.Finish(); return true; } r.t += 1f; bool here = Parked(r.client); r.away = here ? 0 : r.away + 1; bool gone = r.client == null || r.client.state == Vessel.State.DEAD || r.away > 3;      // a jet rocking on its wheels for a moment has not left
            if (r.step < 2 && r.away == 1 && r.client != null) Debug.Log($"[ELE Duty] {r.client.vesselName} not parked for a moment: speed {r.client.srfSpeed:0.00}, landed {r.client.LandedOrSplashed}, packed {r.client.packed}, loaded {r.client.loaded}");
            if (r.step < 2 && gone) Debug.Log($"[ELE Duty] {r.truck.vesselName} turns back: the craft has left");
            switch (r.step)
            {
                case 0: r.note = r.driver.note; if (gone || r.driver.Stuck) { if (r.driver.Stuck) Say($"{r.truck.vesselName} cannot get there"); Home(r); break; } if (r.driver.There && r.truck.srfSpeed < .15) { r.driver.Finish(); r.driver = null; r.step = 1; r.t = 0; } break;
                case 1: r.note = "Working"; if (gone) { Home(r); break; } if (r.t < 3) break; if (r.t < 4.5f) { if (r.loader != null) { r.loader.target = r.client; Debug.Log("[ELE Duty] " + r.loader.Fill()); } else r.fueler.Begin(r.client); break; } if ((r.loader != null ? r.loader.Busy : r.fueler.Busy) && r.t < 900) break; notBefore[r.client.persistentId] = Time.time + 60f; Say($"{r.client.vesselName} is ready"); Home(r); break;
                default: r.note = "Driving back"; if (r.driver == null || r.driver.There || r.driver.Stuck || r.t > 600) { r.driver?.Finish(); return true; } break;
            }
            return false;
        }
        static void Home(Run r) { bool stood = r.step == 1; r.step = 2; r.t = 0; var b = r.truck.mainBody; r.driver = TruckDriver.Send(r.truck, b.GetWorldSurfacePosition(r.home.x, r.home.y, r.home.z), b.transform.TransformDirection(r.homeFace)); if (stood) r.driver.BackOut(24f); }
    }
}
