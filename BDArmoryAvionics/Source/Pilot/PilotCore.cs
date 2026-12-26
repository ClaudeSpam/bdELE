using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>What the smart pilot feels this physics tick. World axes; SI units, tonnes, kN, kPa. No KSP types, so the same code flies in the offline simulator.</summary>
    public class PilotSense
    {
        public Vector3 pos, vel, acc, nose, top, right, up;
        public float g = 9.81f, dt = 0.02f, V, q, rho, mass, thrust, maxThrust, alt, agl, mach;
        public float pr, yr, rr;            // body rates, rad/s: pitch up, yaw right, roll right
        public bool ground;
        public float Bank => Mathf.Atan2(-Vector3.Dot(up, right), Vector3.Dot(up, top)) * Mathf.Rad2Deg;   // + = right wing down
        public float Pitch => Mathf.Asin(Mathf.Clamp(Vector3.Dot(nose, up), -1f, 1f)) * Mathf.Rad2Deg;
        public float Climb => Vector3.Dot(vel, up);
    }

    public class PilotOut { public float pitch, yaw, roll, throttle, steer; public bool brake, airbrake, gear = true, flaps; public float brakeForce = 1f; }

    /// <summary>What kind of aeroplane this is: predicted from its parts, then corrected by how it really behaves. Everything else is derived from this.</summary>
    public class Airframe
    {
        // predicted from the parts
        public float[] perKPa = { 0.3f, 0.1f, 0.6f }, fixedPower = { 0.05f, 0.05f, 0.05f };   // angular acceleration per full stick: per kPa, and from gyros and nozzles
        public float liftSlope = 30f;                       // m/s² of lift per radian per kPa at the scan mass
        public float scanMass = 10f, twr = 0.5f, span = 10f, length = 12f, wheelbase = 5f, tailStrike = 12f, tip = 30f, gearHeight = 1.5f;   // tip: nose angle at which the weight passes behind the main wheels; from there it sits on its tail and swings round
        public bool armed;
        public float[] slew = { 8f, 8f, 8f };                // how fast the control surfaces travel, full sticks per second
        // learned (damp = how strongly the air stops a rotation, per second for each kPa at 100 m/s)
        public float[] scale = { 1f, 1f, 1f }, damp = { 0f, 0f, 0f }; public float liftScale = 1f, liftZero, topSpeed, alphaCap = 90f; public float hours, trim;
        // the player's own limits (0 = work it out)
        public float userG, userAoA, userBank, aiG;

        public bool Agile => twr > 0.45f && scanMass < 45f;
        public float MaxG => userG > 0 ? userG : aiG > 0 ? Mathf.Min(aiG, OwnG) : OwnG;
        float OwnG => Agile ? Mathf.Clamp(5f + 5f * twr, 6f, 10f) : Mathf.Clamp(4.2f - scanMass / 80f, 2.2f, 4f);
        public float MaxAoA => Mathf.Min(alphaCap, userAoA > 0 ? userAoA : Agile ? 20f : 13f) * Mathf.Deg2Rad;
        public float MaxBank => userBank > 0 ? userBank : Agile ? 75f : 35f;
        public float Slope(float mass) => liftSlope * liftScale * scanMass / Mathf.Max(0.1f, mass);
        public float LiftAt(float q, float alpha, float mass) => q * (Slope(mass) * alpha + liftZero);
        public float MaxLift(float q, float mass) => Mathf.Max(0.1f, LiftAt(q, MaxAoA, mass));
        public float Stall(float rho, float mass, float g) { float per = Slope(mass) * MaxAoA + liftZero; return Mathf.Sqrt(2000f * g / Mathf.Max(0.02f, rho) / Mathf.Max(0.5f, per)); }
        /// <summary>Speed for the tightest quick turn: where the wing first reaches the G limit.</summary>
        public float Corner(float rho, float mass, float g) => Stall(rho, mass, g) * Mathf.Sqrt(MaxG);
        /// <summary>Speed at which level flight takes 55% of the up-elevator: any slower and too little is left to flare with.</summary>
        public float TrimSpeed(float rho, float mass, float g) => Mathf.Sqrt(2000f * Mathf.Max(0, trim) * mass * g / Mathf.Max(0.02f, rho) / 0.55f);
        public float Approach(float rho, float mass, float g) { float v = Mathf.Max(Stall(rho, mass, g) * 1.3f, 28f); return Mathf.Clamp(TrimSpeed(rho, mass, g), v, v * 1.6f); }
        public float Rotate(float rho, float mass, float g) => Mathf.Max(Stall(rho, mass, g) * 1.12f, 24f);
        public float Damping(int axis, float q, float V) => damp[axis] * q * 100f / Mathf.Max(20f, V);
        public float Power(int axis, float q) => Mathf.Max(0.03f, (perKPa[axis] * q + fixedPower[axis]) * scale[axis]);
    }

    /// <summary>
    /// Flies any aeroplane to a wanted acceleration. The wing's lift is pointed at what is needed (wanted turn plus gravity), so banking, pulling and
    /// levelling out all come from one rule. Angle of attack, G, bank and stall limits come from the airframe. The stick is found from predicted control
    /// strength, a running estimate of everything not predicted (trim, damage, uneven loads, wind), and a strength correction that can only move within
    /// sane bounds, so it can never learn itself backwards.
    /// </summary>
    public class FlightCore
    {
        readonly float[] uEff = new float[3], uLp = new float[3], rLp = new float[3], aLp = new float[3], aSlow = new float[3], uSlow = new float[3], other = new float[3], want = new float[3], last = new float[3], rSlow = new float[3], p00 = new float[3], p01 = new float[3], p11 = new float[3];
        float liftLp, alphaLp, dragLp, thr = -1f, satTime, accAlong; bool started;
        public float alpha, beta, load, phiError, aimed;                       // for displays and tests
        public float Drag => dragLp;
        public void Reset() { started = false; thr = -1f; for (int i = 0; i < 3; i++) uEff[i] = uLp[i] = other[i] = want[i] = 0; }

        public static Vector3 Off(Vector3 v, Vector3 n) => v - n * Vector3.Dot(v, n);
        public static Vector3 Turn(Vector3 v, Vector3 axis, float deg) { float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r); return v * c + Vector3.Cross(v, axis) * s + axis * (Vector3.Dot(axis, v) * (1 - c)); }
        /// <summary>A level direction turned right by so many degrees.</summary>
        public static Vector3 Right(Vector3 v, Vector3 up, float deg) => Turn(v, up, -deg);
        /// <summary>Angle from a to b about the axis, degrees, + = clockwise looking along the axis (a right roll or right turn).</summary>
        public static float About(Vector3 a, Vector3 b, Vector3 axis) => Mathf.Atan2(Vector3.Dot(b, Vector3.Cross(a, axis)) * 1f, Vector3.Dot(a, b)) * Mathf.Rad2Deg;

        public void Observe(PilotSense s, Airframe a)
        {
            float dt = s.dt, V = Mathf.Max(s.V, 1f);
            alpha = Mathf.Atan2(-Vector3.Dot(s.vel, s.top), Vector3.Dot(s.vel, s.nose)); beta = Mathf.Atan2(Vector3.Dot(s.vel, s.right), Mathf.Max(1f, Vector3.Dot(s.vel, s.nose)));
            load = Vector3.Dot(s.acc + s.up * s.g, s.top);
            float[] r = { s.pr, s.yr, s.rr };
            if (!started) { started = true; liftLp = load; alphaLp = alpha; for (int i = 0; i < 3; i++) { rLp[i] = r[i]; rSlow[i] = r[i]; p00[i] = p11[i] = 0.5f; p01[i] = 0; aLp[i] = aSlow[i] = uSlow[i] = 0; last[i] = r[i]; want[i] = r[i]; } }
            float k = Mathf.Min(1f, dt / 0.08f), ks = Mathf.Min(1f, dt / 0.8f);
            liftLp += (load - liftLp) * k; alphaLp += (alpha - alphaLp) * k;
            bool air = !s.ground && s.q > 0.3f;
            for (int i = 0; i < 3; i++)
            {
                float acc = (r[i] - last[i]) / dt; last[i] = r[i];
                aLp[i] += (acc - aLp[i]) * k; uLp[i] += (uEff[i] - uLp[i]) * k;
                rLp[i] += (r[i] - rLp[i]) * k; float B = a.Power(i, s.q), D = a.Damping(i, s.q, V), miss = aLp[i] - B * uLp[i] + D * rLp[i];
                other[i] += (Mathf.Clamp(miss, -20f, 20f) - other[i]) * Mathf.Min(1f, dt / 0.12f);
                aSlow[i] += (aLp[i] - aSlow[i]) * ks; uSlow[i] += (uLp[i] - uSlow[i]) * ks; rSlow[i] += (rLp[i] - rSlow[i]) * ks;
                if (air)
                {   // strength correction from the quick part of the motion only
                    // strength and damping are fitted together: judged on its own, a well damped aeroplane looks like one with weak controls
                    float x = (uLp[i] - uSlow[i]) * B / a.scale[i], z = -(rLp[i] - rSlow[i]) * s.q * 100f / Mathf.Max(20f, V), y = aLp[i] - aSlow[i];
                    if (Mathf.Abs(uLp[i] - uSlow[i]) > 0.03f)
                    {
                        float n = 1f / (0.2f + 0.05f * (x * x + z * z)); x *= n; z *= n; y *= n;                     // big swings count, but do not shout
                        float gx = p00[i] * x + p01[i] * z, gz = p01[i] * x + p11[i] * z, den = 1f + x * gx + z * gz, err = (y - a.scale[i] * x - a.damp[i] * z) / den;
                        a.scale[i] = Mathf.Clamp(a.scale[i] + gx * err, i == 2 ? 0.06f : 0.15f, 2.5f); a.damp[i] = Mathf.Clamp(a.damp[i] + gz * err, 0f, 12f);
                        const float keep = 1f / 0.9985f; p00[i] = Mathf.Min((p00[i] - gx * gx / den) * keep, 0.5f); p11[i] = Mathf.Min((p11[i] - gz * gz / den) * keep, 0.5f); p01[i] = (p01[i] - gx * gz / den) * keep; float lim = 0.98f * Mathf.Sqrt(Mathf.Max(0, p00[i] * p11[i])); p01[i] = Mathf.Clamp(p01[i], -lim, lim);
                    }
                }
            }
            if (air && s.q > 1f)
            {   // the wing: slope from pulling, zero point from cruising
                float slope = a.Slope(s.mass), pred = s.q * (slope * alphaLp + a.liftZero), e = liftLp - pred;
                if (Mathf.Abs(alphaLp) > 0.05f && Mathf.Abs(alphaLp) < 0.3f) a.liftScale = Mathf.Clamp(a.liftScale + 0.15f * dt * e / (s.q * slope * alphaLp) * a.liftScale, 0.35f, 3f);
                else a.liftZero = Mathf.Clamp(a.liftZero + 0.15f * dt * e / s.q, -0.08f * a.liftSlope, 0.12f * a.liftSlope);
            }
            Vector3 d = s.V > 5 ? s.vel / V : s.nose; accAlong += (Vector3.Dot(s.acc, d) - accAlong) * Mathf.Min(1f, dt / 0.3f);
            float drag = s.thrust * Mathf.Cos(alpha) - s.mass * (accAlong + s.g * Vector3.Dot(d, s.up)); if (!s.ground) dragLp += (Mathf.Max(0, drag) - dragLp) * Mathf.Min(1f, dt / 0.8f);
            if (air && s.V > 25 && s.V < 2.4f * a.Stall(s.rho, s.mass, s.g) && uSlow[0] < 0.97f && Mathf.Abs(s.pr) < 0.03f && Mathf.Abs(s.Bank) < 12f) a.trim += (Mathf.Max(0, uSlow[0]) * s.q / (s.mass * s.g) - a.trim) * Mathf.Min(1f, dt / 2.5f);
            // a stall or a spin the stick cannot stop: use less angle from now on
            bool lost = air && alpha > 0.5f * a.MaxAoA && want[0] < s.pr - 0.35f && uEff[0] < -0.85f; satTime = lost ? satTime + dt : Mathf.Max(0, satTime - dt);
            if (satTime > 0.6f) { satTime = 0; a.alphaCap = Mathf.Max(10f, Mathf.Min(a.alphaCap, a.MaxAoA * Mathf.Rad2Deg) - 1.5f); }
            else if (air && !lost && a.alphaCap < 35f) a.alphaCap += 0.1f * dt;   // one bad moment (a hit, a spin) is not for ever
            a.hours += dt / 3600f;
        }

        /// <summary>Seconds this aeroplane needs to roll into a small correction, and to pull into one.</summary>
        public static float RollLag(PilotSense s, Airframe a) => 1f / Mathf.Clamp(0.9f * Mathf.Sqrt(a.Power(2, s.q)), 0.8f, 4f) + 0.25f;
        public static float PullLag(PilotSense s, Airframe a) => 1f / Mathf.Clamp(0.9f * Mathf.Sqrt(a.Power(0, s.q)), 0.7f, 3.2f) + 0.15f;

        /// <summary>Fly the wanted acceleration (world, m/s², gravity not included). aerobatic = free to roll past the bank limit and pull inverted.</summary>
        public void Fly(PilotSense s, Airframe a, Vector3 wanted, float along, PilotOut o, float bankMax, bool aerobatic, float gMax = 99f)
        {
            float V = Mathf.Max(s.V, 5f); Vector3 v = s.vel.sqrMagnitude > 25f ? s.vel / s.V : s.nose;
            Vector3 lift = Off(wanted, v) + Off(s.up * s.g, v), upv = Off(s.up, v); if (upv.sqrMagnitude < 1e-3f) upv = s.top; upv = upv.normalized;
            float nMax = Mathf.Min(Mathf.Min(gMax, a.MaxG) * s.g, a.MaxLift(s.q, s.mass));
            if (!aerobatic)
            {
                Vector3 rt = Vector3.Cross(upv, v); float z = Vector3.Dot(lift, upv), y = Vector3.Dot(lift, rt); z = Mathf.Clamp(z, 0.35f * s.g, nMax);
                float yMax = Mathf.Min(Mathf.Max(z, 0.7f * s.g) * Mathf.Tan(Mathf.Min(bankMax, 80f) * Mathf.Deg2Rad), Mathf.Sqrt(Mathf.Max(0, nMax * nMax - z * z)));
                lift = upv * z + rt * Mathf.Clamp(y, -yMax, yMax);
            }
            float n = Mathf.Min(lift.magnitude, nMax); Vector3 dir = n > 0.05f ? lift.normalized : s.top;
            Vector3 topv = Off(s.top, v).normalized; float phi = About(topv, dir, v);
            float f = n;
            if (Mathf.Abs(phi) > 125f && n < 0.7f * s.g) { f = -n; phi -= 180f * Mathf.Sign(phi); }     // a gentle push needs no roll
            phiError = phi; f *= Mathf.Clamp(Mathf.Cos(phi * Mathf.Deg2Rad) * 1.15f, 0f, 1f);
            if (Mathf.Abs(phi) > 80f && aerobatic) f = Mathf.Min(f, 0.6f * s.g);                      // unload to roll quickly

            float slope = Mathf.Max(0.5f, s.q * a.Slope(s.mass)), aCmd = Mathf.Clamp(alphaLp + (f - liftLp) / slope, -0.45f * a.MaxAoA, a.MaxAoA); aimed = aCmd;
            float bp = a.Power(0, s.q), br = a.Power(2, s.q);
            float ka = Mathf.Clamp(0.9f * Mathf.Sqrt(bp), 0.7f, 3.2f), path = (f - s.g * Vector3.Dot(s.up, s.top)) / V;
            float pCmd = Mathf.Clamp(path, -0.6f, 1.5f) + ka * (aCmd - alpha);
            float e = phi * Mathf.Deg2Rad, kr = Mathf.Clamp(0.9f * Mathf.Sqrt(br), 0.8f, 4f), rMax = a.Agile ? 3.2f : 0.45f;
            float roll = Mathf.Clamp(Mathf.Sign(e) * Mathf.Min(kr * Mathf.Abs(e), Mathf.Sqrt(br * 0.8f * Mathf.Abs(e))), -rMax, rMax);
            float yaw = Mathf.Clamp(-s.g * Vector3.Dot(s.up, s.right) / V, -0.3f, 0.3f) + 1.4f * beta;       // the yaw a clean turn needs, and no sideslip
            Stick(s, a, o, pCmd, yaw, roll); Power(s, a, along, o);
        }

        /// <summary>Point the nose itself (guns, rotation at take-off, the flare). lead = how fast that direction is moving, rad/s, world.</summary>
        public void Point(PilotSense s, Airframe a, Vector3 dir, Vector3 lead, Vector3 rollTo, float along, PilotOut o, float gMax = 99f)
        {
            dir = dir.normalized; float ep = Mathf.Atan2(Vector3.Dot(dir, s.top), Vector3.Dot(dir, s.nose)), ey = Mathf.Atan2(Vector3.Dot(dir, s.right), Vector3.Dot(dir, s.nose));
            float bp = a.Power(0, s.q), by = a.Power(1, s.q), br = a.Power(2, s.q), V = Mathf.Max(s.V, 20f);
            float lim = Mathf.Min(gMax, a.MaxG) * s.g / V + 0.05f, kp = Mathf.Clamp(1.1f * Mathf.Sqrt(bp), 1f, 4.5f), ky = Mathf.Clamp(Mathf.Sqrt(by), 0.6f, 3f);
            float p = Mathf.Clamp(Shape(ep, kp, bp) + Vector3.Dot(lead, s.top), -0.5f * lim, lim), y = Mathf.Clamp(Shape(ey, ky, by) + Vector3.Dot(lead, s.right), -0.4f, 0.4f);
            if (alpha > a.MaxAoA) p = Mathf.Min(p, (a.MaxAoA - alpha) * 3f);
            Vector3 rt = Off(rollTo, s.nose); float phi = rt.sqrMagnitude > 1e-4f ? About(s.top, rt.normalized, s.nose) * Mathf.Deg2Rad : 0; phiError = phi * Mathf.Rad2Deg;
            float r = Mathf.Clamp(Shape(phi, Mathf.Clamp(0.8f * Mathf.Sqrt(br), 0.8f, 3.5f), br), -2.5f, 2.5f);
            Stick(s, a, o, p, y, r); Power(s, a, along, o);
        }
        static float Shape(float e, float k, float b) => Mathf.Sign(e) * Mathf.Min(k * Mathf.Abs(e), Mathf.Sqrt(0.9f * b * Mathf.Abs(e)));

        /// <summary>Wanted body rates to stick.</summary>
        public void Stick(PilotSense s, Airframe a, PilotOut o, float p, float y, float r)
        {
            float[] cmd = { p, y, r }, now = { s.pr, s.yr, s.rr }, u = new float[3];
            for (int i = 0; i < 3; i++)
            {
                float B = a.Power(i, s.q); want[i] = Mathf.MoveTowards(want[i], cmd[i], (1.2f * B + 0.3f) * s.dt); want[i] = Mathf.Clamp(want[i], now[i] - 1.2f, now[i] + 1.2f);
                float kr = Mathf.Clamp(2.2f * Mathf.Sqrt(B), 2f, 7f); u[i] = Mathf.Clamp((kr * (want[i] - now[i]) + a.Damping(i, s.q, Mathf.Max(s.V, 1f)) * now[i] - other[i]) / B, -1f, 1f);
                float rate = (i == 2 ? 8f : 6f) * s.dt; u[i] = Mathf.Clamp(u[i], uEff[i] - rate - 0.25f, uEff[i] + rate + 0.25f);
                uEff[i] = Mathf.MoveTowards(uEff[i], u[i], a.slew[i] * s.dt);
            }
            o.pitch = u[0]; o.yaw = u[1]; o.roll = u[2];
        }

        /// <summary>Wanted acceleration along the flight path to throttle and airbrake.</summary>
        public void Power(PilotSense s, Airframe a, float along, PilotOut o)
        {
            Vector3 v = s.V > 5 ? s.vel / s.V : s.nose; float need = s.mass * (along + s.g * Vector3.Dot(v, s.up)) + dragLp, full = Mathf.Max(0.1f, s.maxThrust);
            float t = Mathf.Clamp01((need + 0.6f * (need - s.thrust)) / full); if (thr < 0) thr = t; thr = Mathf.MoveTowards(thr, t, 1.6f * s.dt); o.throttle = thr;
            float deficit = (s.thrust * 0.5f - need) / s.mass; o.airbrake = o.airbrake ? deficit > 0.4f : deficit > 1.6f;
        }

        // ---- steering rules shared by everything ----
        /// <summary>Turn the flight path toward a direction.</summary>
        public static Vector3 Toward(PilotSense s, Vector3 dir, float k) { Vector3 v = s.V > 1 ? s.vel / s.V : s.nose; dir = dir.normalized; Vector3 e = Off(dir, v); float sn = e.magnitude, ang = Mathf.Atan2(sn, Vector3.Dot(dir, v)); return sn > 1e-4f ? e / sn * (ang * k * s.V) : (Vector3.Dot(dir, v) < 0 ? s.right * (3f * k * s.V) : Vector3.zero); }
        public static float Hold(PilotSense s, float speed, float limit = 6f) => Mathf.Clamp((speed - s.V) * 0.35f, -limit, limit);
        /// <summary>Vertical acceleration to reach and hold a height.</summary>
        public static float Height(PilotSense s, float error, float climbMax, float sinkMax, float k = 0.18f) => Mathf.Clamp((Mathf.Clamp(k * error, -sinkMax, climbMax) - s.Climb) * 0.7f, -6f, 8f);
        /// <summary>Sideways acceleration to follow a straight line: side = metres right of it, drift = sideways speed.</summary>
        public static float Line(PilotSense s, float side, float drift, float tight = 1f, float max = 8f) { float w = 0.13f * tight, s0 = Mathf.Clamp(side, -s.V / w * 0.7f, s.V / w * 0.7f); return Mathf.Clamp(-w * w * s0 - 1.5f * w * drift, -max, max); }
    }
}
