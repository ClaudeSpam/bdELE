using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>What an AI faction has learned about one enemy base from attacking it. Fades with time (half every 2 days of game time).</summary>
    public class BaseIntel
    {
        public float sent, lost;
        public double ut;
        const double HalfLife = 2 * 6 * 3600;

        void Fade(double now)
        {
            if (ut > 0 && now > ut) { float k = (float)Math.Pow(0.5, (now - ut) / HalfLife); sent *= k; lost *= k; }
            ut = now;
        }
        public void Add(float s, float l) { Fade(Planetarium.GetUniversalTime()); sent += s; lost += l; }

        /// <summary>Observed loss rate, and how much to believe it (0..1).</summary>
        public float LossRate(out float trust)
        {
            Fade(Planetarium.GetUniversalTime());
            trust = sent / (sent + 4f);
            return sent > 0.01f ? Mathf.Clamp01(lost / sent) : 0f;
        }
    }

    /// <summary>
    /// How the AI commander picks its fights: what a base is worth, what it will cost, what happened the last time,
    /// and which way round to fly so as few defences as possible see it coming.
    /// </summary>
    public static class TheatreIntel
    {
        static CelestialBody Body => FlightGlobals.GetHomeBody();
        static Vector3d Pos(Base b) => Body.GetWorldSurfacePosition(b.lat, b.lon, 0);
        public static double Distance(Base a, Base b) => (Pos(a) - Pos(b)).magnitude;

        static int Fighters(Base b) { int n = 0; foreach (var i in b.inventory) if (i.role == "Fighter") n += i.available; return n; }

        /// <summary>Chance for each attacking aircraft to be shot down (also what resolves strikes nobody is near).</summary>
        public static float LossChance(Base target) => Mathf.Clamp01(0.12f + 0.08f * Mathf.Min(Fighters(target), 4)
            + 0.07f * Mathf.Min(BaseDefense.Standing(target), 4) + (target.status == BaseStatus.Operational ? 0.08f : 0f));

        /// <summary>What the commander expects to lose: the estimate, corrected by its own experience there.</summary>
        public static float ExpectedLoss(CommanderSettings cs, Base target)
        {
            float p = LossChance(target);
            if (cs.intel.TryGetValue(target.site, out var i)) { float seen = i.LossRate(out float trust); p = Mathf.Lerp(p, seen, trust); }
            return p;
        }

        public static void Record(string faction, string site, float sent, float lost)
        {
            if (string.IsNullOrEmpty(site)) return;
            var f = FactionsScenario.FactionByName(faction);
            if (f == null || f.IsPlayer) return;
            var cs = AICommander.SettingsFor(f);
            if (!cs.intel.TryGetValue(site, out var i)) cs.intel[site] = i = new BaseIntel();
            i.Add(sent, lost);
        }

        public static float MaxLoss(CommanderSettings cs) => cs.aggression == "Aggressive" ? 0.6f : 0.42f;

        /// <summary>Worth of striking a base from here: value, nearness and the odds of getting through.</summary>
        public static float Score(CommanderSettings cs, Base from, Base target)
        {
            float value = 1f + (target.RunwayOpen && target.hasRunway ? 0.4f : 0f) + 0.6f * (100f - target.health) / 100f; // finish what's started
            int planes = 0; foreach (var i in target.inventory) planes += i.available;
            value += Mathf.Min(0.6f, planes * 0.06f);
            float survive = 1f - ExpectedLoss(cs, target);
            return value * survive * survive / (1f + (float)(Distance(from, target) / 250000.0));
        }

        /// <summary>Aircraft needed to take about 40 % off the base after losses.</summary>
        public static int PackageSize(CommanderSettings cs, Base target, int max)
        {
            float hits = Mathf.Min(40f, target.health) / 14f; // a strike does 8-20 % per aircraft that gets through
            return Mathf.Clamp(Mathf.CeilToInt(hits / Mathf.Max(0.3f, 1f - ExpectedLoss(cs, target))), 1, Mathf.Max(1, max));
        }

        /// <summary>
        /// A dogleg round the defences: a point off to one side of the direct line. preferSide 0 = the quieter side, otherwise the
        /// opposite side of that one (the SEAD flight and the strike arrive from different directions). Returns the side used, 0 = fly direct.
        /// </summary>
        public static int Route(Faction f, AirFlight fl, Base from, Base target, int preferSide)
        {
            Vector3d a = Pos(from), b = Pos(target), d = b - a; double dist = d.magnitude;
            if (dist < 60000) return 0;
            Vector3d mid = a + d * 0.55, up = (mid - Body.position).normalized, right = Vector3d.Cross(up, d / dist).normalized;
            double best = double.MaxValue; int side = 0; Vector3d via = mid;
            foreach (int s in preferSide == 0 ? new[] { 1, -1 } : new[] { -preferSide })
            {
                var p = mid + right * (s * Math.Min(dist * 0.25, 60000));
                double e = Exposure(f, a, p, target) + Exposure(f, p, b, target) + UnityEngine.Random.value * 0.15; // not the same way every time
                if (e < best) { best = e; side = s; via = p; }
            }
            fl.viaLat = Body.GetLatitude(via); fl.viaLon = Body.GetLongitude(via); fl.hasVia = true;
            return side;
        }

        static double Exposure(Faction f, Vector3d a, Vector3d b, Base except)
        {
            double sum = 0; var ab = b - a; double len2 = Math.Max(1, ab.sqrMagnitude);
            foreach (var x in FactionsScenario.Instance.bases)
            {
                if (x == except || x.status == BaseStatus.Destroyed) continue;
                var o = FactionsScenario.FactionByName(x.faction);
                if (o == null || o == f || !f.BDTeam.IsEnemy(o.BDTeam)) continue;
                var p = Pos(x); double t = Math.Max(0, Math.Min(1, Vector3d.Dot(p - a, ab) / len2));
                double d = (a + ab * t - p).magnitude;
                sum += (1 + BaseDefense.Standing(x) + 0.5 * Fighters(x)) / (1 + d / 20000);
            }
            return sum;
        }

        public static void Save(CommanderSettings c, ConfigNode n)
        {
            var ci = CultureInfo.InvariantCulture;
            foreach (var kv in c.intel)
            {
                var i = n.AddNode("INTEL");
                i.AddValue("site", kv.Key); i.AddValue("sent", kv.Value.sent.ToString("R", ci)); i.AddValue("lost", kv.Value.lost.ToString("R", ci)); i.AddValue("ut", kv.Value.ut.ToString("R", ci));
            }
        }

        public static void Load(CommanderSettings c, ConfigNode n)
        {
            var ci = CultureInfo.InvariantCulture; var st = NumberStyles.Float;
            foreach (var i in n.GetNodes("INTEL"))
            {
                string site = i.GetValue("site"); if (string.IsNullOrEmpty(site)) continue;
                var b = new BaseIntel();
                float.TryParse(i.GetValue("sent"), st, ci, out b.sent); float.TryParse(i.GetValue("lost"), st, ci, out b.lost); double.TryParse(i.GetValue("ut"), st, ci, out b.ut);
                c.intel[site] = b;
            }
        }
    }
}
