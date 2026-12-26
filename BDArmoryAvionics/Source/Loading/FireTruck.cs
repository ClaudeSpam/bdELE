using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Airport fire truck. A boom on the roof and a monitor on the bumper lay themselves on the nearest fire, allowing for the drop of the water, and put it out: BDArmory's fires go out and hot parts cool down.
    /// "Answer alarms" also drives there. Aiming nodes: y up, z forward.
    /// </summary>
    public class ModuleELEFireTruck : PartModule
    {
        [KSPField] public float tank = 12000, flow = 65, speed = 31, reach = 55, alarm = 2500, extend = 3;
        [KSPField(isPersistant = true)] public float water = -1;
        [KSPField(isPersistant = true, guiActive = true, guiName = "Put out fires"), UI_Toggle(disabledText = "By hand", enabledText = "By itself")] public bool auto = true;
        [KSPField(isPersistant = true, guiActive = true, guiName = "Answer alarms"), UI_Toggle(disabledText = "Stay here", enabledText = "Drive there")] public bool answer;
        [KSPField(guiActive = true, guiName = "Water")] public string gauge = ""; [KSPField(guiActive = true, guiName = "Crew")] public string status = "Standing by";
        // BDArmory keeps its fire class to itself, so it is found by name
        class Gun { public Transform yaw, pitch, ext, head, mouth; public Quaternion y0, p0, h0; public Vector3 e0; public float y, p, e, h, on; public ParticleSystem jet; public bool boom, aimed; public AudioSource hiss; }
        readonly List<Gun> guns = new(); bool byHand; List<MonoBehaviour> fires = new(); readonly Dictionary<MonoBehaviour, float> wet = new(); float look; TruckDriver driver; MonoBehaviour goal; static readonly System.Type fireType = typeof(BDArmory.Weapons.ModuleWeapon).Assembly.GetType("BDArmory.FX.FireFX"); static readonly System.Reflection.FieldInfo burnTime = fireType?.GetField("burnTime"); static AudioClip noise; static Material drop;
        Transform F(string n) => part.FindModelTransform(n);
        public override void OnStart(StartState s)
        {
            if (water < 0) water = tank; if (!HighLogic.LoadedSceneIsFlight) return;
            Add(new Gun { yaw = F("boomYaw"), pitch = F("boomPitch"), ext = F("boomExt"), head = F("boomHead"), mouth = F("boomMouth"), boom = true }); Add(new Gun { yaw = F("monYaw"), pitch = F("monPitch"), mouth = F("monMouth") });
        }
        void Add(Gun g)
        {
            if (g.yaw == null || g.pitch == null || g.mouth == null) return; g.y0 = g.yaw.localRotation; g.p0 = g.pitch.localRotation; if (g.ext != null) g.e0 = g.ext.localPosition; if (g.head != null) g.h0 = g.head.localRotation; g.jet = Jet(g.mouth, g.boom ? 1f : .7f);
            if (noise == null) { var d = new float[22050]; var r = new System.Random(3); float a = 0; for (int i = 0; i < d.Length; i++) { a = a * .55f + ((float)r.NextDouble() * 2 - 1) * .45f; d[i] = a * .5f; } noise = AudioClip.Create("water", d.Length, 1, 22050, false); noise.SetData(d, 0); }
            g.hiss = g.mouth.gameObject.AddComponent<AudioSource>(); g.hiss.clip = noise; g.hiss.loop = true; g.hiss.spatialBlend = 1; g.hiss.minDistance = 5; g.hiss.maxDistance = 200; g.hiss.playOnAwake = false; guns.Add(g);
        }
        ParticleSystem Jet(Transform at, float size)
        {
            var go = new GameObject("waterJet"); go.transform.SetParent(at, false); var p = go.AddComponent<ParticleSystem>(); p.Stop(); var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startSpeed = new ParticleSystem.MinMaxCurve(speed * .96f, speed * 1.02f); m.startLifetime = 3.2f; m.startSize = .22f * size; m.maxParticles = 900; m.startColor = new Color(.86f, .92f, .96f, .5f); m.gravityModifier = 0; m.playOnAwake = false;
            var e = p.emission; e.rateOverTime = 190; var s = p.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = .9f; s.radius = .02f; var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 9)); var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(.9f, 0), new GradientAlphaKey(.45f, .5f), new GradientAlphaKey(0, 1) }); c.color = g;
            var f = p.forceOverLifetime; f.enabled = true; f.space = ParticleSystemSimulationSpace.World; if (drop == null) { var t = new Texture2D(32, 32, TextureFormat.RGBA32, false); for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { float r = Mathf.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f)) / 16; t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - r))); } t.Apply(); drop = new Material(Shader.Find("Legacy Shaders/Particles/Alpha Blended") ?? Shader.Find("KSP/Particles/Alpha Blended")) { mainTexture = t }; }
            var rr = p.GetComponent<ParticleSystemRenderer>(); rr.sharedMaterial = drop; rr.renderMode = ParticleSystemRenderMode.Stretch; rr.velocityScale = .02f; rr.lengthScale = 1.2f; return p;
        }
        [KSPEvent(guiActive = true, guiName = "Water on")] public void Water() { byHand = !byHand; Events[nameof(Water)].guiName = byHand ? "Water off" : "Water on"; }
        [KSPAction("Water on or off")] public void WaterAction(KSPActionParam p) => Water();

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed || guns.Count == 0) return; float dt = Time.fixedDeltaTime; Vector3 up = vessel.upAxis, me = part.transform.position;
            if (Time.time > look) { look = Time.time + .7f; if (fireType != null && burnTime != null) fires = FindObjectsOfType(fireType).OfType<MonoBehaviour>().Where(f => f.isActiveAndEnabled && f.transform.parent != null && (f.transform.position - me).magnitude < alarm).OrderBy(f => (f.transform.position - me).sqrMagnitude).ToList(); foreach (var k in wet.Keys.Where(k => k == null || !k.isActiveAndEnabled).ToList()) wet.Remove(k); }
            fires.RemoveAll(f => f == null || !f.isActiveAndEnabled); goal = auto && fires.Count > 0 ? fires[0] : null; float far = goal != null ? (goal.transform.position - me).magnitude : 0; bool near = goal != null && far < reach, flowing = false;
            if (vessel.mainBody.isHomeWorld && vessel.srfSpeed < .3 && water < tank && !near && (me - (Vector3)SpaceCenter.Instance.transform.position).magnitude < 4000) water = Mathf.Min(tank, water + 180 * dt);
            Drive(near, far, up);
            foreach (var g in guns)
            {
                float wy = 0, wp = 0, we = 0, wh = 0; bool shoot = byHand; g.aimed = false;
                if (near) { var to = goal.transform.position + up * .3f; var l = Quaternion.Inverse(g.yaw.parent.rotation * g.y0) * (to - g.mouth.position); var l2 = Quaternion.Inverse(g.yaw.parent.rotation * g.y0) * (to - g.yaw.position); wy = Mathf.Atan2(l2.x, l2.z) * Mathf.Rad2Deg; float x = new Vector2(l.x, l.z).magnitude, el = Rise(x, l.y); if (g.boom) { wp = 16; we = Mathf.Clamp01((far - 14) / 15); wh = el - wp; } else wp = el; if (!g.boom && Mathf.Abs(wy) > 100) { wy = 0; wp = 0; } else { shoot = !float.IsNaN(el) && Mathf.Abs(Mathf.DeltaAngle(g.y, wy)) < 2.5f && Mathf.Abs((g.boom ? g.h - wh : g.p - wp)) < 2.5f && (!g.boom || g.p > 13); g.aimed = shoot; } if (float.IsNaN(el)) { wp = g.boom ? 16 : 35; wh = 20; } }
                else if (byHand) { wp = g.boom ? 16 : 14; wh = 4; }
                // the boom rises before it swings and swings home before it lies down
                bool clear = !g.boom || g.p > 8 || Mathf.Abs(Mathf.DeltaAngle(g.y, wy)) < 1; bool home = !g.boom || Mathf.Abs(Mathf.DeltaAngle(g.y, wy)) < 2 || wp > 1; if (clear) g.y = Mathf.MoveTowardsAngle(g.y, wy, 38 * dt); if (home) g.p = Mathf.MoveTowards(g.p, wp, 16 * dt); else g.p = Mathf.MoveTowards(g.p, 14, 16 * dt); g.e = Mathf.MoveTowards(g.e, we, .35f * dt); g.h = Mathf.MoveTowards(g.h, wh, 30 * dt);
                g.yaw.localRotation = g.y0 * Quaternion.AngleAxis(g.y, Vector3.up); g.pitch.localRotation = g.p0 * Quaternion.AngleAxis(-g.p, Vector3.right); if (g.ext != null) g.ext.localPosition = g.e0 + Vector3.forward * (g.e * extend); if (g.head != null) g.head.localRotation = g.h0 * Quaternion.AngleAxis(-g.h, Vector3.right);
                shoot &= water > 0; flowing |= shoot; if (shoot) water = Mathf.Max(0, water - flow * (g.boom ? 1 : .5f) * dt); g.on = shoot ? Mathf.Min(3, g.on + dt) : 0; var f = g.jet.forceOverLifetime; Vector3 G = FlightGlobals.getGeeForceAtPosition(me); f.x = G.x; f.y = G.y; f.z = G.z; if (shoot && !g.jet.isEmitting) g.jet.Play(); else if (!shoot && g.jet.isEmitting) g.jet.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                g.hiss.volume = GameSettings.SHIP_VOLUME * .45f; if (shoot && !g.hiss.isPlaying) g.hiss.Play(); else if (!shoot && g.hiss.isPlaying) g.hiss.Stop();
                if (g.aimed && g.on > far / speed) Soak(goal.transform.position, dt * (g.boom ? 1 : .6f));
            }
            gauge = $"{water:0} of {tank:0} l"; status = driver != null ? $"On the way, {far:0} m to go" : near ? water <= 0 ? "Out of water" : flowing ? "Water on the fire" : "Taking aim" : byHand ? "Water on" : goal != null ? $"Fire {far:0} m away" : "Standing by";
        }
        /// <summary>Angle that lets the water come down at x m away and y m up; the flat one of the two.</summary>
        float Rise(float x, float y) { float g = (float)vessel.graviticAcceleration.magnitude, v2 = speed * speed, d = v2 * v2 - g * (g * x * x + 2 * y * v2); return d < 0 || x < .5f ? float.NaN : Mathf.Atan((v2 - Mathf.Sqrt(d)) / (g * x)) * Mathf.Rad2Deg; }
        void Soak(Vector3 at, float dt)
        {
            foreach (var f in fires) { if (f == null || (f.transform.position - at).magnitude > 5) continue; wet.TryGetValue(f, out var w); w += dt; wet[f] = w; if (w > 2.2f) { burnTime.SetValue(f, .01f); wet.Remove(f); } }
            foreach (var v in FlightGlobals.VesselsLoaded) { if (v.packed || (v.CoM - at).sqrMagnitude > 90 * 90) continue; foreach (var p in v.parts) if ((p.transform.position - at).sqrMagnitude < 36) { p.temperature = Mathf.Lerp((float)p.temperature, Mathf.Min((float)p.temperature, 310), dt * .5f); p.skinTemperature = Mathf.Lerp((float)p.skinTemperature, Mathf.Min((float)p.skinTemperature, 310), dt * .8f); } }
        }
        void Drive(bool near, float far, Vector3 up)
        {
            if (driver != null) { if (goal == null || !answer || driver.There || driver.Stuck || far < 26) { driver.Finish(); driver = null; vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, true); } return; }
            if (!answer || goal == null || near || water <= 0 || Time.time < again || vessel.isActiveVessel && vessel.srfSpeed > 1) return; again = Time.time + 8; Vector3 to = Vector3.ProjectOnPlane(goal.transform.position - part.transform.position, up).normalized; driver = TruckDriver.Send(vessel, goal.transform.position - to * 28, to);
        }
        float again; void OnDestroy() { if (driver != null) driver.Finish(); }
    }

    /// <summary>Crew members at the door guns: each stands behind his gun, holds it and follows it. Guns are the nodes gunYaw0, gunPitch0 and so on, y up and z along the barrel.</summary>
    public class ModuleELEGunners : PartModule
    {
        [KSPField] public int guns = 3, firstSeat = 2; [KSPField] public float drop = .55f, back = .46f, stand = .20f;
        class Man { public Transform yaw, pitch; public LoaderCrew.Rig rig; public string who; } readonly List<Man> men = new(); bool failed;
        public override void OnStart(StartState s) { if (!HighLogic.LoadedSceneIsFlight) return; for (int i = 0; i < guns; i++) { var y = part.FindModelTransform("gunYaw" + i); var p = part.FindModelTransform("gunPitch" + i); if (y != null && p != null) men.Add(new Man { yaw = y, pitch = p }); } }
        void OnDestroy() { foreach (var m in men) if (m.rig != null) Destroy(m.rig.root); }
        void LateUpdate()
        {
            if (failed || !HighLogic.LoadedSceneIsFlight || vessel == null) return; var cam = FlightCamera.fetch?.mainCamera; bool see = vessel.loaded && cam != null && (cam.transform.position - part.transform.position).sqrMagnitude < 250 * 250; Vector3 up = -part.transform.forward;
            for (int i = 0; i < men.Count; i++)
            {
                var m = men[i]; var k = part.protoModuleCrew.Count > firstSeat + i ? part.protoModuleCrew[firstSeat + i] : null; if (k == null || !see) { if (m.rig != null && m.rig.root.activeSelf) m.rig.root.SetActive(false); if (k == null && m.rig != null) { Destroy(m.rig.root); m.rig = null; m.who = null; } continue; }
                if (m.who != k.name) { if (m.rig != null) Destroy(m.rig.root); m.who = k.name; try { m.rig = new LoaderCrew.Rig(k.gender == ProtoCrewMember.Gender.Female); m.rig.root.transform.SetParent(part.transform, false); } catch (System.Exception e) { failed = true; Debug.Log("[ELEGunners] " + e.Message); return; } }
                if (!m.rig.root.activeSelf) m.rig.root.SetActive(true); Vector3 f = Vector3.ProjectOnPlane(m.pitch.forward, up).normalized, grip = m.pitch.TransformPoint(new Vector3(0, .03f, -back)), foot = grip - f * stand; foot += up * (Vector3.Dot(m.yaw.position - foot, up) - drop); var r = m.pitch.right * .05f; float tip = Vector3.Angle(m.pitch.forward, up) - 90;
                m.rig.Pose(foot, Quaternion.LookRotation(f, up), grip - r, grip + r, 0, 0, false, 5 + Mathf.Clamp(-tip * .1f, -4, 4), Mathf.Clamp(-tip, -25, 25));
            }
        }
    }
}
