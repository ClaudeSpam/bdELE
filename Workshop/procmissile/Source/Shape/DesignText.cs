// Missile Foundry: one missile design as one line of text. The same line is kept in craft files, saved parts and design files.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
namespace MissileFoundry
{
    public static class DesignText
    {
        static readonly CultureInfo C = CultureInfo.InvariantCulture;
        static string N(float f) { return Math.Round(f, 4).ToString("0.####", C); }
        static string N(params float[] f) { return string.Join(",", f.Select(q => N(q)).ToArray()); }
        /// <summary>Names may hold letters, digits, spaces and a few signs, so they are always safe in a KSP file.</summary>
        public static string CleanName(string s) { var b = new StringBuilder(); foreach (char c in s ?? "") if (char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '.' || c == '+') b.Append(c); var o = b.ToString().Trim(); return o.Length == 0 ? "Missile" : o.Length > 32 ? o.Substring(0, 32).Trim() : o; }
        public static string Write(MissileDesign d)
        {
            var o = new List<string> { "v:1", "name:" + CleanName(d.name), "size:" + N(d.diameter, d.noseDiameter), "len:" + N(d.motor, d.warhead, d.seeker, d.nose, d.step),
                "kind:" + string.Join(",", new[] { d.noseStyle.ToString(), d.tail.ToString(), d.ducts.ToString(), d.seekerKind.ToString(), d.guide.ToString(), d.warheadKind.ToString() }),
                "opt:" + N(d.lugs ? 1 : 0, d.raceway ? 1 : 0, d.fragCase ? 1 : 0, d.twoTone ? 1 : 0, d.stencilAt, d.punch) };
            foreach (var f in d.fins) o.Add("fin:" + f.style + "," + N(f.count, f.at, f.root, f.tip, f.span, f.sweep, f.roll, f.spread, f.moves ? 1 : 0, f.tipColour ? 1 : 0));
            foreach (var p in d.points)
            {
                o.Add("pt:" + N(p.t, p.wide, p.tall, p.lift, p.square, p.taper, p.shift)); if (p.dx == null && p.sharp == 0) continue;
                var r = new List<float> { p.sharp }; if (p.dx != null) for (int i = 0; i < ShapePoint.Ring; i++) if (Math.Abs(p.dx[i]) > 5e-5f || Math.Abs(p.dy[i]) > 5e-5f) { r.Add(i); r.Add(p.dx[i]); r.Add(p.dy[i]); } if (r.Count > 1 || p.sharp != 0) o.Add("ring:" + N(r.ToArray()));
            }
            foreach (var s in d.stages) o.Add("stage:" + N(s.length, s.diameter, s.fins, s.grid ? 1 : 0) + (s.engine != EngineKind.Solid || s.wait != 0 ? "," + N((int)s.engine, s.wait) : ""));
            if (d.engine != EngineKind.Solid || d.wait != 0) o.Add("engine:" + N((int)d.engine, d.wait)); if (d.yield > 0) o.Add("nuke:" + N(d.yield, d.emp ? 1 : 0)); if (d.Carries) o.Add("load:" + N(d.loadCount, d.loadKind, d.loadYield, d.releaseAt) + (d.loadKind == 2 ? "," + d.loadText : ""));
            if (d.engage >= 0) o.Add("engage:" + d.engage); if (d.seeker2 >= 0) o.Add("seek2:" + N(d.seeker2, d.seeker2At)); if (d.endGuide >= 0) o.Add("end:" + N(d.endGuide, d.endAt)); foreach (var t in Tune.All) { float q; if (d.tune.TryGetValue(t.key, out q)) o.Add("set:" + t.key + "," + N(q)); }
            foreach (var u in d.rules) o.Add("rule:" + u.a + "," + N(u.x) + "," + u.b + "," + N(u.y) + "," + u.act + "," + N(u.value) + "," + (u.after ? "1" : "0"));
            foreach (var c in d.colours) o.Add("col:" + N(c[0], c[1], c[2]));
            return string.Join(";", o.ToArray());
        }
        static T E<T>(string s) { return (T)Enum.Parse(typeof(T), s, true); }
        static float Lim(float v, float a, float b) { return float.IsNaN(v) ? a : Math.Max(a, Math.Min(b, v)); }
        /// <summary>Reads a design; returns null if the text is not one. Every number is held inside safe limits.</summary>
        public static MissileDesign Read(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            try
            {
                var d = new MissileDesign(); var cols = new List<float[]>(); bool size = false;
                foreach (var part in text.Split(';'))
                {
                    int k = part.IndexOf(':'); if (k < 0) continue; string key = part.Substring(0, k).Trim(), val = part.Substring(k + 1).Trim(); if (key == "name") { d.name = CleanName(val); continue; }
                    var a = val.Split(','); Func<int, float> F = i => float.Parse(a[i], C);
                    switch (key)
                    {
                        case "size": d.diameter = F(0); d.noseDiameter = F(1); size = true; break;
                        case "len": d.motor = F(0); d.warhead = F(1); d.seeker = F(2); d.nose = F(3); d.step = F(4); break;
                        case "kind": d.noseStyle = E<NoseStyle>(a[0]); d.tail = E<TailStyle>(a[1]); d.ducts = E<DuctStyle>(a[2]); d.seekerKind = E<SeekerKind>(a[3]); d.guide = E<Guide>(a[4]); d.warheadKind = E<WarheadKind>(a[5]); break;
                        case "opt": d.lugs = F(0) > .5f; d.raceway = F(1) > .5f; d.fragCase = F(2) > .5f; d.twoTone = F(3) > .5f; d.stencilAt = F(4); d.punch = F(5); break;
                        case "fin": d.fins.Add(new FinSet { style = E<FinStyle>(a[0]), count = (int)F(1), at = F(2), root = F(3), tip = F(4), span = F(5), sweep = F(6), roll = F(7), spread = F(8), moves = F(9) > .5f, tipColour = F(10) > .5f }); break;
                        case "pt": d.points.Add(new ShapePoint(F(0), F(1), F(2), F(3), F(4), F(5), F(6))); break;
                        case "ring": { if (d.points.Count == 0) break; var p = d.points[d.points.Count - 1]; p.sharp = F(0); for (int i = 1; i + 2 < a.Length; i += 3) { if (p.dx == null) { p.dx = new float[ShapePoint.Ring]; p.dy = new float[ShapePoint.Ring]; } int j = (int)F(i); if (j < 0 || j >= ShapePoint.Ring) continue; p.dx[j] = F(i + 1); p.dy[j] = F(i + 2); } break; }
                        case "stage": d.stages.Add(new BoostStage(F(0), F(1), F(2), F(3) > .5f, a.Length > 4 ? (EngineKind)(int)Lim(F(4), 0, 5) : EngineKind.Solid, a.Length > 5 ? F(5) : 0)); break;
                        case "engine": d.engine = (EngineKind)(int)Lim(F(0), 0, 5); d.wait = F(1); break;
                        case "nuke": d.yield = F(0); d.emp = F(1) > .5f; break;
                        case "load": d.loadCount = (int)F(0); d.loadKind = (int)F(1); d.loadYield = F(2); d.releaseAt = F(3); if (a.Length > 4) d.loadText = a[4]; break;
                        case "engage": d.engage = (int)F(0); break;
                        case "seek2": d.seeker2 = (int)F(0); d.seeker2At = F(1); break;
                        case "end": d.endGuide = (int)F(0); d.endAt = F(1); break;
                        case "set": if (Tune.Of(a[0]) != null) d.tune[a[0]] = F(1); break;
                        case "rule": d.rules.Add(new Rule(E<When>(a[0]), F(1), E<Do>(a[4]), F(5), E<When>(a[2]), F(3), a[6] == "1")); break;
                        case "col": cols.Add(new[] { F(0), F(1), F(2) }); break;
                    }
                }
                if (!size || cols.Count != MeshMaker.Slots) return null; d.colours = cols.ToArray(); Tidy(d); return d;
            }
            catch (Exception) { return null; }
        }
        /// <summary>A whole design as one value inside another design.</summary>
        public static string Pack(MissileDesign d) { d = Copy(d); d.loadCount = 0; return Write(d).Replace(';', '|').Replace(':', '!').Replace(',', '_'); }
        public static string Unpack(string t) { return (t ?? "").Replace('|', ';').Replace('!', ':').Replace('_', ','); }
        public static MissileDesign Copy(MissileDesign d) { return Read(Write(d)); }
        public static void Tidy(MissileDesign d)
        {
            d.diameter = Lim(d.diameter, .06f, 1.5f); d.noseDiameter = Lim(d.noseDiameter, d.diameter * .4f, d.diameter); d.motor = Lim(d.motor, .15f, 8); d.warhead = Lim(d.warhead, .1f, 4); d.seeker = Lim(d.seeker, .08f, 3); d.nose = Lim(d.nose, d.diameter * .4f, 4); d.step = Lim(d.step, .05f, 1.5f);
            d.stencilAt = Lim(d.stencilAt, 0, .9f); d.punch = Lim(d.punch, .4f, 2.5f); if (d.fins.Count > 4) d.fins.RemoveRange(4, d.fins.Count - 4);
            foreach (var f in d.fins) { f.count = (int)Lim(f.count, 1, 8); f.at = Lim(f.at, 0, .97f); f.root = Lim(f.root, .04f, 4); f.tip = Lim(f.tip, .02f, 4); f.span = Lim(f.span, .03f, 3); f.sweep = Lim(f.sweep, -1.5f, 4); f.spread = Lim(f.spread, 20, 360); f.roll = Lim(f.roll, -360, 360); }
            d.points = d.points.OrderBy(p => p.t).Take(12).ToList(); if (d.points.Count == 1) d.points.Clear();
            for (int i = 0; i < d.points.Count; i++) { var p = d.points[i]; p.t = i == 0 ? 0 : i == d.points.Count - 1 ? 1 : Lim(p.t, .01f, .99f); p.wide = Lim(p.wide, .15f, 4); p.tall = Lim(p.tall, .15f, 4); p.lift = Lim(p.lift, -2, 2); p.shift = Lim(p.shift, -2, 2); p.square = Lim(p.square, 1.5f, 8); p.taper = Lim(p.taper, -.8f, .8f); p.sharp = Lim(p.sharp, 0, 1); if (p.dx != null) for (int j = 0; j < ShapePoint.Ring; j++) { p.dx[j] = Lim(p.dx[j], -3, 3); p.dy[j] = Lim(p.dy[j], -3, 3); } }
            if (d.stages.Count > 2) d.stages.RemoveRange(2, d.stages.Count - 2); if (d.tail == TailStyle.Bomb || d.guide == Guide.Torpedo) d.stages.Clear(); foreach (var s in d.stages) { s.length = Lim(s.length, .3f, 8); s.diameter = Lim(s.diameter, d.diameter * .5f, Math.Min(3, d.diameter * 4)); s.fins = Lim(s.fins, 0, 2); if (s.engine == EngineKind.None || s.engine == EngineKind.Prop) s.engine = EngineKind.Solid; s.wait = s.wait < 0 ? -1 : Lim(s.wait, 0, 120); }
            if (d.tail == TailStyle.Bomb) d.engine = EngineKind.None; else if (d.tail == TailStyle.Jet) d.engine = EngineKind.Jet; else if (d.engine == EngineKind.Jet) d.tail = TailStyle.Jet; if (d.guide == Guide.Torpedo && d.tail != TailStyle.Bomb && d.engine != EngineKind.Jet) d.engine = EngineKind.Solid; d.wait = d.wait < 0 ? -1 : Lim(d.wait, 0, 120);
            d.loadCount = (int)Lim(d.loadCount, 0, 8); d.loadKind = (int)Lim(d.loadKind, 0, 2); if (d.loadKind == 2 && string.IsNullOrEmpty(d.loadText)) d.loadKind = 0; d.releaseAt = Lim(d.releaseAt, 0, 60000); if (d.Carries) d.yield = 0; if (d.yield > 0) d.yield = Lim(d.yield, .05f, MissilePhysics.MostYield(d)); d.loadYield = Lim(d.loadYield, 0, 5000); if (d.loadYield > 0 && d.Carries && d.loadKind != 2) d.loadYield = Payload.One(d).yield;
            if (d.rules.Count > 8) d.rules.RemoveRange(8, d.rules.Count - 8); for (int i = 0; i < d.rules.Count; i++) { var u = d.rules[i]; if (u.a == When.Nothing) u.a = When.Time; if (i == 0) u.after = false; if (u.act == Do.FlyAs) u.value = (int)Lim(u.value, 0, 8); if (u.act == Do.Throttle) u.value = Lim(u.value, 0, 1); } if (d.endGuide > 8 || d.endGuide == (int)Guide.Torpedo) d.endGuide = -1; if (d.seeker2 > 4) d.seeker2 = -1; if (d.engage > 15) d.engage = -1; d.seeker2At = Lim(d.seeker2At, 500, 60000); d.endAt = Lim(d.endAt, 200, 60000); foreach (var t in Tune.All) { float q; if (d.tune.TryGetValue(t.key, out q)) d.tune[t.key] = Lim(q, t.lo, t.hi); }
        }
    }
}
