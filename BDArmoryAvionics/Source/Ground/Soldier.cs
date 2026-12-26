using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>How a body is held. x is right, y ahead, z up; angles are pitch (minus is forward), roll and yaw. Same numbers as in blender/ground/soldier.py.</summary>
    public class Stance
    {
        public Vector3 off, pel, chest, head, gp = new(.06f, .14f, -.015f), ga, wave, er = new(1, -.4f, -.4f), el = new(-.8f, 0, -.6f), fr = new(.075f, -.038f, -.190f), fl = new(-.075f, -.038f, -.190f), kr = new(.1f, 1, 0), kl = new(-.1f, 1, 0);
        public float tr, tl, free, gripZ = -.012f, foreY = .150f, foreZ = .006f, tilt, high = .283f;      // tilt: the whole body tipped forward; high: body middle above the ground
        public Stance Copy() => (Stance)MemberwiseClone();
        public void Toward(Stance b, float t)
        {
            off = Vector3.Lerp(off, b.off, t); pel = Vector3.Lerp(pel, b.pel, t); chest = Vector3.Lerp(chest, b.chest, t); head = Vector3.Lerp(head, b.head, t); gp = Vector3.Lerp(gp, b.gp, t); ga = Vector3.Lerp(ga, b.ga, t); wave = Vector3.Lerp(wave, b.wave, t); er = Vector3.Lerp(er, b.er, t); el = Vector3.Lerp(el, b.el, t);
            fr = Vector3.Lerp(fr, b.fr, t); fl = Vector3.Lerp(fl, b.fl, t); kr = Vector3.Lerp(kr, b.kr, t); kl = Vector3.Lerp(kl, b.kl, t); tr = Mathf.Lerp(tr, b.tr, t); tl = Mathf.Lerp(tl, b.tl, t); free = Mathf.Lerp(free, b.free, t); gripZ = Mathf.Lerp(gripZ, b.gripZ, t); foreY = Mathf.Lerp(foreY, b.foreY, t); foreZ = Mathf.Lerp(foreZ, b.foreZ, t); tilt = Mathf.Lerp(tilt, b.tilt, t); high = Mathf.Lerp(high, b.high, t);
        }
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        public static Stance Ready() => new() { chest = V(-3, 0, -10), head = V(2, 0, 8), ga = V(-26, 0, 26), foreY = .145f, fr = V(.080f, -.030f, -.190f), fl = V(-.080f, -.050f, -.190f) };
        public static Stance Aim() => new() { gp = V(.085f, .135f, .060f), ga = V(0, 0, 4), chest = V(-6, 0, -26), head = V(-3, 8, 20), pel = V(0, 0, -14), er = V(1, -.3f, -.3f), el = V(-.5f, .2f, -1), fr = V(.085f, -.085f, -.190f), fl = V(-.080f, .030f, -.190f) };
        public static Stance Kneel() => new() { high = .223f + .060f, off = V(0, -.01f, -.060f), gp = V(.085f, .140f, .062f), ga = V(0, 0, 4), chest = V(-8, 0, -24), head = V(-2, 8, 18), pel = V(0, 0, -8), er = V(1, -.3f, -.3f), el = V(-.3f, .3f, -1), fr = V(.085f, -.115f, -.215f), fl = V(-.085f, .055f, -.190f), kr = V(.2f, .6f, -1), kl = V(-.2f, 1, .3f), tr = -50 };
        public static Stance Rocket() { var s = Kneel(); s.gp = V(.262f, .060f, .115f); s.ga = V(4, 0, 0); s.chest = V(-2, 0, -8); s.head = V(-1, -4, 4); s.pel = V(0, 0, -4); s.gripZ = -.020f; s.foreY = .12f; s.foreZ = -.018f; s.er = V(1, -.2f, -.8f); s.el = V(-.2f, 1, -.2f); return s; }
        public static Stance Prone() => new() { tilt = 84, high = .105f, gp = V(.080f, .000f, .165f), ga = V(88, 0, 0), chest = V(6, 0, 0), head = V(62, 0, 0), er = V(1, .3f, -.2f), el = V(-1, .3f, -.2f), foreY = .13f, fr = V(.105f, -.045f, -.185f), fl = V(-.105f, -.045f, -.185f), tr = -60, tl = -60 };
        public static Stance Hurt() { var s = Prone(); s.gp = V(.24f, .02f, .02f); s.ga = V(40, 0, -30); s.head = V(-4, 0, 34); s.free = 1; s.wave = V(-.12f, .06f, -.02f); s.fl = V(-.09f, .05f, -.150f); return s; }
        public static Stance Point() => new() { gp = V(.105f, .120f, -.030f), ga = V(-32, 0, 20), chest = V(0, 0, -8), head = V(0, 0, 12), free = 1, wave = V(-.27f, .13f, .16f), er = V(1, -.5f, -.4f), el = V(-.6f, -.2f, -1), fr = V(.085f, -.06f, -.190f), fl = V(-.080f, 0, -.190f) };
        public static Stance Sit() => new() { gp = V(.055f, .120f, .020f), ga = V(64, 0, 0), chest = V(4, 0, 0), head = V(-2, 0, 0), foreY = .140f, er = V(1, -.3f, -.6f), el = V(-1, -.2f, -.6f), fr = V(.075f, .085f, -.115f), fl = V(-.075f, .085f, -.115f), kr = V(0, .4f, 1), kl = V(0, .4f, 1) };
        /// <summary>Walking to running; ph is where in the step the body is.</summary>
        public static Stance Run(float ph, float k)
        {
            float c = Mathf.Cos(ph), s = Mathf.Sin(ph), a = Mathf.Lerp(.055f, .115f, k), l = Mathf.Lerp(.030f, .075f, k); var g = new Stance { off = V(0, 0, .012f * k * Mathf.Abs(s)), gp = V(.020f, .150f, .010f), ga = V(Mathf.Lerp(-20, 14, k), 0, Mathf.Lerp(26, 52, k)), foreY = .140f, chest = V(-4 - 14 * k, 0, -10 * c * k - 6), head = V(10 * k, 0, 8 * c * k + 4), pel = V(-6 * k, 0, 10 * c * k), er = V(1, -.6f, -.4f), el = V(-1, -.3f, -.4f) };
            g.fr = V(.075f, -.020f + a * c, -.190f + l * Mathf.Max(0, s)); g.fl = V(-.075f, -.020f - a * c, -.190f + l * Mathf.Max(0, -s)); g.tr = 14 * c - 6; g.tl = -14 * c - 6; return g;
        }
    }

    /// <summary>A place on the ground that stays put while the game moves its origin about.</summary>
    public static class Spot
    {
        static CelestialBody B => FlightGlobals.currentMainBody;
        public static Vector3d Of(Vector3 w) => B.BodyFrame.WorldToLocal(((Vector3d)w - B.position).xzy);
        public static Vector3 At(Vector3d s) => B.position + B.BodyFrame.LocalToWorld(s).xzy;
        public static bool Floor(Vector3 p, Vector3 up, out Vector3 g, int mask = 1 << 15) { if (Physics.Raycast(p + up * 2.5f, -up, out var h, 12f, mask, QueryTriggerInteraction.Ignore)) { g = h.point; return true; } g = p; return false; }
    }

    /// <summary>One infantryman: looks, stance and steps. The squad tells him where to be; how he gets there and how he holds himself is his own.</summary>
    public class Soldier
    {
        public enum Do { Ready, Walk, Aim, Kneel, Prone, Rocket, Point, Sit, Down }
        public string role; public bool alive = true, hurt, inside, climbing, posed; public float climb, leave; public float hurtAt, helped; public Do act = Do.Ready;
        public Vector3d at, goal; public float yaw, wantYaw, pitch, speed, pace = 1; public bool there = true; public CapsuleCollider hit; public Vector3d? cover; public float coverAt, kick, nerve = 1; public Transform gun; public Vector3 seat; public Quaternion seatTurn;
        LoaderCrew.Rig rig; Stance now = Stance.Ready(); float phase, side, sideT; readonly List<GameObject> worn = new(); public GameObject Root => rig?.root; public bool Ok => alive && !hurt;
        public const float RunSpeed = 3.2f;

        static readonly Dictionary<string, string[]> Kit = new()
        {
            ["leader"] = new[] { "h_gog", "h_mic", "v_leader", "w_rifle" }, ["rifle"] = new[] { "h_gog", "v_std", "w_rifle" }, ["mg"] = new[] { "h_nv", "v_mg", "w_mg" }, ["at"] = new[] { "h_nv", "v_at", "w_at" }, ["sniper"] = new[] { "h_net", "v_std", "w_dmr" }, ["medic"] = new[] { "h_gog", "v_medic", "w_rifle" }
        };
        public static float Muzzle(string role) => role == "mg" ? .51f : role == "sniper" ? .59f : role == "at" ? .39f : .375f;
        public static float Height(string role) => role == "at" ? .05f : .034f;

        public Soldier(string role, bool her) { this.role = role; nerve = Random.Range(.8f, 1.2f); phase = Random.value * 6; Build(her); }
        void Build(bool her)
        {
            rig = new LoaderCrew.Rig(her, "BDArmoryAvionics/Parts/Ground/SquadSuit", "Crew", "ELEUniforms/Suits/crewSuit_NRM", null, true); rig.root.name = "ELE soldier"; var all = GameDatabase.Instance.GetModel("BDArmoryAvionics/Parts/Ground/SquadGear"); if (all == null) { Debug.LogWarning("[ELE squad]: no gear model"); return; }
            all.SetActive(true); GameObject Take(string n, bool copy = false) { var t = all.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == n); if (t == null) return null; var g = copy ? Object.Instantiate(t.gameObject) : t.gameObject; g.name = n; worn.Add(g); foreach (var c in g.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c); return g; }
            void On(string n, string bone) { var g = Take(n); if (g != null) rig.Wear(g, bone); }
            On("helmet", "bn_neck01"); On("vest", "bn_spB01"); foreach (var k in Kit[role]) if (k[0] == 'h') On(k, "bn_neck01"); else if (k[0] == 'v') On(k, "bn_spB01"); else { var g = Take(k); if (g != null) { g.transform.SetParent(rig.root.transform, false); gun = g.transform; } }
            On("knee", "bn_r_knee_a01"); On("elbow", "bn_r_elbow_a01"); Object.Destroy(all);
        }
        public void Gone() { if (rig?.root != null) Object.Destroy(rig.root); rig = null; }
        public void Show(bool on) { if (rig?.root != null && rig.root.activeSelf != on) rig.root.SetActive(on); }

        /// <summary>Steps toward his goal, round whatever stands in the way. Physics time.</summary>
        public void Step(float dt, Vector3 up, bool crouch)
        {
            if (!Ok) { speed = 0; there = true; return; } Vector3 p = Spot.At(at), to = Vector3.ProjectOnPlane(Spot.At(goal) - p, up); float d = to.magnitude; there = d < .25f; float want = there ? 0 : Mathf.Min(pace * (hurt ? .4f : 1), .5f + d * 1.6f);
            speed = Mathf.MoveTowards(speed, want, dt * 7); if (speed < .05f) return; var dir = there ? Quaternion.AngleAxis(yaw, up) * North(up) : to / d; dir = Clear(p, dir, up, d, dt); var q = p + dir * speed * dt; if (Spot.Floor(q, up, out var g)) q = g; at = Spot.Of(q); if (speed > .4f) wantYaw = Vector3.SignedAngle(North(up), dir, up);
        }
        public static Vector3 North(Vector3 up) => Vector3.ProjectOnPlane(FlightGlobals.currentMainBody.transform.up, up).normalized;
        Vector3 Clear(Vector3 p, Vector3 dir, Vector3 up, float d, float dt)
        {
            sideT -= dt; bool Free(Vector3 v) => !Physics.SphereCast(p + up * .42f, .17f, v, out var h, Mathf.Min(1.8f, d), (1 << 0) | (1 << 15), QueryTriggerInteraction.Ignore) || h.collider == hit || Vector3.Dot(h.normal, up) > .5f || h.collider.GetComponentInParent<ModuleELESquad>() != null;
            if (sideT > 0 && side != 0) { var k = Quaternion.AngleAxis(side, up) * dir; if (Free(k)) return k; } if (Free(dir)) { side = 0; return dir; }
            foreach (var a in new[] { 35f, 70f, 105f, 140f }) foreach (var s in side >= 0 ? new[] { 1, -1 } : new[] { -1, 1 }) { var k = Quaternion.AngleAxis(a * s, up) * dir; if (Free(k)) { side = a * s; sideT = .9f; return k; } } return dir;
        }

        /// <summary>Moves the body. Every frame, only while somebody could see it.</summary>
        public void Draw(float dt, Vector3 up, bool snap = false)
        {
            if (rig?.root == null) return; Stance s; bool move = speed > .25f && Ok;
            if (move) { float k = Mathf.Clamp01((speed - .8f) / (RunSpeed - 1)); phase += dt * Mathf.Lerp(7, 15, k) * Mathf.Clamp(speed / .8f, .5f, 1); s = Stance.Run(phase, k); if (role == "at") { s.gp = new Vector3(.262f, .02f, .06f); s.ga = new Vector3(10, 0, 0); s.gripZ = -.02f; s.foreY = .12f; s.foreZ = -.018f; } }
            else s = act switch { Do.Aim => Stance.Aim(), Do.Kneel => Stance.Kneel(), Do.Prone => role == "at" ? Stance.Rocket() : Stance.Prone(), Do.Rocket => Stance.Rocket(), Do.Point => Stance.Point(), Do.Sit => Stance.Sit(), Do.Down => Stance.Hurt(), _ => Stance.Ready() };
            if (role == "at" && !move && act is Do.Ready or Do.Aim or Do.Kneel && role == "at") s = Stance.Rocket(); if (role == "mg" && act == Do.Prone && !move) s.gp.y -= .02f;
            if (!move && act != Do.Down && act != Do.Sit) { float b = Mathf.Sin(Time.time * 1.7f + phase) * .8f; s.chest.x += b; if (act == Do.Ready) s.head.z += Mathf.Sin(Time.time * .5f + phase * 2) * 22; }
            if (!move && act is Do.Aim or Do.Kneel or Do.Prone or Do.Rocket) { s.ga.x += pitch; if (act != Do.Prone) { s.chest.x += pitch * .5f; s.gp.z += pitch * .0016f; } s.gp.y -= kick * .02f; s.chest.x += kick * 3; } kick = Mathf.MoveTowards(kick, 0, dt * 9);
            now.Toward(s, snap ? 1 : move ? 1 - Mathf.Exp(-dt * 16) : 1 - Mathf.Exp(-dt * 7)); yaw = Mathf.MoveTowardsAngle(yaw, wantYaw, dt * (snap ? 1e5f : 420)); Vector3 p = act == Do.Sit || posed ? seat : Spot.At(at); var face = act == Do.Sit || posed ? seatTurn : Quaternion.AngleAxis(yaw, up) * Quaternion.LookRotation(North(up), up); var rot = face * Quaternion.AngleAxis(now.tilt, Vector3.right);
            rig.root.transform.rotation = rot; rig.root.transform.position = p + (act == Do.Sit ? Vector3.zero : up * (now.high - .02f)) - rot * rig.Shift; rig.Take(now, gun);
        }
    }

    /// <summary>Those a squad leaves behind when it is wiped out. They lie there for a while.</summary>
    public class Fallen : MonoBehaviour
    {
        public List<Soldier> men; float end; public static void Leave(List<Soldier> m) { if (m.Count == 0) return; var f = new GameObject("ELE fallen").AddComponent<Fallen>(); f.men = m; f.end = Time.time + 90; foreach (var s in m) { s.alive = false; s.speed = 0; s.act = Soldier.Do.Down; } }
        void Update() { if (Time.time > end || !HighLogic.LoadedSceneIsFlight || FlightGlobals.currentMainBody == null) { Destroy(gameObject); return; } foreach (var s in men) s.Draw(Time.deltaTime, FlightGlobals.getUpAxis(Spot.At(s.at))); }
        void OnDestroy() { foreach (var s in men) s.Gone(); }
    }
}
