using System.Collections.Generic;
using UnityEngine;
using BDArmory.Weapons;

namespace BDArmory.Avionics
{
    /// <summary>Muzzle flash, smoke, light and ground dust for every gun on the part, sized by calibre.</summary>
    public class ModuleELEMuzzle : PartModule
    {
        class Gun { public ModuleWeapon w; public float last, size, off; public Transform[] at; public ParticleSystem[] fire, smoke; public ParticleSystem dust; public Light light; }
        readonly List<Gun> guns = new(); bool made; static Texture2D puff; static Material hot, grey;

        void Make()
        {
            made = true; if (puff == null) Look();
            foreach (var w in part.FindModulesImplementing<ModuleWeapon>())
            {
                if (w.fireTransforms == null || w.fireTransforms.Length == 0) { made = false; return; }
                float cal = w.caliber > 0 ? w.caliber : 30f; float size = Mathf.Clamp(cal / 120f, .1f, 1.3f);
                var g = new Gun { w = w, last = w.timeFired, size = size, at = w.fireTransforms }; int n = g.at.Length; g.fire = new ParticleSystem[n]; g.smoke = new ParticleSystem[n];
                for (int i = 0; i < n; i++)
                {
                    g.fire[i] = System(g.at[i], hot, .06f, .13f, 5f * size, 26f * size, .35f * size, 1.1f * size, 9f, new Color(1f, .82f, .45f, .9f), new Color(1f, .35f, .08f, 0f), .1f);
                    g.smoke[i] = System(g.at[i], grey, .5f + 1.2f * size, .9f + 2.2f * size, 1f * size, 13f * size, .4f * size, 1.3f * size, 13f, new Color(.72f, .70f, .66f, .38f), new Color(.6f, .6f, .6f, 0f), 2.6f);
                }
                if (size > .6f) g.dust = System(null, grey, 1f, 2.4f, 2f, 9f, .7f, 2f, 85f, new Color(.62f, .57f, .48f, .30f), new Color(.62f, .57f, .48f, 0f), 2.2f);
                var l = new GameObject("ELE_MuzzleLight"); l.transform.SetParent(g.at[0], false); g.light = l.AddComponent<Light>(); g.light.color = new Color(1f, .75f, .4f); g.light.range = 24f * size; g.light.enabled = false;
                guns.Add(g);
            }
        }
        static void Look()
        {
            puff = new Texture2D(64, 64, TextureFormat.RGBA32, true); for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float d = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31f, a = Mathf.Clamp01(1f - d); puff.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, a) * Mathf.Lerp(.55f, 1f, Mathf.PerlinNoise(x * .13f, y * .13f)))); }
            puff.Apply(); hot = new Material(Shader.Find("Legacy Shaders/Particles/Additive") ?? Shader.Find("KSP/Particles/Additive")) { mainTexture = puff }; grey = new Material(Shader.Find("Legacy Shaders/Particles/Alpha Blended") ?? Shader.Find("KSP/Particles/Alpha Blended")) { mainTexture = puff };
        }
        static ParticleSystem System(Transform at, Material mat, float life0, float life1, float v0, float v1, float s0, float s1, float cone, Color a, Color b, float grow)
        {
            var o = new GameObject("ELE_Muzzle"); if (at != null) o.transform.SetParent(at, false); var p = o.AddComponent<ParticleSystem>(); p.Stop(); var m = p.main; m.loop = false; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 400;
            m.startLifetime = new ParticleSystem.MinMaxCurve(life0, life1); m.startSpeed = new ParticleSystem.MinMaxCurve(v0, v1); m.startSize = new ParticleSystem.MinMaxCurve(s0, s1); m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f); m.startColor = Color.white;
            var e = p.emission; e.enabled = false; var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = cone; sh.radius = .03f;
            var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(a, 0), new GradientColorKey(b, 1) }, new[] { new GradientAlphaKey(a.a, 0), new GradientAlphaKey(a.a * .6f, .35f), new GradientAlphaKey(0, 1) }); c.color = g;
            var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, .5f, 1, 1f + grow)); var d = p.limitVelocityOverLifetime; d.enabled = true; d.limit = .6f; d.dampen = life1 > .3f ? .14f : .02f;
            var r = o.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return p;
        }

        /// <summary>Loose dust thrown up from the ground, for rotor wash.</summary>
        internal static ParticleSystem Dust() { if (puff == null) Look(); return System(null, grey, .8f, 2f, 5f, 12f, .8f, 2.2f, 22f, new Color(.62f, .57f, .48f, .22f), new Color(.62f, .57f, .48f, 0f), 2.4f); }

        void LateUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed) return; if (!made) { Make(); if (!made) { guns.Clear(); return; } }
            foreach (var g in guns)
            {
                if (g.light.enabled && Time.time > g.off) g.light.enabled = false;
                if (g.w == null || g.w.timeFired <= g.last) continue; g.last = g.w.timeFired; bool big = g.size > .6f;
                for (int i = 0; i < g.at.Length; i++) { g.fire[i].Emit(big ? 34 : 7); g.smoke[i].Emit(big ? 38 : 2); }
                g.light.intensity = big ? 2.2f : 1.2f; g.light.enabled = true; g.off = Time.time + .06f;
                if (g.dust != null && Physics.Raycast(g.at[0].position, -(Vector3)vessel.upAxis, out var hit, 4f, 1 << 15)) { g.dust.transform.SetPositionAndRotation(hit.point + hit.normal * .1f, Quaternion.LookRotation(hit.normal)); g.dust.Emit(30); }
            }
        }
        void OnDestroy() { foreach (var g in guns) if (g.dust != null) Destroy(g.dust.gameObject); }
    }
}
