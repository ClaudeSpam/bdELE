// Missile Foundry: turns a MissileDesign into one mesh with a submesh per paint. Plain C#, so the preview tool and the game draw the same thing.
// Axes: z forward, y up, x right, metres, tail end of the body at z = 0.
using System;
using System.Collections.Generic;
namespace MissileFoundry
{
    public struct V3
    {
        public float x, y, z; public V3(float X, float Y, float Z) { x = X; y = Y; z = Z; }
        public static V3 operator +(V3 a, V3 b) { return new V3(a.x + b.x, a.y + b.y, a.z + b.z); }
        public static V3 operator -(V3 a, V3 b) { return new V3(a.x - b.x, a.y - b.y, a.z - b.z); }
        public static V3 operator *(V3 a, float k) { return new V3(a.x * k, a.y * k, a.z * k); }
        public static float Dot(V3 a, V3 b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
        public static V3 Cross(V3 a, V3 b) { return new V3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); }
        public V3 Unit { get { float l = (float)Math.Sqrt(Dot(this, this)); return l < 1e-9f ? new V3(0, 0, 1) : this * (1 / l); } }
    }
    public class MeshMaker
    {
        public const int Body = 0, Second = 1, Accent = 2, Nose = 3, Dark = 4, Metal = 5, Glass = 6, Slots = 7;
        // Texture rows (v from, v to). Every row repeats sideways; the last block holds single pictures.
        public static readonly float[] Plain = { .885f, .99f }, Rivets = { .76f, .87f }, Holes = { .635f, .745f }, Heat = { .57f, .62f }, Ribs = { .505f, .555f };
        public static readonly float[] Hatch = { .01f, .26f, .24f, .49f }, Vent = { .26f, .26f, .49f, .49f }, Arrow = { .51f, .26f, .74f, .49f }, Warn = { .76f, .26f, .99f, .49f },
            TextA = { .01f, .135f, .49f, .245f }, Smooth = { .02f, .9f, .2f, .97f }, TextB = { .51f, .135f, .99f, .245f }, FinCell = { .01f, .01f, .24f, .12f };
        public readonly List<V3> v = new List<V3>(), n = new List<V3>(); public readonly List<float> uv = new List<float>(); public readonly List<int>[] tri = new List<int>[Slots];
        readonly List<V3> anchor = new List<V3>(); V3 hold; // hold.z < 0: follows the skin where it is; else moves with that skin point (angle, radius, z)
        public float length, tailExtra; int seg; const float Tau = 6.2831853f;
        public MeshMaker() { for (int i = 0; i < Slots; i++) tri[i] = new List<int>(); hold = new V3(0, 0, -1); }

        int P(V3 p, V3 q, float a, float b) { v.Add(p); n.Add(q.Unit); anchor.Add(hold); uv.Add(a); uv.Add(b); return v.Count - 1; }
        void T(int s, int a, int b, int c)
        {
            V3 g = V3.Cross(v[b] - v[a], v[c] - v[a]); if (V3.Dot(g, g) < 1e-16f) return;
            bool ok = V3.Dot(g, n[a] + n[b] + n[c]) < 0; // Unity winds front faces clockwise
            tri[s].Add(a); tri[s].Add(ok ? c : b); tri[s].Add(ok ? b : c);
        }
        void Q(int s, int a, int b, int c, int d) { T(s, a, b, c); T(s, a, c, d); }
        /// <summary>Flat quad with one normal, pointing away from 'inside'.</summary>
        void Flat(int s, V3 a, V3 b, V3 c, V3 d, V3 inside, float[] cell = null, float rep = 0)
        {
            V3 g = V3.Cross(c - a, d - b).Unit; if (V3.Dot(g, (a + b + c + d) * .25f - inside) < 0) g = g * -1;
            float u0, v0, u1, v1; if (cell != null && cell.Length == 4) { u0 = cell[0]; v0 = cell[1]; u1 = cell[2]; v1 = cell[3]; }
            else { var r = cell ?? Plain; v0 = r[0] + .01f; v1 = r[1] - .01f; u0 = 0; u1 = rep > 0 ? rep : .3f; }
            Q(s, P(a, g, u0, v0), P(b, g, u1, v0), P(c, g, u1, v1), P(d, g, u0, v1));
        }
        static V3 Polar(float r, float a, float z) { return new V3(r * (float)Math.Sin(a), r * (float)Math.Cos(a), z); }

        // ---- the player's own body points
        /// <summary>The section at a place along the body, smoothly between the points.</summary>
        public static ShapePoint At(List<ShapePoint> p, float t)
        {
            if (p.Count == 0) return new ShapePoint(t, 1, 1); if (t <= p[0].t) return p[0]; if (t >= p[p.Count - 1].t) return p[p.Count - 1];
            int i = 0; while (p[i + 1].t < t) i++; ShapePoint a = p[i], b = p[i + 1]; float k = (t - a.t) / Math.Max(1e-5f, b.t - a.t); int I = i;
            Func<Func<ShapePoint, float>, float> S = f =>
            {   // cubic whose slopes never overshoot, so the skin does not bulge between points
                Func<int, float> D = j => j < 0 || j > p.Count - 2 ? 0 : (f(p[j + 1]) - f(p[j])) / Math.Max(1e-5f, p[j + 1].t - p[j].t); Func<float, float, float> H = (x, y) => x * y <= 0 ? 0 : 2 * x * y / (x + y);
                float h = b.t - a.t, m0 = I == 0 ? D(0) : H(D(I - 1), D(I)), m1 = I == p.Count - 2 ? D(I) : H(D(I), D(I + 1)), k2 = k * k, k3 = k2 * k;
                return (2 * k3 - 3 * k2 + 1) * f(a) + (k3 - 2 * k2 + k) * h * m0 + (3 * k2 - 2 * k3) * f(b) + (k3 - k2) * h * m1;
            };
            var o = new ShapePoint(t, S(q => q.wide), S(q => q.tall), S(q => q.lift), S(q => q.square), S(q => q.taper), S(q => q.shift)) { sharp = S(q => q.sharp) };
            if (a.dx != null || b.dx != null) { o.dx = new float[ShapePoint.Ring]; o.dy = new float[ShapePoint.Ring]; for (int j = 0; j < ShapePoint.Ring; j++) { int J = j; o.dx[j] = S(q => q.dx == null ? 0 : q.dx[J]); o.dy[j] = S(q => q.dy == null ? 0 : q.dy[J]); } }
            return o;
        }
        public static V3 Skin(ShapePoint s, float sn, float cs, float r, float R, float z)
        {
            float x, y; Outline(s, sn, cs, out x, out y); return new V3(x * r * s.wide * (1 - s.taper * y) + s.shift * R, y * r * s.tall + s.lift * R, z);
        }
        static void Plain2(ShapePoint s, float sn, float cs, out float x, out float y) { float e = Math.Max(1.4f, s.square), k = (float)Math.Pow(Math.Pow(Math.Abs(sn), e) + Math.Pow(Math.Abs(cs), e), -1 / e); x = sn * k; y = cs * k; }
        /// <summary>The outline of a section for radius 1, before width, height and taper: a round to square curve plus what the player pulled.</summary>
        static void Outline(ShapePoint s, float sn, float cs, out float x, out float y)
        {
            Plain2(s, sn, cs, out x, out y); if (s.dx == null && s.sharp <= 0) return; const int n = ShapePoint.Ring;
            float f = (float)Math.Atan2(sn, cs) / Tau * n; if (f < 0) f += n; int i = (int)Math.Floor(f + 1e-4f); float t = Math.Max(0, Math.Min(1, f - i)); i = i % n; int a = (i + n - 1) % n, b = (i + 1) % n, c = (i + 2) % n;
            if (s.dx != null)
            {   // smooth curve through the pulled points
                float t2 = t * t, t3 = t2 * t, w0 = -.5f * t3 + t2 - .5f * t, w1 = 1.5f * t3 - 2.5f * t2 + 1, w2 = -1.5f * t3 + 2 * t2 + .5f * t, w3 = .5f * t3 - .5f * t2; x += s.dx[a] * w0 + s.dx[i] * w1 + s.dx[b] * w2 + s.dx[c] * w3; y += s.dy[a] * w0 + s.dy[i] * w1 + s.dy[b] * w2 + s.dy[c] * w3;
            }
            if (s.sharp > 0) { float x0, y0, x1, y1; Vertex(s, i, out x0, out y0); Vertex(s, b, out x1, out y1); x += (x0 + (x1 - x0) * t - x) * s.sharp; y += (y0 + (y1 - y0) * t - y) * s.sharp; }
        }
        static void Vertex(ShapePoint s, int i, out float x, out float y) { double a = i * Math.PI * 2 / ShapePoint.Ring; Plain2(s, (float)Math.Sin(a), (float)Math.Cos(a), out x, out y); if (s.dx != null) { x += s.dx[i]; y += s.dy[i]; } }
        /// <summary>Ring point i as the player sees it, in section radii from the middle.</summary>
        public static V3 RingPoint(ShapePoint s, int i) { float x, y; Vertex(s, i, out x, out y); return new V3(x * s.wide * (1 - s.taper * y), y * s.tall, 0); }
        public static void SetRingPoint(ShapePoint s, int i, float X, float Y)
        {
            if (s.dx == null) { s.dx = new float[ShapePoint.Ring]; s.dy = new float[ShapePoint.Ring]; } double a = i * Math.PI * 2 / ShapePoint.Ring; float bx, by; Plain2(s, (float)Math.Sin(a), (float)Math.Cos(a), out bx, out by);
            float y = Y / s.tall, q = 1 - s.taper * y; if (Math.Abs(q) < .15f) q = q < 0 ? -.15f : .15f; s.dx[i] = Math.Max(-3, Math.Min(3, X / s.wide / q - bx)); s.dy[i] = Math.Max(-3, Math.Min(3, y - by));
        }
        /// <summary>Gives a section the outline of a polygon (x, y pairs), keeping its corners.</summary>
        public static void SetPolygon(ShapePoint s, float[] g)
        {
            const int n = ShapePoint.Ring; int m = g.Length / 2; s.square = 2; s.taper = 0; s.sharp = 1; s.dx = new float[n]; s.dy = new float[n];
            for (int i = 0; i < n; i++)
            {   // where the line from the middle leaves the polygon
                float sn = (float)Math.Sin(i * Math.PI * 2 / n), cs = (float)Math.Cos(i * Math.PI * 2 / n), best = 0; for (int j = 0; j < m; j++) { int k = (j + 1) % m; float x0 = g[2 * j], y0 = g[2 * j + 1], ex = g[2 * k] - x0, ey = g[2 * k + 1] - y0, det = sn * ey - cs * ex; if (Math.Abs(det) < 1e-6f) continue; float u = (x0 * ey - y0 * ex) / det, w = (x0 * cs - y0 * sn) / det; if (u > 0 && w >= -1e-4f && w <= 1.0001f) best = Math.Max(best, u); }
                s.dx[i] = sn * best - sn; s.dy[i] = cs * best - cs;
            }
            for (int j = 0; j < m; j++) { float f = (float)Math.Atan2(g[2 * j], g[2 * j + 1]) / Tau * n; int i = ((int)Math.Round(f) % n + n) % n; double a = i * Math.PI * 2 / n; s.dx[i] = g[2 * j] - (float)Math.Sin(a); s.dy[i] = g[2 * j + 1] - (float)Math.Cos(a); }
        }
        /// <summary>Area, half width and top of a section of radius 1.</summary>
        public static void Measure(ShapePoint s, out float area, out float half, out float top)
        {
            if (s.dx == null && s.sharp <= 0) { float fill = 3.1416f + (4 - 3.1416f) * Math.Min(1, Math.Max(0, (s.square - 2) / 4)); area = fill * s.wide * s.tall; half = s.wide; top = s.tall; return; }
            area = half = top = 0; V3 p = Skin(s, 0, 1, 1, 0, 0); for (int i = 1; i <= 64; i++) { double a = i * Math.PI / 32; V3 q = Skin(s, (float)Math.Sin(a), (float)Math.Cos(a), 1, 0, 0); area += (p.y * q.x - p.x * q.y) / 2; half = Math.Max(half, Math.Abs(q.x)); top = Math.Max(top, q.y); p = q; } area = Math.Max(.02f, Math.Abs(area)); half = Math.Max(.05f, half); top = Math.Max(.02f, top);
        }
        // sections are asked for thousands of times at the same few places
        readonly Dictionary<float, ShapePoint> known = new Dictionary<float, ShapePoint>(); ShapePoint one; Func<float, float> boosterRadius;
        ShapePoint Sec(MissileDesign d, float t) { if (one != null) return one; ShapePoint s; if (known.TryGetValue(t, out s)) return s; if (known.Count > 20000) known.Clear(); return known[t] = At(d.points, t); }
        V3 Move(V3 q, V3 h, MissileDesign d)
        {
            float R = d.diameter / 2;
            if (h.z >= 0) { var s = Sec(d, h.z / length); float sn = (float)Math.Sin(h.x), cs = (float)Math.Cos(h.x); return q + Skin(s, sn, cs, h.y, R, 0) - new V3(sn * h.y, cs * h.y, 0); }
            float rho = (float)Math.Sqrt(q.x * q.x + q.y * q.y), body = boosterRadius != null ? boosterRadius(q.z) : BodyRadius(d, q.z); var S = Sec(d, Math.Max(0, Math.Min(1, q.z / length))); if (rho < 1e-6f) return q + new V3(S.shift * R, S.lift * R, 0);
            float a = q.x / rho, b = q.y / rho; if (rho <= body) return Skin(S, a, b, rho, R, q.z); return Skin(S, a, b, body, R, q.z) + new V3(a, b, 0) * (rho - body);
        }
        static float BodyRadius(MissileDesign d, float z) { float R = d.diameter / 2, F = d.Stepped ? d.noseDiameter / 2 : R; if (z <= d.motor) return R; if (d.Stepped && z < d.motor + d.step) return R + (F - R) * (z - d.motor) / d.step; return F; }
        void Shape(MissileDesign d, bool always = false)
        {
            if (d.points.Count == 0 && !always) return; const float e = 1e-3f;
            for (int i = 0; i < v.Count; i++)
            {
                V3 q = v[i], N = n[i], t = V3.Cross(N, Math.Abs(N.z) < .9f ? new V3(0, 0, 1) : new V3(1, 0, 0)).Unit, u = V3.Cross(N, t), o = Move(q, anchor[i], d); v[i] = o;
                if (anchor[i].z >= 0) continue; V3 w = V3.Cross(Move(q + t * e, anchor[i], d) - Move(q - t * e, anchor[i], d), Move(q + u * e, anchor[i], d) - Move(q - u * e, anchor[i], d)); if (V3.Dot(w, w) > 1e-18f) { w = w.Unit; n[i] = V3.Dot(w, N) < 0 ? w * -1 : w; }
            }
        }

        // ---- things spun round the axis
        void Strip(int s, float z0, float r0, float z1, float r1, float[] row, bool flip = false, V3? n0 = null, V3? n1 = null, bool inside = false)
        {
            float dz = z1 - z0, dr = r1 - r0; V3 sl = new V3(dz, -dr, 0).Unit; V3 a = n0 ?? sl, b = n1 ?? sl; float k = inside ? -1 : 1;
            float h = row[1] - row[0]; int rep = Math.Max(1, (int)Math.Round(Tau * Math.Max(r0, r1) / tile)); int p0 = 0, p1 = 0;
            for (int i = 0; i <= seg; i++)
            {
                float t = (float)i / seg, an = t * Tau, si = (float)Math.Sin(an), co = (float)Math.Cos(an);
                int q0 = P(new V3(r0 * si, r0 * co, z0), new V3(a.x * si, a.x * co, a.y) * k, t * rep, flip ? row[1] : row[0]), q1 = P(new V3(r1 * si, r1 * co, z1), new V3(b.x * si, b.x * co, b.y) * k, t * rep, flip ? row[0] : row[1]);
                if (i > 0) Q(s, p0, q0, q1, p1); p0 = q0; p1 = q1;
            }
        }
        float tile;   // width in metres that one repeat of the texture covers
        /// <summary>A body section: riveted joint at each end, plain skin between.</summary>
        void Section(int s, float z0, float r0, float z1, float r1, bool a = true, bool b = true)
        {
            float w = Math.Min(tile * .11f, (z1 - z0) * .3f), L = z1 - z0; Func<float, float> R = z => r0 + (r1 - r0) * (z - z0) / L; float p = z0, q = z1;
            if (a) { Strip(s, z0, r0, z0 + w, R(z0 + w), Rivets); p = z0 + w; }
            if (b) { q = z1 - w; Strip(s, q, R(q), z1, r1, Rivets, true); }
            Strip(s, p, R(p), q, R(q), Plain);
        }
        void Panels(int s, float z0, float z1, float r)
        {
            int k = Math.Max(1, (int)Math.Round((z1 - z0) / Math.Max(.45f, r * 5f))); for (int i = 0; i < k; i++) Section(s, z0 + (z1 - z0) * i / k, r, z0 + (z1 - z0) * (i + 1) / k, r);
        }
        void Ring(int s, float z, float w, float r, float h, float[] row = null)
        {
            float c = Math.Min(h, w * .25f); Strip(s, z, r - h * .3f, z + c, r + h, Plain); Strip(s, z + c, r + h, z + w - c, r + h, row ?? Plain); Strip(s, z + w - c, r + h, z + w, r - h * .3f, Plain);
        }
        void Disc(int s, float z, float r, bool forward, float[] row = null) { var q = new V3(0, forward ? 1 : -1, 0); Strip(s, z, r, z + (forward ? 1e-5f : -1e-5f), r * .02f, row ?? Plain, false, q, q); }
        void Lathe(int s, float z0, float len, float r, Func<float, float> f, int steps, float from = 0, float to = 1)
        {
            float pz = 0, pr = 0; V3 pn = new V3(1, 0, 0);
            for (int i = 0; i <= steps; i++)
            {
                float t = from + (to - from) * i / steps; if (to > .999f) { float e = 1 - (1 - (float)i / steps) * (1 - (float)i / steps); t = from + (to - from) * e; } // finer near the tip
                float z = z0 + len * t, R = r * Math.Max(0, f(t)), d = 1e-3f, sl = r * (f(Math.Min(1, t + d)) - f(Math.Max(0, t - d))) / (len * (Math.Min(1, t + d) - Math.Max(0, t - d)));
                var N = new V3(1, -sl, 0).Unit; if (i == steps && to > .999f) N = new V3(0, 1, 0);
                if (i > 0) Strip(s, pz, pr, z, R, Plain, i % 2 == 0, pn, N); pz = z; pr = R; pn = N;
            }
        }

        // ---- things stuck on the skin
        /// <summary>Block standing on the skin: length along z, half width, height, chamfered ends.</summary>
        void Block(int s, float ang, float r, float z0, float z1, float hw, float h, float slope = 0, float[] top = null, float topScale = .8f)
        {
            V3 up = Polar(1, ang, 0), side = new V3(up.y, -up.x, 0); float sink = r - (float)Math.Sqrt(Math.Max(0, r * r - hw * hw)) + r * .02f;
            Func<float, float, float, V3> C = (x, y, z) => up * (r + y) + side * x + new V3(0, 0, z); V3 mid = C(0, h * .2f, (z0 + z1) / 2); float w = hw * topScale;
            V3 a = C(-hw, -sink, z0), b = C(hw, -sink, z0), c = C(hw, -sink, z1), d = C(-hw, -sink, z1), e = C(-w, h, z0 + slope), f = C(w, h, z0 + slope), g = C(w, h, z1 - slope), i = C(-w, h, z1 - slope);
            Flat(s, e, i, g, f, mid, top); Flat(s, a, b, f, e, mid); Flat(s, b, c, g, f, mid); Flat(s, c, d, i, g, mid); Flat(s, d, a, e, i, mid);
        }
        /// <summary>Curved plate following the body; h = 0 gives a painted marking.</summary>
        void Plate(int s, float ang, float r, float z0, float z1, float width, float h, float[] cell, bool turn = false)
        {
            if (turn && ang < 0) cell = new[] { cell[2], cell[3], cell[0], cell[1] }; // reads the right way up on both sides
            
            int k = 6; float half = width / 2 / r, R = r + Math.Max(h, .0012f); int[] p = null;
            for (int i = 0; i <= k; i++)
            {
                float t = (float)i / k, a = ang - half + 2 * half * t; V3 N = Polar(1, a, 0); float U = cell[0] + (cell[2] - cell[0]) * t;
                int[] q = turn ? new[] { P(Polar(R, a, z0), N, cell[0], cell[3] + (cell[1] - cell[3]) * t), P(Polar(R, a, z1), N, cell[2], cell[3] + (cell[1] - cell[3]) * t) } : new[] { P(Polar(R, a, z0), N, U, cell[1]), P(Polar(R, a, z1), N, U, cell[3]) };
                if (i > 0) { Q(s, p[0], q[0], q[1], p[1]); if (h > 0) foreach (var z in new[] { z0, z1 }) { float a0 = a - 2 * half / k; Flat(s, Polar(r, a0, z), Polar(r, a, z), Polar(R, a, z), Polar(R, a0, z), Polar(r, a, (z0 + z1) / 2)); } }
                p = q;
            }
            if (h > 0) foreach (var a in new[] { ang - half, ang + half }) Flat(s, Polar(r * .99f, a, z0), Polar(r * .99f, a, z1), Polar(R, a, z1), Polar(R, a, z0), Polar(r, ang, (z0 + z1) / 2));
        }
        void Fin(FinSet f, float r, float zRear, int paint)
        {
            for (int i = 0; i < f.count; i++) { float a = (f.roll + f.spread * i / Math.Max(1, f.spread < 360 ? f.count - 1 : f.count)) * Tau / 360; hold = new V3(a, r, zRear + f.root * .5f); if (f.style == FinStyle.Grid) GridFin(f, r, zRear, a, paint); else Blade(f, r, zRear, a, paint); hold = new V3(0, 0, -1); }
        }
        void Blade(FinSet f, float r, float zr, float ang, int paint)
        {
            V3 up = Polar(1, ang, 0), side = new V3(up.y, -up.x, 0); float th = Math.Max(.005f, f.root * .028f), gap = f.moves ? r * .07f : -r * .06f, lead = zr + f.root;
            if (f.moves) { Block(Dark, ang, r, zr + f.root * .08f, zr + f.root * .95f, th * 3.4f, r * .035f, f.root * .1f); Block(Metal, ang, r, zr + f.root * .3f, zr + f.root * .75f, th * 2f, r * .1f, f.root * .04f); }
            else Block(paint, ang, r, zr, zr + f.root * 1.02f, th * 2.4f, r * .07f, f.root * .14f, null, .5f);
            Func<float, float, float, V3> C = (t, k, sgn) =>
            {   // t along the span, k 0..3 front edge, front ridge, rear ridge, rear edge
                float fr = lead - f.sweep * t, ch = f.root + (f.tip - f.root) * t, q = Math.Min(f.root * .16f, ch * .3f), z = k == 0 ? fr : k == 1 ? fr - q : k == 2 ? fr - ch + q * .8f : fr - ch, w = (k == 1 || k == 2) ? th * (1 - .45f * t) : th * .12f;
                return up * (r + gap + (f.span - gap) * t) + side * (w * sgn) + new V3(0, 0, z);
            };
            float cut = f.tipColour ? .84f : 1f; var spans = f.tipColour ? new[] { 0, cut, 1f } : new[] { 0, 1f };
            for (int j = 0; j + 1 < spans.Length; j++)
            {
                float t0 = spans[j], t1 = spans[j + 1]; int s = j == 1 ? Accent : paint;
                foreach (float g in new[] { -1f, 1f })
                {
                    for (int k = 0; k < 3; k++) { V3 A = C(t0, k, g), B = C(t0, k + 1, g), D = C(t1, k + 1, g), E = C(t1, k, g), I = (A + B + D + E) * .25f - side * g; Flat(k == 0 && j == 0 ? Metal : s, A, B, D, E, I, k == 1 && j == 0 ? FinCell : null); }
                }
                foreach (int k in new[] { 0, 3 }) { V3 I = (C(.5f, 1, 0) + C(.5f, 2, 0)) * .5f; Flat(s, C(t0, k, -1), C(t0, k, 1), C(t1, k, 1), C(t1, k, -1), I); }
            }
            int cap = f.tipColour ? Accent : paint; V3 M = C(.5f, 1, 0); foreach (float e in new[] { 0f, 1f }) for (int k = 0; k < 3; k++) Flat(e > 0 ? cap : paint, C(e, k, -1), C(e, k + 1, -1), C(e, k + 1, 1), C(e, k, 1), C(.5f, k, 0));
        }
        void GridFin(FinSet f, float r, float zr, float ang, int paint)
        {
            V3 up = Polar(1, ang, 0), side = new V3(up.y, -up.x, 0), fw = new V3(0, 0, 1); float d = f.tip, w = f.root / 2, y0 = r * 1.16f, y1 = r + f.span, t = f.root * .03f, z = zr + d / 2;
            Action<int, float, float, float, float, float, float> Bar = (s, x0, a0, x1, a1, th, dep) =>
            {   // plate from (x0,a0) to (x1,a1) seen along the missile
                V3 A = side * x0 + up * a0 + fw * z, B = side * x1 + up * a1 + fw * z, D = (B - A).Unit, N = V3.Cross(D, fw).Unit * (th / 2), F = fw * (dep / 2), M = (A + B) * .5f;
                Flat(s, A - N - F, B - N - F, B - N + F, A - N + F, M); Flat(s, A + N - F, B + N - F, B + N + F, A + N + F, M); Flat(s, A - N + F, B - N + F, B + N + F, A + N + F, M); Flat(s, A - N - F, B - N - F, B + N - F, A + N - F, M);
            };
            Bar(paint, -w, y0, w, y0, t * 1.6f, d); Bar(Accent, -w, y1, w, y1, t * 1.6f, d); Bar(paint, -w, y0 - t * .8f, -w, y1 + t * .8f, t * 1.6f, d); Bar(paint, w, y0 - t * .8f, w, y1 + t * .8f, t * 1.6f, d);
            float H = y1 - y0, W = 2 * w, c = W / 3f;
            for (float o = -H; o < W; o += c)
            {   // two families of diagonals, clipped to the frame
                float a = Math.Max(0, -o), b = Math.Min(H, W - o); if (b - a < c * .15f) continue;
                Bar(Metal, -w + o + a, y0 + a, -w + o + b, y0 + b, t * .55f, d * .8f); Bar(Metal, w - o - a, y0 + a, w - o - b, y0 + b, t * .55f, d * .8f);
            }
            Block(Metal, ang, r, z - d * .7f, z + d * .7f, w * .32f, r * .17f, d * .15f);
        }
        void Duct(float ang, float r, float z0, float z1, float hw, float h, bool scoop)
        {   // squared pipe along the body with an open, raked mouth and a tapered rear
            V3 up = Polar(1, ang, 0), side = new V3(up.y, -up.x, 0); float L = z1 - z0, back = Math.Min(L * .3f, h * 3.2f), rake = h * (scoop ? .55f : 1.1f), sink = r * .35f, lip = Math.Min(h * .35f, L * .1f), wall = h * .11f;
            float[] X = { -1, -1, -.72f, .72f, 1, 1 }, Y = { 0, .72f, 1, 1, .72f, 0 };
            Func<float, float, float, V3[]> R = (z, k, tilt) => { var o = new V3[6]; for (int i = 0; i < 6; i++) { float y = Y[i] * h * k; o[i] = side * (X[i] * hw * (.55f + .45f * k)) + up * (Y[i] == 0 ? r - sink : r + y) + new V3(0, 0, z - tilt * (scoop ? 1 - Y[i] : Y[i])); } return o; };
            var S = new[] { R(z0, .12f, 0), R(z0 + back, 1, 0), R(z1 - lip * 1.8f - rake, 1, 0), R(z1 - lip, 1, rake), R(z1, .97f, rake) }; int[] sl = { Body, Body, Body, Accent };
            for (int j = 0; j < 4; j++) for (int i = 0; i < 5; i++) { V3 I = up * (r + h * .3f) + new V3(0, 0, (S[j][i].z + S[j + 1][i].z) / 2); Flat(sl[j], S[j][i], S[j][i + 1], S[j + 1][i + 1], S[j + 1][i], I, null, .4f); }
            V3 c = up * (r + h * .5f); var In = new V3[6]; var De = new V3[6];
            for (int i = 0; i < 6; i++) { V3 p = S[4][i]; float x = X[i] * (hw * .985f - wall), y = Y[i] == 0 ? r + wall * .4f : r + Y[i] * (h * .97f) - wall; In[i] = side * x + up * y + new V3(0, 0, p.z); De[i] = In[i] - new V3(0, 0, h * 1.5f); }
            for (int i = 0; i < 6; i++)
            {
                int k = (i + 1) % 6; V3 mz = (In[i] + De[k]) * .5f, ax = c + new V3(0, 0, mz.z); Flat(Accent, S[4][i], S[4][k], In[k], In[i], c + new V3(0, 0, z0));
                Flat(Dark, In[i], In[k], De[k], De[i], mz * 2 - ax);
            }
            V3 bk = new V3(0, 0, z0); Flat(Dark, De[0], De[1], De[4], De[5], bk); Flat(Dark, De[1], De[2], De[3], De[4], bk);
        }

        // ---- the whole missile
        public static MeshMaker Build(MissileDesign d, int segments = 48)
        {
            var m = new MeshMaker(); m.seg = Fine(d, segments); m.Make(d); return m;
        }
        static int Fine(MissileDesign d, int n) { return d.points.Exists(p => p.dx != null || p.sharp > 0) ? n <= 24 ? 32 : 64 : n; } // so mesh edges land on the ring points
        /// <summary>One rocket stage, in the same axes as the missile: it sits behind z = 0.</summary>
        public static MeshMaker Booster(MissileDesign d, int i, int segments = 48) { var m = new MeshMaker(); m.seg = Fine(d, segments); m.MakeBooster(d, i); return m; }
        /// <summary>Missile and all its stages in one, for pictures.</summary>
        public static MeshMaker Whole(MissileDesign d, int segments = 48)
        {
            var m = Build(d, segments); for (int i = 0; i < d.stages.Count; i++) { var b = Booster(d, i, segments); int o = m.v.Count; m.v.AddRange(b.v); m.n.AddRange(b.n); m.uv.AddRange(b.uv); for (int s = 0; s < Slots; s++) foreach (int q in b.tri[s]) m.tri[s].Add(q + o); } if (d.engine == EngineKind.Prop) { var b = Propeller(d); int o = m.v.Count; m.v.AddRange(b.v); m.n.AddRange(b.n); m.uv.AddRange(b.uv); for (int s = 0; s < Slots; s++) foreach (int q in b.tri[s]) m.tri[s].Add(q + o); } return m;
        }
        public static float StageTop(MissileDesign d, int i) { float z = 0; for (int k = 0; k < i; k++) z -= d.stages[k].length; return z; }
        void MakeBooster(MissileDesign d, int i)
        {
            var g = d.stages[i]; float R = g.diameter / 2, top = i > 0 ? d.stages[i - 1].diameter / 2 : d.diameter / 2 * (d.tail == TailStyle.Rocket ? 1 : .72f), L = g.length, la = Math.Max(R * .7f, Math.Min(L * .35f, Math.Abs(R - top) * 2.4f)); la = Math.Min(la, L * .4f); int back = d.twoTone ? Second : Body; length = L; tile = Math.Max(.16f, Tau * R / 3.2f);
            one = d.points.Count > 0 ? At(d.points, 0) : new ShapePoint(0, 1, 1); boosterRadius = z => z <= L - la ? R : R + (top - R) * Math.Min(1, (z - (L - la)) / la);
            float tl = Math.Min(R * 1.2f, L * .2f), band = Math.Min(R * .4f, .1f); Section(Dark, 0, R * .985f, tl, R * .985f, false, true); Exhaust(R * .985f, g.engine); Ring(Metal, tl - R * .06f, R * .12f, R, R * .03f); if (g.engine == EngineKind.Ramjet) for (int k = 0; k < 4; k++) Duct(Tau * k / 4, R, tl * .9f, Math.Max(tl * 1.6f, L - la - R * .2f), R * .3f, R * .5f, false);
            Panels(back, tl, L - la, R); Ring(Metal, L - la - R * .06f, R * .12f, R, R * .03f); Section(Second, L - la, R, L, top); Ring(Accent, L - Math.Min(top * .16f, la * .3f), Math.Min(top * .16f, la * .3f), top, top * .02f); Disc(Dark, L - .003f, top * .97f, true); Strip(Accent, L - la - band * 2.2f, R * 1.003f, L - la - band * 1.2f, R * 1.003f, Plain);
            var bc = d.colours[back]; int ink = bc[0] + bc[1] + bc[2] < 1.4f ? Accent : Dark; float room = L - la - tl, tn = Math.Min(room * .4f, R * 2.7f), tw = tn / 4.4f; foreach (float a in new[] { Tau * .24f, -Tau * .24f }) Plate(ink, a, R, tl + room * .4f, tl + room * .4f + tn, tw, 0, TextA, true);
            foreach (float a in new[] { Tau * .375f, Tau * .625f }) Block(back, a, R, tl + R * .3f, L - la - R * .3f, R * .12f, R * .1f, R * .2f, Plain);
            for (int k = 0; k < 8; k++) Block(Metal, Tau * (k + .5f) / 8, R, L - la - R * .16f, L - la + R * .02f, R * .05f, R * .05f, R * .03f); // separation bolts
            if (g.fins > .02f) Fin(StageFins(g), R, L * .02f, back); if (d.points.Count > 0) Shape(d, true); float down = StageTop(d, i) - L; for (int k = 0; k < v.Count; k++) v[k] = v[k] + new V3(0, 0, down);
        }
        public static FinSet StageFins(BoostStage g) { float D = g.diameter; return g.grid ? new FinSet { style = FinStyle.Grid, root = D * .9f, tip = Math.Min(D * .3f, g.length * .2f), span = D * Math.Max(.35f, g.fins), count = 4, roll = 45 } : new FinSet { root = Math.Min(g.length * .7f, D * 1.25f), tip = Math.Min(g.length * .4f, D * .6f), span = D * g.fins, sweep = Math.Min(g.length * .3f, D * .62f), count = 4, roll = 45 }; }
        void Make(MissileDesign d)
        {
            float R = d.diameter / 2, F = d.Stepped ? d.noseDiameter / 2 : R; tile = Math.Max(.16f, Tau * R / 3.2f); int back = d.twoTone ? Second : Body;
            float zm = d.motor, zs = zm + (d.Stepped ? d.step : 0), zw = zs + d.warhead, zg = zw + d.seeker, ln = d.nose; length = zg + ln;
            // tail
            float tl = 0;
            if (d.tail == TailStyle.BoatTail || d.tail == TailStyle.Jet || d.tail == TailStyle.Bomb)
            {
                tl = Math.Min(d.motor * .45f, R * (d.tail == TailStyle.Bomb ? 3f : 2f)); float e = R * (d.tail == TailStyle.Bomb ? .5f : .7f); Lathe(back, 0, tl, 1, t => e + (R - e) * (float)Math.Sin(t * Math.PI / 2), 6, 0, .998f);
                if (d.tail == TailStyle.Bomb) { Disc(Dark, 0, e, false); tailExtra = 0; } else Exhaust(e, d.engine);
            }
            else { tl = Math.Min(R * 1.5f, d.motor * .25f); Section(Dark, 0, R * .985f, tl, R * .985f, false, true); Exhaust(R * .985f, d.engine); }
            // motor, step, warhead, electronics
            Ring(Metal, tl - R * .06f, R * .12f, R, R * .03f); Panels(back, tl, zm, R);
            float band = Math.Min(R * .5f, .09f);
            if (d.Stepped) { Ring(Accent, zm - R * .1f, R * .2f, R, R * .045f); Section(back, zm, R, zs, F); Ring(Metal, zs - F * .08f, F * .16f, F, F * .04f); }
            else Ring(Metal, zm - R * .06f, R * .12f, R, R * .03f);
            float b0 = zs + band * .9f; Section(Body, zs, F, b0, F, true, false); Strip(Accent, b0, F * 1.003f, b0 + band, F * 1.003f, Plain); float rest = zw - (b0 + band);
            if (d.fragCase) { float c = b0 + band + rest * .16f, e = zw - rest * .16f; Section(Body, b0 + band, F, c, F, false); int k = Math.Max(1, (int)Math.Round((e - c) / (tile * .11f))); Ring(Metal, c - F * .03f, F * .06f, F, F * .02f); for (int i = 0; i < k; i++) Strip(Second, c + (e - c) * i / k, F * 1.004f, c + (e - c) * (i + 1) / k, F * 1.004f, Holes); Ring(Metal, e - F * .03f, F * .06f, F, F * .02f); Section(Body, e, F, zw, F); }
            else Section(Body, b0 + band, F, zw, F, false);
            Panels(Body, zw, zg, F); NoseCone(d, zg, ln, F);
            // extras on the skin
            float side = Tau / 4, ha = Math.Min(d.seeker * .5f, F * 1.5f), hz = zw + (d.seeker - ha) / 2;
            Plate(Body, side, F, hz, hz + ha, F * .85f, F * .03f, Hatch); Plate(Body, -side, F, hz, hz + ha, F * .85f, F * .03f, Hatch); Plate(Second, Tau * .3f + side, F, hz + ha * .15f, hz + ha * .85f, F * .5f, F * .03f, Vent);
            var bc = d.colours[Body]; int ink = bc[0] + bc[1] + bc[2] < 1.4f ? Accent : Dark; // lettering stays readable on dark paint
            float mz = tl + (zm - tl) * d.stencilAt, tw = R * .62f, tn = tw * 4.4f; if (tn > (zm - tl) * .4f) { tn = (zm - tl) * .4f; tw = tn / 4.4f; }
            foreach (float a in new[] { side * .96f, -side * .96f }) { Plate(ink, a, R, mz, mz + tn, tw, 0, TextA, true); float w = Math.Min(R * .6f, d.warhead * .4f), wz = zw - rest * .5f - w / 2; if (!d.fragCase) Plate(ink, a, F, wz, wz + w, w, 0, Warn, true); }
            foreach (float a in new[] { .125f, .375f, .625f, .875f }) { float l = Math.Min(d.seeker * .3f, F * 1.2f), q = zg - l * 1.35f; Plate(Dark, Tau * a, F, q, q + l, F * .22f, F * .025f, Smooth); } // fuze windows
            Strip(Accent, zg - F * .22f, F * 1.003f, zg - F * .12f, F * 1.003f, Plain); Strip(Second, b0 + band * 1.35f, F * 1.003f, b0 + band * 1.6f, F * 1.003f, Plain);
            if (!d.Stepped) { float q = zm - R * 1.1f; Block(Metal, .5f, R, q - R * .3f, q + R * .3f, R * .22f, R * .06f, R * .05f, Vent); } // plug to the aircraft
            for (int i = 0; i < 12; i++) if (d.tail == TailStyle.Rocket) Block(Metal, Tau * i / 12, R * .985f, tl * .1f, tl * .1f + R * .1f, R * .05f, R * .03f, R * .02f);
            if (d.raceway) foreach (float a in new[] { Tau * .375f, Tau * .625f }) for (float q = tl + R; q < zm - R; q += Math.Max(.3f, R * 2.4f)) Block(Metal, a, R, q, q + R * .16f, R * .2f, R * .15f, R * .03f);
            if (d.raceway) foreach (float a in new[] { Tau * .375f, Tau * .625f }) Block(back, a, R, tl + R * .3f, zm - R * .5f, R * .13f, R * .12f, R * .25f, Plain);
            if (d.lugs) { float c = d.MountZ, o = Math.Max(R * 1.6f, length * .085f); if (c - o < R * .4f) c = o + R * .4f; foreach (float q in new[] { c - o, c + o }) { float rr = q < zm ? R : F; Block(Metal, 0, rr, q - R * .28f, q + R * .28f, R * .2f, R * .06f, R * .06f); Block(Metal, 0, rr + R * .05f, q - R * .16f, q + R * .16f, R * .07f, R * .1f, 0, null, 1.9f); } }
            foreach (var f in d.fins) { float zr = f.at * zg; Fin(f, zr + f.root * .5f > zm && d.Stepped ? F : zr + f.root * .5f < tl && d.tail != TailStyle.Rocket ? R * .86f : R, zr, d.twoTone && zr < zm ? Second : Body); }
            if (d.engine == EngineKind.Liquid) for (int i = 0; i < 2; i++) { float half = Math.Min(R * 2.73f, (zm - tl) * .4f) / 2 / (zm - tl) + .05f, at = .34f + .36f * i; if (Math.Abs(at - d.stencilAt) < half) at = d.stencilAt + (i == 0 ? -half : half); if (at < .06f || at > .9f) continue; float z = tl + (zm - tl) * at; Ring(Metal, z, R * .09f, R, R * .035f); Ring(Metal, z + R * .16f, R * .09f, R, R * .035f); } // tank bands
            if (d.ducts == DuctStyle.Scoop) Duct(Tau / 2, R, tl * .8f, zm * .8f, R * .55f, R * .62f, true);
            if (d.ducts == DuctStyle.Twin) foreach (float a in new[] { Tau * .36f, Tau * .64f }) Duct(a, R, tl * .9f, zm * .97f, R * .42f, R * .72f, false);
            if (d.ducts == DuctStyle.Quad) for (int i = 0; i < 4; i++) Duct(Tau * (i + .5f) / 4, R, tl * .9f, zm * .97f, R * .3f, R * .5f, false);
            Shape(d);
        }
        /// <summary>The spinning propeller, on its own: the hub sits at z = 0 and points backwards.</summary>
        public static MeshMaker Propeller(MissileDesign d)
        {
            var m = new MeshMaker { seg = 20 }; float r = d.diameter / 2 * (d.tail == TailStyle.Rocket ? .985f : .7f), h = r * .5f, span = Math.Max(d.diameter * .95f, r * 1.9f); m.tile = .16f; m.Strip(Metal, -r * .55f, h, 0, h, Plain); m.Lathe(Metal, -r * 1.35f, r * .8f, h, t => (float)Math.Sqrt(Math.Max(0, 1 - (1 - t) * (1 - t))), 6, .001f, .998f); m.Disc(Metal, 0, h, true);
            for (int i = 0; i < 4; i++)
            {
                V3 up = Polar(1, Tau * i / 4, 0), sd = new V3(up.y, -up.x, 0), c = new V3(0, 0, -r * .28f); float w = r * .3f, twist = r * .16f; Func<float, float, V3> C = (a, k) => { float u = h * .7f + (span - h) * a, q = w * (1 - .35f * a), t = twist * (1 - .6f * a); return c + up * u + sd * (q * k) + new V3(0, 0, t * k); };
                foreach (float f in new[] { -1f, 1f }) { V3 off = new V3(0, 0, f * r * .025f), I = c + up * (span / 2); m.Flat(Dark, C(0, -1) + off, C(0, 1) + off, C(.85f, 1) + off, C(.85f, -1) + off, I - off * 4, Smooth); m.Flat(Accent, C(.85f, -1) + off, C(.85f, 1) + off, C(1, 1) + off, C(1, -1) + off, I - off * 4, Smooth); }
            }
            return m;
        }
        void Exhaust(float r, EngineKind e)
        {
            if (e == EngineKind.None || e == EngineKind.Prop) { Disc(Dark, 0, r, false); Ring(Metal, 0, r * .08f, r, r * .02f); if (e == EngineKind.Prop) Strip(Metal, -r * .1f, r * .4f, 0, r * .55f, Plain); tailExtra = 0; return; }
            if (e == EngineKind.Liquid)
            {   // a base plate with one long bell and four small steering engines
                Disc(Dark, 0, r, false); float n = r * .62f, a = r * .3f, l = r * 1.05f; tailExtra = l; float pz = 0, pr = a; for (int i = 1; i <= 6; i++) { float t = i / 6f, R = a + (n - a) * (float)Math.Sqrt(t), z = -l * t; Strip(Metal, z, R, pz, pr, i % 2 == 0 ? Heat : Ribs); Strip(Dark, z, R * .94f, pz, pr * .9f, Heat, false, null, null, true); pz = z; pr = R; } Strip(Metal, -l, n * .94f, -l + 1e-4f, n, Plain, false, new V3(0, -1, 0), new V3(0, -1, 0)); Disc(Dark, -r * .03f, a * .9f, false);
                for (int i = 0; i < 4; i++) { V3 up = Polar(1, Tau * (i + .5f) / 4, 0), sd = new V3(up.y, -up.x, 0); float w = r * .1f, h = r * .34f; for (int k = 0; k < 6; k++) { float q = Tau * k / 6, q2 = Tau * (k + 1) / 6; V3 A = up * (float)Math.Cos(q) + sd * (float)Math.Sin(q), B = up * (float)Math.Cos(q2) + sd * (float)Math.Sin(q2), c = up * (r * .8f); Flat(Metal, c + A * (w * .55f), c + B * (w * .55f), c + B * w + new V3(0, 0, -h), c + A * w + new V3(0, 0, -h), c + new V3(0, 0, -h / 2), Heat); } }
                return;
            }
            Exhaust(r, e == EngineKind.Jet);
        }
        void Exhaust(float r, bool jet)
        {
            float t = r * (jet ? .9f : .82f), l = r * (jet ? .35f : .7f); tailExtra = l; Strip(Dark, 0, t, 1e-4f, r, Plain, false, new V3(0, -1, 0), new V3(0, -1, 0));
            float th = jet ? t * .92f : r * .5f; Strip(Metal, -l, t, 0, jet ? t : r * .62f, Heat); Strip(Metal, -l, t, -l + 1e-4f, t * .92f, Plain, false, new V3(0, -1, 0), new V3(0, -1, 0));
            Strip(Dark, -l, t * .92f, r * .1f, th * .9f, Heat, false, null, null, true); Disc(Dark, r * .1f, th * .9f, false);
            if (!jet) for (int i = 0; i < 4; i++) { float a = Tau * (i + .5f) / 4; V3 up = Polar(1, a, 0), sd = new V3(up.y, -up.x, 0) * (r * .025f); V3 p0 = up * (t * .98f) + new V3(0, 0, -l * 1.12f), p1 = up * (t * .5f) + new V3(0, 0, -l * 1.02f), p2 = up * (t * .5f) + new V3(0, 0, -l * .55f), p3 = up * (t * .98f) + new V3(0, 0, -l * .7f), M = (p0 + p2) * .5f; Flat(Metal, p0 + sd, p1 + sd, p2 + sd, p3 + sd, M, Heat); Flat(Metal, p0 - sd, p1 - sd, p2 - sd, p3 - sd, M, Heat); Flat(Metal, p0 - sd, p0 + sd, p1 + sd, p1 - sd, M, Heat); Flat(Metal, p0 - sd, p0 + sd, p3 + sd, p3 - sd, M, Heat); } // jet vanes
            if (jet) { Strip(Metal, -l * 1.7f, r * .08f, r * .1f, r * .45f, Heat); }
        }
        void NoseCone(MissileDesign d, float z, float L, float r)
        {
            switch (d.noseStyle)
            {
                case NoseStyle.Ogive: { float g = (L * L + r * r) / (2 * r * r); Func<float, float> f = t => (float)Math.Sqrt(Math.Max(0, g * g - (L * t / r) * (L * t / r))) - (g - 1); Lathe(Nose, z, L, r, t => t > .97f ? f(.97f) * (float)Math.Sqrt(Math.Max(0, 1 - (t - .97f) * (t - .97f) / .0009f)) : f(t), 16); Ring(Metal, z - r * .05f, r * .1f, r, r * .025f); break; }
                case NoseStyle.Cone: { float c = L * .42f; Section(Body, z, r, z + c, r * .66f); Ring(Metal, z + c - r * .04f, r * .1f, r * .66f, r * .025f); Lathe(Nose, z + c, L - c, r * .66f, t => t > .94f ? .06f * (float)Math.Sqrt(Math.Max(0, 1 - (t - .94f) * (t - .94f) / .0036f)) + .001f : 1 - t, 12); break; }
                case NoseStyle.GlassDome: { float c = Math.Max(0, L - r * .8f), q = r * .74f; if (c > .01f) Lathe(Nose, z, c, 1, t => r + (q - r) * t * t, 6, 0, .999f); Ring(Metal, z + c - r * .06f, r * .16f, q, r * .05f); float h = L - c; Lathe(Glass, z + c, h, q * .97f, t => (float)Math.Sqrt(Math.Max(0, 1 - t * t)), 10); break; }
                case NoseStyle.Chisel: { Lathe(Nose, z, L, r, t => (float)Math.Pow(Math.Max(0, 1 - Math.Pow(t, 2.3)), .62), 18); Ring(Metal, z - r * .04f, r * .08f, r, r * .02f); break; }
                case NoseStyle.Probe: { float c = L * .72f; Lathe(Nose, z, c, r, t => 1 - .86f * (float)Math.Pow(t, 1.35), 12, 0, .999f); Ring(Metal, z + c - r * .06f, r * .14f, r * .15f, r * .03f); Section(Metal, z + c, r * .1f, z + L - r * .3f, r * .07f, false, false); Lathe(Metal, z + L - r * .3f, r * .3f, r * .07f, t => 1 - t, 3); Ring(Metal, z - r * .05f, r * .1f, r, r * .025f); break; }
            }
        }
    }
}
