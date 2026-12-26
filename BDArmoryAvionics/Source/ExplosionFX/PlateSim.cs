using System;
using System.Collections.Generic;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// What a shockwave or a shell does to sheet metal, worked out on the mesh itself. Plain maths on lists: no calls into the
    /// game engine, so it runs on a spare core. All lengths in metres.
    ///   Blast:  one crater. Its width grows with the cube root of the charge and shrinks with distance and plate; smooth from the middle to
    ///           the rim, and nothing beyond the rim moves. Close enough, the middle tears open with a ragged edge.
    ///   Shell:  the energy becomes a volume of moved metal; if it can punch the plug out, there is a hole of its calibre.
    /// </summary>
    public class PlateSim
    {
        public List<Vector3> v = new(), n = new(); public List<Vector4> t = new(); public List<Vector2> u = new();
        public List<int>[] tris; public List<int> burnt = new(); public int torn;
        public bool cuts = true;      // false: only dents (glass, meshes with their own vertex colours)
        const int MaxVerts = 45000;
        const float Flow = 3e8f;

        // ---- noise without the engine ----
        static float Hash(int x, int y) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }
        static float Noise(float x, float y) { int i = (int)Math.Floor(x), j = (int)Math.Floor(y); float a = x - i, b = y - j; a *= a * (3 - 2 * a); b *= b * (3 - 2 * b); return (Hash(i, j) * (1 - a) + Hash(i + 1, j) * a) * (1 - b) + (Hash(i, j + 1) * (1 - a) + Hash(i + 1, j + 1) * a) * b; }
        static float Rough(float x, float y) => .65f * Noise(x, y) + .35f * Noise(x * 2.7f + 31, y * 2.7f + 17);
        static float Clamp(float x, float a, float b) => x < a ? a : x > b ? b : x;

        void Axes(Vector3 d, out Vector3 x, out Vector3 y) { x = Vector3.Cross(d, Math.Abs(d.y) < .9f ? new Vector3(0, 1, 0) : new Vector3(1, 0, 0)).normalized; y = Vector3.Cross(d, x); }
        Vector3 Cross(int a, int b, int c) => Vector3.Cross(v[b] - v[a], v[c] - v[a]);
        Dictionary<int, int> copies = new();
        int Copy(int i) { if (copies.TryGetValue(i, out int c)) return c; c = v.Count; v.Add(v[i]); if (n.Count > 0) n.Add(n[i]); if (t.Count > 0) t.Add(t[i]); if (u.Count > 0) u.Add(u[i]); return copies[i] = c; }
        IEnumerable<List<int>> All() { foreach (var l in tris) yield return l; yield return burnt; }

        /// <summary>Points whose shading has to be worked out from the triangles again. All others keep the model's own, bent with the metal.</summary>
        public readonly HashSet<int> loose = new();

        /// <summary>Blast of w kg TNT at c on plating h metres thick. hit: nearest point struck, into: into the plate. gain: the user's damage slider. wide: the part's thickness.</summary>
        public void Blast(Vector3 c, Vector3 hit, Vector3 into, float w, float h, float gain, float wide)
        {
            float charge = (float)Math.Pow(w, 1 / 3.0), s = Math.Max(0, Vector3.Dot(hit - c, into)), near = 1 / (1 + s * s / (.81f * charge * charge));      // how much of it arrives
            float plate = (float)Math.Pow(.0011f / Math.Max(h, .0011f), .2) * Math.Min(1, .015f / h);
            float r = Math.Min(.6f * charge * plate * (float)Math.Sqrt(near) * gain, wide * .52f), depth = Math.Min(r * .55f * (float)Math.Sqrt(near), wide * .24f); if (depth < .012f) return;
            Crater(hit, into, r, depth, near > .45f && h < .04f ? r * .62f * Math.Min(1, (near - .45f) * 2.5f + .35f) : 0);
        }

        /// <summary>How far a crater or a hole reaches in each direction: uneven, never a circle, and the same for every mesh of a part.</summary>
        static float Uneven(float x, float y, float r, float seed, float amount) { if (r < 1e-5f) return 1; x /= r; y /= r; return 1 - amount + 2 * amount * (.7f * Noise(seed + x * 1.3f, seed + y * 1.3f) + .3f * Noise(seed + 50 + x * 4.5f, seed + y * 4.5f)); }

        /// <summary>One clean dent: deepest where it was hit, smooth to the rim, and nothing outside the rim moves. A hole tears open in the middle of it.</summary>
        void Crater(Vector3 hit, Vector3 into, float r, float depth, float hole)
        {
            if (!cuts || hole < .03f) hole = 0; Axes(into, out var ax, out var ay); float cell = Math.Max(.02f, hole * .15f), seed = Math.Abs(hit.x * 3 + hit.y * 7 + hit.z * 11) % 97 + 3;
            Refine(hit, r * 1.3f, r * .16f); if (hole > 0) Refine(hit, hole * 1.5f, cell);
            // the skin of the model is not quite where the game's collision shape was hit
            float skin = float.MaxValue; foreach (var p in v) { var q = p - hit; float d = Vector3.Dot(q, into); if (Math.Abs(d) < r * .6f && d < skin && (q - into * d).sqrMagnitude < r * r * .16f) skin = d; }
            if (skin == float.MaxValue) skin = 0;
            float Fall(Vector3 p)
            {
                var q = p - hit; float d = Vector3.Dot(q, into) - skin; if (d > r * 1.6f || d < -r) return 0; q -= into * (d + skin); float l = q.magnitude; if (l > r * 1.25f) return 0;
                l /= r * Uneven(Vector3.Dot(q, ax), Vector3.Dot(q, ay), l, seed, .16f * Math.Min(1, l / (r * .5f))); if (l >= 1) return 0; float f = 1 - l * l; f *= f;
                if (d > r * .5f) { float k = Clamp(1 - (d - r * .5f) / (r * 1.1f), 0, 1); f *= k * k * (3 - 2 * k); }      // what lies deeper inside moves less
                return f * depth;
            }
            var old = v.ToArray(); float e = r * .02f; bool shade = n.Count == old.Length;
            for (int i = 0; i < old.Length; i++)
            {
                float f = Fall(old[i]); if (f <= 0) continue; v[i] = old[i] + into * f; if (!shade) continue;
                var g = new Vector3(Fall(old[i] + new Vector3(e, 0, 0)) - Fall(old[i] - new Vector3(e, 0, 0)), Fall(old[i] + new Vector3(0, e, 0)) - Fall(old[i] - new Vector3(0, e, 0)), Fall(old[i] + new Vector3(0, 0, e)) - Fall(old[i] - new Vector3(0, 0, e))) / (2 * e);
                n[i] = (n[i] - g * (Vector3.Dot(into, n[i]) / Math.Max(.3f, 1 + Vector3.Dot(into, g)))).normalized;      // the way a surface turns when it is pushed in
            }
            if (hole <= 0) return; copies.Clear(); var rim = new HashSet<int>();
            float Edge(Vector3 p, out float l) { var q = p - hit; q -= into * Vector3.Dot(q, into); l = q.magnitude; return hole * Uneven(Vector3.Dot(q, ax), Vector3.Dot(q, ay), l, seed + 20, .36f); }
            // points close to the tear line go onto it, or the edge would show the saw teeth of the triangles
            for (int i = 0; i < old.Length; i++)
            {
                var q = old[i] - hit; float d = Vector3.Dot(q, into); if (d - skin > Math.Max(hole * .8f, depth) || d - skin < -hole) continue; float edge = Edge(old[i], out float l), gap = edge - l; if (l < 1e-4f || Math.Abs(gap) > cell * .6f) continue;
                var go = (q - into * d) * (gap / l); old[i] += go; v[i] += go;
            }
            foreach (var t0 in tris)
            {
                int o = 0;
                for (int i = 0; i < t0.Count; i += 3)
                {
                    int a = t0[i], b = t0[i + 1], c = t0[i + 2]; bool cut = false;
                    if (a < old.Length && b < old.Length && c < old.Length)
                    {
                        var mid = (old[a] + old[b] + old[c]) / 3; float d = Vector3.Dot(mid - hit, into) - skin;
                        if (d < Math.Max(hole * .8f, depth) && d > -hole) { float edge = Edge(mid, out float l); if (l < edge) { if (Vector3.Dot(Vector3.Cross(old[b] - old[a], old[c] - old[a]), into) < 0) cut = true; } else if (l < edge * 1.3f) { rim.Add(a); rim.Add(b); rim.Add(c); } }
                    }
                    if (cut) { torn++; foreach (int x in new[] { a, b, c }) burnt.Add(Copy(x)); } else { t0[o++] = a; t0[o++] = b; t0[o++] = c; }
                }
                t0.RemoveRange(o, t0.Count - o);
            }
            foreach (var x in copies) { float edge = Edge(old[x.Key], out float l), k = Clamp(1 - l / Math.Max(.01f, edge * 1.15f), 0, 1); v[x.Value] += into * (hole * (.08f + .75f * (float)Math.Sqrt(k)) * (.75f + .5f * Rough(l / hole * 4 + seed, k * 5 + seed))); loose.Add(x.Value); }
            foreach (int i in rim) { float edge = Edge(old[i], out float l), k = Clamp(1.3f - l / Math.Max(.01f, edge), 0, .4f); v[i] += into * (hole * .55f * k); loose.Add(i); }      // the torn edge is bent in
        }

        /// <summary>Shell or bullet: calibre in metres, energy in joules, plate h metres thick.</summary>
        public void Shell(Vector3 hit, Vector3 into, float calibre, float energy, float h, float gain, float deepest)
        {
            float wide = Clamp(calibre * 2.5f, .05f, 1.2f), thin = Clamp(.05f / h, 1f, 4f), depth = 3f * energy / 3e9f * thin / (3.1416f * wide * wide) * gain; depth = Clamp(depth, .003f, Math.Min(wide * .7f, deepest));
            float plug = 3.1416f * calibre * h * h * Flow * .6f; float hole = cuts && calibre >= .025f && energy > plug * 2 ? Math.Max(.03f, calibre * .65f) : 0;
            Refine(hit, wide, hole > 0 ? hole * .7f : wide * .35f); var old = v.ToArray(); float w2 = wide * wide;
            bool shade = n.Count == old.Length;
            for (int i = 0; i < old.Length; i++) { var z = old[i] - hit; float q = z.sqrMagnitude; if (q >= w2) continue; float l = (float)Math.Sqrt(q), f = 1 - l / wide; v[i] += into * (depth * f * f); if (shade && l > 1e-5f) { var g = z * (-2 * depth * f / (wide * l)); n[i] = (n[i] - g * (Vector3.Dot(into, n[i]) / Math.Max(.3f, 1 + Vector3.Dot(into, g)))).normalized; } }
            if (hole <= 0) return; copies.Clear();
            foreach (var l in tris)
            {
                int o = 0; for (int i = 0; i < l.Count; i += 3)
                {
                    int a = l[i], b = l[i + 1], e = l[i + 2]; bool cut = a < old.Length && b < old.Length && e < old.Length && ((old[a] + old[b] + old[e]) / 3 - hit).sqrMagnitude < hole * hole && Vector3.Dot(Cross(a, b, e), into) < 0;
                    if (cut) { torn++; foreach (int x in new[] { a, b, e }) { bool made = !copies.ContainsKey(x); int q = Copy(x); burnt.Add(q); loose.Add(q); if (made) v[q] += into * hole; } }
                    else { l[o++] = a; l[o++] = b; l[o++] = e; }
                }
                l.RemoveRange(o, l.Count - o);
            }
        }

        /// <summary>A shot-out part: caved in and torn open where the last hit struck. The rest of it keeps its shape.</summary>
        public void Wreck(Vector3 hit, Vector3 into, float wide, float gain) => Crater(hit, into, wide * .66f * Math.Min(1.3f, gain), wide * .27f, wide * .33f);

        /// <summary>The end of a section whose neighbour was blown off: plating cut back unevenly and bent, end wall pushed in and burnt.</summary>
        public void Tear(Vector3 c, Vector3 up, float wide, float gain)
        {
            if (!cuts) return; float end = float.MinValue, lo = float.MaxValue; foreach (var p in v) { float h = Vector3.Dot(p - c, up); if (h > end) end = h; if (h < lo) lo = h; }
            float len = end - lo, band = Math.Min(Clamp(wide * .13f, .08f, 1.8f) * gain, len * .25f); if (Math.Abs(end) > len * .1f || band < .02f || len < wide * .15f) return;      // only a mesh that really ends here
            Refine(c, wide * 3, band * .35f, up, band * 2f); Axes(up, out var ax, out var ay); int skin = v.Count; copies.Clear();
            float In(Vector3 p) => -Vector3.Dot(p - c, up); float X(Vector3 p) => Vector3.Dot(p - c, ax); float Y(Vector3 p) => Vector3.Dot(p - c, ay);
            var wall = new HashSet<int>(); var back = new List<int>();
            foreach (var l in tris)
            {
                int o = 0;
                for (int i = 0; i < l.Count; i += 3)
                {
                    int a = l[i], b = l[i + 1], e = l[i + 2]; Vector3 q = (v[a] + v[b] + v[e]) / 3; float h = In(q); bool keep = true;
                    if (h < band * 1.5f)
                    {
                        if (h < band * .15f && Vector3.Dot(Cross(a, b, e).normalized, up) > .7f) { foreach (int x in new[] { a, b, e }) { int w = Copy(x); burnt.Add(w); wall.Add(w); loose.Add(w); } keep = false; }
                        else if (h < band * (.05f + 1.15f * Rough(X(q) * .9f / band, Y(q) * .9f / band))) keep = false;
                        else { back.Add(a); back.Add(e); back.Add(b); }
                    }
                    if (keep) { l[o++] = a; l[o++] = b; l[o++] = e; } else torn++;
                }
                l.RemoveRange(o, l.Count - o);
            }
            foreach (int i in wall) { var p = v[i]; v[i] = p - up * (band * (.9f + 1.1f * Rough(X(p) * .7f / band, Y(p) * .7f / band))); }
            for (int i = 0; i < skin; i++)
            {
                var p = v[i]; float h = In(p); if (h > band * 3f) continue; float x = X(p) / band, y = Y(p) / band;
                float g = Clamp(1 - h / (band * 1.6f), 0, 1); if (g <= 0) continue; g *= g;
                loose.Add(i); var side = (ax * X(p) + ay * Y(p)).normalized; v[i] = p + side * (band * g * (1.1f * Rough(x * .6f + 7, y * .6f + 7) - .75f)) + up * (band * g * .5f * (Rough(x * .8f + 3, y * .8f + 3) - .5f));
            }
            copies.Clear(); foreach (int i in back) { int w = Copy(i); burnt.Add(w); loose.Add(w); }        // the inside face of the bent plates
        }

        /// <summary>Cuts triangles near a hit smaller, so a flat plate has points to move. An edge is cut or not by where it lies alone, so neighbours always agree and no gaps open.</summary>
        void Refine(Vector3 c, float r, float size, Vector3 up = default, float band = 0)
        {
            // from coarse to fine, or a hit in the middle of a huge triangle would be far from all its edges. The whole mesh is read once; after that only what lies near the hit.
            var lists = new List<List<int>>(All()); var cand = new List<int>[lists.Count]; float wide = r; if (band <= 0) while (wide < 8f) wide *= 2;
            for (int q = 0; q < lists.Count; q++)
            {
                var o = lists[q]; var near = cand[q] = new List<int>();
                for (int i = 0; i < o.Count; i += 3)
                {
                    if (band > 0) { near.Add(i); continue; }
                    Vector3 a = v[o[i]], b = v[o[i + 1]], e = v[o[i + 2]]; float x0 = Math.Min(a.x, Math.Min(b.x, e.x)), x1 = Math.Max(a.x, Math.Max(b.x, e.x)), y0 = Math.Min(a.y, Math.Min(b.y, e.y)), y1 = Math.Max(a.y, Math.Max(b.y, e.y)), z0 = Math.Min(a.z, Math.Min(b.z, e.z)), z1 = Math.Max(a.z, Math.Max(b.z, e.z));
                    // only what can touch the fine zone, or is big enough to be cut on the way down
                    float big = Math.Max(x1 - x0, Math.Max(y1 - y0, z1 - z0)), m = Math.Max(r, 2 * big); if (c.x > x0 - m && c.x < x1 + m && c.y > y0 - m && c.y < y1 + m && c.z > z0 - m && c.z < z1 + m) near.Add(i);
                }
            }
            for (float q = wide; q > r * 1.5f; q /= 2) Cut(c, q, Math.Max(q, size), default, 0, lists, cand);
            Cut(c, r, size, up, band, lists, cand);
        }

        void Cut(Vector3 c, float r, float size, Vector3 up, float band, List<List<int>> lists, List<int>[] cand)
        {
            float s2 = size * size, r2 = r * r;
            for (int pass = 0; pass < 11 && v.Count < MaxVerts; pass++)
            {
                var mid = new Dictionary<long, int>(); bool any = false;
                bool Long(int a, int b)
                {
                    Vector3 p = v[a], q = v[b] - p; float l = q.sqrMagnitude; if (l < s2) return false;
                    if (band > 0) { float x = Vector3.Dot(p - c, up), y = x + Vector3.Dot(q, up); if (x * y > 0 && Math.Min(Math.Abs(x), Math.Abs(y)) > band) return false; }
                    float h = Clamp(Vector3.Dot(c - p, q) / l, 0, 1); return (p + q * h - c).sqrMagnitude < r2;
                }
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; if (mid.TryGetValue(key, out int i)) return i;
                    i = v.Count; v.Add((v[a] + v[b]) / 2); if (n.Count > 0) n.Add((n[a] + n[b]).normalized); if (t.Count > 0) { Vector3 g = new Vector3(t[a].x + t[b].x, t[a].y + t[b].y, t[a].z + t[b].z).normalized; t.Add(new Vector4(g.x, g.y, g.z, t[a].w)); }
                    if (u.Count > 0) u.Add((u[a] + u[b]) / 2); return mid[key] = i;
                }
                for (int li = 0; li < lists.Count; li++)
                {
                    var o = lists[li]; var near = cand[li]; int count = near.Count;
                    for (int ni = 0; ni < count; ni++)
                    {
                        int i = near[ni];
                        int a = o[i], b = o[i + 1], e = o[i + 2]; bool x = Long(a, b), y = Long(b, e), z = Long(e, a); if (!x && !y && !z) continue; any = true;
                        while (!(x && !z)) { if (x && y && z) break; int q = a; a = b; b = e; e = q; bool f = x; x = y; y = z; z = f; }       // turn it so the cut edges come first
                        int A = Mid(a, b); void Put(int p, int q, int w) { near.Add(o.Count); o.Add(p); o.Add(q); o.Add(w); } void Set(int p, int q, int w) { o[i] = p; o[i + 1] = q; o[i + 2] = w; }
                        if (x && y && z) { int B = Mid(b, e), C = Mid(e, a); Set(a, A, C); Put(A, b, B); Put(C, B, e); Put(A, B, C); }
                        else if (y) { int B = Mid(b, e); Set(A, b, B); Put(a, A, B); Put(a, B, e); }
                        else { Set(a, A, e); Put(A, b, e); }
                    }
                }
                if (!any) break;
            }
        }
    }
}
