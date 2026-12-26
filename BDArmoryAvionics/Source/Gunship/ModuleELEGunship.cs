using System.Collections.Generic;
using UnityEngine;
using BDArmory.Control;
using BDArmory.CounterMeasure;
using BDArmory.Damage;
using BDArmory.Weapons;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    /// <summary>
    /// A whole helicopter in two parts: this body (engines, tail fan, gear, bays) and a rotor on top of it.
    /// The stick asks for a lean, the body flies itself there; let go and it brakes, levels and holds its height.
    /// The part points along +Y with its top towards -Z.
    /// </summary>
    public class ModuleELEGunship : PartModule
    {
        [KSPField] public float maxLift = 155f;         // kN with a sound rotor at full speed
        [KSPField] public float lean = 27f, climbRate = 13f, turnRate = 75f;
        [KSPField] public float dragAhead = 0.0006f, dragSide = 0.0045f, dragUp = 0.007f;   // m/s2 per (m/s)2
        [KSPField] public float radius = 5f;
        [KSPField] public string fuel = "LiquidFuel";
        [KSPField] public float burnIdle = 0.03f, burnFull = 0.11f, chargeRate = 60f;
        [KSPField] public float bayAngle = 76f;
        [KSPField] public Vector3 gearFoldR = new(-.45f, .16f, -.55f), gearFoldT = new(0f, .10f, 1f);
        [KSPField] public float sag = 0.07f, bump = 0.12f;
        // a helicopter that is one part: its rotor is a node called rotor in the body itself
        [KSPField] public bool onePart, fixedGear; [KSPField] public int bladeCount = 5; [KSPField] public float headSpeed = 1740f, fanSpeed = 4100f, mainWheel = .34f, thirdWheel = .21f, spoolTime = 6f;
        [KSPField(isPersistant = true)] public bool rotorGone; ModuleELESling sling;

        [KSPField(isPersistant = true, guiActive = true, guiName = "Engines"), UI_Toggle(disabledText = "Off", enabledText = "Running", scene = UI_Scene.Flight)] public bool running;
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Blades"), UI_Toggle(disabledText = "Spread", enabledText = "Folded", scene = UI_Scene.All)] public bool folded;
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Weapon bays"), UI_Toggle(disabledText = "Automatic", enabledText = "Held open", scene = UI_Scene.All)] public bool bayHeld;
        [KSPField(isPersistant = true)] public bool gearDown = true;
        [KSPField(isPersistant = true)] public float rpm, fold, gear = 1f, bay;
        [KSPField(guiActive = true, guiName = "Speed", guiFormat = "F0", guiUnits = " km/h")] public float speedo;
        [KSPField(guiActive = true, guiName = "Rotor", guiFormat = "F0", guiUnits = " %")] public float rotorShown;

        // ---- orders from the AI, good for a quarter of a second ----
        Vector3 orderVel, orderFace; float orderClimb, orderAt = -9f; bool orderBay;
        public void Order(Vector3 velocity, float climb, Vector3 face, bool openBays) { if (lander != null) return; Take(velocity, climb, face, openBays); }
        /// <summary>From the landing helper, which goes before every other order while it is at work.</summary>
        public void OrderLanding(Vector3 velocity, float climb, Vector3 face) => Take(velocity, climb, face, false);
        void Take(Vector3 velocity, float climb, Vector3 face, bool openBays) { orderVel = velocity; orderClimb = climb; orderFace = face; orderBay = openBays; orderAt = Time.fixedTime; }
        bool Ordered => Time.fixedTime - orderAt < .25f;

        // ---- a soft landing: the ship keeps flying when the first wheel touches, and lets its weight down on the wheels in a second and a half ----
        [KSPField] public bool softLanding; internal ModuleELEAutoLand lander; float settle = 1f, touchedAt = -9f, airTime; bool letDown = true; Vector3 groundUp;
        /// <summary>Air under the lowest wheel, m; 60 when there is nothing near.</summary>
        public float Gap { get; private set; } = 60f; public bool Settled => softLanding ? letDown && settle >= 1f && wheelsDown >= 2 : OnGround; int wheelsDown;
        /// <summary>For tests: how fast it was going down and sideways, and how it leaned, when it last touched the ground.</summary>
        public float TouchSink { get; private set; } public float TouchDrift { get; private set; } public float TouchLean { get; private set; } public int Touches { get; private set; }
        public void Stop() { running = false; Labels(); }
        void MeasureGap(Vector3 up)
        {
            Gap = 60f; var hung = sling != null ? sling.Hung : null;
            foreach (var l in legs) { Vector3 from = part.transform.TransformPoint(l.hub) + up * 1.1f; int n = Physics.RaycastNonAlloc(from, -up, hits, 61f + l.radius, Ground, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { var rb = hits[i].rigidbody; if (rb != null && (Own(rb) || hung != null && rb.GetComponent<Part>()?.vessel == hung)) continue; Gap = Mathf.Min(Gap, hits[i].distance - 1.1f - l.radius); } }
        }
        /// <summary>Touching the ground on purpose, until it is asked to climb or is well clear again.</summary>
        void LetDown(bool land, float climb, float vs, Vector3 hv, float dt)
        {
            if (wheelsDown > 0) { if (airTime > .8f) { TouchSink = -vs; TouchDrift = hv.magnitude; TouchLean = Lean; Touches++; } airTime = 0f; } else airTime += dt;
            if (Gap > 3f && wheelsDown == 0 && letDown) settle = 0f;
            if (climb > .1f || !letDown && !land || Gap > 1f && wheelsDown == 0) letDown = false; else if (land && wheelsDown > 0) letDown = true;
            settle = letDown ? wheelsDown > 0 ? Mathf.MoveTowards(settle, 1f, dt / (wheelsDown > 1 ? 1.4f : 3f)) : settle : Mathf.MoveTowards(settle, 0f, dt / 1.1f);
        }

        /// <summary>For the AI and for tests.</summary>
        public bool OnGround { get; private set; }
        public Part Rotor { get; private set; }
        public float BayOpen => bay;
        public float Lean => Vector3.Angle(Up, vessel.upAxis);
        public float RotorHealth => Health(Rotor);
        public float BodyHealth => Health(part);
        public bool Ready => rpm > .92f && Rotor != null && fold < .02f;
        public float Lift { get; private set; }

        Vector3 Up => -part.transform.forward;
        Vector3 Ahead => part.transform.up;
        Vector3 Right => part.transform.right;

        class Leg { public Transform t, wheel; public Quaternion rest, stowed; public Vector3 home, hub; public float radius, ride, turn; public Vector3 grip; public bool down; public float roll; }
        readonly List<Leg> legs = new();
        class Hung { public Part p; public MissileLauncher ml; public Transform model; public bool right; public Quaternion rot0; public Vector3 pos0; }
        readonly List<Hung> hung = new(); int hungCount = -1; float nextLook;
        Transform doorR, doorL, fan, barrels, head; Transform[] blades = new Transform[5]; Quaternion[] bladeRest = new Quaternion[5]; Quaternion doorR0, doorL0, fan0, barrels0;
        float spin, fanSpin, barrelSpin, barrelTurn, cone, holdAlt = float.NaN, cruise = float.NaN; bool gearSet, contact; ModuleWeapon gun; MissileFire wm; Renderer disc; Material discMat; ParticleSystem dust;
        AudioSource chop, turbine; Part rotorSeen, lost;
        readonly RaycastHit[] hits = new RaycastHit[24];
        const int Ground = (1 << 0) | (1 << 15) | (1 << 19);

        public override void OnStart(StartState state)
        {
            doorR = part.FindModelTransform("bayR"); doorL = part.FindModelTransform("bayL"); fan = part.FindModelTransform("fan"); barrels = part.FindModelTransform("barrels");
            if (doorR != null) doorR0 = doorR.localRotation; if (doorL != null) doorL0 = doorL.localRotation; if (fan != null) fan0 = fan.localRotation; if (barrels != null) barrels0 = barrels.localRotation;
            AddLeg("legR", "wheelR", gearFoldR, mainWheel); AddLeg("legL", "wheelL", new Vector3(-gearFoldR.x, gearFoldR.y, gearFoldR.z), mainWheel); AddLeg("legT", "wheelT", gearFoldT, thirdWheel); blades = new Transform[bladeCount]; bladeRest = new Quaternion[bladeCount]; sling = part.FindModuleImplementing<ModuleELESling>();
            if (fixedGear) { gearDown = true; gear = 1f; Events["Gear"].active = false; } if (onePart) { Fields["bayHeld"].guiActive = Fields["bayHeld"].guiActiveEditor = false; }
            gun = part.FindModuleImplementing<ModuleWeapon>();
            if (HighLogic.LoadedSceneIsFlight) { chop = Sound("BDArmoryAvionics/Sounds/gunship_rotor", 12f, 1800f); turbine = Sound("BDArmoryAvionics/Sounds/gunship_turbine", 5f, 500f); }
            Labels(); Pose();
        }
        AudioSource Sound(string url, float near, float far)
        {
            var clip = GameDatabase.Instance.GetAudioClip(url); if (clip == null) { Debug.LogWarning("[BDArmoryAvionics]: no sound " + url); return null; }
            var a = part.gameObject.AddComponent<AudioSource>(); a.clip = clip; a.loop = true; a.playOnAwake = false; a.spatialBlend = 1f; a.minDistance = near; a.maxDistance = far; a.rolloffMode = AudioRolloffMode.Logarithmic; a.dopplerLevel = .3f; return a;
        }
        void AddLeg(string name, string wheel, Vector3 fold, float r)
        {
            var t = part.FindModelTransform(name); var w = part.FindModelTransform(wheel); if (t == null || w == null) return;
            // the swing that takes the wheel from hanging down to lying inside the hull; the node's axes are right, up, forward
            legs.Add(new Leg { t = t, wheel = w, rest = t.localRotation, stowed = Quaternion.FromToRotation(w.localPosition, fold), home = part.transform.InverseTransformPoint(t.position), hub = part.transform.InverseTransformPoint(w.position), radius = r });
        }
        void OnDestroy() { if (disc != null) Destroy(disc.gameObject); if (discMat != null) Destroy(discMat); if (dust != null) Destroy(dust.gameObject); }

        // ---- switches ----
        [KSPEvent(guiActive = true, guiName = "Start engines")] public void Engines() { running = !running; if (running) folded = false; Labels(); }
        [KSPAction("Start / stop engines")] public void EnginesAction(KSPActionParam p) => Engines();
        [KSPEvent(guiActive = true, guiActiveEditor = true, guiName = "Fold landing gear")] public void Gear() { if (HighLogic.LoadedSceneIsFlight) vessel.ActionGroups.SetGroup(KSPActionGroup.Gear, !gearDown); else gearDown = !gearDown; Labels(); }
        [KSPAction("Landing gear", KSPActionGroup.Gear)] public void GearAction(KSPActionParam p) { bool want = p.type != KSPActionType.Deactivate; if (!want && OnGround) { ScreenMessages.PostScreenMessage("Gear stays down on the ground", 2f, ScreenMessageStyle.UPPER_CENTER); return; } gearDown = want; Labels(); }
        [KSPAction("Hold bays open")] public void BayAction(KSPActionParam p) => bayHeld = !bayHeld;
        [KSPAction("Fold / spread blades")] public void FoldAction(KSPActionParam p) => folded = !folded;
        [KSPAction("Flares")] public void FlareAction(KSPActionParam p) => Flares();
        public void Flares() { foreach (var d in part.FindModulesImplementing<CMDropper>()) d.DropCM(); }
        void Labels() { Events["Engines"].guiName = running ? "Stop engines" : "Start engines"; Events["Gear"].guiName = gearDown ? "Fold landing gear" : "Lower landing gear"; }

        static float Health(Part p) { if (p == null) return 0f; var h = p.FindModuleImplementing<HitpointTracker>(); if (h == null) return 1f; float m = h.GetMaxHitpoints(); return m > 0f ? Mathf.Clamp01(h.Hitpoints / m) : 1f; }
        void FindRotor()
        {
            Part r = null; foreach (var c in part.children) if (c != null && c != lost && c.State != PartStates.DEAD && c.partInfo != null && c.partInfo.name.Contains("GunshipRotor")) r = c;
            if (onePart) r = rotorGone ? null : part; Rotor = r; if (r == rotorSeen) return; rotorSeen = r; head = null; if (r == null) return;
            head = r.FindModelTransform("rotor"); for (int i = 0; i < blades.Length; i++) { blades[i] = r.FindModelTransform("blade" + i); if (blades[i] != null) bladeRest[i] = blades[i].localRotation; }
            if (HighLogic.LoadedSceneIsFlight) MakeDisc(onePart && head != null ? head.parent : r.transform);
        }

        // ---- flying ----
        public void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || part.rb == null) return;
            FindRotor(); float dt = Time.fixedDeltaTime;
            if (vessel.packed) { foreach (var l in legs) l.grip = Vector3.zero; holdAlt = float.NaN; return; }
            if (!gearSet) { gearSet = true; bool g = gearDown; vessel.ActionGroups.SetGroup(KSPActionGroup.Gear, g); gearDown = g; }
            wm ??= vessel.FindPartModuleImplementing<MissileFire>();
            Vector3 up = vessel.upAxis, vel = vessel.srf_velocity, U = Up; float vs = Vector3.Dot(vel, up), g0 = (float)vessel.graviticAcceleration.magnitude, mass = Mathf.Max(.5f, (float)vessel.totalMass) + (sling != null ? sling.Weight : 0f);
            Vector3 hv = vel - up * vs; speedo = (float)vessel.srfSpeed * 3.6f; rotorShown = rpm * 100f;

            Engine(dt, vs);
            fold = Mathf.MoveTowards(fold, folded && rpm < .02f ? 1f : 0f, dt / 4f); gear = Mathf.MoveTowards(gear, gearDown || fixedGear ? 1f : 0f, dt / 2.2f);
            Bays(dt);

            // what is asked for: a sideways push (m/s2), a climb (m/s) and a turn (rad/s)
            bool ordered = Ordered, live = vessel.IsControllable; Vector3 push; float climb, turn; bool land = false; float most = g0 * Mathf.Tan(lean * Mathf.Deg2Rad), v = hv.magnitude;
            Vector3 A = Vector3.ProjectOnPlane(Ahead, up).normalized, R = Vector3.Cross(up, A);
            float air = Mathf.Clamp01((float)vessel.atmDensity / 1.1f);
            if (ordered)
            {
                push = Vector3.ClampMagnitude((orderVel - hv) * .9f + Drag(hv) * -.8f, most); climb = orderClimb; Vector3 f = Vector3.ProjectOnPlane(orderFace, up);
                turn = f.sqrMagnitude > .01f ? Mathf.Clamp(Vector3.SignedAngle(A, f, up) * Mathf.Deg2Rad * 2.2f, -turnRate * Mathf.Deg2Rad, turnRate * Mathf.Deg2Rad) : 0f; holdAlt = float.NaN; cruise = float.NaN; land = climb < -.1f || climb == 0f && OnGround;
            }
            else
            {
                var c = vessel.ctrlState; float ahead = live ? -c.pitch : 0f, side = live ? c.yaw : 0f, pedal = live ? c.roll : 0f; bool keys = vessel.isActiveVessel && live && InputLockManager.IsUnlocked(ControlTypes.THROTTLE);
                float lift = keys ? (GameSettings.THROTTLE_UP.GetKey() ? 1f : 0f) - (GameSettings.THROTTLE_DOWN.GetKey() ? 1f : 0f) : 0f;
                if (testLift != 0f) lift = testLift;
                if (keys && lift > 0f && !running && fold < .02f && OnGround) { running = true; Labels(); }
                float va = Vector3.Dot(hv, A), vr = Vector3.Dot(hv, R), brake = g0 * Mathf.Tan(22f * Mathf.Deg2Rad); bool sas = vessel.ActionGroups[KSPActionGroup.SAS];
                float pa, pr;
                if (Mathf.Abs(ahead) > .04f) { pa = ahead * most; cruise = va; }
                else { if (!sas || Mathf.Abs(va) < 6f || float.IsNaN(cruise)) cruise = 0f; pa = Mathf.Clamp((cruise - va) * .7f + dragAhead * va * Mathf.Abs(va), -brake, brake); }
                pr = Mathf.Abs(side) > .04f ? side * most : Mathf.Clamp(-vr * .7f, -brake, brake);
                push = A * pa + R * pr;
                turn = pedal * turnRate * Mathf.Deg2Rad * Mathf.Lerp(1f, .45f, v / 70f); if (v > 10f) turn += Mathf.Clamp(Mathf.Atan2(vr, Mathf.Max(4f, va)), -.6f, .6f) * 1.6f * Mathf.InverseLerp(10f, 25f, v);     // the nose follows the way it is going
                if (lift != 0f) { climb = lift * climbRate; holdAlt = float.NaN; land = lift < 0f; }
                else { if (float.IsNaN(holdAlt)) holdAlt = (float)vessel.altitude + Mathf.Clamp(vs * .6f, -4f, 8f); climb = Mathf.Clamp((holdAlt - (float)vessel.altitude) * .9f, -5f, 7f); }
                if ((OnGround || softLanding && letDown) && lift <= 0f) { climb = 0f; land = true; holdAlt = float.NaN; push = Vector3.zero; turn = 0f; }
            }
            if (softLanding)
            {
                MeasureGap(up); LetDown(land, climb, vs, hv, dt); if (climb < 0f) climb = Mathf.Max(climb, -Mathf.Min(8f, .32f + Mathf.Max(0f, Gap) * .4f)); float under = Mathf.InverseLerp(1f, 9f, Gap);
                if (land || climb < -.1f) push = Vector3.ClampMagnitude(push, Mathf.Lerp(1.1f, most, under)); if (letDown) { push *= 1f - settle; turn *= 1f - settle; if (wheelsDown == 0) climb = Mathf.Min(climb, -.3f); }
                if (sling != null && sling.Weight > 0f) push = Vector3.ClampMagnitude(push, g0 * .21f) + Vector3.ClampMagnitude(sling.Swing * .45f, 1.6f);      // gently with a load, and after it when it swings
            }
            else if (climb < 0f) climb = Mathf.Max(climb, -Mathf.Max(1.4f, vessel.heightFromTerrain > 0 ? ((float)vessel.heightFromTerrain - 1.5f) * .55f : 5f));

            bool flat = softLanding ? letDown && settle >= 1f : OnGround && land && climb <= 0f; Lift = 0f; float carry = softLanding ? 1f - settle : 1f;
            if (Rotor != null && rpm > .05f && !flat)
            {
                float whole = RotorHealth, power = maxLift * air * rpm * rpm * Mathf.Lerp(.5f, 1f, whole * 1.4f); if (!running) power *= .62f;
                float want = Mathf.Max(0f, g0 + Mathf.Clamp((climb - vs) * 2.4f, -7f, 9f)); Vector3 n = up * Mathf.Max(want, 2f) + push; if (softLanding && letDown && groundUp != Vector3.zero) n = Vector3.Slerp(n.normalized, groundUp, settle) * n.magnitude; float tilt = Vector3.Angle(up, n); if (tilt > lean + 8f) n = Vector3.RotateTowards(up, n, (lean + 8f) * Mathf.Deg2Rad, 0f); n.Normalize();
                Lift = Mathf.Clamp(mass * want / Mathf.Max(.55f, Vector3.Dot(U, up)) * carry, 0f, power);
                part.rb.AddForceAtPosition(U * Lift, vessel.CoM);
                Steer(U, n, turn, rpm * rpm * (softLanding ? Mathf.Lerp(1f, .25f, settle) : OnGround ? .5f : 1f), whole, up);
            }
            else if (Rotor == null && !OnGround && rpm > .1f) part.rb.AddTorque(U * (float)vessel.MOI.z * 3f * rpm);        // head gone: the body winds itself up
            if (vessel.atmDensity > 0) part.rb.AddForceAtPosition(Drag(vel) * (mass * air), vessel.CoM);
            cone = Mathf.MoveTowards(cone, Mathf.Clamp01(Lift / maxLift) * 5f, 10f * dt);
            Wheels(up); if (Rotor != null && rpm > .35f && fold < .02f) Strike(U);
        }
        [System.NonSerialized] public float testLift;       // for tests: stands in for the throttle keys

        Vector3 Drag(Vector3 v)
        {
            float a = Vector3.Dot(v, Ahead), s = Vector3.Dot(v, Right), u = Vector3.Dot(v, Up);
            return -(Ahead * (a * Mathf.Abs(a) * dragAhead) + Right * (s * Mathf.Abs(s) * dragSide) + Up * (u * Mathf.Abs(u) * dragUp)) - v * .012f;
        }

        void Steer(Vector3 U, Vector3 n, float turn, float grip, float whole, Vector3 up)
        {
            Vector3 axis = Vector3.Cross(U, n); float sin = axis.magnitude, ang = Mathf.Atan2(sin, Vector3.Dot(U, n)); Vector3 rate = sin > 1e-4f ? axis / sin * Mathf.Min(ang * 4.5f, 1.7f) : Vector3.zero;
            float body = BodyHealth; if (body < .30f) turn = Mathf.Lerp(3.2f, turn, body / .30f);                       // shot-up tail: it no longer holds the nose
            if (whole < .5f) rate += (Right * Mathf.Sin(Time.fixedTime * 23f) + Ahead * Mathf.Cos(Time.fixedTime * 19f)) * (.5f - whole) * .9f;     // out-of-balance rotor shakes
            rate += U * turn; Vector3 w = part.rb.angularVelocity, acc = (rate - w) * 7f; var rt = vessel.ReferenceTransform; Vector3 l = Quaternion.Inverse(rt.rotation) * acc;
            l.x = Mathf.Clamp(l.x, -5f, 5f); l.y = Mathf.Clamp(l.y, -7f, 7f); l.z = Mathf.Clamp(l.z, -3.5f, 3.5f); Vector3 I = vessel.MOI; float m = (float)vessel.totalMass; if (I.x < m * .5f) I = new Vector3(m * 6f, m * 1f, m * 6f);
            part.rb.AddTorque(rt.rotation * Vector3.Scale(l, I) * grip);
        }

        void Engine(float dt, float vs)
        {
            if (running)
            {
                float burn = Mathf.Lerp(burnIdle, burnFull, Mathf.Clamp01(Lift / maxLift * 1.6f)) * dt; double got = CheatOptions.InfinitePropellant ? burn : part.RequestResource(fuel, (double)burn);
                if (got < burn * .1f) { running = false; Labels(); ScreenMessages.PostScreenMessage(vessel.vesselName + " is out of fuel", 4f, ScreenMessageStyle.UPPER_CENTER); }
                else part.RequestResource("ElectricCharge", -(double)(chargeRate * dt));
            }
            float target = running && Rotor != null && fold < .02f ? 1f : 0f;
            if (target == 0f && !OnGround && Rotor != null) target = Mathf.Clamp(-vs / 13f, 0f, .95f);        // falling air keeps the blades turning
            rpm = Mathf.MoveTowards(rpm, target, dt / (target > rpm ? spoolTime : spoolTime * 1.8f));
        }

        // ---- weapon bays ----
        bool MissileChosen => wm != null && wm.selectedWeapon != null && wm.selectedWeapon.GetWeaponClass() == WeaponClasses.Missile;
        void Bays(float dt)
        {
            if (Time.time > nextLook || part.children.Count != hungCount) { nextLook = Time.time + 1f; hungCount = part.children.Count; LookForMissiles(); }
            bool want = bayHeld || (Ordered ? orderBay : MissileChosen && !(wm.guardMode && wm.currentTarget == null)); bay = Mathf.MoveTowards(bay, want ? 1f : 0f, dt / .8f);
            foreach (var h in hung) if (h.p != null && h.p.vessel == vessel) h.p.ShieldedFromAirstream = bay < .97f;
        }
        void LookForMissiles()
        {
            for (int i = hung.Count - 1; i >= 0; i--) if (hung[i].p == null || hung[i].p.vessel != vessel || hung[i].ml == null || hung[i].ml.HasFired) { if (hung[i].model != null) { hung[i].model.localPosition = hung[i].pos0; hung[i].model.localRotation = hung[i].rot0; } hung.RemoveAt(i); }
            foreach (var c in part.children)
            {
                if (c == null || hung.Exists(h => h.p == c)) continue; var ml = c.FindModuleImplementing<MissileLauncher>(); var m = c.transform.Find("model"); if (ml == null || m == null || ml.HasFired) continue;
                hung.Add(new Hung { p = c, ml = ml, model = m, right = part.transform.InverseTransformPoint(c.transform.position).x > 0f, pos0 = m.localPosition, rot0 = m.localRotation });
            }
        }
        public int MissilesLeft { get { int n = 0; foreach (var h in hung) if (h.p != null && h.p.vessel == vessel && !h.ml.HasFired) n++; return n; } }

        // ---- ground ----
        void Wheels(Vector3 up)
        {
            Vector3 U = Up, ahead = Ahead; int down = 0; float each = (float)(vessel.totalMass * vessel.gravityMultiplier) / 3f + .001f, k = each * 9.81f / sag, damp = 2f * .5f * Mathf.Sqrt(k * each), gk = each * 9.81f / .04f, gd = 1.1f * Mathf.Sqrt(gk * each); bool parked = !running || vessel.ActionGroups[KSPActionGroup.Brakes] || rpm < .8f || softLanding && letDown && settle > .5f; Vector3 pa = default, pb = default, pc = default;
            foreach (var l in legs)
            {
                l.down = false; float dt = Time.fixedDeltaTime;
                if (gear < .95f) { l.grip = Vector3.zero; l.ride = 0f; continue; }
                Vector3 from = part.transform.TransformPoint(l.hub) + U * 1.1f; float reach = 1.1f + sag + l.radius;
                if (!Find(from, -U, reach, out var hit)) { l.ride = Mathf.MoveTowards(l.ride, -sag, dt); l.grip = Vector3.zero; continue; }
                l.down = true; if (down == 0) pa = hit.point; else if (down == 1) pb = hit.point; else pc = hit.point; down++; float squash = reach - hit.distance; l.ride = Mathf.Clamp(squash - sag, -sag, bump); var body = hit.rigidbody;
                Vector3 vel = part.rb.GetPointVelocity(hit.point) + (Vector3)Krakensbane.GetFrameVelocity() - (body != null ? body.GetPointVelocity(hit.point) + (Vector3)Krakensbane.GetFrameVelocity() : Vector3.zero);
                float into = Mathf.Max(0f, squash - sag - bump * .85f), load = k * Mathf.Min(squash, sag + bump) - damp * Vector3.Dot(vel, U) + k * 5f * Mathf.Min(into, bump); load = Mathf.Clamp(load, 0f, each * 9.81f * (into > bump * 1.5f ? 1.7f : 9f));      // put down with its wheels in the ground, it rises gently
                Vector3 n = Vector3.Dot(hit.normal, U) < .3f ? U : hit.normal, f = Vector3.ProjectOnPlane(ahead, n).normalized, slip = Vector3.ProjectOnPlane(vel, n); l.roll = Vector3.Dot(slip, f); if (!parked) slip -= f * (l.roll * .96f);
                l.grip = Vector3.ProjectOnPlane(l.grip, n) + slip * dt; if (!parked) l.grip -= Vector3.Project(l.grip, f); Vector3 p = -(l.grip * gk + slip * gd); float limit = load * .9f; if (p.magnitude > limit) { p = p.normalized * limit; l.grip = -p / gk; }
                part.rb.AddForceAtPosition(U * load + p, hit.point); if (body != null && !body.isKinematic) body.AddForceAtPosition(-(U * load + p), hit.point);
            }
            wheelsDown = down; if (down >= 3) { groundUp = Vector3.Cross(pb - pa, pc - pa).normalized; if (Vector3.Dot(groundUp, up) < 0f) groundUp = -groundUp; if (Vector3.Angle(groundUp, up) > 15f) groundUp = Vector3.zero; } else if (down == 0) groundUp = Vector3.zero;
            OnGround = down > 0 || vessel.Landed && vessel.srfSpeed < .5 && vessel.heightFromTerrain < 3; Touch(down > 0);
        }
        bool Find(Vector3 from, Vector3 dir, float reach, out RaycastHit best)
        {
            best = default; float near = float.MaxValue; int n = Physics.RaycastNonAlloc(from, dir, hits, reach, Ground, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) { if (hits[i].distance >= near) continue; var rb = hits[i].rigidbody; if (rb != null && Own(rb)) continue; best = hits[i]; near = hits[i].distance; }
            return near < float.MaxValue;
        }
        bool Own(Rigidbody rb) { if (rb == part.rb) return true; var p = rb.GetComponent<Part>(); return p != null && p.vessel == vessel; }
        /// <summary>Rays are not collisions, so tell KSP the part is standing on something.</summary>
        void Touch(bool on)
        {
            if (on) { part.GroundContact = true; if (!vessel.GroundContacts.Contains(part)) vessel.GroundContacts.Add(part); } else if (contact) { part.GroundContact = false; vessel.GroundContacts.Remove(part); }
            if (on ? !vessel.Landed : contact) vessel.checkLanded(); contact = on;
        }

        /// <summary>Blades that touch a hill or a building are gone.</summary>
        void Strike(Vector3 U)
        {
            Vector3 hub = onePart && head != null ? head.position : Rotor.transform.TransformPoint(new Vector3(0f, .13f, 0f));
            for (int i = 0; i < 3; i++)
            {
                Vector3 dir = Quaternion.AngleAxis(Time.fixedTime * 1777f % 360f + 120f * i, U) * Vector3.ProjectOnPlane(Ahead, U).normalized;
                if (!Find(hub + dir * .6f, dir, radius * .96f - .6f, out var hit) || hit.rigidbody != null && hit.rigidbody.GetComponent<MissileLauncher>() != null) continue;
                FlightLogger.fetch?.LogEvent($"{vessel.vesselName}'s rotor blades struck something"); if (vessel.isActiveVessel) ScreenMessages.PostScreenMessage("Rotor strike!", 4f, ScreenMessageStyle.UPPER_CENTER);
                if (onePart) { rotorGone = true; Rotor = null; rotorSeen = null; FXMonger.Explode(part, hit.point, .4); if (head != null) head.gameObject.SetActive(false); if (disc != null) Destroy(disc.gameObject); return; }
                lost = Rotor; Rotor = null; lost.explode(); return;
            }
        }

        // ---- looks ----
        void MakeDisc(Transform r)
        {
            if (disc != null) Destroy(disc.gameObject); const int N = 48; var mesh = new Mesh(); var v = new Vector3[N * 2]; var t = new int[N * 12]; var c = new Color[N * 2]; var uv = new Vector2[N * 2];
            for (int i = 0; i < N; i++) { float a = 2f * Mathf.PI * i / N; Vector3 d = new(Mathf.Sin(a), 0, Mathf.Cos(a)); v[2 * i] = d * .9f + Vector3.up * .14f; v[2 * i + 1] = d * radius + Vector3.up * .20f; c[2 * i] = new Color(1, 1, 1, .9f); c[2 * i + 1] = new Color(1, 1, 1, .45f); int j = (i + 1) % N, o = i * 12; int p = 2 * i, q = 2 * i + 1, s = 2 * j, u = 2 * j + 1; t[o] = p; t[o + 1] = q; t[o + 2] = u; t[o + 3] = p; t[o + 4] = u; t[o + 5] = s; t[o + 6] = p; t[o + 7] = u; t[o + 8] = q; t[o + 9] = p; t[o + 10] = s; t[o + 11] = u; }
            mesh.vertices = v; mesh.colors = c; mesh.uv = uv; mesh.triangles = t; mesh.RecalculateBounds(); discMat ??= new Material(Shader.Find("Legacy Shaders/Particles/Alpha Blended") ?? Shader.Find("KSP/Particles/Alpha Blended")) { mainTexture = Texture2D.whiteTexture };
            var go = new GameObject("ELE_RotorBlur"); go.transform.SetParent(r, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; disc = go.AddComponent<MeshRenderer>(); disc.sharedMaterial = discMat; disc.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; disc.receiveShadows = false; disc.enabled = false;
        }

        void Pose()
        {
            float g = Mathf.SmoothStep(0f, 1f, 1f - gear), b = Mathf.SmoothStep(0f, 1f, HighLogic.LoadedSceneIsEditor ? 1f : bay);
            foreach (var l in legs)
            {
                l.t.localRotation = l.rest * Quaternion.Slerp(Quaternion.identity, l.stowed, g); l.t.position = part.transform.TransformPoint(l.home + new Vector3(0, 0, -l.ride * (1f - g))); bool show = gear > .03f; if (l.t.gameObject.activeSelf != show) l.t.gameObject.SetActive(show);
                l.wheel.localRotation = Quaternion.AngleAxis(l.turn, Vector3.right);
            }
            if (doorR != null) doorR.localRotation = doorR0 * Quaternion.AngleAxis(bayAngle * b, Vector3.forward); if (doorL != null) doorL.localRotation = doorL0 * Quaternion.AngleAxis(-bayAngle * b, Vector3.forward);
            if (HighLogic.LoadedSceneIsFlight) foreach (var h in hung)       // stores ride in on the doors; their real place is with the doors open, ready to fire
            {
                if (h.p == null || h.model == null || h.p.vessel != vessel || h.ml.HasFired) continue; var hinge = h.right ? doorR : doorL; if (hinge == null) continue; h.model.localPosition = h.pos0; h.model.localRotation = h.rot0;
                if (b > .999f) continue; var q = Quaternion.AngleAxis((h.right ? -1f : 1f) * bayAngle * (1f - b), Ahead); h.model.position = hinge.position + q * (h.model.position - hinge.position); h.model.rotation = q * h.model.rotation;
            }
        }

        void LateUpdate()
        {
            if (HighLogic.LoadedSceneIsEditor) { FindRotor(); fold = Mathf.MoveTowards(fold, folded ? 1f : 0f, Time.deltaTime / 2f); gear = Mathf.MoveTowards(gear, gearDown ? 1f : 0f, Time.deltaTime / 2f); Pose(); Blades(); return; }
            if (!HighLogic.LoadedSceneIsFlight || vessel == null) return; float dt = Time.deltaTime;
            spin = Mathf.Repeat(spin + rpm * headSpeed * dt, 360f); fanSpin = Mathf.Repeat(fanSpin + rpm * fanSpeed * dt, 360f); foreach (var l in legs) l.turn = Mathf.Repeat(l.turn + (l.down ? l.roll : 0f) / l.radius * Mathf.Rad2Deg * dt, 360f);
            bool firing = gun != null && Time.time - gun.timeFired < .15f && gun.timeFired > 0f; barrelTurn = Mathf.MoveTowards(barrelTurn, firing ? 1300f : 0f, 2600f * dt); barrelSpin = Mathf.Repeat(barrelSpin + barrelTurn * dt, 360f);
            if (fan != null) fan.localRotation = fan0 * Quaternion.AngleAxis(fanSpin, Vector3.right); if (barrels != null) barrels.localRotation = barrels0 * Quaternion.AngleAxis(barrelSpin, Vector3.forward);
            Pose(); Blades(); Noise(); Wash();
            if (disc != null) { float a = Mathf.InverseLerp(.35f, 1f, rpm) * .18f; disc.enabled = a > .01f && Rotor != null; disc.sharedMaterial.SetColor("_TintColor", new Color(.10f, .11f, .12f, a)); }
        }
        void Blades()
        {
            if (Rotor == null || head == null) return; head.localRotation = Quaternion.AngleAxis(spin * (1f - fold), Vector3.up); if (rpm <= 0f && fold > 0f) spin = Mathf.MoveTowardsAngle(spin, 0f, 60f * Time.deltaTime);
            for (int i = 0; i < blades.Length; i++) { if (blades[i] == null) continue; float d = Mathf.Repeat(180f - 360f / blades.Length * i + 180f, 360f) - 180f; blades[i].localRotation = bladeRest[i] * Quaternion.AngleAxis(-d * .955f * Mathf.SmoothStep(0f, 1f, fold), Vector3.up) * Quaternion.AngleAxis(-cone, Vector3.right); }
        }
        void Noise()
        {
            if (chop == null || turbine == null) return; bool play = rpm > .03f && !FlightDriver.Pause; if (play != chop.isPlaying) { if (play) { chop.Play(); turbine.Play(); } else { chop.Stop(); turbine.Stop(); } } if (!play) return;
            bool inside = CameraManager.Instance != null && CameraManager.Instance.currentCameraMode == CameraManager.CameraMode.IVA && vessel.isActiveVessel; float q = inside ? .4f : 1f, load = Lift / maxLift;
            chop.volume = GameSettings.SHIP_VOLUME * q * Mathf.Clamp01(rpm * (.45f + load * .9f)); chop.pitch = Mathf.Lerp(.35f, 1f, rpm) + load * .06f; turbine.volume = GameSettings.SHIP_VOLUME * q * .16f * rpm; turbine.pitch = Mathf.Lerp(.4f, 1.05f, rpm);
        }
        void Wash()
        {
            float h = (float)vessel.heightFromTerrain; if (vessel.packed || rpm < .7f || h < 0f || h > 16f || Lift < 5f) return;
            if (dust == null) dust = ModuleELEMuzzle.Dust(); Vector3 up = vessel.upAxis; int n = Random.value < Mathf.InverseLerp(16f, 5f, h) * Time.deltaTime * 60f ? 2 : 0;
            for (int i = 0; i < n; i++) { Vector3 d = Quaternion.AngleAxis(Random.value * 360f, up) * Vector3.ProjectOnPlane(Ahead, up).normalized; if (!Physics.Raycast(vessel.CoM + d * (radius * 1.1f), -up, out var hit, 24f, 1 << 15)) return; dust.transform.SetPositionAndRotation(hit.point + up * .2f, Quaternion.LookRotation(d + up * .25f)); dust.Emit(2); }
        }
    }

    /// <summary>The chin gun, laid from the front seat the same way as the tank's, without the tank's own switches.</summary>
    public class ModuleELEChinGun : ModuleELETank
    {
        public override void OnStart(StartState state) { base.OnStart(state); foreach (var n in new[] { "Swap", "Demo", "Smoke" }) { Events[n].guiActive = Events[n].guiActiveEditor = false; Events[n].active = false; } foreach (var n in new[] { "SwapAction", "SmokeAction" }) Actions[n].active = false; }
    }

    /// <summary>The cockpit: both sticks move, and the desks have the pilot's and gunner's switches.</summary>
    public class InternalELEGunship : InternalELETank
    {
        Transform a, b; Quaternion ra, rb; bool looked;
        protected override void Extra()
        {
            if (!looked) { looked = true; a = internalProp.FindModelTransform("stickP"); b = internalProp.FindModelTransform("stickG"); if (a != null) ra = a.localRotation; if (b != null) rb = b.localRotation; }
            if (vessel == null) return; var c = vessel.ctrlState; var q = Quaternion.Euler(-c.pitch * 14f, 0f, -c.yaw * 14f); if (a != null) a.localRotation = Quaternion.Slerp(a.localRotation, ra * q, 10f * Time.deltaTime); if (b != null) b.localRotation = Quaternion.Slerp(b.localRotation, rb * q, 10f * Time.deltaTime);
        }
    }
}
