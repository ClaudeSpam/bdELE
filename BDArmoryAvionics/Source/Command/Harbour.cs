using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// A harbour on the shore nearest to each base: pier, crane, warehouse, containers and a lighthouse. A ship or submarine that lies still within 60 m of the pier is filled up: fuel, charge and gun ammunition.
    /// The place is found on the ground itself, so it also works on changed planets; without a shore within 9 km there is none.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class Harbour : MonoBehaviour
    {
        class Port { public string site; public GameObject root; public Vector3d geo; public Transform pier, lamp; }
        static readonly Dictionary<string, Port> all = new(); static readonly HashSet<string> none = new(); float next, said;
        public static string Report => string.Join("; ", all.Values.Select(p => $"{p.site} harbour at {p.geo.x:0.0000}, {p.geo.y:0.0000}").ToArray()); public static Transform Pier => all.Values.Select(p => p.pier).FirstOrDefault(p => p != null);
        void Awake() { all.Clear(); none.Clear(); } void OnDestroy() { foreach (var p in all.Values) if (p.root != null) Destroy(p.root); all.Clear(); }

        void Update()
        {
            foreach (var p in all.Values) if (p.lamp != null) p.lamp.Rotate(0, 60f * Time.deltaTime, 0, Space.Self); if (Time.time < next) return; var v = FlightGlobals.ActiveVessel; if (v == null) return; next = Time.time + 1f; if ( v.mainBody != FlightGlobals.GetHomeBody() || v.mainBody.pqsController == null || !v.mainBody.ocean) return; PilotSettings.Load();
            foreach (var b in WarBase.Sites()) { string key = b.site == "Runway" ? "KSC" : b.site; if (key == "KSC" && Home(v, b)) continue; float km = (float)(v.CoMD - v.mainBody.GetWorldSurfacePosition(b.lat, b.lon, b.alt)).magnitude / 1000f; bool has = all.TryGetValue(key, out var p); if (has && (km > 24 || !PilotSettings.WarBases)) { if (p.root != null) Destroy(p.root); all.Remove(key); } else if (!has && km < 17 && PilotSettings.WarBases && b.status != BaseStatus.Destroyed && !none.Contains(key)) { try { p = Build(v.mainBody, b, key); } catch (Exception e) { p = null; Debug.LogWarning("[ELE Harbour] " + e); } if (p == null) none.Add(key); else { all[key] = p; Debug.Log("[ELE Harbour] " + Report); } } }
            foreach (var p in all.Values) if (p.pier != null) foreach (var s in FlightGlobals.VesselsLoaded) Serve(p, s);
        }

        void Serve(Port p, Vessel s)
        {
            if (s == null || s.packed || !s.LandedOrSplashed || s.isEVA || s.srfSpeed > 2 || s.mainBody.TerrainAltitude(s.latitude, s.longitude, true) > -1.5) return; Vector3 q = p.pier.InverseTransformPoint(s.CoM); float dx = Mathf.Abs(q.x) - s.vesselSize.magnitude * .5f; if (dx > 60 || q.z < -10 || q.z > 150) return;
            double given = Fill(s);
            if (given > .02 && s == FlightGlobals.ActiveVessel && Time.time > said) { said = Time.time + 12; ScreenMessages.PostScreenMessage("Harbour: taking on fuel and ammunition", 4f, ScreenMessageStyle.UPPER_CENTER); }
        }

        /// <summary>One second of supply: 2 % of every tank, battery and magazine. Returns how much was taken on.</summary>
        public static double Fill(Vessel s)
        {
            double given = 0; foreach (var part in s.parts) foreach (var r in part.Resources) { if (!r.flowState || r.maxAmount <= 0 || r.info.resourceTransferMode == ResourceTransferMode.NONE && r.info.density <= 0 && r.resourceName != "ElectricCharge") continue; double add = Math.Min(r.maxAmount - r.amount, r.maxAmount * .02); if (add <= 1e-6) continue; r.amount += add; given += add / r.maxAmount; }
            return given;
        }

        /// <summary>The space centre has the big naval base instead of a pier; the pier is only built there when no shore fits the base.</summary>
        static bool Home(Vessel v, Base b)
        {
            if (!NavalPlan.Find()) return false; float km = (float)(v.CoMD - v.mainBody.GetWorldSurfacePosition(b.lat, b.lon, b.alt)).magnitude / 1000f; bool on = PilotSettings.WarBases && b.status != BaseStatus.Destroyed;
            if (NavalBase.Current != null) { if (km > 26 || !on) Destroy(NavalBase.Current.gameObject); } else if (km < 19 && on && Time.time > retry) { try { NavalBase.Raise(v.mainBody); } catch (Exception e) { retry = Time.time + 600; Debug.LogWarning("[ELE NavalBase] " + e); } } return true;
        }
        static float retry;

        /// <summary>Every place a ship can go in the harbour of a base; empty when it has none, or when a small harbour has not been built yet. For the fleet AI.</summary>
        public static List<Berth> Berths(string site)
        {
            if ((site == "KSC" || site == "Runway") && NavalPlan.Find()) return NavalPlan.Berths(); var o = new List<Berth>(); if (!all.TryGetValue(site == "Runway" ? "KSC" : site, out var p) || p.pier == null) return o; var body = FlightGlobals.GetHomeBody();
            void Add(string name, string kind, Vector3 at, float length, float depth) { body.GetLatLonAlt(p.pier.TransformPoint(at), out double la, out double lo, out _); body.GetLatLonAlt(p.pier.TransformPoint(at + Vector3.forward * 100), out double lb, out double lc, out _); o.Add(new Berth { name = name, kind = kind, lat = la, lon = lo, length = length, depth = depth, heading = (float)((Math.Atan2((lc - lo) * Math.Cos(la * Math.PI / 180), lb - la) * 180 / Math.PI + 360) % 360) }); }
            Add("Pier", "Warship", new Vector3(24, 0, 70), 110, 3); Add("Sea gate", "SeaGate", new Vector3(0, 0, 700), 0, 4); return o;
        }

        static Port Build(CelestialBody body, Base b, string key)
        {
            double m = body.Radius * Math.PI / 180, cl = Math.Cos(b.lat * Math.PI / 180); double H(double e, double n) => body.TerrainAltitude(b.lat + n / m, b.lon + e / (m * cl), true);
            double re = (b.lonB - b.lonA) * m * cl, rn = (b.latB - b.latA) * m, rl = Math.Max(1, Math.Sqrt(re * re + rn * rn)); re /= rl; rn /= rl; if (!b.hasRunway) { re = 0; rn = 0; }
            // nearest shore that is clear of the runway and its approach, with water deep enough for a ship at the pier head
            double bestR = 1e9, bx = 0, by = 0, ox = 0, oy = 0; for (int a = 0; a < 48; a++)
            {
                double c = Math.Cos(a * Math.PI / 24), s = Math.Sin(a * Math.PI / 24), last = H(c * 300, s * 300); for (double r = 400; r < Math.Min(9000, bestR); r += 100)
                {
                    double h = H(c * r, s * r); if (last > 2.4 && h <= 2.4)
                    {
                        double lo = r - 100, hi = r; for (int i = 0; i < 9; i++) { double k = (lo + hi) / 2; if (H(c * k, s * k) > 2.4) lo = k; else hi = k; } double x = c * lo, y = s * lo; if (b.hasRunway && Math.Abs(-rn * x + re * y) < 330) { last = h; continue; }
                        double gx = H(x + 30, y) - H(x - 30, y), gy = H(x, y + 30) - H(x, y - 30), g = Math.Sqrt(gx * gx + gy * gy); if (g < 1e-3) { last = h; continue; } gx = -gx / g; gy = -gy / g;
                        if (H(x + gx * 92, y + gy * 92) < -3.0 && H(x + gx * 150, y + gy * 150) < -4 && H(x - gx * 30, y - gy * 30) < 14 && H(x - gx * 30, y - gy * 30) > 1.5) { bestR = r; bx = x; by = y; ox = gx; oy = gy; break; }
                    }
                    last = h;
                }
            }
            if (bestR > 9000) { Debug.Log($"[ELE Harbour] no fit shore near {b.site}"); return null; }
            Vector3 W(double e, double n, double alt) => body.GetWorldSurfacePosition(b.lat + n / m, b.lon + e / (m * cl), alt); Vector3 up = body.GetSurfaceNVector(b.lat + by / m, b.lon + bx / (m * cl)), sea = Vector3.ProjectOnPlane(W(bx + ox * 100, by + oy * 100, 0) - W(bx, by, 0), up).normalized;
            var p = new Port { site = key, geo = new Vector3d(b.lat + by / m, b.lon + bx / (m * cl), 0), root = new GameObject("ELE harbour " + key) }; p.root.transform.SetParent(body.pqsController.transform, false); double rx = oy, ry = -ox;       // right hand, looking out to sea
            Transform Put(string model, double right, double outward, double alt, bool ground)
            {
                double e = bx + rx * right + ox * outward, n = by + ry * right + oy * outward; if (ground) { alt = -99; foreach (var (i, j) in new[] { (0, 0), (9, 6), (-9, 6), (9, -6), (-9, -6) }) alt = Math.Max(alt, H(e + rx * i + ox * j, n + ry * i + oy * j)); if (alt < .8) alt = 1.2; }
                var go = GameDatabase.Instance.GetModel("BDArmoryAvionics/Harbour/" + model); if (go == null) { Debug.LogWarning("[ELE Harbour] no model " + model); return null; } go.transform.SetParent(p.root.transform, false); go.transform.position = W(e, n, alt); go.transform.rotation = Quaternion.LookRotation(sea, up); go.name = "ELE " + model; go.SetActive(true);
                foreach (var f in go.GetComponentsInChildren<MeshFilter>(true)) { f.gameObject.layer = 15; if (f.name == "LightSpin") p.lamp = f.transform; else f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; } return go.transform;
            }
            p.pier = Put("Pier", 0, 0, 0, false); Put("Crane", 0, 72, 2.65, false); Put("Store", -24, -26, 0, true); Put("Boxes", 16, -20, 0, true); Put("Light", 44, -14, 0, true); return p;
        }
    }
}
