using System.Collections.Generic;
using UnityEngine;

using BDArmory.Extensions;
using BDArmory.UI;
using BDArmory.Utils;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Battle damage trails: an aircraft that takes hits leaves grey smoke, then black, then burns. Heat fades slowly, so a scratch
    /// stops smoking and a wreck smokes all the way down. Looks only: no extra damage.
    /// Motor glow: missiles light their surroundings while their motor burns (the nearest few).
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class BattleFX : MonoBehaviour
    {
        class Hurt { public Vessel v; public float level, debt; public Part part; public int parts; }
        readonly List<Hurt> hurt = new();
        ParticleSystem smoke, fire;
        readonly List<Light> lights = new();
        readonly List<MissileBase> burning = new();
        const float RangeM = 8000f; const int MaxLights = 6;
        float nextScan;

        void Start()
        {
            smoke = Make("ELE battle smoke", "KSP/Particles/Alpha Blended", 3200, 2.6f);
            fire = Make("ELE battle fire", "KSP/Particles/Additive", 400, 1.3f);
            it = this; CombatLog.OnHit += Hit;
        }
        static BattleFX it;
        /// <summary>Smoke and fire behind something loose that burns.</summary>
        public static void Trail(Vector3 at, Vector3 vel, float level, float size, ref float debt)
        {
            if (it == null || it.smoke == null || KillCam.Playing) return; float dt = Time.deltaTime, lv = Mathf.Clamp01(level); debt += dt * Mathf.Lerp(8f, 26f, lv); int n = Mathf.Min(4, (int)debt); debt -= (int)debt; var ep = new ParticleSystem.EmitParams();
            for (int k = 0; k < n; k++)
            {
                ep.position = it.transform.InverseTransformPoint(at - vel * dt * Random.value + Random.insideUnitSphere * .5f * size); ep.velocity = vel * .04f + Random.insideUnitSphere * 1.5f; ep.startSize = size * Random.Range(.8f, 1.4f); ep.startLifetime = Mathf.Lerp(2.5f, 7f, lv) * Random.Range(.7f, 1.2f); ep.rotation = Random.Range(0f, 360f); ep.startColor = new Color(.09f, .085f, .08f, Mathf.Lerp(.35f, .8f, lv)); it.smoke.Emit(ep, 1);
                if (lv < .35f) continue; ep.velocity = vel * .55f + Random.insideUnitSphere * 3f; ep.startSize = size * Random.Range(.6f, 1.1f); ep.startLifetime = Random.Range(.12f, .4f); ep.startColor = new Color(1f, Random.Range(.4f, .65f), .15f, .9f); it.fire.Emit(ep, 1);
            }
        }
        void OnDestroy() { CombatLog.OnHit -= Hit; }

        ParticleSystem Make(string name, string shader, int max, float grow)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var p = go.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = p.main; main.loop = true; main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.Local; main.maxParticles = max; main.startSpeed = 0;
            var em = p.emission; em.enabled = false; var sh = p.shape; sh.enabled = false;
            var col = p.colorOverLifetime; col.enabled = true;
            col.color = ExplosionDirector.Gradient(new[] { (Color.white, 0f), (Color.white, 1f) }, new[] { (0f, 0f), (1f, 0.04f), (0.55f, 0.45f), (0f, 1f) });
            var size = p.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.4f), new Keyframe(0.3f, 1f), new Keyframe(1, grow)));
            var rot = p.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            var drag = p.limitVelocityOverLifetime; drag.enabled = true; drag.limit = 3f; drag.dampen = 0.1f;
            var r = p.GetComponent<ParticleSystemRenderer>();
            var s = Shader.Find(shader); if (s == null) s = Shader.Find("KSP/Particles/Alpha Blended");
            r.material = new Material(s) { mainTexture = ExplosionDirector.PuffTexture() };
            r.maxParticleSize = 6f; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            p.Play(); return p;
        }

        void Hit(Vessel v, WeaponKind kind, float damage)
        {
            if (!AvionicsSettings.BattleFX || v == null || v.LandedOrSplashed || kind == WeaponKind.Fire) return;
            var h = hurt.Find(x => x.v == v);
            if (h == null) hurt.Add(h = new Hurt { v = v, parts = v.parts.Count });
            // a part has very roughly 1000 HP per tonne-ish: judge the hit by the craft's size
            h.level = Mathf.Min(1.4f, h.level + damage / Mathf.Max(2500f, v.parts.Count * 150f));
            if (h.part == null || h.part.vessel != v) h.part = Pick(v);
        }

        /// <summary>Where it burns: an engine or tank if there is one.</summary>
        static Part Pick(Vessel v)
        {
            Part best = null;
            foreach (var p in v.parts)
            {
                if (p == null) continue;
                if (p.FindModuleImplementing<ModuleEngines>() != null) return p;
                if (best == null && p.Resources.Contains("LiquidFuel")) best = p;
            }
            return best != null ? best : v.rootPart;
        }

        void LateUpdate()
        {
            Vector3d off = BDKrakensbane.FloatingOriginOffset;
            if (off != Vector3d.zero) transform.position -= (Vector3)off;
            if (KillCam.Playing || FlightGlobals.ActiveVessel == null) return;
            var cam = FlightCamera.fetch != null ? FlightCamera.fetch.mainCamera.transform.position : FlightGlobals.ActiveVessel.transform.position;
            Trails(cam);
            Lights(cam);
        }

        void Trails(Vector3 cam)
        {
            float dt = Time.deltaTime; if (dt <= 0) return;
            for (int i = hurt.Count - 1; i >= 0; i--)
            {
                var h = hurt[i];
                if (h.v == null || !h.v.loaded || h.v.packed || h.v.LandedOrSplashed || !AvionicsSettings.BattleFX) { hurt.RemoveAt(i); continue; }
                if (h.v.parts.Count < h.parts) { h.level = Mathf.Min(1.4f, h.level + 1.5f * (h.parts - h.v.parts.Count) / h.parts); h.parts = h.v.parts.Count; } // pieces came off
                h.level -= dt * (h.level > 0.6f ? 0.004f : 0.015f);
                if (h.level <= 0.03f) { hurt.RemoveAt(i); continue; }
                if (h.part == null || h.part.vessel != h.v) h.part = Pick(h.v);
                if (h.part == null || h.v.atmDensity < 0.002 || (h.part.transform.position - cam).sqrMagnitude > RangeM * RangeM) continue;

                float lv = Mathf.Clamp01(h.level); bool burns = h.level > 0.6f;
                h.debt += dt * Mathf.Lerp(8f, 32f, lv); int n = Mathf.Min(6, (int)h.debt); h.debt -= (int)h.debt;
                float shade = Mathf.Lerp(0.65f, 0.06f, lv * 1.2f), size = Mathf.Lerp(0.7f, 2.4f, lv);
                Vector3 vel = h.v.srf_velocity;
                var ep = new ParticleSystem.EmitParams();
                for (int k = 0; k < n; k++)
                {
                    Vector3 pos = h.part.transform.position - vel * dt * Random.value + Random.insideUnitSphere * 0.3f * size;
                    ep.position = transform.InverseTransformPoint(pos); ep.velocity = vel * 0.04f + Random.insideUnitSphere * 1.5f;
                    ep.startSize = size * Random.Range(0.8f, 1.3f); ep.startLifetime = Mathf.Lerp(2.5f, 9f, lv) * Random.Range(0.7f, 1.2f); ep.rotation = Random.Range(0f, 360f);
                    ep.startColor = new Color(shade, shade, shade, Mathf.Lerp(0.3f, 0.8f, lv));
                    smoke.Emit(ep, 1);
                    if (!burns) continue;
                    ep.velocity = vel * 0.55f + Random.insideUnitSphere * 3f; ep.startSize = size * Random.Range(0.6f, 1f); ep.startLifetime = Random.Range(0.12f, 0.35f);
                    ep.startColor = new Color(1f, Random.Range(0.4f, 0.65f), 0.15f, 0.9f);
                    fire.Emit(ep, 1);
                }
            }
        }

        void Lights(Vector3 cam)
        {
            if (Time.time >= nextScan)
            {
                nextScan = Time.time + 0.2f; burning.Clear();
                if (AvionicsSettings.MotorLights && BDATargetManager.FiredMissiles != null)
                    foreach (var w in BDATargetManager.FiredMissiles)
                        if (w is MissileBase m && m != null && m.vessel != null && (m.transform.position - cam).sqrMagnitude < RangeM * RangeM) burning.Add(m);
                burning.Sort((a, b) => (a.transform.position - cam).sqrMagnitude.CompareTo((b.transform.position - cam).sqrMagnitude));
            }
            int used = 0;
            foreach (var m in burning)
            {
                if (used >= MaxLights) break;
                if (m == null || (m.MissileState != MissileBase.MissileStates.Boost && m.MissileState != MissileBase.MissileStates.Cruise)) continue;
                if (used == lights.Count)
                {
                    var l0 = new GameObject("ELE motor light").AddComponent<Light>(); l0.transform.SetParent(transform, false);
                    l0.type = LightType.Point; l0.shadows = LightShadows.None; l0.color = new Color(1f, 0.72f, 0.42f); lights.Add(l0);
                }
                var l = lights[used++]; bool boost = m.MissileState == MissileBase.MissileStates.Boost;
                l.transform.position = m.transform.position - m.GetForwardTransform() * 1.5f;
                l.range = boost ? 70f : 30f; l.intensity = (boost ? 3.2f : 1.4f) * Random.Range(0.85f, 1.1f); l.enabled = true;
            }
            for (int i = used; i < lights.Count; i++) lights[i].enabled = false;
        }
    }
}
