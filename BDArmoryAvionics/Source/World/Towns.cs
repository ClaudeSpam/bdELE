using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace BDArmory.Avionics.World
{
    public class Town { public string name; public double lat, lon; public int seed, size; public bool coast; public readonly HashSet<int> gone = new(); public TownSite site; }

    /// <summary>Which towns there are, kept with the save: a name, a place, a seed and the numbers of the buildings that were destroyed. Everything else grows from the seed.</summary>
    [KSPScenario(ScenarioCreationOptions.AddToAllGames, GameScenes.SPACECENTER, GameScenes.FLIGHT, GameScenes.TRACKSTATION)]
    public partial class ELETowns : ScenarioModule
    {
        public static ELETowns Instance; public readonly List<Town> towns = new(); [KSPField(isPersistant = true)] public bool founded; const int Free = 34;
        public override void OnAwake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }
        public override void OnLoad(ConfigNode node)
        {
            LoadFields(node); towns.Clear(); foreach (var n in node.GetNodes("TOWN")) try { var t = new Town { name = n.GetValue("name"), lat = D(n, "lat"), lon = D(n, "lon"), seed = int.Parse(n.GetValue("seed")), size = int.Parse(n.GetValue("size")), coast = n.GetValue("coast") == "True" }; foreach (var g in (n.GetValue("gone") ?? "").Split(',')) if (int.TryParse(g, out int k)) t.gone.Add(k); towns.Add(t); } catch (Exception e) { Debug.LogWarning("[ELE Towns] " + e.Message); }
        }
        static double D(ConfigNode n, string k) => double.Parse(n.GetValue(k), CultureInfo.InvariantCulture);
        public override void OnSave(ConfigNode node) { SaveFields(node); foreach (var t in towns) { var n = node.AddNode("TOWN"); n.AddValue("name", t.name); n.AddValue("lat", t.lat.ToString("R", CultureInfo.InvariantCulture)); n.AddValue("lon", t.lon.ToString("R", CultureInfo.InvariantCulture)); n.AddValue("seed", t.seed); n.AddValue("size", t.size); n.AddValue("coast", t.coast); if (t.gone.Count > 0) n.AddValue("gone", string.Join(",", t.gone)); } }
        void Start() => StartCoroutine(Begin());
        IEnumerator Begin() { if (!founded) yield return Found(); if (!paved) { CelestialBody b; while ((b = FlightGlobals.GetHomeBody()) == null || b.pqsController == null || Time.timeSinceLevelLoad < 6) yield return null; yield return Pave(b); } }

        /// <summary>Once per save: looks for level ground, first near every airfield, then all over the planet. A few milliseconds per frame.</summary>
        IEnumerator Found()
        {
            CelestialBody b = null; while ((b = FlightGlobals.GetHomeBody()) == null || b.pqsController == null || Time.timeSinceLevelLoad < 6) yield return null;
            float t0 = Time.realtimeSinceStartup; Debug.Log("[ELE Towns] looking for places"); var r = new System.Random(HighLogic.CurrentGame.Seed); var clock = new System.Diagnostics.Stopwatch(); clock.Start(); double M = b.Radius * Math.PI / 180; double F() => r.NextDouble(); var ports = Airports.All(b).ToList(); var made = new List<Town>();
            double Gap(double a, double o, double c, double p) { double dn = (a - c) * M, de = Math.IEEERemainder(o - p, 360) * M * Math.Cos(a * Math.PI / 180); return Math.Sqrt(dn * dn + de * de); }
            // how uneven the ground is, and whether the sea is near; -1 = no place for a town
            float Look(double la, double lo, float R, out bool coast) { coast = false; double h = b.TerrainAltitude(la, lo, true); if (h < 4 || h > 1800) return -1; double lowest = h, top = h; int wet = 0; double cl = Math.Cos(la * Math.PI / 180); for (int k = 0; k < 3; k++) { double q = b.TerrainAltitude(la + Math.Sin(k * 2.1) * R / M, lo + Math.Cos(k * 2.1) * R / M / cl, true); if (Math.Abs(q - h) > 85) return -1; } for (int k = 0; k < 10; k++) { double a = k * Math.PI / 5; foreach (double f in new[] { .5, 1.0 }) { double q = b.TerrainAltitude(la + Math.Sin(a) * R * f / M, lo + Math.Cos(a) * R * f / M / cl, true); if (q < 2) { wet++; continue; } lowest = Math.Min(lowest, q); top = Math.Max(top, q); } } if (wet > 8) return -1; for (int k = 0; k < 6 && wet == 0 && top - lowest < 80; k++) { double a = k * Math.PI / 3; if (b.TerrainAltitude(la + Math.Sin(a) * 3500 / M, lo + Math.Cos(a) * 3500 / M / cl, true) < 0) coast = true; } coast |= wet > 0; return (float)(top - lowest); }
            void Add(double la, double lo, int size, bool coast) { int s = r.Next(1, 1 << 28); string n = TownPlan.Name(s, coast); while (made.Any(q => q.name == n)) n = TownPlan.Name(++s, coast); made.Add(new Town { name = n, lat = la, lon = lo, seed = s, size = size, coast = coast }); }
            foreach (var p in ports)
            {   // a town that lives from its airfield, never under the approach
                bool home = p.name == "Runway" || p.name == "KSC"; float best = 9e9f; double bla = 0, blo = 0; bool bc = false; int size = home ? 3 : 1 + r.Next(2);
                if (made.Any(q => Gap(q.lat, q.lon, p.lat, p.lon) < 30000)) continue; for (int k = 0; k < 70; k++) { double a = F() * 6.2832, d = 7500 + F() * 13000, la = p.lat + Math.Sin(a) * d / M, lo = p.lon + Math.Cos(a) * d / M / Math.Cos(p.lat * Math.PI / 180); if (Math.Abs(Math.Cos(a)) > .92 || ports.Any(q => Gap(q.lat, q.lon, la, lo) < 6500)) continue; float u = Look(la, lo, TownPlan.Sizes[size], out bool c); if (u < 0) continue; u -= c ? 14 : 0; if (u < best) { best = u; bla = la; blo = lo; bc = c; } if (clock.ElapsedMilliseconds > 9) { yield return null; clock.Restart(); } }
                if (best < 150) Add(bla, blo, size, bc);
            }
            for (int tries = 0, got = 0; tries < 5000 && got < Free; tries++)
            {
                double la = Math.Asin(F() * 1.8 - .9) * 180 / Math.PI, lo = F() * 360 - 180; if (Math.Abs(la) > 66) continue; int size = got < 5 ? 3 : got < 14 ? 2 : r.Next(2); float u = Look(la, lo, TownPlan.Sizes[size], out bool c); if (clock.ElapsedMilliseconds > 9) { yield return null; clock.Restart(); }
                if (u < 0 || u > (tries < 2500 ? 45 : 80) || !c && F() < .5 || made.Any(q => Gap(q.lat, q.lon, la, lo) < 45000) || ports.Any(q => Gap(q.lat, q.lon, la, lo) < 9000)) continue; Add(la, lo, size, c); got++;
            }
            towns.AddRange(made); founded = true; Debug.Log($"[ELE Towns] founded {made.Count} towns in {Time.realtimeSinceStartup - t0:0} s: " + string.Join(", ", made.Select(q => $"{q.name} ({q.size}) {q.lat:0.00} {q.lon:0.00}")));
        }

        /// <summary>A blast knocks down the houses near it. pos is a place in the world, tnt in kg.</summary>
        public static void Explosion(Vector3 pos, float tnt) { if (Instance == null || tnt < 2) return; foreach (var t in Instance.towns) t.site?.Blast(pos, Mathf.Clamp(4.2f * Mathf.Pow(tnt, 1 / 3f), 4, 400)); }
    }

    /// <summary>Brings a town in when somebody comes near and clears it when they leave.</summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class TownKeeper : MonoBehaviour
    {
        public static float Near = 30000f; float next; public static bool Off;
        void Update()
        {
            if (Time.time < next || !FlightGlobals.ready || ELETowns.Instance == null || FlightCamera.fetch == null) return; next = Time.time + 1.5f; var b = FlightGlobals.GetHomeBody(); Vector3 eye = FlightCamera.fetch.mainCamera.transform.position; bool here = FlightGlobals.currentMainBody == b && b.pqsController != null && FlightGlobals.ActiveVessel != null && FlightGlobals.ActiveVessel.altitude < 60000 && !Off; bool busy = false; ELETowns.Instance.Fields(b, here, eye);
            foreach (var t in ELETowns.Instance.towns)
            {
                float d = here ? ((Vector3)b.GetWorldSurfacePosition(t.lat, t.lon, FlightGlobals.ActiveVessel.altitude) - eye).magnitude : 1e9f; if (t.site != null) { busy |= !t.site.Done; if (d > Near * 1.25f) { Destroy(t.site.gameObject); t.site = null; } continue; }
                if (d > Near || busy) continue; if (!TownSkin.Ready()) { next = Time.time + .3f; return; } busy = true; var g = new GameObject("ELE town " + t.name) { layer = 15 }; g.transform.SetParent(b.pqsController.transform, false); t.site = g.AddComponent<TownSite>(); t.site.Begin(t, b);
            }
            if (here && TownSkin.Mat != null) { var sun = Planetarium.fetch?.Sun; if (sun != null) { float up = Vector3.Dot((sun.transform.position - eye).normalized, FlightGlobals.getUpAxis(eye)); TownSkin.Night(Mathf.Clamp01((.10f - up) / .16f)); } }
        }
    }

    public class TownSite : MonoBehaviour
    {
        const float Cell = 15f; Town t; CelestialBody b; TownPlan plan; float[] h; int side; float ext; readonly Dictionary<int, GameObject> parts = new(); readonly Dictionary<int, MeshCollider> hard = new(); readonly HashSet<int> stale = new(); public bool Done; public int Houses => plan?.houses.Count ?? 0; public int Chunks => parts.Count; public float Took;
        public void Begin(Town town, CelestialBody body) { t = town; b = body; StartCoroutine(Grow()); }

        float Ground(float x, float z) { float u = Mathf.Clamp((x + ext) / Cell, 0, side - 1.001f), v = Mathf.Clamp((z + ext) / Cell, 0, side - 1.001f); int i = (int)u, j = (int)v; u -= i; v -= j; return Mathf.Lerp(Mathf.Lerp(h[j * side + i], h[j * side + i + 1], u), Mathf.Lerp(h[(j + 1) * side + i], h[(j + 1) * side + i + 1], u), v); }
        double h0; float Level(float x, float z) => (float)(Ground(x, z) - h0) - (x * x + z * z) / (2 * (float)b.Radius);

        IEnumerator Grow()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); float t0 = Time.realtimeSinceStartup; Vector3d up = b.GetRelSurfaceNVector(t.lat, t.lon), north = Vector3d.Exclude(up, Vector3d.up).normalized, east = Vector3d.Cross(up, north); ext = TownPlan.Sizes[Mathf.Clamp(t.size, 0, 3)] * 1.35f + 160; side = Mathf.CeilToInt(ext * 2 / Cell) + 1; h = new float[side * side];
            for (int j = 0; j < side; j++) for (int i = 0; i < side; i++) { double x = i * Cell - ext, z = j * Cell - ext; h[j * side + i] = (float)(b.pqsController.GetSurfaceHeight((up * b.Radius + east * x + north * z).normalized) - b.Radius); if (clock.ElapsedMilliseconds > 4) { yield return null; clock.Restart(); } }
            h0 = h[side / 2 * side + side / 2]; transform.localPosition = up * (b.Radius + h0); transform.localRotation = Quaternion.LookRotation(north, up);
            var job = Task.Run(() => new TownPlan(t.seed, t.size, Ground)); while (!job.IsCompleted) yield return null; if (job.IsFaulted) { Debug.LogError("[ELE Towns] " + t.name + ": " + job.Exception.GetBaseException()); Done = true; yield break; } plan = job.Result;
            foreach (int c in plan.houses.Select(q => q.chunk).Concat(plan.trees.Select(q => q.chunk)).Distinct().OrderBy(q => q).ToList()) yield return Chunk(c);
            Done = true; Took = Time.realtimeSinceStartup - t0; Debug.Log($"[ELE Towns] {t.name}: {plan.houses.Count} buildings, {plan.trees.Count} trees, {parts.Count} pieces, ready after {Took:0.0} s"); StartCoroutine(Tend());
        }
        IEnumerator Chunk(int c)
        {
            var gone = new HashSet<int>(t.gone); var job = Task.Run(() => { var m = new TownMesh(plan, Level); m.Build(c, gone); return m; }); while (!job.IsCompleted) yield return null; if (job.IsFaulted) { Debug.LogError("[ELE Towns] " + job.Exception.GetBaseException()); yield break; } if (job.Result.v.Count == 0) yield break;
            var mesh = job.Result.Make(t.name + c); if (!parts.TryGetValue(c, out var g)) { g = new GameObject("part") { layer = 15 }; g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>(); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = TownSkin.Mat; parts[c] = g; } var f = g.GetComponent<MeshFilter>(); if (f.sharedMesh != null) Destroy(f.sharedMesh); f.sharedMesh = mesh; yield return null;
        }
        /// <summary>Walls can only be hit where somebody is near; pieces with new damage are built again.</summary>
        IEnumerator Tend()
        {
            while (true)
            {
                yield return new WaitForSeconds(.7f); while (stale.Count > 0) { int c = stale.First(); stale.Remove(c); yield return Chunk(c); if (hard.TryGetValue(c, out var old)) { Destroy(old.sharedMesh); Destroy(old.gameObject); hard.Remove(c); } }
                foreach (var k in parts.ToList())
                {
                    if (k.Value == null) continue; var mr = k.Value.GetComponent<MeshRenderer>(); mr.shadowCastingMode = mr.bounds.SqrDistance(FlightCamera.fetch.mainCamera.transform.position) < 2500f * 2500f ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                    var box = k.Value.GetComponent<MeshRenderer>().bounds; float d = 9e9f; foreach (var v in FlightGlobals.VesselsLoaded) if (v != null) d = Mathf.Min(d, Mathf.Sqrt(box.SqrDistance(v.CoM)) - (float)v.srfSpeed * 2.5f); bool has = hard.TryGetValue(k.Key, out var m); if (has && d > 900) { Destroy(m.sharedMesh); Destroy(m.gameObject); hard.Remove(k.Key); }
                    if (has || d > 550) continue; int c = k.Key; var gone = new HashSet<int>(t.gone); var job = Task.Run(() => { var q = new TownMesh(plan, Level, true); q.Build(c, gone); return q; }); while (!job.IsCompleted) yield return null; if (job.IsFaulted || job.Result.v.Count == 0) continue; var g = new GameObject("walls") { layer = 15 }; g.transform.SetParent(transform, false); m = g.AddComponent<MeshCollider>(); m.sharedMesh = job.Result.Make("walls"); hard[c] = m; yield return null;
                }
            }
        }
        public void Blast(Vector3 pos, float reach)
        {
            if (plan == null) return; var q = transform.InverseTransformPoint(pos); if (Mathf.Abs(q.x) > ext + reach || Mathf.Abs(q.z) > ext + reach) return; int n = 0;
            for (int i = 0; i < plan.houses.Count; i++) { var s = plan.houses[i]; if (t.gone.Contains(i)) continue; var c = plan.Turned(s.x, s.z); float y = Level(c.x, c.y), r = (s.w + s.d) * .25f, side = Mathf.Max(0, new Vector2(q.x - c.x, q.z - c.y).magnitude - r), over = Mathf.Max(0, q.y - y - s.h); if (side * side + over * over > reach * reach / (1 + s.h / 60f)) continue; t.gone.Add(i); stale.Add(s.chunk); n++; }
            if (n > 0) Debug.Log($"[ELE Towns] {t.name}: {n} buildings destroyed");
        }
        void OnDestroy() { foreach (var g in parts.Values) if (g != null) { var f = g.GetComponent<MeshFilter>(); if (f != null) Destroy(f.sharedMesh); } foreach (var m in hard.Values) if (m != null) Destroy(m.sharedMesh); }
    }
}
