using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics.World
{
    /// <summary>An airfield that belongs to a town: two ends of a runway and how far the concrete stands over the ground. The rest is grown.</summary>
    public class Field
    {
        public string name; public double latA, lonA, latB, lonB; public float lift; internal GameObject site; public const float Wide = 46f;
        public Runway Strip(CelestialBody b) => new() { name = name, body = b, latA = latA, lonA = lonA, latB = latB, lonB = lonB, lift = lift };
        public Base AsBase(CelestialBody b) => new() { site = name, faction = "", hasRunway = true, latA = latA, lonA = lonA, latB = latB, lonB = lonB, lat = (latA + latB) / 2, lon = (lonA + lonB) / 2, alt = b.TerrainAltitude((latA + latB) / 2, (lonA + lonB) / 2, true) };
        public void Save(ConfigNode n) { string S(double d) => d.ToString("R", CultureInfo.InvariantCulture); n.AddValue("name", name); n.AddValue("latA", S(latA)); n.AddValue("lonA", S(lonA)); n.AddValue("latB", S(latB)); n.AddValue("lonB", S(lonB)); n.AddValue("lift", S(lift)); }
        public static Field Load(ConfigNode n) { double D(string k) => double.Parse(n.GetValue(k), CultureInfo.InvariantCulture); return new Field { name = n.GetValue("name"), latA = D("latA"), lonA = D("lonA"), latB = D("latB"), lonB = D("lonB"), lift = (float)D("lift") }; }

        /// <summary>How good a runway from here in this direction would be: the unevenness in metres, or -1.</summary>
        public static float Try(CelestialBody b, double lat, double lon, double head, float len, out Field f)
        {
            f = null; double M = b.Radius * Math.PI / 180, cl = Math.Cos(lat * Math.PI / 180), n = Math.Cos(head), e = Math.Sin(head); (double la, double lo) At(double s, double x) => (lat + (n * s - e * x) / M, lon + (e * s + n * x) / M / cl); double H(double s, double x) { var q = At(s, x); return b.TerrainAltitude(q.la, q.lo, true); }
            double a = H(-len / 2, 0), z = H(len / 2, 0); if (a < 5 || z < 5 || Math.Abs(a - z) > len * .012) return -1; double up = 0, down = 0; const int K = 24; for (int i = 0; i <= K; i++) foreach (double x in new[] { -26.0, 0, 26 }) { double s = (i / (double)K - .5) * len, d = H(s, x) - (a + (z - a) * i / K); up = Math.Max(up, d); down = Math.Max(down, -d); if (up > 6 || down > 14) return -1; }
            // the way in must be free at both ends
            foreach (int side in new[] { -1, 1 }) for (int k = 1; k <= 6; k++) if (H(side * (len / 2 + k * 450), 0) > (side < 0 ? a : z) + 8 + k * 450 * .05) return -1;
            var p = At(-len / 2, 0); var r = At(len / 2, 0); f = new Field { latA = p.la, lonA = p.lo, latB = r.la, lonB = r.lo, lift = (float)up + .45f }; return (float)(up * 2 + down);
        }

        public void Show(CelestialBody b)
        {
            Vector3d u0 = b.GetRelSurfaceNVector((latA + latB) / 2, (lonA + lonB) / 2), nor = Vector3d.Exclude(u0, Vector3d.up).normalized, eas = Vector3d.Cross(u0, nor); double hA = b.TerrainAltitude(latA, lonA, true) + lift, hB = b.TerrainAltitude(latB, lonB, true) + lift, h0 = (hA + hB) / 2; Vector3d o = u0 * (b.Radius + h0);
            Vector3 L(Vector3d q) { q -= o; return new Vector3((float)Vector3d.Dot(q, eas), (float)Vector3d.Dot(q, u0), (float)Vector3d.Dot(q, nor)); }
            Vector3 A = L(b.GetRelSurfaceNVector(latA, lonA) * (b.Radius + hA)), B = L(b.GetRelSurfaceNVector(latB, lonB) * (b.Radius + hB)); var flat = new Vector3(B.x - A.x, 0, B.z - A.z); float len = flat.magnitude; var dir = flat / len; var side = new Vector3(dir.z, 0, -dir.x);
            Vector3 P(float s, float x, float y) { float k = s / len, X = A.x + dir.x * s + side.x * x, Z = A.z + dir.z * s + side.z * x; return new Vector3(X, (float)(hA + (hB - hA) * k - h0) - (X * X + Z * Z) / (2 * (float)b.Radius) + y, Z); }
            site = new GameObject("ELE airfield " + name) { layer = 15 }; site.transform.SetParent(b.pqsController.transform, false); site.transform.localPosition = o; site.transform.localRotation = Quaternion.LookRotation(nor, u0);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); void Quad(Vector3 a, Vector3 c, Vector3 d, Vector3 e, Rect r) { int i = v.Count; v.Add(a); v.Add(c); v.Add(d); v.Add(e); uv.Add(new Vector2(r.xMin, r.yMin)); uv.Add(new Vector2(r.xMin, r.yMax)); uv.Add(new Vector2(r.xMax, r.yMax)); uv.Add(new Vector2(r.xMax, r.yMin)); t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
            Rect tar = TownSkin.Cell(7, 4), con = TownSkin.Cell(7, 2), lamp = TownSkin.Cell(7, 5), w0 = TownSkin.Cell(3, 5), white = new(w0.x + w0.width * .01f, w0.y + w0.height * .5f, w0.width * .015f, w0.height * .01f); float half = Wide / 2; int cuts = Mathf.CeilToInt(len / 46f); float step = len / cuts;
            for (int i = 0; i < cuts; i++) { float s0 = i * step, s1 = s0 + step; Quad(P(s0, -half, 0), P(s1, -half, 0), P(s1, 0, 0), P(s0, 0, 0), tar); Quad(P(s0, 0, 0), P(s1, 0, 0), P(s1, half, 0), P(s0, half, 0), tar); foreach (int k in new[] { -1, 1 }) { Vector3 a = P(s0, k * half, 0), c = P(s1, k * half, 0), d = P(s1, k * (half + 36), -26), e = P(s0, k * (half + 36), -26); if (k < 0) Quad(e, d, c, a, con); else Quad(a, c, d, e, con); } }
            Quad(P(-60, -half, -26), P(0, -half, 0), P(0, half, 0), P(-60, half, -26), con); Quad(P(len, -half, 0), P(len + 60, -half, -26), P(len + 60, half, -26), P(len, half, 0), con); int solid = t.Count;
            void Mark(float s0, float s1, float x0, float x1) { for (float s = s0; s < s1 - .1f; s += 46) { float e = Mathf.Min(s1, s + 46); Quad(P(s, x0, .06f), P(e, x0, .06f), P(e, x1, .06f), P(s, x1, .06f), white); } }
            for (float s = 90; s < len - 110; s += 60) Mark(s, s + 34, -.5f, .5f); Mark(6, len - 6, -half + 1.2f, -half + 2.1f); Mark(6, len - 6, half - 2.1f, half - 1.2f); foreach (float s in new[] { 10f, len - 40 }) for (int k = 0; k < 6; k++) foreach (int q in new[] { -1, 1 }) Mark(s, s + 30, q * (3 + k * 3f) - .9f, q * (3 + k * 3f) + .9f); foreach (float s in new[] { 300f, len - 345 }) foreach (int q in new[] { -1, 1 }) Mark(s, s + 45, q * 9f - 2.5f, q * 9f + 2.5f);
            void Light(float s, float x) { var a = P(s, x - .25f, 0); var c = P(s, x + .25f, 0); var h = Vector3.up * .45f; var d = dir * .5f; Quad(a, a + h, c + h, c, lamp); Quad(c + d, c + d + h, a + d + h, a + d, lamp); Quad(a + d, a + d + h, a + h, a, lamp); Quad(c, c + h, c + d + h, c + d, lamp); Quad(a + h, a + h + d, c + h + d, c + h, lamp); }
            for (float s = 0; s <= len; s += len / Mathf.Round(len / 60)) { Light(s, -half - .8f); Light(s, half + .8f); }
            var m = new Mesh { name = name }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); site.AddComponent<MeshFilter>().sharedMesh = m; site.AddComponent<MeshRenderer>().sharedMaterial = TownSkin.Mat; var hard = new Mesh { name = name + " hard" }; hard.SetVertices(v); hard.SetTriangles(t.GetRange(0, solid), 0); site.AddComponent<MeshCollider>().sharedMesh = hard; Debug.Log($"[ELE Towns] airfield {name} laid, {len:0} m");
        }
        public void Hide() { if (site == null) return; UnityEngine.Object.Destroy(site.GetComponent<MeshFilter>().sharedMesh); UnityEngine.Object.Destroy(site.GetComponent<MeshCollider>().sharedMesh); UnityEngine.Object.Destroy(site); site = null; }
    }

    public partial class ELETowns
    {
        public readonly List<Field> fields = new(); [KSPField(isPersistant = true)] public bool paved; const int Want = 12;
        void LoadFields(ConfigNode node) { fields.Clear(); foreach (var n in node.GetNodes("FIELD")) try { fields.Add(Field.Load(n)); } catch (Exception e) { Debug.LogWarning("[ELE Towns] " + e.Message); } }
        void SaveFields(ConfigNode node) { foreach (var f in fields) f.Save(node.AddNode("FIELD")); }
        /// <summary>The larger towns far from any airfield get their own, on the flattest strip outside the town.</summary>
        IEnumerator Pave(CelestialBody b)
        {
            var r = new System.Random(HighLogic.CurrentGame.Seed + 5); double M = b.Radius * Math.PI / 180; var clock = System.Diagnostics.Stopwatch.StartNew(); double Gap(double a, double o, double c, double p) { double dn = (a - c) * M, de = Math.IEEERemainder(o - p, 360) * M * Math.Cos(a * Math.PI / 180); return Math.Sqrt(dn * dn + de * de); }
            var ports = Airports.All(b).Select(p => (p.lat, p.lon)).ToList(); var made = new List<Field>(); foreach (var t in towns.OrderByDescending(q => q.size).ToList())
            {
                if (made.Count >= Want) break; if (ports.Any(p => Gap(p.lat, p.lon, t.lat, t.lon) < 60000)) continue; Field best = null; float good = 1e9f; for (int k = 0; k < 420; k++) { double a = r.NextDouble() * 6.2832, d = TownPlan.Sizes[Mathf.Clamp(t.size, 0, 3)] + 2600 + r.NextDouble() * 7500, la = t.lat + Math.Sin(a) * d / M, lo = t.lon + Math.Cos(a) * d / M / Math.Cos(t.lat * Math.PI / 180); float u = Field.Try(b, la, lo, r.NextDouble() * Math.PI, t.size > 1 ? 2500 : 2000, out var f); if (clock.ElapsedMilliseconds > 9) { yield return null; clock.Restart(); } if (u < 0 || u >= good || towns.Any(q => Gap(q.lat, q.lon, la, lo) < 1900 + TownPlan.Sizes[Mathf.Clamp(q.size, 0, 3)])) continue; good = u; best = f; if (u < 3) break; }
                if (best == null) continue; best.name = t.name + " Airfield"; made.Add(best); ports.Add(((best.latA + best.latB) / 2, (best.lonA + best.lonB) / 2));
            }
            fields.AddRange(made); paved = true; Debug.Log($"[ELE Towns] {made.Count} airfields: " + string.Join(", ", made.Select(f => $"{f.name} {f.latA:0.00} {f.lonA:0.00} (lift {f.lift:0.0})")));
        }
        public static IEnumerable<Runway> Strips(CelestialBody b) => Instance == null || b != FlightGlobals.GetHomeBody() ? Enumerable.Empty<Runway>() : Instance.fields.Select(f => f.Strip(b));
        public static IEnumerable<Base> Bases(CelestialBody b) => Instance == null || b == null || b.pqsController == null ? Enumerable.Empty<Base>() : Instance.fields.Select(f => f.AsBase(b));
        internal void Fields(CelestialBody b, bool here, Vector3 eye) { foreach (var f in fields) { float d = here ? ((Vector3)b.GetWorldSurfacePosition((f.latA + f.latB) / 2, (f.lonA + f.lonB) / 2, FlightGlobals.ActiveVessel.altitude) - eye).magnitude : 1e9f; if (f.site != null) { if (d > 40000) f.Hide(); } else if (d < 32000) { if (!TownSkin.Ready()) return; f.Show(b); return; } } }
    }
}
