// A real hole in KSP's ground. The ground patch over the hole is drawn (and collided with) by a copy that has the hole cut out;
// KSP's own patch is only hidden. Inside the hole KSP is told the ground is the shaft floor, so craft down there are not "buried".
using System; using System.Collections.Generic; using HarmonyLib; using UnityEngine;
namespace ELESilo {
  public class Hole { public CelestialBody body; public double lat, lon; public float radius, depth; public double top = double.NaN; // top: altitude of the rim
    public GameObject shaft; public Vector3d Normal => body.GetRelSurfaceNVector(lat, lon);
    public Vector2[] ring; public Hole(CelestialBody b, double la, double lo, float r, float d) { body = b; lat = la; lon = lo; radius = r; depth = d; ring = new Vector2[N]; for (int i = 0; i < N; i++) ring[i] = Burrow.Dir(i) * r; }
    public const int N = 24;
    public bool Inside(Vector3d n) { var c = Normal; n = n.normalized; return Vector3d.Dot(c, n) > 0 && Vector3d.Cross(c, n).magnitude * body.Radius < radius * .985; } }
  struct V { public Vector3 p, n; public Vector4 t, c, u0, u1, u2, u3; public Vector2 h; // h: metres from the hole's middle
    public static V Mix(in V a, in V b, float f) => new V { p = Vector3.LerpUnclamped(a.p, b.p, f), n = Vector3.Lerp(a.n, b.n, f).normalized, t = Vector4.Lerp(a.t, b.t, f), c = Vector4.Lerp(a.c, b.c, f), u0 = Vector4.Lerp(a.u0, b.u0, f), u1 = Vector4.Lerp(a.u1, b.u1, f), u2 = Vector4.Lerp(a.u2, b.u2, f), u3 = Vector4.Lerp(a.u3, b.u3, f), h = Vector2.Lerp(a.h, b.h, f) }; }
  class Cut { public PQ quad; public GameObject go; public Mesh mesh; public MeshRenderer mr; public MeshCollider mc; public PQS.EdgeState edge; public Vector3 v0, n0, n1; public bool hole; public int seen; }
  [KSPAddon(KSPAddon.Startup.Flight, false)]
  public class Burrow : MonoBehaviour {
    public static readonly List<Hole> Holes = new List<Hole>(); public static int Cuts, Builds; public static float LastMs; static bool patched;
    public static Vector2 Dir(int i) { float a = i * 2 * Mathf.PI / Hole.N; return new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
    readonly Dictionary<PQ, Cut> cuts = new Dictionary<PQ, Cut>(); int frame;
    void Awake() { Holes.Clear(); Scan(); if (patched) return; patched = true; var h = new Harmony("ele.silo"); var post = new HarmonyMethod(typeof(Burrow), nameof(Height));
      foreach (var n in new[] { "GetSurfaceHeight", "GetMeshSurfaceHeight" }) { var m = AccessTools.Method(typeof(PQS), n, new[] { typeof(Vector3d), typeof(bool) }); if (m != null) h.Patch(m, postfix: post); Debug.Log($"[ELESilo] {n} {(m != null ? "patched" : "not in this KSP")}"); }
      h.Patch(AccessTools.Method(typeof(BDArmory.Weapons.Missiles.MissileLauncher), "FireMissile"), prefix: new HarmonyMethod(typeof(Patch_Fire), "Prefix") { priority = Priority.First }); }
    /// <summary>Every dug-in silo in this save, so its hole is there before the craft wakes up.</summary>
    static void Scan() { var fs = HighLogic.CurrentGame?.flightState; if (fs == null) return; foreach (var v in fs.protoVessels) foreach (var p in v.protoPartSnapshots) foreach (var m in p.modules) { if (m.moduleName != "ModuleELESilo") continue; var c = m.moduleValues; bool dug = false; double la = 0, lo = 0, top = 0; if (!c.TryGetValue("dug", ref dug) || !dug || !c.TryGetValue("lat", ref la) || !c.TryGetValue("lon", ref lo) || !c.TryGetValue("top", ref top)) continue;
        var pre = p.partInfo?.partPrefab?.FindModuleImplementing<ModuleELESilo>(); if (pre != null) Holes.Add(new Hole(FlightGlobals.Bodies[v.orbitSnapShot.ReferenceBodyIndex], la, lo, pre.holeRadius, pre.ground) { top = top }); } }
    public static Hole Add(CelestialBody b, double la, double lo, float r, float d, double top) { foreach (var o in Holes) if (o.body == b && Math.Abs(o.lat - la) < 1e-6 && Math.Abs(o.lon - lo) < 1e-6) { if (o.shaft == null) Shaft.Build(o); return o; } var h = new Hole(b, la, lo, r, d) { top = top }; Holes.Add(h); Shaft.Build(h); return h; }
    static void Height(PQS __instance, Vector3d radialVector, ref double __result) { for (int i = 0; i < Holes.Count; i++) { var h = Holes[i]; if (h.body.pqsController == __instance && !double.IsNaN(h.top) && h.Inside(radialVector)) __result = __instance.radius + h.top - h.depth; } }
    void Start() { foreach (var h in Holes) if (!double.IsNaN(h.top) && h.shaft == null) Shaft.Build(h); } // after a reload the shaft must stand before craft in it wake up
    void LateUpdate() { frame++; foreach (var h in Holes) { var v = FlightGlobals.ActiveVessel; var q = h.body.pqsController; if (v == null || q == null || !q.isActive || q.quads == null || v.mainBody != h.body) continue;
        if ((h.body.GetWorldSurfacePosition(h.lat, h.lon, 0) - v.CoMD).magnitude > 30000) continue;
        foreach (var root in q.quads) if (root != null) Walk(root, h); }
      List<PQ> dead = null; foreach (var k in cuts) if (k.Value.seen != frame) (dead = dead ?? new List<PQ>()).Add(k.Key); if (dead != null) foreach (var q in dead) { Undo(cuts[q]); cuts.Remove(q); } Cuts = 0; foreach (var c in cuts.Values) if (c.hole) Cuts++; }
    void OnDestroy() { foreach (var c in cuts.Values) Undo(c); cuts.Clear(); foreach (var h in Holes) if (h.shaft != null) { Destroy(h.shaft); h.shaft = null; } }
    void Walk(PQ q, Hole h) { // down to the patches on show that lie over the hole
      double size = q.sphereRoot.radius * 2.3 / (1 << q.subdivision); var at = h.Normal * q.sphereRoot.radius; if (q.subdivision > 1 && (q.positionPlanetRelative * q.sphereRoot.radius - at).magnitude > size * 1.2 + h.radius) return;
      if (q.isSubdivided && q.subNodes != null) { foreach (var s in q.subNodes) if (s != null) Walk(s, h); return; }
      if (!q.isBuilt || !q.isVisible || q.meshRenderer == null || q.verts == null) return; One(q, h); }
    void One(PQ q, Hole h) {
      cuts.TryGetValue(q, out var c); bool same = c != null && c.go != null && c.edge == q.edgeState && c.v0 == q.verts[0] && c.n0 == q.vertNormals[0] && c.n1 == q.vertNormals[112];
      if (!same) { if (c != null) Undo(c); c = Make(q, h); cuts[q] = c; } c.seen = frame;
      if (!c.hole) return; bool on = q.meshRenderer.enabled; if (c.mr.enabled != on) c.mr.enabled = on; c.mr.sharedMaterial = q.meshRenderer.sharedMaterial; q.meshRenderer.forceRenderingOff = true; if (q.meshCollider != null && q.meshCollider.enabled) { q.meshCollider.enabled = false; }
      if (c.mc == null && q.meshCollider != null) { c.mc = c.go.AddComponent<MeshCollider>(); c.mc.sharedMesh = c.mesh; c.mc.sharedMaterial = q.meshCollider.sharedMaterial; } }
    static void Undo(Cut c) { if (c.hole && c.quad != null) { if (c.quad.meshRenderer != null) c.quad.meshRenderer.forceRenderingOff = false; if (c.quad.meshCollider != null) c.quad.meshCollider.enabled = true; } if (c.mesh != null) Destroy(c.mesh); if (c.go != null) Destroy(c.go); }
    static readonly List<Vector4> uv = new List<Vector4>();
    static Cut Make(PQ q, Hole h) { var sw = System.Diagnostics.Stopwatch.StartNew(); var c = new Cut { quad = q, edge = q.edgeState, v0 = q.verts[0], n0 = q.vertNormals[0], n1 = q.vertNormals[112], go = new GameObject("ELE hole patch") };
      c.go.transform.SetParent(q.meshFilter.transform, false); c.go.layer = q.gameObject.layer; c.go.tag = q.gameObject.tag;
      var m = q.mesh; var p = m.vertices; var n = m.normals; var t = m.tangents; var col = m.colors; var us = new Vector4[4][]; for (int i = 0; i < 4; i++) { m.GetUVs(i, uv); us[i] = uv.Count == p.Length ? uv.ToArray() : null; } var tri = m.triangles;
      var tf = q.meshFilter.transform; Vector3d o = h.body.GetWorldSurfacePosition(h.lat, h.lon, 0); Vector3 up = h.body.GetSurfaceNVector(h.lat, h.lon); Vector3 no = Vector3.ProjectOnPlane(h.body.bodyTransform.up, up).normalized, ea = Vector3.Cross(up, no);
      var a = new V[p.Length]; for (int i = 0; i < a.Length; i++) { Vector3 w = (Vector3d)tf.TransformPoint(p[i]) - o; a[i] = new V { p = p[i], n = n.Length > i ? n[i] : up, t = t.Length > i ? t[i] : default, c = col.Length > i ? (Vector4)col[i] : Vector4.one, u0 = us[0]?[i] ?? default, u1 = us[1]?[i] ?? default, u2 = us[2]?[i] ?? default, u3 = us[3]?[i] ?? default, h = new Vector2(Vector3.Dot(w, ea), Vector3.Dot(w, no)) }; }
      var outV = new List<V>(a); var outT = new List<int>(tri.Length + 200); bool hit = false; var poly = new List<V>(); var rest = new List<V>(); var off = new List<V>();
      for (int i = 0; i < tri.Length; i += 3) { V A = a[tri[i]], B = a[tri[i + 1]], C = a[tri[i + 2]]; if (!Near(A.h, B.h, C.h, h.radius)) { outT.Add(tri[i]); outT.Add(tri[i + 1]); outT.Add(tri[i + 2]); continue; }
        poly.Clear(); poly.Add(A); poly.Add(B); poly.Add(C); int v1 = outV.Count, t1 = outT.Count;
        for (int e = 0; e < Hole.N && poly.Count > 2; e++) { Vector2 nrm = Dir2(e); float d = h.radius * Mathf.Cos(Mathf.PI / Hole.N); Split(poly, nrm, d, off, rest); if (off.Count > 2) { int b0 = outV.Count; outV.AddRange(off); for (int k = 2; k < off.Count; k++) { outT.Add(b0); outT.Add(b0 + k - 1); outT.Add(b0 + k); } } var s = poly; poly = rest; rest = s; }
        if (poly.Count > 2) hit = true; else { outV.RemoveRange(v1, outV.Count - v1); outT.RemoveRange(t1, outT.Count - t1); outT.Add(tri[i]); outT.Add(tri[i + 1]); outT.Add(tri[i + 2]); } }
      c.hole = hit; if (!hit) return c;
      m = c.mesh = new Mesh { name = "ELE hole patch" }; m.SetVertices(outV.ConvertAll(x => x.p)); m.SetNormals(outV.ConvertAll(x => x.n)); if (t.Length > 0) m.SetTangents(outV.ConvertAll(x => x.t)); if (col.Length > 0) m.SetColors(outV.ConvertAll(x => (Color)x.c));
      if (us[0] != null) m.SetUVs(0, outV.ConvertAll(x => x.u0)); if (us[1] != null) m.SetUVs(1, outV.ConvertAll(x => x.u1)); if (us[2] != null) m.SetUVs(2, outV.ConvertAll(x => x.u2)); if (us[3] != null) m.SetUVs(3, outV.ConvertAll(x => x.u3)); m.SetTriangles(outT, 0); m.RecalculateBounds();
      c.go.AddComponent<MeshFilter>().sharedMesh = m; c.mr = c.go.AddComponent<MeshRenderer>(); c.mr.sharedMaterial = q.meshRenderer.sharedMaterial; c.mr.shadowCastingMode = q.meshRenderer.shadowCastingMode; c.mr.receiveShadows = q.meshRenderer.receiveShadows; Builds++; LastMs = (float)sw.Elapsed.TotalMilliseconds; return c; }
    static Vector2 Dir2(int e) { float g = (e + .5f) * 2 * Mathf.PI / Hole.N; return new Vector2(Mathf.Cos(g), Mathf.Sin(g)); }
    static bool Near(Vector2 a, Vector2 b, Vector2 c, float r) => Mathf.Min(a.x, Mathf.Min(b.x, c.x)) < r && Mathf.Max(a.x, Mathf.Max(b.x, c.x)) > -r && Mathf.Min(a.y, Mathf.Min(b.y, c.y)) < r && Mathf.Max(a.y, Mathf.Max(b.y, c.y)) > -r;
    static void Split(List<V> poly, Vector2 n, float d, List<V> outer, List<V> inner) { outer.Clear(); inner.Clear(); for (int i = 0; i < poly.Count; i++) { V a = poly[i], b = poly[(i + 1) % poly.Count]; float da = Vector2.Dot(a.h, n) - d, db = Vector2.Dot(b.h, n) - d; if (da >= 0) outer.Add(a); if (da <= 0) inner.Add(a); if (da * db < 0) { var x = V.Mix(a, b, da / (da - db)); outer.Add(x); inner.Add(x); } } }
  }
  /// <summary>Only the hard ground under the silo; the silo's own model is the shaft.</summary>
  public static class Shaft {
    public static GameObject Build(Hole h) { var g = new GameObject("ELE silo floor") { layer = 15 }; var up = (Vector3)h.body.GetSurfaceNVector(h.lat, h.lon); var no = Vector3.ProjectOnPlane(h.body.bodyTransform.up, up).normalized;
      g.transform.SetParent(h.body.pqsController.transform, false); g.transform.position = h.body.GetWorldSurfacePosition(h.lat, h.lon, h.top - h.depth); g.transform.rotation = Quaternion.LookRotation(no, up);
      var c = g.AddComponent<BoxCollider>(); c.size = new Vector3(h.radius * 2, 3, h.radius * 2); c.center = new Vector3(0, -1.5f, 0); h.shaft = g; Pit(g, h); return g; }
    /// <summary>Bare earth inside the hole, seen while the silo sinks into it.</summary>
    static void Pit(GameObject g, Hole h) { var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); float top = h.depth - .05f; int N = Hole.N;
      for (int i = 0; i <= N; i++) { var d = Burrow.Dir(i); for (int k = 0; k < 2; k++) { v.Add(new Vector3(d.x * h.radius, k * top + .01f, d.y * h.radius)); n.Add(new Vector3(-d.x, 0, -d.y)); u.Add(new Vector2(i / 4f, k * 2.6f)); } }
      for (int i = 0; i < N; i++) { int a = i * 2; t.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 }); t.AddRange(new[] { a, a + 2, a + 1, a + 2, a + 3, a + 1 }); }
      int c = v.Count; v.Add(new Vector3(0, .01f, 0)); n.Add(Vector3.up); u.Add(Vector2.zero); for (int i = 0; i <= N; i++) { var d = Burrow.Dir(i); v.Add(new Vector3(d.x * h.radius, .01f, d.y * h.radius)); n.Add(Vector3.up); u.Add(d * 2); if (i > 0) t.AddRange(new[] { c, c + i + 1, c + i, c, c + i, c + i + 1 }); }
      var m = new Mesh { name = "ELE pit" }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds(); var o = new GameObject("ELE pit") { layer = 15 }; o.transform.SetParent(g.transform, false); o.AddComponent<MeshFilter>().sharedMesh = m; var tx = new Texture2D(128, 128, TextureFormat.RGB24, true);
      for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) { float s = Mathf.PerlinNoise(x * .06f, y * .16f) * .5f + Mathf.PerlinNoise(x * .3f + 9, y * .3f) * .3f + Mathf.PerlinNoise(7, y * .09f) * .2f; tx.SetPixel(x, y, Color.Lerp(new Color(.17f, .12f, .08f), new Color(.42f, .32f, .21f), s)); } tx.Apply(); o.AddComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("KSP/Diffuse") ?? Shader.Find("Diffuse")) { mainTexture = tx }; }
  }
}
