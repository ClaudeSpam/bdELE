using System.Collections.Generic;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>A runway end seen from the aeroplane this tick: along = metres past the threshold, side = metres right of the centre line, height above the surface.</summary>
    public struct Strip
    {
        public Vector3 dir, right, up; public float along, side, height, length, width;
        public Vector3 Level(float a, float s) => dir * a + right * s;
    }

    /// <summary>
    /// Take-off, circuit, approach, landing and taxi. Speeds, distances, turn sizes, flare height and nose angle come from the airframe, so a light prop and
    /// a loaded airlifter each fly their own numbers. Positions are runway coordinates, so nothing depends on where the game keeps its origin.
    /// </summary>
    public class AirportOps
    {
        public const float Glide = 3f; readonly float tanG = Mathf.Tan(Glide * Mathf.Deg2Rad);
        public string phase = "", why = ""; float brk, vWas, slow; float t, stable, touch, flareFrom, floatTime, aim, att0; public bool cleared = true; public float speed;
        public int tries;
        void To(string p) { if (phase == p) return; phase = p; t = 0; }

        // ---------------- take-off ----------------
        public static float TakeoffRun(PilotSense s, Airframe a) { float vr = a.Rotate(s.rho, s.mass, s.g), acc = Mathf.Max(0.4f, 0.62f * s.maxThrust / s.mass - 0.4f); return vr * vr / (2 * acc) * 1.15f + vr * 3f; }
        public static float LandingRun(PilotSense s, Airframe a, float rho) { float v = a.Approach(rho, s.mass, s.g); return v * v / (2 * 2.6f) + v * 5f; }

        /// <summary>Rolls, rotates, climbs out and cleans up. True when finished (safely away).</summary>
        public bool Takeoff(PilotSense s, Airframe a, FlightCore c, PilotOut o, Strip r, float clearHeight = 150f)
        {
            t += s.dt; float vr = a.Rotate(s.rho, s.mass, s.g), drift = Vector3.Dot(s.vel, r.right); o.gear = true; o.flaps = true; o.brake = false; o.airbrake = false;
            if (phase != "roll" && phase != "rotate" && phase != "climb") { To("spool"); }
            speed = vr;
            if (phase == "spool") { o.throttle = Mathf.MoveTowards(o.throttle, 1f, 0.8f * s.dt); o.brake = true; o.brakeForce = 1f; o.pitch = o.roll = 0; Steer(s, o, r.dir, r.side, drift, 0.5f); if (s.thrust > 0.45f * s.maxThrust || t > 6f) To("roll"); return false; }
            o.throttle = 1f;
            if (s.ground)
            {
                float yawErr = SteerRunway(s, a, c, o, r, drift);
                if (s.V < vr) { att0 = s.Pitch; To("roll"); float p = Mathf.Clamp(-0.25f * s.pr, -0.2f, 0.2f); o.pitch = p; Level(s, a, o); return false; }
                To("rotate");
                float target = Mathf.Min(att0 + (a.Agile ? 4f : 2.6f) * t, Mathf.Min(a.tailStrike - 1.5f, a.Agile ? 12f : 10f)); target = Mathf.Max(target, att0);
                Attitude(s, a, c, o, r.dir, target); o.throttle = 1f; Steer2(s, o, yawErr); return false;
            }
            To("climb"); float v2 = vr * 1.18f, climb = Mathf.Clamp((s.V - vr) * 0.6f + 3f, 2f, a.Agile ? 40f : 12f);
            Vector3 A = r.right * FlightCore.Line(s, r.side, drift, 1f, 3f) + s.up * Mathf.Clamp((climb - s.Climb) * 0.8f, -3f, 5f);
            c.Fly(s, a, A, FlightCore.Hold(s, v2 * 1.5f), o, r.height < 40 ? 12f : 25f, false, 1.8f); if (s.V < v2 * 1.4f) o.throttle = 1f; o.airbrake = false;
            o.gear = !(s.Climb > 1f && s.agl > 20f); o.flaps = s.V < v2 * 1.25f;
            return s.agl > clearHeight && s.V > v2;
        }

        static float Steer(PilotSense s, PilotOut o, Vector3 dir, float side, float drift, float max, float light = 0)
        {   // + = the nose must go right
            float head = FlightCore.About(FlightCore.Off(s.nose, s.up).normalized, dir, -s.up), look = 12f + 1.6f * s.V, want = Mathf.Atan2(-side - drift * 0.6f, look) * Mathf.Rad2Deg, e = head + Mathf.Clamp(want, -30f, 30f), fade = Mathf.Clamp(9f / Mathf.Max(3f, s.V), 0.05f, 1f);
            float cmd = Mathf.Clamp(e * 0.05f * fade * 1.6f - s.yr * 0.5f * fade, -max, max);
            // a light, short aeroplane needs a firmer hand at speed, but never so much wheel that it would tip over: at most 2.5 m/s² sideways
            if (light > 0 && s.V > 12f) { float d = Mathf.Clamp(130f / s.V, 1f, 35f), e2 = head + Mathf.Clamp(want, -150f / s.V, 150f / s.V), most = Mathf.Min(max, 2.5f * light / (s.V * s.V) * Mathf.Rad2Deg / d), hard = Mathf.Clamp((0.3f * e2 - 12f * s.yr) / d, -most, most); cmd = Mathf.Lerp(cmd, hard, (s.V - 12f) / 15f); }
            o.steer = -cmd; return e;
        }
        public static float tRud = 1f, tBrake = 1f, tSteer = 1f, tAir = 1f, tNose = 0.4f, tMain = 1.8f;      // for tests
        static float SteerRunway(PilotSense s, Airframe a, FlightCore c, PilotOut o, Strip r, float drift)
        {
            float e = Steer(s, o, r.dir, r.side, drift, 1f, a.Agile ? a.wheelbase : 0), B = a.Power(1, s.q); // the wheels do most of the steering: a rudder that answers too hard swings the tail out
            float lim = s.ground ? Mathf.Clamp(s.V / 45f, 0.15f, a.Agile ? 1f : 0.6f) : 1f, gain = s.ground ? Mathf.Min(1.6f / Mathf.Max(B, 0.15f), a.Agile ? Mathf.Lerp(4f, 1.6f, (s.V - 30f) / 40f) : 2f) : 1.6f / Mathf.Max(B, 0.15f); o.yaw = Mathf.Clamp((e * Mathf.Deg2Rad * 1.2f - s.yr) * gain, -lim, lim) * tRud; o.steer *= tSteer; return e;
        }
        static void Steer2(PilotSense s, PilotOut o, float e) { }
        static void Level(PilotSense s, Airframe a, PilotOut o) => o.roll = Mathf.Clamp((-s.Bank * Mathf.Deg2Rad * 1.5f - s.rr) * 1.5f / Mathf.Max(a.Power(2, s.q), 0.15f), -1f, 1f);
        /// <summary>Hold a nose angle with the wings level, on or just off the ground.</summary>
        static void Attitude(PilotSense s, Airframe a, FlightCore c, PilotOut o, Vector3 dir, float deg)
        {
            float keepYaw = o.yaw, thr = o.throttle; Vector3 d = dir * Mathf.Cos(deg * Mathf.Deg2Rad) + s.up * Mathf.Sin(deg * Mathf.Deg2Rad); c.Point(s, a, d, Vector3.zero, s.up, 0, o, 2.2f); if (s.ground) o.yaw = keepYaw; o.throttle = thr;
        }

        // ---------------- getting to the final ----------------
        /// <summary>Clears for a new landing.</summary>
        public void BeginLanding() { phase = ""; stable = 0; tries = 0; To("join"); }

        /// <summary>The shortest turn - straight - turn path that joins the final heading down the runway, for a given turn radius. Always flyable, from anywhere.</summary>
        float R, head, len, arc1, arc2; int s1, s2, stage; Vector2 c1, c2, t1; float entry;
        static Vector2 Side(float h) => new Vector2(-Mathf.Sin(h), Mathf.Cos(h)); static float Wrap(float a) => Mathf.Repeat(a, 2f * Mathf.PI);
        void Plan(PilotSense s, Airframe a, Strip r)
        {
            float v = Mathf.Max(a.Approach(s.rho, s.mass, s.g) * 1.35f, Mathf.Min(s.V * 0.85f, a.Approach(s.rho, s.mass, s.g) * 1.8f)); R = v * v / (s.g * Mathf.Tan(Mathf.Min(a.MaxBank, 28f) * Mathf.Deg2Rad)) * 1.2f; entry = -Final(s, a, 0) - 0.4f * R;
            Vector2 me = new Vector2(r.along, r.side), d0 = Cs(s, r); me += d0 * s.V * 2f; float th = Mathf.Atan2(d0.y, d0.x), best = float.MaxValue; Vector2 end = new Vector2(entry, 0);
            foreach (int a1 in new[] { 1, -1 }) foreach (int a2 in new[] { 1, -1 })
                {
                    Vector2 A = me + Side(th) * (a1 * R), B = end + new Vector2(0, a2 * R), d = B - A; float m = d.magnitude, h = Mathf.Atan2(d.y, d.x), l = m; if (a1 != a2) { if (m < 2f * R) continue; h += a1 * Mathf.Asin(2f * R / m); l = Mathf.Sqrt(m * m - 4f * R * R); }
                    float u1 = Wrap(a1 * (h - th)), u2 = Wrap(a2 * -h); if (u1 > 6.2f) u1 = 0; if (u2 > 6.2f) u2 = 0; float total = R * (u1 + u2) + l; if (total >= best) continue;
                    best = total; s1 = a1; s2 = a2; c1 = A; c2 = B; head = h; len = l; arc1 = u1; arc2 = u2; t1 = A - Side(h) * (a1 * R);
                }
            stage = arc1 > 0.06f ? 0 : 1;
        }
        float ArcLeft(int sg, float to, Vector2 crs) { float u = Wrap(sg * (to - Mathf.Atan2(crs.y, crs.x))); return u > 5.2f ? 0 : u; }
        /// <summary>Metres still to fly to the start of the final.</summary>
        float PathLeft(Strip r, Vector2 crs) { if (stage == 0) return R * (ArcLeft(s1, head, crs) + arc2) + len; Vector2 h = new Vector2(Mathf.Cos(head), Mathf.Sin(head)); return stage == 1 ? Mathf.Max(0, len - Vector2.Dot(new Vector2(r.along, r.side) - t1, h)) + R * arc2 : R * ArcLeft(s2, 0, crs); }
        /// <summary>Sideways acceleration (right +) that follows the path.</summary>
        float Follow(PilotSense s, Strip r, Vector2 crs, out float miss)
        {
            Vector2 me = new Vector2(r.along, r.side), h = new Vector2(Mathf.Cos(head), Mathf.Sin(head)); float lead = s.V * 1.3f; miss = 0;
            if (stage == 0 && ArcLeft(s1, head, crs) * R < lead) stage = 1;
            if (stage == 1 && Vector2.Dot(me - t1, h) > len - lead * (arc2 > 0.1f ? 1f : 0f)) stage = 2;
            if (stage == 2 && ArcLeft(s2, 0, crs) * R < lead) { stage = 3; return 0; }
            if (stage == 1) { float side = Vector2.Dot(me - t1, Side(head)), dr = s.V * Vector2.Dot(crs, Side(head)); miss = Mathf.Abs(side); return FlightCore.Line(s, side, dr, 0.8f, 5f); }
            int sg = stage == 0 ? s1 : s2; Vector2 o = me - (stage == 0 ? c1 : c2); float d = o.magnitude, e = d - R, er = s.V * Vector2.Dot(crs, o / Mathf.Max(1f, d)), w = 0.1f; miss = Mathf.Abs(e); return sg * Mathf.Clamp(s.V * s.V / R + w * w * Mathf.Clamp(e, -400f, 400f) + 1.5f * w * er, -1f, 8f);
        }
        static Vector2 Cs(PilotSense s, Strip r) { Vector2 v = new Vector2(Vector3.Dot(s.vel, r.dir), Vector3.Dot(s.vel, r.right)); return v.sqrMagnitude > 1 ? v.normalized : Vector2.right; }
        static float Final(PilotSense s, Airframe a, float unused) => Mathf.Clamp(a.Approach(s.rho, s.mass, s.g) * 55f, 2200f, 6500f);
        float Gate(PilotSense s, Airframe a) => Final(s, a, 0) * tanG;

        /// <summary>Everything from "somewhere in the sky" to stopped on the runway. True when slow enough to turn off.</summary>
        public bool Land(PilotSense s, Airframe a, FlightCore c, PilotOut o, Strip r)
        {
            t += s.dt; float va = a.Approach(s.rho, s.mass, s.g), drift = Vector3.Dot(s.vel, r.right), vx = Vector3.Dot(s.vel, r.dir); aim = Mathf.Clamp(r.length * 0.1f, 60f, 300f); speed = va; o.brake = false;
            float fin = Final(s, a, 0), bank = Mathf.Min(a.MaxBank, 30f);
            switch (phase)
            {
                case "join":
                    {
                        Plan(s, a, r); Vector2 crs = Cs(s, r); float need = r.height - Gate(s, a) - PathLeft(r, crs) * 0.085f; o.gear = o.flaps = false;
                        if (need < 60f || t > 900f) { To("circuit"); goto case "circuit"; }
                        // too high to get down on the way: circle down first
                        why = "circling down"; float vh = va * 1.6f; Vector3 A = Vector3.Cross(s.up, s.vel / Mathf.Max(1f, s.V)) * (s.g * Mathf.Tan(24f * Mathf.Deg2Rad)) + s.up * FlightCore.Height(s, -need, 5f, Mathf.Clamp(s.V * 0.14f, 6f, 28f)); c.Fly(s, a, A, FlightCore.Hold(s, vh, 4f), o, bank, false, 2.5f); return false;
                    }
                case "circuit":
                    {
                        Vector2 crs = Cs(s, r); float side = Follow(s, r, crs, out float miss); if (stage == 3) { To("final"); goto case "final"; } if (miss > R * 0.6f + 200f) { To("join"); return false; }
                        float left = PathLeft(r, crs), vc = left > 30000f ? Mathf.Max(va * 1.8f, Mathf.Min(a.topSpeed * 0.7f, 260f)) : left > 9000f ? va * 1.6f : va * 1.35f, gate = Gate(s, a) + 0.4f * R * tanG;
                        float h = Mathf.Min(gate + left * Mathf.Tan(4f * Mathf.Deg2Rad), Mathf.Max(gate + 150f, r.height)); if (left < 2.5f * R) h = gate + left * 0.02f;
                        Vector3 A = Vector3.Cross(s.up, FlightCore.Off(s.vel, s.up).normalized) * side + s.up * FlightCore.Height(s, h - r.height, 8f, Mathf.Clamp(s.V * 0.12f, 6f, 25f)); c.Fly(s, a, A, FlightCore.Hold(s, vc, 4f), o, bank + 5f, false, 2.5f);
                        o.gear = left < 3000f && s.V < va * 1.7f; o.flaps = s.V < va * 1.5f; why = $"{(left - entry) / 1000f:F0} km to run"; return false;
                    }
                case "final":
                    {
                        float path0 = Mathf.Max(0, (aim - r.along) * tanG), he = path0 - r.height, vs = -vx * tanG, sink = Mathf.Clamp(vs + 0.22f * he, -Mathf.Max(3.5f, s.V * 0.115f), 2f); o.gear = true; o.flaps = true;
                        float far = aim - r.along, off = Vector2.Angle(Cs(s, r), Vector2.right);
                        if (off > 100f || (off > 40f && far < fin * 0.5f && r.height > 60f)) { To("join"); return false; }                                         // pointing the wrong way: fly the circuit again
                        Vector3 swing = off > 18f ? FlightCore.Off(FlightCore.Toward(s, r.Level(1f, -Mathf.Clamp(r.side / Mathf.Max(300f, 6f * s.V), -1f, 1f)), a.Agile ? 0.4f : 0.16f), s.up) : r.right * FlightCore.Line(s, r.side, drift, 1.15f, 3.5f);
                        Vector3 A = swing + s.up * Mathf.Clamp((sink - s.Climb) * 0.9f, -3f, 4f); c.Fly(s, a, A, FlightCore.Hold(s, far > fin ? va * 1.2f : va, 3f), o, r.height < 60 ? 12f : bank, false, 1.8f);
                        why = $"{far / 1000f:F1} km";
                        bool bad = Mathf.Abs(r.side) > Mathf.Max(8f, far * 0.05f) || Mathf.Abs(he) > Mathf.Max(8f, far * 0.03f) || s.V > va * 1.3f || s.V < va * 0.85f; stable = bad ? 0 : stable + s.dt;
                        if (r.height < Mathf.Max(45f, 0) && far < 1500f && far > 200f && bad && Mathf.Abs(r.side) > 15f) return Around(s, "not lined up"); if (r.height < 60f && s.V > va * 1.45f) return Around(s, "too fast");
                        if (far < 1200f && !cleared) return Around(s, "runway not clear"); if (r.along > r.length * 0.45f && !s.ground) return Around(s, "too long");
                        float flare = Mathf.Clamp((-s.Climb - 0.5f) / 0.3f - s.Climb * (a.Agile ? 0.5f : 1.1f), 3f, 32f) + a.gearHeight; if (r.height < flare) { flareFrom = s.Climb; floatTime = 0; To("flare"); }
                        if (s.ground) To("rollout"); return false;
                    }
                case "flare":
                    {
                        floatTime += s.dt; float h = Mathf.Max(0, r.height - a.gearHeight), sink = -Mathf.Clamp(0.45f + h * 0.28f, 0.45f, Mathf.Max(1f, -flareFrom)); o.gear = o.flaps = true;
                        Vector3 A = r.right * FlightCore.Line(s, r.side, drift, 1.5f, 2f) + s.up * Mathf.Clamp((sink - s.Climb) * 1.6f, -2.5f, 4f); c.Fly(s, a, A, 0, o, 6f, false, 1.7f); o.airbrake = false;
                        float top = a.tailStrike - 2f; if (s.Pitch > top) o.pitch = Mathf.Min(o.pitch, (top - s.Pitch) * 0.1f - s.pr);
                        o.throttle = h > 3f && s.V < va * 0.95f ? o.throttle : Mathf.MoveTowards(o.throttle, 0, 0.8f * s.dt); why = "";
                        if (s.ground) { To("rollout"); touch = 0; } else if (r.along > r.length * 0.6f) return Around(s, "floated too far"); return false;
                    }
                case "rollout":
                    {
                        touch += s.dt; o.throttle = 0; o.airbrake = tAir > 0; o.flaps = s.V > 30; o.gear = true; SteerRunway(s, a, c, o, r, drift); Level(s, a, o);
                        if (!s.ground && r.height > 6f + a.gearHeight && s.V > va * 0.9f) { flareFrom = -2f; To("flare"); return false; }
                        if (a.Agile && s.V > 22f && s.Pitch > 1.5f) Attitude(s, a, c, o, r.dir, Mathf.Max(0f, s.Pitch - 4f)); else o.pitch = Mathf.Clamp(-0.8f * s.pr - (s.Pitch > 2f ? 0.05f + (a.Agile ? 0.035f : 0.012f) * (s.Pitch - 2f) : 0f), a.Agile ? -0.5f : -0.3f, 0.3f);                          // let the nose down gently
                        float leftOver = Mathf.Max(30f, r.length - r.along - 150f), need = s.V * s.V / (2 * leftOver); // brake for a steady slowing down, not a fixed pressure: locked wheels have no side grip and a light aeroplane swings round
                        bool swing = s.V > 12f && (Mathf.Abs(s.yr) > 0.12f || Mathf.Abs(s.Bank) > 4f); o.brake = touch > 1.2f && s.ground && !swing && tBrake > 0; if (touch <= s.dt * 1.5f) { brk = 0.1f; vWas = s.V; slow = 0; } slow = Mathf.Lerp(slow, (vWas - s.V) / Mathf.Max(0.001f, s.dt), s.dt * 5f); vWas = s.V;
                        float goal = Mathf.Clamp(need * 1.3f, a.Agile ? 2f : 1.6f, 4f); if (o.brake) brk = Mathf.Clamp(brk + Mathf.Clamp((goal - slow) * 0.25f, -0.6f, 0.3f) * s.dt, 0.03f, 1f); o.brakeForce = brk; why = $"{s.V:F0} m/s"; return s.V < 9f;
                    }
                default:
                    {
                        o.throttle = 1f; o.airbrake = false; o.brake = false; float climb = Mathf.Clamp((s.V - va * 0.85f) * 0.6f + 2f, 1f, 12f); Vector3 A = r.right * FlightCore.Line(s, r.side, drift, 0.7f, 3f) + s.up * Mathf.Clamp((climb - s.Climb) * 0.8f, -2f, 5f);
                        c.Fly(s, a, A, FlightCore.Hold(s, va * 1.35f), o, 20f, false, 2f); if (s.V < va * 1.25f) o.throttle = 1f; o.airbrake = false; o.gear = s.Climb < 2f || s.agl < 30f; o.flaps = true; if (r.height > 130f && s.V > va * 1.1f) { To("join"); } return false;
                    }
            }
        }
        bool Around(PilotSense s, string reason) { why = reason; tries++; To("go-around"); return false; }

        // ---------------- taxi ----------------
        /// <summary>Follow a ground path (world offsets from the aeroplane, nearest first). Slows for corners and whatever is ahead. True when at the end.</summary>
        public bool Taxi(PilotSense s, Airframe a, PilotOut o, List<Vector3> pts, float clearAhead, float maxSpeed = 14f)
        {
            t += s.dt; o.pitch = o.yaw = o.roll = 0; o.gear = true; o.airbrake = false; o.flaps = false; if (pts.Count == 0) { Stop(s, o); return s.V < 0.4f; }
            float rad = Mathf.Max(4f, a.wheelbase * 0.6f); while (pts.Count > 1 && (Flat(pts[0], s.up).magnitude < rad || (Flat(pts[0], s.up).magnitude < rad * 2.5f && Flat(pts[0], s.up).magnitude < Flat(pts[1], s.up).magnitude + 1f && Vector3.Dot(pts[0], pts[1] - pts[0]) < 0))) pts.RemoveAt(0);
            float look = Mathf.Max(a.wheelbase * 0.9f, 4f + s.V * 1.1f), left = 0; Vector3 at = Vector3.zero, goal = Flat(pts[pts.Count - 1], s.up); bool got = false;
            foreach (var q0 in pts) { Vector3 q = Flat(q0, s.up); float d = (q - at).magnitude; if (!got && left + d >= look) { goal = at + (q - at) * ((look - left) / Mathf.Max(0.01f, d)); got = true; } left += d; at = q; }
            Vector3 fwd = FlightCore.Off(s.nose, s.up).normalized; float e = FlightCore.About(fwd, goal.normalized, -s.up), bend = 0; at = Vector3.zero; Vector3 was = fwd; float run = 0, vmax = maxSpeed;
            foreach (var q0 in pts) { Vector3 q = Flat(q0, s.up), d = q - at; if (d.magnitude < 0.5f) continue; bend = Vector3.Angle(was, d); float vc = Mathf.Lerp(maxSpeed, 3.2f, Mathf.Clamp01(bend / 60f)); vmax = Mathf.Min(vmax, Mathf.Sqrt(vc * vc + 2f * 0.8f * Mathf.Max(0, run - 2f))); run += d.magnitude; at = q; was = d; }
            vmax = Mathf.Min(vmax, Mathf.Lerp(maxSpeed, 3f, Mathf.Clamp01(Mathf.Abs(e) / 45f))); vmax = Mathf.Min(vmax, Mathf.Sqrt(2f * 0.7f * Mathf.Max(0, left - 1f)) + 0.3f); vmax = Mathf.Min(vmax, Mathf.Sqrt(2f * 1f * Mathf.Max(0, clearAhead - a.length * 0.5f - 6f)));
            o.steer = -Mathf.Clamp(e / 28f - s.yr * 0.4f, -1f, 1f); speed = vmax;
            float al = Mathf.Clamp((vmax - s.V) * 0.5f, -2f, 0.7f), thr = Mathf.Clamp((al * s.mass + 0.02f * 9.8f * s.mass) / Mathf.Max(1f, s.maxThrust), 0f, 0.6f); o.throttle = Mathf.MoveTowards(o.throttle, vmax < 0.2f ? 0 : s.V < 0.5f && vmax > 1f ? Mathf.Min(0.8f, Mathf.Max(thr, o.throttle + 0.02f)) : thr, 0.25f * s.dt);
            o.brake = s.V > vmax + 0.8f || vmax < 0.35f; o.brakeForce = Mathf.Clamp01((s.V - vmax) * 0.3f + 0.15f); if (o.brake) o.throttle = 0;
            if (left < 2.5f || (pts.Count == 1 && Vector3.Dot(goal, fwd) < 0 && left < 12f)) { Stop(s, o); return s.V < 0.4f; } return false;
        }
        static Vector3 Flat(Vector3 v, Vector3 up) => FlightCore.Off(v, up);
        public static void Stop(PilotSense s, PilotOut o) { o.throttle = 0; o.brake = true; o.brakeForce = 1f; o.steer = 0; o.pitch = o.yaw = o.roll = 0; }
    }
}
