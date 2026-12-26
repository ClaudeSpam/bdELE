using System.Collections.Generic; using System.Linq; using BDArmory.Radar; using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Everything that moves inside a submarine: doors, yokes, periscopes, dials, plotting table, turbines, alarm lamps, and torpedoes going from
    /// the racks into the tubes. Only runs while somebody is looking from inside.
    /// Interior axes: x = port, y = up, z = aft.
    /// </summary>
    public class ModuleELESubInside : PartModule
    {
        class Bit { public Transform t; public Vector3 p; public Quaternion r; public float a; public int n; }
        InternalModel seen; ModuleELESubControl boat; ModuleELEBattleStations post; ModuleELEMasts masts; ModuleELESubTubes tubes; ModuleELEShipDrive drive; ModuleRadar[] sonar; float look, scan, spin, lamp, turbine;
        readonly Dictionary<string, List<Bit>> bits = new(); readonly List<Light> lamps = new(); int[] carried;
        List<Bit> All(string k) => bits.TryGetValue(k, out var l) ? l : none; static readonly List<Bit> none = new();
        Bit One(string k) { var l = All(k); return l.Count > 0 ? l[0] : null; }

        void Find()
        {
            seen = part.internalModel; bits.Clear(); lamps.Clear(); if (seen == null) return;
            foreach (var t in seen.GetComponentsInChildren<Transform>(true)) foreach (var k in new[] { "wdoor", "scope", "sweep", "yokeHelm", "yokeDive", "needleDepth", "needleSpeed", "breech", "stow", "rotor", "beacon" })
                if (t.name.StartsWith(k) && (t.name.Length == k.Length || char.IsDigit(t.name[k.Length])))
                {
                    int.TryParse(t.name.Substring(k.Length), out int n); if (!bits.ContainsKey(k)) bits[k] = new(); bits[k].Add(new Bit { t = t, p = t.localPosition, r = t.localRotation, n = n });
                }
            foreach (var l in bits.Values) l.Sort((a, b) => a.n - b.n);
            if (bits.ContainsKey("stow")) bits["stow"].Sort((a, b) => b.p.z.CompareTo(a.p.z));      // aft to fore; the rack nearest the tubes empties first
            foreach (var b in All("beacon"))
            {
                var g = new GameObject("beaconLight"); g.transform.SetParent(b.t, false); g.transform.localPosition = new Vector3(0, -0.07f, 0); g.transform.localRotation = Quaternion.LookRotation(new Vector3(0, -0.35f, -1f)); var l = g.AddComponent<Light>();
                l.type = LightType.Spot; l.spotAngle = 75; l.range = 9; l.intensity = 2.2f; l.color = new Color(1f, 0.12f, 0.06f); l.cullingMask = (1 << 16) | (1 << 20); l.enabled = false; lamps.Add(l);
            }
            carried = Enumerable.Repeat(-1, 8).ToArray();
        }
        static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }

        void LateUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || part.internalModel == null) return;
            if (part.internalModel != seen) Find();
            if (Time.time > look)
            {
                look = Time.time + 2f; boat = part.FindModuleImplementing<ModuleELESubControl>(); post = part.FindModuleImplementing<ModuleELEBattleStations>(); masts = vessel.FindPartModuleImplementing<ModuleELEMasts>();
                tubes = vessel.FindPartModuleImplementing<ModuleELESubTubes>(); drive = vessel.FindPartModuleImplementing<ModuleELEShipDrive>(); sonar = vessel.FindPartModulesImplementing<ModuleRadar>().Where(r => r.sonarMode != ModuleRadar.SonarModes.None).ToArray();
            }
            var mode = CameraManager.Instance.currentCameraMode; bool inside = mode == CameraManager.CameraMode.IVA || mode == CameraManager.CameraMode.Internal; if (!inside || InternalCamera.Instance == null) { foreach (var l in lamps) if (l) l.enabled = false; return; }
            float dt = Time.deltaTime; bool alert = post != null && post.alert; Vector3 eye = seen.transform.InverseTransformPoint(InternalCamera.Instance.transform.position); var c = vessel.ctrlState;

            // watertight doors stand open; at battle stations they are shut and only open for whoever walks up
            foreach (var b in All("wdoor"))
            {
                bool right = b.r.eulerAngles.y > 90 && b.r.eulerAngles.y < 270; Vector3 mid = b.p + b.r * new Vector3(-0.56f, 0.9f, 0); float dx = eye.x - mid.x, dz = eye.z - mid.z;
                bool open = !alert || (Mathf.Abs(eye.y - mid.y) < 1.4f && dx * dx + dz * dz < 1.7f * 1.7f); b.a = Mathf.MoveTowards(b.a, open ? 1 : 0, dt * 1.6f);
                b.t.localRotation = Quaternion.Euler(0, (right ? -174f : 174f) * Smooth(0, 1, b.a), 0) * b.r;
            }
            float up = masts != null ? Smooth(0, 1, masts.Up) : 0; scan += dt * up;
            foreach (var b in All("scope")) { b.t.localPosition = b.p + Vector3.down * (0.52f * (1 - up)); b.t.localRotation = Quaternion.Euler(0, up * 55f * Mathf.Sin(scan * 0.35f + b.n * 2.1f), 0) * b.r; }
            float plane = boat != null ? (boat.Hand != 0 ? boat.Hand : boat.Planes) : c.pitch;
            foreach (var k in new[] { "yokeHelm", "yokeDive" }) { var b = One(k); if (b == null) continue; b.a = Mathf.Lerp(b.a, k == "yokeHelm" ? Mathf.Clamp(c.yaw + c.roll, -1, 1) : plane, 6 * dt); bool h = k == "yokeHelm"; b.t.localPosition = b.p + Vector3.forward * (h ? 0.02f * c.pitch : 0.09f * b.a); b.t.localRotation = Quaternion.Euler(0, 0, h ? 70f * b.a : 0) * b.r; }
            void Dial(string k, float f) { var b = One(k); if (b == null) return; b.a = Mathf.Lerp(b.a, Mathf.Clamp(f, 0, 1.05f), 4 * dt); b.t.localRotation = Quaternion.Euler(0, 0, 270f * b.a - 225f) * b.r; }
            Dial("needleDepth", boat != null ? Mathf.Max(0, boat.Depth - boat.deckDepth) / 400f : 0); Dial("needleSpeed", (float)vessel.srfSpeed / 20f);
            bool pinging = sonar != null && sonar.Any(r => r != null && r.radarEnabled); foreach (var b in All("sweep")) { b.a = Mathf.MoveTowards(b.a, pinging ? 1 : 0, dt); spin = Mathf.Repeat(spin + 70f * b.a * dt, 360); b.t.localRotation = Quaternion.Euler(0, spin, 0) * b.r; }
            turbine = Mathf.MoveTowards(turbine, 90f + 1100f * (drive != null && drive.maxThrust > 0 ? Mathf.Clamp01(Mathf.Abs(drive.thrust) / (drive.maxThrust * 2f)) : 0), 260f * dt);
            foreach (var b in All("rotor")) { b.a = Mathf.Repeat(b.a + turbine * dt, 360); b.t.localRotation = Quaternion.Euler(0, 0, b.n == 1 ? b.a : -b.a) * b.r; }

            // alarm lamps turn; only the two nearest throw light
            lamp = Mathf.Repeat(lamp + (alert ? 260f : 0) * dt, 360); var be = All("beacon"); foreach (var b in be) b.t.localRotation = Quaternion.Euler(0, lamp + b.n * 60, 0) * b.r;
            if (Time.frameCount % 10 == 0) { var near = be.Select((b, i) => (d: (b.p - eye).sqrMagnitude, i)).OrderBy(q => q.d).Take(2).Select(q => q.i).ToArray(); for (int i = 0; i < lamps.Count; i++) if (lamps[i]) lamps[i].enabled = alert && near.Contains(i); }
            Load();
        }

        /// <summary>One torpedo leaves the racks for each empty tube: up to the overhead rail, across, and in through the open breech.</summary>
        void Load()
        {
            var racks = All("stow"); var br = All("breech"); if (tubes == null || tubes.Loading == null || racks.Count == 0 || br.Count == 0) return;
            int busy = tubes.Loading.Count(q => q >= 0), left = Mathf.Min(racks.Count, tubes.Racked); var moving = new HashSet<int>();
            for (int i = 0; i < br.Count && i < tubes.Loading.Length; i++)
            {
                float t = tubes.Loading[i]; var b = br[i];
                float open = t < 0 ? 0 : Smooth(0.04f, 0.14f, t) * (1 - Smooth(0.86f, 0.97f, t)); float s = b.p.x < 0 ? 1 : -1;      // hinge on the outer side; x is port
                b.t.localRotation = Quaternion.Euler(0, -s * 115f * open, 0) * b.r;
                if (t < 0) { carried[i] = -1; continue; }
                if (carried[i] < 0) for (int j = racks.Count - 1; j >= 0; j--) if (j < Mathf.Min(racks.Count, tubes.Racked + busy) && !carried.Contains(j)) { carried[i] = j; break; }
                int m = carried[i]; if (m < 0) continue; moving.Add(m); var r = racks[m]; Vector3 mouth = new(b.p.x * 0.804f, b.p.y, b.p.z), rail = new(0, Mathf.Max(b.p.y, r.p.y) + 0.10f, 0);
                float zOut = b.p.z + 2.35f, zIn = b.p.z - 1.75f;                                                   // in front of the breech, then home in the tube
                Vector3 p = Vector3.Lerp(r.p, new Vector3(r.p.x * 0.45f, rail.y, r.p.z), Smooth(0.10f, 0.28f, t)); p = Vector3.Lerp(p, new Vector3(mouth.x, mouth.y, zOut), Smooth(0.28f, 0.58f, t)); p.z = Mathf.Lerp(p.z, zIn, Smooth(0.62f, 0.84f, t));
                r.t.localPosition = p; r.t.gameObject.SetActive(t < 0.86f);
            }
            for (int j = 0; j < racks.Count; j++) if (!moving.Contains(j)) { racks[j].t.localPosition = racks[j].p; bool show = j < left; if (racks[j].t.gameObject.activeSelf != show) racks[j].t.gameObject.SetActive(show); }
        }
    }

    /// <summary>White water: spray from the tank vents as she dives or blows, a bow wave and wake on the surface, and bubbles from a hard-driven propeller.</summary>
    public class ModuleELESubSpray : PartModule
    {
        [KSPField] public float bow = 30f, stern = -30f, half = 4f, top = 4.6f;      // metres from this part's middle; hull half width at the waterline and deck height
        ParticleSystem vents, wake; ModuleELESubControl boat; ModuleELEShipDrive drive; static Material mat; float vAcc, wAcc;
        static Material Mat()
        {
            if (mat) return mat; var t = new Texture2D(64, 64, TextureFormat.ARGB32, true); for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float d = Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f)) / 31.5f, n = Mathf.PerlinNoise(x * .13f, y * .13f) * .7f + Mathf.PerlinNoise(x * .31f + 9, y * .31f) * .5f; t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - d) * Mathf.Clamp01(n))); }
            t.Apply(); var s = Shader.Find("KSP/Particles/Alpha Blended") ?? Shader.Find("Legacy Shaders/Particles/Alpha Blended") ?? Shader.Find("Particles/Alpha Blended"); return mat = new Material(s) { mainTexture = t };
        }
        ParticleSystem Make(string name, float grow)
        {
            var g = new GameObject(name); g.transform.SetParent(part.transform, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(); var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 700; m.playOnAwake = false; m.loop = true; m.startSpeed = 0;
            var e = p.emission; e.enabled = false; var sh = p.shape; sh.enabled = false; var s = p.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 1f / grow), new Keyframe(1, 1f)));
            var c = p.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.75f, .08f), new GradientAlphaKey(.4f, .5f), new GradientAlphaKey(0, 1) }); c.color = gr;
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Mat(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.maxParticleSize = 4; p.Play(); return p;
        }
        public override void OnStart(StartState s) { if (HighLogic.LoadedSceneIsFlight) { boat = part.FindModuleImplementing<ModuleELESubControl>(); vents = Make("ventSpray", 4f); wake = Make("wake", 3f); } }
        void Puff(ParticleSystem p, Vector3 at, Vector3 vel, float size, float life, float alpha) { var e = new ParticleSystem.EmitParams { position = at, velocity = vel, startSize = size, startLifetime = life, rotation = Random.value * 360, startColor = new Color(.93f, .97f, 1f, alpha) }; p.Emit(e, 1); }
        Vector3 At(float x, float y, float z) => part.transform.TransformPoint(new Vector3(x, y, -z));
        void Update()
        {
            if (boat == null || vents == null || vessel == null || vessel.packed) return; if (drive == null) drive = vessel.FindPartModuleImplementing<ModuleELEShipDrive>();
            float dt = TimeWarp.deltaTime; if (dt <= 0) return; Vector3 up = vessel.upAxis, move = part.rb != null ? part.rb.velocity : Vector3.zero, fwd = part.transform.up, side = part.transform.right; float d = boat.Depth, v = Vector3.Dot(vessel.srf_velocity, fwd), topAt = d - top;
            float pump = Mathf.Abs(boat.Pump) / Mathf.Max(Time.fixedDeltaTime, 1e-4f); bool venting = pump > 12f && topAt < 5f || boat.Blowing;
            if (venting)
            {
                vAcc += dt * (boat.Blowing ? 150 : 70);
                for (; vAcc > 1; vAcc--)
                {
                    float y = Mathf.Lerp(stern * .7f, bow * .75f, Mathf.Round(Random.value * 5) / 5f), x = (Random.value < .5f ? 1 : -1) * half * .45f; Vector3 p = At(x, y, top * .93f); float h = (float)FlightGlobals.getAltitudeAtPos(p);
                    if (h > -.6f) Puff(vents, p, move * .5f + up * Random.Range(5f, 11f) + side * (x > 0 ? 1.5f : -1.5f) + Random.insideUnitSphere * 1.2f, Random.Range(2.5f, 5f), Random.Range(.7f, 1.5f), .8f);
                    else Puff(vents, p, up * Random.Range(2f, 4f) + Random.insideUnitSphere, Random.Range(1f, 2.6f), Random.Range(1.5f, 3.2f), .45f);
                }
            }
            if (topAt < 1.2f && Mathf.Abs(v) > 1.5f)
            {
                float sp = Mathf.Clamp01(Mathf.Abs(v) / 14f); wAcc += dt * (20 + 110 * sp);
                for (; wAcc > 1; wAcc--)
                {
                    float q = Random.value, s = Random.value < .5f ? 1 : -1; Vector3 p; Vector3 vel;
                    if (q < .45f) { float a = Random.value; p = At(s * half * Mathf.Sqrt(a) * .95f, Mathf.Lerp(bow, bow * .62f, a), 0); vel = side * s * v * Random.Range(.12f, .28f) + move * .25f + up * v * Random.Range(.02f, .12f); }
                    else if (q < .75f) { p = At(s * half, Mathf.Lerp(stern * .6f, bow * .6f, Random.value), 0); vel = side * s * v * .10f; }
                    else { p = At(Random.Range(-1f, 1f) * half * .5f, stern * 1.05f, 0); vel = side * Random.Range(-1f, 1f) * v * .10f; }
                    p += up * (.25f - (float)FlightGlobals.getAltitudeAtPos(p)); Puff(wake, p, vel, Random.Range(2.5f, 6f) * (.6f + .5f * sp), Random.Range(2f, 5f), .25f + .45f * sp);
                }
            }
            else if (drive != null && topAt > 1f && boat.Noise > 2f && !boat.Blowing) { wAcc += dt * 60; for (; wAcc > 1; wAcc--) Puff(wake, At(Random.Range(-1f, 1f) * 1.6f, stern * 1.05f, Random.Range(-1f, 1f) * 1.6f), up * 1.2f - fwd * 1.5f, Random.Range(.6f, 1.6f), Random.Range(1f, 2.5f), .35f); }
        }
    }
}
