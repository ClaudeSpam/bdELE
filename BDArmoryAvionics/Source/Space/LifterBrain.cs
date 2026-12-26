using System;

namespace BDArmory.Avionics.Orbital
{
    public enum LifterPhase { Ready, Ascent, Coast, Circularise, Transfer, Payload, PlanReturn, Phasing, Deorbit, Trim, Fall, EntryBurn, Glide, Landing, Down, Lost }

    /// <summary>What the flight logic needs to know of the planet. All vectors are relative to its centre, in the axes of this moment.</summary>
    public class SpaceEnv
    {
        public double mu, R, atm; public Vector3d omega, north; public double[] rho, sound; public const double Step = 500;
        static double Look(double[] t, double h) { if (h <= 0) return t[0]; double q = h / Step; int i = (int)q; return i >= t.Length - 1 ? t[t.Length - 1] : t[i] + (t[i + 1] - t[i]) * (q - i); }
        public double Rho(double h) => h >= atm ? 0 : Look(rho, h);
        public double Sound(double h) => Look(sound, h);
        public Vector3d Air(Vector3d r) => Vector3d.Cross(omega, r);
        /// <summary>A point fixed to the ground, seen t seconds later.</summary>
        public Vector3d Turn(Vector3d r, double t) => Rotate(r, omega.normalized, omega.magnitude * t);
        public static Vector3d Rotate(Vector3d r, Vector3d k, double a) { double c = Math.Cos(a), s = Math.Sin(a); return r * c + Vector3d.Cross(k, r) * s + k * (Vector3d.Dot(k, r) * (1 - c)); }

        /// <summary>Free flight on a closed orbit, t seconds ahead.</summary>
        public void Kepler(ref Vector3d r, ref Vector3d v, double t)
        {
            double r0 = r.magnitude, a = 1 / (2 / r0 - v.sqrMagnitude / mu); if (!(a > 0)) return; double n = Math.Sqrt(mu / (a * a * a)); t -= Math.Floor(t * n / (2 * Math.PI)) * 2 * Math.PI / n;
            double ec = 1 - r0 / a, es = Vector3d.Dot(r, v) / Math.Sqrt(mu * a), m = n * t, x = m;
            for (int i = 0; i < 40; i++) { double f = x - ec * Math.Sin(x) + es * (1 - Math.Cos(x)) - m, d = 1 - ec * Math.Cos(x) + es * Math.Sin(x), q = f / d; x -= q; if (Math.Abs(q) < 1e-11) break; }
            double c = Math.Cos(x), s = Math.Sin(x), fr = 1 - a / r0 * (1 - c), g = t - (x - s) / n; var r1 = r * fr + v * g; double l = r1.magnitude;
            v = r * (-Math.Sqrt(mu * a) / (l * r0) * s) + v * (1 - a / l * (1 - c)); r = r1;
        }
        public void Apses(Vector3d r, Vector3d v, out double pe, out double ap, out double period)
        {
            double a = 1 / (2 / r.magnitude - v.sqrMagnitude / mu); var h = Vector3d.Cross(r, v); double e = Math.Sqrt(Math.Max(0, 1 - h.sqrMagnitude / (mu * a))); pe = a * (1 - e) - R; ap = a > 0 ? a * (1 + e) - R : 1e12; period = a > 0 ? 2 * Math.PI * Math.Sqrt(a * a * a / mu) : 1e12;
        }
        /// <summary>Seconds until the lowest (or highest) point of the orbit.</summary>
        public double ToApsis(Vector3d r, Vector3d v, bool high)
        {
            double r0 = r.magnitude, a = 1 / (2 / r0 - v.sqrMagnitude / mu); if (!(a > 0)) return 0; double n = Math.Sqrt(mu / (a * a * a)), ec = 1 - r0 / a, es = Vector3d.Dot(r, v) / Math.Sqrt(mu * a), e = Math.Sqrt(ec * ec + es * es), E = Math.Atan2(es, ec), M = E - e * Math.Sin(E), t = ((high ? Math.PI : 0) - M) / n, T = 2 * Math.PI / n; while (t < 0) t += T; while (t >= T) t -= T; return t;
        }
    }

    /// <summary>What the lifter should do now.</summary>
    public struct LifterOrder { public Vector3d nose; public double accel, warp; public bool ring, pair, centre, fins, legs, release, shut, slow; }

    /// <summary>
    /// Flies the satellite lifter: up to the ordered orbit, lets go of the satellite, comes back and lands where it started.
    /// Knows nothing of KSP, so the same code is flown on the bench (blender/space/sim). Keeps no vector from one step to the next,
    /// because the game's axes turn with the planet at low height.
    /// </summary>
    public class LifterBrain
    {
        public const double Direct = 400000, Park = 85000, EntryPe = 24000;     // above Direct the satellite makes the last burn itself
        public SpaceEnv env; public double height = 120000, incl; public bool useSlot; public double slotLon;       // the order
        public LifterPhase phase; public string note = "";
        public double thrustRing, thrustPair, thrustCentre, isp = 320, dry = 20;       // kN, s, t: what the vehicle has
        public double drag = 21.5, wait, burnP, burnN, missKm = -1, planDv, planT = -1; double since, phaseT, best; int rev, tries; bool transferred, hold, braking; double[] bestPlan;
        public Vector3d home; public double homeH;          // the pad now, and the height of the vehicle's centre when it stands there
        public bool payload = true, landed;
        double t, h, mass, g; Vector3d r, v, up, air; double q;
        public static double CdShape(double m) => m < .85 ? .5 : m < 1.1 ? .5 + (m - .85) / .25 * .8 : m < 2 ? 1.3 - (m - 1.1) / .9 * .6 : m < 5 ? .7 - (m - 2) / 3 * .1 : .6 + Math.Min(5, m - 5) * .05;
        void Go(LifterPhase p, string n) { phase = p; note = n; phaseT = t; best = 1e30; tries = 0; }
        double In => t - phaseT; double All => thrustRing + thrustPair + thrustCentre;
        double DvLeft => isp * 9.81 * Math.Log(Math.Max(1, mass / dry));
        Vector3d Horizon(Vector3d x) => Vector3d.Exclude(up, x);

        /// <summary>Puts the logic back where a save left it.</summary>
        public void Restore(LifterPhase p, double now) { phase = p; t = phaseT = since = now; best = 1e30; if (p == LifterPhase.Phasing || p == LifterPhase.Deorbit || p == LifterPhase.Trim) phase = LifterPhase.PlanReturn; transferred = p > LifterPhase.Transfer; }
        public void Launch(double now) { t = now; transferred = false; hold = false; Go(LifterPhase.Ascent, "Lift-off"); }
        public void Return(double now) { t = now; Go(LifterPhase.PlanReturn, "Looking for the way home"); rev = 0; bestPlan = null; }

        public LifterOrder Step(double now, Vector3d pos, Vector3d vel, double tonnes, double dt)
        {
            t = now; r = pos; v = vel; mass = tonnes; up = r.normalized; h = r.magnitude - env.R; g = env.mu / r.sqrMagnitude; air = v - env.Air(r); q = .5 * env.Rho(h) * air.sqrMagnitude;
            var o = new LifterOrder { nose = up, warp = -1 }; if (home.sqrMagnitude < 1) return o;
            switch (phase)
            {
                case LifterPhase.Ascent: Ascent(ref o); break;
                case LifterPhase.Coast: Coast(ref o); break;
                case LifterPhase.Circularise: Circularise(ref o); break;
                case LifterPhase.Transfer: Transfer(ref o); break;
                case LifterPhase.Payload: o.nose = v.normalized; o.release = true; if (!payload && In > 30) { o.release = false; o.shut = true; Return(t); } break;
                case LifterPhase.PlanReturn: o.shut = true; o.nose = -v.normalized; Plan(); break;
                case LifterPhase.Phasing: Phasing(ref o, dt); break;
                case LifterPhase.Deorbit: o.shut = true; Deorbit(ref o); break;
                case LifterPhase.Trim: Trim(ref o, dt); break;
                case LifterPhase.Fall: case LifterPhase.EntryBurn: case LifterPhase.Glide: Fall(ref o); break;
                case LifterPhase.Landing: Land(ref o); break;
            }
            if (o.ring) o.pair = o.centre = true; return o;
        }

        // ---------------------------------------------------------------- up
        Vector3d Track()        // direction along the ground in which the ordered orbit passes over this place
        {
            var north = Horizon(env.north).normalized; var east = Vector3d.Cross(env.omega, r).normalized; double s = Math.Cos(incl * Math.PI / 180) / Math.Max(1e-6, Horizon(env.north).magnitude), c = Math.Sqrt(Math.Max(0, 1 - s * s));
            if (phase != LifterPhase.Ascent && Vector3d.Dot(v, north) < 0) c = -c; return (east * Math.Max(-1, Math.Min(1, s)) + north * c).normalized;
        }
        double ParkH => height <= Direct ? Math.Max(Park, Math.Min(height, 130000)) : Park;
        void Ascent(ref LifterOrder o)
        {
            var d = Track(); double vo = Math.Sqrt(env.mu / (env.R + ParkH)); env.Apses(r, v, out var pe, out var ap, out _); double x = h - homeH;
            var along = (d * vo - Horizon(v)).normalized; double full = All / mass, lean = x < 400 ? 0 : Math.Min(1, Math.Pow((x - 400) / 46000, .52)); double pitch = Math.PI / 2 * (1 - lean); if (ap > ParkH * .8 && h > 35000) pitch = Math.Min(pitch, .03);
            o.nose = (up * Math.Sin(pitch) + along * Math.Cos(pitch)).normalized;
            if (q > 4000 && air.magnitude > 60) { double lim = q > 20000 ? .06 : .14; o.nose = Within(o.nose, air.normalized, lim); }
            o.ring = o.centre = true; o.accel = Math.Min(full, 32); if (ap > ParkH * .97) o.accel = Math.Min(o.accel, 8); note = $"Climbing, {ap / 1000:0} km high point";
            if (ap >= ParkH + (h < env.atm ? 600 : 0)) { o.accel = 0; o.ring = o.centre = false; Go(LifterPhase.Coast, "Coasting up"); }
        }
        static Vector3d Within(Vector3d want, Vector3d axis, double lim) { double a = Math.Acos(Math.Max(-1, Math.Min(1, Vector3d.Dot(want, axis)))); if (a <= lim) return want; var s = Vector3d.Exclude(axis, want).normalized; return axis * Math.Cos(lim) + s * Math.Sin(lim); }
        Vector3d Circle() => (transferred && phase == LifterPhase.Circularise ? Horizon(v).normalized : Track()) * Math.Sqrt(env.mu / r.magnitude);
        void Coast(ref LifterOrder o)
        {
            env.Apses(r, v, out _, out var ap, out _); double goal = transferred ? height : ParkH; o.nose = h < env.atm && !transferred ? air.normalized : (Circle() - v).normalized;
            if (!transferred && ap < goal - 1500 && h < env.atm) { o.nose = v.normalized; o.centre = o.ring = true; o.accel = 6; return; }
            double need = (Circle() - v).magnitude, tb = need / Math.Min(25, All / mass), left = env.ToApsis(r, v, true); if (Vector3d.Dot(r, v) < 0) left = 0; note = $"Coasting to {ap / 1000:0} km, {left:0} s";
            if (h > env.atm && left > tb / 2 + 60) o.warp = left - tb / 2 - 45; if (left <= tb / 2 + 1) Go(LifterPhase.Circularise, "Making the orbit round");
        }
        void Circularise(ref LifterOrder o) { if (Burn(ref o, Circle() - v, true)) { if (height > ParkH + 3000 && !transferred) { Go(LifterPhase.Transfer, "Raising the orbit"); planT = -1; } else Go(LifterPhase.Payload, "In orbit"); } }
        /// <summary>Burns off a wanted change of speed; true when done.</summary>
        bool Burn(ref LifterOrder o, Vector3d need, bool strong)
        {
            double m = need.magnitude; if (m < .15 || (m < 4 && m > best + .05)) return true; best = Math.Min(best, m); o.nose = need.normalized; o.centre = true; o.ring = strong && m > 40; o.accel = Math.Min(25, Math.Max(m / 1.2, .4)); return false;
        }
        void Transfer(ref LifterOrder o)
        {
            o.nose = v.normalized;
            if (planT < 0)
            {   // when to start: over a wished longitude, or so that the way home later ends at the pad's latitude
                planT = t + 30; double r1 = r.magnitude, a = (r1 + env.R + height) / 2, half = Math.PI * Math.Sqrt(a * a * a / env.mu), n = Math.Sqrt(env.mu / (r1 * r1 * r1)), w = env.omega.magnitude;
                if (useSlot && incl < 5) { var east = Vector3d.Cross(env.omega, r).normalized; double a0 = Math.Atan2(Vector3d.Dot(home, east), Vector3d.Dot(home, up)) + slotLon * Math.PI / 180, lead = Mod(a0 - (Math.PI - w * half)); planT = t + 30 + Mod(lead - 30 * (n - w)) / (n - w); }
                else if (height > Direct && incl >= 5)
                {
                    double lat0 = Vector3d.Dot(home.normalized, env.north), miss = 1e9; for (int i = 0; i < 180; i++) { double x = 30 + i * 2 * Math.PI / n / 180; var a1 = r; var b1 = v; env.Kepler(ref a1, ref b1, x); double e = Math.Abs(Vector3d.Dot(env.north, SpaceEnv.Rotate(a1.normalized, Vector3d.Cross(a1, b1).normalized, -.12)) - lat0); if (e < miss) { miss = e; planT = t + x; } }
                }
            }
            env.Apses(r, v, out _, out var ap, out _); double left = planT - t; note = left > 0 ? $"Raising the orbit in {left:0} s" : $"Raising the orbit, {ap / 1000:0} km"; if (left > 90) o.warp = left - 45; if (left > 0) return;
            double rr = r.magnitude, need = Math.Sqrt(2 * env.mu * (1 / rr - 1 / (rr + env.R + height))) - v.magnitude; o.centre = true; o.ring = need > 60; o.accel = Math.Min(25, Math.Max(need / 1.2, .3)); if (need > .1) return;
            o.accel = 0; o.centre = o.ring = false; transferred = true; if (height <= Direct) Go(LifterPhase.Coast, "Coasting up"); else Go(LifterPhase.Payload, "On the transfer orbit");
        }
        static double Mod(double a) { a %= 2 * Math.PI; return a < 0 ? a + 2 * Math.PI : a; }
        static double Wrap(double a) { a = Mod(a); return a > Math.PI ? a - 2 * Math.PI : a; }

        // ---------------------------------------------------------------- the way home
        /// <summary>Where and when a free fall from here reaches the pad's height. False if it stays up.</summary>
        public bool Fly(Vector3d a, Vector3d b, out Vector3d hit, out double time)
        {
            time = 0; hit = a; double end = env.R + homeH, k = drag / (2000 * mass), top = env.R + env.atm;
            if (a.magnitude > top) { env.Apses(a, b, out var pe, out _, out var T); if (pe > env.atm - 5000) return false; double tp = env.ToApsis(a, b, false), lo = 0, hi = tp; if (Vector3d.Dot(a, b) > 0) lo = env.ToApsis(a, b, true); for (int i = 0; i < 46; i++) { double m = (lo + hi) / 2; var x = a; var y = b; env.Kepler(ref x, ref y, m); if (x.magnitude > top) lo = m; else hi = m; } env.Kepler(ref a, ref b, lo); time = lo; }
            double left = BrakeDv, w0 = mass, m9 = mass; bool on = phase == LifterPhase.EntryBurn, last = false;
            Vector3d Acc(Vector3d x, Vector3d y) { double l = x.magnitude, z = l - env.R; var w = y - env.Air(x); double s = w.magnitude; return x * (-env.mu / (l * l * l)) - w * (s * k * w0 / m9 * env.Rho(z) * CdShape(s / env.Sound(z)) + (on ? BrakeG / Math.Max(1, s) : last ? LandAccel * w0 / m9 / Math.Max(1, s) : 0)); }
            for (int i = 0; i < 3000; i++)
            {
                double z = a.magnitude - env.R, s = z > 45000 ? 2 : z > 15000 ? .5 : .7; double sp = (b - env.Air(a)).magnitude; if (!on && z < BrakeH && sp > BrakeV && left > 5) on = true; if (on) { if (sp <= BrakeV || left <= 0) { on = false; left = 0; } else { left -= BrakeG * s; m9 *= 1 - BrakeG * s / (isp * 9.4); } } var a1 = Acc(a, b); var m1 = b + a1 * (s / 2); var a2 = Acc(a + b * (s / 2), m1); var n = a + m1 * s; var nb = b + a2 * s;
                if (z < 12000 && !on) { var w = b - env.Air(a); double dn = -Vector3d.Dot(w, a) / a.magnitude; if (!last && a.magnitude - end < StopHeight(dn, m9)) last = true; if (last && dn < 12) { double rest = (a.magnitude - end) / 12; hit = env.Turn(a.normalized * end, rest); time += rest; return true; } }
                if (n.magnitude < end) { double f = (a.magnitude - end) / Math.Max(1e-6, a.magnitude - n.magnitude); hit = a + (n - a) * f; time += s * f; return true; }
                a = n; b = nb; time += s; if (a.magnitude > top + 20000 && time > 4000) return false;
            }
            return false;
        }
        const double BrakeH = 24000, BrakeV = 480, BrakeG = 18;       // the braking burn is part of every forecast
        double BrakeDv => Math.Max(0, Math.Min(1500, DvLeft - (phase == LifterPhase.EntryBurn ? 900 : 950)));
        /// <summary>How far a fall from this state misses the pad: along its track and to the side, in metres (positive: too far, left).</summary>
        bool Miss(Vector3d a, Vector3d b, double later, out double along, out double side, out Vector3d gap)
        {
            along = side = 1e7; gap = Vector3d.zero; if (!Fly(a, b, out var hit, out var tf)) return false; var p = env.Turn(home, later + tf - (Aim > 0 ? Sooner : 0)); if (Aim > 0) p = SpaceEnv.Rotate(p, Vector3d.Cross(a, b).normalized, Aim / env.R); arc = Math.Acos(Math.Max(-1, Math.Min(1, Vector3d.Dot(a.normalized, hit.normalized)))); fallT = tf; if (Vector3d.Dot(Vector3d.Cross(a, hit), Vector3d.Cross(a, b)) < 0) arc = 2 * Math.PI - arc; var n = Vector3d.Cross(a, b).normalized; var pn = (p - n * Vector3d.Dot(p, n)).normalized; var hn = (hit - n * Vector3d.Dot(hit, n)).normalized;
            along = env.R * Math.Atan2(Vector3d.Dot(Vector3d.Cross(pn, hn), n), Vector3d.Dot(pn, hn)); side = Vector3d.Dot(hit - p, n); gap = env.Turn(p - hit, -(later + tf)); return true;
        }
        double arc, fallT;
        /// <summary>In space it aims past the pad: too far can be mended by braking engines first on the way down, too short cannot.</summary>
        const double Past = 25000, Sooner = 10;     // metres; and seconds it then arrives earlier, while the ground turns less
        double Aim => phase >= LifterPhase.PlanReturn && phase <= LifterPhase.Trim ? Past : 0;
        Vector3d Brake(Vector3d a, Vector3d b, double pe) { double ra = a.magnitude, rp = env.R + pe; return Vector3d.Exclude(a.normalized, b).normalized * Math.Sqrt(2 * env.mu * (1 / ra - 1 / (ra + rp))) ; }

        /// <summary>One turn round the planet per call: when to brake so that the fall ends at the pad.</summary>
        void Plan()
        {
            env.Apses(r, v, out var pe, out var ap, out var T); double e, s; bool round = ap - pe < 60000 || ap < Direct + 50000; note = $"Looking for the way home, turn {rev + 1}"; hold = !round;
            if (round)
            {
                double n = 2 * Math.PI / T, w = Vector3d.Dot(env.omega, Vector3d.Cross(r, v).normalized), rate = n - w, x = 150 + rev * 2 * Math.PI / rate; 
                for (int i = 0; i < 5; i++) { var a = r; var b = v; env.Kepler(ref a, ref b, x); if (!Miss(a, Brake(a, b, EntryPe), x, out e, out s, out _)) return; double c = e / env.R; if (i == 0) { c = Wrap(c); if (rev == 0 && c > 0) c -= 2 * Math.PI; } x -= c / rate; if (Math.Abs(e) < 300 && i > 0) { Keep(Math.Abs(s) + x / 21600 * 1500, x, 0, s); break; } }
            }
            else
            {   // long orbit: a small burn at its low point changes the turn, so that the pad is under the low point when we come down
                int k = rev + 1; double tp = env.ToApsis(r, v, false); if (tp < 60) tp += T; var a = r; var b = v; env.Kepler(ref a, ref b, tp); double d = 0, d0 = 0, e0 = 0;
                for (int i = 0; i < 9; i++)
                {
                    var c = b + b.normalized * d; env.Apses(a, c, out _, out _, out var T2); double tt = (k - .5) * T2; var a2 = a; var b2 = c; env.Kepler(ref a2, ref b2, tt); if (!Miss(a2, Brake(a2, b2, EntryPe), tp + tt, out e, out s, out _)) break;
                    if (Math.Abs(e) < 400) { if (d < 6 && d > -75) Keep(Math.Abs(d) * 1200 + Math.Abs(s) + k * 4000, tp, d, k); break; }
                    double nd = i == 0 ? (e > 0 ? -2 : 2) : Math.Abs(e - e0) < 1 ? d - 1 : d - Math.Max(-30, Math.Min(30, e * (d - d0) / (e - e0))); d0 = d; e0 = e; d = nd; if (Math.Abs(d) > 120) break;
                }
            }
            rev++; if (rev < (round ? 90 : 24) && !(round && bestPlan != null && bestPlan[0] < 15000)) return;
            if (bestPlan == null) { rev = 0; return; }
            planT = t + bestPlan[1]; planDv = bestPlan[2]; rev = (int)bestPlan[3]; if (hold) Go(LifterPhase.Phasing, "Waiting for the pad to come round"); else Go(LifterPhase.Deorbit, "Waiting for the pad to come round"); 
        }
        void Keep(double cost, double at, double d, double k) { if (bestPlan == null || cost < bestPlan[0]) bestPlan = new[] { cost, at, d, k }; }

        void Phasing(ref LifterOrder o, double dt)
        {
            double left = planT - t; o.nose = v.normalized * (planDv < 0 ? -1 : 1); if (left > 90) { o.warp = left - 45; return; } if (left > 0) return;
            if (Math.Abs(planDv) > .06 && In > 0) { o.centre = true; o.accel = Math.Min(8, Math.Max(Math.Abs(planDv) / 1.2, .3)); wait = o.accel; planDv -= Math.Sign(planDv) * Math.Min(Math.Abs(planDv), Applied(dt)); return; }
            env.Apses(r, v, out _, out _, out var T); planT = t + env.ToApsis(r, v, true) + Math.Max(0, rev - 1) * T; Go(LifterPhase.Deorbit, "Waiting for the high point");
        }
        /// <summary>What the engines really gave in the last step; the vehicle fills it in.</summary>
        public double given; double Applied(double dt) => given * dt;

        void Deorbit(ref LifterOrder o)
        {
            double left = planT - t; var need = Brake(r, v, EntryPe) - v; double tb = need.magnitude / Math.Min(20, thrustCentre / mass); o.nose = need.normalized; note = $"Braking in {left:0} s"; if (left > tb / 2 + 100) o.warp = left - tb / 2 - 60; if (left > tb / 2) return;
            note = "Braking"; if (Burn(ref o, need, false)) { o.accel = 0; o.centre = false; Go(LifterPhase.Trim, "Correcting the fall"); burnP = burnN = 0; hold = false; }
        }
        /// <summary>Small burns in space until the computed fall ends at the pad.</summary>
        void Trim(ref LifterOrder o, double dt)
        {
            var pro = Vector3d.Exclude(up, v).normalized; var nor = Vector3d.Cross(r, v).normalized; double m = Math.Sqrt(burnP * burnP + burnN * burnN);
            if (m > .06) { o.nose = (pro * burnP + nor * burnN) / m; o.centre = true; o.accel = Math.Min(8, Math.Max(m / 1.2, .25)); if (h < env.atm + 1500) { burnP = burnN = 0; } double k = Math.Max(0, 1 - Applied(dt) / m); burnP *= k; burnN *= k; o.slow = true; return; }
            if (h < env.atm + 3000) { o.nose = -air.normalized; Go(LifterPhase.Fall, "Falling to the pad"); return; }
            o.nose = -air.normalized; if (t < since) return; since = t + 5; if (!Miss(r, v, 0, out var e, out var s, out var gap)) { burnP = -3; return; } missKm = gap.magnitude / 1000;
            double arc0 = arc, tf0 = fallT; bool early = arc0 > 1.75; double seen = early ? Math.Abs(e) / 1000 : missKm; if (seen > (early ? 1.5 : .2) && tries < (early ? 3 : 8) && In > 2)
            {
                const double d = 1; Miss(r, v + pro * d, 0, out var e1, out var s1, out _); Miss(r, v + nor * d, 0, out var e2, out var s2, out _); double a = e1 - e, b = e2 - e, c = s1 - s, f = s2 - s, det = a * f - b * c; if (early || Math.Abs(det) < 1) { a = Math.Abs(a) < 1 ? 1 : a; burnP = -e / a; burnN = 0; } else { burnP = (-e * f + s * b) / det; burnN = (-s * a + e * c) / det; }
                double l = Math.Sqrt(burnP * burnP + burnN * burnN), max = Math.Min(180, Math.Max(20, DvLeft - 1000)); if (l > max) { burnP *= max / l; burnN *= max / l; } tries++; note = $"Correcting the fall, {missKm:0.0} km off"; since = t + 8; return;
            }
            note = $"On the way to the pad, {missKm:0.0} km off"; if (early) { tries = 3; double go = tf0 * (arc0 > 2.4 ? .35 : .1); if (go > 40 && h > env.atm + 30000) o.warp = go; since = t + 1; } else if (tries < 8) { double go = tf0 - 330; if (tries >= 7 || seen <= .2) { if (go > 60 && h > env.atm + 40000) { o.warp = go * .6; since = t + 1; } } }
        }

        /// <summary>Drag seen by the vehicle, used to correct its idea of itself. n: metres per second squared.</summary>
        public void LearnDrag(double n) { if (q < 400 || air.magnitude < 150) return; double k = n * mass * 2000 / (env.Rho(h) * air.sqrMagnitude * CdShape(air.magnitude / env.Sound(h))); if (k > 1 && k < 80) drag += (k - drag) * .006; }

        void Fall(ref LifterOrder o)
        {
            var back = -air.normalized; double s = air.magnitude, x = h - homeH, down = -Vector3d.Dot(air, up); o.nose = back; o.fins = true; double stop = StopHeight(down); 
            if (phase != LifterPhase.EntryBurn && x < Math.Max(stop, 900) && x < 11000) { Go(LifterPhase.Landing, "Landing burn"); Land(ref o); return; }
            if (t >= since) { since = t + .25; if (Miss(r, v, 0, out _, out _, out gapNow)) missKm = gapNow.magnitude / 1000; gapT = t; }
            if (phase == LifterPhase.Fall)
            {
                note = $"Falling engines first, {missKm:0.0} km off"; double far = -Vector3d.Dot(gapNow, Horizon(air).normalized);
                // the drag is known once the air is felt: brake off what is too far, in short burns, never turning round
                if (q > 900 && h > BrakeH + 1500 && t - phaseT > 5) { if (far > 1200) braking = true; if (far < 250) braking = false; } else braking = false;
                if (braking)
                {
                    o.centre = true; o.accel = Math.Max(.4, Math.Min(6, far / 1500)); note = $"Braking a little, {far / 1000:0.0} km too far"; return;
                }
                if (h < BrakeH && s > BrakeV + 40 && BrakeDv > 5) Go(LifterPhase.EntryBurn, "Braking burn"); else if (h < 14000) Go(LifterPhase.Glide, "Steering with the fins"); return;
            }
            if (phase == LifterPhase.EntryBurn)
            {
                double tgo = Math.Max(12, x / Math.Max(150, down) + 6); var side = Vector3d.Exclude(back, gapNow / tgo * 1.5); double along = Vector3d.Dot(gapNow, Horizon(air).normalized), rest = Math.Max(1, s - BrakeV); note = $"Braking burn, {s:0} m/s, {missKm:0.0} km off";
                if (BrakeDv <= 0 || s <= BrakeV || h < 5000) { Go(LifterPhase.Glide, "Steering with the fins"); return; }
                var push = side / Math.Max(2, rest / BrakeG); double lim = BrakeG * .4; if (push.magnitude > lim) push = push.normalized * lim; double hard = BrakeG * Math.Max(.75, Math.Min(1.35, 1 - along / 4000)); var a = back * hard + push; o.nose = a.normalized; o.ring = o.centre = true; o.accel = a.magnitude; return;
            }
            note = $"Steering with the fins, {missKm * 1000:0} m off"; var lift = Vector3d.Exclude(back, gapNow); if (lift.magnitude > 15 && q > 2000) o.nose = Within((back - lift.normalized * Math.Min(.10, lift.magnitude / 4000)).normalized, back, .10);     // leaning the hull away from the pad side lets the air push it there
        }
       
        Vector3d gapNow; double gapT; public string DbgGap(Vector3d r) { var a = Horizon(air); var d = a.normalized; var hm = Horizon(home - r); return $"vh {a.magnitude:0} pad ahead {Vector3d.Dot(hm, d):0} side {Vector3d.Exclude(d, hm).magnitude:0} fall-gap ahead {Vector3d.Dot(gapNow, d):0}"; }
        public double LandAccel => .66 * (thrustPair + thrustCentre) / mass;
        double StopHeight(double down, double m = 0) { double a = LandAccel * (m > 0 ? mass / m : 1) - g; return a < .5 ? 1e9 : down * down / (2 * a) + 40 + down * .8; }

        void Land(ref LifterOrder o)
        {
            o.fins = true; o.centre = true; double x = h - homeH, vz = Vector3d.Dot(air, up), down = -vz; var off = Horizon(home - r); var vh = Horizon(air); double d = off.magnitude, miss = d; if (miss > 600 && x < 2500 || miss > 4000) { off = Vector3d.zero; d = 0; }     // the pad is out of reach: come down softly right here
            o.legs = x < 700; missKm = miss / 1000;
            if (landed && In > 3) { o.centre = false; o.accel = 0; o.nose = up; Go(LifterPhase.Down, $"Landed, {miss:0} m from the middle of the pad"); return; }
            double tilt, az; Vector3d ah;
            if (x > 60 && !(d > 25 && x < 90))
            {
                double tgo = Math.Max(3, 2 * x / Math.Max(12, down)); ah = off * (6 / (tgo * tgo)) - vh * (4 / tgo); az = down * down / (2 * Math.Max(1, x - 25)); tilt = x > 600 ? .33 : .22;
                if (down < 8 + x * .02) az = 0; az += g; double brake = drag / (2000 * mass) * env.Rho(h) * air.sqrMagnitude * CdShape(air.magnitude / env.Sound(h)); az = Math.Max(g * .35, az - brake);
            }
            else
            {   // the last metres: sideways first, then straight down
                double want = d > 12 && x > 25 ? (x > 45 ? 4 : 0) : x > 25 ? 6 : x > 8 ? 3 : 1.3; az = g + (down - want) * 1.1; var vw = off * .22; if (vw.magnitude > 9) vw = vw.normalized * 9; ah = (vw - vh) * .7; tilt = x > 12 ? .20 : .07;
            }
            double lim = Math.Tan(tilt) * Math.Max(2, az); if (ah.magnitude > lim) ah = ah.normalized * lim; var a = up * Math.Max(1, az) + ah; o.nose = a.normalized; o.accel = Math.Max(0, a.magnitude); double one = thrustCentre / mass; o.pair = one < g * 1.25 || az > one * .95; if (o.accel > (thrustPair + thrustCentre) / mass * 1.02 && x > 45) o.ring = true; note = $"Landing, {x:0} m up, {miss:0} m off"; o.slow = true;
        }
    }
}
