using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using BDArmory.Control;
using BDArmory.Radar;
using BDArmory.Targeting;
using BDArmory.UI;
using BDArmory.Weapons;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Ballast tanks and leaks of one submarine section. The hull shape itself is floated by ModuleELEShipHull, above and under water;
    /// this only adds the weight of the water that has been let in, so the boat dives, trims and sinks by real weight.
    /// </summary>
    public class ModuleELEBallast : PartModule, IPartMassModifier
    {
        [KSPField] public float volume = 0f;           // tonnes of water the closed section pushes aside; 0 = read from the hull frames
        [KSPField] public float room = 0.45f;          // share of the volume that can flood before the section is full
        [KSPField(isPersistant = true)] public float water;        // tonnes in the ballast tanks
        [KSPField(isPersistant = true)] public float leak;         // tonnes that came in through damage
        [KSPField(isPersistant = true)] public float hole;         // tonnes a second at ten metres depth
        [KSPField(guiActive = true, guiName = "Ballast")] public string status = "";
        public float Volume { get; private set; }
        public float Plan { get; private set; }        // square metres seen from above
        double worst = -1;

        public float GetModuleMass(float def, ModifierStagingSituation s) => HighLogic.LoadedSceneIsFlight ? water + leak : 0f;
        public ModifierChangeWhen GetModuleMassChangeWhen() => ModifierChangeWhen.CONSTANTLY;

        public override void OnStart(StartState state) { float v = FromFrames(part.FindModuleImplementing<ModuleELEShipHull>()?.frames, out float a); Plan = a; Volume = volume > 0 ? volume : v; }
        static float FromFrames(string s, out float area)
        {
            area = 0; if (string.IsNullOrEmpty(s)) return 0; float P(string q) => float.Parse(q, CultureInfo.InvariantCulture); float v = 0, y0 = 0, a0 = 0, plan = 0; bool any = false;
            foreach (var f in s.Split('|').Where(q => q.Contains(':')).Select(q => q.Split(':')).OrderBy(q => P(q[0])))
            {
                var pt = f[1].Split(';').Select(q => q.Split(',')).Select(q => new Vector2(P(q[0]), P(q[1]))).ToArray(); float y = P(f[0]), a = 0;
                for (int i = 1; i < pt.Length; i++) a += (pt[i].x + pt[i - 1].x) * Mathf.Abs(pt[i].y - pt[i - 1].y);
                if (any) { v += (a + a0) * 0.5f * (y - y0); plan += 2f * pt.Max(q => q.x) * (y - y0); } y0 = y; a0 = a; any = true;
            }
            area = plan; return v;
        }
        /// <summary>A hit opens a hole; the deeper the boat, the faster the water comes in.</summary>
        public void Step(float depth, float pumps, float dt)
        {
            var hp = part.FindModuleImplementing<BDArmory.Damage.HitpointTracker>();
            if (hp != null && hp.maxHitPoints > 0)
            {
                double now = hp.Hitpoints / hp.maxHitPoints; if (worst < 0 || now > worst) worst = now;
                if (now < worst - 0.03) { hole += (float)(worst - now) * Volume * 0.012f; worst = now; }
            }
            if (hole > 0 && depth > 0) leak = Mathf.Min(Volume * room, leak + hole * Mathf.Sqrt(depth / 10f) * dt);
            if (leak > 0) leak = Mathf.Max(0, leak - pumps * dt);
            if (Time.frameCount % 15 == 0) status = $"{water:F0} t" + (leak > 0.5f ? $", FLOODING {leak:F0} t" : "");
        }
        [KSPEvent(guiActive = true, guiName = "Plug the leak", guiActiveUnfocused = true, unfocusedRange = 6f)]
        public void Plug() { hole = Mathf.Max(0, hole * 0.35f - 0.02f); }
    }

    /// <summary>The boat's brain: dives, holds depth, trims, blows tanks, and knows how much noise she makes.</summary>
    public class ModuleELESubControl : PartModule
    {
        [KSPField(isPersistant = true, guiActive = true, guiName = "Ordered depth", guiUnits = " m"), UI_FloatRange(minValue = 0, maxValue = 400, stepIncrement = 5, scene = UI_Scene.Flight)] public float order;
        [KSPField(isPersistant = true, guiActive = true, guiName = "Running"), UI_Toggle(disabledText = "Normal", enabledText = "Silent", scene = UI_Scene.Flight)] public bool silent;
        [KSPField(guiActive = true, guiName = "Depth")] public string depthText = "";
        [KSPField(guiActive = true, guiName = "Noise")] public string noiseText = "";
        [KSPField] public float deckDepth = 0f;        // depth of this part's middle when she floats with empty tanks
        [KSPField] public float periscopeDepth = 14f, testDepth = 350f, crushDepth = 480f;
        [KSPField] public float planeArea = 16f, planeArm = 26f, maxTilt = 16f;
        [KSPField] public float tankShare = 0.20f;     // main tanks, share of the closed volume
        [KSPField] public float quiet = 1f;            // noise of this class; smaller is quieter
        [KSPField] public float layer = 95f;           // depth of the cold layer that bends sound away

        List<ModuleELEBallast> tanks = new(); float trim, hover, pump, pitchIn, creak; bool blowing; Transform[] planes; float[] planeNow; float shownYaw;
        public float Depth { get; private set; }
        public float Noise { get; private set; } = 0.3f;
        public float Planes => pitchIn; public float Pump => pump; public bool Blowing => blowing;
        public bool Dived => Depth > periscopeDepth * 0.6f;
        public static readonly Dictionary<Vessel, ModuleELESubControl> Boats = new();
        /// <summary>More water in through the holes than she could ever pump out of her tanks.</summary>
        public bool Lost { get; private set; }
        public static ModuleELESubControl Of(Vessel v) => v != null && Boats.TryGetValue(v, out var c) && c != null && c.vessel == v ? c : null;

        public override void OnStart(StartState state)
        {
            if (!HighLogic.LoadedSceneIsFlight) return;
            Find(); GameEvents.onVesselWasModified.Add(Changed); Boats[vessel] = this;
        }
        /// <summary>The pilot's hand on the dive stick, 0 when nobody touches it.</summary>
        public float Hand => Time.fixedTime - stickAt < 0.1f && Mathf.Abs(stick) >= 0.05f ? stick : 0f;
        Vessel listening; float stick, stickAt = -9;
        void Stick(FlightCtrlState s) { stick = s.pitch; stickAt = Time.fixedTime; }   // what the pilot asks, before SAS adds its own
        void Deaf() { if (listening != null) listening.OnPreAutopilotUpdate -= Stick; listening = null; }
        void OnDestroy() { Deaf(); GameEvents.onVesselWasModified.Remove(Changed); foreach (var k in Boats.Where(q => q.Value == this || q.Key == null).Select(q => q.Key).ToArray()) Boats.Remove(k); }
        void Changed(Vessel v) { if (v == vessel) Find(); }
        void Find()
        {
            tanks = vessel.FindPartModulesImplementing<ModuleELEBallast>(); Boats[vessel] = this;
            planes = vessel.parts.SelectMany(p => p.FindModelComponents<Transform>()).Where(t => t.name.StartsWith("plane")).ToArray(); planeNow = new float[planes.Length];
        }

        [KSPEvent(guiActive = true, guiName = "Dive")] public void Dive() { order = Mathf.Max(order, 60f); blowing = false; Klaxon(); }
        [KSPEvent(guiActive = true, guiName = "Periscope depth")] public void Scope() { order = periscopeDepth; blowing = false; }
        [KSPEvent(guiActive = true, guiName = "Surface")] public void Surface() { order = 0f; }
        [KSPEvent(guiActive = true, guiName = "EMERGENCY BLOW")] public void Blow() { order = 0f; blowing = true; ScreenMessages.PostScreenMessage("Emergency blow", 3f, ScreenMessageStyle.UPPER_CENTER); }
        [KSPAction("Dive")] public void DiveA(KSPActionParam p) => Dive();
        [KSPAction("Periscope depth")] public void ScopeA(KSPActionParam p) => Scope();
        [KSPAction("Surface")] public void SurfaceA(KSPActionParam p) => Surface();
        [KSPAction("Emergency blow")] public void BlowA(KSPActionParam p) => Blow();
        [KSPAction("Silent running")] public void SilentA(KSPActionParam p) => silent = !silent;
        void OnEnable() { TimingManager.FixedUpdateAdd(TimingManager.TimingStage.BetterLateThanNever, Glide); }
        void OnDisable() { TimingManager.FixedUpdateRemove(TimingManager.TimingStage.BetterLateThanNever, Glide); }
        /// <summary>The game drags slow parts in water as if through syrup. The hull has its own water resistance, so that one is taken off.</summary>
        void Glide()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed) return;
            foreach (var p in vessel.parts) if (p.rb != null && p.WaterContact) { p.rb.drag = 0f; p.rb.angularDrag = 0.15f; }
        }
        void Klaxon() { var b = vessel.FindPartModuleImplementing<ModuleELEBattleStations>(); if (b != null) b.Horn("ELE_Dive"); }

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed || part.rb == null || !vessel.mainBody.ocean) return;
            if (vessel.altitude > 200 || tanks.Count == 0) return;
            float dt = Time.fixedDeltaTime, rho = (float)vessel.mainBody.oceanDensity; var body = vessel.mainBody; Vector3 up = vessel.upAxis, fwd = part.transform.up;
            Depth = (float)(body.Radius - ((Vector3d)part.transform.position - body.position).magnitude);
            float vs = -(float)vessel.verticalSpeed, speed = Vector3.Dot(vessel.srf_velocity, fwd), pitch = Mathf.Asin(Mathf.Clamp(Vector3.Dot(fwd, up), -1, 1)) * Mathf.Rad2Deg;

            // orders: the player's own pitch keys win, then BDArmory's submarine pilot, then the ordered depth
            var ai = vessel.FindPartModuleImplementing<BDModuleSurfaceAI>(); bool robot = ai != null && ai.pilotEnabled;
            if (robot) order = Mathf.Clamp(Mathf.Abs(ai.CombatAltitude), periscopeDepth, testDepth);
            if (listening != vessel) { Deaf(); listening = vessel; vessel.OnPreAutopilotUpdate += Stick; }
            float hand = !robot && vessel.isActiveVessel && Time.fixedTime - stickAt < 0.1f ? stick : 0f; if (Mathf.Abs(hand) < 0.05f) hand = 0;
            if (hand != 0) { order = Mathf.Clamp(Mathf.Round(Depth), 0, crushDepth); if (order < 4f && hand > 0) order = 0; }
            float bottom = (float)-body.TerrainAltitude(vessel.latitude, vessel.longitude, true) - 22f, goal = Mathf.Min(order, Mathf.Max(periscopeDepth, bottom)); bool top = order < 3f && hand >= 0;
            float wantDown = top ? -2.5f : hand != 0 ? -hand * Mathf.Max(1.5f, Mathf.Abs(speed) * 0.25f) : Mathf.Clamp((goal - Depth) * 0.07f, -3.2f, 3.2f);

            // tanks: neutral weight is the closed volume minus everything aboard; hovering adds or pumps out a little
            float vol = 0, have = 0, wet = 0; foreach (var t in tanks) { vol += t.Volume; have += t.water; wet += t.leak; } Lost = wet > 0.16f * vol;
            float dry = wet; foreach (var q0 in vessel.parts) dry += (q0.FindModuleImplementing<ModuleELEBallast>() != null ? q0.prefabMass : q0.mass) + q0.GetResourceMass();   // everything aboard except the ballast itself
            float neutral = vol * rho - dry, main = vol * tankShare;
            hover = Mathf.Clamp(hover + (wantDown - vs) * vol * 0.0009f * dt, -vol * 0.022f, vol * 0.022f);
            float fill = top ? 0f : Mathf.Clamp(neutral + hover + (wantDown - vs) * vol * 0.006f, 0, main), rate = vol * (blowing ? 0.035f : top ? 0.012f : Mathf.Abs(fill - have) > vol * 0.03f ? 0.013f : 0.0045f);
            if (top || Depth < periscopeDepth * 0.5f) hover = 0; if (blowing && Depth < 2f) blowing = false;
            float next = Mathf.MoveTowards(have, fill, rate * dt); pump = next - have;

            // trim: water moves between the ends to keep the ordered angle, planes do it once she moves
            float wantTilt = top ? Mathf.Clamp(Depth * 0.8f, 0, 10f) * Mathf.Clamp01((Depth - deckDepth - 1.5f) / 5f) : Mathf.Clamp(-wantDown * Mathf.Rad2Deg / Mathf.Max(3f, Mathf.Abs(speed)) * 0.8f, -maxTilt, maxTilt) * Mathf.Clamp01(Mathf.Abs(speed) / 4f), dTilt = -Vector3.Dot(part.rb.angularVelocity, Vector3.Cross(fwd, up).normalized) * -Mathf.Rad2Deg;
            float err = wantTilt - pitch; trim = Mathf.Clamp(trim + err * 0.004f * dt, -0.35f, 0.35f);
            Vector3 mid = part.transform.position; float half = 1f; foreach (var t in tanks) half = Mathf.Max(half, Mathf.Abs(Vector3.Dot(t.part.transform.position - mid, fwd)));
            float Part(ModuleELEBallast t) => t.Volume * Mathf.Max(0, 1f - Vector3.Dot(t.part.transform.position - mid, fwd) / half * trim); float sum = 0; foreach (var t in tanks) sum += Part(t); if (sum < 1f) sum = 1f;   // moving water must not make or lose any
            foreach (var t in tanks)
            {
                       // nose up = water aft
                t.water = Mathf.Max(0, Mathf.MoveTowards(t.water, next * Part(t) / sum, vol * 0.02f * dt)); t.Step(Depth, vol * 0.0009f * (silent ? 0.3f : 1f), dt);
            }
            pitchIn = Mathf.MoveTowards(pitchIn, Mathf.Clamp(err * 0.11f - dTilt * 0.10f, -1, 1), 1.6f * dt);
            float under = Mathf.Clamp01((Depth + 2f) / 4f), q = 0.5f * rho * speed * speed * planeArea * under;
            if (q > 0.01f)
            {
                Vector3 side = Vector3.Cross(up, fwd).normalized, lift = Vector3.Cross(fwd, side).normalized * (q * pitchIn * Mathf.Sign(speed));
                part.rb.AddForceAtPosition(lift, mid + fwd * planeArm, ForceMode.Force); part.rb.AddForceAtPosition(-lift, mid - fwd * planeArm, ForceMode.Force);
                // the sail and planes keep her upright in turns
                float roll = Vector3.Dot(part.transform.right, up); part.rb.AddTorque(fwd * (-roll * q * 2.2f - Vector3.Dot(part.rb.angularVelocity, fwd) * vol * rho * 1.5f), ForceMode.Force);
            }

            // The hull module damps every rise and fall as if the boat were making waves. Deep down there are none: she slides along her own axis,
            // so take that back and resist only the flow across the hull.
            Vector3 still = (Vector3)vessel.srf_velocity - vessel.rb_velocity;
            if (under > 0) foreach (var t in tanks)
            {
                var rb = t.part.rb; if (rb == null) continue; Vector3 vel = rb.velocity + still, n = -t.part.transform.forward; float vu = Vector3.Dot(vel, up), vn = Vector3.Dot(vel, n);
                rb.AddForce((up * (vu * (3.2f + 0.6f * Mathf.Abs(vu))) - n * (vn * (0.7f + 0.6f * Mathf.Abs(vn)))) * (rho * t.Plan * under), ForceMode.Force);
            }

            // noise: machinery, flow, and bubbles at the propeller, which deep water holds back
            float v = Mathf.Abs(speed), cav = 7f + Mathf.Sqrt(Mathf.Max(0, Depth)) * 0.75f;
            Noise = quiet * ((silent ? 0.12f : 0.30f) + v * v * 0.006f + (v > cav ? (v - cav) * 0.8f : 0f) + (Mathf.Abs(pump) > rate * dt * 0.6f ? 0.25f : 0f) + (blowing ? 4f : 0f));
            if (Depth > testDepth && Time.time > creak) { creak = Time.time + 5f; ScreenMessages.PostScreenMessage($"Below test depth ({testDepth:F0} m)", 4f, ScreenMessageStyle.UPPER_CENTER); }
            if (Depth > crushDepth) { float k = (Depth - crushDepth) / 40f; foreach (var t in tanks) t.hole = Mathf.Max(t.hole, t.Volume * 0.004f * k); if (Depth > crushDepth * 1.25f) { ScreenMessages.PostScreenMessage("The hull is crushed", 5f, ScreenMessageStyle.UPPER_CENTER); foreach (var t in tanks.ToArray()) if (t != null && t.part != null) t.part.explode(); } }
            if (Time.frameCount % 10 == 0)
            {
                depthText = $"{Mathf.Max(0, Depth):F0} m, going {(vs > 0.15f ? "down" : vs < -0.15f ? "up" : "level")}" + (wet > 1 ? $", {wet:F0} t flooded" : "");
                noiseText = (Noise < 0.35f ? "Very quiet" : Noise < 0.8f ? "Quiet" : Noise < 1.8f ? "Audible" : "LOUD") + (v > cav ? ", cavitating" : "") + (Depth > layer ? ", under the layer" : "");
            }
        }
        void Update()
        {
            if (planes == null || !HighLogic.LoadedSceneIsFlight || vessel == null) return;
            shownYaw = Mathf.MoveTowards(shownYaw, vessel.ctrlState.yaw, Time.deltaTime);
            for (int i = 0; i < planes.Length; i++)
            {
                var t = planes[i]; if (t == null) continue;
                // name: plane + letter: F forward pair, A/B/C/D the stern cross (right top, left top, right bottom, left bottom)
                char c = t.name.Length > 5 ? t.name[5] : 'F'; float a = c == 'F' ? -pitchIn : ((c == 'A' || c == 'C' ? pitchIn : -pitchIn) + (c == 'A' || c == 'B' ? -shownYaw : shownYaw)) * 0.8f;
                t.localRotation = Quaternion.Euler(Mathf.Clamp(a, -1, 1) * 24f, 0, 0);
            }
        }
    }

    /// <summary>Alarm, red light, and what the manned stations are worth.</summary>
    public class ModuleELEBattleStations : PartModule
    {
        [KSPField(isPersistant = true, guiActive = true, guiName = "Battle stations"), UI_Toggle(disabledText = "Secured", enabledText = "MANNED", scene = UI_Scene.Flight)] public bool alert;
        [KSPField(guiActive = true, guiName = "Stations")] public string status = "";
        bool shown; float look; AudioSource horn; readonly Dictionary<Light, Color> normal = new();
        /// <summary>Kerbals sitting at a post whose name holds the word.</summary>
        public int At(string word) { var m = part.internalModel; return m == null ? part.protoModuleCrew.Count / 4 : m.seats.Count(s => s.taken && s.displayseatName != null && s.displayseatName.IndexOf(word, System.StringComparison.OrdinalIgnoreCase) >= 0); }
        [KSPAction("Battle stations", KSPActionGroup.Custom01)] public void Go(KSPActionParam p) => alert = !alert;

        public void Horn(string clip)
        {
            var c = GameDatabase.Instance.GetAudioClip("BDArmoryAvionics/Sounds/" + clip); if (c == null) return;
            if (horn == null) { horn = gameObject.AddComponent<AudioSource>(); horn.spatialBlend = 0f; horn.loop = false; }
            if (vessel.isActiveVessel) horn.PlayOneShot(c, GameSettings.SHIP_VOLUME * 0.6f);
        }
        void Update()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null) return;
            if (alert != shown)
            {
                shown = alert; Horn(alert ? "ELE_General" : "ELE_Secure");
                foreach (var r in vessel.FindPartModulesImplementing<ModuleRadar>()) if (r.sonarMode == ModuleRadar.SonarModes.passive && alert && !r.radarEnabled) r.EnableRadar();
                ScreenMessages.PostScreenMessage(alert ? "Man battle stations" : "Secure from battle stations", 4f, ScreenMessageStyle.UPPER_CENTER); look = 0;
            }
            if (Time.time < look) return; look = Time.time + 0.5f;
            foreach (var l in (part.internalModel != null ? part.internalModel.GetComponentsInChildren<Light>(true) : new Light[0]).Concat(part.FindModelComponents<Light>()))
            {
                if (l == null || !(l.name.StartsWith("cabinLight") || l.name.StartsWith("holdLight"))) continue;
                if (!normal.ContainsKey(l)) normal[l] = l.color; l.color = alert ? new Color(1f, 0.16f, 0.10f) : normal[l];
            }
            status = $"{part.protoModuleCrew.Count} aboard: helm {At("Helm")}, sonar {At("Sonar")}, weapons {At("Weapon")}, engines {At("Engine")}";
        }
        /// <summary>Weapon crews work faster at their posts.</summary>
        public float LoadSpeed => 1f + 0.25f * Mathf.Min(2, At("Weapon")) + (alert ? 0.5f : 0f);
    }

    /// <summary>Bow tubes: the outer door opens, water pressure pushes the torpedo out, and the crew loads the next one from the racks.</summary>
    public class ModuleELESubTubes : PartModule
    {
        [KSPField] public int tubes = 4; [KSPField] public float reload = 40f; [KSPField] public float doorTime = 0.9f;
        [KSPField(guiActive = true, guiActiveEditor = true, guiName = "Torpedoes")] public string status = "";
        Transform[] door; float[] now, until, empty;
        /// <summary>How far along each tube's loading is, 0 to 1; below 0 when it is loaded, not being loaded, or the outer door is still open.</summary>
        public float[] Loading { get; private set; } public int Racked { get; private set; } = 99;
        readonly HashSet<MissileLauncher> waiting = new();
        public override void OnStart(StartState s) { door = Enumerable.Range(1, tubes).Select(i => part.FindModelTransform("tubeDoor" + i)).ToArray(); now = new float[tubes]; until = new float[tubes]; empty = Enumerable.Repeat(-1f, tubes).ToArray(); Loading = Enumerable.Repeat(-1f, tubes).ToArray(); }
        static readonly AccessTools.FieldRef<MissileLauncher, bool> loadingNow = AccessTools.FieldRefAccess<MissileLauncher, bool>("reloadInProgress"); static bool Busy(MissileLauncher ml) => loadingNow(ml);
        int TubeOf(Part p) { var n = part.FindAttachNodeByPart(p); return n != null && n.id.StartsWith("tube") && int.TryParse(n.id.Substring(4), out int i) ? i - 1 : -1; }
        public bool Hold(MissileLauncher ml)
        {
            int c = TubeOf(ml.part); if (c < 0 || c >= tubes) return false; until[c] = Time.time + 5f; if (now[c] > 0.98f) return false;
            if (waiting.Add(ml)) StartCoroutine(Fire(ml, c)); return true;
        }
        IEnumerator Fire(MissileLauncher ml, int c) { while (now[c] < 0.98f) yield return new WaitForFixedUpdate(); waiting.Remove(ml); if (ml != null && ml.part != null && ml.vessel == vessel) ml.FireMissile(); }
        /// <summary>Pushes the launched torpedo straight out ahead of the bow before it may touch or turn.</summary>
        public void Away(MissileLauncher ml) { StartCoroutine(Go(ml)); }
        IEnumerator Go(MissileLauncher ml)
        {
            var mine = ml.part.GetComponentsInChildren<Collider>(true); var ship = vessel.parts.Where(p => p != ml.part).SelectMany(p => p.GetComponentsInChildren<Collider>(true)).Where(k => !k.isTrigger).ToArray(); Vector3 along = part.transform.up; float t = 0;
            while (t < 2.2f && ml != null && ml.part != null && ml.part.rb != null)
            {
                var rb = ml.part.rb; if (t < 0.3f) foreach (var a in mine) foreach (var b in ship) if (a != null && b != null) Physics.IgnoreCollision(a, b, true);
                if (t < 0.75f) { rb.velocity = part.rb.GetPointVelocity(rb.position) + part.transform.up * Mathf.Lerp(4f, 14f, t / 0.5f); rb.angularVelocity = Vector3.zero; rb.MoveRotation(Quaternion.LookRotation(part.transform.up, ml.part.transform.up)); }
                t += Time.fixedDeltaTime; yield return new WaitForFixedUpdate();
            }
            foreach (var a in mine) foreach (var b in ship) if (a != null && b != null) Physics.IgnoreCollision(a, b, false);
        }
        void Update()
        {
            if (door == null) return;
            for (int i = 0; i < tubes; i++)
            {
                float goal = Time.time < until[i] ? 1 : 0; if (door[i] == null || now[i] == goal) continue; now[i] = Mathf.MoveTowards(now[i], goal, Time.deltaTime / doorTime);
                door[i].localScale = new Vector3(1, 1, Mathf.Max(0.02f, 1f - now[i]));
            }
            foreach (var p in part.children)
            {
                int c = HighLogic.LoadedSceneIsFlight ? TubeOf(p) : -1; if (c < 0 || c >= tubes) continue; var r = p.FindModuleImplementing<ModuleMissileRearm>(); if (r == null) continue;
                var ml = p.FindModuleImplementing<MissileLauncher>(); if (ml == null || !Busy(ml)) empty[c] = -1; else if (empty[c] < 0) empty[c] = Time.time;
                Loading[c] = empty[c] < 0 || now[c] > 0.05f ? -1f : Mathf.Clamp01((Time.time - empty[c]) / Mathf.Max(1f, r.reloadTime));
            }
            if (Time.frameCount % 30 != 0) return; int n = 0; var crew = vessel != null ? vessel.FindPartModuleImplementing<ModuleELEBattleStations>() : null;
            foreach (var p in part.children) { var r = TubeOf(p) < 0 ? null : p.FindModuleImplementing<ModuleMissileRearm>(); if (r == null) continue; { var ml = p.FindModuleImplementing<MissileLauncher>(); if (ml != null && !Busy(ml)) n += (int)r.railAmmo; } if (crew != null) r.reloadTime = reload / crew.LoadSpeed; }
            var mag = part.FindModuleImplementing<ModuleMissileMagazine>(); Racked = mag == null ? 0 : Mathf.RoundToInt(HighLogic.LoadedSceneIsFlight ? mag.ammoRemaining : mag.ammoCount); status = $"{n} in the tubes, {Racked} on the racks";
        }
    }

    [HarmonyPatch(typeof(MissileLauncher), nameof(MissileLauncher.MissileLaunch))]
    static class Patch_TorpedoAway
    {
        static void Postfix(MissileLauncher __instance)
        {
            if (!__instance.torpedo || __instance.SourceVessel == null) return; Vector3 at = __instance.part.transform.position;
            var t = __instance.SourceVessel.FindPartModulesImplementing<ModuleELESubTubes>().FirstOrDefault(q => (q.part.transform.position - at).sqrMagnitude < 400f); if (t != null) t.Away(__instance);
        }
    }

    /// <summary>Raises the periscope and the other masts. The camera only works with its head above the water.</summary>
    public class ModuleELEMasts : PartModule
    {
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Periscope and masts"), UI_Toggle(disabledText = "Down", enabledText = "Up", scene = UI_Scene.All)] public bool raised;
        [KSPField] public float travel = 5f, time = 5f; public float Up => Mathf.Clamp01(now); [KSPField(guiActive = true, guiName = "Mast head")] public string status = "";
        Transform[] m; Vector3[] at; float now = -1; ModuleTargetingCamera cam; ModuleRadar radar;
        public override void OnStart(StartState s)
        {
            m = part.FindModelComponents<Transform>().Where(t => t.name.StartsWith("mast")).ToArray(); at = m.Select(t => t.localPosition).ToArray(); now = raised ? 1 : 0; Pose();
            cam = part.FindModuleImplementing<ModuleTargetingCamera>(); radar = part.FindModuleImplementing<ModuleRadar>();
        }
        [KSPAction("Raise or lower masts", KSPActionGroup.Custom02)] public void Go(KSPActionParam p) => raised = !raised;
        void Pose() { for (int i = 0; i < m.Length; i++) if (m[i]) { float k = Mathf.Clamp01(now * 1.3f - 0.1f * (i % 4)); k = k * k * (3 - 2 * k); m[i].localPosition = at[i] + Vector3.back * travel * k; var tube = m[i].Find("stem" + m[i].name.Substring(4)); if (tube) tube.localScale = new Vector3(1, 1, Mathf.Max(0.04f, k)); } }
        void Update()
        {
            if (m == null) return; if (now != (raised ? 1 : 0)) { now = Mathf.MoveTowards(now, raised ? 1 : 0, Time.deltaTime / time); Pose(); }
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed || m.Length == 0 || Time.frameCount % 15 != 0) return;
            float h = (float)FlightGlobals.getAltitudeAtPos(m[0].position + (Vector3)vessel.upAxis * 1.2f); bool dry = h > 0.2f; status = !raised ? "Down" : dry ? $"{h:F0} m above water" : "Under water";
            if (cam != null && cam.cameraEnabled && !(dry && now > 0.9f)) { cam.DisableCamera(); ScreenMessages.PostScreenMessage("The periscope is under water", 3f, ScreenMessageStyle.UPPER_CENTER); }
            if (radar != null && radar.radarEnabled && !(dry && now > 0.9f)) radar.DisableRadar();
        }
    }

    /// <summary>What sonar hears. ELE boats make the noise they really make; the cold layer and rubber tiles hide them.</summary>
    [HarmonyPatch(typeof(BDATargetManager), nameof(BDATargetManager.GetVesselAcousticSignature))]
    static class Patch_Acoustic
    {
        static void Postfix(Vessel v, Vector3 sensorPosition, ref System.Tuple<float, Part> __result)
        {
            if (v == null || !v.Splashed) return; var s = ModuleELESubControl.Of(v); float n; if (Wreck(v)) { __result = new System.Tuple<float, Part>(0.05f, v.rootPart); return; }
            if (s != null) n = 40f * s.Noise; else if (v.FindPartModuleImplementing<ModuleELEShipDrive>() != null) n = 35f + (float)(v.srfSpeed * v.srfSpeed) * 0.35f; else return;
            if (sensorPosition != default) n *= Layer(sensorPosition, v);
            __result = new System.Tuple<float, Part>(Mathf.Max(n, 0.05f), v.rootPart);
        }
        /// <summary>A piece broken off a boat, or a boat too flooded ever to float again: nothing runs in it, so torpedoes leave it alone on its way down.</summary>
        internal static bool Wreck(Vessel v) => ModuleELESubControl.Of(v) is { } s ? s.Lost : (v.FindPartModuleImplementing<ModuleELEBallast>() != null || v.FindPartModuleImplementing<ModuleELEMasts>() != null);
        internal static float Layer(Vector3 ear, Vessel v)
        {
            var s = ModuleELESubControl.Of(v); float layer = s != null ? s.layer : 95f, d1 = (float)-FlightGlobals.getAltitudeAtPos(ear), d2 = (float)-v.altitude;
            return (d1 > layer) == (d2 > layer) ? 1f : Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(1500f, 300f, Vector3.Distance(ear, v.CoM)));
        }
    }
    [HarmonyPatch(typeof(RadarUtils), nameof(RadarUtils.GetVesselBubbleFactor))]
    static class Patch_ActiveSonar { static void Postfix(Vector3 sensorPos, Vessel v, ref float __result) { if (v == null) return; __result *= Patch_Acoustic.Layer(sensorPos, v); if (Patch_Acoustic.Wreck(v)) __result *= 0.01f; else if (ModuleELESubControl.Of(v) != null) __result *= 0.4f; } }

    /// <summary>BDArmory's own choice of weapon against something under water skips every torpedo (one of its checks can never pass), so finish the job here.</summary>
    [HarmonyPatch(typeof(MissileFire), "SmartPickWeapon_EngagementEnvelope")]
    static class Patch_PickTorpedo
    {
        static readonly AccessTools.FieldRef<MissileFire, IBDWeapon[]> list = AccessTools.FieldRefAccess<MissileFire, IBDWeapon[]>("weaponArray"); static readonly System.Reflection.MethodInfo prepare = AccessTools.Method(typeof(MissileFire), "PrepareWeapons");
        static void Postfix(MissileFire __instance, TargetInfo target, ref bool __result)
        {
            if (__result || target == null || !target.isUnderwater || target.isMissile || !__instance.engageSLW) return;
            float d = (target.position - __instance.vessel.CoM).magnitude;
            var ml = __instance.vessel.FindPartModulesImplementing<MissileLauncher>().Where(m => m.GetWeaponClass() == WeaponClasses.SLW && !m.HasFired && !m.launched && m.engageSLW && (m.reloadableRail == null || m.reloadableRail.ammoCount > 0) && d > m.engageRangeMin && d < m.engageRangeMax).FirstOrDefault();
            if (ml == null) return;
            int at = System.Array.FindIndex(list(__instance), w => w != null && w.GetShortName() == ml.GetShortName()); if (at < 1) return;   // the choice only lasts if its place in the list is set too
            __instance.selectedWeapon = ml; __instance.weaponIndex = at; prepare.Invoke(__instance, null); __result = true;
        }
    }
}
