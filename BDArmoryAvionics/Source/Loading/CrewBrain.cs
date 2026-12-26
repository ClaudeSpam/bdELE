using System; using System.Collections.Generic; using System.Linq; using HarmonyLib; using UnityEngine;
using BDArmory.FX; using BDArmory.Targeting; using BDArmory.UI; using BDArmory.Control; using BDArmory.Weapons.Missiles;
namespace BDArmory.Avionics
{
    /// <summary>What a person on the apron could see or hear: a missile coming, a blast, something burning, a vehicle rolling at them, a running engine. Nothing from radar or from the game's own books.</summary>
    static class CrewSenses
    {
        public enum Kind { Missile, Blast, Fire, Vehicle, Engine }
        public class Danger { public Kind kind; public Vector3 at, way; public float radius, weight; public Vessel by, aim; public Func<Vector3, float> eta; }
        static readonly List<Danger> seen = new(); static readonly List<(Vector3d at, float t, float r)> blasts = new(); static float next;
        public static List<Danger> Look() { if (Time.time >= next) { next = Time.time + .25f; Scan(); } return seen; }

        /// <summary>Everybody near an explosion hears it, and those too close are hurt by it.</summary>
        [HarmonyPatch(typeof(ExplosionFx), nameof(ExplosionFx.CreateExplosion))]
        static class Patch_Blast { static void Postfix(Vector3 position, float tntMassEquivalent) { if (CrewBrain.All.Count == 0 || tntMassEquivalent <= .02f) return; Bang(position, tntMassEquivalent); } }
        public static void Bang(Vector3 at, float tnt)
        {
            float k = Mathf.Pow(Mathf.Max(tnt, .05f), 1f / 3f); blasts.Add((FlightGlobals.currentMainBody.GetRelSurfacePosition(at), Time.time, 6 * k)); foreach (var b in CrewBrain.All) b.Blast(at, 2.2f * k);
        }
        static Vector3 Vel(Vessel v) => (Vector3)v.srf_velocity;
        static void Scan()
        {
            seen.Clear(); var body = FlightGlobals.currentMainBody; if (body == null || FlightGlobals.ActiveVessel == null) return; var crowd = CrewBrain.All.Where(b => b != null).Select(b => b.At).ToList(); if (crowd.Count == 0) return; bool close(Vector3 p, float d) => crowd.Any(c => (c - p).sqrMagnitude < d * d);
            blasts.RemoveAll(b => Time.time - b.t > 9f); foreach (var b in blasts) { Vector3 p = body.GetWorldSurfacePosition(b.at.x, b.at.y, b.at.z); if (close(p, 400)) seen.Add(new Danger { kind = Kind.Blast, at = p, radius = Mathf.Clamp(b.r * 4, 12, 90), weight = 1f - (Time.time - b.t) / 12f }); }
            if (BDATargetManager.FiredMissiles != null) foreach (var w in BDATargetManager.FiredMissiles)
            {
                var m = w as MissileBase; if (m == null || m.vessel == null || !close(m.transform.position, 2500)) continue; Vector3 p = m.transform.position, v = Vel(m.vessel); if (v.sqrMagnitude < 400) continue;
                seen.Add(new Danger { kind = Kind.Missile, at = p, way = v, radius = 35, weight = 1, by = m.vessel, eta = me => { var d = me - p; float along = Vector3.Dot(d, v.normalized); if (along < 0) return 99; float t = along / v.magnitude, miss = (d - v.normalized * along).magnitude; return miss < 30 + along * .22f ? t : 99; } });
            }
            foreach (var v in FlightGlobals.VesselsLoaded)
            {
                if (v == null || v.packed || v.isEVA || !close(v.transform.position, 150)) continue; var vel = Vel(v);
                if (v.LandedOrSplashed && vel.magnitude > 1.5f) seen.Add(new Danger { kind = Kind.Vehicle, at = v.CoM, way = vel, radius = Mathf.Clamp(v.vesselSize.magnitude * .35f, 2, 14), weight = .9f, by = v });
                foreach (var p in v.parts)
                {
                    if (p == null || p.State == PartStates.DEAD) continue;
                    if (p.temperature > p.maxTemp * .8 || p.skinTemperature > p.skinMaxTemp * .85) seen.Add(new Danger { kind = Kind.Fire, at = p.transform.position, radius = p.Resources.Count > 0 ? 28 : 14, weight = .85f, by = v });
                    if (!v.LandedOrSplashed) continue; foreach (var e in p.FindModulesImplementing<ModuleEngines>()) if (e.EngineIgnited && e.finalThrust > 6f && e.thrustTransforms.Count > 0) foreach (var t in e.thrustTransforms) if (t != null) seen.Add(new Danger { kind = Kind.Engine, at = t.position, way = t.forward, radius = Mathf.Clamp(5 + e.finalThrust * .12f, 6, 24), weight = .7f, by = v });
                }
                if (v.parts.Any(p => p != null && p.GetComponentsInChildren<ParticleSystem>().Any(s => s.name.IndexOf("fire", StringComparison.OrdinalIgnoreCase) >= 0 && s.isEmitting))) if (!seen.Any(d => d.by == v && d.kind == Kind.Fire)) seen.Add(new Danger { kind = Kind.Fire, at = v.CoM, radius = 28, weight = .85f, by = v });
            }
        }
    }

    /// <summary>
    /// The head of one ground crew member. Several times a second it weighs what it could do now (work on, step aside, run, get behind something, lie flat, help a mate) and does what
    /// scores highest. Nerve differs from kerbal to kerbal, so they do not all act alike. While it has something better to do than work, it moves the body itself.
    /// </summary>
    class CrewBrain
    {
        public static readonly List<CrewBrain> All = new();
        public enum Act { Work, Aside, Run, Cover, Flat, Help, Down }
        public Act act { get; private set; } public Vector3 At; public string Team; public float Nerve; public bool Hurt { get; private set; } public bool Down => act == Act.Down; public bool Patched { get; private set; }
        /// <summary>Not at work.</summary>
        public bool Busy => act != Act.Work; /// <summary>In danger: the job stops until it is over.</summary>
        public bool Alarm => act != Act.Work && act != Act.Help && act != Act.Down;
        readonly Transform frame; Vector3 goal; float next, calm, prone, flatTill, helped, phase; CrewBrain mate, helper; bool set; public string Why = "";
        Vector3 W(Vector3 v) => frame.TransformPoint(v); Vector3 L(Vector3 v) => frame.InverseTransformPoint(v);
        public CrewBrain(Transform frame, string team, Vector3 at) { this.frame = frame; Team = team; At = at; Nerve = UnityEngine.Random.Range(.8f, 1.2f); next = UnityEngine.Random.value * .3f; All.RemoveAll(b => b.frame == null); All.Add(this); }
        public void Gone() { All.Remove(this); if (mate != null && mate.helper == this) mate.helper = null; }
        public string Note => act == Act.Work ? Hurt ? "limping" : "" : $"{act} {Why}";

        public void Blast(Vector3 at, float r) { float d = (At - at).magnitude; if (prone > .6f) r *= .5f; if (d > r) { next = 0; return; } if (Physics.Linecast(at + (At - at).normalized * .3f, At, 1 << 0, QueryTriggerInteraction.Ignore) && d > r * .4f) return; Hurt = true; Patched = false; helped = 0; act = Act.Down; Why = "hurt"; }

        // ---------------- deciding
        void Think(Vector3 up)
        {
            if (act == Act.Down) return; var see = CrewSenses.Look(); float work = .40f, best = work; var pick = Act.Work; string why = ""; Vector3 to = At; CrewBrain who = null; CrewSenses.Danger from = null; float soon = 99;
            void Bid(Act a, float s, string w, Vector3 g) { if (a == act) s += .08f; if (s > best) { best = s; pick = a; why = w; to = g; } }
            foreach (var d in see)
            {
                var off = Vector3.ProjectOnPlane(At - d.at, up); float dist = off.magnitude; var away = dist > .1f ? off / dist : Vector3.ProjectOnPlane(UnityEngine.Random.onUnitSphere, up).normalized;
                switch (d.kind)
                {
                    case CrewSenses.Kind.Missile: float t = d.eta(At); if (t > 14f) break; soon = Mathf.Min(soon, t); from = d; if (t < 1.6f) Bid(Act.Flat, 2f, "missile", At); else Bid(Act.Cover, 1.5f / Nerve, "missile", At); break;
                    case CrewSenses.Kind.Blast: if (dist > d.radius) break; if (from == null) from = d; Bid(Act.Cover, d.weight * (1.25f - dist / d.radius * .6f) / Nerve, "blast", At); break;
                    case CrewSenses.Kind.Fire: if (dist > d.radius) break; Bid(Act.Run, d.weight * (1.3f - dist / d.radius * .5f) / Nerve, "fire", At + away * (d.radius - dist + 4)); break;
                    case CrewSenses.Kind.Vehicle: var v = Vector3.ProjectOnPlane(d.way, up); float along = Vector3.Dot(off, v.normalized); if (along < -d.radius || along > v.magnitude * 4 + d.radius) break; var aside = off - v.normalized * along; if (aside.magnitude > d.radius + .8f) break;
                        Bid(Act.Aside, 1.6f, "vehicle", At + (aside.magnitude > .2f ? aside.normalized : Vector3.Cross(up, v.normalized)) * (d.radius + 2.2f - aside.magnitude)); break;
                    case CrewSenses.Kind.Engine: var j = Vector3.ProjectOnPlane(d.way, up).normalized; float x = Vector3.Dot(off, j); var s2 = off - j * x; if (x < -.5f || x > d.radius || s2.magnitude > 1.2f + x * .22f) break; Bid(Act.Aside, 1.1f, "engine", At + (s2.magnitude > .1f ? s2.normalized : Vector3.Cross(up, j)) * (2.6f + x * .22f - s2.magnitude)); break;
                }
            }
            if (pick == Act.Work && !Hurt) foreach (var b in All) if (b != this && b.Down && (b.helper == null || b.helper == this) && b.Team == Team) { float d = (b.At - At).magnitude; if (d > 60) continue; float s = .95f - d / 120f; if (s > best) { best = s; pick = Act.Help; why = "mate"; who = b; to = b.At; } }
            if (Time.time < flatTill && pick == Act.Cover) return;
            if (pick == Act.Cover) { if (act == Act.Cover && set) { if ((At - W(goal)).magnitude < .4f) { act = Act.Flat; flatTill = Time.time + 2.5f; } return; } if (Shelter(from, soon, up, out var g)) to = g; else { pick = soon < 4 ? Act.Flat : Act.Run; var off = Vector3.ProjectOnPlane(At - (from?.aim != null ? from.aim.CoM : from?.at ?? At), up); to = At + (off.sqrMagnitude > .1f ? off.normalized : frame.right) * 18f; } }
            if (pick != Act.Work) calm = Time.time + (pick == Act.Help || pick == Act.Aside ? .4f : 3f) * Nerve; else if (Time.time < calm && act != Act.Work) return;
            if (mate != null && who != mate) { if (mate.helper == this) mate.helper = null; mate = null; } if (who != null) { mate = who; who.helper = this; }
            if (pick != act || pick == Act.Help || pick == Act.Aside) goal = L(to); set = pick != Act.Work; act = pick; Why = why; if (act == Act.Flat) flatTill = Time.time + 2.5f;
        }
        /// <summary>The nearest spot with something solid between them and the danger, reachable in time and not beside fuel or warheads.</summary>
        bool Shelter(CrewSenses.Danger d, float time, Vector3 up, out Vector3 at)
        {
            at = At; if (d == null) return false; float best = 1e9f; var src = d.at; if (d.kind == CrewSenses.Kind.Missile && d.way.sqrMagnitude > 1) src = At - d.way.normalized * 40f; float reach = Mathf.Min(30f, Mathf.Max(0, time - .6f) * 2.6f);
            foreach (var r in new[] { 2f, 5f, 9f, 14f, 20f }) { if (r > reach) break; for (int i = 0; i < 12; i++)
            {
                var q = At + Quaternion.AngleAxis(i * 30 + r * 7, up) * Vector3.ProjectOnPlane(frame.up, up).normalized * r; if (!Physics.Raycast(q + up * 2f, -up, out var g, 6f, 1 << 15, QueryTriggerInteraction.Ignore)) continue; q = g.point; var eye = q + up * .35f; if (Physics.CheckSphere(eye, .22f, 1 << 0, QueryTriggerInteraction.Ignore)) continue;
                if (!Physics.Linecast(eye, src, out var h, (1 << 0) | (1 << 15), QueryTriggerInteraction.Ignore) || (h.point - src).magnitude < 1f) continue; var part = h.collider.GetComponentInParent<Part>(); float cost = r; if (part != null) { if (part.vessel == d.by) continue; if (part.vessel.parts.Any(p => p.Resources.Any(k => k.resourceName == "LiquidFuel" && k.amount > 200)) || part.FindModuleImplementing<MissileBase>() != null) cost += 14; }
                if (cost < best) { best = cost; at = q; }
            } if (best < r + 1) break; }
            return best < 1e8f;
        }

        // ---------------- doing: true while the brain moves the body
        /// <summary>at and yaw are the caller's; when this returns true the pose is already set for this frame.</summary>
        public bool Tick(float dt, bool seen, LoaderCrew.Rig rig, ref Vector3 pos, ref float yaw, ref float walk, Vector3 up, Func<Vector3, float> heading, Func<Vector3, Vector3, float, Vector3> steer, Func<Vector3, Vector3> floor)
        {
            At = pos; if (Time.time >= next) { next = Time.time + .3f; Think(up); } bool lie = act == Act.Flat || act == Act.Down; prone = Mathf.MoveTowards(prone, lie ? 1 : 0, dt * (act == Act.Down ? 4f : 2.6f)); if (act == Act.Work && prone <= 0) return false;
            float go = 0; Vector3 face = Vector3.zero; bool kneel = false; phase += dt;
            if (act == Act.Down) { if (helped >= 1) { Patched = true; act = Act.Work; Why = ""; if (helper != null) { helper.mate = null; helper = null; } calm = 0; } }
            else if (!lie && prone < .15f && act != Act.Work)
            {
                var g = act == Act.Help && mate != null ? mate.At : W(goal); var d = Vector3.ProjectOnPlane(g - pos, up); float far = d.magnitude, stop = act == Act.Help ? .5f : .1f; if (far > stop) { var dir = steer(pos, d / far, far); go = Mathf.Min((act == Act.Aside ? 2.4f : 2.9f) * (Hurt ? .55f : 1), far * 6); pos += dir * Mathf.Min(go * dt, far); face = dir; }
                else if (act == Act.Help && mate != null) { kneel = true; face = d; mate.helped += dt / 6f; if (!mate.Down) { act = Act.Work; mate = null; } }
            }
            var f = floor(pos); pos += up * Mathf.Clamp(Vector3.Dot(f - pos, up), -3 * dt, 3 * dt); At = pos; if (face.sqrMagnitude > 1e-4f) yaw = Mathf.MoveTowardsAngle(yaw, heading(face), 520 * dt); var fwd = Quaternion.AngleAxis(yaw, up) * Vector3.ProjectOnPlane(frame.up, up).normalized; var right = Vector3.Cross(up, fwd); walk += go * dt / .40f * Mathf.PI * 2; if (!seen) return true;
            var stand = Quaternion.LookRotation(fwd, up);
            if (prone > 0)
            {   // down on the belly, hands over the head; a hurt one lies on the back and holds the side
                bool back = act == Act.Down || Hurt && !Patched; float u = prone * prone * (3 - 2 * prone); var rot = Quaternion.Slerp(stand, back ? Quaternion.LookRotation(up, -fwd) : Quaternion.LookRotation(-up, fwd), u); var head = back ? -fwd : fwd; var hip = pos + up * Mathf.Lerp(.27f, .13f, u); float br = Mathf.Sin(phase * 3) * .012f;
                Vector3 hl = back ? hip + up * (.12f + br) + right * .02f + head * .08f : hip + head * .42f - right * .07f + up * .10f, hr = back ? hip + up * (.12f + br) + right * .10f + head * .10f : hip + head * .42f + right * .07f + up * .10f; Vector3 sl = pos + up * .3f - right * .2f, sr = pos + up * .3f + right * .2f;
                rig.Body(hip, rot, Vector3.Lerp(sl, hl, u), Vector3.Lerp(sr, hr, u), Vector3.Lerp(pos - right * .06f, pos - head * .24f - right * .08f + up * .05f, u), Vector3.Lerp(pos + right * .06f, pos - head * .24f + right * .08f + up * .05f, u), 10 * (1 - u), 0); return true;
            }
            if (kneel) { var hip = pos + up * .19f; float m = Mathf.Sin(phase * 5) * .03f; var c = mate != null ? mate.At + up * .2f : pos + fwd * .4f + up * .15f; var reach = pos + up * .24f + Vector3.ClampMagnitude(c - pos - up * .24f, .33f); rig.Body(hip, stand, reach - right * .06f + up * m, reach + right * .06f - up * m, pos + fwd * .08f - right * .07f, pos - fwd * .14f + right * .07f, 24, -12); return true; }
            rig.Pose(pos + up * (Mathf.Abs(Mathf.Sin(walk)) * .03f), stand, null, null, walk, Mathf.Clamp01(go / 1.1f) * 1.35f, false, go > .3f ? 17 : 4, 0); return true;
        }
        public float Pace => Hurt ? .6f : 1f;
    }
}
