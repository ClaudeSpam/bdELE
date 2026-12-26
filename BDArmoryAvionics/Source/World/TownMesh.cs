using System;
using System.Collections.Generic;
using UnityEngine;

namespace BDArmory.Avionics.World
{
    /// <summary>Turns one part of a town plan into one mesh. Runs on another thread.</summary>
    public class TownMesh
    {
        public readonly List<Vector3> v = new(), n = new(); public readonly List<Vector2> uv = new(); public readonly List<int> t = new(); readonly TownPlan p; readonly Func<float, float, float> ground; readonly bool solid;
        /// <summary>ground = height at town x, z measured in the town's own flat frame. solid = only what can be bumped into.</summary>
        public TownMesh(TownPlan p, Func<float, float, float> ground, bool solid = false) { this.p = p; this.ground = ground; this.solid = solid; }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rect r, float u = 1, float w = 1, float u0 = 0, float w0 = 0)
        {
            int i = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); if (solid) return;
            var k = Vector3.Cross(b - a, c - a); if (k.sqrMagnitude < 1e-8f) k = Vector3.Cross(c - a, d - a); k.Normalize(); for (int q = 0; q < 4; q++) n.Add(k);
            uv.Add(new Vector2(r.x + r.width * u0, r.y + r.height * w0)); uv.Add(new Vector2(r.x + r.width * u0, r.y + r.height * w)); uv.Add(new Vector2(r.x + r.width * u, r.y + r.height * w)); uv.Add(new Vector2(r.x + r.width * u, r.y + r.height * w0));
        }
        void Wall(Vector3 a, Vector3 b, float h, Rect r)
        {
            float len = (b - a).magnitude; const float T = TownSkin.Tile; if (solid) { Quad(a, a + Vector3.up * h, b + Vector3.up * h, b, r); return; } var dir = (b - a) / len;
            for (float y = 0; y < h - .05f; y += T) for (float x = 0; x < len - .05f; x += T) { float w = Mathf.Min(T, len - x), g = Mathf.Min(T, h - y), wide = Mathf.Max(1, Mathf.Round(w / 2.6f)) / 8f; var q = a + dir * x + Vector3.up * y; Quad(q, q + Vector3.up * g, q + dir * w + Vector3.up * g, q + dir * w, r, Mathf.Min(1, wide), Mathf.Min(1, g / T)); }
        }
        void Box(Vector3 c, Vector3 ax, Vector3 az, float w, float d, float h, Rect wall, Rect roof, bool lid = true)
        {
            Vector3 x = ax * (w / 2), z = az * (d / 2), up = Vector3.up * h; Wall(c - x - z, c + x - z, h, wall); Wall(c + x - z, c + x + z, h, wall); Wall(c + x + z, c - x + z, h, wall); Wall(c - x + z, c - x - z, h, wall); if (lid) Quad(c - x - z + up, c - x + z + up, c + x + z + up, c + x - z + up, roof, Mathf.Min(1, w / 30), Mathf.Min(1, d / 30));
        }
        Vector3 At(float x, float z, float lift) { var q = p.Turned(x, z); return new Vector3(q.x, ground(q.x, q.y) + lift, q.y); }

        public static float Base(TownPlan p, TownPlan.House h, Func<float, float, float> ground, out float low) { float hi = -9e9f; low = 9e9f; for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) { var q = p.Turned(h.x + a * h.w / 2, h.z + b * h.d / 2); float g = ground(q.x, q.y); hi = Mathf.Max(hi, g); low = Mathf.Min(low, g); } return hi; }

        public void Build(int chunk, HashSet<int> gone)
        {
            float cs = Mathf.Cos(p.turn), sn = Mathf.Sin(p.turn); Vector3 ax = new(cs, 0, sn), az = new(-sn, 0, cs); if (!solid) Streets(chunk, ax, az);
            for (int i = 0; i < p.houses.Count; i++)
            {
                var h = p.houses[i]; if (h.chunk != chunk) continue; float top = Base(p, h, ground, out float low); var q = p.Turned(h.x, h.z); var c = new Vector3(q.x, top + .15f, q.y); int tint = (i * 7 + p.seed) & 7;
                if (gone != null && gone.Contains(i)) { float a = .7f + (i % 5) * .08f; Box(new Vector3(c.x, low - 1, c.z), ax, az, h.w * a, h.d * a, Mathf.Clamp(h.h * .12f, .8f, 6f) + 1 + top - low, TownSkin.Cell(7, 6), TownSkin.Cell(7, 6)); continue; }
                float sink = c.y - low + .8f; if (sink > .1f) Box(c - Vector3.up * sink, ax, az, h.w + .1f, h.d + .1f, sink, TownSkin.Cell(7, 7), TownSkin.Cell(7, 7), false);
                var wall = TownSkin.Cell(h.wall, tint); Vector3 X = ax * (h.w / 2), Z = az * (h.d / 2), U = Vector3.up * h.h;
                if (h.kind == 3) { Drum(c, h.w / 2, h.h, h.wall == 4 ? TownSkin.Cell(4, 5) : TownSkin.Cell(7, 7), ax, az); if (!solid && h.h > 22) Quad(c + U + ax * -.4f + Vector3.up, c + U + ax * -.4f + Vector3.up * 1.8f, c + U + ax * .4f + Vector3.up * 1.8f, c + U + ax * .4f + Vector3.up, TownSkin.Cell(7, 5)); continue; }
                if (h.roof == 0)
                {
                    Box(c, ax, az, h.w, h.d, h.h, wall, TownSkin.Cell(6, tint & 1)); if (solid) continue;
                    if (h.h > 10) { var m = c + U + ax * ((tint - 3.5f) * h.w * .06f); Box(m, ax, az, h.w * .3f, h.d * .28f, 2.6f, TownSkin.Cell(7, 7), TownSkin.Cell(6, 0)); if (h.h > 70) Box(m + Vector3.up * 2.6f, ax, az, .5f, .5f, 14, TownSkin.Cell(7, 7), TownSkin.Cell(7, 5)); }
                }
                else
                {   // a pitched roof, the ridge along the longer side, with eaves
                    Box(c, ax, az, h.w, h.d, h.h, wall, wall, false); bool along = h.w >= h.d; Vector3 L = along ? X : Z, S = along ? Z : -X; float rise = S.magnitude * (h.roof == 1 ? .85f : .28f); Vector3 e = S * (1 + .5f / S.magnitude), l = L * (1 + .35f / L.magnitude), eave = c + U - Vector3.up * (rise * .5f / S.magnitude), ridge = c + U + Vector3.up * rise; var r = h.roof == 1 ? TownSkin.Cell(6, 2 + tint % 3) : TownSkin.Cell(6, 5 + (tint & 1)); float um = Mathf.Min(1, L.magnitude * 2 / 24), vm = Mathf.Min(1, S.magnitude * 1.3f / 24);
                    Quad(eave - e - l, ridge - l, ridge + l, eave - e + l, r, um, vm); Quad(eave + e + l, ridge + l, ridge - l, eave + e - l, r, um, vm); var g = new Rect(wall.x, wall.y + wall.height * .02f, wall.width * .12f, wall.height * .02f); Quad(c + U + L - S, ridge + (L * .999f), ridge + (L * .999f), c + U + L + S, g); Quad(c + U - L + S, ridge - (L * .999f), ridge - (L * .999f), c + U - L - S, g);
                    if (!solid && h.kind == 1 && (tint & 1) == 0) Box(c + U + L * .5f + S * .3f, ax, az, .8f, .8f, rise + .6f, TownSkin.Cell(2, 1), TownSkin.Cell(6, 1));
                }
            }
            if (solid) return; var leaf = TownSkin.Cell(7, 3); foreach (var k in p.trees) if (k.chunk == chunk) { var b = At(k.x, k.z, .5f); float s = k.s * .42f, hgt = k.s; for (int a = 0; a < 5; a++) { float a0 = a * 1.2566f, a1 = a0 + 1.2566f; Vector3 q0 = new(Mathf.Cos(a0) * s, hgt * .34f, Mathf.Sin(a0) * s), q1 = new(Mathf.Cos(a1) * s, hgt * .34f, Mathf.Sin(a1) * s); Quad(b + q1, b + Vector3.up * hgt, b + Vector3.up * hgt, b + q0, leaf); Quad(b + q0, b, b, b + q1, leaf); } }
        }
        void Drum(Vector3 c, float r, float h, Rect cell, Vector3 ax, Vector3 az)
        {
            int k = 10; for (int a = 0; a < k; a++) { float a0 = a * Mathf.PI * 2 / k, a1 = (a + 1) * Mathf.PI * 2 / k; Vector3 q0 = ax * (Mathf.Cos(a0) * r) + az * (Mathf.Sin(a0) * r), q1 = ax * (Mathf.Cos(a1) * r) + az * (Mathf.Sin(a1) * r), U = Vector3.up * h; Quad(c + q0, c + q0 + U, c + q1 + U, c + q1, cell, (a + 1f) / k, 1, a / (float)k); Quad(c + U + q1, c + U + q0, c + U + Vector3.up * r * .12f, c + U + Vector3.up * r * .12f, cell, .2f, .2f); }
        }
        /// <summary>A piece of flat surface that follows the ground.</summary>
        void Sheet(float x0, float z0, float x1, float z1, int a, int b, float lift, Rect r, bool alongX, float repeat)
        {
            for (int i = 0; i < a; i++) for (int j = 0; j < b; j++) { float xa = Mathf.Lerp(x0, x1, i / (float)a), xb = Mathf.Lerp(x0, x1, (i + 1f) / a), za = Mathf.Lerp(z0, z1, j / (float)b), zb = Mathf.Lerp(z0, z1, (j + 1f) / b); Vector3 A = At(xa, za, lift), B = At(xa, zb, lift), C = At(xb, zb, lift), D = At(xb, za, lift); if (alongX) Quad(B, C, D, A, r, 1, Mathf.Min(1, (xb - xa) / repeat)); else Quad(A, B, C, D, r, 1, Mathf.Min(1, (zb - za) / repeat)); }
        }
        void Lamp(float x, float z, Vector3 ax, Vector3 az) { var b = At(x, z, .2f); var U = Vector3.up * 5; Quad(b - ax * .07f, b - ax * .07f + U, b + ax * .07f + U, b + ax * .07f, TownSkin.Cell(7, 7)); Quad(b + ax * .07f, b + ax * .07f + U, b - ax * .07f + U, b - ax * .07f, TownSkin.Cell(7, 7)); Box(b + U, ax, az, .5f, .5f, .28f, TownSkin.Cell(7, 5), TownSkin.Cell(7, 7)); }
        void Streets(int chunk, Vector3 ax, Vector3 az)
        {
            const float X = TownPlan.BlockX / 2, Z = TownPlan.BlockZ / 2, S = TownPlan.Street; Rect road = TownSkin.Cell(7, 0), plain = TownSkin.Cell(7, 4);
            foreach (var (i, j, use) in p.blocks)
            {
                if ((int)Math.Floor((i + p.half) / (double)TownPlan.Chunk) * p.chunks + (int)Math.Floor((j + p.half) / (double)TownPlan.Chunk) != chunk) continue; float x = i * TownPlan.StepX, z = j * TownPlan.StepZ; bool Has(int a, int b) => p.used.Contains(TownPlan.Key(i + a, j + b));
                if (use != 3) Sheet(x - X, z - Z, x + X, z + Z, 6, 4, .81f, use == 0 ? TownSkin.Cell(7, 1) : use == 1 ? TownSkin.Cell(7, 2) : TownSkin.Cell(6, 7), false, 14);
                Sheet(x + X, z - Z, x + X + S, z + Z, 1, 5, .75f, road, false, 24); Sheet(x - X, z + Z, x + X, z + Z + S, 7, 1, .75f, road, true, 24); Sheet(x + X, z + Z, x + X + S, z + Z + S, 1, 1, .75f, plain, false, 20);
                if (!Has(-1, 0)) { Sheet(x - X - S, z - Z, x - X, z + Z, 1, 5, .75f, road, false, 24); if (!Has(-1, -1)) Sheet(x - X - S, z - Z - S, x - X, z - Z, 1, 1, .75f, plain, false, 20); if (!Has(-1, 1)) Sheet(x - X - S, z + Z, x - X, z + Z + S, 1, 1, .75f, plain, false, 20); }
                if (!Has(0, -1)) { Sheet(x - X, z - Z - S, x + X, z - Z, 7, 1, .75f, road, true, 24); if (!Has(1, -1)) Sheet(x + X, z - Z - S, x + X + S, z - Z, 1, 1, .75f, plain, false, 20); }
                Lamp(x + X - .8f, z - Z * .5f, ax, az); Lamp(x + X - .8f, z + Z * .5f, ax, az); Lamp(x - X * .5f, z + Z - .8f, ax, az); Lamp(x + X * .5f, z + Z - .8f, ax, az);
            }
        }
        public Mesh Make(string name) { var m = new Mesh { name = name }; if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); if (!solid) { m.SetNormals(n); m.SetUVs(0, uv); } m.SetTriangles(t, 0); m.RecalculateBounds(); if (!solid) m.UploadMeshData(true); return m; }
    }
}
