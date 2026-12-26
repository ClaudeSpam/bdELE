// Missile Foundry: engine types, if/then flight rules and extra settings. Plain C#, no Unity or KSP types.
// A rule only switches things on and off: motors, stages, warheads, or which of BDArmory's own flight modes and seekers is in use. It never steers.
using System;
using System.Collections.Generic;
namespace MissileFoundry
{
    public enum EngineKind { Solid, Liquid, Ramjet, Jet, Prop, None }
    public static class Engines
    {
        public static readonly string[] Names = { "Solid", "Liquid", "Ramjet", "Jet", "Propeller", "None" };
        public static readonly string[] Notes = { "Solid rocket: the hardest push. Once lit it burns until it is empty.", "Liquid rocket: gentler, longer, and rules can shut it off, restart it or throttle it.", "Ramjet: very long burn, but it only works in air and above about Mach 1.2. Put a booster under it.", "Jet engine: far and slow. Needs air.", "Propeller: slowest and cheapest on fuel. Needs air and wings.", "No motor: it glides on the speed it has." };
        // how heavy the filled section is (kg per cubic metre), how much of that is fuel, how much push a kilogram of fuel gives, and the usual push as a multiple of the weight
        public static float Weight(EngineKind k) { return new[] { 1500f, 1080, 1000, 620, 560, 700 }[(int)k]; }
        public static float Fuel(EngineKind k) { return new[] { .8f, .85f, .65f, .6f, .5f, 0 }[(int)k]; }
        public static float Push(EngineKind k) { return new[] { 2350f, 3000, 11000, 31250, 60000, 1 }[(int)k]; }
        public static float Pull(EngineKind k) { return new[] { 12f, 6, 4, 1.5f, .8f, 0 }[(int)k]; }
        public static bool Air(EngineKind k) { return k == EngineKind.Ramjet || k == EngineKind.Jet || k == EngineKind.Prop; }
        static float Ramp(float a, float b, float x) { x = Math.Max(0, Math.Min(1, (x - a) / (b - a))); return x * x * (3 - 2 * x); }
        /// <summary>Share of the full push at this speed (m/s), Mach number and air density (1 = sea level).</summary>
        public static float Factor(EngineKind k, float speed, float mach, float air)
        {
            switch (k)
            {
                case EngineKind.None: return 0;
                case EngineKind.Ramjet: return air < .002f ? 0 : Ramp(1f, 1.9f, mach) * (1 - .8f * Ramp(4, 6.5f, mach)) * Math.Min(1, (float)Math.Pow(air * 2.2f, .7));
                case EngineKind.Jet: return air < .01f ? 0 : (1 - Ramp(.85f, 1.35f, mach)) * Math.Min(1, (float)Math.Pow(air, .7));
                case EngineKind.Prop: return air < .02f ? 0 : (1 - Ramp(80, 230, speed)) * Math.Min(1, air);
                default: return 1;
            }
        }
    }
    /// <summary>One motor burn, worked out from the shape. kg, kN, s.</summary>
    public class Burn { public EngineKind engine; public float fuel, thrust, time, wait; public Burn() { } public Burn(EngineKind e, float f, float t, float w) { engine = e; fuel = f; thrust = t; wait = w; time = t <= 0 ? 0 : f * Engines.Push(e) / (t * 1000); } }

    public enum When { Nothing, Time, Above, Below, Faster, Slower, NearTarget, Flown, StagesGone, MotorOut, PastTop, ThinAir }
    public enum Do { LightMotor, StopMotor, Throttle, DropStage, Release, SetOff, FlyAs, SecondSeeker, CruiseHeight, CruiseSpeed }
    public class Rule
    {
        public When a = When.Time, b = When.Nothing; public float x = 5, y; public Do act = Do.LightMotor; public float value; public bool after; // after: wait for the rule above
        public Rule() { } public Rule(When A, float X, Do D, float V = 0, When B = When.Nothing, float Y = 0, bool aft = false) { a = A; x = X; act = D; value = V; b = B; y = Y; after = aft; }
        public class Info { public string name, unit, fmt; public float lo, hi, scale, start; public Info(string n, string u = null, float l = 0, float h = 0, float st = 0, float s = 1, string f = "0") { name = n; unit = u; lo = l; hi = h; start = st; scale = s; fmt = f; } public bool Has { get { return unit != null; } } public string Text(float v) { return name + (Has ? " " + (v * scale).ToString(fmt, System.Globalization.CultureInfo.InvariantCulture) + (unit.Length > 0 ? " " + unit : "") : ""); } }
        public static readonly Info[] Whens = { new Info("nothing else"), new Info("time since launch is over", "s", 0, 300, 5, 1, "0.0"), new Info("height is above", "km", 0, 80000, 10000, .001f, "0.0"), new Info("height is below", "km", 0, 80000, 5000, .001f, "0.0"), new Info("speed is over", "m/s", 0, 3000, 600), new Info("speed is under", "m/s", 0, 3000, 300), new Info("target is within", "km", 0, 60000, 5000, .001f, "0.0"), new Info("it has flown over", "km", 0, 200000, 10000, .001f, "0.0"), new Info("boosters gone, at least", "", 1, 2, 1), new Info("its own motor has burnt out"), new Info("past the highest point"), new Info("the air is too thin to steer") };
        public static readonly Info[] Dos = { new Info("light the next motor"), new Info("shut the motor off"), new Info("set the throttle to", "%", 0, 1, .5f, 100), new Info("drop the burning stage"), new Info("let go of the warheads"), new Info("set off the warhead"), new Info("fly as"), new Info("switch to the second seeker"), new Info("set cruise height to", "m", 20, 20000, 100), new Info("set cruise speed to", "m/s", 50, 2000, 250) };
        public string Say() { return "When " + Whens[(int)a].Text(x) + (b == When.Nothing ? "" : ", and " + Whens[(int)b].Text(y)) + ": " + (act == Do.FlyAs ? "fly as " + MissileSpec.Style((Guide)(int)value).ToLowerInvariant() : Dos[(int)act].Text(value)); }
        public bool Motor { get { return act <= Do.DropStage; } }
        public Rule Clone() { return (Rule)MemberwiseClone(); }
    }
    /// <summary>A setting BDArmory already has, that the player may take over from the automatic value.</summary>
    public class Tune
    {
        public string key, name, field, unit, fmt; public float lo, hi; public Func<MissileDesign, bool> when; Tune(string k, string n, string f, string u, float l, float h, string m, Func<MissileDesign, bool> w) { key = k; name = n; field = f; unit = u; lo = l; hi = h; fmt = m; when = w; }
        static bool Land(MissileDesign d) { return !d.Air && d.guide != Guide.Torpedo; }
        public static readonly Tune[] All = {
            new Tune("height", "Cruise height", "CruiseAltitude", "m", 20, 10000, "0", d => d.Uses(Guide.Cruise)), new Tune("speed", "Cruise speed", "CruiseSpeed", "m/s", 60, 1500, "0", d => d.Uses(Guide.Cruise)),
            new Tune("arc", "Launch arc", "BallisticAngle", "deg", 15, 70, "0", d => d.Uses(Guide.Ballistic) && d.tail != TailStyle.Bomb), new Tune("climb", "Climbs up to", "LoftMaxAltitude", "m", 2000, 40000, "0", d => d.Uses(Guide.LongAir) || d.Uses(Guide.Shaped)),
            new Tune("fuse", "Goes off within", "DetonationDistance", "m", 0, 100, "0", d => !d.Carries), new Tune("burst", "Burst height", "altitudeDetonationAlt", "m", 0, 3000, "0", d => Land(d) && !d.Carries),
            new Tune("turn", "Hardest turn", "gLimit", "g", 2, 60, "0", d => true), new Tune("near", "Closest shot", "minStaticLaunchRange", "m", 100, 20000, "0", d => true), new Tune("far", "Farthest shot", "maxStaticLaunchRange", "m", 2000, 400000, "0", d => true) };
        public static Tune Of(string k) { foreach (var t in All) if (t.key == k) return t; return null; }
    }
    /// <summary>What a missile with several warheads carries. Each one is a whole missile design of its own.</summary>
    public static class Payload
    {
        public static readonly string[] Kinds = { "Gliders", "Cones", "My design" };
        /// <summary>How thick one may be so that n fit side by side, compared with the front of the missile.</summary>
        public static float Share(int n) { return n <= 1 ? .86f : .9f / (1 + 1 / (float)Math.Sin(Math.PI / n)); }
        public static float RingRadius(MissileDesign d, int n) { return n <= 1 ? 0 : d.Front / 2 * .92f * (1 - Share(n) / .9f); }
        public static float Room(MissileDesign d) { return d.warhead + d.nose * .5f; }
        /// <summary>The design of one carried warhead, or null if this missile has none.</summary>
        public static MissileDesign One(MissileDesign d)
        {
            if (!d.Carries) return null; if (d.loadKind == 2) { var m = DesignText.Read(DesignText.Unpack(d.loadText)); if (m != null) { m.loadCount = 0; return m; } }
            float D = Math.Max(.08f, d.Front * Share(d.loadCount)), L = Math.Max(D * 2.2f, Math.Min(D * 4.6f, Room(d))); bool glide = d.loadKind != 1;
            var o = new MissileDesign { name = d.name + (glide ? " glider" : " warhead"), diameter = D, noseDiameter = D, motor = L * .2f, warhead = L * .3f, seeker = L * .12f, nose = L * .38f, noseStyle = NoseStyle.Cone, tail = TailStyle.BoatTail, engine = EngineKind.None, seekerKind = SeekerKind.GPS, guide = Guide.Ballistic, lugs = false, raceway = false, colours = d.colours };
            if (glide)
            {   // flat belly and swept edges, like the Flash
                o.points.Add(new ShapePoint(0, 1.1f, .8f, 0, 2.6f)); o.points.Add(new ShapePoint(.2f, 1.3f, .74f, 0, 2.3f, .25f)); o.points.Add(new ShapePoint(1, .9f, .7f, -.25f, 2, .2f)); o.fins.Add(new FinSet { at = .02f, root = L * .34f, tip = L * .1f, span = D * .62f, sweep = L * .22f, count = 2, roll = 42, spread = 276, moves = true }); o.fins.Add(new FinSet { at = .02f, root = L * .4f, tip = L * .1f, span = D * .5f, sweep = L * .3f, count = 2, roll = 98, spread = 164 });
            }
            else o.fins.Add(new FinSet { at = .01f, root = L * .26f, tip = L * .14f, span = D * .5f, sweep = L * .1f, count = 4, moves = true });
            o.yield = Math.Min(d.loadYield, MissilePhysics.MostYield(o)); return o;
        }
    }
}
