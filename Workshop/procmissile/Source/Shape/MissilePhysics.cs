// Missile Foundry: works out weight, balance, drag, lift and motor numbers from the real shape. These only FILL IN BDArmory's own settings; BDArmory does all the flying.
using System;
namespace MissileFoundry
{
    public class MissilePhysics
    {
        public float mass, fuel, warheadMass, centreOfMass, centreOfLift, margin, frontArea, drag, liftSlope, thrustBoost, thrustCruise, boostTime, cruiseTime, topSpeed, range, turnG; public float tnt; /* set by MissileSpec */
        // with rocket stages: the whole stack, and each stage on its own (0 = right behind the missile)
        public float ownMargin, upperMass, stackLift, stackDrag, stackFront, stageFuelAll; public Burn[] burns = new Burn[0]; public Burn first, main; /* burns[k]: booster k. Without boosters the own motor burns as first, then main */ public float loadMass;
        /// <summary>The biggest nuclear yield, in kilotons, that this warhead section has room for. A game number, set by its weight.</summary>
        public static float MostYield(MissileDesign d) { float r = d.Front / 2; return Math.Max(.05f, Math.Min(5000, 3.14f * r * r * d.warhead * 1900 * 2.5f)); }
        public float[] stageFuel = new float[0], stageDry = new float[0], com = new float[0]; /* com[k]: balance with k stages still on */ // tonnes are NOT used here: kg, kN, m, s
        public static MissilePhysics Of(MissileDesign d)
        {
            var p = new MissilePhysics(); float R = d.diameter / 2, F = d.Stepped ? d.noseDiameter / 2 : R, L = d.BodyLength + d.nose, zm = d.motor, zs = zm + (d.Stepped ? d.step : 0), zw = zs + d.warhead, zg = zw + d.seeker; bool jet = d.tail == TailStyle.Jet, bomb = d.tail == TailStyle.Bomb;
            float moment = 0, wide = 0, plan = 0, planM = 0, wh = 0; int N = 80;
            for (int i = 0; i < N; i++)
            {   // slices from tail to nose
                float z = (i + .5f) / N * L, dz = L / N, r = z < zm ? R : z < zs ? R + (F - R) * (z - zm) / d.step : z < zg ? F : F * (float)Math.Pow(1 - (z - zg) / d.nose, .6); var s = MeshMaker.At(d.points, z / L);
                float area, half, top; MeshMaker.Measure(s, out area, out half, out top); float A = area * r * r; p.frontArea = Math.Max(p.frontArea, A); wide = Math.Max(wide, 2 * r * half); plan += 2 * r * half * dz; planM += 2 * r * half * dz * z;
                float rho = z < zm ? (bomb ? 1500 : Engines.Weight(d.engine)) : z < zs ? 500 : z < zw ? (d.Carries ? 350 : 1900) : z < zg ? 1150 : 420, m = A * dz * rho; p.mass += m; moment += m * z; if (z < zm && !bomb) p.fuel += m * Engines.Fuel(d.engine); if (z >= zs && z < zw) wh += m;
            }
            if (d.Carries) { p.loadMass = d.loadCount * Of(Payload.One(d)).mass; p.mass += p.loadMass; moment += p.loadMass * (zs + d.warhead / 2); wh = 2; }
            // lift: Barrowman's method for a slender body with fins; body lift grows with a wide, flat shape
            float cn = 2, cp = 2 * (L - .466f * d.nose), k = 2 * R; if (wide > k * 1.05f) { float b = 1.5f * (wide / k - 1); cn += b; cp += b * planM / plan; }
            float finArea = 0, steer = 0;
            foreach (var f in d.fins)
            {
                float z = f.at * d.BodyLength, mid = (float)Math.Sqrt(f.span * f.span + Math.Pow(f.sweep + f.tip / 2 - f.root / 2, 2)), c = 1 + R / (f.span + R), a = c * 4 * f.count / 2f * f.span * f.span * 4 / (k * k) / (2 * (1 + (float)Math.Sqrt(1 + Math.Pow(2 * mid / (f.root + f.tip), 2)))); if (f.style == FinStyle.Grid) a *= 1.4f;
                float mac = (f.root + 2 * f.tip) / (f.root + f.tip) * f.sweep / 3 + (f.root + f.tip - f.root * f.tip / (f.root + f.tip)) / 6; cn += a; cp += a * (z + f.root - mac);
                float ar = f.count * f.span * (f.style == FinStyle.Grid ? f.root : (f.root + f.tip) / 2), m = ar * f.root * .028f * 2700 * (f.style == FinStyle.Grid ? .5f : 1); finArea += ar; if (f.moves) steer += ar; p.mass += m; moment += m * (z + f.root / 2);
            }
            p.liftSlope = cn; p.warheadMass = wh * .45f; p.centreOfMass = moment / p.mass; p.centreOfLift = cp / cn; p.margin = (p.centreOfMass - p.centreOfLift) / k;
            float blunt = d.noseStyle == NoseStyle.GlassDome ? .16f : d.noseStyle == NoseStyle.Chisel ? .08f : 0, slim = L / k; p.drag = .10f + blunt + 1.3f / slim + .012f * slim + .008f * finArea / p.frontArea * 2 + (d.ducts == DuctStyle.None ? 0 : .06f) + (d.fins.Exists(f => f.style == FinStyle.Grid) ? .09f : 0);
            // how hard it can turn: steering fin area against weight, less when the lift sits far behind the weight
            p.turnG = Math.Max(1, Math.Min(jet || bomb ? 8 : 45, steer / p.mass * 25000 * 1.5f / (.6f + .47f * Math.Max(0, p.margin))));
            p.ownMargin = p.margin; p.upperMass = p.mass; p.stackLift = p.liftSlope; p.stackDrag = p.drag; p.stackFront = p.frontArea; p.com = new[] { p.centreOfMass }; if (bomb) return p;
            if (d.stages.Count > 0) { Stages(d, p, moment, cn, cp, k); if (d.Managed) Plan(d, p); return p; }
            if (d.Managed && d.engine != EngineKind.Solid) { Plan(d, p); return p; }
            if (jet) { p.topSpeed = 270; float D = .5f * 1.1f * 270 * 270 * p.drag * p.frontArea; p.thrustCruise = D * 1.6f * d.punch / 1000; p.thrustBoost = p.thrustCruise * 1.8f; p.boostTime = 4; p.cruiseTime = p.fuel * .95f / (p.thrustCruise * 1000 * 3.2e-5f); p.range = p.fuel / (D * 3.2e-5f) * 250; return p; }
            float isp = 2350, isp2 = d.ducts == DuctStyle.None ? 2350 : 7500, share = d.ducts == DuctStyle.None ? .6f : .35f; p.boostTime = 2 + 1.6f * d.diameter * 5; p.cruiseTime = d.ducts == DuctStyle.None ? 8 + 22 * d.diameter : 45; p.boostTime /= Math.Max(.3f, d.punch); p.cruiseTime /= Math.Max(.3f, d.punch); p.thrustBoost = p.fuel * share * isp / p.boostTime / 1000; p.thrustCruise = p.fuel * (1 - share) * isp2 / p.cruiseTime / 1000;
            if (d.Managed) { Plan(d, p); return p; }
            float v = 250, x = 0, M = p.mass; for (float t = 0; t < 240; t += .1f) { float T = t < p.boostTime ? p.thrustBoost : t < p.boostTime + p.cruiseTime ? p.thrustCruise : 0; M -= T * 1000 / (t < p.boostTime ? isp : isp2) * .1f; v += (T * 1000 - .5f * .55f * v * v * p.drag * p.frontArea) / M * .1f; x += v * .1f; p.topSpeed = Math.Max(p.topSpeed, v); if (T == 0 && v < 350) break; }
            p.range = x; return p;
        }
        /// <summary>The motors one by one, for missiles that mix engine types or wait between burns.</summary>
        static void Plan(MissileDesign d, MissilePhysics p)
        {
            const float G = 9.81f; int n = d.stages.Count; p.burns = new Burn[n]; float over = p.upperMass;
            for (int i = 0; i < n; i++) { var e = d.stages[i].engine; over += p.stageFuel[i] + p.stageDry[i]; p.burns[i] = new Burn(e, p.stageFuel[i], over * G * Engines.Pull(e) * d.punch / 1000, d.stages[i].wait); }
            float q = .5f * 1.1f * p.drag * p.frontArea, cd = p.drag * p.frontArea, own; switch (d.engine)
            {
                case EngineKind.Jet: own = Math.Max(q * 270 * 270 * 1.6f, p.upperMass * G * .25f); break; case EngineKind.Prop: own = Math.Max(q * 110 * 110 * 2.2f, p.upperMass * G * .3f); break; case EngineKind.None: own = 0; break;
                default: own = p.upperMass * G * (d.engine == EngineKind.Solid ? 10 : Engines.Pull(d.engine)); break;
            }
            own *= d.punch / 1000; if (n > 0 || d.engine == EngineKind.None) { p.first = new Burn(d.engine, 0, 0, 0); p.main = new Burn(d.engine, p.fuel, own, d.wait); }
            else if (d.engine == EngineKind.Solid) { float a = p.fuel * (d.ducts == DuctStyle.None ? .6f : .35f); p.first = new Burn(EngineKind.Solid, a, p.thrustBoost, d.wait); p.main = new Burn(EngineKind.Solid, p.fuel - a, p.thrustCruise, 0); }
            else { p.first = new Burn(d.engine, p.fuel * .1f, own, d.wait); p.main = new Burn(d.engine, p.fuel * .9f, own, 0); }
            p.thrustBoost = n > 0 ? p.burns[n - 1].thrust : p.first.thrust; p.thrustCruise = p.main.thrust; p.boostTime = p.first.time + Math.Max(0, p.first.wait); foreach (var b in p.burns) p.boostTime += b.time + Math.Max(0, b.wait); p.cruiseTime = p.main.time + Math.Max(0, p.main.wait);
            // a simple straight run for the estimates
            bool slow = d.engine == EngineKind.Jet || d.engine == EngineKind.Prop; float v = n > 0 || slow ? 60 : 220, x = 0, M = p.mass, air = d.guide == Guide.Cruise || d.guide == Guide.Weave ? .85f : d.Air ? .5f : .35f, t = 0; p.topSpeed = 0; int k = n; float left = n > 0 ? p.burns[n - 1].fuel : p.first.fuel, lit = 0; Burn now = n > 0 ? p.burns[n - 1] : p.first;
            for (; t < 3000; t += .2f)
            {
                lit += .2f; float f = lit < now.wait ? 0 : Engines.Factor(now.engine, v, v / 310, air), T = left > 0 ? now.thrust * 1000 * f : 0, use = Math.Min(left, T / Engines.Push(now.engine) * .2f); left -= use; M -= use; v = Math.Max(20, v + (T - .5f * 1.225f * air * v * v * (k > 0 ? p.stackDrag * p.stackFront : cd)) / M * .2f); x += v * .2f; p.topSpeed = Math.Max(p.topSpeed, v); bool dead = left <= .001f || Engines.Air(now.engine) && f < .01f && lit > now.wait + 25;
                if (!dead) continue; if (k > 0) { M -= left + p.stageDry[k - 1]; k--; now = k > 0 ? p.burns[k - 1] : p.main; left = now.fuel; lit = 0; } else if (now == p.first && now != p.main) { now = p.main; left = now.fuel; lit = 0; } else if (v < 220) break;
            }
            p.range = x;
        }
        /// <summary>Adds the rocket stages. They all burn in BDArmory's boost phase, one after another at the same push; the missile's own motor is its cruise phase.</summary>
        static void Stages(MissileDesign d, MissilePhysics p, float moment, float cn, float cp, float k)
        {
            int n = d.stages.Count; p.stageFuel = new float[n]; p.stageDry = new float[n]; p.com = new float[n + 1]; p.com[0] = p.centreOfMass; float area, half, top, own = p.fuel; bool jet = d.tail == TailStyle.Jet; MeshMaker.Measure(MeshMaker.At(d.points, 0), out area, out half, out top); float R = d.diameter / 2, len = d.Length;
            for (int i = 0; i < n; i++)
            {
                var g = d.stages[i]; float r = g.diameter / 2, A = area * r * r, m = A * g.length * Engines.Weight(g.engine), z = MeshMaker.StageTop(d, i) - g.length / 2, all = m; p.stageFuel[i] = m * (g.engine == EngineKind.Solid ? .82f : Engines.Fuel(g.engine));
                if (g.fins > .02f) { var f = MeshMaker.StageFins(g); float ch = f.style == FinStyle.Grid ? f.root : (f.root + f.tip) / 2, w = 4 * f.span * ch * f.root * .028f * 2700, mid = (float)Math.Sqrt(f.span * f.span + Math.Pow(f.sweep + f.tip / 2 - f.root / 2, 2)), a = (1 + r / (f.span + r)) * 8 * f.span * f.span * 4 / (k * k) / (2 * (1 + (float)Math.Sqrt(1 + Math.Pow(2 * mid / (f.root + f.tip), 2)))); float at = z - g.length / 2 + f.root * .6f; all += w; moment += w * at; cn += a; cp += a * at; p.stackDrag += .008f * 4 * f.span * ch / p.frontArea * 2; }
                p.stageDry[i] = all - p.stageFuel[i]; p.mass += all; moment += m * z; p.com[i + 1] = moment / p.mass; p.stageFuelAll += p.stageFuel[i]; p.stackFront = Math.Max(p.stackFront, A); len += g.length;
            }
            p.stackLift = cn; p.centreOfMass = p.com[n]; p.centreOfLift = cp / cn; p.margin = Math.Min(p.margin, (p.centreOfMass - p.centreOfLift) / k); p.stackDrag += .012f * (len - d.Length) / k;
            const float isp = 2350; float isp2 = jet ? 31250 : d.ducts == DuctStyle.None ? 2350 : 7500; p.thrustBoost = p.mass * 9.81f * 12 * d.punch / 1000; p.boostTime = p.stageFuelAll * isp / (p.thrustBoost * 1000); if (p.boostTime < 1.5f) { p.thrustBoost *= p.boostTime / 1.5f; p.boostTime = 1.5f; }
            if (jet) { float D = .5f * 1.1f * 270 * 270 * p.drag * p.frontArea; p.thrustCruise = D * 1.6f * d.punch / 1000; p.cruiseTime = own * .95f * isp2 / (p.thrustCruise * 1000); }
            else { p.thrustCruise = p.upperMass * 9.81f * (d.ducts == DuctStyle.None ? 10 : 4) * d.punch / 1000; p.cruiseTime = own * isp2 / (p.thrustCruise * 1000); }
            float v = 100, x = 0, M = p.mass, burnt = 0; int left = n; float gone = 0;
            for (float t = 0; t < 1500; t += .1f)
            {
                bool boost = t < p.boostTime, cruise = !boost && t < p.boostTime + p.cruiseTime; float T = boost ? p.thrustBoost : cruise ? p.thrustCruise : 0; float use = boost ? T * 1000 / isp * .1f : cruise ? T * 1000 / isp2 * .1f : 0; M -= use; if (boost) { burnt += use; if (left > 1 && burnt >= gone + p.stageFuel[left - 1]) { left--; gone += p.stageFuel[left]; M -= p.stageDry[left]; } } else if (left > 0) { M -= p.stageDry[0]; left = 0; if (jet) v = Math.Min(v, 330); }
                if (jet && cruise) { v += (270 - v) * .01f; } else v += (T * 1000 - .5f * (jet ? 1.1f : .45f) * v * v * (left > 0 ? p.stackDrag * p.stackFront : p.drag * p.frontArea)) / M * .1f; x += v * .1f; if (!jet || cruise) p.topSpeed = Math.Max(p.topSpeed, v); if (T == 0 && v < 350) break;
            }
            if (jet) p.topSpeed = 270; p.range = x;
        }
    }
}
