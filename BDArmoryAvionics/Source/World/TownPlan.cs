using System;
using System.Collections.Generic;
using UnityEngine;

namespace BDArmory.Avionics.World
{
    /// <summary>
    /// The plan of one town, worked out from its seed alone: the same seed gives the same streets and houses every time, so nothing but the seed has to be saved.
    /// Pure arithmetic, safe on another thread. Metres: x east, z north of the middle.
    /// </summary>
    public class TownPlan
    {
        public const float BlockX = 74f, BlockZ = 52f, Street = 9f, StepX = BlockX + Street, StepZ = BlockZ + Street; public const int Chunk = 4;
        public struct House { public float x, z, w, d, h, turn; public byte wall, roof, kind; public int chunk; }
        public struct Tree { public float x, z, s; public int chunk; }
        public readonly List<House> houses = new(); public readonly List<Tree> trees = new(); public readonly List<(int i, int j, byte use)> blocks = new(); public readonly HashSet<int> used = new();
        public int half, chunks; public float turn, radius; public readonly int seed;
        public static readonly float[] Sizes = { 260f, 430f, 700f, 1050f };

        public static int Key(int i, int j) => (i + 512) * 1024 + j + 512;
        int ChunkOf(int i, int j) => (int)Math.Floor((i + half) / (double)Chunk) * chunks + (int)Math.Floor((j + half) / (double)Chunk);
        public Vector2 Turned(float x, float z) { float c = Mathf.Cos(turn), s = Mathf.Sin(turn); return new Vector2(x * c - z * s, x * s + z * c); }

        /// <summary>ground(x, z) is the height over the sea, already sampled.</summary>
        public TownPlan(int seed, int size, Func<float, float, float> ground)
        {
            this.seed = seed; var r = new System.Random(seed); float F() => (float)r.NextDouble(); float R(float a, float b) => a + (b - a) * F(); radius = Sizes[Mathf.Clamp(size, 0, 3)] * R(.9f, 1.1f); turn = R(-.7f, .7f);
            half = Mathf.CeilToInt(radius * 1.15f / StepZ) + 1; chunks = Mathf.CeilToInt((half * 2 + 1) / (float)Chunk); float lobe = R(0, 6.28f), works = R(0, 6.28f), px = R(0, 99), pz = R(0, 99);
            for (int i = -half; i <= half; i++) for (int j = -half; j <= half; j++)
                {
                    float cx = i * StepX, cz = j * StepZ, away = Mathf.Sqrt(cx * cx + cz * cz), ang = Mathf.Atan2(cz, cx), edge = radius * (.82f + .16f * Mathf.Sin(ang * 2 + lobe) + .10f * Mathf.Sin(ang * 5 + lobe * 3)); int s0 = r.Next(); if (away > edge) continue;
                    float lo = 9e9f, hi = -9e9f; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { var q = Turned(cx + a * BlockX * .5f, cz + b * BlockZ * .5f); float g = ground(q.x, q.y); lo = Mathf.Min(lo, g); hi = Mathf.Max(hi, g); }
                    if (lo < 1.5f || hi - lo > 15f) continue; float mid = 1 - away / edge; bool plant = size > 0 && mid < .55f && Mathf.Abs(Mathf.DeltaAngle(ang * Mathf.Rad2Deg, works * Mathf.Rad2Deg)) < 28; bool park = !plant && Noise(cx * .004f + px, cz * .004f + pz) > .72f || i == 0 && j == 0 && size > 0;
                    byte use = (byte)(park ? 1 : plant ? 2 : mid > .38f && size > 0 ? 0 : 3); blocks.Add((i, j, use)); used.Add(Key(i, j)); Fill(new System.Random(s0), i, j, cx, cz, use, mid, size);
                }
        }
        static float Noise(float x, float y) { float h = Mathf.Sin(Mathf.Floor(x) * 127.1f + Mathf.Floor(y) * 311.7f) * 43758.5f; float a = h - Mathf.Floor(h), u = x - Mathf.Floor(x), v = y - Mathf.Floor(y); return a * .7f + .3f * (Mathf.Sin(u * 3.14f) * Mathf.Sin(v * 3.14f)); }

        void Fill(System.Random r, int i, int j, float cx, float cz, byte use, float mid, int size)
        {
            float F() => (float)r.NextDouble(); float R(float a, float b) => a + (b - a) * F(); int c = ChunkOf(i, j); float X = BlockX * .5f - 3f, Z = BlockZ * .5f - 3f;
            void Put(float x, float z, float w, float d, float h, int wall, int roof, int kind) => houses.Add(new House { x = cx + x, z = cz + z, w = w, d = d, h = h, wall = (byte)wall, roof = (byte)roof, kind = (byte)kind, chunk = c });
            void Green(float x, float z, float s) => trees.Add(new Tree { x = cx + x, z = cz + z, s = s, chunk = c });
            if (use == 1) { int n = 14 + r.Next(14); for (int k = 0; k < n; k++) Green(R(-X, X), R(-Z, Z), R(2.2f, 4.6f)); if (F() < .4f) Put(0, 0, 9, 9, 4, 3, 1, 1); return; }
            if (use == 2)
            {   // sheds, tanks and chimneys
                if (F() < .3f) { for (int a = 0; a < 3; a++) for (int b = 0; b < 2; b++) if (F() < .85f) Put(-X + 11 + a * 22, -Z * .5f + b * Z, 15, 15, R(7, 11), 4, 2, 3); }
                else { float w = R(40, 62); Put(-X + w / 2, 0, w, R(26, 40), R(7, 12), 4, 2, 0); if (F() < .5f) Put(X - 5, R(-Z + 5, Z - 5), 3.4f, 3.4f, R(24, 38), 2, 0, 3); }
                return;
            }
            float tall = size == 3 ? 1f : size == 2 ? .55f : .2f, core = Mathf.Clamp01((mid - .45f) * 2.2f) * tall;
            if (core > .25f && F() < .35f + core * .5f)
            {   // the middle of the city: one or two towers on a base
                int n = F() < .5f ? 1 : 2; for (int k = 0; k < n; k++) { float w = R(20, 30), d = R(20, 34), x = n == 1 ? R(-8, 8) : k == 0 ? -17 : 17, h = R(26, 60) + core * core * R(0, 120); int s = r.Next(3); Put(x, 0, Mathf.Min(w + 8, 34), Mathf.Min(d + 10, Z * 2), 7.8f, 5, 0, 0); Put(x, 0, w, d, h, s == 0 ? 1 : 0, 0, 4); }
                return;
            }
            if (mid > .38f && size > 0)
            {   // closed rows along the four sides, a yard with trees inside
                float x = -X; while (x < X - 8) { float w = Mathf.Min(R(11, 19), X - x); if (X - x - w < 8) w = X - x; int fl = 2 + r.Next(3) + (int)(core * 5); foreach (int s in new[] { -1, 1 }) Put(x + w / 2, s * (Z - 5.5f), w - .02f, 11, fl * 2.6f + (s > 0 ? r.Next(2) * 2.6f : 0), F() < .25f ? 5 : 2 + r.Next(2), F() < .55f ? 1 : 0, F() < .55f ? 1 : 0); x += w; }
                foreach (int s in new[] { -1, 1 }) if (F() < .7f) Put(s * (X - 5.5f), 0, 11, Z * 2 - 26, (2 + r.Next(3)) * 2.6f, 2 + r.Next(2), 0, 0); for (int k = 0; k < 3; k++) Green(R(-18, 18), R(-6, 6), R(2, 3.6f)); return;
            }
            // houses with gardens, thinning out toward the edge
            foreach (int s in new[] { -1, 1 }) for (float x = -X + 7; x < X - 5; x += 15.5f) { if (F() < .12f + (1 - mid) * .28f) { Green(x, s * Z * .55f, R(2.4f, 4.4f)); continue; } Put(x + R(-1.5f, 1.5f), s * (Z - 8 - R(0, 3)), R(8, 11), R(7, 9), (1 + r.Next(2)) * 2.6f + .4f, 3 - (F() < .3f ? 1 : 0), 1, 1); if (F() < .6f) Green(x + R(-5, 5), s * R(3, 9), R(1.8f, 3.6f)); }
        }

        // ---------------- names ----------------
        static readonly string[] A = { "Kar", "Bel", "Tor", "Vel", "Os", "Ham", "Dun", "Mar", "Ker", "Lin", "Ash", "Bra", "Hol", "Nor", "Sel", "Wen", "Gal", "Ist", "Cal", "Rav", "Fen", "Ulm", "Pell", "Stav", "Jeb", "Val", "Bob", "Mor" }, M = { "", "", "", "a", "en", "o", "ing", "er", "i" }, Z2 = { "ford", "ton", "burg", "vik", "mouth", "stead", "grad", "haven", "field", "holm", "by", "minster", "dale", "port", "wick", "mark" };
        public static string Name(int seed, bool coast) { var r = new System.Random(seed * 31 + 7); for (int k = 0; ; k++) { string e = Z2[r.Next(Z2.Length)]; bool sea = e is "mouth" or "haven" or "port" or "vik"; string a = A[r.Next(A.Length)], m = M[r.Next(M.Length)]; if (sea && !coast && k < 20) continue; return a + m + e; } }
    }
}
