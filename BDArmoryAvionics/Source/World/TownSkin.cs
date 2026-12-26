using System;
using UnityEngine;

namespace BDArmory.Avionics.World
{
    /// <summary>One picture sheet for every town: 8 x 8 fields of walls, roofs, streets and leaves, painted by arithmetic at the first town. One material, so a whole town costs few draw calls.</summary>
    public static class TownSkin
    {
        public const int N = 2048, C = 256; public const float Tile = 20.8f; public static Material Mat; static Texture2D day, night; static float lit = -1;
        public static Rect Cell(int row, int col) { const float e = 3f / N; return new Rect(col / 8f + e, row / 8f + e, 1 / 8f - 2 * e, 1 / 8f - 2 * e); }
        static float H(int a, int b, int c = 0) { uint h = (uint)(a * 374761393 + b * 668265263 + c * 1274126177); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }
        static readonly Color[,] Tint = {
            { new(.32f,.42f,.48f), new(.26f,.34f,.42f), new(.36f,.44f,.44f), new(.24f,.28f,.34f), new(.42f,.46f,.48f), new(.30f,.38f,.36f), new(.34f,.36f,.44f), new(.22f,.30f,.36f) },
            { new(.62f,.61f,.58f), new(.55f,.55f,.54f), new(.68f,.65f,.60f), new(.50f,.52f,.54f), new(.72f,.70f,.66f), new(.58f,.54f,.50f), new(.64f,.64f,.66f), new(.52f,.50f,.46f) },
            { new(.52f,.30f,.24f), new(.46f,.28f,.23f), new(.58f,.38f,.28f), new(.42f,.27f,.24f), new(.60f,.44f,.34f), new(.50f,.34f,.27f), new(.48f,.36f,.30f), new(.55f,.33f,.25f) },
            { new(.80f,.77f,.69f), new(.78f,.70f,.56f), new(.72f,.75f,.74f), new(.80f,.72f,.64f), new(.70f,.72f,.64f), new(.84f,.82f,.78f), new(.76f,.66f,.60f), new(.68f,.70f,.76f) },
            { new(.56f,.60f,.62f), new(.48f,.54f,.58f), new(.62f,.60f,.56f), new(.44f,.50f,.46f), new(.60f,.48f,.40f), new(.66f,.67f,.67f), new(.50f,.52f,.56f), new(.54f,.56f,.50f) },
            { new(.50f,.48f,.45f), new(.44f,.40f,.38f), new(.56f,.52f,.46f), new(.40f,.42f,.44f), new(.58f,.54f,.52f), new(.46f,.44f,.40f), new(.52f,.46f,.40f), new(.42f,.44f,.48f) } };

        static void Paint(Color32[] d, Color32[] g)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    int row = y / C, col = x / C, u = x % C, v = y % C; float n = H(x, y) * .05f - .025f, soft = H(x / 24, y / 24, 5) * .05f - .025f; Color c = Color.grey, e = Color.black;
                    if (row < 6)
                    {
                        c = Tint[row, col]; int wx = u / 32, wy = v / 32, a = u % 32, b = v % 32; float pick = H(wx + col * 8, wy + row * 8, 3); bool glow = pick < .34f; var warm = pick < .24f ? new Color(1, .78f, .46f) : new Color(.80f, .90f, 1);
                        if (row == 0) { bool frame = a < 2 || b < 5; c = frame ? c * .62f : Color.Lerp(c, new Color(.55f, .68f, .78f), .25f + .35f * H(wx, wy, col)); if (!frame && glow) e = warm * .62f; }
                        else if (row == 4) { c *= (u % 8 < 2 ? .84f : 1f) * (v % 128 < 3 ? .8f : 1f); if (v > 210 && v < 232 && a > 3 && a < 29) { c = new Color(.42f, .50f, .54f); if (pick < .5f) e = warm * .5f; } }
                        else if (row == 5) { bool low = v < 32; if (low) { bool glass = b > 3 && b < 24 && a > 2; c = glass ? new Color(.20f, .25f, .28f) : b >= 24 ? new Color(.30f + .4f * H(wx, col), .28f, .22f + .3f * H(wx, col, 9)) : c * .7f; if (glass && pick < .8f) e = warm * .8f; } else Window(ref c, ref e, a, b, glow, warm); }
                        else { if (row == 2) { int off = (v / 4 % 2) * 4; c *= v % 4 == 0 || (u + off) % 8 == 0 ? .90f : 1f; } if (b < 2 && row == 1) c *= .8f; Window(ref c, ref e, a, b, glow, warm); }
                        c *= Mathf.Lerp(.84f, 1f, Mathf.Clamp01(v / 40f + (row == 0 ? 1 : 0)));
                    }
                    else if (row == 6)
                    {
                        if (col < 2) { c = Color.white * (col == 0 ? .42f : .34f); n *= 2.4f; if (u % 128 < 2 || v % 128 < 2) c *= .85f; }
                        else if (col < 5) { c = col == 2 ? new Color(.50f, .25f, .17f) : col == 3 ? new Color(.38f, .25f, .19f) : new Color(.28f, .29f, .32f); c *= (v % 10 < 2 ? .72f : 1f) * (.9f + .16f * H(u / 7, v / 10)); }
                        else { c = col == 5 ? new Color(.52f, .55f, .56f) : col == 6 ? new Color(.36f, .44f, .42f) : new Color(.36f, .31f, .25f); if (col < 7) c *= u % 16 < 2 ? .82f : 1f; }
                    }
                    else
                    {
                        if (col == 0 || col == 4) { c = Color.white * .20f; soft *= .7f; if (col == 0) { if (Mathf.Abs(u - 128) < 4 && v % 64 < 34) c = Color.white * .72f; if (u < 7 || u > 248) c = Color.white * .46f; } }
                        else if (col == 1) { c = new Color(.44f, .43f, .41f); if (u % 32 < 1 || v % 32 < 1) c *= .82f; }
                        else if (col == 2) { c = new Color(.22f, .30f, .13f); n *= 2.6f; soft *= 1.8f; }
                        else if (col == 3) { c = new Color(.15f, .24f, .09f) * (.75f + .6f * H(u / 9, v / 9)); n *= 2.6f; }
                        else if (col == 5) { c = new Color(.95f, .90f, .75f); e = new Color(1, .84f, .55f); }
                        else if (col == 6) { c = Color.white * (.20f + .26f * H(u / 11, v / 7)); n *= 3; }
                        else c = Color.white * .36f;
                    }
                    int i = y * N + x; c.r += n + soft; c.g += n + soft; c.b += n + soft; c.a = 1; d[i] = c; if ((x & 1) == 0 && (y & 1) == 0) { e.a = 1; g[(y / 2) * (N / 2) + x / 2] = e; }
                }
        }
        static void Window(ref Color c, ref Color e, int a, int b, bool glow, Color warm) { if (a < 8 || a > 23 || b < 9 || b > 26) return; if (a == 8 || a == 23 || b == 9 || b == 26 || a == 15) { c = new Color(.74f, .73f, .70f); return; } c = new Color(.15f, .20f, .24f); if (glow) e = warm * .85f; }

        static System.Threading.Tasks.Task<(Color32[], Color32[])> work;
        /// <summary>True when the sheet is ready.</summary>
        public static bool Ready()
        {
            if (Mat != null) return true; work ??= System.Threading.Tasks.Task.Run(() => { var a = new Color32[N * N]; var b = new Color32[N * N / 4]; Paint(a, b); return (a, b); }); if (!work.IsCompleted) return false; if (work.IsFaulted) throw work.Exception;
            var (d, g) = work.Result; work = null; day = new Texture2D(N, N, TextureFormat.RGB24, true) { name = "ELE towns", anisoLevel = 6 }; day.SetPixels32(d); day.Apply(true); day.Compress(true); day.Apply(false, true);
            night = new Texture2D(N / 2, N / 2, TextureFormat.RGB24, true) { name = "ELE towns night" }; night.SetPixels32(g); night.Apply(true); night.Compress(true); night.Apply(false, true);
            Mat = new Material(Shader.Find("KSP/Emissive/Diffuse")) { name = "ELE towns", mainTexture = day, enableInstancing = false }; Mat.SetTexture("_Emissive", night); Night(0); UnityEngine.Object.DontDestroyOnLoad(day); UnityEngine.Object.DontDestroyOnLoad(night); return true;
        }
        /// <summary>0 = day, 1 = all lights on.</summary>
        public static void Night(float k) { if (Mat == null || Mathf.Abs(k - lit) < .01f) return; lit = k; Mat.SetColor("_EmissiveColor", new Color(k, k, k, 1)); }
    }
}
