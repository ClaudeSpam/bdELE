using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BDArmory.Control;
using BDArmory.Utils;
using BDArmory.Weapons;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    /// <summary>BDArmory looks this private setting up by name, which only works on its own class; the gunship pilot has no use for it.</summary>
    [HarmonyLib.HarmonyPatch(typeof(BDModuleVTOLAI), "SetOnUpToElevenChanged")]
    static class NoElevenOnGunships { static bool Prefix(BDModuleVTOLAI __instance) => !(__instance is ModuleELEGunshipAI); }

    /// <summary>
    /// Attack helicopter pilot. It flies low, picks a spot behind a hill with the target just out of sight, looks over the crest with only the
    /// mast showing, pops up to shoot, sinks back while the mast sight guides the missile in, and moves before doing it again.
    /// On open ground it comes in low from a new direction each time. It knows only what BDArmory's guard mode has found.
    /// </summary>
    public class ModuleELEGunshipAI : BDModuleVTOLAI
    {
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Low flying height", guiUnits = " m"), UI_FloatRange(minValue = 8f, maxValue = 60f, stepIncrement = 1f)] public float low = 16f;
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Travel height", guiUnits = " m"), UI_FloatRange(minValue = 15f, maxValue = 300f, stepIncrement = 5f)] public float travel = 45f;
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Boldness", guiUnits = " %"), UI_FloatRange(minValue = 0f, maxValue = 100f, stepIncrement = 5f)] public float bold = 50f;
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Pop-up attacks"), UI_Toggle(disabledText = "Off", enabledText = "On")] public bool popUp = true;
        [KSPField(guiActive = true, guiName = "Pilot is")] public string doing = "idle";

        public enum Task { Start, Travel, Plan, Move, Hide, Pop, Guide, RunIn, Break, Evade, Withdraw, Land }
        public Task task = Task.Start;
        /// <summary>For tests: what the last search came up with and how the attacks went.</summary>
        public int pops, runs, evades, shots; public float exposed; public bool masked; public float coverHeight;

        ModuleELEGunship ship; Vector3d stay, home; bool haveHome; float since, foeSeen = -99f; Vessel foe; Vector3d foeAt;
        Spot spot; bool planning, planned; float lastBearing = float.NaN; int stock = -1, firedNow; MissileBase flying; float flew; int side = 1; float gunRounds; float nextFlare, threatRange, nextThreat, breakUntil; Vector3 breakDir; bool foeAir; Task after;
        bool Guiding => flying != null && flying.HasFired && !flying.HasExploded && !flying.HasMissed && Time.time - flew < 30f || Time.time - flew < 3f;
        float nextGlance, hunt, lookUntil, nextLook; bool hunting; Vector3d hunted;
        Vector3 up, hv; Vector3d here; CelestialBody Body => vessel.mainBody;
        class Spot { public double lat, lon; public float ground, clear, bearing, score; }
        static readonly Dictionary<System.Guid, KeyValuePair<ModuleELEGunshipAI, float>> turns = new();       // one gunship over the ridge at a time

        [KSPField] public bool transport;       // a cargo helicopter goes where it is sent and leaves the shooting to its gunners
        Vector3d post;
        protected override Vector3d assignedPositionGeo { get => post; set => post = value; }
        public override Vector3d commandGPS => post;
        public override void CommandAttack(Vector3 gpsCoords) { base.CommandAttack(gpsCoords); hunting = false; }
        public override string Name => "Gunship pilot";
        public override string GetInfo() => "Attack helicopter pilot: low flight, pop-up missile shots from behind cover with the mast sight, gun runs, evasion. Turn GUARD on to let it fight.";

        public override void OnStart(StartState state)
        {
            base.OnStart(state); ship = part.FindModuleImplementing<ModuleELEGunship>();
            foreach (var n in new[] { "steerMult", "steerKiAdjust", "steerDamping", "defaultAltitude", "CombatAltitude", "bombingAltitude", "minAltitude", "CombatSpeed", "MaxPitchAngle", "MaxBankAngle", "WeaveFactor", "MinEngagementRange", "MaxEngagementRange", "maintainMinRange", "BroadsideAttack", "ManeuverRCS", "AvoidMass", "OrbitDirectionName", "upToEleven" })
                if (Fields[n] != null) { Fields[n].guiActive = false; Fields[n].guiActiveEditor = false; }
        }

        public override bool ActivatePilot() { if (!base.ActivatePilot()) return false; Go(Task.Start); planned = planning = false; if (command == PilotCommands.Free) post = VectorUtils.WorldPositionToGeoCoords(vessel.CoM, vessel.mainBody); return true; }
        public override void DeactivatePilot() { base.DeactivatePilot(); orderedToExtend = false; planning = false; StopAllCoroutines(); doing = "off"; }
        public override bool CanEngage() => vessel != null && !ship.OnGround;
        public override bool IsValidFixedWeaponTarget(Vessel target) => vessel != null;

        void Go(Task t) { if (t != task) { if (task == Task.Pop) FreeTurn(); if (t == Task.Pop) pops++; if (t == Task.RunIn) runs++; if (t == Task.Evade) evades++; } task = t; since = Time.time; }
        float For => Time.time - since;
        void Say(string s) { doing = s; SetStatus(s); }

        // ---- the world ----
        double GroundAt(double lat, double lon) => System.Math.Max(0.0, Body.TerrainAltitude(lat, lon));
        double GroundAt(Vector3d p) => GroundAt(Body.GetLatitude(p), Body.GetLongitude(p));
        double Alt(Vector3d p) => FlightGlobals.getAltitudeAtPos(p, Body);
        float Height => (float)(vessel.altitude - GroundAt(vessel.latitude, vessel.longitude));
        Vector3 Flat(Vector3d d) => Vector3.ProjectOnPlane(d, up);
        /// <summary>Is the straight line between two points clear of the ground?</summary>
        bool Sees(Vector3d a, Vector3d b, float margin = 1.5f)
        {
            double d = (b - a).magnitude; int n = Mathf.Clamp((int)(d / 70.0), 10, 60);
            for (int i = 1; i < n; i++) { Vector3d p = a + (b - a) * i / n; double off = System.Math.Min(d * i / n, d - d * i / n); if (Alt(p) < GroundAt(p) + (off < 60 ? 0 : margin)) return false; }
            return !Physics.Linecast(a, b, out var hit, 1 << 15) || (hit.point - (Vector3)b).sqrMagnitude < 400f;
        }
        Vector3d Eye(Vessel v) => v.CoMD + (Vector3d)(up * 1.5f);

        /// <summary>How far the target can hurt us, from what it visibly carries.</summary>
        void Threat()
        {
            if (Time.time < nextThreat || foe == null) return; nextThreat = Time.time + 2f; threatRange = 0f; if (!foe.loaded) return;
            foreach (var p in foe.parts) foreach (var m in p.Modules)
                    if (m is MissileBase ml && ml.engageAir && !(ml is MissileLauncher l && l.HasFired)) threatRange = Mathf.Max(threatRange, Mathf.Min(ml.engageRangeMax > 0 ? ml.engageRangeMax : 5000f, 12000f));
                    else if (m is ModuleWeapon w && w.engageAir) threatRange = Mathf.Max(threatRange, Mathf.Min(w.engageRangeMax > 0 ? w.engageRangeMax : w.maxEffectiveDistance, 3000f));
        }
        float Standoff => Mathf.Clamp(threatRange * Mathf.Lerp(1.2f, .7f, bold / 100f), 2400f, 5500f);
        bool Dangerous => threatRange > 900f;

        // ---- choosing where to shoot from ----
        IEnumerator Search()
        {
            planning = true; planned = false; Spot best = null; Vector3d f = foeAt; double flat = Body.GetLatitude(f), flon = Body.GetLongitude(f), feye = System.Math.Max(Alt(f), GroundAt(f)) + 2.5, R = Body.Radius;
            Vector3 mine = Flat(here - f); if (mine.sqrMagnitude < 1f) mine = Vector3.ProjectOnPlane(part.transform.up, up); Vector3 north = Vector3.ProjectOnPlane(Body.transform.up, up).normalized; float my = Vector3.SignedAngle(north, mine, up), pref = Standoff, now = mine.magnitude; int tried = 0;
            foreach (float k in new[] { 1f, .8f, 1.25f, 1.55f })
                for (int b = -90; b <= 90; b += 15)
                {
                    float r = Mathf.Clamp(pref * k, 1500f, 7000f), bearing = my + b + (tried++ % 3 - 1) * 4f, br = bearing * Mathf.Deg2Rad; double lat = flat + r * Mathf.Cos(br) / R * 57.29578, lon = flon + r * Mathf.Sin(br) / R * 57.29578 / System.Math.Cos(flat * System.Math.PI / 180.0);
                    double g = GroundAt(lat, lon), need = g; const int N = 30;
                    for (int i = 1; i < N; i++)
                    {
                        double u = (double)i / N, x = r * u; if (x < 80 || r - x < 60) continue; double gx = GroundAt(flat + (lat - flat) * u, flon + (lon - flon) * u) + x * (r - x) / (2 * R) + 2.0;      // the last part is the curve of the world
                        need = System.Math.Max(need, feye + (gx - feye) / u);
                    }
                    float clear = (float)(need - g), way = Vector3.Distance(Quaternion.AngleAxis(bearing, up) * north * r, mine); if (clear > 170f) { yield return null; continue; }
                    bool hid = clear > low + 6f; float turned = float.IsNaN(lastBearing) ? 40f : Mathf.Min(60f, Mathf.Abs(Mathf.DeltaAngle(bearing, lastBearing)));
                    float score = Mathf.Abs(r - pref) / pref * 45f + (hid ? clear * .22f : 90f) + way / 90f - turned * .45f; if (best == null || score < best.score) best = new Spot { lat = lat, lon = lon, ground = (float)g, clear = clear, bearing = bearing, score = score };
                    yield return new WaitForFixedUpdate();
                }
            spot = best; masked = best != null && best.clear > low + 6f; coverHeight = best?.clear ?? 0f; planned = true; planning = false;
        }
        Vector3d SpotAt(float above) => Body.GetWorldSurfacePosition(spot.lat, spot.lon, spot.ground + above);

        bool MyTurn()
        {
            if (foe == null) return true; if (!turns.TryGetValue(foe.id, out var t) || t.Key == null || t.Key == this || t.Key.vessel == null || t.Key.task != Task.Pop || t.Key.WeaponManager == null || WeaponManager == null || t.Key.WeaponManager.Team != WeaponManager.Team || Time.time - t.Value > 15f) { turns[foe.id] = new(this, Time.time); return true; }
            return false;
        }
        void FreeTurn() { if (foe != null && turns.TryGetValue(foe.id, out var t) && t.Key == this) turns.Remove(foe.id); }

        // ---- hands on the stick ----
        /// <summary>Goes to a place, keeping a height over whatever ground is coming up. Give abs to hold an exact altitude instead.</summary>
        void Fly(Vector3d goal, float above, float speed, bool stop, Vector3 face, bool bays = false, double abs = double.NaN, float weave = 0f)
        {
            Vector3 to = Flat(goal - here); float d = to.magnitude; speed = Mathf.Min(speed, MaxSpeed); if (stop) speed = Mathf.Min(speed, d < 30f ? d * .45f : Mathf.Sqrt(2f * 2.6f * d)); Vector3 dir = d > .1f ? to / d : Vector3.zero, want = dir * speed;
            if (weave > 0f && speed > 15f) want += Vector3.Cross(up, dir) * (Mathf.Sin(Time.time * .9f) * speed * weave);
            foreach (var v in FlightGlobals.VesselsLoaded) { if (v == vessel || v.LandedOrSplashed || v.vesselType == VesselType.Debris || v.FindPartModuleImplementing<ModuleELEGunship>() == null) continue; Vector3 gap = Flat(here - v.CoMD); if (gap.magnitude < 45f) want += gap.normalized * (45f - gap.magnitude) * .5f; }
            double alt = vessel.altitude, need = double.NegativeInfinity; Vector3 look = hv.magnitude > 4f ? hv : want; bool exact = !double.IsNaN(abs);
            foreach (float t in Ahead) { Vector3d p = here + (Vector3d)(look * t); if (stop && (look * t).magnitude > d + 10f) break; need = System.Math.Max(need, GroundAt(p) + (exact ? 7f : above) - t * 5f); }
            if (exact) need = System.Math.Max(need, abs);
            float up1 = (float)(need - alt), climb = Mathf.Clamp(up1 * (up1 > 0f ? 1.1f : .7f), -9f, ship.climbRate); if (up1 > 18f) want *= Mathf.Clamp(1f - (up1 - 18f) / 70f, .12f, 1f);
            if (look.magnitude > 3f && Physics.SphereCast(vessel.CoM + look.normalized * 8f, 5f, look, out var hit, look.magnitude * 4f + 10f, (1 << 15) | 1, QueryTriggerInteraction.Ignore) && Vector3.Angle(hit.normal, up) > 35f && (hit.rigidbody == null || hit.rigidbody.GetComponent<Part>()?.vessel != vessel && hit.rigidbody.GetComponent<MissileBase>() == null))
            { climb = ship.climbRate; if (hit.distance < look.magnitude * 2.2f) want *= .15f; }       // a building or a cliff in the way: over it
            ship.Order(want, climb, face.sqrMagnitude > .01f ? face : hv.magnitude > 6f ? hv : dir, bays);
        }
        static readonly float[] Ahead = { 0f, .8f, 1.6f, 2.6f, 3.8f, 5.2f, 7f };
        void Hold(Vector3 face, float above, bool bays = false, double abs = double.NaN) => Fly(stay, above, 25f, true, face, bays, abs);

        // ---- each tick ----
        protected override void AutoPilot(FlightCtrlState s)
        {
            if (ship == null) return; up = vessel.upAxis; here = vessel.CoMD; hv = Vector3.ProjectOnPlane(vessel.srf_velocity, up); var wm = WeaponManager;
            if (!haveHome) { haveHome = true; home = VectorUtils.WorldPositionToGeoCoords(here, Body); }
            // who we are fighting: hold on to it for a while after it drops out of sight
            if (targetVessel != null && !transport) { if (foe != targetVessel) { foe = targetVessel; planned = false; nextThreat = 0f; if (task is Task.Hide or Task.Move or Task.Plan) Go(Task.Plan); } foeSeen = Time.time; foeAt = foe.CoMD; } else if (foe != null)
            {
                if (Time.time > nextGlance && foe.state != Vessel.State.DEAD) { nextGlance = Time.time + .5f; if (foe.loaded && (foe.CoMD - here).magnitude < 9000.0 && Sees(here + (Vector3d)(up * 1.7f), Eye(foe), 0f)) { foeSeen = Time.time; foeAt = foe.CoMD; } }      // the mast sight, on what the crew already knows is there
                if (foe.state == Vessel.State.DEAD || foe.parts.Count == 0 || !StillFights()) { foe = null; planned = false; hunt = 0f; }
                else if (Time.time - foeSeen > 100f) { if (command == PilotCommands.Free) hunted = foeAt; hunting = true; hunt = 0f; foe = null; planned = false; }     // lost it: look around the last place it was seen
            }
            Threat(); foeAir = foe != null && !foe.LandedOrSplashed; orderedToExtend = true;       // missiles stay in unless a task below lets them go
            int left = ship.MissilesLeft; if (stock < 0) stock = left; if (left < stock) { shots += stock - left; firedNow += stock - left; stock = left; flew = Time.time; flying = null; } else stock = left; if (flying == null && Time.time - flew < 3f) FindShot();
            gunRounds = (float)(part.Resources["30x173Ammo"]?.amount ?? 0);
            bool airborne = !ship.OnGround, armed = left > 0 || gunRounds > 5, hurt = ship.BodyHealth < .35f || ship.RotorHealth < .4f;
            if (airborne && foe != null && !masked | task == Task.Pop) exposed += Time.fixedDeltaTime;

            if (!ship.running) { ship.running = true; ship.folded = false; }
            if (task != Task.Land && airborne) { if (Height > 12f && ship.gearDown) vessel.ActionGroups.SetGroup(KSPActionGroup.Gear, false); }

            if (task == Task.Start)
            {
                TakingOff = true; if (!ship.Ready) { Say("Starting up"); ship.Order(Vector3.zero, 0f, Vector3.zero, false); stay = here; return; }
                Say("Taking off"); if (Height > low * .8f) { TakingOff = false; Go(Task.Travel); } Hold(Vector3.zero, low); return;
            }
            if (Incoming(wm) && task != Task.Evade) { after = task is Task.Pop or Task.Guide or Task.Hide ? Task.Plan : task == Task.Land ? Task.Land : Task.Travel; if (!(task == Task.Hide && masked)) { side = Vector3.Dot(Vector3.Cross(up, Flat(vessel.CoMD - ThreatAt(wm))), hv) >= 0f ? 1 : -1; Go(Task.Evade); } }
            if (task != Task.Evade && task != Task.Land)
            {
                if (hurt && task != Task.Withdraw) Go(Task.Withdraw); else if (!armed && command == PilotCommands.Free && task != Task.Withdraw) { Say("Out of ammunition, going home"); post = home; Go(Task.Withdraw); }
                if (command is PilotCommands.Follow or PilotCommands.FlyTo or PilotCommands.Waypoints) { Commanded(); return; }
                if (task != Task.Withdraw) { if (foe == null) { if (task != Task.Travel) Go(Task.Travel); } else if (task == Task.Travel) { hunting = false; planned = false; Go(Task.Plan); } }
            }
            Vector3 toFoe = foe != null ? Flat(foeAt - here) : Vector3.zero; float range = toFoe.magnitude;

            switch (task)
            {
                case Task.Travel:
                {
                    Vector3d p = Body.GetWorldSurfacePosition(post.x, post.y, post.z); float d = Flat(p - here).magnitude;
                    if (hunting) { if (WeaponManager == null || !WeaponManager.guardMode) hunting = false; else { Hunt(); break; } }
                    if (WeaponManager == null || !WeaponManager.guardMode) { Say(d > 60f ? "On the way" : "Holding"); Fly(p, d > 60f ? travel : low, MaxSpeed * .8f, true, Vector3.zero); break; }
                    if (d > 400f) { Say("On the way"); Fly(p, travel, MaxSpeed * .8f, true, Vector3.zero); }
                    else if (!hunting) { hunting = true; hunted = p; hunt = 0f; }
                    break;
                }
                case Task.Plan:
                    orderedToExtend = foeAir; if (foeAir && gunRounds > 5 || left == 0 || !popUp) { Go(Task.RunIn); firedNow = 0; break; }
                    if (!planned) { if (!planning) StartCoroutine(Search()); Say("Picking a firing point"); Vector3 off = range < Standoff * .6f ? -toFoe.normalized * 60f : Vector3.Cross(up, toFoe.normalized) * (side * 45f); Fly(here + (Vector3d)(off * 6f), low, 45f, false, Vector3.zero); break; }
                    firedNow = 0; Go(spot != null && masked ? Task.Move : Task.RunIn); break;

                case Task.Move:
                {
                    // go round, not over: until close, aim for a point a little further back from the target than the firing point
                    Vector3d p = SpotAt(0f); float d = Flat(p - here).magnitude; Say($"Moving behind cover, {d / 1000f:0.0} km"); if (d > 700f) p += (Vector3d)(-Flat(foeAt - p).normalized * Mathf.Min(500f, d * .25f));
                    Fly(p, low, MaxSpeed, d <= 700f, d < 120f ? toFoe : Vector3.zero); if (d < 25f && hv.magnitude < 5f) { stay = SpotAt(0f); Go(Task.Hide); } else if (For > 150f) { planned = false; Go(Task.Plan); }
                    break;
                }
                case Task.Hide:
                {
                    float peek = Mathf.Max(low, spot.clear + 1.2f - 1.6f); Say(MyTurn() ? "Looking over the ridge" : "Waiting for wingman to shoot"); Hold(toFoe, low, false, spot.ground + Mathf.Clamp(For < 1.5f ? low : peek - 2f, low, 400f));
                    if (foeMoved()) { planned = false; Go(Task.Plan); break; }
                    if (For > 3.5f && MyTurn() && hv.magnitude < 4f) { firedNow = 0; Go(Task.Pop); } else if (For > 40f) Go(Task.Pop);
                    break;
                }
                case Task.Pop:
                {
                    bool sees = Sees(here - (Vector3d)(up * .6f), Eye(foe != null ? foe : vessel)); double top = spot.ground + spot.clear + 5f + Mathf.Min(30f, Mathf.Max(0f, For - 6f) * 3f); if (sees && vessel.altitude > spot.ground + spot.clear) top = System.Math.Max(spot.ground + spot.clear + 3f, vessel.altitude);
                    Say(sees ? "In the open, shooting" : "Popping up"); Hold(toFoe, low, true, top); orderedToExtend = !(sees && Vector3.Angle(Vector3.ProjectOnPlane(part.transform.up, up), toFoe) < 20f && ship.BayOpen > .97f);
                    int salvo = Dangerous || wm == null ? 1 : Mathf.Clamp((int)wm.maxMissilesOnTarget, 1, 2); bool shot = wm != null && (wm.underFire && For > 2f);
                    if (firedNow >= salvo || firedNow > 0 && shot || For > (Dangerous ? 14f : 24f) || shot && For > 6f) { bool hit = firedNow > 0; lastBearing = spot.bearing; planned = false; if (hit) Go(Task.Guide); else { nextMove(); Go(Task.Plan); } }
                    break;
                }
                case Task.Guide:
                {
                    Say("Down again, mast sight guiding"); Hold(toFoe, low, false, spot.ground + Mathf.Max(low, spot.clear + .4f)); 
                    if (!Guiding || foe == null) { flying = null; Go(foe == null ? Task.Travel : Task.Plan); }
                    break;
                }
                case Task.RunIn:
                {
                    if (foe == null) break; bool rockets = left > 0 && !foeAir; float fire = rockets ? Mathf.Clamp(Standoff, 2600f, 4500f) : foeAir ? 1500f : 1900f, stop = rockets ? Mathf.Max(1500f, fire * .55f) : foeAir ? 350f : 650f; bool sees = range < fire * 1.15f && Sees(here, Eye(foe));
                    Say(range > fire ? "Coming in low" : rockets ? "Missile run" : "Gun run"); orderedToExtend = !(rockets && sees && range < fire && ship.BayOpen > .97f);
                    Fly(foeAt, range > fire ? low : Mathf.Max(low, sees ? 22f : 34f), range > fire ? MaxSpeed : rockets ? 40f : 52f, false, range < fire * 1.2f ? toFoe : Vector3.zero, rockets && range < fire * 1.2f, double.NaN, range < fire && Dangerous ? .35f : range > fire ? 0f : .15f);
                    bool shot = wm != null && wm.underFire; if (range < stop || rockets && firedNow >= 1 || shot && range < fire * .7f || For > 90f) { nextMove(); Vector3 away = -toFoe.normalized; breakDir = (Vector3.Cross(up, toFoe.normalized) * side + away * (rockets ? .25f : .55f)).normalized; breakUntil = Time.time + (rockets ? 14f : 13f); Go(Task.Break); if (Dangerous) ship.Flares(); }
                    break;
                }
                case Task.Break:
                    Say(Guiding ? "Breaking away, still guiding" : "Breaking away"); Fly(here + (Vector3d)(breakDir * 800f), Guiding ? Mathf.Max(22f, low) : Mathf.Max(9f, low * .7f), MaxSpeed, false, Vector3.zero, false, double.NaN, .3f); if (wm != null && wm.underFire && Time.time > nextFlare) { nextFlare = Time.time + 1.2f; ship.Flares(); }
                    if (Time.time > breakUntil && !Guiding && range > (left > 0 ? 2400f : 1700f) || For > 40f) { planned = false; firedNow = 0; Go(Task.Plan); }
                    break;

                case Task.Evade:
                {
                    Vector3 from = Flat(here - ThreatAt(wm)); Vector3 beam = Vector3.Cross(up, from.normalized) * side; Say("Missile! Breaking and diving"); Vector3 d = (beam + from.normalized * .35f).normalized;
                    Fly(here + (Vector3d)(d * 600f), Mathf.Max(6f, 7f + 5f * Mathf.Sin(Time.time * 2.1f)), MaxSpeed, false, Vector3.zero, false, double.NaN, .2f); if (Time.time > nextFlare) { nextFlare = Time.time + .55f; ship.Flares(); }
                    if (!Incoming(wm) && For > 2.5f) { planned = false; nextMove(); Go(after); }
                    break;
                }
                case Task.Withdraw:
                {
                    Vector3d p = Body.GetWorldSurfacePosition(home.x, home.y, home.z); if (hurt && foe != null && range < 7000f) { Say("Badly hit, pulling out"); Vector3 h = Flat(p - here).normalized, a = -toFoe.normalized; Fly(here + (Vector3d)((Vector3.Dot(h, toFoe.normalized) > 0f ? a : (h + a).normalized) * 900f), Mathf.Max(9f, low * .7f), MaxSpeed, false, Vector3.zero, false, double.NaN, .2f); break; }
                    if (doing != "Out of ammunition, going home") Say("Going home"); Fly(p, travel, MaxSpeed * .85f, true, Vector3.zero); if (Flat(p - here).magnitude < 12f && hv.magnitude < 4f || hurt && ship.RotorHealth < .2f) { stay = here; Go(Task.Land); }
                    break;
                }
                case Task.Land:
                    Say(ship.OnGround ? "Landed" : "Landing"); if (!ship.gearDown) vessel.ActionGroups.SetGroup(KSPActionGroup.Gear, true); if (ship.OnGround) { ship.Order(Vector3.zero, 0f, Vector3.zero, false); if (For > 4f && hv.magnitude < .5f) { ship.running = false; DeactivatePilot(); doing = "landed"; } break; }
                    if (ship.softLanding && !hurt) { var hand = part.FindModuleImplementing<ModuleELEAutoLand>(); if (hand != null && (hand.Active || For < 60f && hand.Begin(true))) { Say(hand.status); break; } }
                    { Vector3 back = Flat(stay - here); ship.Order(Vector3.ClampMagnitude(back * .5f, 5f), -5f, Vector3.zero, false); } break;
            }
            bool foeMoved() => foe != null && Flat(foeAt - Body.GetWorldSurfacePosition(spot.lat, spot.lon, 0)).magnitude is var m && (m < 1100f || m > 7600f);
            void nextMove() => side = Random.value < .75f ? -side : side;
        }

        bool StillFights() { if (!foe.loaded) return true; var w = foe.FindPartModuleImplementing<MissileFire>(); return w != null && foe.IsControllable; }
        /// <summary>Nothing in sight: widening rings round the place, rising every so often for a look over the hills with radar and sight.</summary>
        void Hunt()
        {
            hunt += Time.fixedDeltaTime; float r = Mathf.Min(900f + hunt * 40f, 7000f); Vector3 n = Vector3.ProjectOnPlane(Body.transform.up, up).normalized, off = Flat(here - hunted); if (off.magnitude < 50f) off = n * 50f;
            Vector3 along = Vector3.Cross(up, off.normalized) * side, goal = (along + off.normalized * Mathf.Clamp((r - off.magnitude) / 900f, -1f, 1f)).normalized; if (Time.time > nextLook) { nextLook = Time.time + 34f; lookUntil = Time.time + 13f; }
            bool look = Time.time < lookUntil; Say(look ? "Rising for a look" : "Searching"); Fly(here + (Vector3d)(goal * 700f), look ? Mathf.Max(travel, 170f) : travel, look ? 25f : MaxSpeed * .75f, false, Vector3.zero);
        }

        void Commanded()
        {
            planned = false; orderedToExtend = false; Vector3 face = foe != null && Flat(foeAt - here).magnitude < 4500f ? Flat(foeAt - here) : Vector3.zero; bool bays = foe != null && ship.MissilesLeft > 0; if (task != Task.Travel && task != Task.Withdraw) Go(Task.Travel);
            if (command == PilotCommands.Follow)
            {
                if (commandLeader == null || commandLeader.vessel == null) { ReleaseCommand(); return; }
                var lv = commandLeader.vessel; Vector3 lh = Flat(lv.srf_velocity), nose = Vector3.ProjectOnPlane(lv.ReferenceTransform.up, up).normalized; var off = commandLeader.GetFormationPosition(commandFollowIndex); Vector3 spread = Vector3.Cross(up, nose) * off.x - nose * Mathf.Abs(off.y); if (spread.magnitude < 45f) spread = (Vector3.Cross(up, nose) * (commandFollowIndex % 2 == 0 ? 1 : -1) - nose) * 35f * (1 + commandFollowIndex / 2);
                Vector3d p = lv.CoMD + (Vector3d)spread; Vector3 gap = Flat(p - here); Say("Following " + lv.vesselName); float d = gap.magnitude; if (d > 300f) { Fly(p, low + 6f, MaxSpeed, false, face, bays); return; }
                Vector3 v = lh + Vector3.ClampMagnitude(gap * .3f, 20f); Fly(here + (Vector3d)(v.normalized * 200f), low + 6f, v.magnitude, false, v.magnitude > 5f ? face : nose, bays); return;
            }
            if (command == PilotCommands.Waypoints) { UpdateWaypoint(); if (command != PilotCommands.Waypoints) return; Say("Flying waypoints"); Vector3 to = Flat((Vector3d)waypointPosition - here); double want = Alt(waypointPosition); Fly(waypointPosition, low, MaxSpeed * Mathf.Clamp(to.magnitude / 350f, .45f, 1f), false, Vector3.zero, false, want); return; }
            Vector3d g = Body.GetWorldSurfacePosition(post.x, post.y, post.z); float left = Flat(g - here).magnitude; Say(left > 40f ? $"Flying to position, {left / 1000f:0.0} km" : "Holding position"); Fly(g, left > 1500f ? travel : low + 8f, MaxSpeed, true, left < 200f ? face : Vector3.zero, bays);
        }

        bool Incoming(MissileFire wm) => wm != null && wm.missileIsIncoming && (wm.incomingMissileTime < 9f || wm.incomingMissileDistance < 2500f);
        Vector3d ThreatAt(MissileFire wm) => wm != null && wm.incomingMissileVessel != null ? wm.incomingMissileVessel.CoMD : foe != null ? foeAt : here - (Vector3d)(hv + part.transform.up);
        void FindShot()
        {
            float best = 600f * 600f;
            foreach (var v in FlightGlobals.VesselsLoaded) { if (v == vessel || v.parts.Count != 1) continue; float d = (float)(v.CoMD - here).sqrMagnitude; if (d > best) continue; var m = v.rootPart.FindModuleImplementing<MissileBase>(); if (m != null && m.HasFired) { best = d; flying = m; } }
        }
    }
}
