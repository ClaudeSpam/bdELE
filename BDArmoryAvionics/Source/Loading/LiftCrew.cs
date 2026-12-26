using System; using System.Collections.Generic; using System.Linq; using UnityEngine;
namespace BDArmory.Avionics
{
    /// <summary>
    /// Ground crew of a forklift or crane. One gives the operator hand signals, the others walk with the load: they hook it on, steer it with tag lines while it hangs high and push it into line by hand
    /// when it comes down. Looks only: no vessels, no physics, and nothing runs while nobody is out.
    /// </summary>
    public class LiftCrew : MonoBehaviour
    {
        public ModuleELELifter lift; Part part => lift.part; readonly List<Man> men = new(); GameObject root; float idle, busy, spawn; bool home;
        Vector3 Up => (Vector3)part.vessel.upAxis; public string Note() => string.Join("; ", men.Select(m => m.Note));
        void Start() => GameEvents.onFloatingOriginShift.Add(Shift);
        void OnDestroy() { GameEvents.onFloatingOriginShift.Remove(Shift); Away(); }
        void Shift(Vector3d by, Vector3d _) { foreach (var m in men) m.pos -= (Vector3)by; }
        void Away() { foreach (var m in men) m.Gone(); men.Clear(); if (root != null) Destroy(root); root = null; home = false; }
        bool Wanted => lift.Working || lift.Holding || lift.Guiding;

        void Door(out Vector3 sill, out Vector3 ground)
        {
            var to = lift.Crate != null && Wanted ? lift.Crate.part.transform.position : lift.Mark != null ? lift.Mark.part.transform.position : part.transform.position + part.transform.right; Transform best = null; float d = 1e9f;
            foreach (var n in new[] { "airlockLeft", "airlockRight" }) { var t = part.FindModelTransform(n); if (t != null && (t.position - to).sqrMagnitude < d) { d = (t.position - to).sqrMagnitude; best = t; } }
            var p = best != null ? best.position : part.transform.position; var side = Vector3.ProjectOnPlane(Vector3.ProjectOnPlane(p - part.transform.position, part.transform.up), Up).normalized; ground = Floor(p + side * .5f); sill = Floor(p) + Up * .8f - side * .35f;
        }
        /// <summary>The ground at a spot; parts of the vehicle and its load do not count.</summary>
        public Vector3 Floor(Vector3 p, float from = 1f, float reach = 8f)
        {
            float best = 1e9f; var at = p; foreach (var h in Physics.RaycastAll(p + Up * from, -Up, reach, (1 << 0) | (1 << 15), QueryTriggerInteraction.Ignore)) { if (h.distance >= best) continue; var q = h.collider.gameObject.layer == 0 ? h.collider.GetComponentInParent<Part>() : null; if (q != null && (q.vessel == part.vessel || q.vessel == lift.Held || q.FindModuleImplementing<ModuleELECrate>() != null)) continue; best = h.distance; at = h.point; } return at;
        }
        void LateUpdate()
        {
            if (lift == null || part == null || part.State == PartStates.DEAD || part.vessel == null || part.vessel.packed || !part.vessel.loaded) { if (men.Count > 0) Away(); return; }
            float dt = Mathf.Min(Time.deltaTime, .05f), speed = (float)part.vessel.srfSpeed;
            if (men.Count == 0)
            {
                if (!LoaderCrew.Wanted || !Wanted || speed > .8f || !part.vessel.LandedOrSplashed) { busy = 0; return; } if ((busy += dt) < .4f) return;
                root = new GameObject("liftCrew"); spawn = 0; home = false;
                try { for (int i = 0; i < Mathf.Max(1, lift.crew); i++) men.Add(new Man(this, i, i == lift.crew - 1, root.transform)); } catch (Exception e) { Debug.Log("[ELELifter] no crew: " + e.Message); Away(); LoaderCrew.Wanted = false; return; }
            }
            var cam = FlightCamera.fetch?.mainCamera; bool seen = cam == null || (cam.transform.position - part.transform.position).sqrMagnitude < 250 * 250; spawn += dt;
            for (int i = 0; i < men.Count; i++) if (!men[i].outside && !men[i].inside && spawn > i * .75f) { Door(out var a, out var b); men[i].Jump(a, b, false); }
            idle = Wanted ? 0 : idle + dt; if (!home && (idle > 4f || speed > 3f)) { home = true; } else if (home && Wanted && speed < 1f) home = false;
            // they are left behind when the vehicle drives off, so they are gone once nobody could catch up
            if (men.All(m => m.inside) || men.Any(m => m.outside && (m.pos - part.transform.position).sqrMagnitude > 45 * 45)) { Away(); return; }
            foreach (var m in men) m.Tick(dt, seen, home);
        }

        class Man
        {
            readonly LiftCrew c; readonly int i; readonly bool signals; readonly LoaderCrew.Rig rig; readonly CrewBrain brain; public Vector3 pos; public bool outside, inside; float yaw, walk, hop = -1, side = 1, pull; Vector3 a, b; bool vanish; LineRenderer rope; static Material hemp; Vector3 lhWas, rhWas; bool hands;
            public Man(LiftCrew crew, int n, bool sig, Transform parent) { c = crew; i = n; signals = sig; rig = new LoaderCrew.Rig(n == 1); rig.root.transform.SetParent(parent, false); rig.root.SetActive(false); pos = crew.part.transform.position; brain = new CrewBrain(crew.part.transform, ModuleELEFueler.Team(crew.part.vessel), pos); }
            public string Note => $"{i} {(signals ? "signals" : "load")} {brain.Note} {(outside ? "out" : inside ? "in" : "-")}"; public void Gone() { brain.Gone(); }
            public void Jump(Vector3 x, Vector3 y, bool away) { a = x - c.part.transform.position; b = y - c.part.transform.position; hop = 0; vanish = away; outside = true; rig.root.SetActive(true); }
            float Heading(Vector3 d) { var up = c.Up; d = Vector3.ProjectOnPlane(d, up); return d.sqrMagnitude < 1e-6f ? yaw : Vector3.SignedAngle(Nose, d, up); }
            /// <summary>Angles count from the vehicle's nose, as in CrewBrain.</summary>
            Vector3 Nose => Vector3.ProjectOnPlane(c.part.transform.up, c.Up).normalized;
            bool Room(Vector3 p) { foreach (var h in Physics.OverlapCapsule(p + c.Up * .2f, p + c.Up * .7f, .13f, 1 << 0, QueryTriggerInteraction.Ignore)) if (h.GetComponentInParent<Part>() != null) return false; return true; }
            Vector3 Steer(Vector3 p, Vector3 dir, float far) { var up = c.Up; foreach (var x in new[] { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 120f, -120f }) { var d = Quaternion.AngleAxis(x * side, up) * dir; if (Physics.SphereCast(p + up * .42f, .15f, d, out _, Mathf.Min(.6f, far), 1 << 0, QueryTriggerInteraction.Ignore)) continue; if (x != 0) side = Mathf.Sign(x) * side; return d; } return dir; }

            public void Tick(float dt, bool seen, bool home)
            {
                if (!outside) return; var up = c.Up; var L = c.lift; var P = c.part.transform; Vector3 face = Vector3.zero; Vector3? lh = null, rh = null; float lean = 0, look = 0, go = 0, lifted = 0, pace = 1.7f; bool air = false; Vector3? line = null;
                if (hop >= 0)
                {
                    hop += dt / .65f; float u = Mathf.Min(1, hop); pos = P.position + Vector3.Lerp(a, b, u); lifted = Mathf.Sin(u * Mathf.PI) * (vanish ? .45f : .28f); face = b - a; air = true; if (hop >= 1) { hop = -1; if (vanish) { outside = false; inside = true; rig.root.SetActive(false); Rope(null, default); return; } }
                }
                else
                {
                    if (brain.Tick(dt, seen, rig, ref pos, ref yaw, ref walk, up, Heading, Steer, p => c.Floor(p, .6f, 2.5f))) { Rope(null, default); return; }
                    Vector3 goal = pos; var crate = L.Holding || L.Working ? L.Crate : L.Mark;
                    if (home) { c.Door(out var sill, out var g); goal = g; if (Vector3.ProjectOnPlane(goal - pos, up).magnitude < .4f && c.part.vessel.srfSpeed < .5) { Jump(pos, sill, true); return; } }
                    else if (crate != null && crate.part != null) { if (signals) Signal(L, crate, P, up, ref goal, ref face, ref lh, ref rh); else Handle(L, crate, up, dt, ref goal, ref face, ref lh, ref rh, ref lean, ref look, ref line, ref pace); }
                    else face = P.position - pos;
                    var way = Vector3.ProjectOnPlane(goal - pos, up); float far = way.magnitude; if (far > .07f) { var dir = Steer(pos, way / far, far); go = Mathf.Min(pace * brain.Pace, far * 5); pos += dir * Mathf.Min(go * dt, far); if (far > 1f || face == Vector3.zero) face = dir; }
                    var f = c.Floor(pos, .6f, 2.5f); pos += up * Mathf.Clamp(Vector3.Dot(f - pos, up), -3 * dt, 3 * dt); if (far > .9f && line == null) lh = rh = null;
                }
                yaw = Mathf.MoveTowardsAngle(yaw, Heading(face), 400 * dt); var fwd = Quaternion.AngleAxis(yaw, up) * Nose; walk += go * dt / .36f * Mathf.PI * 2; float amp = air ? 0 : Mathf.Clamp01(go / 1.1f); var foot = pos + up * (lifted + Mathf.Abs(Mathf.Sin(walk)) * .018f * amp); var rot = Quaternion.LookRotation(fwd, up);
                // arms glide from one signal to the next
                if (lh != null && rh != null) { var x = lh.Value - foot; var y = rh.Value - foot; float k = hands ? 1 - Mathf.Exp(-12 * dt) : 1; lhWas = Vector3.Lerp(lhWas, x, k); rhWas = Vector3.Lerp(rhWas, y, k); hands = true; lh = foot + lhWas; rh = foot + rhWas; } else hands = false;
                Rope(line, line != null && rh != null ? (lh.Value + rh.Value) / 2 : default); if (!seen) { rig.root.transform.SetPositionAndRotation(foot, rot); return; } rig.Pose(foot, rot, lh, rh, walk, amp, air, lean + 6 * amp, look);
            }

            // ---------------- at the load
            void Handle(ModuleELELifter L, ModuleELECrate k, Vector3 up, float dt, ref Vector3 goal, ref Vector3 face, ref Vector3? lh, ref Vector3? rh, ref float lean, ref float look, ref Vector3? line, ref float pace)
            {
                var t = k.part.transform; bool along = L.crane || Mathf.Abs(Vector3.Dot(t.up, c.part.transform.up)) < .7f; var axis = Vector3.ProjectOnPlane(along ? t.up : t.right, up).normalized; float half = along ? k.outer.y / 2f : k.outer.x / 2f, wide = along ? k.outer.x : k.outer.y; float s = i == 0 ? 1 : -1; if (L.crew < 3 && Vector3.Dot(axis, pos - t.position) < 0) s = -s;
                Vector3 At(float h) => t.TransformPoint(new Vector3(along ? 0 : s * half, along ? s * half : 0, -(k.under + h))); var low = At(0); var outw = axis * s; float high = Vector3.Dot(low - pos, up); var right = Vector3.Cross(up, -outw);
                bool held = L.Holding, near = high < .62f; float off = held && !near ? 1.1f + .3f * Mathf.Min(high, 5f) : held || L.Reaching ? .27f : .9f;
                // room to stand: further out if a truck or a stack is in the way
                var stand = c.Floor(low + outw * off - up * Mathf.Max(0, high)); for (int n = 0; n < 6 && !Room(stand); n++) stand = c.Floor(low + outw * (off += .4f) - up * Mathf.Max(0, high)); goal = stand; face = -outw; float gap = Vector3.ProjectOnPlane(low - pos, up).magnitude; pace = held ? 2.1f : 1.8f;
                if (held && near && gap < .75f)
                {   // both hands on the load, pushing it into line
                    float h = Mathf.Clamp(.40f - high, .14f, Mathf.Max(.2f, k.open ? .22f : k.outer.z - .1f)); var grip = At(h) + outw * .02f; bool push = L.Lining || L.Lowering; float sway = push ? Mathf.Sin(Time.time * 5f + i) * .012f : 0; lh = grip - right * .11f + outw * sway; rh = grip + right * .11f + outw * sway; lean = push ? 15 : 7; look = L.Lowering ? -12 : 0;
                }
                else if (held)
                {   // tag line from the lower corner, leaning back a little and pulling hand over hand while it is turned into line
                    line = At(.1f); bool haul = L.Lining || L.Motion.magnitude > .12f; pull += dt * (haul ? 4.5f : 0); var to = (line.Value - (pos + up * .4f)).normalized; var grip = pos + up * .37f - outw * .16f + to * .05f; float q = haul ? Mathf.Sin(pull) * .05f : 0; lh = grip + to * (.07f + q) - right * .025f; rh = grip - to * (.02f + q) + right * .025f; lean = haul ? -9 : -3; look = Mathf.Clamp(high * 7f, 0, 22);
                }
                else if (L.Reaching && gap < .7f)
                {   // hooks the slings on, or watches the forks go in
                    if (L.crane) { var ring = At(k.outer.z) + right * Mathf.Sin(Time.time * 1.6f + i) * wide * .12f; ring = pos + Vector3.ClampMagnitude(ring - pos - up * .4f, .3f) + up * .4f; lh = ring - right * .05f; rh = ring + right * .05f + up * (.02f * Mathf.Sin(Time.time * 7)); lean = 8; look = 6; }
                    else { rh = pos + up * .30f - outw * .27f + right * .05f; lh = pos + up * .16f + outw * .02f - right * .1f; lean = 16; look = -10; }
                }
                else if (L.Reaching) look = 14;
                else
                {   // waiting for the forks: points at the pocket
                    float w = Mathf.Repeat(Time.time + i * 2f, 5f); if (w < 1.8f) { rh = pos + up * .33f + (c.part.transform.position - pos).normalized * .1f - outw * .2f; lh = pos + up * .14f - right * .17f; } face = w < 3.2f ? -outw : c.part.transform.position - pos;
                }
            }

            // ---------------- hand signals
            void Signal(ModuleELELifter L, ModuleELECrate k, Transform P, Vector3 up, ref Vector3 goal, ref Vector3 face, ref Vector3? lh, ref Vector3? rh)
            {
                // where the operator can see: beside the load, on the side this one is on already
                var load = L.Holding || L.Reaching ? k.part.transform.position : L.Guiding ? P.TransformPoint(new Vector3(0, L.face, 0)) : k.part.transform.position; var line = Vector3.ProjectOnPlane(load - P.position, up); if (line.sqrMagnitude < .01f) line = P.up; line.Normalize(); var across = Vector3.Cross(up, line); float s = Vector3.Dot(pos - load, across) >= 0 ? 1 : -1;
                float r = Mathf.Abs(Vector3.Dot(k.part.transform.up, across)) * k.outer.y / 2f + k.outer.x / 2f + 1.5f; var spot = load + across * s * r + line * (L.crane ? 0f : .6f); spot -= up * Mathf.Max(0, Vector3.Dot(spot - pos, up)); goal = c.Floor(spot); for (int n = 0; n < 5 && !Room(goal); n++) goal = c.Floor(goal + across * s * .5f); face = P.position + P.up * .2f - pos;
                var fwd = Vector3.ProjectOnPlane(face, up).normalized; var right = Vector3.Cross(up, fwd); float w = Time.time * 7f; var rest = pos + up * .15f; Vector3 lo = rest - right * .16f, ro = rest + right * .16f; Vector3 Cir(float q) => right * Mathf.Cos(w) * q + fwd * Mathf.Sin(w) * q;
                Vector3 want = Vector3.zero; bool stop = false;
                if (L.Lining) { want = Vector3.zero; lh = pos + up * (.42f + .02f * Mathf.Sin(w)) + fwd * .16f - right * .06f; rh = pos + up * (.42f + .02f * Mathf.Sin(w)) + fwd * .16f + right * .06f; return; }      // both palms: slowly, slowly
                if (L.Lowering) want = new Vector3(0, 0, -1); else if (L.Reaching) want = new Vector3(0, 0, L.Holding ? 1 : L.Motion.z < 0 ? -1 : 0);
                else if (L.Guiding) { want = L.Guide; if (!L.crane && !L.Holding) want.z = 0; else if (!L.crane) want.z = new Vector2(want.x, want.y).magnitude > .8f ? 0 : want.z < -.8f ? -1 : 0; stop = new Vector2(want.x, want.y).magnitude < (L.Holding ? .35f : 1.1f); if (stop) want = Vector3.zero; }
                else if (L.Motion.magnitude > .05f) want = L.Motion;
                if (stop) { if (Mathf.Repeat(Time.time, 3f) < 1.8f) { lh = pos + up * .66f - right * .15f; rh = pos + up * .66f + right * .15f; } else { lh = lo; rh = pos + up * .52f + fwd * .22f + right * .05f; } return; }      // stop: both hands up; then pats down: set it down, or pick it up
                float x = Mathf.Abs(want.x), y = Mathf.Abs(want.y), z = Mathf.Abs(want.z);
                if (x + y + z < .03f) { lh = pos + up * .22f + fwd * .15f + right * .03f; rh = pos + up * .24f + fwd * .15f - right * .03f; return; }                                    // hands folded: hold
                if (x > y * .7f && x > z) { var d = Vector3.ProjectOnPlane(P.right * Mathf.Sign(want.x), up).normalized; var arm = pos + up * .42f + d * (.29f + .02f * Mathf.Sin(w)); if (Vector3.Dot(d, right) > 0) { rh = arm; lh = lo; } else { lh = arm; rh = ro; } return; }       // that way
                if (z >= y) { lh = lo; rh = want.z > 0 ? pos + up * .70f + right * .10f + Cir(.05f) : pos + up * .20f + right * .24f + fwd * .08f + Cir(.06f); return; }                             // up or down
                if (want.y > 0 && !L.crane) { float q = .5f + .5f * Mathf.Sin(w); lh = pos + up * (.42f + .16f * q) + fwd * (.20f - .10f * q) - right * .13f; rh = pos + up * (.42f + .16f * q) + fwd * (.20f - .10f * q) + right * .13f; return; }                                        // come on
                float o = .5f + .5f * Mathf.Sin(w * .7f) * 1f; float e = want.y > 0 ? .10f + .16f * o : .26f - .16f * o; lh = pos + up * .33f + fwd * .12f - right * e; rh = pos + up * .33f + fwd * .12f + right * e;                                                                   // boom out or in, or back off
            }

            void Rope(Vector3? from, Vector3 hand)
            {
                if (from == null || hand == default) { if (rope != null) rope.enabled = false; return; }
                if (rope == null) { if (hemp == null) hemp = new Material(Shader.Find("KSP/Diffuse")) { color = new Color(.62f, .52f, .34f) }; rope = new GameObject("tagLine").AddComponent<LineRenderer>(); rope.transform.SetParent(rig.root.transform.parent, false); rope.sharedMaterial = hemp; rope.widthMultiplier = .022f; rope.positionCount = 9; rope.useWorldSpace = true; }
                rope.enabled = true; var up = c.Up; float len = (from.Value - hand).magnitude; for (int n = 0; n < 7; n++) { float u = n / 6f; rope.SetPosition(n, Vector3.Lerp(from.Value, hand, u) - up * (4 * u * (1 - u) * len * .05f)); } rope.SetPosition(7, hand - up * .15f); rope.SetPosition(8, pos + up * .03f);
            }
        }
    }

    /// <summary>The driver of an open vehicle, sitting at the wheel for everyone to see while somebody is on board. Hands follow the wheel and the levers.</summary>
    public class ModuleELEDriver : PartModule
    {
        [KSPField] public Vector3 seat = new(0, -.3f, .6f), wheel = new(0, .1f, .8f), levers = new(.4f, 0, .8f);      // right, forward, up; seat: top of the cushion
        [KSPField] public float wheelSize = .15f, wheelTilt = 28f;
        LoaderCrew.Rig rig; string who; Transform ring; Quaternion rest; float turned, lever, back; ModuleELELifter lift; bool failed;
        public override void OnStart(StartState state) { ring = part.FindModelTransform("steer"); if (ring != null) rest = ring.localRotation; lift = part.FindModuleImplementing<ModuleELELifter>(); }
        void OnDestroy() => Off(); void Off() { if (rig != null) Destroy(rig.root); rig = null; who = null; }
        void LateUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || failed) return; var k = part.protoModuleCrew.Count > 0 ? part.protoModuleCrew[0] : null; if (k == null || !vessel.loaded) { if (rig != null) Off(); return; }
            var cam = FlightCamera.fetch?.mainCamera; if (cam != null && (cam.transform.position - part.transform.position).sqrMagnitude > 300 * 300) { if (rig != null && rig.root.activeSelf) rig.root.SetActive(false); return; }
            if (who != k.name) { Off(); who = k.name; try { rig = new LoaderCrew.Rig(k.gender == ProtoCrewMember.Gender.Female); rig.root.transform.SetParent(part.transform, false); } catch (Exception e) { failed = true; Debug.Log("[ELEDriver] " + e.Message); return; } }
            if (rig == null) return; if (!rig.root.activeSelf) rig.root.SetActive(true); float dt = Time.deltaTime; var t = part.transform; var up = -t.forward; Vector3 At(Vector3 v) => t.TransformPoint(new Vector3(v.x, v.y, -v.z));
            turned = Mathf.MoveTowards(turned, vessel.ctrlState.wheelSteer * -160f, 320 * dt); if (ring != null) ring.localRotation = rest * Quaternion.AngleAxis(-turned, Vector3.up);
            bool work = lift != null && (lift.Working || Mathf.Abs(lift.Motion.z) > .03f); lever = Mathf.MoveTowards(lever, work ? 1 : 0, dt * 3); float speed = Vector3.Dot(vessel.srf_velocity, t.up); back = Mathf.MoveTowards(back, speed < -.4f ? 1 : speed > -.1f ? 0 : back, dt * 2);
            // hands stay on their side of the wheel and slide back as it turns further
            var w = At(wheel); var tilt = Quaternion.AngleAxis(wheelTilt, t.right); Vector3 Rim(float a) => w + Quaternion.AngleAxis(-wheelTilt, t.right) * (t.right * Mathf.Cos(a) + t.up * Mathf.Sin(a)) * wheelSize; float slip = Mathf.Sin(turned * Mathf.Deg2Rad) * .55f;
            var lh = Rim(Mathf.PI * .92f + slip); var rh = Vector3.Lerp(Rim(Mathf.PI * .08f + slip), At(levers) + t.up * (lift != null ? Mathf.Clamp(lift.Motion.z, -1, 1) * .05f : 0), lever); if (back > 0) rh = Vector3.Lerp(rh, At(seat + new Vector3(.24f, -.08f, .24f)), back);
            var hip = At(seat + new Vector3(0, 0, .075f)); var rot = Quaternion.LookRotation(t.up, up) * Quaternion.AngleAxis(back * 38f + Mathf.Clamp(-turned * .06f, -9, 9), Vector3.up); var foot = At(seat) + t.up * .27f - up * .12f; float gaze = work && lift != null ? Mathf.Clamp((lift.level + .2f) * 9f, -8, 24) : 0;
            rig.Body(hip, rot, lh, rh, foot - t.right * .08f, foot + t.right * .08f + t.up * .03f * Mathf.Clamp01(Mathf.Abs(vessel.ctrlState.wheelThrottle)), 5f - back * 5f, gaze);
        }
    }
}
