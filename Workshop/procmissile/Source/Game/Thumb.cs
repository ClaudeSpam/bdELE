// Missile Foundry: draws small side views for the editor windows straight from the mesh, so the picture is always the real shape. Nose to the left.
using System;
using UnityEngine;
namespace MissileFoundry
{
    public static class Thumb
    {
        /// <summary>Where the picture put the missile: x of a place along the body, in picture pixels.</summary>
        public struct Fit { public float k, midZ, w; public float X(float z) { return w / 2 - (z - midZ) * k; } public float Z(float x) { return midZ - (x - w / 2) / k; } }
        static bool Lettering(MeshMaker m, int a, int b, int c) { float u = (m.uv[2 * a] + m.uv[2 * b] + m.uv[2 * c]) / 3, v = (m.uv[2 * a + 1] + m.uv[2 * b + 1] + m.uv[2 * c + 1]) / 3; return v > .13f && v < .25f || v > .255f && v < .495f && u > .5f; }
        /// <summary>colour: null paints the design's own colours, otherwise picks a colour from the place along the body.</summary>
        public static Texture2D Draw(MissileDesign d, int w, int h, Func<float, Color> colour, out Fit fit, Texture2D into = null, int pad = 5, bool whole = false)
        {
            var m = whole ? MeshMaker.Whole(d, 24) : MeshMaker.Build(d, 24); const int A = 2; int W = w * A, H = h * A; var depth = new float[W * H]; var col = new Color[W * H]; for (int i = 0; i < depth.Length; i++) depth[i] = float.MaxValue;
            float z0 = 1e9f, z1 = -1e9f, y0 = 1e9f, y1 = -1e9f; foreach (var p in m.v) { z0 = Math.Min(z0, p.z); z1 = Math.Max(z1, p.z); y0 = Math.Min(y0, p.y); y1 = Math.Max(y1, p.y); }
            float k = Math.Min((w - 2 * pad) / (z1 - z0), (h - 2 * pad) / (y1 - y0)); fit = new Fit { k = k, midZ = (z0 + z1) / 2, w = w }; float cy = (y0 + y1) / 2; int n = m.v.Count; var X = new float[n]; var Y = new float[n]; for (int i = 0; i < n; i++) { X[i] = fit.X(m.v[i].z) * A; Y[i] = (h / 2f + (m.v[i].y - cy) * k) * A; }
            for (int s = 0; s < MeshMaker.Slots; s++)
            {
                var t = m.tri[s]; var c = d.colours[s]; var baseCol = new Color(c[0], c[1], c[2]);
                for (int q = 0; q < t.Count; q += 3)
                {
                    int a = t[q], b = t[q + 1], e = t[q + 2]; if (Lettering(m, a, b, e)) continue; float ar = (X[b] - X[a]) * (Y[e] - Y[a]) - (X[e] - X[a]) * (Y[b] - Y[a]); if (Math.Abs(ar) < 1e-6f) continue;
                    var N = m.n[a] + m.n[b] + m.n[e]; N = N.Unit; if (N.x > .3f) continue; float light = .42f + .62f * Math.Max(0, N.y * .74f - N.x * .62f + N.z * .24f); var C = (colour != null ? colour((m.v[a].z + m.v[b].z + m.v[e].z) / 3) : baseCol) * light; C.a = 1;
                    int xa = Math.Max(0, (int)Math.Min(X[a], Math.Min(X[b], X[e]))), xb = Math.Min(W - 1, (int)Math.Max(X[a], Math.Max(X[b], X[e])) + 1), ya = Math.Max(0, (int)Math.Min(Y[a], Math.Min(Y[b], Y[e]))), yb = Math.Min(H - 1, (int)Math.Max(Y[a], Math.Max(Y[b], Y[e])) + 1);
                    for (int y = ya; y <= yb; y++) for (int x = xa; x <= xb; x++)
                        {
                            float px = x + .5f, py = y + .5f, w1 = ((px - X[a]) * (Y[e] - Y[a]) - (X[e] - X[a]) * (py - Y[a])) / ar, w2 = ((X[b] - X[a]) * (py - Y[a]) - (px - X[a]) * (Y[b] - Y[a])) / ar; if (w1 < -.02f || w2 < -.02f || w1 + w2 > 1.02f) continue;
                            float D = m.v[a].x + (m.v[b].x - m.v[a].x) * w1 + (m.v[e].x - m.v[a].x) * w2; int o = y * W + x; if (D < depth[o]) { depth[o] = D; col[o] = C; }
                        }
                }
            }
            var px2 = new Color32[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float r = 0, g = 0, b = 0, al = 0; for (int j = 0; j < A; j++) for (int i = 0; i < A; i++) { var c = col[(y * A + j) * W + x * A + i]; r += c.r; g += c.g; b += c.b; al += c.a; } if (al > 0) px2[y * w + x] = new Color(r / al, g / al, b / al, al / (A * A)); }
            if (!into) into = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave }; into.SetPixels32(px2); into.Apply(); return into;
        }
    }
}
