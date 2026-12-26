using System.Collections.Generic;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// A whole tracked running gear in one part: a sprung ray per road wheel, a moving belt on each side that grips the ground,
    /// and track links laid round the wheels. The part points along +Y with its top towards -Z.
    /// </summary>
    public class ModuleELETracks : PartModule
    {
        [KSPField] public float groundOffset = 0.9f;    // part origin to ground when resting
        [KSPField] public float wheelRadius = 0.355f;   // hub to ground, track included
        [KSPField] public float beltRadius = 0.33f;     // hub to the middle of a link
        [KSPField] public float endRadius = 0.25f;       // the same for idler and sprocket
        [KSPField] public float sag = 0.10f, bump = 0.14f;  // spring travel below and above the resting height
        [KSPField] public float maxSpeed = 20f, maxReverse = 8f, accel = 5.5f;
        [KSPField] public float turnRate = 48f;         // degrees a second
        [KSPField] public float sideLimit = 4.5f;       // m/s2 in a turn
        [KSPField] public float gripAlong = 1.0f, gripAcross = 0.65f;
        [KSPField] public int links = 88;
        /// <summary>Wheels instead of tracks: it steers with its front wheels like a truck. steerFrom is how far forward a wheel must sit to steer.</summary>
        [KSPField] public bool wheeled;
        [KSPField] public float steerMax = 32f, steerFrom = 0f;
        float lock_;                                     // steering angle now, + is left
        [KSPField(guiActive = true, guiName = "Tracks", guiFormat = "F0", guiUnits = " km/h")] public float speedo;
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Top speed", guiUnits = " km/h"), UI_FloatRange(minValue = 10f, maxValue = 90f, stepIncrement = 5f)] public float limit = 70f;

        class Wheel { public Transform t; public Quaternion rest; public Vector3 home; public float radius, ride, turn; public bool left, road; public Vector3 grip; public bool down; }
        class Belt { public bool left; public float v, run; public readonly List<Wheel> wheels = new(); public Mesh mesh; public Renderer renderer; public Vector3[] pos, nrm; public float drawn = float.NaN; }
        readonly Belt[] belts = { new Belt { left = true }, new Belt() };
        readonly RaycastHit[] hits = new RaycastHit[24];
        Renderer linkSource; Vector3[] lp, ln; bool contact;
        Transform model;
        const int Ground = (1 << 0) | (1 << 15) | (1 << 19);

        /// <summary>For tests.</summary>
        public int WheelsDown { get { int n = 0; foreach (var b in belts) foreach (var w in b.wheels) if (w.down) n++; return n; } }

        Vector3 Up => -part.transform.forward;
        Vector3 Ahead => part.transform.up;

        public override void OnStart(StartState state)
        {
            model = part.transform.Find("model") ?? part.transform;
            foreach (var b in belts)
            {
                string s = b.left ? "L" : "R";
                Add(b, "idler" + s, false); for (int i = 0; i < 12; i++) Add(b, "road" + s + i, true); Add(b, "sprocket" + s, false);
            }
            var link = part.FindModelTransform("link");
            if (link != null && belts[0].wheels.Count > 3)
            {
                var mesh = link.GetComponent<MeshFilter>().sharedMesh; linkSource = link.GetComponent<Renderer>();
                lp = mesh.vertices; ln = mesh.normals; foreach (var b in belts) MakeBelt(b, mesh); linkSource.enabled = false;
            }
            foreach (var b in belts) Lay(b);
        }

        void Add(Belt b, string name, bool road)
        {
            var t = part.FindModelTransform(name); if (t == null) return;
            b.wheels.Add(new Wheel { t = t, rest = t.localRotation, home = part.transform.InverseTransformPoint(t.position), left = b.left, road = road, radius = road ? beltRadius : endRadius });
        }

        void MakeBelt(Belt b, Mesh src)
        {
            var go = new GameObject("ELE_Belt") { layer = linkSource.gameObject.layer };
            go.transform.SetParent(part.transform, false);
            int n = lp.Length; var tri = src.triangles; var uv = src.uv; var tan = src.tangents;
            var T = new int[tri.Length * links]; var U = new Vector2[n * links]; var G = new Vector4[n * links]; b.pos = new Vector3[n * links]; b.nrm = new Vector3[n * links];
            for (int k = 0; k < links; k++)
            {
                for (int i = 0; i < tri.Length; i++) T[k * tri.Length + i] = tri[i] + k * n;
                for (int i = 0; i < n; i++) { U[k * n + i] = uv[i]; G[k * n + i] = tan.Length == n ? tan[i] : new Vector4(1, 0, 0, 1); }
            }
            b.mesh = new Mesh { name = "ELE_Belt" }; b.mesh.MarkDynamic(); b.mesh.vertices = b.pos; b.mesh.uv = U; b.mesh.normals = b.nrm; b.mesh.tangents = G; b.mesh.triangles = T;
            b.mesh.bounds = new Bounds(new Vector3(0, 0, .4f), new Vector3(5, 11, 3));
            go.AddComponent<MeshFilter>().sharedMesh = b.mesh; b.renderer = go.AddComponent<MeshRenderer>(); b.renderer.sharedMaterial = linkSource.sharedMaterial;
        }
        void OnDestroy() { foreach (var b in belts) if (b.mesh != null) Destroy(b.mesh); }

        // ---- driving ----
        public void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || part.rb == null || belts[0].wheels.Count < 2) return;
            if (vessel.packed) { foreach (var b in belts) { b.v = 0f; foreach (var w in b.wheels) w.grip = Vector3.zero; } return; }
            float dt = Time.fixedDeltaTime; Vector3 up = Up, ahead = Ahead;
            var engine = part.FindModuleImplementing<ModuleELETruck>();
            bool live = vessel.IsControllable && (engine == null || engine.running), brake = vessel.ActionGroups[KSPActionGroup.Brakes];
            var c = vessel.ctrlState;
            float gas = live ? Mathf.Clamp(c.wheelThrottle + c.wheelThrottleTrim, -1f, 1f) : 0f, steer = live ? Mathf.Clamp(c.wheelSteer + c.wheelSteerTrim, -1f, 1f) : 0f;
            float v = Vector3.Dot(part.rb.velocity + (Vector3)Krakensbane.GetFrameVelocity() - Carrier(), ahead); speedo = v * 3.6f;
            float half = Mathf.Abs(belts[1].wheels[0].home.x), top = Mathf.Min(maxSpeed, limit / 3.6f);
            float turn = steer * Mathf.Min(turnRate * Mathf.Deg2Rad, sideLimit / Mathf.Max(1f, Mathf.Abs(v)));     // + is left
            float want = brake ? 0f : gas * (gas > 0f ? top : maxReverse);
            float pull = brake ? 9f : Mathf.Abs(gas) < .02f ? 2.5f : want * v < 0f ? 7f : Mathf.Max(.6f, accel * (1f - Mathf.Pow(Mathf.Clamp01(Mathf.Abs(v) / top), 2f)));
            // both belts share one engine speed; steering adds and takes away the same amount
            drive = Mathf.MoveTowards(drive, want, pull * dt);
            if (Mathf.Abs(drive - v) > 3f) drive = v + Mathf.Sign(drive - v) * 3f;
            if (wheeled)
            {
                Span(); float grip = Mathf.Atan(sideLimit * reachF / Mathf.Max(1f, v * v)) * Mathf.Rad2Deg;                              // no more lock than the tyres can hold at this speed
                lock_ = Mathf.MoveTowards(lock_, steer * Mathf.Min(steerMax, grip), 70f * dt);
            }
            slew = wheeled ? Mathf.Tan(lock_ * Mathf.Deg2Rad) / reachF * v * half : Mathf.MoveTowards(slew, brake && Mathf.Abs(v) < .5f ? 0f : turn * half * 1.35f, 5f * dt);
            int down = 0; int count = 0; foreach (var b in belts) foreach (var w in b.wheels) if (w.road) count++;
            float each = (float)(vessel.totalMass * vessel.gravityMultiplier) / count + .001f, k = each * 9.81f / sag, damp = 2f * .42f * Mathf.Sqrt(k * each);
            float gk = each * 9.81f / .03f, gd = 1.1f * Mathf.Sqrt(gk * each);
            foreach (var b in belts)
            {
                b.v = drive + (b.left ? -slew : slew); b.run += b.v * dt;
                foreach (var w in b.wheels)
                {
                    if (!w.road) continue;
                    Vector3 from = part.transform.TransformPoint(w.home) + up * bump; float reach = bump + sag + wheelRadius;
                    w.down = Find(from, -up, reach, out var hit);
                    if (!w.down) { w.ride = Mathf.MoveTowards(w.ride, -sag, 1.5f * dt); w.grip = Vector3.zero; continue; }
                    down++;
                    float squash = reach - hit.distance; w.ride = Mathf.Clamp(squash - sag, -sag, bump);
                    var body = hit.rigidbody; Vector3 vel = part.rb.GetPointVelocity(hit.point) - (body != null ? body.GetPointVelocity(hit.point) : hit.collider.gameObject.layer == 15 || body == null ? -(Vector3)Krakensbane.GetFrameVelocity() : Vector3.zero);
                    float load = k * squash - damp * Vector3.Dot(vel, up); if (squash > sag + bump * .85f) load += k * 5f * (squash - sag - bump * .85f);
                    load = Mathf.Clamp(load, 0f, each * 9.81f * 8f);
                    Vector3 n = hit.normal; if (Vector3.Dot(n, up) < .3f) n = up;
                    Vector3 f = Vector3.ProjectOnPlane(wheeled ? Quaternion.AngleAxis(-Lock(w), up) * ahead : ahead, n).normalized, side = Vector3.Cross(n, f);
                    Vector3 slip = Vector3.ProjectOnPlane(vel, n) - f * b.v;
                    w.grip = Vector3.ProjectOnPlane(w.grip, n) + slip * dt;
                    Vector3 push = -(w.grip * gk + slip * gd);
                    float a = Vector3.Dot(push, f), s = Vector3.Dot(push, side), use = Mathf.Sqrt(Sq(a / gripAlong) + Sq(s / gripAcross)) / Mathf.Max(load, .001f);
                    if (use > 1f) { a /= use; s /= use; w.grip = -(f * a + side * s) / gk; }        // sliding: the spring stays at its limit
                    Vector3 force = up * load;
                    part.rb.AddForceAtPosition(force + f * a, hit.point); part.rb.AddForceAtPosition(side * s, hit.point + up * .35f);     // sideways pull acts higher up, so it leans less
                    if (body != null && !body.isKinematic) body.AddForceAtPosition(-(force + f * a + side * s), hit.point);
                }
            }
            Touch(down > 0);
        }
        float drive, slew, reachF, pivot;
        /// <summary>The back wheels stay straight; the turn is round a point level with their middle.</summary>
        void Span()
        {
            if (reachF > 0f) return; float front = float.MinValue, back = 0f; int n = 0;
            foreach (var w in belts[1].wheels) if (w.road) { if (w.home.y > steerFrom) front = Mathf.Max(front, w.home.y); else { back += w.home.y; n++; } }
            pivot = n > 0 ? back / n : 0f; reachF = Mathf.Max(1f, front - pivot);
        }
        float Lock(Wheel w) => w.home.y > steerFrom ? Mathf.Atan(Mathf.Tan(lock_ * Mathf.Deg2Rad) * (w.home.y - pivot) / reachF) * Mathf.Rad2Deg : 0f;
        static float Sq(float x) => x * x;
        Vector3 deck;       // speed of whatever it is standing on, such as an aircraft's hold
        Vector3 Carrier() { var r = deck; deck = Vector3.zero; return r; }

        bool Find(Vector3 from, Vector3 dir, float reach, out RaycastHit best)
        {
            best = default; float near = float.MaxValue; int n = Physics.RaycastNonAlloc(from, dir, hits, reach, Ground, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (hits[i].distance >= near) continue;
                var rb = hits[i].rigidbody; if (rb != null && (rb == part.rb || Mine(rb))) continue;
                best = hits[i]; near = hits[i].distance;
            }
            if (near == float.MaxValue) return false;
            if (best.rigidbody != null) deck = best.rigidbody.velocity + (Vector3)Krakensbane.GetFrameVelocity();
            return true;
        }
        bool Mine(Rigidbody rb) { foreach (var p in part.children) if (p.rb == rb) return true; return false; }

        /// <summary>Rays are not collisions, so tell KSP the part is standing on something.</summary>
        void Touch(bool on)
        {
            if (on) { part.GroundContact = true; if (!vessel.GroundContacts.Contains(part)) vessel.GroundContacts.Add(part); }
            else if (contact) { part.GroundContact = false; vessel.GroundContacts.Remove(part); }
            if (on ? !vessel.Landed : contact) vessel.checkLanded();        // KSP only looks again when something collides
            contact = on;
        }

        // ---- looks ----
        void LateUpdate()
        {
            if (belts[0].wheels.Count < 2) return;
            var cam = Camera.main; bool near = cam == null || (cam.transform.position - part.transform.position).sqrMagnitude < 250f * 250f;
            if (!near) return;
            foreach (var b in belts)
            {
                if (b.renderer != null && linkSource != null && b.renderer.sharedMaterial != linkSource.sharedMaterial) b.renderer.sharedMaterial = linkSource.sharedMaterial;
                float state = b.run * 1.7f;
                foreach (var w in b.wheels)
                {
                    if (w.road) w.t.position = part.transform.TransformPoint(w.home + new Vector3(0, 0, -w.ride));
                    w.turn = Mathf.Repeat(b.run / w.radius * Mathf.Rad2Deg, 360f);
                    w.t.localRotation = w.rest * Quaternion.AngleAxis(w.left ? -w.turn : w.turn, Vector3.right); if (wheeled) { Span(); w.t.rotation = Quaternion.AngleAxis(-Lock(w), Up) * w.t.rotation; } state += w.ride * (3f + w.home.y);
                }
                if (Mathf.Abs(state - b.drawn) > .0015f || float.IsNaN(b.drawn)) { Lay(b); b.drawn = state; }
            }
        }

        readonly List<Vector2> path = new(); float[] lengths = new float[128];
        /// <summary>Wraps the belt round the wheels: x is forward, y is up.</summary>
        void Lay(Belt b)
        {
            if (b.mesh == null) return;
            int n = b.wheels.Count; path.Clear(); var ang = new float[n]; var at = new Vector2[n];
            for (int i = 0; i < n; i++) { var w = b.wheels[i]; at[i] = new Vector2(w.home.y, -w.home.z + (w.road ? w.ride : 0f)); }
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; var d = at[j] - at[i]; ang[i] = Mathf.Atan2(d.y, d.x) + Mathf.Asin(Mathf.Clamp((b.wheels[j].radius - b.wheels[i].radius) / d.magnitude, -1f, 1f)); }
            for (int i = 0; i < n; i++)
            {
                float a = ang[(i + n - 1) % n], d = Mathf.Repeat(ang[i] - a + Mathf.PI, 2f * Mathf.PI) - Mathf.PI; if ((i == 0 || i == n - 1) && d > .5f) d -= 2f * Mathf.PI;
                int steps = d < 0f ? Mathf.Max(1, (int)(-d / .2f)) : 0;
                for (int j = 0; j <= steps; j++) { float t = steps > 0 ? a + d * j / steps : a + d / 2f; path.Add(at[i] + new Vector2(-Mathf.Sin(t), Mathf.Cos(t)) * b.wheels[i].radius); }
            }
            int m = path.Count; if (lengths.Length < m) lengths = new float[m * 2]; float total = 0f;
            for (int i = 0; i < m; i++) { lengths[i] = (path[(i + 1) % m] - path[i]).magnitude; total += lengths[i]; }
            float step = total / links, off = Mathf.Repeat(b.run, step), acc = 0f; int seg = 0; float x0 = b.wheels[0].home.x; int vn = lp.Length;
            for (int k = 0; k < links; k++)
            {
                float t = off + k * step; while (seg < m - 1 && acc + lengths[seg] < t) acc += lengths[seg++];
                Vector2 p = path[seg], d = (path[(seg + 1) % m] - p) / Mathf.Max(lengths[seg], 1e-5f); p += d * (t - acc); Vector2 u = new(d.y, -d.x);
                for (int i = 0; i < vn; i++)
                {
                    Vector3 q = lp[i], w = ln[i]; int o = k * vn + i;       // the link lies the other way round on the lower run, so its sides swap
                    b.pos[o] = new Vector3(x0 - q.x, p.x + d.x * q.z + u.x * q.y, -(p.y + d.y * q.z + u.y * q.y));
                    b.nrm[o] = new Vector3(-w.x, d.x * w.z + u.x * w.y, -(d.y * w.z + u.y * w.y));
                }
            }
            b.mesh.vertices = b.pos; b.mesh.normals = b.nrm;
        }
    }
}
