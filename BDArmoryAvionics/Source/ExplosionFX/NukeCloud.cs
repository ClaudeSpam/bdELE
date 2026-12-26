using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;
using BDArmory.FX;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Mushroom clouds for every nuclear warhead, built from ELE's volumetric smoke (ELE/Volumetric) scaled up to the blast radius:
    /// cap, rolling ring under it, stem, foot and a dust skirt. Replaces BDArmory's sprite fireball and plume; its flash, light and damage stay.
    /// The clouds are marched at a third or less of the screen's resolution into a small texture, which is then laid over the scene at the
    /// cloud's distance; the full-size version cost 30-90 ms a frame, and smoke has no fine detail to lose.
    /// Clouds are anchored to latitude/longitude, so they stay put when the floating origin moves.
    /// Without the shader bundle, or with explosion effects off, BDArmory's own effect runs untouched.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class NukeCloud : MonoBehaviour
    {
        const int Max = 3;               // clouds alive at once; the oldest makes room
        const float ViewRange = 150000f;
        const float Edge = 1.75f;        // the noise eats the outer part of a volume: visible radius is about 1/1.75 of the sphere

        enum Part_ { Dome, Ring, Stem, Foot, Dust }
        class Vol { public Matrix4x4 mat; public Material m; public Mesh mesh; public bool show; }
        class Cloud { public CelestialBody body; public double lat, lon, alt; public float R, t0, rise, life, burst, dist; public bool ground, sea; public Vol[] v; public AudioClip clip; public bool heard; public GameObject quad; public Material quadMat; public MeshRenderer quadMr; public RenderTexture rt; public Vector3 centre; }

        static NukeCloud instance;
        static Mesh inside, outside, quadMesh;
        static Shader blend;
        CommandBuffer cb;
        readonly List<Cloud> clouds = new List<Cloud>();
        AudioSource audioSrc;

        public static bool Ready => instance != null && VolumetricFX.Enabled && Blend != null;
        // One OneMinusSrcAlpha: the shader hands out colour already multiplied by alpha
        static Shader Blend => blend != null ? blend : blend = Shader.Find("Legacy Shaders/Particles/Alpha Blended Premultiply") ?? Shader.Find("Particles/Alpha Blended Premultiply");
        static int Quality => AvionicsSettings.ExplosionQuality;

        void Awake() { instance = this; cb = new CommandBuffer { name = "ELE nuke clouds" }; Camera.onPreCull += Before; Camera.onPostRender += After; }
        void OnDestroy()
        {
            Camera.onPreCull -= Before; Camera.onPostRender -= After;
            foreach (var c in clouds) Remove(c);
            clouds.Clear(); cb.Release();
            if (instance == this) instance = null;
        }
        static void Remove(Cloud c)
        {
            foreach (var v in c.v) if (v != null) Destroy(v.m);
            if (c.rt != null) { RenderTexture.ReleaseTemporary(c.rt); c.rt = null; }
            Destroy(c.quadMat); Destroy(c.quad);
        }

        static void Meshes()
        {
            if (inside != null) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var src = go.GetComponent<MeshFilter>().sharedMesh;
            var p = src.vertices; for (int i = 0; i < p.Length; i++) p[i] = p[i].normalized * 1.01f;   // radius 1, not Unity's 0.5
            inside = new Mesh { name = "ELE nuke inside", vertices = p, triangles = src.triangles };
            // The shader only draws back faces. Turned inside out, the near side is drawn instead, so hills and sea behind the cloud can't cut it off.
            var tri = src.triangles; Array.Reverse(tri);
            outside = new Mesh { name = "ELE nuke outside", vertices = p, triangles = tri };
            Destroy(go);
            quadMesh = new Mesh { name = "ELE nuke quad", vertices = new[] { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(-1, 1, 0), new Vector3(1, 1, 0) },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, colors = new[] { Color.white, Color.white, Color.white, Color.white }, triangles = new[] { 0, 2, 1, 2, 3, 1 } };
        }

        /// <summary>Start a cloud. Returns false when it can't be shown (then the old effect should run).</summary>
        public static bool Spawn(Vector3 pos, float radius, string sound = null)
        {
            if (!Ready) return false;
            var body = FlightGlobals.currentMainBody;
            if (body == null || !body.atmosphere || FlightGlobals.getStaticPressure(pos) < 1) return false; // no mushroom without air
            Meshes();
            var c = new Cloud { body = body, R = Mathf.Clamp(radius, 80f, 9000f), t0 = Time.time };
            body.GetLatLonAlt(pos, out c.lat, out c.lon, out double alt);
            double terrain = body.TerrainAltitude(c.lat, c.lon, true);
            c.sea = body.ocean && terrain < 0;
            c.alt = c.sea ? 0 : terrain;
            c.burst = Mathf.Max(0, (float)(alt - c.alt));
            c.ground = c.burst < c.R * 0.6f;
            c.rise = 20f * Mathf.Sqrt(c.R / 1000f);
            c.life = Mathf.Clamp(c.rise * 4.5f, 45f, 220f);
            if (!string.IsNullOrEmpty(sound)) c.clip = GameDatabase.Instance.GetAudioClip(sound);
            float seed = UnityEngine.Random.Range(0f, 40f);
            c.v = new Vol[5];
            for (int i = 0; i < 5; i++)
            {
                if (!c.ground && i >= (int)Part_.Stem) continue;     // high air burst: only the cap
                var v = new Vol { m = new Material(VolumetricShaders.Volume) };
                v.m.SetFloat("_Shape", 0); v.m.SetFloat("_Seed", seed + i * 7.3f);
                c.v[i] = v;
            }
            c.quad = new GameObject("ELE nuke cloud");
            c.quad.AddComponent<MeshFilter>().sharedMesh = quadMesh;
            c.quadMr = c.quad.AddComponent<MeshRenderer>(); c.quadMat = new Material(Blend); c.quadMr.sharedMaterial = c.quadMat;
            c.quadMr.shadowCastingMode = ShadowCastingMode.Off; c.quadMr.receiveShadows = false; c.quadMr.enabled = false;
            instance.clouds.Add(c);
            if (instance.clouds.Count > Max) { Remove(instance.clouds[0]); instance.clouds.RemoveAt(0); }
            Debug.Log($"[BDArmoryAvionics]: nuke cloud, blast radius {c.R:F0} m, burst {c.burst:F0} m above {(c.sea ? "sea" : "ground")}, life {c.life:F0} s");
            instance.Tick(c);
            return true;
        }

        void LateUpdate()
        {
            for (int i = clouds.Count - 1; i >= 0; i--)
            {
                var c = clouds[i];
                if (Time.time - c.t0 > c.life || c.body != FlightGlobals.currentMainBody) { Remove(c); clouds.RemoveAt(i); continue; }
                int rank = 0; foreach (var o in clouds) if (o != c && o.dist > c.dist) rank++;   // far clouds first
                Tick(c, rank);
            }
        }

        // _Flatten value that cuts a volume off at the ground when its centre is y above it (the shader fades in over a third of the radius).
        static float Cut(float y, float half) => Mathf.Clamp(1f - y / (half * Edge) - 0.25f, 0.01f, 0.98f);
        static float Ease(float x) => 1f - Mathf.Exp(-3f * Mathf.Max(0, x));

        void Tick(Cloud c, int rank = 0)
        {
            float age = Time.time - c.t0, R = c.R, budget = 1f / Mathf.Sqrt(Mathf.Max(1, clouds.Count));
            Vector3 g = c.body.GetWorldSurfacePosition(c.lat, c.lon, c.alt);
            Vector3 up = ((Vector3d)g - c.body.position).normalized;
            var cam = FlightCamera.fetch != null ? FlightCamera.fetch.mainCamera : null;
            Vector3 cp = cam != null ? cam.transform.position : g;
            float dist = (cp - g).magnitude;
            c.dist = dist; c.quadMat.renderQueue = 3010 + rank;
            Boom(c, age, dist);

            float e = Ease(age / c.rise), pop = Ease(age / (0.12f * c.rise)), a = age / c.life;
            float h = (c.ground ? 0.10f * R : c.burst) + 1.35f * R * e;                  // height of the cap
            float cap = R * Mathf.Lerp(0.36f * pop, 0.95f, e), thick = R * Mathf.Lerp(0.36f * pop, 0.46f, e);
            float heat = 3.6f * Mathf.Exp(-3.2f * age / c.rise);
            float fade = Mathf.Clamp01((1f - a) * 3f);
            // thinning from the outside while it ages
            float dens = Mathf.Lerp(5.5f, 2.2f, a);

            // light: day, low red sun, night
            Vector3 sunPos = Planetarium.fetch != null && Planetarium.fetch.Sun != null ? (Vector3)Planetarium.fetch.Sun.position : up * 1e9f;
            Vector3 sun = (sunPos - g).normalized;
            float el = Vector3.Dot(sun, up);
            Color light = Color.Lerp(new Color(1f, 0.55f, 0.32f), new Color(1f, 0.97f, 0.9f), Mathf.InverseLerp(0f, 0.3f, el)) * Mathf.Lerp(0.04f, 1f, Mathf.InverseLerp(-0.12f, 0.12f, el));
            Color fire = Color.Lerp(new Color(1f, 0.36f, 0.08f), new Color(1f, 0.80f, 0.45f), Mathf.Clamp01(heat / 3f));
            Color smoke = Color.Lerp(new Color(0.50f, 0.42f, 0.36f), new Color(0.80f, 0.78f, 0.75f), Mathf.Clamp01(age / c.rise));
            Color dust = c.sea ? new Color(0.88f, 0.92f, 0.95f) : new Color(0.60f, 0.51f, 0.40f);

            var rot = Quaternion.FromToRotation(Vector3.up, up);
            c.centre = g + up * (c.ground ? h * 0.6f : h);
            for (int i = 0; i < 5; i++)
            {
                var v = c.v[i]; if (v == null) continue;
                Vector3 half; float y, flat = 0, ht = heat, d = dens, noise = 4.3f, f = fade; Color col = smoke;
                switch ((Part_)i)
                {
                    case Part_.Dome: half = new Vector3(cap, thick, cap); y = h + thick * 0.25f; break;
                    case Part_.Ring:
                        half = new Vector3(cap * 1.2f, thick * 0.45f, cap * 1.2f); y = h - thick * 0.22f; ht = heat * 0.7f; noise = 5f; f *= Mathf.Clamp01(e * 3f - 0.3f);
                        col = Color.Lerp(smoke, dust, 0.25f); break;
                    case Part_.Stem:
                        half = new Vector3(R * 0.21f, h * 0.68f, R * 0.21f); y = h * 0.42f; flat = Cut(y, half.y); ht = heat * 0.6f; noise = 3.2f;
                        f *= Mathf.Clamp01(e * 4f - 0.3f); col = Color.Lerp(smoke, dust, 0.55f); break;
                    case Part_.Foot:
                        half = new Vector3(R * 0.62f * pop, R * 0.30f * Mathf.Max(pop, 0.1f), R * 0.62f * pop); y = half.y * 0.45f; flat = Cut(y, half.y); ht = heat * 0.35f; col = Color.Lerp(smoke, dust, 0.8f); break;
                    default:
                        float s = Ease(age / (0.5f * c.rise));
                        half = new Vector3(R * 1.45f * s, R * 0.19f * s, R * 1.45f * s); y = half.y * 0.45f; flat = Cut(y, half.y); ht = 0; noise = 7f; col = dust; f *= Mathf.Clamp01(1.4f - a * 1.5f); break;
                }
                half = Vector3.Max(half * Edge, Vector3.one);
                var at = g + up * y;
                v.mat = Matrix4x4.TRS(at, rot, half);
                v.show = f > 0.01f && dist < ViewRange;
                if (!v.show) continue;
                v.mesh = v.mat.inverse.MultiplyPoint3x4(cp).magnitude < 1.05f ? inside : outside;
                v.m.SetFloat("_Heat", ht); v.m.SetFloat("_Fade", f); v.m.SetFloat("_Density", d); v.m.SetFloat("_Flatten", flat);
                v.m.SetFloat("_NoiseScale", noise); v.m.SetFloat("_Boil", 0.22f * Mathf.Lerp(1f, 0.35f, a)); v.m.SetFloat("_Ambient", 0.30f);
                v.m.SetColor("_SmokeColor", col); v.m.SetColor("_FireColor", fire); v.m.SetColor("_SunColor", light);
                v.m.SetVector("_SunDir", Quaternion.Inverse(rot) * sun);
                float steps = (Quality >= 3 ? 40 : Quality == 2 ? 33 : 26) * budget * Mathf.Lerp(0.6f, 1f, dist / (R * 2.5f)); // fewer when it fills the view
                v.m.SetFloat("_Steps", Mathf.Max(8f, steps * Mathf.Clamp(1.35f - dist / (R * 25f), 0.45f, 1f) * (i >= (int)Part_.Foot ? 0.75f : 1f)));
            }
        }

        static bool Shows(Camera cam)
        {
            if (cam == null || cam.orthographic || cam.cameraType == CameraType.Reflection || (cam.cullingMask & 1) == 0) return false;
            var fc = FlightCamera.fetch;
            if (fc != null && cam == fc.mainCamera) return true;
            return cam.targetTexture != null && cam.targetTexture.dimension == TextureDimension.Tex2D;   // kill cam, targeting pod
        }

        // Just before a camera draws: march each cloud into its small texture as seen by that camera, and stand the result up at the cloud's distance.
        void Before(Camera cam)
        {
            if (clouds.Count == 0 || !Shows(cam)) return;
            var ct = cam.transform; Vector3 cp = ct.position, fwd = ct.forward;
            var proj = cam.projectionMatrix;
            foreach (var c in clouds)
            {
                if (c.quad == null || !c.quad.activeSelf) continue;
                if (c.rt != null) { RenderTexture.ReleaseTemporary(c.rt); c.rt = null; }
                float depth = Vector3.Dot(fwd, c.centre - cp), size = c.R * 1.8f;
                if (depth < -size || !System.Array.Exists(c.v, v => v != null && v.show)) continue;
                float near = Mathf.Clamp(depth - 0.8f * c.R, 0.2f * c.R, cam.farClipPlane * 0.9f);
                int div = c.dist < c.R * 2f ? 4 : 3;
                if (Quality >= 3) div--;
                int w = Mathf.Max(64, cam.pixelWidth / div), hgt = Mathf.Max(64, cam.pixelHeight / div);
                c.rt = RenderTexture.GetTemporary(w, hgt, 0, RenderTextureFormat.ARGB32);
                c.rt.filterMode = FilterMode.Bilinear; c.rt.wrapMode = TextureWrapMode.Clamp;
                cb.Clear();
                cb.SetRenderTarget(c.rt);
                cb.ClearRenderTarget(false, true, Color.clear);
                cb.SetGlobalVector("_WorldSpaceCameraPos", cp);
                cb.SetViewProjectionMatrices(cam.worldToCameraMatrix, proj);
                for (int i = 4; i >= 0; i--)                               // dust, foot, stem, ring, dome
                {
                    var v = c.v[i];
                    if (v != null && v.show) cb.DrawMesh(v.mesh, v.mat, v.m, 0, 0);
                }
                Graphics.ExecuteCommandBuffer(cb);
                c.quadMat.mainTexture = c.rt;
                c.quad.transform.SetPositionAndRotation(cp + fwd * near, ct.rotation);
                c.quad.transform.localScale = new Vector3(near / proj.m00, near / proj.m11, 1f);
                c.quadMr.enabled = true;
            }
        }

        void After(Camera cam)
        {
            if (clouds.Count == 0 || !Shows(cam)) return;
            foreach (var c in clouds)
            {
                if (c.rt == null) continue;
                c.quadMr.enabled = false;
                RenderTexture.ReleaseTemporary(c.rt); c.rt = null;
            }
        }

        // The bang arrives at the speed of sound.
        void Boom(Cloud c, float age, float dist)
        {
            if (c.heard || c.clip == null || age < dist / 340f) return;
            c.heard = true;
            if (audioSrc == null) { audioSrc = gameObject.AddComponent<AudioSource>(); audioSrc.spatialBlend = 0; audioSrc.dopplerLevel = 0; }
            audioSrc.PlayOneShot(c.clip, GameSettings.SHIP_VOLUME * Mathf.Clamp(c.R * 5f / Mathf.Max(dist, 1f), 0.08f, 1f));
        }
    }

    /// <summary>BDArmory nuclear warheads: swap its sprite fireball, plume and debris for the volumetric cloud.</summary>
    [HarmonyPatch(typeof(NukeFX), "FixedUpdate")]
    static class Patch_NukeFX_Cloud
    {
        static void Prefix(NukeFX __instance, bool ___hasDetonated, float ___startTime, out string[] __state)
        {
            __state = null;
            if (___hasDetonated || !__instance.gameObject.activeInHierarchy || Time.time - ___startTime <= __instance.detonationTimer) return;
            try
            {
                if (!NukeCloud.Spawn(__instance.Position, __instance.thermalRadius, __instance.blastSoundPath)) return;
                __state = new[] { __instance.shockModelPath, __instance.blastModelPath, __instance.plumeModelPath, __instance.debrisModelPath };
                __instance.shockModelPath = __instance.blastModelPath = __instance.plumeModelPath = __instance.debrisModelPath = "";
            }
            catch (Exception ex) { Debug.LogWarning("[BDArmoryAvionics]: nuke cloud: " + ex); }
        }

        static void Postfix(NukeFX __instance, string[] __state)
        {
            if (__state == null) return;
            __instance.shockModelPath = __state[0]; __instance.blastModelPath = __state[1]; __instance.plumeModelPath = __state[2]; __instance.debrisModelPath = __state[3];
        }
    }

    /// <summary>Atomic cannon shells (North Kerbin Dynamics) are ordinary explosions with a nuclear model: same cloud.</summary>
    [HarmonyPatch(typeof(ExplosionFx), nameof(ExplosionFx.CreateExplosion))]
    static class Patch_ExplosionFx_NukeShell
    {
        static void Prefix(Vector3 position, float tntMassEquivalent, ref string explModelPath, Part explosivePart)
        {
            try
            {
                if (explModelPath == null || !explModelPath.EndsWith("Explosion_Nuclear") || !HighLogic.LoadedSceneIsFlight) return;
                if (NukeCloud.Spawn(position, Mathf.Max(Shrapnel.BlastRadius(explosivePart, tntMassEquivalent), 300f)))
                    explModelPath = "BDArmory/Models/explosion/explosion";   // the sprite mushroom isn't needed; damage is unchanged
            }
            catch (Exception ex) { Debug.LogWarning("[BDArmoryAvionics]: nuke shell cloud: " + ex); }
        }
    }
}
