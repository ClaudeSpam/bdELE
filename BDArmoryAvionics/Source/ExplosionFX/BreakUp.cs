using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// A craft made of one part used to be gone in one flash. When a big part blows up it now breaks into 10 to 100 large pieces, cut out of the very
    /// mesh it had (paint, holes and burns included). They keep the speed and tumble; the biggest few trail fire and burn on where they land. The total is capped. Looks only: they hurt nobody.
    /// </summary>
    public class BreakUp : MonoBehaviour
    {
        const float Smallest = 5f, Biggest = 500f; const int Most = 160, Burning = 6, MostTriangles = 160000;
        public static readonly List<BreakUp> Live = new();
        static readonly HashSet<int> done = new();
        Rigidbody rb; float reach, drag, size, debt, heat, lie, look; double born; bool hot; readonly List<Object> mine = new(); bool down;

        class Slab { public readonly List<Vector3> v = new(), n = new(); public readonly List<Vector4> t = new(); public readonly List<Vector2> uv = new(); public readonly List<Color> c = new(); public readonly Dictionary<Material, List<int>> tri = new(); public readonly Dictionary<int, int> map = new(); public Bounds box; }

        /// <summary>Where the pieces are: points spread evenly over the skin. A triangle belongs to the nearest one, which gives large pieces with ragged edges.</summary>
        static Vector3[] Seeds(List<Vector3> skin, int n, System.Random rnd)
        {
            int step = Mathf.Max(1, skin.Count / 1500); var p = new List<Vector3>(); for (int i = 0; i < skin.Count; i += step) p.Add(skin[i]); var far = new float[p.Count]; for (int i = 0; i < far.Length; i++) far[i] = float.MaxValue; var s = new List<Vector3>(); int at = rnd.Next(p.Count);
            while (s.Count < n && s.Count < p.Count) { var q = p[at]; s.Add(q); at = 0; for (int i = 0; i < p.Count; i++) { float d = (p[i] - q).sqrMagnitude; if (d < far[i]) far[i] = d; if (far[i] > far[at]) at = i; } if (far[at] < .04f) break; } return s.ToArray();
        }

        /// <summary>A hull plate of a ship can be one triangle 60 m long, which tears into a spike. Long edges are halved until they are short, so a piece has a ragged edge and not a needle.</summary>
        static void Split(ref Vector3[] v, ref Vector3[] n, ref Vector4[] t, ref Vector2[] uv, ref Color[] c, ref int[] tr, float most, ref int extra)
        {
            float far = most * most; bool any = false; for (int i = 0; i + 2 < tr.Length && !any; i += 3) any = (v[tr[i]] - v[tr[i + 1]]).sqrMagnitude > far || (v[tr[i + 1]] - v[tr[i + 2]]).sqrMagnitude > far || (v[tr[i + 2]] - v[tr[i]]).sqrMagnitude > far; if (!any) return;
            bool hn = n.Length == v.Length, ht = t.Length == v.Length, hu = uv.Length == v.Length, hc = c.Length == v.Length; var lv = new List<Vector3>(v); var ln = new List<Vector3>(n); var lt = new List<Vector4>(t); var lu = new List<Vector2>(uv); var lc = new List<Color>(c); var res = new List<int>(tr.Length * 2); var mids = new Dictionary<long, int>(); var todo = new Stack<(int a, int b, int c)>();
            for (int i = 0; i + 2 < tr.Length; i += 3)
            {
                todo.Push((tr[i], tr[i + 1], tr[i + 2]));
                while (todo.Count > 0)
                {
                    var (a, b, d) = todo.Pop(); float ab = (lv[a] - lv[b]).sqrMagnitude, bd = (lv[b] - lv[d]).sqrMagnitude, da = (lv[d] - lv[a]).sqrMagnitude; if (extra <= 0 || ab <= far && bd <= far && da <= far) { res.Add(a); res.Add(b); res.Add(d); continue; }
                    if (bd >= ab && bd >= da) (a, b, d) = (b, d, a); else if (da >= ab && da >= bd) (a, b, d) = (d, a, b);      // the longest edge is a to b now, the way round is kept
                    long key = a < b ? (long)a << 32 | (uint)b : (long)b << 32 | (uint)a; if (!mids.TryGetValue(key, out int m)) { mids[key] = m = lv.Count; lv.Add((lv[a] + lv[b]) * .5f); if (hn) ln.Add((ln[a] + ln[b]).normalized); if (ht) { var q = (lt[a] + lt[b]) * .5f; q.w = lt[a].w; lt.Add(q); } if (hu) lu.Add((lu[a] + lu[b]) * .5f); if (hc) lc.Add((lc[a] + lc[b]) * .5f); }
                    extra--; todo.Push((a, m, d)); todo.Push((m, b, d));
                }
            }
            v = lv.ToArray(); n = ln.ToArray(); t = lt.ToArray(); uv = lu.ToArray(); c = lc.ToArray(); tr = res.ToArray();
        }

        public static void Break(Part part)
        {
            if (!AvionicsSettings.BattleFX || !HighLogic.LoadedSceneIsFlight || part == null || part.packed || part.Rigidbody == null || part.vessel == null || part.isKerbalEVA() || !done.Add(part.GetInstanceID())) return;
            if ((part.transform.position - FlightGlobals.ActiveVessel.transform.position).sqrMagnitude > 8000f * 8000f) return;
            var from = new List<(Mesh m, Material[] mats, Matrix4x4 to)>(); var inv = part.transform.worldToLocalMatrix; Bounds all = default; long total = 0;
            foreach (var f in part.FindModelComponents<MeshFilter>())
            {
                if (f == null || !f.gameObject.activeInHierarchy || f.sharedMesh == null || !f.sharedMesh.isReadable || f.GetComponentInParent<Part>() != part) continue; var r = f.GetComponent<MeshRenderer>(); if (r == null || !r.enabled) continue;
                var mats = r.sharedMaterials; if (mats.Length == 0 || mats[0] == null || mats[0].renderQueue >= 2450) continue; var m = f.sharedMesh; var to = inv * f.transform.localToWorldMatrix; var b = m.bounds;
                for (int i = 0; i < 8; i++) { var p = to.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))); if (from.Count == 0 && i == 0) all = new Bounds(p, Vector3.zero); else all.Encapsulate(p); }
                from.Add((m, mats, to)); for (int s = 0; s < m.subMeshCount; s++) total += m.GetIndexCount(s) / 3;
            }
            float big = Mathf.Max(all.size.x, all.size.y, all.size.z); if (from.Count == 0 || big < Smallest || big > Biggest) return;
            if (total > MostTriangles)      // the largest shapes first, until the budget is used; a small thing is left out before a piece of hull is
            {
                var kept = new List<(Mesh m, Material[] mats, Matrix4x4 to)>(); long sum = 0; foreach (var q in from.OrderByDescending(q => Vector3.Scale(q.m.bounds.size, q.to.lossyScale).sqrMagnitude)) { long k = 0; for (int i = 0; i < q.m.subMeshCount; i++) k += q.m.GetIndexCount(i) / 3; if (kept.Count > 0 && sum + k > MostTriangles) continue; kept.Add(q); sum += k; } from = kept;
            }

            var clock = System.Diagnostics.Stopwatch.StartNew(); int count = Mathf.RoundToInt(Mathf.Clamp(big * 2.2f * AvionicsSettings.ExplosionQuality switch { 0 => .7f, 1 => .85f, 2 => 1f, _ => 1.2f }, 10, 100)); var rnd = new System.Random(part.GetInstanceID());
            var skin0 = new List<Vector3>(); foreach (var (m, mats, to) in from) { var v = m.vertices; for (int i = 0; i < v.Length; i += 3) skin0.Add(to.MultiplyPoint3x4(v[i])); } if (skin0.Count < 30) return;
            float cell = big / 150; var known = new Dictionary<Vector3Int, int>(); bool large = big > 45; int extra = MostTriangles; var seeds = Seeds(skin0, count, rnd); count = seeds.Length; var weight = new float[count]; for (int i = 0; i < count; i++) weight[i] = .7f + .7f * (float)rnd.NextDouble();       // some pieces come out much larger than others
            var slabs = new Slab[count]; for (int i = 0; i < count; i++) slabs[i] = new Slab(); var skins = new Dictionary<Material, Material>();
            foreach (var (m, mats, to) in from)
            {
                foreach (var s in slabs) s.map.Clear(); var v = m.vertices; var n = m.normals; var t = m.tangents; var uv = m.uv; var c = m.colors; var nt = to.inverse.transpose; bool flip = to.determinant < 0; for (int i = 0; i < v.Length; i++) v[i] = to.MultiplyPoint3x4(v[i]);
                for (int sub = 0; sub < m.subMeshCount; sub++)
                {
                    var mat = mats[Mathf.Min(sub, mats.Length - 1)]; if (mat == null || mat.renderQueue >= 2450) continue; var tr = m.GetTriangles(sub); if (large) Split(ref v, ref n, ref t, ref uv, ref c, ref tr, Mathf.Max(big / 55, 1f), ref extra);
                    for (int i = 0; i + 2 < tr.Length; i += 3)
                    {
                        var mid = (v[tr[i]] + v[tr[i + 1]] + v[tr[i + 2]]) / 3; int own = 0; float near = float.MaxValue; var at0 = large ? Vector3Int.RoundToInt(mid / cell) : default; if (large && known.TryGetValue(at0, out int seen)) own = seen; else { if (large) mid = (Vector3)at0 * cell; for (int k = 0; k < count; k++) { float x = mid.x - seeds[k].x, y = mid.y - seeds[k].y, z = mid.z - seeds[k].z, d = (x * x + y * y + z * z) * weight[k]; if (d < near) { near = d; own = k; } } if (large) known[at0] = own; } var s = slabs[own]; if (!s.tri.TryGetValue(mat, out var l)) s.tri[mat] = l = new List<int>();
                        for (int k = 0; k < 3; k++)
                        {
                            int o = tr[i + (flip && k > 0 ? 3 - k : k)]; if (!s.map.TryGetValue(o, out int at))
                            {
                                at = s.v.Count; s.map[o] = at; if (at == 0) s.box = new Bounds(v[o], Vector3.zero); else s.box.Encapsulate(v[o]); s.v.Add(v[o]); s.n.Add(n.Length == v.Length ? nt.MultiplyVector(n[o]).normalized : Vector3.up);
                                if (t.Length == v.Length) { var q = to.MultiplyVector(t[o]).normalized; s.t.Add(new Vector4(q.x, q.y, q.z, t[o].w)); } else s.t.Add(new Vector4(1, 0, 0, 1)); s.uv.Add(uv.Length == v.Length ? uv[o] : Vector2.zero); s.c.Add(c.Length == v.Length ? c[o] : Color.white);
                            }
                            l.Add(at);
                        }
                    }
                }
            }
            if (large) total += MostTriangles - extra; int whole = slabs.Sum(s => s.v.Count); if (whole == 0) return; var soot = new Material(Shader.Find("KSP/Diffuse") ?? Shader.Find("Diffuse")) { color = new Color(.05f, .045f, .04f) }; var born = new List<BreakUp>(); var rig = part.Rigidbody;
            slabs = slabs.OrderByDescending(q => q.box.size.sqrMagnitude).ToArray();
            for (int i = 0; i < count; i++)
            {
                var s = slabs[i]; if (s.v.Count < 6 || s.box.size.magnitude < .35f) continue; bool burns = born.Count < Burning; float thin = Mathf.Min(s.box.size.x, s.box.size.y, s.box.size.z) / s.box.size.magnitude; Vector3 mid = s.box.center; var g = new GameObject("ELE wreck piece"); g.transform.SetPositionAndRotation(part.transform.TransformPoint(mid), part.transform.rotation);
                for (int k = 0; k < s.v.Count; k++) s.v[k] -= mid; var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.SetVertices(s.v); mesh.SetNormals(s.n); mesh.SetTangents(s.t); mesh.SetUVs(0, s.uv); mesh.SetColors(s.c); mesh.subMeshCount = s.tri.Count + 1;
                var look = new List<Material>(); var back = new List<int>(); int at = 0; foreach (var q in s.tri) { mesh.SetTriangles(q.Value, at++); if (!skins.TryGetValue(q.Key, out var skin)) { skins[q.Key] = skin = new Material(q.Key); if (skin.HasProperty("_Color")) { var col = skin.color; skin.color = new Color(col.r * .6f, col.g * .58f, col.b * .56f, col.a); } } look.Add(skin); for (int k = 0; k + 2 < q.Value.Count; k += 3) { back.Add(q.Value[k]); back.Add(q.Value[k + 2]); back.Add(q.Value[k + 1]); } }
                mesh.SetTriangles(back, at); look.Add(soot); mesh.RecalculateBounds(); g.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterials = look.ToArray(); if (i > 14) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;       // you look into a burnt inside where it tore
                g.AddComponent<BoxCollider>().size = Vector3.Max(s.box.size * .75f, Vector3.one * .2f); g.layer = LayerMask.NameToLayer("PhysicalObjects");
                var body = g.AddComponent<Rigidbody>(); body.mass = .02f; body.useGravity = false; body.maxAngularVelocity = 8; body.maxDepenetrationVelocity = 3; Vector3 away = part.transform.TransformDirection((mid - all.center).normalized);
                body.velocity = rig.velocity + Vector3.Cross(rig.angularVelocity, g.transform.position - rig.worldCenterOfMass) + away * Random.Range(3f, 14f) + (Vector3)part.vessel.upAxis * Random.Range(0f, 4f); float slow = Mathf.Clamp01(7f / s.box.size.magnitude); body.angularVelocity = rig.angularVelocity + Random.onUnitSphere * Random.Range(.6f, i < 5 ? 2f : 6f) * slow;       // a piece of ship turns slowly
                var po = g.AddComponent<physicalObject>(); po.rb = body; po.maxDistance = 10000; po.origDrag = 0; var w = g.AddComponent<BreakUp>(); w.rb = body; w.drag = Mathf.Lerp(.003f, .0006f, thin * 3) * Random.Range(.8f, 1.3f); w.reach = s.box.size.magnitude * .5f; w.size = Mathf.Clamp(s.box.size.magnitude * .16f, .6f, large ? 5f : 2.4f); w.heat = burns ? Random.Range(.75f, 1.2f) : 0; w.hot = burns; w.born = Planetarium.GetUniversalTime(); w.mine.Add(mesh); born.Add(w); Live.Add(w);
            }
            if (born.Count == 0) { Destroy(soot); return; }
            born[0].mine.Add(soot); foreach (var s in skins.Values) born[0].mine.Add(s); shared[born[0]] = born; for (int i = 0; i < born.Count; i++) for (int k = i + 1; k < born.Count; k++) Physics.IgnoreCollision(born[i].GetComponent<Collider>(), born[k].GetComponent<Collider>(), true);
            while (Live.Count > Most) { var o = Live[0]; Live.RemoveAt(0); if (o != null) Destroy(o.gameObject); }
            Debug.Log($"[BDArmoryAvionics]: {part.partInfo?.name} broke into {born.Count} pieces, {total} triangles, {clock.Elapsed.TotalMilliseconds:0} ms");
        }
        static readonly Dictionary<BreakUp, List<BreakUp>> shared = new();      // the paint goes when the last section of a craft has gone

        void FixedUpdate()
        {
            if (rb == null || FlightGlobals.currentMainBody == null) return; if (rb.isKinematic) { if (Planetarium.GetUniversalTime() - born > (hot ? 1f : .4f) * WorldKeeper.WreckSeconds) Destroy(gameObject); return; } var b = FlightGlobals.currentMainBody; Vector3 p = rb.position; double alt = b.GetAltitude(p); Vector3 v = rb.velocity + Krakensbane.GetFrameVelocityV3f(); float air = Mathf.Clamp01((float)(FlightGlobals.getStaticPressure(p) / 101.325));
            rb.AddForce(-v * Mathf.Min(drag * air * v.magnitude, 5f), ForceMode.Acceleration);
            if (b.ocean && alt < reach * .3 && alt < 60 && b.TerrainAltitude(b.GetLatitude(p), b.GetLongitude(p), true) < -2) { float wet = Mathf.Clamp01((float)(reach * .3 - alt) / Mathf.Max(1, reach)); rb.AddForce(-v * wet * 1.6f + (Vector3)FlightGlobals.getUpAxis(b, p) * wet * 8.6f, ForceMode.Acceleration); rb.angularVelocity *= 1 - wet * Time.fixedDeltaTime; if (alt < 0) { Burn(); heat = 0; } }      // it wallows, then goes under
             if (Time.time > look) { look = Time.time + .15f; double ground = b.TerrainAltitude(b.GetLatitude(p), b.GetLongitude(p), true); if (b.ocean && ground < -2 && alt < -4 - reach) { Destroy(gameObject); return; } if (alt < ground - .3) { Vector3 up = FlightGlobals.getUpAxis(b, p); transform.position = p + up * (float)(ground - alt + .3); rb.isKinematic = true; lie = 99; Burn(); return; } }      // far from the player the ground has nothing to bump into
            lie = v.sqrMagnitude < 1 ? lie + Time.fixedDeltaTime : 0; if (Planetarium.GetUniversalTime() - born > (hot ? 1f : .4f) * WorldKeeper.WreckSeconds) Destroy(gameObject);
        }
        void Burn() { if (down) return; down = true; if (hot && FlightGlobals.getAltitudeAtPos(transform.position) > 1) Persistent.AddFire(transform.position, size * 1.5f, 45); }
        void OnCollisionEnter(Collision c) { if (c.rigidbody != null) { Physics.IgnoreCollision(GetComponent<Collider>(), c.collider, true); return; } if (down || c.collider == null || c.gameObject.layer != 15) return; Burn(); }
        void LateUpdate() { if (rb == null || lie > 2) return; heat -= Time.deltaTime * .012f; if (heat > .1f) BattleFX.Trail(transform.position, rb.velocity + Krakensbane.GetFrameVelocityV3f(), heat, size, ref debt); }
        void OnDestroy()
        {
            Live.Remove(this); foreach (var k in shared.Keys.ToList()) { var l = shared[k]; if (!l.Contains(this)) continue; l.Remove(this); if (k == this) { if (l.Count > 0) { shared.Remove(k); var next = l[0]; for (int i = mine.Count - 1; i > 0; i--) { next.mine.Add(mine[i]); mine.RemoveAt(i); } shared[next] = l; } else shared.Remove(k); } }
            foreach (var o in mine) if (o != null) Destroy(o);
        }

        [HarmonyPatch]
        static class Patch_Explode
        {
            static IEnumerable<MethodBase> TargetMethods() => AccessTools.GetDeclaredMethods(typeof(Part)).Where(m => m.Name == "explode");
            static void Prefix(Part __instance) { try { Break(__instance); } catch (System.Exception e) { Debug.LogWarning("[BDArmoryAvionics]: break-up: " + e); } }
        }
    }
}
