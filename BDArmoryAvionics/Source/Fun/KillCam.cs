using System.Collections.Generic;
using UnityEngine;

using System.Linq;
using UnityEngine.Rendering;

using BDArmory.UI;

namespace BDArmory.Avionics
{
    /// <summary>
    /// ELE kill cam: keeps the last few seconds of every nearby craft (each part's position and rotation, 20 per second)
    /// and, when a kill happens, freezes the game and replays it with stand-in copies of the parts' meshes: first over the
    /// killer's shoulder, then close on the victim in slow motion. Explosions and trails are drawn from replay time, so they
    /// slow down with it. Afterwards everything is put back and the game resumes exactly where it was.
    ///   Alt+R  replay the last 8 s around the active craft      Space / Esc / Enter  end the replay
    ///   Right-drag orbit · wheel zoom · Tab cycle focus (victim / killer)
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class KillCam : MonoBehaviour
    {
        public static readonly string[] ModeNames = { "Kill cam off", "Kill cam: my fights", "Kill cam: all nearby" };
        public static bool Playing => instance != null && instance.playing;
        static KillCam instance;

        const float Keep = 9f, Rate = 0.05f, RangeM = 4000f;
        const int MaxVessels = 16, MaxParts = 1500;
        const string LockID = "ELEKillCam";

        // ---------------- recording ----------------
        class Shape { public readonly List<(Mesh mesh, Material[] mats, Matrix4x4 local)> pieces = new(); }
        struct Frame { public float t; public uint[] ids; public Vector3d[] pos; public Quaternion[] rot; public uint vessel; }

        readonly Dictionary<uint, Shape> shapes = new();          // part persistentId -> meshes
        readonly Dictionary<uint, uint> partVessel = new();       // part -> vessel at last sighting
        readonly Dictionary<uint, string> vesselNames = new();
        readonly LinkedList<Frame[]> history = new();             // one entry per sample: a frame per vessel
        float nextSample;

        void Awake() { instance = this; GameEvents.onPartWillDie.Add(PartWillDie); CombatLog.OnKill += Killed; }
        void OnDestroy()
        {
            GameEvents.onPartWillDie.Remove(PartWillDie);
            CombatLog.OnKill -= Killed;
            if (playing) Stop();
            foreach (var l in copies.Values) foreach (var m in l) Destroy(m);
            foreach (var o in new Object[] { addMat, smokeMat, trailMat, vignette }) if (o != null) Destroy(o);
            if (instance == this) instance = null;
        }

        void FixedUpdate()
        {
            if (playing || AvionicsSettings.KillCamMode == 0 && !manualArmed || Time.time < nextSample) return;
            nextSample = Time.time + Rate;
            var active = FlightGlobals.ActiveVessel;
            if (active == null) return;
            var body = active.mainBody.position;

            var near = new List<(Vessel v, float d)>();
            foreach (var v in FlightGlobals.VesselsLoaded)
            {
                if (v == null || v.packed || v.vesselType == VesselType.Flag || v.vesselType == VesselType.SpaceObject) continue;
                float d = (float)(v.CoMD - active.CoMD).magnitude;
                if (d < RangeM) near.Add((v, d));
            }
            near.Sort((a, b) => a.d.CompareTo(b.d));

            var sample = new List<Frame>();
            int parts = 0;
            foreach (var (v, _) in near)
            {
                if (sample.Count >= MaxVessels || parts + v.parts.Count > MaxParts) break;
                int n = v.parts.Count; parts += n;
                var f = new Frame { t = Time.time, vessel = v.persistentId, ids = new uint[n], pos = new Vector3d[n], rot = new Quaternion[n] };
                for (int i = 0; i < n; i++)
                {
                    var p = v.parts[i];
                    uint id = p.persistentId;
                    f.ids[i] = id; f.pos[i] = (Vector3d)p.transform.position - body; f.rot[i] = p.transform.rotation;
                    if (!shapes.ContainsKey(id)) shapes[id] = Capture(p);
                    partVessel[id] = v.persistentId;
                }
                if (!vesselNames.ContainsKey(v.persistentId)) vesselNames[v.persistentId] = v.GetDisplayName();
                sample.Add(f);
            }
            if (sample.Count == 0) return;
            history.AddLast(sample.ToArray());
            while (Time.time - history.First.Value[0].t > Keep) history.RemoveFirst();
            if (Time.time > nextPurge) { nextPurge = Time.time + 20f; Purge(); }
        }

        float nextPurge;
        readonly Dictionary<uint, List<Mesh>> copies = new();   // meshes copied for parts that died

        /// <summary>Forget parts that are no longer in the recording, and free their copied meshes.</summary>
        void Purge()
        {
            var live = new HashSet<uint>();
            foreach (var frames in history) foreach (var f in frames) foreach (var id in f.ids) live.Add(id);
            foreach (var id in shapes.Keys.Where(k => !live.Contains(k)).ToList())
            {
                shapes.Remove(id); partVessel.Remove(id);
                if (copies.TryGetValue(id, out var l)) { foreach (var m in l) Destroy(m); copies.Remove(id); }
            }
        }

        static Shape Capture(Part p)
        {
            var s = new Shape();
            var toPart = p.transform.worldToLocalMatrix;
            foreach (var mr in p.GetComponentsInChildren<MeshRenderer>(false))
            {
                var mf = mr.GetComponent<MeshFilter>();
                if (!mr.enabled || mf == null || mf.sharedMesh == null) continue;
                if (mr.bounds.size.magnitude < 0.12f) continue;   // bolts and handles: invisible from the replay camera
                s.pieces.Add((mf.sharedMesh, mr.sharedMaterials, toPart * mf.transform.localToWorldMatrix));
            }
            return s;
        }

        /// <summary>Models are shared and outlive the part. Only meshes made for this one part (procedural wings, tanks) can go with it, so only those are copied.</summary>
        void PartWillDie(Part p)
        {
            if (p == null || playing || !shapes.TryGetValue(p.persistentId, out var s) || copies.ContainsKey(p.persistentId)) return;
            List<Mesh> made = null;
            for (int i = 0; i < s.pieces.Count; i++)
            {
                var (mesh, mats, local) = s.pieces[i];
                if (mesh == null || mesh.name.Length > 0 && !mesh.name.Contains("Instance") && !p.Modules.Contains("ProceduralPart")) continue;
                var copy = Instantiate(mesh); (made ??= new List<Mesh>()).Add(copy);
                s.pieces[i] = (copy, mats, local);
            }
            if (made != null) copies[p.persistentId] = made;
        }

        // ---------------- triggers ----------------
        bool manualArmed = true;   // Alt+R works even with automatic replays off
        float triggerAt = -1; uint pendingVictim; Vessel pendingKiller; string pendingText;

        void Killed(uint victim, Vessel killer, string killerName, string how)
        {
            if (AvionicsSettings.KillCamMode == 0 || playing || triggerAt > 0) return;
            var me = FlightGlobals.ActiveVessel;
            if (me == null) return;
            bool mine = victim == me.persistentId || killer == me;
            if (AvionicsSettings.KillCamMode == 1 && !mine) return;
            if (!partVessel.ContainsValue(victim)) return;   // never recorded: too far
            pendingVictim = victim; pendingKiller = killer;
            pendingText = $"{killerName} > {(vesselNames.TryGetValue(victim, out var n) ? n : "?")}   {how}";
            triggerAt = Time.time + 1.5f;   // let the break-up play out first
        }

        void Update()
        {
            if (playing) { PlayUpdate(); return; }
            if (triggerAt > 0 && Time.time >= triggerAt) { triggerAt = -1; Begin(pendingVictim, pendingKiller != null ? pendingKiller.persistentId : 0, pendingText, true); }
            if (GUIUtility.keyboardControl == 0 && (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)) && Input.GetKeyDown(KeyCode.R))
            {
                var me = FlightGlobals.ActiveVessel;
                if (me != null) Begin(me.persistentId, 0, "INSTANT REPLAY", false);
            }
        }

        // ---------------- playback ----------------
        const float Slow = 0.3f, SlowSpan = 0.75f, Before = 3.5f;

        /// <summary>Stand-in for one part. Switched on and off only when that changes; doing it every frame is what made this crawl.</summary>
        class Ghost { public Transform t; public Renderer[] r; public bool on; public int stamp; }
        class Boom { public float t, size; public Vector3d pos; public int seed; }
        class Trail { public LineRenderer line; public readonly List<(float t, Vector3d p)> pts = new(); public bool small; }

        bool playing, wasFrozen, killReplay, uiWasOn, userCam;
        readonly Dictionary<uint, Ghost> ghosts = new();
        readonly List<Renderer> hidden = new();
        readonly List<Boom> booms = new();
        readonly Dictionary<uint, Trail> trails = new();
        readonly Dictionary<uint, int> nextIndex = new();   // part id -> packed (frame, slot) in the sample after the current one
        Frame[][] clip;
        int indexedFor, stamp;
        float clipStart, clipEnd, killTime, playT, startedAt;
        uint focusVessel, otherVessel;
        string caption, killerText, victimText;
        float yaw, pitch, dist, wasFov;
        Vector3 camPos, camLook; bool camReady, closeUp;
        Vector3 camLocalPos; Quaternion camLocalRot;
        GameObject root;

        static Vector3d Body => FlightGlobals.ActiveVessel != null ? (Vector3d)FlightGlobals.ActiveVessel.mainBody.position : Vector3d.zero;

        void Begin(uint focus, uint other, string text, bool isKill)
        {
            if (history.Count < 10 || FlightCamera.fetch == null || MapView.MapIsEnabled) return;
            clip = history.Where(f => f.Length > 0).ToArray();
            clipStart = clip[0][0].t; clipEnd = clip[clip.Length - 1][0].t;
            if (clipEnd - clipStart < 1) return;
            killReplay = isKill;
            killTime = isKill ? clipEnd - 1.5f : clipEnd;
            focusVessel = focus; otherVessel = other; caption = text;
            victimText = vesselNames.TryGetValue(focus, out var vn) ? vn : ""; killerText = vesselNames.TryGetValue(other, out var kn) ? kn : "";
            FindBooms();
            // aim the slow motion at the moment the victim really came apart
            if (isKill) { var main = booms.Where(b => Mathf.Abs(b.t - killTime) < 1.5f).OrderByDescending(b => b.size).FirstOrDefault(); if (main != null) killTime = main.t; }
            Debug.Log($"[ELE] kill cam: {booms.Count} explosions, {clipEnd - clipStart:0.0} s recorded, kill at {killTime - clipStart:0.0} s");
            playT = Mathf.Max(clipStart, isKill ? killTime - Before : clipEnd - 8f);
            startedAt = Time.unscaledTime; indexedFor = -1; camReady = closeUp = userCam = false; yaw = 0; pitch = 14; dist = -1;

            if (CameraManager.Instance != null && CameraManager.Instance.currentCameraMode != CameraManager.CameraMode.Flight)
                CameraManager.Instance.SetCameraFlight();

            playing = true;
            wasFrozen = SlowMo.Frozen; SlowMo.Frozen = true; Time.timeScale = 0;
            InputLockManager.SetControlLock(ControlTypes.ALL_SHIP_CONTROLS | ControlTypes.ACTIONS_ALL | ControlTypes.STAGING | ControlTypes.TIMEWARP | ControlTypes.MAP_TOGGLE, LockID);
            uiWasOn = BDArmorySetup.GAME_UI_ENABLED;
            if (uiWasOn) GameEvents.onHideUI.Fire();

            hidden.Clear();
            foreach (var v in FlightGlobals.VesselsLoaded)
                if (v != null) foreach (var r in v.GetComponentsInChildren<Renderer>(false)) if (r.enabled) { r.enabled = false; hidden.Add(r); }

            // The live fight's smoke, chaff and tracers are frozen where they were after the kill: they don't belong in the replay
            foreach (var r in FindObjectsOfType<Renderer>())
                if (r.enabled && (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer)) { r.enabled = false; hidden.Add(r); }

            // Stand-ins only for craft that come near the action, shadows only for the two that matter
            root = new GameObject("ELEKillCam");
            var near = new HashSet<uint> { focusVessel, otherVessel };
            foreach (var frames in clip)
            {
                if (frames[0].t < playT - 0.2f) continue;
                Vector3d c = Vector3d.zero; bool have = false;
                foreach (var f in frames) if (f.vessel == focusVessel && f.pos.Length > 0) { c = f.pos[0]; have = true; }
                if (have) foreach (var f in frames) if (f.pos.Length > 0 && (f.pos[0] - c).sqrMagnitude < 1500.0 * 1500.0) near.Add(f.vessel);
            }
            foreach (var frames in clip)
                foreach (var f in frames)
                {
                    if (f.t < playT - 0.2f || !near.Contains(f.vessel)) continue;
                    foreach (var id in f.ids)
                        if (!ghosts.ContainsKey(id) && shapes.TryGetValue(id, out var s)) ghosts[id] = Build(s, f.vessel == focusVessel || f.vessel == otherVessel);
                }
            foreach (var frames in clip)
                foreach (var f in frames)
                {
                    if (!near.Contains(f.vessel) || f.pos.Length == 0) continue;
                    if (!trails.TryGetValue(f.vessel, out var tr)) trails[f.vessel] = tr = new Trail { small = f.ids.Length <= 3 };
                    tr.pts.Add((f.t, f.pos[0]));
                }
            foreach (var tr in trails.Values) if (tr.pts.Count > 5) tr.line = MakeLine(tr.small);

            var cam = FlightCamera.fetch;
            camLocalPos = cam.mainCamera.transform.localPosition; camLocalRot = cam.mainCamera.transform.localRotation;
            wasFov = cam.mainCamera.fieldOfView;
            cam.DeactivateUpdate();
        }

        Ghost Build(Shape s, bool shadows)
        {
            var g = new GameObject("part"); g.transform.SetParent(root.transform, false);
            var list = new List<Renderer>();
            foreach (var (mesh, mats, local) in s.pieces)
            {
                if (mesh == null) continue;
                var piece = new GameObject("piece"); var t = piece.transform;
                t.SetParent(g.transform, false);
                t.localPosition = local.GetColumn(3); t.localRotation = local.rotation; t.localScale = local.lossyScale;
                piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = piece.AddComponent<MeshRenderer>();
                r.sharedMaterials = mats; r.enabled = false;
                r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.lightProbeUsage = LightProbeUsage.Off;
                list.Add(r);
            }
            return new Ghost { t = g.transform, r = list.ToArray() };
        }

        static void Show(Ghost g, bool on)
        {
            if (g.on == on) return;
            g.on = on;
            foreach (var r in g.r) if (r != null) r.enabled = on;
        }

        /// <summary>A part that is in one sample and in none after it was destroyed there. Neighbouring losses make one explosion.</summary>
        void FindBooms()
        {
            booms.Clear();
            var last = new Dictionary<uint, (int i, Vector3d p)>();
            for (int i = 0; i < clip.Length; i++) foreach (var f in clip[i]) for (int k = 0; k < f.ids.Length; k++) last[f.ids[k]] = (i, f.pos[k]);
            foreach (var kv in last.OrderBy(x => x.Value.i))
            {
                if (kv.Value.i >= clip.Length - 1) continue;
                float t = clip[kv.Value.i][0].t;
                var b = booms.Find(x => Mathf.Abs(x.t - t) < 0.2f && (x.pos - kv.Value.p).sqrMagnitude < 64);
                if (b != null) b.size = Mathf.Min(16f, b.size + 0.7f);
                else if (booms.Count < 30) booms.Add(new Boom { t = t, pos = kv.Value.p, size = 4f, seed = (int)kv.Key });
            }
        }

        void PlayUpdate()
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return) || playT >= clipEnd) { Stop(); return; }
            if (Input.GetKeyDown(KeyCode.Tab) && otherVessel != 0) { (focusVessel, otherVessel) = (otherVessel, focusVessel); camReady = false; dist = -1; }

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);   // a hitch pauses the replay instead of skipping part of it
            float edge = Mathf.Abs(playT - killTime);
            playT += dt * (killReplay ? Mathf.Lerp(Slow, 1f, Mathf.InverseLerp(SlowSpan, SlowSpan + 0.5f, edge)) : 1f);

            var body = Body;
            MoveGhosts(body);
            MoveTrails(body);
            MoveCamera(body, dt);
            DrawBooms(body);
        }

        void MoveGhosts(Vector3d body)
        {
            int i = Index(playT);
            var a = clip[i]; var b = clip[Mathf.Min(i + 1, clip.Length - 1)];
            if (indexedFor != i)
            {
                indexedFor = i; nextIndex.Clear();
                for (int v = 0; v < b.Length; v++) for (int k = 0; k < b[v].ids.Length; k++) nextIndex[b[v].ids[k]] = v << 16 | k;
            }
            float u = b[0].t > a[0].t ? Mathf.Clamp01((playT - a[0].t) / (b[0].t - a[0].t)) : 0;
            stamp++;
            foreach (var f in a)
                for (int k = 0; k < f.ids.Length; k++)
                {
                    if (!ghosts.TryGetValue(f.ids[k], out var g)) continue;
                    Vector3d p = f.pos[k]; Quaternion r = f.rot[k];
                    if (nextIndex.TryGetValue(f.ids[k], out int n)) { var nf = b[n >> 16]; p += (nf.pos[n & 0xffff] - p) * u; r = Quaternion.Slerp(r, nf.rot[n & 0xffff], u); }
                    g.t.SetPositionAndRotation((Vector3)(body + p), r);
                    g.stamp = stamp;
                }
            foreach (var g in ghosts.Values) Show(g, g.stamp == stamp);
        }

        // ---------------- camera ----------------

        /// <summary>Opens behind the killer with the victim ahead, cuts to the victim for the kill, then drifts round it. Right-drag or the wheel takes over.</summary>
        void MoveCamera(Vector3d body, float dt)
        {
            Vector3 victim = FocusPoint(focusVessel, playT, out _, out float size);
            Vector3 killer = FocusPoint(otherVessel, playT, out bool haveKiller, out float ksize);
            Vector3 up = (victim - (Vector3)body).normalized;
            if (dist < 0) dist = Mathf.Clamp(size * 2.4f, 14, 120);
            float wheel = Input.GetAxis("Mouse ScrollWheel");
            if (Input.GetMouseButton(1) || Mathf.Abs(wheel) > 0.001f) userCam = true;

            bool shoulder = !userCam && killReplay && haveKiller && otherVessel != focusVessel && (killer - victim).sqrMagnitude > 900 && playT < killTime - 1.4f;
            Vector3 pos, look; float fov;
            if (shoulder)
            {
                Vector3 line = (victim - killer).normalized, side = Vector3.Cross(up, line).normalized;
                float d = Mathf.Max(12, ksize * 1.7f);
                pos = killer - line * d + side * d * 0.3f + up * d * 0.3f;
                look = killer + line * d * 6f;
                fov = 50;
            }
            else
            {
                if (Input.GetMouseButton(1)) { yaw += Input.GetAxis("Mouse X") * 4; pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 4, -75, 80); }
                else if (!userCam) yaw += dt * 9f;
                dist = Mathf.Clamp(dist * (1 - wheel), 6, 3000);
                // start in front and to one side of the victim's flight path, so it comes towards the viewer
                Vector3 before = FocusPoint(focusVessel, Mathf.Max(clipStart, Mathf.Min(playT, killTime) - 0.6f), out _, out _), at = FocusPoint(focusVessel, Mathf.Min(playT, killTime), out _, out _);
                Vector3 path = Vector3.ProjectOnPlane(at - before, up);
                if (!closeUp || path.sqrMagnitude > 1) { if (path.sqrMagnitude > 1) lastPath = path.normalized; else if (lastPath == Vector3.zero) lastPath = Vector3.ProjectOnPlane(Vector3.forward, up).normalized; }
                Vector3 dir = Quaternion.AngleAxis(yaw + 35f, up) * lastPath;
                dir = Quaternion.AngleAxis(-pitch, Vector3.Cross(up, dir)) * dir;
                float pull = userCam || !killReplay ? 1f : 1f + 0.9f * Mathf.SmoothStep(0, 1, (playT - killTime) / 1.2f);   // back off as the fireball grows
                pos = victim + dir * dist * pull; look = victim; fov = 48;
            }
            if (closeUp == shoulder) camReady = false;   // a cut, not a sweep across the sky
            closeUp = !shoulder;

            // stay out of the ground and the sea
            float floor = -((float)FlightGlobals.getAltitudeAtPos(pos, FlightGlobals.currentMainBody)) + 3f;
            if (floor > 0 && FlightGlobals.currentMainBody.ocean) pos += up * floor;
            if (Physics.Raycast(pos + up * 3000f, -up, out var hit, 3003f, 1 << 15)) pos = hit.point + up * 3f;

            // smoothed relative to the victim or killer, so speed doesn't make the camera lag behind
            Vector3 anchor = shoulder ? killer : victim;
            float k = camReady ? 1 - Mathf.Exp(-dt * (userCam ? 18f : 7f)) : 1;
            camPos = Vector3.Lerp(camPos, pos - anchor, k); camLook = Vector3.Lerp(camLook, look - anchor, k); camReady = true;

            Vector3 shake = Vector3.zero;
            foreach (var b in booms)
            {
                float age = playT - b.t; if (age < 0 || age > 0.8f) continue;
                float power = b.size / 16f * (1 - age / 0.8f) * Mathf.Clamp01(60f / Mathf.Max(20f, dist));
                shake += new Vector3(Mathf.PerlinNoise(Time.unscaledTime * 18, b.seed & 255) - 0.5f, Mathf.PerlinNoise(b.seed & 255, Time.unscaledTime * 18) - 0.5f, 0) * power;
            }
            var cam = FlightCamera.fetch;
            cam.transform.position = anchor + camPos;
            cam.transform.rotation = Quaternion.LookRotation(camLook - camPos, up) * Quaternion.Euler(shake * 1.6f);
            cam.mainCamera.transform.localPosition = Vector3.zero; cam.mainCamera.transform.localRotation = Quaternion.identity;
            cam.SetFoV(fov);
        }
        Vector3 lastPath;

        // ---------------- trails and explosions, both a function of replay time ----------------
        Material addMat, smokeMat, trailMat; Texture2D vignette;
        Billboards fire, smokePuffs;

        static Material Mat(params string[] shaders)
        {
            foreach (var n in shaders) { var sh = Shader.Find(n); if (sh != null) return new Material(sh) { mainTexture = AvionicsDraw.GlowTexture }; }
            return null;
        }

        void EnsureFX()
        {
            if (trailMat != null) return;
            addMat = Mat("KSP/Particles/Additive", "Legacy Shaders/Particles/Additive");
            smokeMat = Mat("KSP/Particles/Alpha Blended", "Legacy Shaders/Particles/Alpha Blended");
            trailMat = Mat("KSP/Particles/Alpha Blended", "Legacy Shaders/Particles/Alpha Blended");
            if (smokeMat != null) smokeMat.mainTexture = ExplosionDirector.PuffTexture();
        }

        /// <summary>All sprites of one kind in a single mesh, rebuilt each frame: one draw call however big the explosion is.</summary>
        class Billboards
        {
            readonly Mesh mesh = new(); readonly GameObject go;
            readonly List<Vector3> v = new(); readonly List<Vector2> uv = new(); readonly List<Color> c = new(); readonly List<int> tri = new();
            public Billboards(Transform parent, Material m, int order)
            {
                mesh.MarkDynamic();
                go = new GameObject("sprites"); go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.sortingOrder = order;
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            }
            public void Start(Vector3 at) { go.transform.position = at; v.Clear(); uv.Clear(); c.Clear(); tri.Clear(); }
            public void Add(Vector3 at, Transform cam, float size, Color col, float spin)
            {
                float a = spin * Mathf.Deg2Rad; at -= go.transform.position;
                Vector3 x = (cam.right * Mathf.Cos(a) + cam.up * Mathf.Sin(a)) * size, y = (cam.up * Mathf.Cos(a) - cam.right * Mathf.Sin(a)) * size;
                int n = v.Count;
                v.Add(at - x - y); v.Add(at + x - y); v.Add(at + x + y); v.Add(at - x + y);
                uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.one); uv.Add(Vector2.up);
                for (int i = 0; i < 4; i++) c.Add(col);
                tri.Add(n); tri.Add(n + 2); tri.Add(n + 1); tri.Add(n); tri.Add(n + 3); tri.Add(n + 2);
            }
            public void Finish() { mesh.Clear(); mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetColors(c); mesh.SetTriangles(tri, 0); }
            public void Free() => Destroy(mesh);
        }

        LineRenderer MakeLine(bool small)
        {
            EnsureFX();
            if (trailMat == null) return null;
            var go = new GameObject("trail"); go.transform.SetParent(root.transform, false);
            var l = go.AddComponent<LineRenderer>();
            l.useWorldSpace = true; l.sharedMaterial = trailMat; l.textureMode = LineTextureMode.Stretch; l.shadowCastingMode = ShadowCastingMode.Off; l.receiveShadows = false; l.numCapVertices = 0;
            l.startWidth = small ? 3.2f : 1.6f; l.endWidth = small ? 0.5f : 0.2f;   // starts at the old end
            l.startColor = new Color(0.8f, 0.8f, 0.82f, 0f); l.endColor = new Color(0.95f, 0.95f, 0.97f, small ? 0.6f : 0.16f);
            return l;
        }

        readonly Vector3[] linePts = new Vector3[64];
        void MoveTrails(Vector3d body)
        {
            foreach (var tr in trails.Values)
            {
                if (tr.line == null) continue;
                int n = 0; float from = playT - (tr.small ? 2.4f : 1.2f);
                Vector3d prev = default; float prevT = 0;
                foreach (var (t, p) in tr.pts)
                {
                    if (t > playT) { if (n > 0 && n < linePts.Length) linePts[n++] = (Vector3)(body + prev + (p - prev) * ((playT - prevT) / Mathf.Max(0.001f, t - prevT))); break; }
                    if (t >= from && n < linePts.Length) linePts[n++] = (Vector3)(body + p);
                    prev = p; prevT = t;
                }
                tr.line.positionCount = n; tr.line.SetPositions(linePts);
            }
        }

        void DrawBooms(Vector3d body)
        {
            EnsureFX();
            var cam = FlightCamera.fetch.mainCamera.transform;
            smokePuffs ??= new Billboards(root.transform, smokeMat, 1); fire ??= new Billboards(root.transform, addMat, 2);
            Vector3 centre = cam.position; smokePuffs.Start(centre); fire.Start(centre);
            foreach (var b in booms)
            {
                float age = playT - b.t;
                if (age < 0 || age > 3.5f) continue;
                Vector3 p = (Vector3)(body + b.pos), up = (Vector3)b.pos.normalized;
                if (age < 0.12f) fire.Add(p, cam, b.size * 1.6f, new Color(1f, 0.85f, 0.6f, 0.4f * (1 - age / 0.12f)), 0);
                var rng = new System.Random(b.seed);
                float R() => (float)rng.NextDouble() * 2 - 1;
                for (int i = 0; i < 9; i++)
                {
                    Vector3 off = new Vector3(R(), R(), R()) * b.size; float life = 0.75f + 0.35f * (R() + 1), spin = R() * 180, big = 0.55f + 0.25f * (R() + 1);
                    float spread = 1 - Mathf.Exp(-age * 3.2f), grow = b.size * big * (0.35f + 0.9f * spread);
                    Vector3 at = p + off * (0.2f + 0.75f * spread);
                    float heat = Mathf.Clamp01(1 - age / life);
                    float smoke = Mathf.Clamp01(age / 0.35f) * Mathf.Clamp01(1 - age / 3.5f);
                    if (smoke > 0) smokePuffs.Add(at + up * age * 1.6f, cam, grow * (1.25f + age * 0.35f), new Color(0.09f, 0.085f, 0.08f, 0.42f * smoke), spin + age * 14);
                    if (heat > 0) fire.Add(at, cam, grow, new Color(1f, 0.28f + 0.45f * heat * heat, 0.06f + 0.3f * heat * heat * heat, 0.32f * heat), spin);
                }
            }
            smokePuffs.Finish(); fire.Finish();
        }

        int Index(float t)
        {
            int lo = 0, hi = clip.Length - 1;
            while (lo < hi) { int m = (lo + hi + 1) / 2; if (clip[m][0].t <= t) lo = m; else hi = m - 1; }
            return lo;
        }

        Vector3 FocusPoint(uint vessel, float t, out bool found, out float size)
        {
            found = false; size = 10;
            var body = Body;
            int at = Index(t);
            for (int i = at; i >= 0; i--)
                foreach (var f in clip[i])
                {
                    if (f.vessel != vessel || f.ids.Length == 0) continue;
                    Vector3d c = Centre(f, out size);
                    found = true;
                    if (i == at && i + 1 < clip.Length)
                        foreach (var g in clip[i + 1])
                            if (g.vessel == vessel && g.ids.Length == f.ids.Length) c += (Centre(g, out _) - c) * Mathf.Clamp01((t - f.t) / Mathf.Max(0.001f, g.t - f.t));
                    return (Vector3)(body + c);
                }
            return FlightGlobals.ActiveVessel != null ? FlightGlobals.ActiveVessel.transform.position : Vector3.zero;
        }

        static Vector3d Centre(Frame f, out float size)
        {
            Vector3d c = Vector3d.zero; foreach (var p in f.pos) c += p; c /= f.pos.Length;
            double r = 0; foreach (var p in f.pos) r = System.Math.Max(r, (p - c).sqrMagnitude);
            size = Mathf.Max(4, 2 * Mathf.Sqrt((float)r));
            return c;
        }

        void Stop()
        {
            playing = false;
            if (root != null) Destroy(root);
            fire?.Free(); smokePuffs?.Free(); fire = smokePuffs = null;
            ghosts.Clear(); trails.Clear(); booms.Clear(); nextIndex.Clear();
            foreach (var r in hidden) if (r != null) r.enabled = true;
            hidden.Clear();
            var cam = FlightCamera.fetch;
            if (cam != null) { cam.mainCamera.transform.localPosition = camLocalPos; cam.mainCamera.transform.localRotation = camLocalRot; cam.SetFoV(wasFov); cam.ActivateUpdate(); }
            if (uiWasOn) GameEvents.onShowUI.Fire();
            InputLockManager.RemoveControlLock(LockID);
            SlowMo.Frozen = wasFrozen;
            if (!wasFrozen) Time.timeScale = SlowMo.Active ? SlowMo.Factor : 1f;
            clip = null;
        }

        // ---------------- overlay ----------------
        GUIStyle head, names, hint;

        void OnGUI()
        {
            if (!playing || Event.current.type != EventType.Repaint) return;
            head ??= new GUIStyle(ELETheme.Title) { fontSize = 15 };
            names ??= new GUIStyle(ELETheme.Title) { fontSize = 24 };
            hint ??= new GUIStyle(ELETheme.Small) { fontSize = 12, alignment = TextAnchor.MiddleRight };
            if (vignette == null)
            {
                vignette = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float dx = (x - 31.5f) / 32, dy = (y - 31.5f) / 32; vignette.SetPixel(x, y, new Color(0, 0, 0, 0.6f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.75f, 1.4f, Mathf.Sqrt(dx * dx + dy * dy))))); }
                vignette.Apply();
            }
            float w = Screen.width, h = Screen.height, ease = Mathf.SmoothStep(0, 1, (Time.unscaledTime - startedAt) / 0.35f), bar = h * 0.055f * ease;
            GUI.DrawTexture(new Rect(0, 0, w, h), vignette, ScaleMode.StretchToFill, true);
            ELETheme.Fill(new Rect(0, 0, w, bar), Color.black); ELETheme.Fill(new Rect(0, h - bar, w, bar), Color.black);

            float x0 = w * 0.04f, y0 = h - bar - 78;
            Color mark = killReplay ? new Color(0.95f, 0.33f, 0.3f) : ELETheme.Accent;
            ELETheme.Fill(new Rect(x0, y0, 3, 56), new Color(mark.r, mark.g, mark.b, ease));
            void Text(Rect r, string t, GUIStyle st, Color c) { c.a *= ease; AvionicsDraw.ShadowLabel(r, t, st, c); }
            Text(new Rect(x0 + 14, y0, 500, 20), killReplay ? "Kill cam" : "Instant replay", head, mark);
            Text(new Rect(x0 + 14, y0 + 22, w * 0.7f, 32), killReplay && killerText.Length > 0 ? $"{killerText}  took down  {victimText}" : killReplay ? caption : victimText, names, Color.white);

            // timeline, with a mark where the kill happens
            float from = killReplay ? Mathf.Max(clipStart, killTime - Before) : Mathf.Max(clipStart, clipEnd - 8f);
            Rect line = new(x0, h - bar * 0.5f - 1, w * 0.5f, 2);
            ELETheme.Fill(line, new Color(1, 1, 1, 0.22f * ease));
            ELETheme.Fill(new Rect(line.x, line.y, line.width * Mathf.InverseLerp(from, clipEnd, playT), 2), new Color(1, 1, 1, 0.9f * ease));
            if (killReplay) ELETheme.Fill(new Rect(line.x + line.width * Mathf.InverseLerp(from, clipEnd, killTime) - 1, line.y - 4, 3, 10), new Color(mark.r, mark.g, mark.b, ease));
            Text(new Rect(w * 0.55f, h - bar, w * 0.41f, bar), otherVessel != 0 ? "Right-drag look around    Wheel zoom    Tab switch craft    Space skip" : "Right-drag look around    Wheel zoom    Space skip", hint, ELETheme.Muted);
        }
    }
}
