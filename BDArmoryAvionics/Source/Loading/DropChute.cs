using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>What one sees of a parachute: a dome of cloth with its lines. It fills, it breathes a little, it falls together on the ground.</summary>
    public class Canopy
    {
        readonly GameObject go; readonly LineRenderer lines; readonly float r; readonly float seed = Random.value * 9; static Mesh dome; static Material cloth, cord;
        public Canopy(float radius)
        {
            r = radius; if (dome == null) dome = Dome(); var sh = Shader.Find("KSP/Diffuse") ?? Shader.Find("Diffuse"); if (cloth == null) cloth = new Material(sh) { color = new Color(.62f, .64f, .47f) }; if (cord == null) cord = new Material(sh) { color = new Color(.62f, .60f, .52f) };
            go = new GameObject("ELE canopy"); go.AddComponent<MeshFilter>().sharedMesh = dome; go.AddComponent<MeshRenderer>().sharedMaterial = cloth; var l = new GameObject("lines"); l.transform.SetParent(go.transform, false); lines = l.AddComponent<LineRenderer>(); lines.sharedMaterial = cord; lines.useWorldSpace = true; lines.startWidth = lines.endWidth = Mathf.Clamp(r * .008f, .008f, .05f); lines.positionCount = 24; go.SetActive(false);
        }
        /// <summary>A half dome with sixteen gores that bulge between the seams, seen from both sides. Radius 1, rim at y 0.</summary>
        static Mesh Dome()
        {
            const int n = 48, m = 8; var v = new List<Vector3>(); var t = new List<int>(); for (int j = 0; j <= m; j++) { float a = Mathf.Lerp(-8, 86, j / (float)m) * Mathf.Deg2Rad; for (int i = 0; i <= n; i++) { float b = i * 2 * Mathf.PI / n, k = 1 - .05f * Mathf.Pow(Mathf.Abs(Mathf.Cos(b * 8)), 6) * Mathf.Cos(a); v.Add(new Vector3(Mathf.Cos(b) * Mathf.Cos(a) * k, Mathf.Sin(a) * .62f, Mathf.Sin(b) * Mathf.Cos(a) * k)); } }
            int c = v.Count; for (int s = 0; s < 2; s++) { if (s == 1) v.AddRange(v.Take(c).ToList()); for (int j = 0; j < m; j++) for (int i = 0; i < n; i++) { int p = s * c + j * (n + 1) + i, q = p + n + 1; if (s == 0) t.AddRange(new[] { p, q, p + 1, p + 1, q, q + 1 }); else t.AddRange(new[] { p, p + 1, q, p + 1, q + 1, q }); } } var o = new Mesh { name = "ELE canopy" }; o.SetVertices(v); o.SetTriangles(t, 0); o.RecalculateNormals(); o.RecalculateBounds(); return o;
        }
        /// <param name="open">0 packed, 1 full.</param> <param name="lean">sideways tilt for a cluster, degrees about the vertical and outward.</param>
        public void Draw(Vector3 load, Vector3 up, Vector3 air, float open, Vector2 lean)
        {
            if (go == null) return; if (open <= .01f) { if (go.activeSelf) go.SetActive(false); return; } if (!go.activeSelf) go.SetActive(true); var axis = air.sqrMagnitude > 1 ? Vector3.Slerp(up, -air.normalized, .85f) : up; var side = Vector3.Cross(axis, Soldier.North(up)).normalized; if (lean.y > 0) axis = Quaternion.AngleAxis(lean.x, axis) * (Quaternion.AngleAxis(lean.y, side) * axis);
            float w = Mathf.Lerp(.12f, 1, open) * (1 + .02f * Mathf.Sin(Time.time * 5 + seed)), h = Mathf.Lerp(1.7f, 1, open); go.transform.position = load + axis * r * 2.1f; go.transform.rotation = Quaternion.FromToRotation(Vector3.up, axis); go.transform.localScale = new Vector3(r * w, r * h, r * w);
            for (int i = 0; i < 12; i++) { float b = i * Mathf.PI / 6; var e = go.transform.TransformPoint(new Vector3(Mathf.Cos(b) * .99f, -.08f, Mathf.Sin(b) * .99f)); lines.SetPosition(i * 2, load); lines.SetPosition(i * 2 + 1, e); }
        }
        public void Gone() { if (go != null) Object.Destroy(go); }
    }

    /// <summary>
    /// A parachute that anything dropped from an aircraft gets by itself: it falls free, the canopies open 91 m (300 ft) over the ground, or higher when it falls too fast for that, and are cast off after landing.
    /// </summary>
    public class DropChute : MonoBehaviour
    {
        public const float OpenAt = 91, Fall = 6; static readonly Dictionary<Vessel, DropChute> all = new(); public static DropChute Of(Vessel v) => v != null && all.TryGetValue(v, out var c) ? c : null;
        public Vessel v; public float open; public bool done; float born, landed; readonly List<Canopy> cloth = new(); float top; Vector3 mid, half; LineRenderer sling;
        public static DropChute On(Vessel v)
        {
            if (v == null) return null; if (all.TryGetValue(v, out var had) && had != null) return had; var d = new GameObject("ELE drop chute").AddComponent<DropChute>(); d.v = v; d.born = Time.time; all[v] = d; float m = (float)v.GetTotalMass(); int n = m > 24 ? 5 : m > 8 ? 3 : 1; float r = Mathf.Clamp(2.6f * Mathf.Sqrt(m / n), 1.8f, 11); for (int i = 0; i < n; i++) d.cloth.Add(new Canopy(r));
            d.Measure(); return d;
        }
        /// <summary>Metres over the ground or the sea.</summary>
        public static float Height(Vector3 p) { var b = FlightGlobals.currentMainBody; b.GetLatLonAlt(p, out double la, out double lo, out double al); return (float)(al - System.Math.Max(b.ocean ? 0 : -1e9, b.TerrainAltitude(la, lo))); }
        /// <summary>From how high it has to open so that it is slow before it is down.</summary>
        public static float Needs(float down) => Mathf.Max(OpenAt, down * 1.1f + down * down / 50);
        void FixedUpdate()
        {
            if (v == null || v.state == Vessel.State.DEAD) { Destroy(gameObject); return; } if (v.packed || !v.loaded || done) return; Vector3 up = v.upAxis, w = v.srf_velocity; float dt = Time.fixedDeltaTime, h = Height(v.CoM);
            if (v.LandedOrSplashed && Time.time - born > 2 && v.srfSpeed < 2) { landed += dt; open = Mathf.MoveTowards(open, .15f, dt * .5f); if (landed > 2.5f) { done = true; foreach (var c in cloth) c.Gone(); Destroy(gameObject, .1f); } return; } landed = 0;
            if (open <= 0 && Time.time - born > 1.2f && h < Needs(-Vector3.Dot(w, up))) open = .01f; if (open <= 0) return; open = Mathf.MoveTowards(open, 1, dt / 1.3f);
            float g = (float)v.graviticAcceleration.magnitude; if (g < 1) g = 9.8f; var a = -w.normalized * Mathf.Min(g * w.sqrMagnitude / (Fall * Fall) * open * open, 42); v.IgnoreGForces(2); var tilt = Vector3.Cross(Top(), up); foreach (var p in v.parts) if (p.rb != null) p.rb.AddForce(a, ForceMode.Acceleration);
            var root = v.rootPart.rb; if (root == null) return; Vector3 spin = tilt * 1.6f * open; foreach (var p in v.parts) if (p.rb != null) { var s = Vector3.Lerp(p.rb.angularVelocity, spin, dt * 3 * open); p.rb.velocity += Vector3.Cross(s - p.rb.angularVelocity, p.rb.worldCenterOfMass - v.CoM); p.rb.angularVelocity = s; }
            // the ground is only solid near the player; farther off the load is set down and left standing
            if (h < 3 && FlightGlobals.ActiveVessel != null && (v.CoM - FlightGlobals.ActiveVessel.CoM).magnitude > 2600 && !Physics.Raycast(v.CoM, -up, 12, 1 << 15)) { v.vesselRanges.landed.unpack = 2000; v.vesselRanges.landed.pack = 2300; v.Landed = true; v.SetWorldVelocity(Vector3d.zero); v.GoOnRails(); done = true; foreach (var c in cloth) c.Gone(); Destroy(gameObject, .1f); }
        }
        /// <summary>How big the load is, seen from its root, so that the straps go to its corners.</summary>
        void Measure()
        {
            var t = v.rootPart.transform; Bounds b = default; bool any = false; foreach (var p in v.parts) foreach (var c in p.GetComponentsInChildren<Collider>()) { if (!c.enabled || c.GetType().Name == "WheelCollider" || c.isTrigger) continue; var q = c.bounds; for (int i = 0; i < 8; i++) { var w = t.InverseTransformPoint(q.center + Vector3.Scale(q.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))); if (!any) { b = new Bounds(w, Vector3.zero); any = true; } else b.Encapsulate(w); } }
            mid = b.center; half = b.extents * .8f; var up = Top(); var a = axis; float h = Mathf.Abs(Vector3.Dot(half, a)); top = h + Mathf.Max(1.2f, (half - Vector3.Scale(half, new Vector3(Mathf.Abs(a.x), Mathf.Abs(a.y), Mathf.Abs(a.z)))).magnitude);
            sling = gameObject.AddComponent<LineRenderer>(); sling.sharedMaterial = new Material(Shader.Find("KSP/Diffuse") ?? Shader.Find("Diffuse")) { color = new Color(.62f, .60f, .52f) }; sling.startWidth = sling.endWidth = .05f; sling.positionCount = 8; sling.enabled = false;
        }
        Vector3 Eye => v.rootPart.transform.TransformPoint(mid) + Top() * top;
        /// <summary>Which way is up on this craft: the axis of its root that pointed nearest to the sky when it was let go.</summary>
        Vector3 Top() { var t = v.rootPart.transform; if (axis == Vector3.zero) { float best = -2; foreach (var a in new[] { Vector3.up, Vector3.down, Vector3.forward, Vector3.back, Vector3.left, Vector3.right }) { float d = Vector3.Dot(t.TransformDirection(a), v.upAxis); if (d > best) { best = d; axis = a; } } } return t.TransformDirection(axis); }
        Vector3 axis;
        void LateUpdate() { if (v == null || done) return; if (axis == Vector3.zero) Top(); var up = (Vector3)v.upAxis; var at = Eye; sling.enabled = open > .02f; if (sling.enabled) { var t = v.rootPart.transform; Vector3 a = axis, f = Mathf.Abs(a.y) > .5f ? Vector3.forward : Vector3.up, r = Vector3.Cross(a, f); for (int i = 0; i < 4; i++) { sling.SetPosition(i * 2, at); sling.SetPosition(i * 2 + 1, t.TransformPoint(mid + Vector3.Scale(half, a * .6f + f * ((i & 1) * 2 - 1) + r * ((i & 2) - 1)))); } } for (int i = 0; i < cloth.Count; i++) cloth[i].Draw(at, up, v.srf_velocity, open, cloth.Count == 1 ? Vector2.zero : new Vector2(i * 360f / cloth.Count, 24)); }
        void OnDestroy() { foreach (var c in cloth) c.Gone(); if (v is not null) all.Remove(v); }
    }

    /// <summary>One soldier in the air: out of the door, a short free fall, then the canopy.</summary>
    public class Jumper
    {
        public Soldier s; public float wait, open; public Vector3 speed; public bool down; float out0, land; Canopy cloth; public bool Out => wait <= 0;
        public void Step(float dt, Vector3 up, ModuleELESquadBay bay)
        {
            if (down) { land += dt; open = Mathf.MoveTowards(open, 0, dt * .7f); if (land > 1.6f && cloth != null) { cloth.Gone(); cloth = null; } return; }
            if (wait > 0) { wait -= dt; s.inside = true; if (bay == null || bay.vessel == null || bay.part.rb == null) { if (out0 == 0) wait = 0; } else { s.at = Spot.Of(bay.Hatch); speed = (Vector3)bay.vessel.srf_velocity + bay.Aft * 3; s.yaw = s.wantYaw = Vector3.SignedAngle(Soldier.North(up), bay.Aft, up); } if (wait > 0) return; s.inside = false; out0 = Time.time; }
            var p = Spot.At(s.at); float h = DropChute.Height(p), fall = -Vector3.Dot(speed, up); if (open <= 0 && Time.time - out0 > 1 && h < DropChute.Needs(fall)) open = .01f; if (open > 0) open = Mathf.MoveTowards(open, 1, dt / 1.1f);
            float limit = Mathf.Lerp(52, 4.6f, Mathf.Sqrt(open)), drag = Mathf.Min(9.8f * speed.sqrMagnitude / (limit * limit), 55); speed += (-up * 9.8f - speed.normalized * drag) * dt; p += speed * dt; s.act = open < .4f ? Soldier.Do.Prone : Soldier.Do.Ready; s.speed = 0; if (DropChute.Height(p) <= .02f) { if (Spot.Floor(p, up, out var q)) p = q; down = true; s.act = Soldier.Do.Kneel; speed = Vector3.zero; } s.at = s.goal = Spot.Of(p);
        }
        public void Draw(Vector3 up) { if (!Out) return; cloth ??= new Canopy(1.35f); cloth.Draw(Spot.At(s.at) + up * .55f, up, speed, open, Vector2.zero); }
        public void Gone() { cloth?.Gone(); cloth = null; }
    }
}
