using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using BDArmory.Avionics;
using BDArmory.Control;
using BDArmory.Damage;
using BDArmory.FX;
using BDArmory.Extensions;
using BDArmory.Utils;

namespace ELECargoShips
{
    /// <summary>
    /// The ear of a merchant ship: the fleet AI speaks to BDArmory's surface AI, and this one only remembers the order.
    /// None of the surface AI's own work (path finding, aiming, throttle) is started. ModuleELECivilShip does the sailing.
    /// </summary>
    public class ModuleELECivilHelm : BDModuleSurfaceAI
    {
        public bool Ordered => pilotOn && currentCommand == PilotCommands.FlyTo;
        public override bool ActivatePilot() { pilotOn = true; return true; }
        public override void DeactivatePilot() { pilotOn = false; }
        protected override void OnGUI() { }
        public override string GetInfo() => "";
    }

    /// <summary>A whole merchant ship in one part. Floats, sails by herself, burns when hurt and goes down when beaten. Nobody can steer her.</summary>
    public class ModuleELECivilShip : PartModule
    {
        [KSPField] public float length = 150f, beam = 22f, draught = 6f, depth = 10f, height = 25f, rightingArm = 3f, rise = 0f, cruise = 8f, tnt = 200f;
        [KSPField] public Vector3 fireAt = Vector3.zero;
        [KSPField(isPersistant = true)] public bool alone;       // launched by hand, so she picks her own way
        [KSPField(isPersistant = true)] public float course = -1f;

        internal static readonly Dictionary<Part, ModuleELECivilShip> All = new Dictionary<Part, ModuleELECivilShip>();
        const float Gain = .06f;                                 // m/s2, how fast such a ship gathers way
        ModuleELECivilHelm helm; HitpointTracker hp; Transform prop, rudder, radar; Renderer[] lamps; MaterialPropertyBlock block; ParticleSystem smoke; Transform chimney;
        float way, push, rate, want, heading, turn, spin, look, slow, hitAt = -9f, taken; bool started, lit, near, dead;

        public override void OnStart(StartState state)
        {
            if (!HighLogic.LoadedSceneIsFlight) return;
            part.buoyancy = 0f; All[part] = this; helm = part.FindModuleImplementing<ModuleELECivilHelm>(); hp = part.FindModuleImplementing<HitpointTracker>();
            prop = part.FindModelTransform("propR"); rudder = part.FindModelTransform("rudder"); radar = part.FindModelTransform("radarSpin");
            var l = new List<Renderer>(); foreach (var r in part.FindModelComponents<MeshRenderer>()) if (r.name.StartsWith("mesh_lamp")) l.Add(r); lamps = l.ToArray(); block = new MaterialPropertyBlock();
            if (state == StartState.PreLaunch && !(part.FindModuleImplementing<ModuleELEShipyard>()?.done ?? false)) alone = true; if (vessel != null) vessel.vesselType = VesselType.Ship; Light(false); slow = Time.time + 1f;
        }
        void OnDestroy() { if (part != null) All.Remove(part); if (chimney != null) Destroy(chimney.gameObject); }

        /// <summary>No buttons: she belongs to somebody else.</summary>
        void Hide()
        {
            foreach (PartModule m in part.Modules) { foreach (BaseField f in m.Fields) f.guiActive = false; foreach (BaseEvent e in m.Events) { e.guiActive = false; e.guiActiveUnfocused = false; } }
            foreach (BaseField f in part.Fields) f.guiActive = false; foreach (BaseEvent e in part.Events) { e.guiActive = false; e.guiActiveUnfocused = false; }
        }

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || dead || vessel == null || vessel.packed || part.rb == null) { started = false; return; }
            var b = vessel.mainBody; if (!b.ocean) return; var tr = part.transform; var rb = part.rb; float dt = Time.fixedDeltaTime; Vector3d rel = (Vector3d)tr.position - b.position; Vector3 up = (Vector3)rel.normalized; float level = (float)(b.Radius - rel.magnitude) + rise;     // water over the line she floats at
            if (level < -draught) { started = false; return; }     // in the air or on the quay
            Vector3 bow = tr.up, right = tr.right, vel = (Vector3)vessel.srf_velocity; float g = (float)vessel.graviticAcceleration.magnitude, w2 = g / draught, w = Mathf.Sqrt(w2), sink = Vector3.Dot(vel, up);
            // the sea is flat, so a hull on it is three springs: heave, pitch and roll, each with the period such a ship has
            rb.AddForce(up * Mathf.Clamp(g * (1f + level / draught) - .7f * w * sink, 0f, 2.5f * g), ForceMode.Acceleration);
            Vector3 tilt = Vector3.Cross(-tr.forward, up), spinning = rb.angularVelocity; float r2 = Mathf.Min(w2, g * rightingArm / (.16f * beam * beam)), roll = Vector3.Dot(spinning, bow), pitch = Vector3.Dot(spinning, right);
            Vector3 torque = bow * (Vector3.Dot(tilt, bow) * r2 - .3f * Mathf.Sqrt(r2) * roll) + right * (Vector3.Dot(tilt, right) * w2 - .8f * w * pitch);

            Vector3 ahead = Vector3.ProjectOnPlane(bow, up).normalized, side = Vector3.Cross(up, ahead); float v = Vector3.Dot(vel, ahead), drift = Vector3.Dot(vel, side);
            if (!started) { started = true; way = v; push = 0; rate = 0; if (course < 0) course = Heading(b, up, ahead); heading = course; look = 0; }
            if (Time.time > look) { look = Time.time + 1f; Orders(b, up, ahead); }
            way = Mathf.MoveTowards(way, want, Gain * dt); if (Mathf.Abs(way - v) > 3f) { way = v; push = 0; }
            push = Mathf.Clamp(push + (way - v) * .05f * dt, -.5f, 2f); rb.AddForce(ahead * ((way - v) * .5f + push) - side * (drift * .3f), ForceMode.Acceleration);
            // a turn takes three and a half lengths, and a long ship is slow to begin it
            float most = Mathf.Abs(v) / (3.5f * length), off = Mathf.DeltaAngle(Heading(b, up, ahead), heading); rate = Mathf.MoveTowards(rate, Mathf.Clamp(off * .0015f, -most, most), most / 12f * dt + 1e-6f); turn = most > 1e-4f ? rate / most : 0f;
            rb.AddTorque(torque + up * ((rate - Vector3.Dot(spinning, up)) * .8f), ForceMode.Acceleration);
        }

        static float Heading(CelestialBody b, Vector3 up, Vector3 dir) { Vector3 n = Vector3.ProjectOnPlane(b.transform.up, up).normalized; return Mathf.Repeat(Mathf.Atan2(Vector3.Dot(dir, Vector3.Cross(up, n)), Vector3.Dot(dir, n)) * Mathf.Rad2Deg, 360f); }

        /// <summary>Once a second: the order of the fleet, or a clear way of her own.</summary>
        void Orders(CelestialBody b, Vector3 up, Vector3 ahead)
        {
            if (helm != null && helm.Ordered)
            {
                alone = false; var to = helm.commandGPS; Vector3 d = Vector3.ProjectOnPlane((Vector3)(b.GetWorldSurfacePosition(to.x, to.y, 0) - (Vector3d)part.transform.position), up);
                want = helm.CruiseSpeed < .3f || d.magnitude < length * .5f ? 0f : helm.CruiseSpeed; if (want > 0f) course = heading = Heading(b, up, d); return;
            }
            if (!alone) { want = 0f; heading = course = Heading(b, up, ahead); return; }                    // at a berth, or waiting for orders
            want = cruise; look = Time.time + 5f; Vector3 n = Vector3.ProjectOnPlane(b.transform.up, up).normalized, e = Vector3.Cross(up, n);
            for (int i = 0; i < 12; i++)
            {
                float c = course + (i % 2 == 0 ? 1 : -1) * 15f * ((i + 1) / 2), a = c * Mathf.Deg2Rad; Vector3 way = n * Mathf.Cos(a) + e * Mathf.Sin(a); bool deep = true;
                for (int k = 1; k <= 4 && deep; k++) { b.GetLatLonAlt((Vector3d)part.transform.position + (Vector3d)way * (k * k * 200 + length), out double la, out double lo, out _); deep = b.TerrainAltitude(la, lo, true) < -(draught + 6f); }
                if (deep) { heading = course = Mathf.Repeat(c, 360f); return; }
            }
            course = Mathf.Repeat(course + 180f, 360f); heading = course; want = 2f;
        }

        void Update()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || dead) return;
            if (Time.time > slow) { slow = Time.time + 1f; Slow(); }
            if (!near || vessel.packed) return;
            spin = Mathf.Repeat(spin + way * 40f * Time.deltaTime, 360f); if (prop) prop.localRotation = Quaternion.Euler(0, spin, 0); if (rudder) rudder.localRotation = Quaternion.Euler(0, 0, turn * 30f); if (radar) radar.localRotation = Quaternion.Euler(0, 0, Time.time * 130f % 360f);
        }
        bool hidden;
        void Slow()
        {
            var c = FlightCamera.fetch != null ? FlightCamera.fetch.mainCamera : null; near = c != null && (c.transform.position - part.transform.position).sqrMagnitude < 1.5e6f;
            if (!hidden) { hidden = true; Hide(); }
            Vector3 up = (Vector3)vessel.upAxis; bool dark = Planetarium.fetch != null && Vector3.Dot(up, (Vector3)(Planetarium.fetch.Sun.position - vessel.mainBody.position).normalized) < .08f; if (dark != lit) Light(dark);
            float max = hp != null ? hp.GetMaxHitpoints() : 0f, left = max > 0f ? hp.Hitpoints / max : 1f; if (left < .7f && smoke == null) { chimney = new GameObject("ELE cargo smoke").transform; chimney.SetParent(part.transform, false); chimney.localPosition = fireAt; smoke = Smoke.Make(chimney, beam); }
            if (smoke != null) { chimney.rotation = Quaternion.FromToRotation(Vector3.up, up); Smoke.Rate(smoke, Mathf.InverseLerp(.75f, .1f, left)); }
        }
        void Light(bool on) { lit = on; if (block == null) return; block.Clear(); block.SetColor("_EmissiveColor", on ? Color.white : Color.black); foreach (var r in lamps) if (r != null) r.SetPropertyBlock(block); }

        /// <summary>A long ship is not one box: a single blast takes a third of her at the most, however much of her side it touches.</summary>
        internal float Cap(float damage)
        {
            if (hp == null || dead) return damage; if (Time.time - hitAt > .3f) { hitAt = Time.time; taken = 0f; }
            damage = Mathf.Clamp(damage, 0f, Mathf.Max(0f, hp.GetMaxHitpoints() * .34f - taken)); taken += damage; return damage;
        }

        /// <summary>The end: the vessel is gone at once, so nothing of her is ever saved, and a burning shell goes under in her place.</summary>
        internal void Kill()
        {
            if (dead) return; dead = true; if (vessel == null || !vessel.loaded || vessel.packed || !vessel.mainBody.ocean || !started) return;
            try { Hulk.Begin(this, way); } catch (System.Exception e) { Debug.LogWarning("[ELECargoShips] sinking: " + e); }
            foreach (var r in part.FindModelComponents<Renderer>()) if (r != null) r.enabled = false;
        }
    }

    /// <summary>What is left of a ship. Only a picture: no craft, no part, not in the save. It goes when it is under, or with the scene.</summary>
    public class Hulk : MonoBehaviour
    {
        CelestialBody body; double lat, lon, alt; Quaternion stand; Vector3 ahead; float t, life, way, deep, pitch, roll, bang; float tnt, length; ParticleSystem smoke; Transform chimney; readonly List<Mesh> own = new List<Mesh>();

        internal static void Begin(ModuleELECivilShip s, float way)
        {
            var model = s.part.partTransform.Find("model"); if (model == null) return; var tr = s.part.transform; var b = s.vessel.mainBody;
            var root = new GameObject("ELE cargo wreck"); root.transform.SetPositionAndRotation(tr.position, tr.rotation); var h = root.AddComponent<Hulk>();
            var copy = Instantiate(model.gameObject, model.position, model.rotation, root.transform); foreach (var c in copy.GetComponentsInChildren<Collider>(true)) Destroy(c);
            var burnt = new MaterialPropertyBlock(); burnt.SetColor("_Color", new Color(.3f, .28f, .27f)); burnt.SetColor("_EmissiveColor", Color.black);
            foreach (var f in copy.GetComponentsInChildren<MeshFilter>(true)) { if (f.sharedMesh == null) continue; f.sharedMesh = Instantiate(f.sharedMesh); h.own.Add(f.sharedMesh); var r = f.GetComponent<Renderer>(); if (r != null) r.SetPropertyBlock(burnt); }       // with her dents, which would go with the part
            h.body = b; b.GetLatLonAlt((Vector3d)tr.position, out h.lat, out h.lon, out h.alt); h.stand = Quaternion.Inverse(b.bodyTransform.rotation) * tr.rotation; h.way = Mathf.Max(0f, way); h.length = s.length; h.tnt = s.tnt;
            h.pitch = Random.Range(9f, 20f) * (Random.value < .6f ? 1f : -1f); h.roll = Random.Range(12f, 38f) * (Random.value < .5f ? 1f : -1f); h.life = 45f + s.length * .3f; h.deep = s.length * .5f * Mathf.Sin(Mathf.Abs(h.pitch) * Mathf.Deg2Rad) + s.height + s.beam * .5f + 5f;
            h.chimney = new GameObject("smoke").transform; h.chimney.SetParent(root.transform, false); h.chimney.localPosition = s.fireAt; h.smoke = Smoke.Make(h.chimney, s.beam * 1.4f); Smoke.Rate(h.smoke, 1f);
        }

        void LateUpdate()
        {
            t += Time.deltaTime; float k = t / life; if (k >= 1f || body == null || FlightGlobals.currentMainBody != body) { Destroy(gameObject); return; }
            Vector3d at = body.GetWorldSurfacePosition(lat, lon, alt); Vector3 up = (Vector3)(at - body.position).normalized; Quaternion q = body.bodyTransform.rotation * stand; ahead = Vector3.ProjectOnPlane(q * Vector3.up, up).normalized;
            float lean = Mathf.SmoothStep(0f, 1f, k * 1.5f), under = deep * k * k * (.35f + .65f * k);       // slowly at first, then all at once
            transform.SetPositionAndRotation((Vector3)at + ahead * (way * 18f * (1f - Mathf.Exp(-t / 18f))) - up * under, Quaternion.AngleAxis(roll * lean, ahead) * Quaternion.AngleAxis(pitch * lean, Vector3.Cross(up, ahead)) * q);
            chimney.rotation = Quaternion.FromToRotation(Vector3.up, up); if (smoke != null) { bool wet = Vector3.Dot(chimney.position - (Vector3)at, up) < -(float)alt; Smoke.Rate(smoke, wet ? 0f : 1f - .4f * k); }
            if (t >= bang && k < .4f)
            {
                bang = t + Random.Range(1.2f, 5f) * (1f + 3f * k); Vector3 p = transform.TransformPoint(new Vector3(0, Random.Range(-.35f, .3f) * length, -3f));
                try { ExplosionFx.CreateExplosion(p, tnt * Random.Range(.4f, 1f), "BDArmory/Models/explosion/explosion", "BDArmory/Sounds/explode1", ExplosionSourceType.Other, isfx: true); } catch (System.Exception e) { Debug.LogWarning("[ELECargoShips] blast: " + e.Message); tnt = 0f; bang = 1e9f; }
            }
        }
        void OnDestroy() { foreach (var m in own) if (m != null) Destroy(m); }
    }

    static class Smoke
    {
        static Material mat;
        public static ParticleSystem Make(Transform at, float size)
        {
            var p = at.gameObject.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.Local; m.startLifetime = new ParticleSystem.MinMaxCurve(9f, 15f); m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(size * .7f, size * 1.3f); m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f); m.startColor = new Color(.09f, .085f, .08f, .75f); m.maxParticles = 120;
            var s = p.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = size * .2f; var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local; v.x = new ParticleSystem.MinMaxCurve(2f, 4f); v.y = new ParticleSystem.MinMaxCurve(5f, 9f); v.z = new ParticleSystem.MinMaxCurve(-1f, 1f);
            var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, .3f, 1f, 1.6f)); var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient();
            g.colorKeys = new[] { new GradientColorKey(new Color(1f, .75f, .4f), 0f), new GradientColorKey(Color.white, .12f), new GradientColorKey(Color.white, 1f) }; g.alphaKeys = new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .08f), new GradientAlphaKey(0f, 1f) }; c.color = g;
            if (mat == null) { var sh = Shader.Find("KSP/Particles/Alpha Blended") ?? Shader.Find("Sprites/Default"); mat = new Material(sh) { mainTexture = Puff() }; } at.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat; Rate(p, 0f); p.Play(); return p;
        }
        public static void Rate(ParticleSystem p, float k) { var e = p.emission; e.rateOverTime = 7f * Mathf.Clamp01(k); }
        static Texture2D Puff()
        {
            const int n = 64; var t = new Texture2D(n, n, TextureFormat.ARGB32, true); var c = new Color[n * n];
            for (int i = 0; i < c.Length; i++) { float x = (i % n + .5f) / n * 2 - 1, y = (i / n + .5f) / n * 2 - 1; c[i] = new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1.05f - Mathf.Sqrt(x * x + y * y)), 1.3f) * (.55f + .6f * Mathf.PerlinNoise(x * 3 + 7, y * 3 + 3))); }
            t.SetPixels(c); t.Apply(true); return t;
        }
    }

    [KSPAddon(KSPAddon.Startup.Instantly, true)]
    public class Hooks : MonoBehaviour
    {
        void Awake() { var h = new Harmony("ELECargoShips"); foreach (var t in new[] { typeof(OnBeaten), typeof(OnBlast), typeof(OnBurst) }) try { h.CreateClassProcessor(t).Patch(); } catch (System.Exception e) { Debug.LogError($"[ELECargoShips] {t.Name} not hooked: {e.Message}"); } }
        static ModuleELECivilShip Of(Part p) => p != null && ModuleELECivilShip.All.TryGetValue(p, out var s) ? s : null;

        /// <summary>Beaten: she goes down our way, not as the standing hulk that sections of a warship become.</summary>
        [HarmonyPatch(typeof(HitpointTracker), nameof(HitpointTracker.DestroyPart))]
        static class OnBeaten { [HarmonyPriority(Priority.First)] static bool Prefix(HitpointTracker __instance) { if (ModuleELECivilShip.All.Count == 0) return true; var s = Of(__instance.part); if (s == null) return true; s.Kill(); PartExploderSystem.AddPartToExplode(__instance.part); return false; } }
        [HarmonyPatch(typeof(HitpointTracker), nameof(HitpointTracker.AddDamage))]
        static class OnBlast { [HarmonyPriority(Priority.Last)] static void Prefix(HitpointTracker __instance, ref float partdamage) { if (ModuleELECivilShip.All.Count == 0) return; var s = Of(__instance.part); if (s != null) partdamage = s.Cap(partdamage); } }
        /// <summary>Any other violent end, a collision for one.</summary>
        [HarmonyPatch(typeof(Part), nameof(Part.explode), new System.Type[0])]
        static class OnBurst { static void Prefix(Part __instance) { if (ModuleELECivilShip.All.Count > 0) Of(__instance)?.Kill(); } }
    }
}
