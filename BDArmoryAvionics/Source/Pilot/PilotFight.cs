using System;
using UnityEngine;

namespace BDArmory.Avionics
{
    public struct Bandit { public Vector3 pos, vel, acc, nose; public float gunRange; }

    /// <summary>
    /// Close combat by looking ahead: every fifth of a second it flies some twenty manoeuvres in its head with this aeroplane's own thrust, drag, G and stall limits,
    /// against where the bandit is going, and takes the one that leaves it best placed: angles, range, energy, height, and not being shot. The textbook moves
    /// (lag, lead, high and low yo-yo, break, extension, scissors) come out of that rather than being scripted, so they fit any aircraft.
    /// </summary>
    public class Dogfight
    {
        public string move = ""; public float score, range, ata, aspect; public bool tracking, defensive; float next, jink, clock; int chosen = -1; Vector3 plane; bool flip;
        /// <summary>Weights: range, aim, near aim, threat close, threat far, slow, energy, energy loss cap, angle balance, hysteresis, horizon, widest crossing angle for a close shot, liked range, nose angle that makes him a threat.</summary>
        public float[] W = { 0.09f, 0.18f, 0.13f, 3.87f, 0.27f, 0.66f, 0.22f, 0.4f, 0.64f, 0.04f, 4.94f, 70f, 1f, 5f };
        const int Pure = 0, LeadP = 1, Lag = 2, HighYo = 3, LowYo = 4, Unload = 5, Zoom = 6, First = 7, Count = 23;
        /// <summary>How the fight is judged; a missile fighter can be happy further out.</summary>
        public float likeRange = 450f, missileMin, missileMax, missileCone; public float floor = 250f, skill = 1f;

        Vector3 Law(int i, Vector3 pos, Vector3 vel, float V, Vector3 bp, Vector3 bv, float n, Vector3 up, float g, float gMax)
        {   // wanted lift direction times G for candidate i, gravity excluded
            Vector3 v = vel / V, los = bp - pos; float R = los.magnitude; Vector3 l = los / Mathf.Max(1f, R);
            if (i == Unload) return FlightCore.Off(-up, v) * (g * 0.85f); if (i == Zoom) return FlightCore.Off(up, v).normalized * n;
            if (i >= First) { int k = i - First; float ang = (k % 8) * 45f, m = k < 8 ? 1f : 0.55f; Vector3 b = FlightCore.Off(plane, v); if (b.sqrMagnitude < 1e-4f) b = FlightCore.Off(up, v); return FlightCore.Turn(b.normalized, v, ang) * (n * m) - FlightCore.Off(up, v) * g; }
            Vector3 aim = los; float bV = bv.magnitude, tt = R / Mathf.Max(150f, V); if (i == LeadP) aim = los + bv * Mathf.Min(tt * 0.9f, 2.5f); else if (i == Lag) aim = los - bv.normalized * Mathf.Min(0.75f * R, 500f); else if (i == HighYo) aim = los - bv.normalized * Mathf.Min(0.5f * R, 350f) + up * (0.55f * R + 80f); else if (i == LowYo) aim = los + bv * Mathf.Min(tt * 0.6f, 1.5f) - up * (0.35f * R);
            Vector3 e = FlightCore.Off(aim.normalized, v); float ang2 = Mathf.Atan2(e.magnitude, Vector3.Dot(aim.normalized, v)); return e.sqrMagnitude < 1e-8f ? Vector3.zero : e.normalized * Mathf.Min(n, ang2 * 1.6f * V);
        }

        float Judge(int i, PilotSense s, Airframe a, FlightCore c, Bandit b, float height, float d0, bool shotAt)
        {
            Vector3 p = s.pos, v = s.vel, bp = b.pos, bv = b.vel, up = s.up; float bV = Mathf.Max(1f, bv.magnitude), V = s.V, h = height, sum = 0, wsum = 0, dt = W[10] / 18f, rho = s.rho, m = s.mass, g = s.g; Vector3 bn = FlightCore.Off(b.acc, bv / bV); if (bn.magnitude > 90f) bn = bn.normalized * 90f; float e0 = height + V * V / (2 * g), corner = a.Corner(rho, m, g), stall = a.Stall(rho, m, g), delay = Mathf.Clamp(0.35f + 0.9f / Mathf.Sqrt(a.Power(2, s.q)), 0.35f, 2f); int steps = 18; Vector3 lift0 = FlightCore.Off(s.acc + up * g, v / V);
            for (int k = 0; k < steps; k++)
            {
                float q = 0.0005f * rho * V * V, n = Mathf.Min(a.MaxG * g, a.MaxLift(q, m)); Vector3 A = Law(i, p, v, V, bp, bv, n, up, g, n), lift = A + FlightCore.Off(up, v / V) * g; lift = Vector3.ClampMagnitude(lift, n); float w = Mathf.Clamp01((k + 0.5f) * dt / delay); lift = Vector3.Lerp(lift0, lift, w); float f = lift.magnitude, al = f / Mathf.Max(0.5f, q * a.Slope(m));
                Vector3 dir = v / V; float drag = d0 * q + f * al, at = s.maxThrust / m - drag; Vector3 acc = lift + dir * at - up * g; v += acc * dt; V = Mathf.Max(15f, v.magnitude); p += v * dt; h += Vector3.Dot(v, up) * dt;
                Vector3 bd = bv / bV; bn = FlightCore.Off(bn, bd); bv = (bv + bn * dt).normalized * bV; bp += bv * dt;
                Vector3 los = bp - p; float R = Mathf.Max(1f, los.magnitude); Vector3 l = los / R; float mine = Vector3.Angle(v, l), his = Vector3.Angle(bv, l);     // his = 0 when we are behind him
                float sc = 1f - 2f * (W[8] * mine + (1f - W[8]) * his) / 180f, off = Mathf.Abs(Mathf.Log(R / (likeRange * W[12]))); sc -= W[0] * Mathf.Min(off, 3f); if (mine < 8f && R < b.gunRange * 1.1f && R > 120f) sc += W[1] * (1f - his / 270f); else if (mine < 25f && his < 60f && R < 1500f) sc += W[2];
                if (missileMax > 0 && mine < missileCone && R > missileMin && R < missileMax) sc += 0.45f * (1f - his / 260f);
                float threat = 180f - his; if (threat < 12f && R < b.gunRange * 1.2f) sc -= W[3]; else if (threat < 35f && R < 2500f) sc -= W[4]; if (R < 70f) sc -= 4f;
                float over = -Vector3.Dot(los, bd); if (over > 0 && R < 600f && his > 90f) sc -= 0.3f;
                if (V < stall * 1.25f) sc -= 2f * (1.25f - V / stall) * 4f; else if (V < 0.7f * corner) sc -= W[5] * (0.7f - V / corner); if (V > corner * 1.6f && R < 1500f) sc -= 0.1f;
                float dive = Mathf.Max(0, -Vector3.Dot(v, up) / V), rad = V * V / Mathf.Max(3f, Mathf.Min(a.MaxG * g, a.MaxLift(0.0005f * rho * V * V, m)) - g), need = floor + rad * (1f - Mathf.Sqrt(Mathf.Max(0, 1 - dive * dive))) * 1.3f + dive * V * 1.0f; if (h < need) sc -= 3f + (need - h) * 0.03f;
                float wt = 0.4f + k * 0.1f; sum += sc * wt; wsum += wt;
            }
            float e1 = h + V * V / (2 * g); sum /= wsum; return sum + W[6] * Mathf.Clamp((e1 - e0) / 900f, -W[7], 0.35f);
        }

        /// <summary>aim = where the nose must point for guns to hit (null when no gun). height = above the ground.</summary>
        public void Fly(PilotSense s, Airframe a, FlightCore c, PilotOut o, Bandit b, float height, Vector3? aim, Vector3 aimRate)
        {
            clock += s.dt; Vector3 los = b.pos - s.pos; range = Mathf.Max(1f, los.magnitude); Vector3 l = los / range; ata = Vector3.Angle(s.vel, l); aspect = Vector3.Angle(b.vel, l); Vector3 rel = b.vel - s.vel; Vector3 losRate = FlightCore.Off(rel, l) / range;
            float gun = Mathf.Max(b.gunRange, 1f), noseOn = Vector3.Angle(b.nose, -l); bool shotAt = noseOn < W[13] && range < 1100f && range < gun * 1.25f; defensive = aspect > 110f && noseOn < 60f && range < 4000f;
            // ---- guns: once the nose is close, aim it, pulling along with him ----
            float off = aim.HasValue ? Vector3.Angle(aim.Value, s.nose) : 180f; tracking = aim.HasValue && (aspect < W[11] || range > 2.2f * likeRange) && range < gun * 1.15f && range > 130f && off < (tracking ? 22f : 14f) && !(shotAt && off > 6f);
            float closing = -Vector3.Dot(rel, l); if (tracking && range < 60f + closing * 1.6f && closing > 0) tracking = false;                                   // about to hit him
            if (tracking && height > floor * 0.6f)
            {
                move = off < 2f ? "guns" : "pulling lead"; chosen = LeadP; next = 0; Vector3 roll = FlightCore.Off(aim.Value.normalized, s.nose) * Mathf.Clamp(off / 2.5f, 0.1f, 4f) * 4f + losRate * 9f + s.up * (s.g / s.V) * 1.2f; float want = b.vel.magnitude + Mathf.Clamp((range - Mathf.Min(likeRange, 0.6f * gun)) * 0.12f, -35f, 90f);
                c.Point(s, a, aim.Value, aimRate, roll, FlightCore.Hold(s, want, 12f), o); return;
            }
            next -= s.dt;
            if (next <= 0)
            {
                next = 0.2f; Vector3 v = s.vel / Mathf.Max(1f, s.V); plane = FlightCore.Off(l, v); if (plane.sqrMagnitude < 1e-3f) plane = s.up; float f = Mathf.Max(0, c.load), d0 = Mathf.Clamp((c.Drag / s.mass - f * Mathf.Abs(c.alpha)) / Mathf.Max(0.5f, s.q), 0.02f, 1.5f); int best = -1; float bs = -1e9f;
                for (int i = 0; i < Count; i++) { float sc = Judge(i, s, a, c, b, height, d0, shotAt); if (i == chosen) sc += W[9]; if (sc > bs) { bs = sc; best = i; } }
                chosen = best; score = bs; move = Name(best, s, b, l);
            }
            float n = Mathf.Min(a.MaxG * s.g, a.MaxLift(s.q, s.mass)); Vector3 A = Law(chosen, s.pos, s.vel, Mathf.Max(20f, s.V), b.pos, b.vel, n, s.up, s.g, n);
            if (shotAt) { jink -= s.dt; if (jink <= 0) { jink = 2.6f + 1.2f * Mathf.Abs(Mathf.Sin(clock * 7.1f)); flip = !flip; } Vector3 vn = s.vel / Mathf.Max(1f, s.V), across = FlightCore.Off(l, vn), side = Vector3.Cross(vn, l).normalized; if (across.sqrMagnitude < 0.01f) across = FlightCore.Off(s.top, vn);      // one hard turn out of his line, held long enough to bite; a quick wiggle never builds any G
                A = (across.normalized * 0.8f + side * (flip ? 0.6f : -0.6f)) * n - FlightCore.Off(s.up, vn) * s.g; move = "breaking his aim"; }
            float corner = a.Corner(s.rho, s.mass, s.g), along = 30f; if (chosen != Unload && ata < 40f && aspect < 60f && range < likeRange * 2.2f) along = FlightCore.Hold(s, b.vel.magnitude + Mathf.Clamp((range - likeRange) * 0.15f, -40f, 80f), 15f); else if (s.V > corner * 1.5f && ata > 60f && range < 2500f) along = -2f;
            c.Fly(s, a, A, along, o, 180f, true); if (along > 20f) { o.throttle = 1f; o.airbrake = false; }
        }

        string Name(int i, PilotSense s, Bandit b, Vector3 l)
        {
            if (range > 6000f) return "closing"; if (i == Unload) return ata > 120f ? "extending" : "unloading for speed"; if (i == Zoom) return "zoom climb"; if (defensive) return i >= First ? "break turn" : "turning into him";
            switch (i) { case Pure: return "pure pursuit"; case LeadP: return "lead pursuit"; case Lag: return "lag pursuit"; case HighYo: return "high yo-yo"; case LowYo: return "low yo-yo"; }
            int k = (i - First) % 8; return ata < 60f && aspect < 90f ? (k == 0 ? "pure pursuit" : k <= 2 || k >= 6 ? "barrel roll attack" : "displacement roll") : k == 0 ? "max rate turn" : k == 1 || k == 7 ? "oblique turn" : "repositioning";
        }

        // ---------------- missiles ----------------
        /// <summary>Get out of a missile's way: beam it and go down while it is far off, then a hard turn across its nose at the end. radar = guided by radar.</summary>
        public void Evade(PilotSense s, Airframe a, FlightCore c, PilotOut o, Vector3 mPos, Vector3 mVel, bool radar, float height)
        {
            Vector3 los = mPos - s.pos; float R = Mathf.Max(1f, los.magnitude); Vector3 l = los / R, v = s.vel / Mathf.Max(1f, s.V); float close = Mathf.Max(80f, -Vector3.Dot(mVel - s.vel, l)), tti = R / close; float n = Mathf.Min(a.MaxG * s.g, a.MaxLift(s.q, s.mass)); defensive = true; tracking = false;
            if (tti < 3.2f)
            {   // last second: make it turn harder than it can; across its path, using the side we already lean to
                Vector3 across = FlightCore.Off(FlightCore.Off(l, v), v); if (across.sqrMagnitude < 1e-3f) across = s.top; across = across.normalized; float clear = height < floor * 2f ? 1f : 0f; Vector3 dir = (across + Vector3.Cross(v, across) * (tti < 1.3f ? 0.9f : 0.25f) + s.up * clear).normalized; c.Fly(s, a, dir * n - FlightCore.Off(s.up, v) * s.g, 30f, o, 180f, true); o.throttle = 1f; o.airbrake = false; move = "last-second break"; return;
            }
            Vector3 beam = FlightCore.Off(v, l); if (beam.sqrMagnitude < 0.02f) beam = Vector3.Cross(s.up, l); beam = beam.normalized; float down = height > floor * 3f ? 0.35f : height > floor * 1.3f ? 0.1f : -0.1f; Vector3 go = (beam - s.up * down + (radar ? Vector3.zero : -l * 0.35f)).normalized;
            if (tti > 14f) { go = (-FlightCore.Off(l, s.up).normalized - s.up * (height > floor * 3f ? 0.2f : 0f)).normalized; move = "running from it"; } else move = radar ? "beaming the missile" : "turning cold, engines back";
            Vector3 A = FlightCore.Toward(s, go, 1.2f); A = Vector3.ClampMagnitude(A, n); c.Fly(s, a, A, 30f, o, 180f, true); o.throttle = radar || tti > 14f ? 1f : 0.45f; o.airbrake = false;
        }
    }
}
