using System;
using System.Collections.Generic;
using System.Linq;

namespace ELEFleet.Core
{
    public enum Shape { Screen, Column, Abreast, Wedge, Convoy }

    /// <summary>Where each ship belongs, how she gets there and how she keeps clear of the others. Frame: x to starboard, y ahead of the guide.</summary>
    public static class Formation
    {
        public struct Hull { public bool escort, sub; public double length; }

        /// <summary>One slot per ship; ship 0 is the guide and always at the origin.</summary>
        public static V2[] Slots(Shape shape, IList<Hull> ships, double gap)
        {
            int n = ships.Count; var o = new V2[n]; if (n < 2) return o; double longest = ships.Max(s => s.length); gap = Math.Max(gap, longest * 2.5);
            if (shape == Shape.Column) { for (int i = 1; i < n; i++) o[i] = new V2(0, -i * gap); return o; }
            if (shape == Shape.Abreast || shape == Shape.Wedge) { for (int i = 1; i < n; i++) { int k = (i + 1) / 2, side = i % 2 == 1 ? 1 : -1; o[i] = new V2(side * k * gap, shape == Shape.Wedge ? -k * gap : 0); } return o; }
            // the big ones or the cargo ships in the middle, escorts round them, submarines far ahead
            var core = new List<int>(); var ring = new List<int>(); var deep = new List<int>(); for (int i = 0; i < n; i++) if (i > 0 && ships[i].sub) deep.Add(i); else if (i > 0 && ships[i].escort) ring.Add(i); else core.Add(i);
            int wide = shape == Shape.Convoy ? Math.Max(1, (int)Math.Ceiling(Math.Sqrt(core.Count))) : 1; double half = 0;
            for (int k = 0; k < core.Count; k++) { int row = k / wide, col = k % wide; o[core[k]] = new V2(((col + 1) / 2) * (col % 2 == 1 ? 1 : -1) * gap, -row * gap); half = Math.Max(half, Math.Max(Math.Abs(o[core[k]].x), Math.Abs(o[core[k]].y) / 2)); }
            double mid = -((core.Count - 1) / wide) * gap / 2, r = half + gap * 1.6; int m = ring.Count; r = Math.Max(r, m * gap / 6.0);
            for (int k = 0; k < m; k++)
            {
                double a = m == 1 ? 0 : m < 5 ? -120 + 240.0 * k / (m - 1) : 360.0 * k / m; if (m == 2) a = k == 0 ? -40 : 40;      // few escorts cover the bows, more close the ring
                o[ring[k]] = new V2(Math.Sin(a * Nav.D2R) * r, mid + Math.Cos(a * Nav.D2R) * r);
            }
            for (int k = 0; k < deep.Count; k++) o[deep[k]] = new V2(((k + 1) / 2) * (k % 2 == 1 ? 1 : -1) * gap * 2, mid + r + gap * 2); return o;
        }

        /// <summary>After losses or a new shape: gives like ships the nearest like slot, so that nobody crosses the whole fleet. slots is reordered in place.</summary>
        public static void Reform(V2[] slots, IList<Hull> ships, IList<V2> now)
        {
            foreach (var kind in ships.Select((s, i) => (s, i)).Where(q => q.i > 0).GroupBy(q => (q.s.escort, q.s.sub)))
            {
                var who = kind.Select(q => q.i).ToList(); var free = who.Select(i => slots[i]).ToList(); var got = new V2[slots.Length];
                while (who.Count > 0) { int bi = 0, bj = 0; double best = 1e18; for (int i = 0; i < who.Count; i++) for (int j = 0; j < free.Count; j++) { double d = (now[who[i]] - free[j]).Len; if (d < best) { best = d; bi = i; bj = j; } } slots[who[bi]] = free[bj]; who.RemoveAt(bi); free.RemoveAt(bj); }
            }
        }

        /// <summary>Heading and speed that bring a ship into her slot and keep her there. All in east/north metres.</summary>
        public static void Keep(V2 pos, V2 slot, double course, double speed, double flank, out double heading, out double way)
        {
            V2 f = V2.Head(course), r = V2.Head(course + 90), e = slot - pos; double ahead = V2.Dot(e, f), side = V2.Dot(e, r);
            if (speed < .5) { double d = e.Len; heading = d > 60 ? e.Bearing : course; way = d < 60 ? 0 : Math.Min(flank * .7, d / 40); return; }        // fleet at rest: go there and stop
            if (ahead > 1500) { double t = Math.Min(900, e.Len / Math.Max(2, flank - speed * .5)); heading = (slot + f * (speed * t) - pos).Bearing; way = flank; return; }     // far astern: cut the corner
            double off = Math.Atan2(side, 500 + Math.Abs(side) * .35 + Math.Max(0, ahead) * .3) / Nav.D2R; off = Math.Max(-65, Math.Min(65, off)); heading = Nav.Norm(course + off);
            way = (speed + Math.Max(-.55 * speed, ahead / 45)) / Math.Max(.6, Math.Cos(off * Nav.D2R)); way = Math.Max(Math.Min(2.5, speed), Math.Min(flank, way));
        }

        public struct Other { public V2 pos, vel; public double room; public bool standsOn; }
        /// <summary>Looks four minutes ahead; when someone comes too near, takes the smallest change of course that clears, to starboard first, and slows down if nothing does.</summary>
        public static bool Avoid(V2 pos, IList<Other> others, double room, ref double heading, ref double speed)
        {
            double Worst(double h, double v) { double w = 1e9; V2 me = V2.Head(h) * v; foreach (var o in others) { V2 p = o.pos - pos, q = o.vel - me; double qq = V2.Dot(q, q), t = qq < 1e-4 ? 0 : Math.Max(0, Math.Min(240, -V2.Dot(p, q) / qq)); double need = room + o.room + (o.standsOn ? 40 : 0), gap = (p + q * t).Len - need; if (gap < 0 && t > 120) gap *= .5; w = Math.Min(w, gap); } return w; }
            if (others.Count == 0 || Worst(heading, speed) >= 0) return false; double bh = heading, bv = speed, best = Worst(heading, speed);
            foreach (double k in new[] { 1.0, .5 }) foreach (double d in new[] { 15.0, -15, 30, -30, 50, -50, 75, -75, 110, -110 }) { double w = Worst(heading + d, speed * k); if (w > best + (d < 0 ? 15 : 5)) { best = w; bh = heading + d; bv = speed * k; } if (best >= 0) goto done; }
            done: heading = Nav.Norm(bh); speed = bv; return true;
        }

        static readonly int[] Zig = { 1, -1, -1, 1, 0, -1, 1, 1, -1, 0 };
        /// <summary>Degrees off the base course at this moment; the pattern sums to nothing, so the fleet still arrives.</summary>
        public static double ZigZag(double ut, double width = 25, double leg = 180) => Zig[(int)((long)(Math.Max(0, ut) / leg) % Zig.Length)] * width;
    }

    /// <summary>Who shoots at whom.</summary>
    public static class Fire
    {
        public class Gun { public int id; public V2 pos; public double range, power; }
        public class Aim { public int id; public V2 pos; public double worth, defence; }
        public struct Shot { public int target, salvo; }

        /// <summary>One ship to each target, the most dangerous first; ships left over double up where the defence is thickest.</summary>
        public static Dictionary<int, Shot> Share(IList<Gun> guns, IList<Aim> aims, Dictionary<int, Shot> before = null)
        {
            var o = new Dictionary<int, Shot>(); var free = guns.ToList(); var on = aims.ToDictionary(a => a.id, a => 0.0);
            double Near(Aim a) => guns.Count == 0 ? 0 : guns.Min(g => (g.pos - a.pos).Len); int Salvo(Aim a) => (int)Math.Max(1, Math.Min(8, Math.Ceiling(1 + a.defence / 3)));
            double Score(Gun g, Aim a) => (g.pos - a.pos).Len * (before != null && before.TryGetValue(g.id, out var b) && b.target == a.id ? .7 : 1);       // nobody changes target for a trifle
            foreach (var a in aims.OrderByDescending(a => a.worth / (5000 + Near(a)))) { Gun best = null; foreach (var g in free) if ((g.pos - a.pos).Len <= g.range && (best == null || Score(g, a) < Score(best, a))) best = g; if (best == null) continue; free.Remove(best); on[a.id] += best.power; o[best.id] = new Shot { target = a.id, salvo = Salvo(a) }; }
            foreach (var g in free) { Aim best = null; double w = 0; foreach (var a in aims) { if ((g.pos - a.pos).Len > g.range) continue; double s = (a.worth + a.defence) / (1 + on[a.id]); if (s > w) { w = s; best = a; } } if (best != null) { on[best.id] += g.power; o[g.id] = new Shot { target = best.id, salvo = Salvo(best) }; } }
            return o;
        }

        /// <summary>The ship whose sector a bearing falls into; -1 without ships. In the inner zone everybody defends.</summary>
        public static int Sector(IList<V2> ships, V2 centre, V2 threat) { int b = -1; double best = 1e9; double t = (threat - centre).Bearing; for (int i = 0; i < ships.Count; i++) { V2 q = ships[i] - centre; double d = q.Len < 50 ? 100 : Math.Abs(Nav.Turn(q.Bearing, t)); if (d < best) { best = d; b = i; } } return b; }
    }
}
