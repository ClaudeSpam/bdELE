// Missile Foundry: what happens after launch. Runs the motors, watches the if/then rules and lets go of carried warheads.
// Nothing here steers: BDArmory's own flight modes and seekers do all of that. A rule may only pick another one of them.
using System;
using System.Collections.Generic;
using System.Reflection;
using BDArmory.Weapons.Missiles;
using UnityEngine;
namespace MissileFoundry
{
    public class Flight
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static FieldInfo Get(string n) { var f = typeof(MissileLauncher).GetField(n, F); if (f == null) Debug.LogError("[MissileFoundry] this BDArmory has no " + n + ", so mixed engines will not work"); return f; }
        static readonly FieldInfo Thrust = Get("currentThrust"), Rate = Get("burnRate"), Burnt = Get("burnedFuelMass"), Sound = Get("audioSource");
        readonly ModuleFoundryMissile m; readonly MissileLauncher ml; readonly MissileDesign d; readonly MissilePhysics p; readonly bool[] done; float start, sectionStart, dead, cut, throttle = 1; Burn now; bool off, asked, lit, top, climbed, ran, early, ownOut, letGo; double lat, lon, alt; MultiMissileLauncher pods; float ready;
        public bool Burning { get; private set; } public Burn Now { get { return now; } } public bool Lit { get { return lit; } } public int Fired; public bool Released;
        public Flight(ModuleFoundryMissile M, MissileLauncher L) { m = M; ml = L; d = M.D; p = M.Spec.phys; done = new bool[d.rules.Count]; start = Time.time; lat = m.vessel.latitude; lon = m.vessel.longitude; alt = m.vessel.altitude; if (d.Carries) Warheads(); }

        float Spent { get { return (float)Burnt.GetValue(ml); } set { Burnt.SetValue(ml, value); } }
        /// <summary>Fuel, in tonnes, that is gone once booster k and everything below it is empty.</summary>
        float Upto(int k) { float f = 0; for (int i = p.burns.Length - 1; i >= k; i--) f += p.burns[i].fuel; return f / 1000; }
        Burn Section() { if (ml.MissileState == MissileBase.MissileStates.Boost) return p.burns.Length > 0 ? p.burns[Mathf.Clamp(m.StagesLeft - 1, 0, p.burns.Length - 1)] : p.first; return ml.MissileState == MissileBase.MissileStates.Cruise ? p.main : null; }
        public void Step()
        {
            Rules(); if (Released) return; if (!d.Managed || Thrust == null || Rate == null || Burnt == null) { ownOut = ml.MissileState == MissileBase.MissileStates.PostThrust; return; }
            var v = m.vessel; var s = Section(); if (s != now) { now = s; sectionStart = Time.time; lit = false; asked = early; early = false; dead = 0; cut = 0; ran = false; } Burning = false; if (s == null) { ownOut = ml.MissileState == MissileBase.MissileStates.PostThrust; return; }
            bool boost = ml.MissileState == MissileBase.MissileStates.Boost; if (!lit && (asked || s.wait >= 0 && Time.time - sectionStart >= s.wait)) lit = true; bool solid = s.engine == EngineKind.Solid;
            float f = !lit || s.time <= 0 ? 0 : solid ? 1 : off ? 0 : throttle * Engines.Factor(s.engine, (float)v.srfSpeed, (float)v.mach, (float)(v.atmDensity / 1.225)); Burning = f > .005f; if (Burning) ran = true; float push = s.thrust * f;
            Thrust.SetValue(ml, push); Rate.SetValue(ml, s.time <= 0 ? 0 : s.fuel / 1000 / s.time * Time.fixedDeltaTime * f); if (boost) ml.thrust = push; else ml.cruiseThrust = push; var a = Sound == null ? null : Sound.GetValue(ml) as AudioSource; if (a) a.mute = !Burning;
            // an air-breathing motor that cannot run any more is given up
            if (lit && !off && Engines.Air(s.engine) && !Burning) dead += Time.fixedDeltaTime; else dead = 0; if (dead > (ran ? 4 : 25)) { Say("the " + Engines.Names[(int)s.engine].ToLowerInvariant() + " has no air or speed to run on"); Dump(); }
            // BDArmory's high arc shuts the motor down once it is going fast enough: a dropping stage has then done its work
            if (lit && boost && p.burns.Length > 0 && ml.Throttle < .03f) cut += Time.fixedDeltaTime; else cut = 0; if (cut > 3) { cut = 0; Say("BDArmory shut this stage down, so it drops"); Dump(); }
            // BDArmory ends a burn when both the time and the fuel are used up; here only the fuel counts
            float all = boost ? ml.boosterFuelMass : ml.boosterFuelMass + ml.cruiseFuelMass; bool empty = Spent >= all - 1e-6f; if (boost) ml.boostTime = empty ? 0 : 1e6f; else ml.cruiseTime = empty ? 0 : 1e6f;
        }
        /// <summary>Throws away what is left in the burning section, so that it ends now.</summary>
        void Dump() { if (ml.MissileState == MissileBase.MissileStates.Boost) Spent = Mathf.Max(Spent, p.burns.Length > 0 ? Upto(Mathf.Clamp(m.StagesLeft - 1, 0, p.burns.Length - 1)) : ml.boosterFuelMass); else if (ml.MissileState == MissileBase.MissileStates.Cruise) Spent = ml.boosterFuelMass + ml.cruiseFuelMass; }

        // ---------------- rules
        public Vector3 From { get { return m.vessel.mainBody.GetWorldSurfacePosition(lat, lon, alt); } }
        bool True(When w, float x)
        {
            var v = m.vessel;
            switch (w)
            {
                case When.Nothing: return true; case When.Time: return Time.time - start >= x; case When.Above: return v.altitude > x; case When.Below: return v.altitude < x; case When.Faster: return v.srfSpeed > x; case When.Slower: return v.srfSpeed < x;
                case When.NearTarget: return ml.TargetAcquired && (ml.TargetPosition - v.CoM).sqrMagnitude < x * x; case When.Flown: return (From - v.CoM).sqrMagnitude > x * x; case When.StagesGone: return d.stages.Count - m.StagesLeft >= x - .01f; case When.MotorOut: return ownOut; case When.PastTop: return top; default: return v.atmDensity < .02;
            }
        }
        void Rules()
        {
            if (m.vessel.verticalSpeed > 30) climbed = true; if (climbed && m.vessel.verticalSpeed < -1) top = true;
            for (int i = 0; i < done.Length && !Released; i++) { var r = d.rules[i]; if (done[i] || r.after && !done[i - 1] || !True(r.a, r.x) || !True(r.b, r.y)) continue; done[i] = true; Fired++; Say("rule " + (i + 1) + ": " + r.Say()); Act(r); }
            if (!Released && d.Carries && (letGo || d.releaseAt > 0 && Time.time - start > 3 && True(When.NearTarget, d.releaseAt))) Release();
        }
        void Say(string t) { Debug.Log("[MissileFoundry] " + d.name + ", " + (Time.time - start).ToString("0.0") + " s, " + m.vessel.altitude.ToString("0") + " m, " + m.vessel.srfSpeed.ToString("0") + " m/s: " + t); }
        void Act(Rule r)
        {
            switch (r.act)
            {
                case Do.LightMotor: if (ml.MissileState == MissileBase.MissileStates.Boost && p.burns.Length > 0 && (m.StagesLeft == 0 || Spent >= Upto(m.StagesLeft - 1) - 1e-6f)) early = true; else asked = true; /* the last stage is just falling away: meant for the motor after it */ off = false; break; case Do.StopMotor: off = true; break; case Do.Throttle: throttle = r.value; off = false; break; case Do.DropStage: if (m.StagesLeft > 0) Dump(); break;
                case Do.Release: Release(); break; case Do.SetOff: if (d.Carries) Release(); else { Released = true; ml.Detonate(); } break;
                case Do.FlyAs: ml.homingType = MissileSpec.Home((Guide)(int)r.value); ml.GuidanceMode = Mode((Guide)(int)r.value); break; // one of BDArmory's own modes, chosen the way it switches near the target itself
                case Do.SecondSeeker: ml.terminalGuidanceDistance = 1e6f; break; // BDArmory then looks through its second seeker at once
                case Do.CruiseHeight: ml.CruiseAltitude = r.value; break; case Do.CruiseSpeed: ml.maxCruiseSpeed = Mathf.Max(ml.maxCruiseSpeed, r.value); ml.CruiseSpeed = r.value; break;
            }
        }
        static MissileBase.GuidanceModes Mode(Guide g)
        {
            switch (g) { case Guide.Air: return MissileBase.GuidanceModes.AAMLead; case Guide.LongAir: return MissileBase.GuidanceModes.AAMLoft; case Guide.Ground: return MissileBase.GuidanceModes.AGM; case Guide.Cruise: return MissileBase.GuidanceModes.Cruise; case Guide.Ballistic: return MissileBase.GuidanceModes.AGMBallistic; case Guide.Torpedo: return MissileBase.GuidanceModes.SLW; case Guide.Precise: return MissileBase.GuidanceModes.PN; case Guide.Shaped: return MissileBase.GuidanceModes.Kappa; default: return MissileBase.GuidanceModes.Weave; }
        }

        // ---------------- several warheads: BDArmory's own cluster missile. It also shares out the targets.
        void Warheads()
        {
            var part = m.part; var root = part.FindModelTransform("missileTransform"); int n = d.loadCount; var one = Payload.One(d); if (root == null || one == null) return;
            var rail = new GameObject("mfRelease").transform; rail.SetParent(root, false); rail.localPosition = new Vector3(0, 0, d.BodyLength - d.seeker - d.warhead / 2 - d.Length / 2); float r = Payload.RingRadius(d, n);
            for (int i = 0; i < n; i++) { var t = new GameObject("missile" + (i + 1)).transform; t.SetParent(rail, false); float a = i * Mathf.PI * 2 / n; t.localPosition = new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0); t.localRotation = Quaternion.Euler(-Mathf.Cos(a) * 2, Mathf.Sin(a) * 2, 0); }
            var store = (ModuleMissileRearm)part.AddModule("ModuleMissileRearm"); store.AccountForAmmo = false; store.MissileName = Carrier; store.railAmmo = store.maxAmmo = n; store.linkedMagazines = new List<ModuleMissileMagazine>();
            pods = (MultiMissileLauncher)part.AddModule("MultiMissileLauncher"); pods.isClusterMissile = true; pods.subMunitionName = Carrier; pods.subMunitionPath = ""; pods.launchTransformName = "mfRelease"; pods.displayOrdinance = false; pods.ignoreLauncherColliders = true; pods.salvoSize = n; pods.rippleRPM = 1200; pods.clusterMissileTriggerDist = 50; ready = Time.time + .5f;
        }
        public const string Carrier = "MissileFoundryBlank";
        void Release()
        {
            if (Released) return; if (!d.Carries) return; if (pods == null || Time.time < ready || ml.multiLauncher != pods) { letGo = true; return; } // not set up yet: try again next step
            Released = true; pods.isLaunchedClusterMissile = true; Say("letting go of " + d.loadCount + " warheads"); ml.Detonate();
        }
    }
}
