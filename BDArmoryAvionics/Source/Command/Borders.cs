using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// The countries of the planet. Every airfield claims the land around it; a claim runs easily over plains, slower over mountains and hardly over water, and where two claims
    /// meet there is a border. Bases of a faction belong to that faction, far away airfields become neutral countries. When a base changes hands the border moves with it.
    /// </summary>
    public static class Borders
    {
        public class Country { public string name; public Color c; public bool neutral; public double lat, lon; public int cells; public string capital; }
        const int W = 720, H = 360; const float Waters = 24000f, Reach = 900000f;
        public static readonly List<Country> Countries = new(); static byte[] owner; public static Texture2D Picture; public static bool Shown = true; static string made = ""; static Task<byte[]> work; static string working; static float look; static List<Country> next; static CelestialBody home;
        static readonly string[] Names = { "Harrowmere", "Tolmen", "Karsk", "Ismere", "Norrdal", "Calder Coast", "Dunmar", "Vesperland", "Sorrel Islands", "Pellan" };
        static readonly Color[] Tints = { new(.95f, .80f, .35f), new(.62f, .82f, .45f), new(.80f, .58f, .88f), new(.45f, .82f, .80f), new(.95f, .62f, .40f), new(.75f, .75f, .80f), new(.90f, .55f, .68f), new(.55f, .66f, .90f), new(.78f, .86f, .60f), new(.70f, .60f, .45f) };

        /// <summary>The country at a place, null over open sea and land nobody holds.</summary>
        public static Country At(double lat, double lon) { if (owner == null) return null; int x = (int)Math.Floor((lon + 540) % 360 / 360 * W) % W, y = Mathf.Clamp((int)((lat + 90) / 180 * H), 0, H - 1); int o = owner[y * W + x]; return o == 0 || o > Countries.Count ? null : Countries[o - 1]; }
        public static void Clear() { made = ""; owner = null; Countries.Clear(); }

        /// <summary>Called now and then: works out the map again when an airfield is new or has a new owner. The land heights come from the picture of the planet.</summary>
        public static void Tick(CelestialBody body, Texture2D chart)
        {
            if (work != null) { if (!work.IsCompleted) return; var w = work; work = null; if (w.IsFaulted) { Debug.LogWarning("[ELE Borders] " + w.Exception?.GetBaseException()); made = working; return; } owner = w.Result; Countries.Clear(); Countries.AddRange(next); made = working; Paint(); return; }
            if (body == null || chart == null || FactionsScenario.Instance == null || Time.realtimeSinceStartup < look) return; look = Time.realtimeSinceStartup + 8f; home = body;
            var ports = Airports.All(body).Select(p => (p.name, p.lat, p.lon, side: Side(p.name, p.lat, p.lon))).ToList(); foreach (var b in FactionsScenario.Instance.bases) if (!ports.Any(p => p.name == b.site)) ports.Add((b.site, b.lat, b.lon, b.faction)); if (ports.Count == 0) return;
            ports = ports.OrderBy(p => p.name, StringComparer.Ordinal).ToList(); string key = string.Join("|", ports.Select(p => p.name + ">" + p.side)); if (key == made) return; working = key;
            // factions first, then a neutral country round every group of airfields too far from anyone's capital
            var list = new List<Country>(); var seeds = new List<(double lat, double lon, byte who)>(); double R = body.Radius; double Km(double a, double o, double b, double p) => Far(a, o, b, p) * R / 1000;
            foreach (var f in FactionsScenario.Instance.factions) { var mine = ports.Where(p => p.side == f.name).ToList(); if (mine.Count == 0) continue; list.Add(new Country { name = f.name, c = f.colour, lat = mine[0].lat, lon = mine[0].lon, capital = mine.Any(p => p.name == "KSC" || p.name == "Runway") ? "KSC" : mine[0].name }); foreach (var p in mine) seeds.Add((p.lat, p.lon, (byte)list.Count)); }
            int held = list.Count; var free = ports.Where(p => p.side == "").ToList(); foreach (var p in free) { int near = -1; double best = 330; for (int i = held; i < list.Count; i++) { double d = Km(p.lat, p.lon, list[i].lat, list[i].lon); if (d < best) { best = d; near = i; } } if (near < 0) { if (list.Count - held >= Names.Length) continue; int n = list.Count - held; list.Add(new Country { name = Names[n], c = Tints[n], neutral = true, lat = p.lat, lon = p.lon, capital = p.name }); near = list.Count - 1; } seeds.Add((p.lat, p.lon, (byte)(near + 1))); }
            var px = chart.GetPixels32(); int cw = chart.width, ch = chart.height; next = list; work = Task.Run(() => Spread(px, cw, ch, seeds, R));
        }
        static string Side(string port, double lat, double lon) { var s = FactionsScenario.Instance; var b = FactionsScenario.BaseAt(port); if (b == null) foreach (var q in s.bases) if (Far(lat, lon, q.lat, q.lon) < .01) { b = q; break; } return b != null && b.faction != null ? b.faction : ""; }
        static double Far(double a, double o, double b, double p) { double r = Math.PI / 180, x = Math.Sin((b - a) * r / 2), y = Math.Sin((p - o) * r / 2); return 2 * Math.Asin(Math.Min(1, Math.Sqrt(x * x + Math.Cos(a * r) * Math.Cos(b * r) * y * y))); }

        /// <summary>The cheapest way from any airfield to every square of the planet; whoever gets there first owns it.</summary>
        static byte[] Spread(Color32[] px, int cw, int ch, List<(double lat, double lon, byte who)> seeds, double R)
        {
            var sea = new bool[W * H]; var hard = new float[W * H]; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { var c = px[Math.Min(ch - 1, (int)((y + .5) / H * ch)) * cw + Math.Min(cw - 1, (int)((x + .5) / W * cw))]; int i = y * W + x; sea[i] = c.b > c.r + 14; hard[i] = 1 + Math.Max(0, c.r - 105) / 40f; }
            var cost = new float[W * H]; var wet = new float[W * H]; var who = new byte[W * H]; for (int i = 0; i < cost.Length; i++) cost[i] = float.MaxValue; const float Bucket = 2000f; var open = new List<int>[(int)(Reach / Bucket) + 2]; void Put(int i, float c) { int b = (int)(c / Bucket); (open[b] ??= new List<int>()).Add(i); }
            foreach (var s in seeds) { int x = (int)Math.Floor((s.lon + 540) % 360 / 360 * W) % W, y = Math.Min(H - 1, Math.Max(0, (int)((s.lat + 90) / 180 * H))), i = y * W + x; if (cost[i] == 0) continue; cost[i] = 0; who[i] = s.who; Put(i, 0); }
            double cell = Math.PI * R / H; for (int b = 0; b < open.Length; b++) for (int k = 0; open[b] != null && k < open[b].Count; k++)
                {
                    int i = open[b][k]; float c0 = cost[i]; if ((int)(c0 / Bucket) != b) continue; int x = i % W, y = i / W; double wide = cell * Math.Max(.02, Math.Cos(((y + .5) / H * 180 - 90) * Math.PI / 180));
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { if (dx == 0 && dy == 0) continue; int ny = y + dy; if (ny < 0 || ny >= H) continue; int j = ny * W + (x + dx + W) % W; float d = (float)Math.Sqrt(dx * wide * dx * wide + dy * cell * dy * cell), c = c0 + d * (sea[j] ? 2.5f : (hard[i] + hard[j]) * .5f), w = sea[j] ? wet[i] + d : 0; if (c >= Reach || c >= cost[j] - 1f || w > 130000f) continue; cost[j] = c; wet[j] = w; who[j] = who[i]; Put(j, c); }
                }
            // the sea is only owned close to one's own coast
            for (int i = 0; i < who.Length; i++) if (sea[i] && wet[i] > Waters) who[i] = 0; return who;
        }

        static void Paint()
        {
            const int S = 2; int w = W * S, h = H * S; if (Picture == null) Picture = new Texture2D(w, h, TextureFormat.ARGB32, false) { wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp }; var px = new Color32[w * h]; foreach (var c in Countries) c.cells = 0; var sx = new Vector3[Countries.Count];
            int O(int x, int y) => owner[Mathf.Clamp(y / S, 0, H - 1) * W + (x / S + W) % W];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    int o = O(x, y); int r = O((x + 1) % w, y), u = O(x, y + 1); bool edge = o != r || o != u; int any = o != 0 ? o : r != 0 ? r : u; if (any == 0 || any > Countries.Count) { px[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                    var c = Countries[any - 1].c; bool land = edge && o != 0 && (r != 0 && r != o || u != 0 && u != o); px[y * w + x] = land ? new Color(.05f, .05f, .06f, .95f) : edge ? new Color(c.r, c.g, c.b, .85f) : new Color(c.r, c.g, c.b, .26f);
                    if (o != 0 && x % S == 0 && y % S == 0) { double la = ((y + 1.0) / h * 180 - 90) * Math.PI / 180, lo = ((x + 1.0) / w * 360 - 180) * Math.PI / 180; float k = (float)Math.Cos(la); sx[o - 1] += new Vector3((float)(Math.Cos(la) * Math.Cos(lo)), (float)(Math.Cos(la) * Math.Sin(lo)), (float)Math.Sin(la)) * k; Countries[o - 1].cells++; }
                }
            for (int i = 0; i < Countries.Count; i++) if (sx[i].magnitude > 1) { var n = sx[i].normalized; double la = Math.Asin(n.z) * 180 / Math.PI, lo = Math.Atan2(n.y, n.x) * 180 / Math.PI; if (At(la, lo) == Countries[i]) { Countries[i].lat = la; Countries[i].lon = lo; } }
            Picture.SetPixels32(px); Picture.Apply(); Debug.Log($"[ELE Borders] {Countries.Count} countries: " + string.Join(", ", Countries.Select(c => $"{c.name} ({c.capital}, {c.cells} squares{(c.neutral ? ", neutral" : "")})"))); Globe.Fresh = true;
        }

        /// <summary>The same picture laid over the planet on KSP's own map.</summary>
        public static class Globe
        {
            public static bool Fresh; static GameObject skin; static Material mat;
            public static void Show(bool on)
            {
                on &= Shown && Picture != null && home != null && home.scaledBody != null; if (!on) { if (skin != null && skin.activeSelf) skin.SetActive(false); return; } if (skin == null) Make(); if (!skin.activeSelf) skin.SetActive(true); if (Fresh) { Fresh = false; mat.mainTexture = Picture; }
            }
            static void Make()
            {
                const int A = 96, B = 48; var root = home.scaledBody.transform; var v = new Vector3[(A + 1) * (B + 1)]; var uv = new Vector2[v.Length]; var t = new int[A * B * 6]; for (int j = 0, k = 0; j <= B; j++) for (int i = 0; i <= A; i++, k++) { double la = j * 180.0 / B - 90, lo = i * 360.0 / A - 180; v[k] = root.InverseTransformPoint(ScaledSpace.LocalToScaledSpace(home.GetWorldSurfacePosition(la, lo, 9000))); uv[k] = new Vector2((float)i / A, (float)j / B); }
                for (int j = 0, k = 0; j < B; j++) for (int i = 0; i < A; i++) { int a = j * (A + 1) + i, b = a + 1, c = a + A + 1, d = c + 1; t[k++] = a; t[k++] = c; t[k++] = b; t[k++] = b; t[k++] = c; t[k++] = d; }
                var m = new Mesh { name = "ELE Borders", vertices = v, uv = uv, triangles = t }; m.RecalculateNormals(); if (Vector3.Dot(m.normals[v.Length / 2], v[v.Length / 2]) < 0) { Array.Reverse(t); m.triangles = t; m.RecalculateNormals(); } m.RecalculateBounds();
                skin = new GameObject("ELE Borders") { layer = home.scaledBody.layer }; skin.transform.SetParent(root, false); skin.AddComponent<MeshFilter>().sharedMesh = m; mat = new Material(Shader.Find("KSP/Alpha/Unlit Transparent") ?? Shader.Find("Unlit/Transparent")) { mainTexture = Picture, color = Color.white, renderQueue = 3001 }; var r = skin.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            }
        }

        static Country over; static Guid whose;
        /// <summary>A short note when the player's craft crosses a border.</summary>
        public static void Crossing()
        {
            var v = FlightGlobals.ActiveVessel; if (v == null || v.mainBody != home || owner == null || v.altitude > 40000) return; var c = At(v.latitude, v.longitude); if (v.id != whose) { whose = v.id; over = c; return; } if (c == over) return; bool airborne = !v.LandedOrSplashed; var was = over; over = c; if (!airborne && v.srfSpeed < 3) return;
            ScreenMessages.PostScreenMessage(c != null ? $"Entering {c.name}{(c.neutral ? " (neutral)" : "")}" : $"Leaving {was.name}", 4f, ScreenMessageStyle.UPPER_CENTER);
        }
    }
}
