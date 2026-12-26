using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Military buildings beside the runway of every base that belongs to a side: hardened shelters you can park in, a command post, a radar tower, fuel, ammunition bunkers, watchtowers.
    /// They are part of the ground, not craft, so they cost next to nothing. Built when you come near, taken away when you leave.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class WarBase : MonoBehaviour
    {
        struct Item { public string model; public float along, across, turn, half; public Item(string m, float a, float c, float t, float h) { model = m; along = a; across = c; turn = t; half = h; } }
        // along the runway from its middle, away from it, turn (0 = front towards the runway), half size used to check the ground
        static readonly Item[] Big = {
            new("Shelter", -330, 175, 0, 13), new("Shelter", -280, 175, 0, 13), new("Shelter", -230, 175, 0, 13), new("Shelter", -180, 175, 0, 13), new("Command", -90, 215, 0, 13), new("Radar", -40, 265, 0, 5), new("Fuel", 0, 190, 0, 10),
            new("Ammo", -300, 330, 0, 10), new("Ammo", -260, 330, 0, 10), new("Ammo", -220, 330, 0, 10), new("Tower", -370, 150, 0, 3), new("Tower", 40, 150, 0, 3), new("Tower", -150, 330, 180, 3), new("Radar", -420, 300, 0, 5),
            new("Wall", -121, 192, 0, 6), new("Wall", -59, 192, 0, 6), new("Wall", -255, 165, 90, 4), new("Wall", -205, 165, 90, 4), new("Wall", -305, 165, 90, 4) };
        static readonly Item[] Small = { new("Shelter", -120, 150, 0, 13), new("Shelter", -70, 150, 0, 13), new("Command", 10, 180, 0, 13), new("Radar", 60, 200, 0, 5), new("Ammo", -100, 290, 0, 10), new("Fuel", 95, 150, 0, 10), new("Tower", -165, 130, 0, 3), new("Tower", 130, 130, 0, 3) };
        class Placed { public string site; public GameObject root; public readonly List<Transform> spin = new(); public int count; public float worst; }
        static readonly Dictionary<string, Placed> up = new(); public static string Report => string.Join("; ", up.Values.Select(p => $"{p.site}: {p.count} buildings, ground {p.worst:0.0} m uneven").ToArray());
        // the space centre has its base in every game, also where no campaign is running
        static readonly Base home = new() { site = "KSC", faction = Nations.Republic, hasRunway = true, latA = -0.0486, lonA = -74.7247, latB = -0.0502, lonB = -74.4910, lat = -0.0494, lon = -74.6079, alt = 67 };
        float next;
        /// <summary>Every base of the campaign, and the space centre always.</summary>
        public static List<Base> Sites() { var list = FactionsScenario.Instance != null ? FactionsScenario.Instance.bases.ToList() : new List<Base>(); if (!list.Any(q => q.site == "Runway" || q.site == "KSC")) list.Add(home); foreach (var f in World.ELETowns.Bases(FlightGlobals.GetHomeBody())) if (!list.Any(q => q.site == f.site)) list.Add(f); return list; }
        /// <summary>The radar tower that watches over a craft: its base stands within 8 km and belongs to its side.</summary>
        public static bool RadarFor(Vessel v, BDArmory.Competition.BDTeam team, out Vector3 eye)
        {
            foreach (var p in up.Values) foreach (var r in p.spin) { if (r == null || ((Vector3)v.CoM - r.position).magnitude > 8000) continue; var f = FactionsScenario.Instance != null ? FactionsScenario.FactionByName(Sites().FirstOrDefault(q => q.site == p.site)?.faction) : null; if (f != null && f.BDTeam != team) continue; eye = r.position; return true; }
            return BaseSites.Radar(v, out eye);
        }
        void Awake() => up.Clear();
        void OnDestroy() { foreach (var p in up.Values) if (p.root != null) Destroy(p.root); up.Clear(); }

        void Update()
        {
            foreach (var p in up.Values) foreach (var s in p.spin) if (s != null) s.Rotate(0, 36f * Time.deltaTime, 0, Space.Self);
            if (!FlightGlobals.ready || Time.time < next) return; next = Time.time + 2f; PilotSettings.Load(); var v = FlightGlobals.ActiveVessel; if (v == null || v.mainBody != FlightGlobals.GetHomeBody() || v.mainBody.pqsController == null) return;
            foreach (var b in Sites())
            {
                if (!b.hasRunway) continue; float km = (float)(v.CoMD - v.mainBody.GetWorldSurfacePosition(b.lat, b.lon, b.alt)).magnitude / 1000f; bool has = up.TryGetValue(b.site, out var p);
                if (has && (km > 18f || !PilotSettings.WarBases)) { if (p.root != null) Destroy(p.root); up.Remove(b.site); }
                else if (!has && km < 13f && PilotSettings.WarBases && b.status != BaseStatus.Destroyed && !(b.site == "KSC" && up.ContainsKey("Runway") || b.site == "Runway" && up.ContainsKey("KSC"))) { try { up[b.site] = Build(v.mainBody, b); Debug.Log("[ELE WarBase] " + Report); } catch (Exception e) { up[b.site] = new Placed { site = b.site }; Debug.LogWarning("[ELE WarBase] " + e); } }
            }
        }

        /// <summary>The flag of the side that owns the base, on the pole by the command post.</summary>
        static void Fly(Transform post, Faction f)
        {
            var tx = GameDatabase.Instance.GetTexture(Nations.Flag(f), false); if (tx == null) return; var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); const int n = 14;
            for (int side = 0; side < 2; side++) for (int i = 0; i <= n; i++) { float k = i / (float)n, w = .20f * Mathf.Sin(k * 9f) * Mathf.Min(1, k * 4); v.Add(new Vector3(9.60f + 3.5f * k, 10.35f, 10 + w)); v.Add(new Vector3(9.60f + 3.5f * k, 8.16f, 10 + w)); u.Add(new Vector2(side == 0 ? k : 1 - k, 1)); u.Add(new Vector2(side == 0 ? k : 1 - k, 0)); if (i == n) continue; int a = v.Count - 2; t.AddRange(side == 0 ? new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 } : new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 }); }
            var m = new Mesh { name = "flag" }; m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); var g = new GameObject("Flag") { layer = 15 }; g.transform.SetParent(post, false); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().material = new Material(Shader.Find("KSP/Diffuse") ?? Shader.Find("Diffuse")) { mainTexture = tx };
        }

        static Placed Build(CelestialBody body, Base b)
        {
            var made = new Placed { site = b.site }; bool home = b.site == "Runway" || b.site == "KSC"; double m = body.Radius * Math.PI / 180, cl = Math.Cos(b.latA * Math.PI / 180), dn = (b.latB - b.latA) * m, de = (b.lonB - b.lonA) * m * cl, len = Math.Sqrt(dn * dn + de * de); if (len < 200) return made; dn /= len; de /= len;
            double la0 = (b.latA + b.latB) / 2, lo0 = (b.lonA + b.lonB) / 2; made.root = new GameObject("ELE war base " + b.site); made.root.transform.SetParent(body.pqsController.transform, false);
            // right of the runway or left of it, whichever ground is flatter; at KSC always north, the south side is full of buildings
            (double la, double lo) At(double along, double across, int side) { double e = de * along + dn * across * side, n = dn * along - de * across * side; return (la0 + n / m, lo0 + e / (m * cl)); }
            float Rough(Item i, int side, out double top) { top = double.MinValue; double low = double.MaxValue; foreach (var q in new[] { (0, 0), (1, 1), (-1, 1), (1, -1), (-1, -1) }) { var g = At(i.along + q.Item1 * i.half, i.across + q.Item2 * i.half, side); double h = body.TerrainAltitude(g.la, g.lo, true); top = Math.Max(top, h); low = Math.Min(low, h); } return low < 1.5 ? 99f : (float)(top - low); }
            var list = home ? Big : Small; int s = home ? -1 : list.Sum(i => Mathf.Min(20, Rough(i, 1, out _))) <= list.Sum(i => Mathf.Min(20, Rough(i, -1, out _))) ? 1 : -1;
            foreach (var i in list)
            {
                float r = Rough(i, s, out double top); if (r > 4.2f) continue; var g = At(i.along, i.across, s); Vector3 pos = body.GetWorldSurfacePosition(g.la, g.lo, top), up_ = body.GetSurfaceNVector(g.la, g.lo); if (!home && Physics.OverlapSphere(pos, i.half + 4, 1 << 15).Any(c => c.GetComponent<PQ>() == null)) continue;
                var go = GameDatabase.Instance.GetModel("BDArmoryAvionics/WarBase/" + i.model); if (go == null) { Debug.LogWarning("[ELE WarBase] no model " + i.model); continue; }
                Vector3 north = Vector3.ProjectOnPlane(body.bodyTransform.up, up_).normalized, east = Vector3.Cross(up_, north), toRunway = -(north * (float)-de + east * (float)dn) * s; go.transform.SetParent(made.root.transform, false); go.transform.position = pos; go.transform.rotation = Quaternion.AngleAxis(i.turn, up_) * Quaternion.LookRotation(toRunway, up_); go.SetActive(true); go.name = "ELE " + i.model;
                foreach (var f in go.GetComponentsInChildren<MeshFilter>(true)) { f.gameObject.layer = 15; if (f.name == "RadarSpin") { made.spin.Add(f.transform); continue; } f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; }
                if (i.model == "Fuel") BaseSites.Add("fuel", go.transform);
                if (i.model == "Command") Fly(go.transform, FactionsScenario.Instance != null ? FactionsScenario.FactionByName(b.faction) : null);
                if (i.model == "Shelter") foreach (float z in new[] { -7f, -18f }) { var l = new GameObject("light").AddComponent<Light>(); l.transform.SetParent(go.transform, false); l.transform.localPosition = new Vector3(0, 5.6f, z); l.type = LightType.Point; l.range = 15; l.intensity = 1.1f; l.color = new Color(1, .94f, .82f); l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForceVertex; }
                made.count++; made.worst = Mathf.Max(made.worst, r);
            }
            return made;
        }
    }
}
