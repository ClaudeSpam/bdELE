using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Every measure of the missile carrier for one tube size. Lengths run along the truck, zero at the cab part's origin, nose positive;
    /// heights are above that origin, which sits 1.1 m over the ground. blender/carrier/dims.py has the same sums for the craft files.
    /// </summary>
    public class CarrierPlan
    {
        public const float Wall = .07f, DeckFront = -1.15f, Mouth = -1.5f, Hinge = .4f, Template = .5f;
        public const float MinWide = .6f, MaxWide = 3.6f, MaxTwin = 1.5f, MinLong = 3f, MaxLong = 18f;
        public readonly float D, L; public readonly int Tubes, Rear;
        public readonly float Ro, Width, Spread, Base, Pivot, End, Rise, Bed, TubeMass, FrameMass, Mass, Cost;
        public readonly float[] X, Axles;

        public CarrierPlan(float d, float l, int tubes)
        {
            Tubes = Mathf.Clamp(tubes, 1, 2); D = Mathf.Clamp(d, MinWide, Tubes == 2 ? MaxTwin : MaxWide); L = Mathf.Clamp(l, MinLong, MaxLong);
            Ro = D / 2 + Wall; Width = Mathf.Max(2.24f, 2 * Tubes * Ro + (Tubes - 1) * .08f); Spread = (Width - 2.24f) / 2;
            Base = Mouth - L; Pivot = Base + .3f; End = Pivot - .1f; Rise = Ro + .14f; Bed = DeckFront - End; X = Tubes == 1 ? new[] { 0f } : new[] { -(Ro + .04f), Ro + .04f };
            float load = .65f * Mathf.PI / 4 * D * D * L * Tubes; TubeMass = Tubes * (Mathf.PI * (D + .07f) * L * .045f + .5f * D * D) + .08f * L; FrameMass = .42f * Bed * Width / 2.24f;
            float dry = 7.2f + FrameMass + TubeMass;
            Rear = Mathf.Max(2, Mathf.Min(7, Mathf.Min(Mathf.FloorToInt((Bed - .5f) / 1.3f), Mathf.CeilToInt((dry + load) / 9.4f) - 2)));
            Mass = dry + .33f * Rear; Cost = 16000 + 700 * Bed * Width / 2.24f + 2600 * TubeMass + 1200 * Rear;
            Axles = new[] { 1.5f, .3f }.Concat(Enumerable.Range(0, Rear).Select(k => End + 1.1f + 1.3f * k)).ToArray();     // wheel3 is the last axle, the rest count forwards from it
        }
        public float Length => 2.25f - End;
        /// <summary>From right, up, forward to the part's own axes.</summary>
        public static Vector3 P(float right, float up, float forward) => new(right, forward, -up);
        public Vector3 WheelNode(int axle, int side) => P(side * (.63f + (axle > 2 ? Spread : 0)), -.6f, Axles[axle - 1]);
        public Vector3 TubeNode(int i) => P(X[i], Hinge + Rise, Base + .14f);
        public Vector3 RailNode(int i) => P(X[i], Hinge + Rise + D / 2 - .02f, Base + L / 2);
    }

    /// <summary>Joins copies of small model pieces into one mesh.</summary>
    public class CarrierWeld
    {
        public class Piece { public Vector3[] v, n; public Vector4[] t; public Vector2[] uv; public int[] tri; }
        static readonly Dictionary<string, Piece> pieces = new();
        readonly List<Vector3> v = new(), n = new(); readonly List<Vector4> t = new(); readonly List<Vector2> uv = new(); readonly List<int> tri = new();

        public static Piece Get(Part p, string name)
        {
            if (pieces.TryGetValue(name, out var got)) return got;
            var m = p.FindModelTransform("tpl_" + name)?.GetComponent<MeshFilter>()?.sharedMesh; if (m == null || !m.isReadable) { Debug.LogError("[BDArmoryAvionics]: carrier piece missing: " + name); return null; }
            return pieces[name] = new Piece { v = m.vertices, n = m.normals, t = m.tangents, uv = m.uv, tri = m.triangles };
        }
        /// <summary>quarter: turns about the long axis in steps of 90 degrees before the piece is shaped.</summary>
        public CarrierWeld Add(Piece p, Func<Vector3, Vector3> f, int quarter = 0)
        {
            if (p == null) return this; int at = v.Count; var q = Quaternion.Euler(0, 0, 90 * quarter);
            for (int i = 0; i < p.v.Length; i++) { v.Add(f(q * p.v[i])); n.Add(q * p.n[i]); var a = q * (Vector3)p.t[i]; t.Add(new Vector4(a.x, a.y, a.z, p.t[i].w)); uv.Add(p.uv[i]); }
            foreach (int i in p.tri) tri.Add(at + i); return this;
        }
        public Mesh Build(string name)
        {
            var m = new Mesh { name = name }; if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(n); m.SetTangents(t); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateBounds(); return m;
        }
    }
}
