using System;
using System.Collections.Generic;
using System.IO;

namespace ELEFleet.Core
{
    /// <summary>
    /// The sea of the planet on a half degree grid (about 5 km on Kerbin). Each square keeps the SHALLOWEST ground found in it, so an open square is open all over.
    /// Made once from the terrain in small bites, kept in a file, and only read afterwards; reading is safe from another thread.
    /// </summary>
    public class SeaGrid
    {
        public const int W = 720, H = 360; public const double Cell = .5; const int Magic = 0x454C4532; const double MaxLat = 78;
        public readonly short[] alt = new short[W * H]; public long mark;
        readonly Dictionary<int, bool[]> main = new Dictionary<int, bool[]>();

        public static int X(double lon) { int x = (int)Math.Floor((Nav.Lon(lon) + 180) / Cell); return x < 0 ? 0 : x >= W ? W - 1 : x; }
        public static int Y(double lat) { int y = (int)Math.Floor((90 - lat) / Cell); return y < 0 ? 0 : y >= H ? H - 1 : y; }
        public static Geo Mid(int i) => new Geo(90 - (i / W + .5) * Cell, (i % W + .5) * Cell - 180);
        public static int At(Geo g) => Y(g.lat) * W + X(g.lon);
        public double Alt(Geo g) => alt[At(g)];
        public bool Open(int i, int need) => alt[i] <= -need && Math.Abs(90 - (i / W + .5) * Cell) < MaxLat;
        public bool Open(Geo g, int need) => Open(At(g), need);
        static int Step(int i, int dx, int dy) { int y = i / W + dy; if (y < 0 || y >= H) return -1; int x = i % W + dx; return y * W + (x + W) % W; }

        // ---- making it ----

        /// <summary>Works through the planet a few milliseconds at a time.</summary>
        public class Maker
        {
            public readonly SeaGrid grid = new SeaGrid(); readonly Func<double, double, double> ground; int i; bool second; List<int> shore; public long samples;
            public Maker(Func<double, double, double> h) { ground = h; }
            public double Progress => second ? .8 + .2 * i / Math.Max(1, shore.Count) : .8 * i / (W * H); public bool Done { get; private set; }
            static short Clip(double h) => (short)Math.Max(-30000, Math.Min(30000, Math.Ceiling(h)));
            public bool Work(double ms)
            {
                var t = System.Diagnostics.Stopwatch.StartNew();
                while (!Done && t.Elapsed.TotalMilliseconds < ms) for (int k = 0; k < 16 && !Done; k++)
                {
                    if (!second)
                    {
                        var g = Mid(i); grid.alt[i] = Clip(ground(g.lat, g.lon)); samples++; if (++i < W * H) continue; second = true; i = 0; shore = new List<int>();
                        for (int c = 0; c < W * H; c++) { if (grid.alt[c] > -10) continue; bool near = grid.alt[c] > -150; for (int d = 0; d < 9 && !near; d++) { int n = Step(c, d % 3 - 1, d / 3 - 1); near = n >= 0 && grid.alt[n] > -150; } if (near) shore.Add(c); }
                    }
                    else if (i >= shore.Count) Done = true;
                    else { int c = shore[i++]; var g = Mid(c); double top = grid.alt[c]; for (int d = 0; d < 9; d++) if (d != 4) { top = Math.Max(top, ground(g.lat + (d / 3 - 1) * Cell * .4, g.lon + (d % 3 - 1) * Cell * .4)); samples++; } grid.alt[c] = Clip(top); }
                }
                return Done;
            }
        }

        /// <summary>A number that changes when the planet does; a stored grid with another number is made again.</summary>
        public static long Mark(Func<double, double, double> h) { long m = 17; for (int k = 0; k < 40; k++) m = m * 1000003 + (long)Math.Round(h(Math.Asin(2 * ((k * .618034) % 1) - 1) / Nav.D2R * .8, (k * 137.508) % 360 - 180) / 5); return m; }

        public void Save(string path) { Directory.CreateDirectory(Path.GetDirectoryName(path)); string tmp = path + ".tmp"; using (var w = new BinaryWriter(File.Create(tmp))) { w.Write(Magic); w.Write(W); w.Write(H); w.Write(mark); var b = new byte[alt.Length * 2]; Buffer.BlockCopy(alt, 0, b, 0, b.Length); w.Write(b); } if (File.Exists(path)) File.Delete(path); File.Move(tmp, path); }
        public static SeaGrid Load(string path, long mark)
        {
            try { if (!File.Exists(path)) return null; using (var r = new BinaryReader(File.OpenRead(path))) { if (r.ReadInt32() != Magic || r.ReadInt32() != W || r.ReadInt32() != H || r.ReadInt64() != mark) return null; var g = new SeaGrid { mark = mark }; var b = r.ReadBytes(W * H * 2); if (b.Length != W * H * 2) return null; Buffer.BlockCopy(b, 0, g.alt, 0, b.Length); return g; } }
            catch (IOException) { return null; }
        }

        // ---- using it ----
        [ThreadStatic] static float[] cost0; [ThreadStatic] static int[] from0; static void Lazy<T>(ref T v, Func<T> make) where T : class { if (v == null) v = make(); }
        static readonly double[] SinLat = Row(Math.Sin), CosLat = Row(Math.Cos), CosLon = Col(); static double[] Row(Func<double, double> f) { var o = new double[H]; for (int y = 0; y < H; y++) o[y] = f((90 - (y + .5) * Cell) * Nav.D2R); return o; } static double[] Col() { var o = new double[W]; for (int x = 0; x < W; x++) o[x] = Math.Cos(x * Cell * Nav.D2R); return o; }
        readonly Dictionary<int, bool[]> shores = new Dictionary<int, bool[]>();
        /// <summary>Open squares with land or shoals next to them.</summary>
        bool[] Shore(int need) { var ok = Main(need); lock (shores) { if (shores.TryGetValue(need, out var s)) return s; s = new bool[W * H]; for (int i = 0; i < s.Length; i++) if (ok[i]) for (int k = 1; k < 9; k += 2) { int q = Step(i, k % 3 - 1, k / 3 - 1); if (q < 0 || !ok[q]) { s[i] = true; break; } } return shores[need] = s; } }


        /// <summary>The squares of the largest connected sea of this depth; lakes and closed bays are left out.</summary>
        public bool[] Main(int need)
        {
            lock (main)
            {
                if (main.TryGetValue(need, out var got)) return got; var seen = new bool[W * H]; List<int> best = new List<int>();
                for (int i = 0; i < W * H; i++)
                {
                    if (seen[i] || !Open(i, need)) continue; var part = new List<int> { i }; seen[i] = true;
                    for (int k = 0; k < part.Count; k++) for (int d = 1; d < 9; d += 2) { int n = Step(part[k], d % 3 - 1, d / 3 - 1); if (n >= 0 && !seen[n] && Open(n, need)) { seen[n] = true; part.Add(n); } }
                    if (part.Count > best.Count) best = part;
                }
                got = new bool[W * H]; foreach (int i in best) got[i] = true; return main[need] = got;
            }
        }

        /// <summary>The nearest place in the open sea, the place itself if it is there already.</summary>
        public bool Nearest(Geo g, int need, double maxM, out Geo sea)
        {
            var ok = Main(need); int c = At(g); sea = g; if (ok[c]) return true; double best = maxM; bool any = false; int y0 = c / W, dy = (int)Math.Ceiling(maxM / (Nav.R * Nav.D2R * Cell)) + 1, dx = (int)Math.Min(W / 2, Math.Ceiling(dy / Math.Max(.05, Math.Cos(Math.Min(85, Math.Abs(g.lat) + dy * Cell) * Nav.D2R))));
            for (int j = -dy; j <= dy; j++) for (int i = -dx; i <= dx; i++) { int n = Step(c, i, j); if (n < 0 || !ok[n]) continue; double d = Nav.Dist(g, Mid(n)); if (d < best) { best = d; sea = Mid(n); any = true; } }
            return any;
        }

        /// <summary>True if the great circle between two places stays in open squares.</summary>
        public bool Clear(Geo a, Geo b, int need)
        {
            double d = Nav.Dist(a, b), h = Nav.Bearing(a, b), step = Nav.R * Nav.D2R * Cell * .2, room = step * 1.5; if (!Open(b, need)) return false;
            for (double s = 0; s < d; s += step) { var p = Nav.Go(a, h, s); if (!Open(p, need)) return false; if (s < room || s > d - room) continue; if (!Open(Nav.Go(p, h + 90, room), need) || !Open(Nav.Go(p, h - 90, room), need)) return false; }      // with sea room on both sides
            return true;
        }

        /// <summary>Shortest safe way (A*), a little off the coast where there is room, then pulled straight. Null if there is none.</summary>
        public List<Geo> Route(Geo from, Geo to, int need)
        {
            if (!Nearest(from, need, 150000, out var a) || !Nearest(to, need, 150000, out var b)) return null; var ok = Main(need); int start = At(a), goal = At(b); var way = new List<Geo>();
            if (start != goal && !Clear(a, b, need))
            {
                // tables instead of trigonometry: this is the only heavy sum in the whole mod
                var shore = Shore(need); Lazy(ref cost0, () => new float[W * H]); Lazy(ref from0, () => new int[W * H]); var g = cost0; var came = from0; for (int i = 0; i < g.Length; i++) g[i] = float.MaxValue; var shut = new bool[W * H]; var heap = new Heap(); bool found = false; int gx = goal % W, gy = goal / W;
                double Left(int i) { int y = i / W; double c = SinLat[y] * SinLat[gy] + CosLat[y] * CosLat[gy] * CosLon[(i % W - gx + W) % W]; return Nav.R * Math.Acos(c > 1 ? 1 : c < -1 ? -1 : c); }
                double ns = Nav.R * Nav.D2R * Cell; g[start] = 0; heap.Push(start, 0);
                while (heap.Count > 0)
                {
                    int c = heap.Pop(); if (shut[c]) continue; shut[c] = true; if (c == goal) { found = true; break; } double gc = g[c]; int cy = c / W;
                    for (int d = 0; d < 9; d++)
                    {
                        if (d == 4) continue; int dx = d % 3 - 1, dy = d / 3 - 1, n = Step(c, dx, dy); if (n < 0 || !ok[n] || shut[n]) continue;
                        if (dx != 0 && dy != 0 && (!ok[Step(c, dx, 0)] || !ok[Step(c, 0, dy)])) continue;      // never cut a corner of land
                        double ew = dx == 0 ? 0 : ns * Math.Sqrt(CosLat[cy] * CosLat[n / W]), way1 = dy == 0 ? ew : dx == 0 ? ns : Math.Sqrt(ew * ew + ns * ns), cost = gc + way1 * (shore[n] ? 1.5 : 1);
                        if (g[n] <= cost) continue; g[n] = (float)cost; came[n] = c; heap.Push(n, cost + Left(n));
                    }
                }
                if (!found) return null; for (int c = goal; c != start; c = came[c]) way.Add(Mid(c)); way.Reverse(); way.RemoveAt(way.Count - 1);
            }
            way.Insert(0, a); way.Add(b);
            var o = new List<Geo>(); if (Nav.Dist(from, a) > 1) o.Add(from); o.Add(way[0]); int at = 0;
            while (at < way.Count - 1) { int far = at + 1; for (int step = 32; step > 0; step /= 2) while (far + step < way.Count && Clear(way[at], way[far + step], need)) far += step; at = far; o.Add(way[at]); }
            return o;
        }

        class Heap
        {
            readonly List<KeyValuePair<double, int>> a = new List<KeyValuePair<double, int>>(); public int Count => a.Count;
            public void Push(int v, double k) { a.Add(new KeyValuePair<double, int>(k, v)); int i = a.Count - 1; while (i > 0) { int p = (i - 1) / 2; if (a[p].Key <= a[i].Key) break; var t = a[p]; a[p] = a[i]; a[i] = t; i = p; } }
            public int Pop() { int r = a[0].Value, n = a.Count - 1; a[0] = a[n]; a.RemoveAt(n); int i = 0; while (true) { int l = 2 * i + 1; if (l >= n) break; if (l + 1 < n && a[l + 1].Key < a[l].Key) l++; if (a[i].Key <= a[l].Key) break; var t = a[l]; a[l] = a[i]; a[i] = t; i = l; } return r; }
        }

        /// <summary>Good places for civil ports: open water beside land, spread over the planet as far apart as they go. The same planet always gives the same ports.</summary>
        public List<Geo> Coasts(int count, int need, IEnumerable<Geo> taken)
        {
            var ok = Main(need); var can = new List<Geo>(); var o = new List<Geo>(); for (int i = 0; i < W * H; i++) { if (!ok[i] || Math.Abs(Mid(i).lat) > 60) continue; int land = 0; for (int d = 0; d < 9; d++) { int n = Step(i, d % 3 - 1, d / 3 - 1); if (n >= 0 && alt[n] > 0) land++; } if (land >= 2) can.Add(Mid(i)); }
            if (can.Count == 0) return o; var dist = new double[can.Count]; for (int i = 0; i < dist.Length; i++) dist[i] = 1e12; void Near(Geo g) { for (int i = 0; i < dist.Length; i++) dist[i] = Math.Min(dist[i], Nav.Dist(g, can[i])); } bool any = false; foreach (var g in taken) { Near(g); any = true; } if (!any) { o.Add(can[can.Count / 2]); Near(o[0]); }
            while (o.Count < count) { int b = 0; for (int i = 1; i < dist.Length; i++) if (dist[i] > dist[b]) b = i; if (dist[b] < 60000) break; o.Add(can[b]); Near(can[b]); } return o;
        }
    }
}
