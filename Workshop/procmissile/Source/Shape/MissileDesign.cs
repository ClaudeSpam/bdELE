// Missile Foundry: everything the player chooses about one missile. Plain C#, no Unity or KSP types.
using System.Collections.Generic;
namespace MissileFoundry
{
    public enum NoseStyle { Ogive, Cone, GlassDome, Chisel, Probe }
    public enum FinStyle { Blade, Grid }
    public enum DuctStyle { None, Scoop, Twin, Quad }
    public enum TailStyle { Rocket, BoatTail, Jet, Bomb }
    // These only pick between guidance modes and seekers that BDArmory already has.
    public enum SeekerKind { Heat, Radar, Laser, GPS, AntiRadar }
    public enum Guide { Air, LongAir, Ground, Cruise, Ballistic, Torpedo, Precise, Shaped, Weave }
    public enum WarheadKind { Blast, Rod, Shaped }
    public class FinSet
    {
        public FinStyle style = FinStyle.Blade;
        public int count = 4;
        public float at;            // where the root's rear edge sits, 0 = tail, 1 = shoulder of the nose
        public float root, tip, span, sweep; // metres; sweep = how far the tip's front edge lies behind the root's
        public float roll = 45;     // degrees, first fin
        public float spread = 360;   // degrees the fins are shared over; 360 = evenly all round
        public bool moves;          // steering fin: gets a hinge block
        public bool tipColour = true;
    }
    /// <summary>One draggable point of the body. The skin runs smoothly through all of them, nose to tail.</summary>
    public class ShapePoint
    {
        public float t;                 // 0 = tail, 1 = nose tip
        public float wide = 1, tall = 1; // size compared with the round body
        public float lift;              // moves the section up or down, in body radii
        public float square = 2;        // 2 = round, 6 = nearly a box
        public float shift;             // moves the section sideways, in body radii
        public float taper;             // above 0: wider at the bottom, below 0: wider at the top
        public const int Ring = 32;     // points round one section, 0 on top, then clockwise seen from behind
        public float[] dx, dy;          // how far each ring point was pulled from the smooth outline, in section radii; null = not touched
        public float sharp;             // 1 = straight edges between ring points, 0 = smooth curve
        public ShapePoint() { }
        public ShapePoint Clone() { var c = (ShapePoint)MemberwiseClone(); if (dx != null) { c.dx = (float[])dx.Clone(); c.dy = (float[])dy.Clone(); } return c; }
        /// <summary>Back to a plain round section, in the same place.</summary>
        public void Round() { wide = tall = 1; square = 2; taper = lift = shift = sharp = 0; dx = dy = null; }
        public ShapePoint(float T, float w, float h, float l = 0, float sq = 2, float tp = 0, float sh = 0) { shift = sh; t = T; wide = w; tall = h; lift = l; square = sq; taper = tp; }
    }
    /// <summary>A rocket stage behind the missile. It burns first and then drops off.</summary>
    public class BoostStage { public float length = 1.6f, diameter = .3f, fins = .8f; public bool grid; public EngineKind engine; public float wait; /* seconds before it lights; below 0 = when a rule says so */ public BoostStage() { } public BoostStage(float l, float d, float f, bool g = false, EngineKind e = EngineKind.Solid, float w = 0) { length = l; diameter = d; fins = f; grid = g; engine = e; wait = w; } }
    public class MissileDesign
    {
        public string name = "Missile";
        public float diameter = .18f, noseDiameter = .18f;   // noseDiameter smaller than diameter gives a stepped missile
        public float motor = 1.6f, warhead = .5f, seeker = .5f, nose = .5f, step = .3f; // section lengths, metres
        public SeekerKind seekerKind = SeekerKind.Radar; public Guide guide = Guide.Air; public WarheadKind warheadKind = WarheadKind.Blast;
        public EngineKind engine; public float wait;         // the missile's own motor
        public float yield; public bool emp;                 // kilotons; 0 = ordinary explosive
        public int loadCount, loadKind; public float loadYield, releaseAt = 8000; public string loadText = ""; // several warheads
        public List<Rule> rules = new List<Rule>(); public Dictionary<string, float> tune = new Dictionary<string, float>();
        public int engage = -1, seeker2 = -1, endGuide = -1; public float seeker2At = 8000, endAt = 3000; // -1 = automatic or none; engage: 1 aircraft, 2 missiles, 4 ground, 8 under water
        public bool Carries { get { return loadCount > 0; } } public float Front { get { return Stepped ? noseDiameter : diameter; } }
        public static bool IsAir(Guide g) { return g == Guide.Air || g == Guide.LongAir || g == Guide.Precise || g == Guide.Shaped; } public bool Air { get { return IsAir(guide); } }
        public bool Uses(Guide g) { return guide == g || endGuide == (int)g || rules.Exists(r => r.act == Do.FlyAs && (int)r.value == (int)g); }
        /// <summary>True when our own engine control runs the motors. Plain solid rockets and jets are left to BDArmory's own simple burn.</summary>
        public bool Managed { get { return tail != TailStyle.Bomb && guide != Guide.Torpedo && (engine != EngineKind.Solid && engine != EngineKind.Jet || wait != 0 || stages.Exists(s => s.engine != EngineKind.Solid || s.wait != 0) || rules.Exists(r => r.Motor)); } }
        public float punch = 1;     // motor: above 1 burns harder and shorter
        public NoseStyle noseStyle; public TailStyle tail; public DuctStyle ducts;
        public List<FinSet> fins = new List<FinSet>();
        public List<ShapePoint> points = new List<ShapePoint>(); // empty = plain round body
        public List<BoostStage> stages = new List<BoostStage>(); // 0 = right behind the missile, the last one fires first
        public float BoostLength { get { float l = 0; foreach (var s in stages) l += s.length; return l; } }
        /// <summary>Where it hangs from the aircraft, measured from the missile's own tail: the middle of the whole stack, but always on the missile itself.</summary>
        public float MountZ { get { return System.Math.Max(System.Math.Min(Length * .5f, Length * .1f + diameter), (Length - BoostLength) / 2); } }
        public bool lugs = true, raceway = true, fragCase;
        public float stencilAt = .56f; // where the big lettering sits on the motor
        public float[][] colours;   // body, second, accent, nose, dark, metal, glass (0..1 RGB)
        public bool twoTone;        // motor section uses the second colour
        public bool Stepped { get { return noseDiameter < diameter * .97f; } }
        /// <summary>Radius of the round body, before the player's own shaping.</summary>
        public float RadiusAt(float z)
        {
            float R = diameter / 2, F = Stepped ? noseDiameter / 2 : R, zs = motor + (Stepped ? step : 0); if (z <= motor) return R; if (z < zs) return R + (F - R) * (z - motor) / step; if (z <= BodyLength) return F;
            return F * (float)System.Math.Pow(System.Math.Max(0, 1 - (z - BodyLength) / nose), .6);
        }
        public float Length { get { return BodyLength + nose; } }
        public float BodyLength { get { return motor + warhead + seeker + (Stepped ? step : 0); } }
    }
}
