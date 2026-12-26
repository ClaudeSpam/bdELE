// Missile Foundry: the Motor, Stages, Warhead, Seeker, Flight and Rules pages of the editor.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
namespace MissileFoundry
{
    public partial class FoundryWindow
    {
        // a page of buttons, for choices with too many answers to fit in one row
        string asking; string[] askNames; int askNow; Action<int> askDone;
        void Ask(string title, string[] names, int now, Action<int> done) { asking = title; askNames = names; askNow = now; askDone = done; }
        bool Asking()
        {
            if (asking == null) return false; y += 6; var h = Row(36); GUI.Label(h, asking, Look.Bold); if (Look.Button(new Rect(h.xMax - 90, h.y + 2, 90, 30), "Back")) { asking = null; return true; }
            for (int i = 0; i < askNames.Length; i++) { var r = new Rect(16 + i % 2 * 267, y + i / 2 * 38, 261, 32); if (Look.Button(r, askNames[i], i == askNow)) { Changing(); var go = askDone; asking = null; go(i); dirtyAll = true; return true; } } return true;
        }
        /// <summary>A label and a button that shows the present answer; pressing it opens the page of answers.</summary>
        void Choice(Rect r, string label, string title, string[] names, int now, Action<int> done, float from = 122) { if (label != null) GUI.Label(new Rect(r.x, r.y, from, 30), label, Look.Label); if (Look.Button(new Rect(r.x + from, r.y, r.width - from, 30), now >= 0 && now < names.Length ? names[now] : "")) Ask(title, names, now, done); }
        float Bar(Rect r, string key, string name, float v, float lo, float hi, float scale, string fmt, string unit) { float n = Look.Slide(r, key + tab, name, v, lo, hi, scale, fmt, unit); if (Mathf.Abs(n - v) > 1e-5f * Mathf.Max(1, Mathf.Abs(v))) { Changing(); if (GUIUtility.hotControl == 0) dirtyAll = true; } return n; }
        static string[] Styles { get { return Enumerable.Range(0, 9).Select(i => MissileSpec.Style((Guide)i)).ToArray(); } }
        static readonly string[] Eyes = { "Heat", "Radar", "Laser", "GPS", "Enemy radar" };

        void MotorTab()
        {
            bool bomb = d.tail == TailStyle.Bomb, torp = d.guide == Guide.Torpedo; Title("Engine"); int e = bomb ? -1 : (int)d.engine, n; var r = Row(36); n = Look.Pick(new Rect(r.x, r.y + 3, r.width, 30), Engines.Names, e);
            if (n != e) { Changing(); d.engine = (EngineKind)n; if (d.engine == EngineKind.Jet) d.tail = TailStyle.Jet; else if (d.tail == TailStyle.Jet || bomb) d.tail = d.engine == EngineKind.Prop || d.engine == EngineKind.None ? TailStyle.BoatTail : TailStyle.Rocket; if (d.engine == EngineKind.Ramjet && d.ducts == DuctStyle.None) d.ducts = DuctStyle.Quad; dirtyAll = true; }
            GUI.Label(Row(24), bomb ? "This is a bomb. Pick an engine to make it a missile." : torp ? "Torpedoes run on their own electric motor." : Engines.Notes[(int)d.engine], Look.Small);
            Title("Tail end"); int t = bomb ? 2 : d.tail == TailStyle.BoatTail ? 1 : d.tail == TailStyle.Jet ? -1 : 0, m; r = Row(36); m = Look.Pick(new Rect(r.x, r.y + 3, r.width, 30), new[] { "Full width", "Slim", "Bomb, no motor" }, t); if (m != t) { Changing(); d.tail = m == 0 ? TailStyle.Rocket : m == 1 ? TailStyle.BoatTail : TailStyle.Bomb; if (d.engine == EngineKind.Jet) d.engine = EngineKind.Solid; dirtyAll = true; }
            Title("Air intakes"); d.ducts = Pick(new[] { "None", "One below", "Two", "Four" }, d.ducts); if (d.engine == EngineKind.Solid && !bomb) GUI.Label(Row(24), d.ducts != DuctStyle.None ? "With intakes, the motor burns longer and reaches farther." : "Add intakes to a solid rocket for a longer burn.", Look.Small);
            Title("Size and burn"); d.motor = V(bomb || d.engine == EngineKind.None ? "Body length" : "Length", d.motor, .3f, 6); if (!bomb && d.engine != EngineKind.None) d.punch = V("Push", d.punch, .4f, 2.5f, 100, "0", "%");
            if (!bomb && !torp && d.engine != EngineKind.None) { r = Row(34); d.wait = Light(r, "own", d.wait); }
            y += 8; r = Row(30); d.lugs = Tick(new Rect(r.x, r.y, 170, 30), "Mounting lugs", d.lugs); d.raceway = Tick(new Rect(r.x + 178, r.y, 170, 30), "Cable covers", d.raceway);
        }
        /// <summary>When a motor lights: after a wait, or when a rule says so.</summary>
        float Light(Rect r, string key, float wait, float from = 0) { bool rule = wait < 0; if (Look.Button(new Rect(r.xMax - 82, r.y + 2, 82, 28), "By a rule", rule) ) { Changing(); dirtyAll = true; return rule ? 0 : -1; } var q = new Rect(r.x + from, r.y, r.width - from - 90, r.height); if (rule) { GUI.Label(q, "Lights when a rule says so. Add it in Rules.", Look.Label); return wait; } return Bar(q, "wait" + key, "Wait to light", wait, 0, 30, 1, "0.0", "s"); }

        void StageTab()
        {
            Title("Stages that drop off"); if (d.tail == TailStyle.Bomb || d.guide == Guide.Torpedo) { GUI.Label(new Rect(16, y, w0, 60), "Bombs and torpedoes have no stages. Give it a motor first, or pick another way to fly.", Look.Note); return; }
            var r = Row(36); int n = d.stages.Count, m = Look.Pick(new Rect(r.x, r.y + 3, r.width, 30), new[] { "None", "One booster", "Two boosters" }, n);
            if (m != n) { Changing(); while (d.stages.Count > m) d.stages.RemoveAt(d.stages.Count - 1); while (d.stages.Count < m) { var u = d.stages.Count == 0 ? null : d.stages[d.stages.Count - 1]; d.stages.Add(u == null ? new BoostStage(Mathf.Clamp(d.Length * .55f, .5f, 6), d.diameter * 1.3f, .75f) : new BoostStage(u.length * 1.15f, u.diameter * 1.25f, .75f)); if (u != null) u.fins = 0; } dirtyAll = true; }
            if (m == 0) { GUI.Label(new Rect(16, y + 4, w0, 60), "A booster sits behind the missile, burns first and falls away. Then the missile's own engine takes over. It gives a lot more speed and range.", Look.Note); return; }
            for (int i = m - 1; i >= 0; i--)
            {
                var g = d.stages[i]; string k = " " + i; y += 4; r = Row(26); GUI.Label(r, "Stage " + (m - i) + (i == m - 1 ? ", fires first" : ", fires next"), Look.Bold); GUI.Label(r, "Fuel " + (Target.Spec.phys.stageFuel.Length > i ? Target.Spec.phys.stageFuel[i] : 0).ToString("0") + " kg", Look.Right);
                r = Row(33); int e = (int)g.engine, q = Look.Pick(new Rect(r.x, r.y + 1, r.width, 28), new[] { "Solid", "Liquid", "Ramjet", "Jet" }, e); if (q != e) { Changing(); g.engine = (EngineKind)q; dirtyAll = true; }
                g.length = VS("Length", k, g.length, .3f, 6, 1, "0.00", "m", 31); g.diameter = VS("Diameter", k, g.diameter, d.diameter * .6f, d.diameter * 3, 1, "0.00", "m", 31); r = Row(31); g.fins = Bar(new Rect(r.x, r.y, r.width - 90, r.height), "fins" + k, "Fin size", g.fins, 0, 1.5f, 100, "0", "%"); g.grid = Tick(new Rect(r.xMax - 82, r.y + 2, 82, 28), "Grid fins", g.grid); g.wait = Light(Row(33), k, g.wait);
            }
            y += 4; GUI.Label(Row(24), "After that the missile's own engine runs: " + Engines.Names[(int)d.engine].ToLowerInvariant() + ". Change it in Motor.", Look.Small);
        }

        static readonly float[] Yields = { .3f, 1.5f, 5, 20, 50, 100, 150, 300, 500, 800, 1500, 3000, 5000 };
        float Yield(string label, float now, float most) { var can = Yields.Where(q => q <= most * 1.0001f).ToList(); if (can.Count == 0 || can.Last() < most * .97f) can.Add(most); if (can.Count > 6) { var all = can; can = Enumerable.Range(0, 6).Select(i => all[Mathf.RoundToInt(i * (all.Count - 1) / 5f)]).ToList(); if (now > 0 && Yields.Contains(now) && !can.Contains(now)) { int k = can.FindIndex(q => q > now); if (k > 0) can[k == can.Count - 1 ? k - 1 : k] = now; } } int at = can.FindIndex(q => Mathf.Abs(q - now) < q * .01f); var r = Row(36); GUI.Label(new Rect(r.x, r.y, 118, 32), label, Look.Label); int n = Look.Pick(new Rect(r.x + 122, r.y + 3, r.width - 122, 30), can.Select(MissileSpec.Size).ToArray(), at); if (n != at) { Changing(); dirtyAll = true; return can[n]; } return now; }
        void WarTab()
        {
            Title("Warhead"); int kind = d.Carries ? 2 : d.yield > 0 ? 1 : 0; var r = Row(36); int n = Look.Pick(new Rect(r.x, r.y + 3, r.width, 30), new[] { "Normal", "Nuclear", "Several warheads" }, kind);
            if (n != kind) { Changing(); d.yield = n == 1 ? Mathf.Min(20, MissilePhysics.MostYield(d)) : 0; d.loadCount = n == 2 ? 3 : 0; if (n == 2 && d.rules.Count == 0 && d.releaseAt <= 0) d.releaseAt = 8000; dirtyAll = true; } d.warhead = V("Length", d.warhead, .1f, 3);
            if (n == 0) { Title("Type"); d.warheadKind = Pick(new[] { "Blast", "Ring (for aircraft)", "Armour piercing" }, d.warheadKind); r = Row(34); GUI.Label(r, "Blast, as TNT", Look.Label); GUI.Label(r, Target.Spec.phys.tnt.ToString("0") + " kg", Look.Right); y += 6; r = Row(30); d.fragCase = Tick(new Rect(r.x, r.y, 210, 30), "Show fragment casing", d.fragCase); return; }
            if (n == 1)
            {
                float most = MissilePhysics.MostYield(d); Title("Yield"); d.yield = Yield("Ready made", d.yield, most); d.yield = V("Exactly", d.yield, .05f, most, 1, most < 20 ? "0.00" : "0", "kt"); r = Row(34); GUI.Label(r, "Blast reaches", Look.Label); GUI.Label(r, Dist(MissileSpec.NukeReach(d.yield)), Look.Right); r = Row(34); GUI.Label(r, "Most that fits", Look.Label); GUI.Label(r, MissileSpec.Size(most), Look.Right);
                r = Row(32); d.emp = Tick(new Rect(r.x, r.y, 260, 30), "Also knocks out electronics", d.emp); y += 8; GUI.Label(new Rect(16, y, w0, 60), "A longer or thicker warhead holds a bigger yield. To burst it above the ground, set Burst height in Flight. Fire from far away: the blast can reach you.", Look.Note); return;
            }
            Title("What it carries"); r = Row(36); int c = Look.Pick(new Rect(r.x, r.y + 3, r.width, 30), new[] { "1", "2", "3", "4", "5", "6", "7", "8" }, d.loadCount - 1) + 1; if (c != d.loadCount) { Changing(); d.loadCount = c; dirtyAll = true; }
            r = Row(36); int w = Look.Pick(new Rect(r.x, r.y + 3, r.width, 30), new[] { "Gliders that turn", "Simple cones", "One of my designs" }, d.loadKind);
            if (w != d.loadKind) { if (w < 2) { Changing(); d.loadKind = w; dirtyAll = true; } else { var own = MissileStore.Mine().Where(q => !q.Carries).ToList(); if (own.Count == 0) Say("Save a design first, then you can load it here"); else Ask("Which design should it carry?", own.Select(q => q.name).ToArray(), -1, i => { d.loadKind = 2; d.loadText = DesignText.Pack(own[i]); }); } }
            var one = Payload.One(d); if (one == null) return;
            if (d.loadKind != 2) { float most = MissilePhysics.MostYield(one); r = Row(34); int nk = d.loadYield > 0 ? 1 : 0, k2 = Look.Pick(new Rect(r.x, r.y + 3, r.width, 28), new[] { "Normal explosive", "Nuclear" }, nk); if (k2 != nk) { Changing(); d.loadYield = k2 == 1 ? most : 0; dirtyAll = true; } if (d.loadYield > 0) d.loadYield = Yield("Yield, each", d.loadYield, most); }
            r = Row(30); GUI.Label(r, one.name, Look.Label); GUI.Label(r, one.Length.ToString("0.00") + " m long, " + MissilePhysics.Of(one).mass.ToString("0") + " kg each", Look.Right); d.releaseAt = V("Lets go at", d.releaseAt, 0, 40000, .001f, "0.0", "km"); GUI.Label(new Rect(16, y + 4, w0, 60), "That is the distance to the target. A rule can let go earlier. BDArmory shares out the targets, and each warhead steers itself.", Look.Note);
        }

        void SeekTab()
        {
            Title("What it follows"); if (d.guide == Guide.Torpedo) GUI.Label(Row(30), "Torpedoes use sonar.", Look.Label); else d.seekerKind = Pick(Eyes, d.seekerKind); d.seeker = V("Length", d.seeker, .1f, 2); if (d.guide == Guide.Torpedo) return;
            Title("Second seeker, for the last part"); int now = d.seeker2 < 0 ? 0 : d.seeker2 + 1; var r = Row(36); int n = Look.Pick(new Rect(r.x, r.y + 3, r.width, 30), new[] { "None", "Heat", "Radar", "Laser", "GPS", "Anti-radar" }, now); if (n != now) { Changing(); d.seeker2 = n - 1; dirtyAll = true; }
            if (d.seeker2 >= 0) { d.seeker2At = V("Switches at", d.seeker2At, 500, 40000, .001f, "0.0", "km"); GUI.Label(new Rect(16, y + 4, w0, 60), d.seeker2 == (int)d.seekerKind ? "That is the same as the first one, so nothing changes." : "It flies on the first seeker, then looks for the target with the second one from this distance. A rule can switch sooner.", Look.Note); }
            else GUI.Label(new Rect(16, y + 4, w0, 60), "For example GPS for the long way there, then heat to hit something that moved.", Look.Note);
        }

        void FlightTab()
        {
            Title("How it flies (BDArmory's own modes)"); Choice(Row(35), "Way to fly", "How should it fly?", Styles, (int)d.guide, i => d.guide = (Guide)i);
            var end = new[] { "No change" }.Concat(Styles).ToArray(); Choice(Row(35), "Near the target", "What should it do near the target?", end, d.endGuide + 1, i => d.endGuide = i - 1); if (d.endGuide >= 0) d.endAt = V("From", d.endAt, 200, 40000, .001f, "0.0", "km");
            Title("Use it against"); int foe = d.engage >= 0 ? d.engage : d.Air ? 1 : d.guide == Guide.Torpedo ? 8 : 4, was = foe; var r = Row(36); string[] nm = { "Aircraft", "Missiles", "Ground", "Under water" }; for (int i = 0; i < 4; i++) if (Look.Button(new Rect(r.x + i * 133.5f, r.y + 3, 127.5f, 30), nm[i], (foe & 1 << i) > 0)) foe ^= 1 << i; if (foe != was && foe != 0) { Changing(); d.engage = foe; dirtyAll = true; }
            Title("Settings"); foreach (var t in Tune.All)
            {
                if (!t.when(d)) continue; float v; bool set = d.tune.TryGetValue(t.key, out v); r = Row(33); if (Look.Button(new Rect(r.x, r.y + 2, 52, 28), set ? "Set" : "Auto", set)) { Changing(); if (set) d.tune.Remove(t.key); else d.tune[t.key] = Auto(t); dirtyAll = true; continue; } var q = new Rect(r.x + 60, r.y, r.width - 60, r.height);
                if (set) d.tune[t.key] = Bar(q, t.key, t.name, v, t.lo, t.hi, 1, t.fmt, t.unit); else { GUI.Label(q, t.name, Look.Label); GUI.Label(q, t.key == "burst" ? "off" : t.key == "turn" ? "as shaped" : t.key == "fuse" ? "BDArmory's choice" : Auto(t).ToString(t.fmt, CultureInfo.InvariantCulture) + " " + t.unit, Look.Right); }
            }
        }
        float Auto(Tune t) { string s; float v; if (t.key == "turn") return Mathf.Clamp(Target.Spec.phys.turnG, t.lo, t.hi); if (t.key == "burst") return 300; if (t.key == "fuse") return 10; return Target.Spec.launcher.TryGetValue(t.field, out s) && float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? Mathf.Clamp(v, t.lo, t.hi) : t.key == "arc" ? 45 : t.key == "climb" ? 16000 : t.lo; }

        int rule;
        void RuleTab()
        {
            y += 6; var r = Row(34); int n = d.rules.Count; GUI.Label(r, "If this happens, do that", Look.Bold); if (Look.Button(new Rect(r.xMax - 182, r.y, 90, 30), "Add rule", false, n == 0, n < 8)) { Changing(); d.rules.Add(new Rule()); rule = n++; dirtyAll = true; } if (Look.Button(new Rect(r.xMax - 86, r.y, 86, 30), "Remove", false, false, n > 0)) { Changing(); d.rules.RemoveAt(Mathf.Clamp(rule, 0, n - 1)); rule = Mathf.Max(0, rule - 1); dirtyAll = true; return; }
            if (n == 0) { GUI.Label(new Rect(16, y + 6, w0, 90), "No rules yet. A rule waits for something in flight, then does one thing once. For example: when the target is closer than 12 km, light the next motor. Or: past the highest point, let go of the warheads.", Look.Note); return; }
            rule = Mathf.Clamp(rule, 0, n - 1); for (int i = 0; i < n; i++) { var q = Row(27); if (GUI.Button(new Rect(q.x, q.y, q.width, 25), "", i == rule ? Look.BoxOn : Look.Box)) { rule = i; GUI.FocusControl(null); } GUI.Label(new Rect(q.x + 8, q.y, q.width - 12, 25), (d.rules[i].after ? "then  " : "") + d.rules[i].Say(), Look.Small); }
            var u = d.rules[rule]; y += 6; var names = Rule.Whens.Select(q => char.ToUpper(q.name[0]) + q.name.Substring(1)).ToArray(); Choice(Row(33), "When", "When should it happen?", names.Skip(1).ToArray(), (int)u.a - 1, i => { u.a = (When)(i + 1); u.x = Rule.Whens[i + 1].start; }, 60); u.x = Value(Rule.Whens[(int)u.a], "x", u.x);
            Choice(Row(33), "And", "And what else must be true?", names, (int)u.b, i => { u.b = (When)i; u.y = Rule.Whens[i].start; }, 60); u.y = Value(Rule.Whens[(int)u.b], "y", u.y);
            Choice(Row(33), "Do", "What should it do?", Rule.Dos.Select(q => char.ToUpper(q.name[0]) + q.name.Substring(1)).ToArray(), (int)u.act, i => { u.act = (Do)i; u.value = u.act == Do.FlyAs ? (int)d.guide : Rule.Dos[i].start; }, 60); if (u.act == Do.FlyAs) Choice(Row(33), "", "Which of BDArmory's modes?", Styles, (int)u.value, i => u.value = i, 60); else u.value = Value(Rule.Dos[(int)u.act], "v", u.value);
            if (rule > 0) { r = Row(32); u.after = Tick(new Rect(r.x, r.y, 260, 28), "Only after the rule above it", u.after); }
            string odd = u.act == Do.StopMotor || u.act == Do.Throttle ? "Solid motors cannot be stopped or throttled." : u.act == Do.SecondSeeker && d.seeker2 < 0 ? "Pick a second seeker first, in Seeker." : (u.act == Do.CruiseHeight || u.act == Do.CruiseSpeed) && !d.Uses(Guide.Cruise) ? "This only matters while it flies as Cruise." : u.act == Do.Release && !d.Carries ? "It carries no warheads yet. See Warhead." : u.act == Do.LightMotor ? "For an engine set to light by a rule, or one that was shut off." : null; if (odd != null) GUI.Label(Row(24), odd, Look.Small);
        }
        float Value(Rule.Info i, string key, float v) { return i.Has ? Bar(Row(31), "rule" + rule + key, "", v, i.lo, i.hi, i.scale, i.fmt, i.unit) : v; }
        /// <summary>The engines in the order they fire.</summary>
        string Motors() { if (d.tail == TailStyle.Bomb) return "none"; var o = new List<string>(); for (int i = d.stages.Count - 1; i >= 0; i--) o.Add(Engines.Names[(int)d.stages[i].engine]); o.Add(Engines.Names[(int)d.engine]); return string.Join(", ", o.ToArray()); }
    }
}
