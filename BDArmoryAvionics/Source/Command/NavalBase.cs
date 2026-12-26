using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

using BDArmory.Damage;

namespace BDArmory.Avionics
{
    /// <summary>A place for a ship (or helicopter) in a harbour. Heading is the compass course of a ship lying there with its bow out to sea.</summary>
    public class Berth { public string name = "", kind = ""; public double lat, lon; public float heading, length, depth; }

    /// <summary>
    /// Where the naval base of the space centre stands and what belongs to it, worked out from the ground itself and the layout file (ELE_NAVAL_BASE).
    /// Frame of the layout: x right, y out to sea, z above the quay deck, metres.
    /// </summary>
    public static class NavalPlan
    {
        public const float Deck = 2.6f, Middle = 200f;      // quay deck above the sea; the base's own origin lies this far out from its inner edge
        public class Piece { public string model; public float x, y, z, turn; }
        public class Dock { public string name; public float x, from, to; }
        public class Spot { public string name, kind; public float x, y, turn, length, depth; }
        public static readonly List<Vector4> land = new(); public static readonly List<Piece> pieces = new(), cranes = new(); public static readonly List<Dock> docks = new(); public static readonly List<Spot> spots = new();
        static bool read, tried, fits; static double lat0, lon0, ox, oy; static int causeway; static float shallow;
        public static bool Ready => fits; public static int Causeway => causeway;
        public static string Report => fits ? $"naval base at {lat0:0.0000}, {lon0:0.0000}, causeway {causeway * 20} m, shallowest berth water {-shallow:0.0} m" : tried ? "no fit shore for the naval base" : "not looked yet";

        static bool Read()
        {
            if (read) return land.Count > 0; read = true; var n = GameDatabase.Instance.GetConfigNodes("ELE_NAVAL_BASE").FirstOrDefault(); if (n == null) { Debug.LogWarning("[ELE NavalBase] no layout"); return false; }
            string[] S(string v) => v.Split(',').Select(q => q.Trim()).ToArray(); float F(string v) => float.Parse(v, CultureInfo.InvariantCulture);
            foreach (var v in n.GetValues("land")) { var a = S(v); land.Add(new Vector4(F(a[0]), F(a[1]), F(a[2]), F(a[3]))); }
            foreach (var v in n.GetValues("piece")) { var a = S(v); pieces.Add(new Piece { model = a[0], x = F(a[1]), y = F(a[2]), z = F(a[3]), turn = F(a[4]) }); }
            foreach (var v in n.GetValues("crane")) { var a = S(v); cranes.Add(new Piece { model = a[0], x = F(a[1]), y = F(a[2]), turn = F(a[3]) }); }
            foreach (var v in n.GetValues("dock")) { var a = S(v); docks.Add(new Dock { name = a[0], x = F(a[1]), from = F(a[2]), to = F(a[3]) }); }
            foreach (var v in n.GetValues("berth")) { var a = S(v); spots.Add(new Spot { name = a[0], kind = a[1], x = F(a[2]), y = F(a[3]), turn = F(a[4]), length = F(a[5]), depth = F(a[6]) }); }
            return land.Count > 0;
        }

        static double M(CelestialBody b) => b.Radius * Math.PI / 180;
        /// <summary>Latitude and longitude of a point of the layout.</summary>
        public static void At(CelestialBody b, double x, double y, out double lat, out double lon) { double m = M(b); lat = lat0 + (-ox * x + oy * y) / m; lon = lon0 + (oy * x + ox * y) / (m * Math.Cos(lat0 * Math.PI / 180)); }
        public static float Heading => (float)((Math.Atan2(ox, oy) * 180 / Math.PI + 360) % 360);

        /// <summary>Looks once per game start for the best shore: near, off the runway's line, no land under the quays, deep water at the berths.</summary>
        public static bool Find()
        {
            if (tried) return fits; var body = FlightGlobals.GetHomeBody(); if (body == null || body.pqsController == null || !body.ocean) return false; if (!Read()) { tried = true; return false; }
            var b = WarBase.Sites().FirstOrDefault(q => q.site == "Runway" || q.site == "KSC"); if (b == null) return false; tried = true;
            double m = M(body), cl = Math.Cos(b.lat * Math.PI / 180); double H(double e, double n) => body.TerrainAltitude(b.lat + n / m, b.lon + e / (m * cl), true);
            double re = (b.lonB - b.lonA) * m * cl, rn = (b.latB - b.latA) * m, rl = Math.Sqrt(re * re + rn * rn); if (rl > 1) { re /= rl; rn /= rl; } else re = rn = 0;
            double best = 1e9, bx = 0, by = 0;
            for (int a = 0; a < 48; a++)
            {
                double c = Math.Cos(a * Math.PI / 24), s = Math.Sin(a * Math.PI / 24), last = H(c * 400, s * 400);
                for (double r = 500; r < 9000 && r / 100 < best; r += 100)
                {
                    double h = H(c * r, s * r); bool shore = last > 1 && h <= 1; last = h; if (!shore) continue; double x0 = c * (r - 50), y0 = s * (r - 50);
                    // out to sea: the direction in which the ground 250 m round about is lowest on average
                    double gx = 0, gy = 0; for (int i = 0; i < 16; i++) { double k = i * Math.PI / 8, d = Math.Max(-25, Math.Min(25, H(x0 + 250 * Math.Cos(k), y0 + 250 * Math.Sin(k)))); gx -= d * Math.Cos(k); gy -= d * Math.Sin(k); }
                    double g = Math.Sqrt(gx * gx + gy * gy); if (g < 1e-3) continue; gx /= g; gy /= g;
                    for (double o = 40; o <= 840; o += 80)
                    {
                        double cx = x0 + gx * o, cy = y0 + gy * o, cost = r / 100 + o / 25; if (cost >= best) break; if (rl > 1 && Math.Abs(-rn * cx + re * cy) < 620) break;
                        double T(double x, double y) => H(cx + gy * x + gx * y, cy - gx * x + gy * y); double top = -99, wet = -99;
                        for (int i = -4; i <= 4 && top < 2.2; i++) for (int j = 0; j <= 160; j += 40) top = Math.Max(top, T(i * 77.5, j)); if (top >= 2.2) continue;
                        foreach (var (x, y) in Water) wet = Math.Max(wet, T(x, y)); cost += 12 * Math.Max(0, 9 + wet); if (cost < best) { best = cost; bx = cx; by = cy; ox = gx; oy = gy; shallow = (float)wet; }
                    }
                }
            }
            if (best > 1e8) { Debug.Log("[ELE NavalBase] " + Report); return false; }
            lat0 = b.lat + by / m; lon0 = b.lon + bx / (m * cl); fits = true;
            for (causeway = 1; causeway < 50; causeway++) { double low = 99; foreach (double x in new[] { -20, 0, 20 }) { At(body, x, -causeway * 20 - 5, out double la, out double lo); low = Math.Min(low, body.TerrainAltitude(la, lo, true)); } if (low > 1.6) break; }
            Debug.Log("[ELE NavalBase] " + Report); return true;
        }
        static readonly (double, double)[] Water = { (-240, 180), (-240, 300), (-240, 420), (-100, 200), (-100, 340), (150, 190), (150, 300), (150, 420), (345, 200), (345, 380), (-10, 300), (0, 500) };

        public static List<Berth> Berths() { var o = new List<Berth>(); var body = FlightGlobals.GetHomeBody(); if (!Find()) return o; foreach (var s in spots) { At(body, s.x, s.y, out double la, out double lo); o.Add(new Berth { name = s.name, kind = s.kind, lat = la, lon = lo, heading = (Heading + s.turn) % 360, length = s.length, depth = s.depth }); } return o; }

        /// <summary>A place in the layout as position and attitude: forward = out to sea.</summary>
        public static void Pose(CelestialBody b, double x, double y, double alt, out Vector3 pos, out Quaternion rot) { At(b, x, y, out double la, out double lo); At(b, x, y + 100, out double lb, out double lc); pos = b.GetWorldSurfacePosition(la, lo, alt); Vector3 up = b.GetSurfaceNVector(la, lo); rot = Quaternion.LookRotation(Vector3.ProjectOnPlane((Vector3)b.GetWorldSurfacePosition(lb, lc, alt) - pos, up).normalized, up); }
    }

    /// <summary>
    /// The naval base as it stands: quays, buildings and yards welded into a few meshes, box colliders for the ground, two docks whose floor lifts a ship out of the water,
    /// working container cranes, supply at every berth and repair in dock. All of it is scenery to KSP, no parts and no craft.
    /// </summary>
    public class NavalBase : MonoBehaviour
    {
        public static NavalBase Current;
        const float Low = -11.5f, Speed = .2f;             // dock floor: lowest height under the deck, metres per second
        static readonly HashSet<string> Solid = new() { "HQ", "Barrack", "Store", "Hall", "Tank", "Ball", "Berm", "Guard", "Light", "Pad", "Slew", "Crane", "Arms" };
        public class Lift
        {
            public NavalPlan.Dock plan; public Rigidbody body; public Transform gate; public float at, goal; public Vessel ship; FixedJoint hold; float grabbed; public Touch touch;
            public string State => at > goal + .01f ? "going down" : at < goal - .01f ? "coming up" : at > -.1f ? ship != null ? "up, " + ship.vesselName + " in dock" : "up, dry" : "down, open to the sea";
            public Vector3 Spot => new(plan.x, at, (plan.from + plan.to) / 2 - NavalPlan.Middle);
            public void Step(Transform root, float dt)
            {
                if (ship == null && hold == null && goal > at && touch.part != null && touch.since > 1.5f) Grab();
                if (hold != null && goal < at && at <= grabbed) Drop(); if (hold == null) ship = null;
                if (Mathf.Abs(goal - at) < .001f) return; at = Mathf.MoveTowards(at, goal, Speed * dt); body.MovePosition(root.TransformPoint(Spot)); gate.localPosition = new Vector3(plan.x, -11.9f * (1 - at / Low) * -1 - 11.9f, plan.to - 2 - NavalPlan.Middle);
            }
            /// <summary>The shores that keep a ship upright on the blocks: its keel part is fixed to the floor for as long as it is lifted.</summary>
            void Grab() { var v = touch.part.vessel; if (v == null || v.isEVA || v.packed || v.rootPart?.rb == null) return; ship = v; grabbed = at; hold = v.rootPart.rb.gameObject.AddComponent<FixedJoint>(); hold.connectedBody = body; hold.breakForce = hold.breakTorque = Mathf.Infinity; Say($"{plan.name}: {v.vesselName} is on the blocks"); }
            public void Drop() { if (hold != null) { Destroy(hold); Say($"{plan.name}: {ship?.vesselName} is afloat"); } hold = null; ship = null; }
        }
        /// <summary>Notes which part stands on the dock floor and for how long.</summary>
        public class Touch : MonoBehaviour { public Part part; public float since; float seen; void OnCollisionStay(Collision c) { if (Time.fixedTime - seen < .2f) return; var p = c.gameObject.GetComponentInParent<Part>(); if (p == null || p.vessel == null || p.vessel.isEVA) return; if (part == null || part.vessel != p.vessel) since = 0; else since += Time.fixedTime - seen; part = p; seen = Time.fixedTime; } void FixedUpdate() { if (part != null && Time.fixedTime - seen > 1.2f) { part = null; since = 0; } } }
        class Gantry { public Transform root, trolley, spread, rope, box; public float phase; }

        public readonly List<Lift> lifts = new(); readonly List<Gantry> gantries = new(); readonly List<Transform> jibs = new(), lamps = new(); readonly List<Mesh> made = new(); Transform radar; bool near; float next; public static bool Working = true;
        static void Say(string s) => ScreenMessages.PostScreenMessage(s, 5f, ScreenMessageStyle.UPPER_CENTER);
        static Vector3 L(float x, float y, float z) => new(x, z, y - NavalPlan.Middle); static GameObject Model(string n) => GameDatabase.Instance.GetModel("BDArmoryAvionics/Harbour/Base/" + n);

        public static NavalBase Raise(CelestialBody body)
        {
            if (Current != null || !NavalPlan.Find()) return Current; var go = new GameObject("ELE naval base"); go.transform.SetParent(body.pqsController.transform, false); NavalPlan.Pose(body, 0, NavalPlan.Middle, NavalPlan.Deck, out var p, out var r); go.transform.position = p; go.transform.rotation = r;
            Current = go.AddComponent<NavalBase>(); try { Current.Build(body); } catch { Destroy(go); Current = null; throw; } return Current;
        }

        void Build(CelestialBody body)
        {
            float t0 = Time.realtimeSinceStartup; var part = new Dictionary<string, (Mesh mesh, Material mat)>(); var temp = new List<GameObject>();
            (Mesh mesh, Material mat) Get(string n) { if (part.TryGetValue(n, out var q)) return q; var g = Model(n); if (g == null) { Debug.LogWarning("[ELE NavalBase] no model " + n); return part[n] = default; } temp.Add(g); var f = g.GetComponentInChildren<MeshFilter>(true); return part[n] = (f.sharedMesh, f.GetComponent<Renderer>().sharedMaterial); }
            // everything that never moves, welded per 160 m square
            var weld = new Dictionary<(int, int), List<CombineInstance>>(); Material mat = null;
            void Put(string n, float x, float y, float z, float turn, float tilt = 0) { var q = Get(n); if (q.mesh == null) return; mat ??= q.mat; var k = (Mathf.FloorToInt(x / 160f), Mathf.FloorToInt(y / 160f)); if (!weld.TryGetValue(k, out var l)) weld[k] = l = new(); var pos = L(x, y, z); var rot = Quaternion.Euler(tilt, turn, 0); l.Add(new CombineInstance { mesh = q.mesh, transform = Matrix4x4.TRS(pos, rot, Vector3.one) }); if (Solid.Contains(n)) { var c = new GameObject(n) { layer = 15 }; c.transform.SetParent(transform, false); c.transform.localPosition = pos; c.transform.localRotation = rot; c.AddComponent<MeshCollider>().sharedMesh = q.mesh; } }
            void Slab(Vector3 centre, Vector3 size, float tilt = 0) { var c = new GameObject("Ground") { layer = 15 }; c.transform.SetParent(transform, false); c.transform.localPosition = centre; c.transform.localRotation = Quaternion.Euler(tilt, 0, 0); c.AddComponent<BoxCollider>().size = size; }
            var tiles = new HashSet<(int, int)>(); void Field(float x0, float x1, float y0, float y1) { for (float x = x0 + 10; x < x1; x += 20) for (float y = y0 + 10; y < y1; y += 20) tiles.Add((Mathf.RoundToInt(x / 10), Mathf.RoundToInt(y / 10))); Slab(L((x0 + x1) / 2, (y0 + y1) / 2, -6.5f), new Vector3(x1 - x0, 13, y1 - y0)); }
            foreach (var a in NavalPlan.land) Field(a.x, a.y, a.z, a.w); int way = NavalPlan.Causeway; Field(-30, 30, -20 * way, 0);
            foreach (var (x, y) in tiles) { Put("Tile", x * 10, y * 10, 0, 0); foreach (var (dx, dy, t) in new[] { (0, 1, 0), (1, 0, 90), (0, -1, 180), (-1, 0, 270) }) if (!tiles.Contains((x + 2 * dx, y + 2 * dy)) && !(dy == -1 && y == -2 * way + 1)) Put("Edge", x * 10 + dx * 10, y * 10 + dy * 10, 0, t); }
            // ramp from the end of the causeway down (or up) to the ground
            NavalPlan.At(body, 0, -20 * way - 20, out double la, out double lo); float drop = Mathf.Clamp((float)body.TerrainAltitude(la, lo, true) - NavalPlan.Deck, -3f, 6f), tilt = Mathf.Atan2(drop, 20) * Mathf.Rad2Deg; foreach (float x in new[] { -20f, 0, 20f }) Put("Tile", x, -20 * way - 10, drop / 2, 0, tilt); Slab(L(0, -20 * way - 10, drop / 2) - Quaternion.Euler(tilt, 0, 0) * Vector3.up * 1f, new Vector3(60, 2, 20.6f), tilt);
            foreach (var p in NavalPlan.pieces) { Put(p.model, p.x, p.y, p.z, p.turn); if (p.model.StartsWith("Box")) { var c = new GameObject("Box") { layer = 15 }; c.transform.SetParent(transform, false); c.transform.localPosition = L(p.x, p.y, p.z + 1.25f); c.transform.localRotation = Quaternion.Euler(0, p.turn, 0); c.AddComponent<BoxCollider>().size = new Vector3(6, 2.45f, 2.4f); } }
            foreach (var p in NavalPlan.cranes) Put(p.model, p.x, p.y, 0, p.turn);
            foreach (var l in weld.Values) { var m = new Mesh { name = "naval base", indexFormat = IndexFormat.UInt32 }; m.CombineMeshes(l.ToArray(), true, true); m.RecalculateBounds(); made.Add(m); var g = new GameObject("Quarter") { layer = 15 }; g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat; }

            Transform Loose(string n, Vector3 at, float turn, Transform under = null) { var q = Get(n); var g = new GameObject(n) { layer = 15 }; g.transform.SetParent(under ?? transform, false); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0, turn, 0); if (q.mesh != null) { g.AddComponent<MeshFilter>().sharedMesh = q.mesh; g.AddComponent<MeshRenderer>().sharedMaterial = q.mat; } return g.transform; }
            int i = 0; foreach (var p in NavalPlan.pieces) { if (p.model == "Slew") jibs.Add(Loose("SlewTop", L(p.x, p.y, 16.8f), 67 * i++)); else if (p.model == "Light") lamps.Add(Loose("LightSpin", L(p.x, p.y, 0), 0)); else if (p.model == "HQ") radar = Loose("RadarSpin", L(p.x - 13.5f, p.y + 3, 25), 0); }
            foreach (var p in NavalPlan.cranes) { var h = new GameObject("Gantry").transform; h.SetParent(transform, false); h.localPosition = L(p.x, p.y, 0); h.localRotation = Quaternion.Euler(0, p.turn, 0); gantries.Add(new Gantry { root = h, trolley = Loose("Trolley", new Vector3(0, 25.6f, 0), 0, h), spread = Loose("Spread", Vector3.zero, 0, h), rope = Loose("Rope", Vector3.zero, 0, h), box = Loose("Box" + gantries.Count, Vector3.zero, 0, h), phase = 19f * gantries.Count }); }
            foreach (var d in NavalPlan.docks)
            {
                var f = new GameObject(d.name) { layer = 15 }; f.transform.SetParent(transform, false); var l = new Lift { plan = d, at = Occupied(d) ? 0 : Low }; l.goal = l.at; f.transform.localPosition = l.Spot; float len = d.to - d.from; var c = new List<CombineInstance>(); var q = Get("Floor");
                for (float y = -len / 2 + 10; y < len / 2 - 3; y += 20) c.Add(new CombineInstance { mesh = q.mesh, transform = Matrix4x4.Translate(new Vector3(0, 0, y)) }); var m = new Mesh { name = d.name }; m.CombineMeshes(c.ToArray(), true, true); made.Add(m); f.AddComponent<MeshFilter>().sharedMesh = m; f.AddComponent<MeshRenderer>().sharedMaterial = mat;
                void Block(Vector3 at, Vector3 size) { var b = f.AddComponent<BoxCollider>(); b.center = at; b.size = size; } Block(new Vector3(0, -.5f, 0), new Vector3(39.6f, 1, len)); Block(new Vector3(0, .45f, 0), new Vector3(2, .9f, len - 4));
                l.body = f.AddComponent<Rigidbody>(); l.body.isKinematic = true; l.body.useGravity = false; l.touch = f.AddComponent<Touch>(); l.gate = Loose("Gate", new Vector3(d.x, l.at > -1 ? 0 : -11.9f, d.to - 2 - NavalPlan.Middle), 0); var gb = l.gate.gameObject.AddComponent<BoxCollider>(); gb.center = new Vector3(0, -5.4f, 0); gb.size = new Vector3(39.4f, 12, 3); var gr = l.gate.gameObject.AddComponent<Rigidbody>(); gr.isKinematic = true; lifts.Add(l);
            }
            foreach (var g in temp) Destroy(g); Debug.Log($"[ELE NavalBase] built: {tiles.Count} tiles, {NavalPlan.pieces.Count} pieces in {weld.Count} meshes, {made.Sum(m => (long)m.GetIndexCount(0)) / 3} triangles, {(Time.realtimeSinceStartup - t0) * 1000:0} ms");
        }

        /// <summary>A craft was saved standing in this dock, so its floor has to be up when the base appears.</summary>
        static bool Occupied(NavalPlan.Dock d) { var b = FlightGlobals.GetHomeBody(); NavalPlan.At(b, d.x, (d.from + d.to) / 2, out double la, out double lo); foreach (var v in FlightGlobals.Vessels) { if (v == null || v.isEVA || v.mainBody != b || v.situation != Vessel.Situations.LANDED || v.altitude < 0) continue; double m = b.Radius * Math.PI / 180, dn = (v.latitude - la) * m, de = (v.longitude - lo) * m * Math.Cos(la * Math.PI / 180); if (dn * dn + de * de < (d.to - d.from) * (d.to - d.from) / 4 && v.altitude < 40 && Math.Abs(Across(de, dn)) < 19) return true; } return false; }
        static double Across(double e, double n) { double h = NavalPlan.Heading * Math.PI / 180; return e * Math.Cos(h) - n * Math.Sin(h); }

        void OnDestroy() { foreach (var l in lifts) l.Drop(); foreach (var m in made) Destroy(m); if (Current == this) Current = null; }

        void FixedUpdate() { foreach (var l in lifts) l.Step(transform, Time.fixedDeltaTime); }

        void Update()
        {
            if (Time.time > next) { next = Time.time + 1; var v = FlightGlobals.ActiveVessel; near = v != null && (v.transform.position - transform.position).sqrMagnitude < 2.5e6f; foreach (var s in FlightGlobals.VesselsLoaded) Serve(s); }
            if (!near) return; float t = Time.time; foreach (var l in lamps) l.localRotation = Quaternion.Euler(0, t * 60 % 360, 0); if (radar != null) radar.localRotation = Quaternion.Euler(0, t * 40 % 360, 0);
            if (!Working) return; for (int i = 0; i < jibs.Count; i++) jibs[i].localRotation = Quaternion.Euler(0, 67 * i + 55 * Mathf.Sin(t * .05f + i), 0);
            foreach (var g in gantries)
            {
                // 60 s: pick up ashore, carry over the ship, set down, come back empty
                float k = (t + g.phase) % 60; float S(float a, float b) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, k)); float z = Mathf.Lerp(-8, 21, S(10, 26) - S(40, 54)), deep = k < 10 ? 1 - S(3, 10) : k < 40 ? S(26, 32) - S(34, 40) : S(54, 60), low = z > 7 ? 9f : 2.7f, y = Mathf.Lerp(20, low, deep); bool full = k > 3 && k < 34;
                g.trolley.localPosition = new Vector3(0, 25.6f, z); g.spread.localPosition = new Vector3(0, y, z); g.rope.localPosition = new Vector3(0, 25.2f, z); g.rope.localScale = new Vector3(1, 25.2f - y, 1); g.box.localPosition = new Vector3(0, y - 2.65f, z); if (g.box.gameObject.activeSelf != full) g.box.gameObject.SetActive(full);
            }
        }

        float said; readonly Dictionary<Vessel, float> round = new();
        /// <summary>Ships that keep missiles below deck as a number (navy ship mods) get one round into every magazine each ten seconds.</summary>
        double Magazines(Vessel s)
        {
            if (round.TryGetValue(s, out float at) && Time.time < at) return 0; round[s] = Time.time + 10; double n = 0;
            foreach (var p in s.parts) foreach (PartModule m in p.Modules) if (m.moduleName.EndsWith("Magazine")) { var f = m.GetType().GetField("rounds"); if (f == null) continue; if (f.FieldType == typeof(int)) { int r = (int)f.GetValue(m); if (r < 8) { f.SetValue(m, r + 1); n++; } } else if (f.FieldType == typeof(float)) { float r = (float)f.GetValue(m); if (r < 8) { f.SetValue(m, Mathf.Min(8, r + 1)); n++; } } }
            return n;
        }
        /// <summary>Anything that lies still in the harbour or stands on the quays is filled up; a craft in a raised dock is repaired.</summary>
        void Serve(Vessel s)
        {
            if (s == null || s.packed || s.isEVA || !s.LandedOrSplashed || s.srfSpeed > 2) return; Vector3 q = transform.InverseTransformPoint(s.CoM); if (Mathf.Abs(q.x) > 420 || q.z < -NavalPlan.Middle - 20 || q.z > 260 || Mathf.Abs(q.y) > 60) return; double given = Harbour.Fill(s) + Magazines(s); bool mine = s == FlightGlobals.ActiveVessel;
            foreach (var l in lifts) if (l.ship == s && l.at > -.1f) { float fixedUp = 0; foreach (var h in s.FindPartModulesImplementing<HitpointTracker>()) { float top = h.GetMaxHitpoints(), add = Mathf.Min(top - h.Hitpoints, top * .01f); if (add > 0) { h.Hitpoints += add; fixedUp += add; } } if (fixedUp > 0 && mine && Time.time > said) { said = Time.time + 12; Say("Dry dock: repairing the ship"); } }
            if (given > .02 && mine && Time.time > said) { said = Time.time + 12; Say("Naval base: taking on fuel and ammunition"); }
        }
    }

    /// <summary>Small window at the naval base: dock floors, cranes, and the way to every berth.</summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class NavalBaseWindow : MonoBehaviour
    {
        const int WindowID = 71730352; static bool open; static Rect rect = new(140, 140, 380, 420); bool hide; void Start() { GameEvents.onHideUI.Add(Off); GameEvents.onShowUI.Add(On); } void OnDestroy() { GameEvents.onHideUI.Remove(Off); GameEvents.onShowUI.Remove(On); } void Off() => hide = true; void On() => hide = false;
        void OnGUI() { var b = NavalBase.Current; var v = FlightGlobals.ActiveVessel; if (hide || b == null || v == null || MapView.MapIsEnabled || (v.transform.position - b.transform.position).sqrMagnitude > 1.44e6f || v.altitude > 300) return; if (GUI.Button(new Rect(Screen.width / 2 - 55, 62, 110, 22), "Naval base", ELETheme.Button)) open = !open; if (open) rect = AvionicsCore.DrawWindow(WindowID, rect, Draw, "Kerbin naval base", ELETheme.Skin); }
        void Draw(int id)
        {
            var b = NavalBase.Current; var v = FlightGlobals.ActiveVessel; if (b == null || v == null) return; float w = rect.width - 16, y = 28; if (GUI.Button(new Rect(rect.width - 24, 3, 18, 16), "x", ELETheme.Button)) { open = false; return; }
            void T(float x, float ww, string t, Color c) => ELETheme.Label(new Rect(x, y + 3, ww, 18), t, AvionicsDraw.Label, c);
            foreach (var l in b.lifts) { T(8, w - 100, $"{l.plan.name}: {l.State}", ELETheme.Text); bool up = l.goal > -1; if (GUI.Button(new Rect(w - 82, y, 90, 22), up ? "Lower floor" : "Raise floor", ELETheme.Button)) l.goal = up ? -11.5f : 0; y += 26; }
            T(8, w - 100, "Cranes", ELETheme.Text); if (GUI.Button(new Rect(w - 82, y, 90, 22), NavalBase.Working ? "Stop" : "Start", ELETheme.Button)) NavalBase.Working = !NavalBase.Working; y += 32; T(8, w, "Berths, distance and course from here", ELETheme.Muted); y += 22;
            Vector3 q = b.transform.InverseTransformPoint(v.CoM); foreach (var s in NavalPlan.spots) { if (s.kind == "SeaGate") continue; float dx = s.x - q.x, dz = s.y - NavalPlan.Middle - q.z; T(8, 190, s.name, ELETheme.Text); T(200, 170, $"{Mathf.Sqrt(dx * dx + dz * dz),5:0} m   {(Mathf.Atan2(dx, dz) * Mathf.Rad2Deg + NavalPlan.Heading + 360) % 360:000}°", AvionicsDraw.Friendly); y += 20; }
            rect.height = y + 12; GUI.DragWindow(new Rect(0, 0, rect.width - 28, 22));
        }
    }

    /// <summary>
    /// The base's launch sites: the launch basin for ships (from either editor) and helipad 1. Registered like a stock facility, so they are in the launch-site list and need no other mod.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.SpaceCentre, false)]
    public class NavalSites : MonoBehaviour
    {
        public const string Sea = "Kerbin Naval Base", Sea2 = "Kerbin Naval Base (VAB)", Pad = "Naval Base Helipad"; float next; int tries;
        public static bool Water(string site) => site == Sea || site == Sea2; public static bool Done { get; private set; }
        void Update()
        {
            if (Done || tries > 20 || Time.time < next) return; next = Time.time + 1; tries++; var body = FlightGlobals.GetHomeBody(); if (body?.pqsController == null || PSystemSetup.Instance == null || !PilotSettingsOn() || !NavalPlan.Find()) return;
            try { Add(body, Sea, "Launch basin", 0, EditorFacility.SPH); Add(body, Sea2, "Launch basin", 0, EditorFacility.VAB); Add(body, Pad, "Helipad 1", NavalPlan.Deck + .15f, EditorFacility.SPH); Done = true; Debug.Log("[ELE NavalBase] launch sites added; " + NavalPlan.Report); } catch (Exception e) { tries = 99; Debug.LogWarning("[ELE NavalBase] launch sites: " + e); }
        }
        static bool PilotSettingsOn() { PilotSettings.Load(); return PilotSettings.WarBases; }
        static void Add(CelestialBody body, string name, string berth, float alt, EditorFacility from)
        {
            var list = PSystemSetup.Instance.SpaceCenterFacilities.ToList(); if (list.Any(f => f.facilityName == name)) return; var s = NavalPlan.spots.First(q => q.name == berth); NavalPlan.Pose(body, s.x, s.y, alt, out var pos, out var rot);
            var host = new GameObject("ELE site " + name); host.transform.SetParent(body.pqsController.transform, false); host.transform.position = pos; host.transform.rotation = rot; var spawn = new GameObject("Spawn"); spawn.transform.SetParent(host.transform, false);
            var fac = new PSystemSetup.SpaceCenterFacility { name = name, facilityName = name, facilityDisplayName = name, facilityPQS = body.pqsController, hostBody = body, facilityTransform = host.transform, editorFacility = from, pqsName = body.pqsController.name }; var p = new PSystemSetup.SpaceCenterFacility.SpawnPoint { name = name, spawnTransformURL = "Spawn" }; p.Setup(fac); p.SetSpawnPointLatLonAlt(); fac.spawnPoints = new[] { p }; list.Add(fac); PSystemSetup.Instance.SpaceCenterFacilities = list.ToArray();
        }
    }

    /// <summary>A ship is set down afloat, at the waterline its hull was drawn with, instead of on its keel; and KSP does not lift it to the sea floor or a quay afterwards.</summary>
    [HarmonyPatch(typeof(ShipConstruction), nameof(ShipConstruction.PutShipToGround))]
    static class Patch_NavalLaunch
    {
        static void Postfix(ShipConstruct ship, Transform spawnPoint)
        {
            if (spawnPoint == null || spawnPoint.parent == null || !spawnPoint.parent.name.StartsWith("ELE site " + NavalSites.Sea)) return; Vector3 up = spawnPoint.up; float sink = 0; int n = 0; foreach (var p in ship.parts) if (p.FindModuleImplementing<ModuleELEShipHull>() != null) { sink += Vector3.Dot(p.transform.position - spawnPoint.position, up); n++; }
            ship.parts[0].localRoot.transform.Translate(-up * (n > 0 ? sink / n : .4f), Space.World);
        }
    }
    /// <summary>KSP only knows its own buildings by name and stops a launch from any other; to it the base counts as the runway or the pad.</summary>
    [HarmonyPatch(typeof(EditorEnumExtensions), nameof(EditorEnumExtensions.GetFacility))]
    static class Patch_NavalFacility { static bool Prefix(PSystemSetup.SpaceCenterFacility pSystemFacility, ref SpaceCenterFacility __result) { var n = pSystemFacility?.name; if (n != NavalSites.Sea && n != NavalSites.Sea2 && n != NavalSites.Pad) return true; __result = n == NavalSites.Sea2 ? SpaceCenterFacility.LaunchPad : SpaceCenterFacility.Runway; return false; } }
    [HarmonyPatch(typeof(Vessel), nameof(Vessel.CheckGroundCollision))]
    static class Patch_NavalGround { static bool Prefix(Vessel __instance, ref bool __result) { if (__instance.situation != Vessel.Situations.PRELAUNCH || !NavalSites.Water(FlightDriver.LaunchSiteName) || FlightDriver.StartupBehaviour != FlightDriver.StartupBehaviours.NEW_FROM_FILE) return true; __result = true; return false; } }

    /// <summary>In the editor: a ship gets its own launch button, so nobody has to look for the site in a list.</summary>
    [KSPAddon(KSPAddon.Startup.EditorAny, false)]
    public class NavalLaunchButton : MonoBehaviour
    {
        bool ship; float next; void Update() { if (Time.time < next) return; next = Time.time + 1; var s = EditorLogic.fetch?.ship; ship = NavalSites.Done && s != null && s.parts.Any(p => p.FindModuleImplementing<ModuleELEShipHull>() != null || p.FindModuleImplementing<ModuleELEHull>() != null); }
        void OnGUI() { if (ship && GUI.Button(new Rect(Screen.width - 330, 52, 150, 24), "Launch at naval base", ELETheme.Button)) EditorLogic.fetch.launchVessel(EditorDriver.editorFacility == EditorFacility.VAB ? NavalSites.Sea2 : NavalSites.Sea); }
    }
}
