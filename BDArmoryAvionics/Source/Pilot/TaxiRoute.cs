using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>Finds a way over the ground from here to there for a wide aeroplane: feels the ground with rays, keeps off steep bits, buildings, water and parked craft.</summary>
    public static class TaxiRoute
    {
        const int Ground = 1 << 15;
        struct Cell { public float h; public bool bad; }

        /// <summary>First a way with no kerb, bank or low roof under the wheels; only if there is none, any way that is not too steep.</summary>
        public static List<Vector3d> Find(Vessel v, Vector3 goal, float span)
        {
            var way = Find(v, goal, span, true); bool smooth = way != null; way ??= Find(v, goal, span, false); Debug.Log($"[BDArmoryAvionics]: taxi route for {v.vesselName}: {(way == null ? "none" : way.Count + " points, " + (smooth ? "smooth" : "rough") + string.Concat(way.Select(q => { var d = Vector3.ProjectOnPlane((Vector3)(v.mainBody.GetWorldSurfacePosition(q.x, q.y, v.altitude) - v.CoMD), v.up); return $" [{Vector3.Dot(d, Vector3.ProjectOnPlane(v.ReferenceTransform.up, v.up).normalized):0} ahead, {Vector3.Dot(d, v.ReferenceTransform.right):0} right]"; })))}"); return way;
        }

        static List<Vector3d> Find(Vessel v, Vector3 goal, float span, bool smooth)
        {
            Vector3 o = v.CoM, up = v.up, to = Vector3.ProjectOnPlane(goal - o, up), fx = to.normalized, fz = Vector3.Cross(up, fx); float step = Mathf.Clamp(span * 0.45f, 7f, 16f), len = to.magnitude; if (len > 9000f) return null; step = Mathf.Max(step, len / 260f);
            int nx = Mathf.CeilToInt(len / step), pad = Mathf.CeilToInt(Mathf.Max(350f, len * 0.25f) / step), W = nx + 2 * pad + 1, H = 2 * pad + 1, reach = Mathf.Max(1, Mathf.RoundToInt((span * 0.5f + 2f) / step)); var cells = new Dictionary<int, Cell>(); float h0 = 0;
            var craft = new List<(Vector2 p, float r)>(); foreach (var q in FlightGlobals.VesselsLoaded) if (q != v && q.LandedOrSplashed && !q.isEVA) { Vector3 r = (Vector3)q.CoM - o; craft.Add((new Vector2(Vector3.Dot(r, fx), Vector3.Dot(r, fz)), Mathf.Max(4f, q.vesselSize.magnitude * 0.45f) + span * 0.5f)); }
            float Feel(float x, float z, out bool ok) { Vector3 p = o + fx * x + fz * z + up * 250f; ok = Physics.Raycast(p, -up, out var hit, 600f, Ground, QueryTriggerInteraction.Ignore); float h = ok ? 250f - hit.distance : -999f; if (ok && FlightGlobals.getAltitudeAtPos(hit.point) < 0.5) ok = false; return h; }
            // the squares are far apart: feel the ground every 2 m between two of them, under both main wheels
            float track = Mathf.Clamp(span * 0.08f, 1f, 3f); var felt = new Dictionary<long, bool>();
            bool Even(int i0, int j0, int i1, int j1)
            {
                if (!smooth) return true; long key = ((long)(i0 * H + j0) << 32) | (uint)(i1 * H + j1); if (felt.TryGetValue(key, out bool was)) return was;
                Vector2 p0 = new((i0 - pad) * step, (j0 - pad) * step), p1 = new((i1 - pad) * step, (j1 - pad) * step), d = p1 - p0; int n = Mathf.Max(1, Mathf.CeilToInt(d.magnitude / 2f)); Vector2 side = new Vector2(-d.y, d.x).normalized * track; bool good = true;
                for (int w = -1; w <= 1 && good; w += 2) { float last = 0; for (int q = 0; q <= n && good; q++) { Vector2 x = p0 + d * q / n + side * w; float h = Feel(x.x, x.y, out bool ok); if (!ok || q > 0 && Mathf.Abs(h - last) > 0.4f) good = false; last = h; } }
                for (float w = -0.5f; w <= 0.5f && good; w += 0.25f) for (int q = 0; q <= n && good; q += 2) { if (w == 0) break; Vector2 x = p0 + d * q / n; float mid = Feel(x.x, x.y, out _); x += side / track * (w * span); if (Feel(x.x, x.y, out _) > mid + 2.2f) good = false; }          // nothing tall under the wings
                return felt[key] = good;
            }
            Cell At(int i, int j) { int k = i * H + j; if (cells.TryGetValue(k, out var c)) return c; c.h = Feel((i - pad) * step, (j - pad) * step, out bool ok); c.bad = !ok; if (ok) foreach (var q in craft) if ((q.p - new Vector2((i - pad) * step, (j - pad) * step)).magnitude < q.r) { c.bad = true; break; } cells[k] = c; return c; }
            int si = pad, sj = pad, gi = pad + nx, gj = pad, start = si * H + sj, end = gi * H + gj; h0 = At(si, sj).h; var g = new Dictionary<int, float> { [start] = 0 }; var from = new Dictionary<int, int>(); var open = new SortedSet<(float f, int k)> { (0, start) }; var shut = new HashSet<int>(); int count = 0;
            while (open.Count > 0 && count++ < 14000)
            {
                var top = open.Min; open.Remove(top); int k = top.k; if (k == end) break; if (!shut.Add(k)) continue; int i = k / H, j = k % H; var c = At(i, j);
                for (int di = -1; di <= 1; di++) for (int dj = -1; dj <= 1; dj++)
                    {
                        if (di == 0 && dj == 0) continue; int a = i + di, b = j + dj; if (a < 0 || b < 0 || a >= W || b >= H) continue; int n = a * H + b; if (shut.Contains(n)) continue; var q = At(a, b); if (n != end && q.bad) continue;
                        float d = step * (di != 0 && dj != 0 ? 1.414f : 1f), rise = Mathf.Abs(q.h - c.h) / d; if (rise > 0.14f) continue; float cost = d * (1f + rise * 12f);
                        for (int s = -1; s <= 1; s += 2) { var e = At(Mathf.Clamp(a - dj * reach * s, 0, W - 1), Mathf.Clamp(b + di * reach * s, 0, H - 1)); if (e.h > q.h + 2.2f || e.bad && n != end) cost += d * 8f; }          // room for the wings
                        float t = g[k] + cost; if (g.TryGetValue(n, out float old) && old <= t || !Even(i, j, a, b)) continue; g[n] = t; from[n] = k; open.Add((t + step * Mathf.Sqrt((a - gi) * (a - gi) + (b - gj) * (b - gj)), n));
                    }
            }
            if (!from.ContainsKey(end)) return null; var raw = new List<int> { end }; for (int k = end; from.TryGetValue(k, out int p); k = p) raw.Add(p); raw.Reverse();
            // pull it tight: skip corners while the straight line is clear
            bool Clear(int p, int q) { int i0 = p / H, j0 = p % H, i1 = q / H, j1 = q % H, n = Mathf.Max(Mathf.Abs(i1 - i0), Mathf.Abs(j1 - j0)); float last = At(i0, j0).h, dx = i1 - i0, dz = j1 - j0, m = Mathf.Max(0.01f, Mathf.Sqrt(dx * dx + dz * dz)), run = m * step / Mathf.Max(1, n); for (int s = 1; s <= n; s++) { float x = i0 + dx * s / n, z = j0 + dz * s / n; var c = At(Mathf.RoundToInt(x), Mathf.RoundToInt(z)); if (c.bad && s < n || Mathf.Abs(c.h - last) > 0.14f * run + 0.3f) return false; last = c.h; for (int w = -1; w <= 1; w += 2) { var e = At(Mathf.Clamp(Mathf.RoundToInt(x - dz / m * reach * w), 0, W - 1), Mathf.Clamp(Mathf.RoundToInt(z + dx / m * reach * w), 0, H - 1)); if (e.h > c.h + 2.2f || e.bad && s < n) return false; } } return Even(i0, j0, i1, j1); }
            var path = new List<Vector3d>(); int at = 0; while (at < raw.Count - 1) { int far = at + 1; for (int k = Mathf.Min(raw.Count - 1, at + 90); k > at + 1; k--) if (Clear(raw[at], raw[k])) { far = k; break; } at = far; int id = raw[at]; Vector3 w = o + fx * ((id / H - pad) * step) + fz * ((id % H - pad) * step); path.Add(new Vector3d(v.mainBody.GetLatitude(w), v.mainBody.GetLongitude(w), 0)); }
            return path;
        }

        /// <summary>Is the strip from the aeroplane towards a point (offset from it) free of anything tall, as wide as the wings?</summary>
        public static bool Free(Vessel v, Vector3 to, float span, float look)
        {
            Vector3 up = v.up; to = Vector3.ProjectOnPlane(to, up); float len = Mathf.Min(to.magnitude, look); if (len < 3f) return true; Vector3 d = to.normalized, side = Vector3.Cross(up, d), o = v.CoM; float w = span * 0.5f + 2f;
            float Down(Vector3 p) => Physics.Raycast(p + up * 200f, -up, out var h, 500f, Ground, QueryTriggerInteraction.Ignore) ? 200f - h.distance : -999f; float last = Down(o);
            for (float x = 0; x <= len; x += 3f) { float mid = Down(o + d * x); if (Mathf.Abs(mid - last) > 1.2f) return false; last = mid; for (int k = -4; k <= 4; k++) if (k != 0 && Down(o + d * x + side * (w * k / 4f)) > mid + 2.2f) return false; } return true;
        }

        /// <summary>How much of the ground around a place is free of buildings and tanks, 0 to 1: a wide jet needs room to turn before it can leave.</summary>
        public static float Open(Vector3 p, Vector3 up, float radius)
        {
            if (!Physics.Raycast(p + up * 200f, -up, out var h, 500f, Ground, QueryTriggerInteraction.Ignore)) return 0; float d0 = h.distance; Vector3 x = Vector3.Cross(up, Mathf.Abs(up.y) < 0.9f ? Vector3.up : Vector3.right).normalized, z = Vector3.Cross(up, x); int n = 0, ok = 0;
            for (float a = -radius; a <= radius; a += 7f) for (float b = -radius; b <= radius; b += 7f) { if (a * a + b * b > radius * radius) continue; n++; if (Physics.Raycast(p + x * a + z * b + up * 200f, -up, out var g, 500f, Ground, QueryTriggerInteraction.Ignore) && g.distance > d0 - 2.2f && FlightGlobals.getAltitudeAtPos(g.point) > 0.5) ok++; }
            return n == 0 ? 0 : (float)ok / n;
        }

        /// <summary>How far ahead the way is free of other craft and buildings.</summary>
        public static float Ahead(Vessel v, Vector3 dir, float width, float look = 90f)
        {
            float best = 999f; Vector3 up = v.up; foreach (var q in FlightGlobals.VesselsLoaded)
            {
                if (q == v || !q.LandedOrSplashed) continue; Vector3 r = Vector3.ProjectOnPlane((Vector3)(q.CoM - v.CoM), up); float x = Vector3.Dot(r, dir), size = Mathf.Max(3f, q.vesselSize.magnitude * 0.4f); if (x < 0 || x > look + size) continue; if ((r - dir * x).magnitude < width * 0.5f + size) best = Mathf.Min(best, x - size);
            }
            return best;
        }
    }
}
