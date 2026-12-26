using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace BDArmory.Avionics.Orbital
{
    /// <summary>
    /// Moving pieces of the space models. blender/space/export.py writes one ELE_POSES node per model: for every piece a row of keys
    /// (time 0..1, place, rotation, size). Costs nothing while nothing moves.
    /// </summary>
    public class PoseSet
    {
        class Mover { public Transform tr; public float[] t; public Vector3[] p, s; public Quaternion[] q; }
        class Group { public readonly List<Mover> movers = new(); public float now = -1; }
        readonly Dictionary<string, Group> groups = new();

        public PoseSet(Part part, string name)
        {
            var root = part.transform.Find("model"); if (root == null) root = part.transform;
            foreach (var n in GameDatabase.Instance.GetConfigNodes("ELE_POSES"))
            {
                if (n.GetValue("name") != name) continue;
                foreach (var g in n.GetNodes("GROUP"))
                {
                    var o = new Group(); groups[g.GetValue("name")] = o;
                    foreach (var m in g.GetNodes("MOVER"))
                    {
                        var tr = part.FindModelTransform(m.GetValue("node")); if (tr == null) { Debug.LogWarning($"[ELE.Space]: {part.name} has no {m.GetValue("node")}"); continue; }
                        var k = m.GetValues("key"); var v = new Mover { tr = tr, t = new float[k.Length], p = new Vector3[k.Length], s = new Vector3[k.Length], q = new Quaternion[k.Length] };
                        for (int i = 0; i < k.Length; i++)
                        {
                            var w = k[i].Split(','); float F(int j) => float.Parse(w[j], CultureInfo.InvariantCulture);
                            v.t[i] = F(0); v.p[i] = new Vector3(F(1), F(2), F(3)); v.q[i] = new Quaternion(F(4), F(5), F(6), F(7)); v.s[i] = new Vector3(F(8), F(9), F(10));
                        }
                        o.movers.Add(v);
                    }
                }
            }
        }
        public void Set(string group, float t)
        {
            if (!groups.TryGetValue(group, out var g) || g.now == t) return; g.now = t;
            foreach (var m in g.movers)
            {
                if (m.tr == null) continue; int i = 0, last = m.t.Length - 1; while (i < last - 1 && t > m.t[i + 1]) i++;
                float f = last == 0 ? 0 : Mathf.Clamp01((t - m.t[i]) / Mathf.Max(1e-5f, m.t[i + 1] - m.t[i])); int j = Mathf.Min(last, i + 1);
                m.tr.localPosition = Vector3.Lerp(m.p[i], m.p[j], f); m.tr.localRotation = Quaternion.Slerp(m.q[i], m.q[j], f); m.tr.localScale = Vector3.Lerp(m.s[i], m.s[j], f);
            }
        }
    }

    public static class SpaceUtil
    {
        static readonly Dictionary<string, SpaceEnv> known = new();
        /// <summary>The planet as the flight logic wants it; the air is read once and kept as a table.</summary>
        public static SpaceEnv Env(CelestialBody b)
        {
            if (!known.TryGetValue(b.name, out var e))
            {
                e = new SpaceEnv { mu = b.gravParameter, R = b.Radius, atm = b.atmosphere ? b.atmosphereDepth : 0 }; int n = (int)(e.atm / SpaceEnv.Step) + 2; e.rho = new double[n]; e.sound = new double[n];
                for (int i = 0; i < n; i++) { double h = System.Math.Min(e.atm, i * SpaceEnv.Step), p = b.atmosphere ? b.GetPressure(h) : 0, d = b.atmosphere ? b.GetDensity(p, b.GetTemperature(h)) : 0; e.rho[i] = d; e.sound[i] = d > 1e-12 ? b.GetSpeedOfSound(p, d) : 295; }
                known[b.name] = e;
            }
            // the axes of the game may turn, so these two are asked for each time
            var w = b.angularVelocity; var probe = (Vector3d)b.transform.right * b.Radius; if (Vector3d.Dot(Vector3d.Cross(w, probe), b.getRFrmVel(b.position + probe)) < 0) w = -w; e.omega = w; e.north = ((Vector3d)b.transform.up).normalized; return e;
        }
        /// <summary>Is the sun in sight from here (nothing but this planet in the way)?</summary>
        public static bool Sunlit(Vector3d at, CelestialBody b, out Vector3d dir)
        {
            var sun = Planetarium.fetch.Sun; dir = (sun.position - at).normalized; var c = b.position - at; double along = Vector3d.Dot(c, dir); return b == sun || along <= 0 || (c - dir * along).magnitude > b.Radius;
        }
    }
}
