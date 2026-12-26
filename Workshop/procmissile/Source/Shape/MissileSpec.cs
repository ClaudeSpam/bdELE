// Missile Foundry: turns a design into settings for BDArmory's own MissileLauncher and BDExplosivePart. No guidance code of our own: every value here is a setting BDArmory missiles already use.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
namespace MissileFoundry
{
    public class MissileSpec
    {
        public readonly Dictionary<string, string> launcher = new Dictionary<string, string>(), blast = new Dictionary<string, string>();
        public MissilePhysics phys; public string about, category; public float mass, cost, boreRadius, halfLength;
        static string N(double v) { return v.ToString("0.######", CultureInfo.InvariantCulture); }
        static string B(bool b) { return b ? "True" : "False"; }
        /// <summary>Height of the mounting point: just clear of the tallest place on the body, so nothing is pushed into the pylon and the missile drops away cleanly.</summary>
        public static float MountTop(MissileDesign d) { float top = 0; for (int i = 0; i <= 40; i++) { float k = i / 40f; var c = MeshMaker.At(d.points, k); float area, half, tall; MeshMaker.Measure(c, out area, out half, out tall); top = Math.Max(top, d.RadiusAt(k * d.Length) * tall + c.lift * d.diameter / 2); if (i == 0) foreach (var g in d.stages) top = Math.Max(top, g.diameter / 2 * tall + c.lift * d.diameter / 2); } return top + .01f; }
        public static MissileSpec Of(MissileDesign d)
        {
            var s = new MissileSpec(); var p = s.phys = MissilePhysics.Of(d); var L = s.launcher; bool bomb = d.tail == TailStyle.Bomb, jet = d.tail == TailStyle.Jet, slow = jet || d.engine == EngineKind.Prop, sub = d.guide == Guide.Torpedo, air = d.Air, run = d.Managed;
            s.mass = p.mass / 1000; s.halfLength = d.Length / 2; s.boreRadius = d.diameter / 2; s.category = sub ? "Torpedoes" : bomb ? "Bombs" : "Missiles"; s.cost = (float)Math.Round(300 + p.mass * 4 + (d.seekerKind == SeekerKind.Radar ? 900 : 400) + (d.seeker2 >= 0 ? 500 : 0) + (d.yield > 0 ? 8000 + d.yield * 40 : 0) + (d.Carries ? d.loadCount * (d.loadYield > 0 ? 8000 + d.loadYield * 40 : 400) : 0));
            L["shortName"] = d.name; L["missileType"] = sub ? "torpedo" : bomb ? "bomb" : "missile"; L["torpedo"] = B(sub); L["guidanceActive"] = "True"; L["aero"] = "True";
            // motor
            L["thrust"] = N(p.thrustBoost); L["cruiseThrust"] = N(p.thrustCruise); L["boostTime"] = N(p.boostTime); L["cruiseTime"] = N(bomb ? 80 : p.cruiseTime); if (run) { p.boostTime = Math.Max(p.boostTime, p.first.fuel + p.stageFuelAll > 0 ? .1f : 0); } L["dropTime"] = bomb ? "1" : sub ? "0" : d.lugs ? "0.4" : "0";
            bool staged = d.stages.Count > 0; float boostFuel = staged ? p.stageFuelAll : bomb || jet && p.thrustCruise <= 0 ? 0 : run ? p.first.fuel : Math.Min(p.fuel * .9f, p.fuel * (jet ? .05f : d.ducts == DuctStyle.None ? .6f : .35f)); L["useFuel"] = B(!bomb); if (run) { L["cruiseDelay"] = "0"; } L["boosterFuelMass"] = N(boostFuel / 1000); L["cruiseFuelMass"] = N((bomb ? 0 : staged ? p.fuel : p.fuel - boostFuel) / 1000);
            L["decoupleBoosters"] = B(staged); L["boosterMass"] = N(staged ? p.stageDry[0] / 1000 : 0); // the last stage falls away with BDArmory's own booster drop
            float fat = staged ? d.stages[d.stages.Count - 1].diameter : d.diameter; string plume = !staged && jet || fat < .16f ? "small" : fat < .36f ? "medium" : "large", X = "BDArmory/Models/exhaust/"; L["boostTransformName"] = L["boostExhaustTransformName"] = bomb ? "" : "boostTransform";
            bool still = d.engine == EngineKind.Prop || d.engine == EngineKind.None; L["exhaustPrefabPath"] = bomb || still ? "" : sub ? "BDArmory/FX/TorpWake" : X + (staged && !jet && d.diameter >= .16f ? "mediumExhaust" : "smallExhaust"); L["boostExhaustPrefabPath"] = bomb || still && !staged ? "" : sub ? "BDArmory/FX/jetdriveWake" : X + plume + "Exhaust"; L["audioClipPath"] = slow ? "BDArmory/Sounds/jet" : "BDArmory/Sounds/rocketLoop"; L["boostClipPath"] = "BDArmory/Sounds/rocketLoop";
            // air: BDArmory's lift and drag areas, worked back from the real shape
            float g = p.turnG, arm = s.mass * 9.81f; string lift = N(p.liftSlope * p.frontArea * LiftScale), drag = N(p.drag * p.frontArea / 12.9f); L["liftArea"] = staged ? N(p.stackLift * p.frontArea * LiftScale) + "," + lift : lift; L["dragArea"] = staged ? N(p.stackDrag * p.stackFront / 12.9f) + "," + drag : drag; L["steerMult"] = N(slow || bomb ? 5 : 6); L["maxTorque"] = N(Math.Max(2, arm * g)) + (staged ? "," + N(Math.Max(2, p.upperMass / 1000 * 9.81f * g)) : ""); L["maxAoA"] = N(Math.Max(12, Math.Min(45, 45 - 5 * Math.Max(0, p.margin - 1)))); L["gLimit"] = N(g);
            L["torqueRampUp"] = "40"; L["aeroSteerDamping"] = N(slow || bomb || d.engine == EngineKind.None ? 4 : 2); L["maxTurnRateDPS"] = N(Math.Max(8, Math.Min(45, g))); L["optimumAirspeed"] = N(bomb || p.topSpeed <= 0 ? 300 : slow ? p.topSpeed : p.topSpeed * .75f); L["clearanceRadius"] = N(d.diameter * .75f); L["clearanceLength"] = N((d.Length + d.BoostLength) / 2);
            L["decoupleSpeed"] = bomb ? "3" : d.lugs ? "5" : "15"; L["decoupleForward"] = B(!d.lugs && !bomb);
            // seeker and guidance: names of modes that BDArmory has
            L["homingType"] = Home(d.guide); L["terminalHoming"] = B(d.endGuide >= 0); if (d.endGuide >= 0) { L["terminalHomingType"] = Home((Guide)d.endGuide); L["terminalHomingRange"] = N(d.endAt); } else L["terminalHomingType"] = "pronav";
            bool two = !sub && d.seeker2 >= 0 && d.seeker2 != (int)d.seekerKind; L["terminalGuidanceType"] = two ? Eye((SeekerKind)d.seeker2) : ""; L["terminalGuidanceDistance"] = N(two ? d.seeker2At : 0); L["terminalGuidanceShouldActivate"] = B(two); if (two) L["dumbTerminalGuidance"] = "False"; // if the second seeker finds nothing it stays on the first
            L["targetingType"] = sub ? "radar" : Eye(d.seekerKind);
            float eye = Math.Max(6000, Math.Min(25000, 60000 * (d.Stepped ? d.noseDiameter : d.diameter))); L["DetonateAtMinimumDistance"] = B(air); L["activeRadarRange"] = N(sub ? 8000 : eye); L["radarLOAL"] = B(d.seekerKind == SeekerKind.Radar || sub); L["seekerTimeout"] = sub ? "10" : "5"; L["lockedSensorFOV"] = d.seekerKind == SeekerKind.Heat ? "5" : "7";
            L["maxOffBoresight"] = N(d.seekerKind == SeekerKind.GPS ? 180 : d.seekerKind == SeekerKind.Heat ? 90 : d.seekerKind == SeekerKind.Radar && air ? 120 : 65); L["heatThreshold"] = "50"; L["allAspect"] = "True"; L["antiradTargetTypes"] = "0,5"; L["agmDescentRatio"] = "1.3"; L["CruiseSpeed"] = N(slow || run ? Math.Max(60, Math.Round(p.topSpeed * (slow ? 1 : .8f) / 5) * 5) : 300); L["CruiseAltitude"] = d.guide == Guide.Cruise ? "100" : "500"; L["waterImpactTolerance"] = "110"; L["DetonationDistance"] = air ? "-1" : "0"; /* -1: BDArmory works out a proximity fuse from the blast; 0: goes off on impact */
            float far = bomb ? 15000 : sub ? 8000 : d.seekerKind == SeekerKind.Heat ? 18000 : d.seekerKind == SeekerKind.Laser ? 15000 : 200000; far = Math.Min(far, bomb || sub ? far : p.range); L["minStaticLaunchRange"] = air ? staged ? "2000" : "500" : sub ? "200" : "800"; L["maxStaticLaunchRange"] = N(Math.Round(Math.Max(2000, far) / 100) * 100);
            L["engageRangeMin"] = L["minStaticLaunchRange"]; L["engageRangeMax"] = L["maxStaticLaunchRange"]; int foe = d.engage >= 0 ? d.engage : air ? 1 : sub ? 8 : 4; L["engageAir"] = B((foe & 1) > 0); L["engageMissile"] = B((foe & 2) > 0); L["engageGround"] = B((foe & 4) > 0); L["engageSLW"] = B((foe & 8) > 0);
            foreach (var t in Tune.All) if (d.tune.ContainsKey(t.key) && t.when(d)) L[t.field] = N(d.tune[t.key]); L["altitudeFuzeMode"] = L.ContainsKey("altitudeDetonationAlt") && d.tune["burst"] > 0 ? "-1" : "0"; if (d.tune.ContainsKey("near")) L["engageRangeMin"] = L["minStaticLaunchRange"]; if (d.tune.ContainsKey("far")) L["engageRangeMax"] = L["maxStaticLaunchRange"];
            // warhead
            s.blast["tntMass"] = N(p.tnt = Tnt(d, p)); s.blast["warheadType"] = d.warheadKind == WarheadKind.Rod ? "ContinuousRod" : d.warheadKind == WarheadKind.Shaped ? "ShapedCharge" : "Standard"; if (d.warheadKind == WarheadKind.Shaped) s.blast["caliber"] = N(Math.Round((d.Stepped ? d.noseDiameter : d.diameter) * 1000));
            s.about = (d.yield > 0 ? Size(d.yield) + " nuclear, " : d.Carries ? d.loadCount + (d.loadYield > 0 && d.loadKind != 2 ? " nuclear" : "") + " warheads, " : "") + GuideName(d) + ", " + SeekerName(d) + (staged ? ", " + (d.stages.Count + 1) + " stages" : ""); return s;
        }
        /// <summary>BDArmory counts the flying rods or fragments of an aircraft warhead as extra TNT; 2.2 puts these level with its own missiles of the same size.</summary>
        public static float Tnt(MissileDesign d, MissilePhysics p) { if (d.yield > 0 || d.Carries) return 1; return Math.Max(1, p.warheadMass * (d.warheadKind == WarheadKind.Rod ? 2.2f : 1)); }
        const float LiftScale = .0036f; // puts the medium air missile level with BDArmory's own
        // names of flight modes and seekers that BDArmory has
        public static string Home(Guide g) { return new[] { "aam", "aamloft", "agm", "cruise", "agmballistic", "slw", "pronav", "kappa", "weave" }[(int)g]; }
        public static string Eye(SeekerKind k) { return new[] { "heat", "radar", "laser", "gps", "antirad" }[(int)k]; }
        public static string Style(Guide g) { return new[] { "Chase aircraft", "Climb, then chase", "Straight at ground", "Cruise, low", "High arc", "Torpedo", "Close chase", "Curved climb", "Weave, sea level" }[(int)g]; }
        public static string Size(float kt) { return kt >= 1000 ? (kt / 1000).ToString("0.0", CultureInfo.InvariantCulture) + " Mt" : kt.ToString(kt < 10 ? "0.0#" : "0", CultureInfo.InvariantCulture) + " kt"; }
        public static string GuideName(MissileDesign d) { return d.guide == Guide.Ballistic && d.tail == TailStyle.Bomb ? "Guided drop" : Style(d.guide); }
        /// <summary>How far BDArmory lets a nuclear blast reach, in metres.</summary>
        public static float NukeReach(float kt) { return Math.Max(100, Math.Min(4000, 330 * (float)Math.Pow(kt, 1 / 3.0))); }
        public static string SeekerName(MissileDesign d) { if (d.guide == Guide.Torpedo) return "sonar"; switch (d.seekerKind) { case SeekerKind.Heat: return "heat seeking"; case SeekerKind.Radar: return "radar"; case SeekerKind.Laser: return "laser"; case SeekerKind.GPS: return "GPS"; default: return "homes on radars"; } }
        /// <summary>Text for choices that will not work well together, or null.</summary>
        public static string Problem(MissileDesign d, MissilePhysics p)
        {
            bool air = d.Air;
            if (!d.fins.Exists(f => f.moves)) return "No steering fins: it can hardly turn"; if (p.margin < 0) return d.stages.Count > 0 && p.ownMargin >= 0 ? "Tail heavy: give the stages bigger fins" : "Tail heavy: move fins back or weight forward";
            if (air && (d.seekerKind == SeekerKind.Laser || d.seekerKind == SeekerKind.GPS || d.seekerKind == SeekerKind.AntiRadar)) return "Air targets need a heat or radar seeker"; if (air && d.tail == TailStyle.Bomb) return "A bomb has no motor to chase aircraft";
            if (d.Managed) { var low = d.stages.Count > 0 ? d.stages[d.stages.Count - 1].engine : d.engine; if (low == EngineKind.Ramjet) return "A ramjet needs speed first: put a booster under it"; if (d.stages.Exists(q => q.engine == EngineKind.Ramjet) && d.stages[0].engine == EngineKind.Ramjet && d.stages.Count < 2) return "A ramjet needs speed first: put a booster under it"; if (Engines.Air(d.engine) && d.guide == Guide.Ballistic) return "This motor needs air: a high arc leaves it"; if ((d.wait < 0 || d.stages.Exists(q => q.wait < 0)) && !d.rules.Exists(q => q.act == Do.LightMotor)) return "A motor waits for a rule, but no rule lights it"; }
            if (d.Carries) { var one = Payload.One(d); if (one.Length > Payload.Room(d) * 1.35f || one.diameter > d.Front * Payload.Share(d.loadCount) * 1.08f) return "The warheads do not fit: make the front bigger"; if (d.releaseAt <= 0 && !d.rules.Exists(q => q.act == Do.Release)) return "Nothing lets go of the warheads: set a distance or a rule"; }
            if ((d.guide == Guide.Cruise || d.guide == Guide.Ballistic) && d.seekerKind != SeekerKind.GPS) return "This flight path works best with GPS"; if (d.guide == Guide.Cruise && (d.tail == TailStyle.Bomb || d.engine == EngineKind.None && d.stages.Count == 0)) return "Cruise flight needs a motor"; return null;
        }
        /// <summary>The rear end of the whole stack, where the bottom attachment point sits. Same axes as the part: middle of the missile at 0.</summary>
        public static V3 Tail(MissileDesign d) { var c = MeshMaker.At(d.points, 0); return new V3(c.shift * d.diameter / 2, c.lift * d.diameter / 2, -d.Length / 2 - d.BoostLength); }
        public static int NodeSize(MissileDesign d) { float w = d.stages.Count > 0 ? d.stages[d.stages.Count - 1].diameter : d.diameter; return w < .9f ? 0 : w < 1.9f ? 1 : 2; }
        /// <summary>A complete KSP part file for this design.</summary>
        public static string PartFile(MissileDesign d, string partName, string title, string category, bool locked, string description)
        {
            var s = Of(d); var b = new StringBuilder(); string z = N(MountTop(d)); Action<string, string> A = (k, v) => b.Append("\t").Append(k).Append(" = ").Append(v).Append("\n");
            b.Append("PART\n{\n"); A("name", partName); A("module", "Part"); A("author", "Missile Foundry"); b.Append("\tMODEL\n\t{\n\t\tmodel = MissileFoundry/Parts/Blank\n\t}\n"); A("rescaleFactor", "1"); string mz = N(d.MountZ - d.Length / 2); A("node_attach", "0, " + z + ", " + mz + ", 0, 1, 0, 0"); A("node_stack_top", "0, " + z + ", " + mz + ", 0, 1, 0, 0"); V3 end = Tail(d); A("node_stack_bottom", N(end.x) + ", " + N(end.y) + ", " + N(end.z) + ", 0, 0, -1, " + NodeSize(d));
            A("TechRequired", "precisionEngineering"); A("entryCost", locked ? "0" : "5000"); A("cost", N(s.cost)); A("category", "none"); A("bdacategory", category); A("subcategory", "0"); A("bulkheadProfiles", "srf"); A("title", title); A("manufacturer", "Missile Foundry"); A("description", description); A("tags", "bdarmory weapon missile bomb foundry custom shape " + title.ToLowerInvariant());
            A("attachRules", "1,1,1,1,1"); /* may be the first part, and other parts may sit on it */ A("mass", N(s.mass)); A("dragModelType", "default"); A("maximum_drag", "0.01"); A("minimum_drag", "0.01"); A("angularDrag", "2"); A("crashTolerance", "5"); A("maxTemp", "3600"); if (d.guide == Guide.Torpedo) A("buoyancy", "1.5");
            b.Append("\tMODULE\n\t{\n\t\tname = ModuleFoundryMissile\n\t\tlocked = " + B(locked) + "\n\t\tdesign = " + DesignText.Write(d) + "\n\t}\n");
            b.Append("\tMODULE\n\t{\n\t\tname = MissileLauncher\n"); foreach (var q in s.launcher) if (q.Value.Length > 0 && (locked || q.Key != "maxOffBoresight")) b.Append("\t\t" + q.Key + " = " + q.Value + "\n"); b.Append("\t}\n");
            b.Append("\tMODULE\n\t{\n\t\tname = BDExplosivePart\n"); foreach (var q in s.blast) b.Append("\t\t" + q.Key + " = " + q.Value + "\n"); b.Append("\t}\n}\n"); return b.ToString();
        }
    }
}
