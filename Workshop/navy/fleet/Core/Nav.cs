using System;
using System.Collections.Generic;
using System.Globalization;

namespace ELEFleet.Core
{
    /// <summary>A place on the sea in degrees.</summary>
    public struct Geo { public double lat, lon; public Geo(double la, double lo) { lat = la; lon = lo; } public override string ToString() => string.Format(CultureInfo.InvariantCulture, "{0:0.00}, {1:0.00}", lat, lon); }

    /// <summary>Metres to starboard (x) and ahead (y), or east and north.</summary>
    public struct V2
    {
        public double x, y; public V2(double a, double b) { x = a; y = b; }
        public static V2 operator +(V2 a, V2 b) => new V2(a.x + b.x, a.y + b.y); public static V2 operator -(V2 a, V2 b) => new V2(a.x - b.x, a.y - b.y); public static V2 operator *(V2 a, double k) => new V2(a.x * k, a.y * k);
        public double Len => Math.Sqrt(x * x + y * y); public static double Dot(V2 a, V2 b) => a.x * b.x + a.y * b.y;
        /// <summary>Unit vector of a compass heading in east/north axes.</summary>
        public static V2 Head(double deg) => new V2(Math.Sin(deg * Nav.D2R), Math.Cos(deg * Nav.D2R));
        public double Bearing => Nav.Norm(Math.Atan2(x, y) / Nav.D2R);
    }

    /// <summary>Great circle navigation on a round planet.</summary>
    public static class Nav
    {
        public const double D2R = Math.PI / 180;
        public static double R = 600000;
        public static double Norm(double deg) { deg %= 360; return deg < 0 ? deg + 360 : deg; }
        /// <summary>Signed difference b - a, -180..180.</summary>
        public static double Turn(double a, double b) { double d = Norm(b - a); return d > 180 ? d - 360 : d; }
        public static double Lon(double lon) { lon = Norm(lon); return lon > 180 ? lon - 360 : lon; }

        /// <summary>Which sea gate belongs to a berth: the nearest one; -1 if the harbour has none.</summary>
        public static int Gate(Geo berth, IList<Geo> gates) { int b = -1; double d = 1e18; for (int i = 0; i < gates.Count; i++) { double e = Dist(berth, gates[i]); if (e < d) { d = e; b = i; } } return b; }
        /// <summary>Does a ship at a place, seen from a berth or a bow, lie in the lane of a given half width between two distances ahead?</summary>
        public static bool InLane(Geo at, double course, Geo other, double half, double from, double to) { var p = Local(at, other); double y = V2.Dot(p, V2.Head(course)), x = V2.Dot(p, V2.Head(course + 90)); return Math.Abs(x) < half && y > from && y < to; }
        public static double Dist(Geo a, Geo b)
        {
            double p = Math.Sin((b.lat - a.lat) * D2R / 2), q = Math.Sin((b.lon - a.lon) * D2R / 2), h = p * p + Math.Cos(a.lat * D2R) * Math.Cos(b.lat * D2R) * q * q;
            return 2 * R * Math.Asin(Math.Min(1, Math.Sqrt(h)));
        }
        public static double Bearing(Geo a, Geo b)
        {
            double d = (b.lon - a.lon) * D2R, la = a.lat * D2R, lb = b.lat * D2R;
            return Norm(Math.Atan2(Math.Sin(d) * Math.Cos(lb), Math.Cos(la) * Math.Sin(lb) - Math.Sin(la) * Math.Cos(lb) * Math.Cos(d)) / D2R);
        }
        public static Geo Go(Geo a, double bearing, double metres)
        {
            double s = metres / R, t = bearing * D2R, la = a.lat * D2R, lb = Math.Asin(Math.Sin(la) * Math.Cos(s) + Math.Cos(la) * Math.Sin(s) * Math.Cos(t));
            return new Geo(lb / D2R, Lon(a.lon + Math.Atan2(Math.Sin(t) * Math.Sin(s) * Math.Cos(la), Math.Cos(s) - Math.Sin(la) * Math.Sin(lb)) / D2R));
        }
        /// <summary>Position of b seen from a in metres east and north; good for some hundred kilometres.</summary>
        public static V2 Local(Geo a, Geo b) => V2.Head(Bearing(a, b)) * Dist(a, b);
        public static Geo Offset(Geo a, V2 eastNorth) => Go(a, eastNorth.Bearing, eastNorth.Len);
        /// <summary>A formation slot (starboard, ahead) of a guide on a course.</summary>
        public static Geo Slot(Geo guide, double course, V2 slot) => Offset(guide, V2.Head(course) * slot.y + V2.Head(course + 90) * slot.x);
    }

    /// <summary>A way over water run at a steady speed: the place is a plain function of game time, so nothing has to be moved.</summary>
    public class Track
    {
        public readonly List<Geo> pts; public readonly double[] cum; public double t0, s0, v;
        public Track(List<Geo> way, double depart, double speed) { pts = way; t0 = depart; v = Math.Max(.1, speed); cum = new double[way.Count]; for (int i = 1; i < way.Count; i++) cum[i] = cum[i - 1] + Nav.Dist(way[i - 1], way[i]); }
        public double Length => cum[cum.Length - 1]; public Geo End => pts[pts.Count - 1]; public double Arrive => t0 + (Length - s0) / v;
        public double S(double ut) => Math.Max(0, Math.Min(Length, s0 + v * Math.Max(0, ut - t0)));
        int Leg(double s) { int a = 0, b = cum.Length - 1; while (b - a > 1) { int m = (a + b) / 2; if (cum[m] <= s) a = m; else b = m; } return a; }
        public Geo Pos(double s) { if (pts.Count < 2 || s <= 0) return pts[0]; if (s >= Length) return End; int i = Leg(s); return Nav.Go(pts[i], Nav.Bearing(pts[i], pts[i + 1]), s - cum[i]); }
        public double Course(double s) { if (pts.Count < 2) return 0; int i = Leg(Math.Max(0, Math.Min(s, Length - 1))); var p = Pos(Math.Min(s, Length - 1)); return Nav.Bearing(p, pts[i + 1]); }
        /// <summary>Continue from s at this moment, with a new speed if given.</summary>
        public void Sync(double s, double ut, double speed = 0) { s0 = Math.Max(0, Math.Min(Length, s)); t0 = ut; if (speed > 0) v = speed; }
        /// <summary>How far along the way a real ship is; looks only near where she was.</summary>
        public double Project(Geo p, double near) { double best = 1e18, at = near; for (double s = Math.Max(0, near - 3000); s <= Math.Min(Length, near + 9000); s += 200) { double d = Nav.Dist(p, Pos(s)); if (d < best) { best = d; at = s; } } return at; }
    }

    /// <summary>Tree of names and values for the save file; the game side turns it into a ConfigNode.</summary>
    public class Bag
    {
        public string name; public readonly List<KeyValuePair<string, string>> vals = new List<KeyValuePair<string, string>>(); public readonly List<Bag> kids = new List<Bag>();
        public Bag(string n) { name = n; } static readonly CultureInfo C = CultureInfo.InvariantCulture;
        public Bag Kid(string n) { var b = new Bag(n); kids.Add(b); return b; } public IEnumerable<Bag> Kids(string n) { foreach (var k in kids) if (k.name == n) yield return k; }
        public void Set(string k, string v) => vals.Add(new KeyValuePair<string, string>(k, (v ?? "").Replace("{", "(").Replace("}", ")").Replace("//", "/").Replace("\n", " ")));
        public void Set(string k, double v) => Set(k, v.ToString("R", C)); public void Set(string k, bool v) => Set(k, v ? "True" : "False");
        public void Set(string k, Geo g) => Set(k, g.lat.ToString("R", C) + "," + g.lon.ToString("R", C));
        public string S(string k, string d = "") { foreach (var v in vals) if (v.Key == k) return v.Value; return d; }
        public IEnumerable<string> All(string k) { foreach (var v in vals) if (v.Key == k) yield return v.Value; }
        public double D(string k, double d = 0) => double.TryParse(S(k), NumberStyles.Float, C, out double x) && !double.IsNaN(x) ? x : d; public int I(string k, int d = 0) => (int)D(k, d);
        public bool B(string k, bool d = false) => bool.TryParse(S(k), out bool x) ? x : d; public T E<T>(string k, T d) where T : struct => Enum.TryParse(S(k), true, out T x) ? x : d;
        public static Geo G(string s) { var a = (s ?? "").Split(','); return a.Length == 2 && double.TryParse(a[0], NumberStyles.Float, C, out double x) && double.TryParse(a[1], NumberStyles.Float, C, out double y) ? new Geo(x, y) : default; }
    }
}
