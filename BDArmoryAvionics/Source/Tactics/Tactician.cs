using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

using BDArmory.Competition;
using BDArmory.Control;
using BDArmory.Extensions;
using BDArmory.Targeting;
using BDArmory.UI;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    public enum Tactic { Free, Defend, Commit, Crank, Bracket, Drag, Disengage }

    /// <summary>
    /// The tactician: decides what BDArmory's pilot AI should be doing, and leaves the flying to it.
    /// - Self defence: BDArmory's AI doesn't evade (or fight) while it follows a fly-to order, so any order is suspended the moment
    ///   a missile or gunfire comes in, and given back when it's quiet again.
    /// - Commit: AI teams' aircraft on patrol, escort or intercept leave their route to fight what they meet.
    /// - Target sorting: a flight spreads itself over the bandits instead of all chasing the nearest one.
    /// - Crank (hold the bandit near the radar's edge while your missile flies), bracket (split around a bandit), drag (outnumbered:
    ///   turn toward friends), disengage (out of weapons, out of fuel, badly damaged).
    /// It only knows what the team's data link knows. How much of this an AI team uses depends on the difficulty.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class Tactician : MonoBehaviour
    {
        public class Pilot
        {
            public Vessel v;
            public Tactic tactic = Tactic.Free;
            public string note = "";
            public float until, nextThink, lastCrank = -99f, quietSince = -1f;
            public Vessel target;
            public bool leg;          // flying one of our fly-to legs
            public int partsAtStart;
            public bool leaving;      // disengaged for good
        }

        public static readonly Dictionary<Vessel, Pilot> Pilots = new();
        static Tactician instance;

        const float ThinkEvery = 1f, SortEvery = 3f, QuietTime = 8f;
        const float CommitKm = 35f, StrikeCommitKm = 12f;
        float nextTick, nextSort;
        readonly List<Vessel> gone = new();
        readonly List<NetTrack> bandits = new();
        readonly List<NetNode> fighters = new();
        readonly Dictionary<Vessel, int> claims = new();

        void Awake() { instance = this; Pilots.Clear(); }
        void OnDestroy() { if (instance == this) instance = null; Pilots.Clear(); }

        /// <summary>0 = none, 1 = basics, 2 = pairs work together, 3 = everything, quickly.</summary>
        static int Skill(BDTeam team) => IsPlayerTeam(team) ? 2 : Mathf.Clamp(AvionicsSettings.Difficulty, 0, 3);

        static bool IsPlayerTeam(BDTeam team)
        {
            var f = team != null ? FactionsScenario.FactionOfTeam(team.Name) : null;
            if (f != null) return f.IsPlayer;
            var wm = BDArmorySetup.Instance != null ? BDArmorySetup.Instance.ActiveWeaponManager : null;
            return wm != null && wm.Team == team;
        }

        /// <summary>Is this craft flying one of our legs (it should hurry, not loiter at idle speed)?</summary>
        public static bool OnLeg(Vessel v) => v != null && Pilots.TryGetValue(v, out var p) && p.leg;

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || !FlightGlobals.ready || Time.time < nextTick) return;
            nextTick = Time.time + 0.1f;

            gone.Clear();
            foreach (var kv in Pilots) if (kv.Key == null || !kv.Key.loaded || kv.Key.packed) gone.Add(kv.Key);
            foreach (var v in gone) Pilots.Remove(v);

            if (!AvionicsSettings.Tactics)
            {
                foreach (var p in Pilots.Values) { EndLeg(p); Resume(p); }
                Pilots.Clear();
                return;
            }

            bool sort = Time.time >= nextSort;
            if (sort) nextSort = Time.time + SortEvery;

            foreach (var net in DataLinkNetwork.Networks.Values)
            {
                Collect(net);
                if (fighters.Count == 0) continue;
                foreach (var n in fighters)
                {
                    if (!Pilots.TryGetValue(n.vessel, out var p))
                        Pilots[n.vessel] = p = new Pilot { v = n.vessel, partsAtStart = n.vessel.parts.Count, nextThink = Time.time + Random.value * ThinkEvery };
                    Guard(p, n);
                    if (Time.time < p.nextThink) continue;
                    p.nextThink = Time.time + ThinkEvery;
                    Think(p, n, net);
                }
                if (sort && Skill(net.team) >= 1) SortTargets(net);
            }
        }

        /// <summary>This team's AI aircraft that we may steer, and the hostile aircraft it knows about.</summary>
        void Collect(TeamNetwork net)
        {
            fighters.Clear(); bandits.Clear();
            foreach (var n in net.nodes)
            {
                if (n.vessel == null || !n.IsAir || n.wm == null || !n.wm.guardMode) continue;
                if (n.vessel.ActiveController().PilotAI is not BDModulePilotAI ai || !ai.pilotEnabled) continue;
                if (AirOps.OpFor(n.vessel) != null || Wingman.HasOrder(n.vessel)) continue; // landing, refuelling, or following your wingman order
                if (n.vessel.GetComponent<SpawnHold>() != null) continue;
                fighters.Add(n);
            }
            if (fighters.Count == 0) return;
            foreach (var t in net.tracks.Values)
                if (t.hostile && !t.isMissile && t.vessel != null && !t.vessel.LandedOrSplashed) bandits.Add(t);
        }

        static bool UnderAttack(MissileFire wm) => wm.missileIsIncoming || wm.underFire;

        /// <summary>Runs every tick: nothing we (or C2) asked for may stand in the way of evading.</summary>
        void Guard(Pilot p, NetNode n)
        {
            if (UnderAttack(n.wm))
            {
                p.quietSince = -1f;
                if (p.leg) EndLeg(p);
                Suspend(p);
                p.tactic = Tactic.Defend; p.note = n.wm.missileIsIncoming ? "missile inbound" : "taking fire";
                return;
            }
            if (p.quietSince < 0) p.quietSince = Time.time;
            if (p.leg && (Time.time > p.until || p.target == null || p.target.state == Vessel.State.DEAD)) EndLeg(p);
        }

        void Think(Pilot p, NetNode n, TeamNetwork net)
        {
            if (p.tactic == Tactic.Defend && UnderAttack(n.wm)) return;
            var v = p.v;
            var ai = v.ActiveController().PilotAI;
            if (ai == null || p.leg) return;
            bool player = IsPlayerTeam(net.team);
            int skill = Skill(net.team);

            // Break off for good. Your own aircraft report it (wingman radio) but stay under your orders.
            if (!player && !p.leaving && skill >= 1 && WhyLeave(p, n) is string why)
            {
                p.leaving = true;
                p.tactic = Tactic.Disengage; p.note = why;
                Debug.Log($"[BDArmoryAvionics]: tactics: {v.GetName()} disengaging ({why})");
                C2Tasking.RTB(v);
                return;
            }
            if (p.leaving) { p.tactic = Tactic.Disengage; Resume(p); return; }

            // What's around, as far as this team knows
            NetTrack near = null; float nearest = float.MaxValue; int close = 0;
            foreach (var t in bandits)
            {
                float d = (t.position - v.CoM).magnitude;
                if (d < 20000f) close++;
                if (d < nearest) { nearest = d; near = t; }
            }

            // Orders: AI teams leave their route for a fight they can reach.
            var order = C2Tasking.OrderFor(v);
            if (order != null && order.task != C2Task.Intercept)
            {
                if (order.suspended)
                {
                    if (near != null && nearest < CommitRange(order, n) * 1.3f && !player) { p.tactic = Tactic.Commit; p.note = near.Label; }
                    else if (p.quietSince > 0 && Time.time - p.quietSince > QuietTime) { Resume(p); p.tactic = Tactic.Free; p.note = "back on task"; return; }
                }
                else if (!player && order.task != C2Task.RTB && near != null && nearest < CommitRange(order, n))
                {
                    Suspend(p);
                    p.tactic = Tactic.Commit; p.note = $"{near.Label} at {nearest / 1000f:F0} km";
                }
                if (!order.suspended) { p.tactic = Tactic.Free; p.note = C2Tasking.TaskString(v); return; }
            }

            if (ai.currentCommand != PilotCommands.Free) return; // someone else is flying it
            if (near == null) { p.tactic = Tactic.Free; p.note = ""; return; }
            if (p.tactic != Tactic.Commit) { p.tactic = Tactic.Free; p.note = ""; }
            if (skill < 1) return;

            int friends = 0; Vessel friend = null; float fd = float.MaxValue;
            foreach (var f in fighters)
            {
                if (f.vessel == v) continue;
                float d = (f.vessel.CoM - v.CoM).magnitude;
                if (d < 20000f) friends++;
                if (d > 4000f && d < fd) { fd = d; friend = f.vessel; }
            }

            // Drag: badly outnumbered and not yet in the merge
            if (close >= 3 * (friends + 1) && nearest > 5000f && nearest < 20000f)
            {
                Vector3 away = (v.CoM - near.position).normalized;
                Vector3 to = friend != null ? (friend.CoM - v.CoM).normalized : away;
                if (Vector3.Dot(to, away) > -0.2f) { Leg(p, ai, near.vessel, to, 10f, Tactic.Drag, $"{close} v {friends + 1}"); return; }
            }

            var tgt = n.wm.currentTarget != null ? n.wm.currentTarget.Vessel : null;
            if (tgt == null || tgt.LandedOrSplashed) return;
            Vector3 rel = tgt.CoM - v.CoM; float range = rel.magnitude;
            Vector3 up = v.up;

            // Crank: missile on its way, bandit still far off
            if (range > 6000f && range < 60000f && Time.time - p.lastCrank > 14f && n.wm.GetMissilesAway(n.wm.currentTarget).numAway > 0)
            {
                float side = Vector3.Dot(Vector3.Cross(up, rel), v.Velocity()) >= 0 ? 1f : -1f; // keep turning the way we already lean
                p.lastCrank = Time.time;
                Leg(p, ai, tgt, Quaternion.AngleAxis(45f * side, up) * rel, 6f, Tactic.Crank, "supporting missile");
                return;
            }

            // Bracket: a pair on the same bandit splits; the one with the higher id goes wide
            if (skill >= 2 && range > 12000f && range < 45000f)
                foreach (var f in fighters)
                {
                    if (f.vessel == v || f.vessel.persistentId > v.persistentId || f.wm.currentTarget == null || f.wm.currentTarget.Vessel != tgt) continue;
                    if ((f.vessel.CoM - v.CoM).sqrMagnitude > 5000f * 5000f) continue;
                    float side = Vector3.Dot(Vector3.Cross(up, rel), v.CoM - f.vessel.CoM) >= 0 ? 1f : -1f; // away from the partner
                    Leg(p, ai, tgt, Quaternion.AngleAxis(35f * side, up) * rel, 7f, Tactic.Bracket, $"with {f.vessel.GetName()}");
                    return;
                }
        }

        static float CommitRange(C2Tasking.Order o, NetNode n)
        {
            if (o.task == C2Task.Strike) return StrikeCommitKm * 1000f; // strikers press on unless it's close
            return Mathf.Clamp(n.maxMissileRange * 1.2f, 15000f, CommitKm * 1000f);
        }

        static string WhyLeave(Pilot p, NetNode n)
        {
            if (p.v.parts.Count < p.partsAtStart * 0.6f) return "damaged";
            double f = 0, m = 0;
            foreach (var part in p.v.parts)
                foreach (PartResource r in part.Resources)
                    if (r.resourceName == "LiquidFuel") { f += r.amount; m += r.maxAmount; }
            if (m > 0 && f / m < 0.12) return "bingo fuel";
            if (n.readyMissiles == 0 && !n.wm.Ready()) return "winchester";
            return null;
        }

        // ---- Legs: short fly-to orders of our own ----

        static void Leg(Pilot p, BDModulePilotAI ai, Vessel target, Vector3 direction, float seconds, Tactic tactic, string note)
        {
            var body = p.v.mainBody;
            Vector3 dir = Vector3.ProjectOnPlane(direction, p.v.up).normalized;
            if (dir.sqrMagnitude < 0.5f) return;
            Vector3d at = p.v.CoMD + (Vector3d)dir * 20000.0; // far enough that the AI never arrives and starts circling
            p.leg = true; p.target = target; p.until = Time.time + seconds; p.tactic = tactic; p.note = note;
            ai.CommandFlyTo(new Vector3d(body.GetLatitude(at), body.GetLongitude(at), p.v.altitude));
        }

        static void EndLeg(Pilot p)
        {
            if (!p.leg) return;
            p.leg = false; p.tactic = Tactic.Free; p.note = "";
            var ai = p.v != null ? p.v.ActiveController().PilotAI : null;
            if (ai != null && ai.currentCommand == PilotCommands.FlyTo) ai.ReleaseCommand(false);
        }

        /// <summary>Put the C2 order aside so the AI can fight. Orders that already let it fight are left alone.</summary>
        static void Suspend(Pilot p)
        {
            var o = C2Tasking.OrderFor(p.v);
            if (o == null || o.suspended || o.task == C2Task.Intercept) return;
            o.suspended = true;
            var ai = p.v.ActiveController().PilotAI;
            if (ai != null && ai.currentCommand != PilotCommands.Free) ai.ReleaseCommand(false);
        }

        static void Resume(Pilot p)
        {
            var o = C2Tasking.OrderFor(p.v);
            if (o == null || !o.suspended) return;
            o.suspended = false;
            C2Tasking.Reissue(p.v, o);
        }

        // ---- Target sorting ----

        void SortTargets(TeamNetwork net)
        {
            if (bandits.Count == 0) return;
            claims.Clear();
            fighters.Sort((a, b) => a.vessel.persistentId.CompareTo(b.vessel.persistentId)); // same order every time: no swapping back and forth
            foreach (var n in fighters)
            {
                var o = C2Tasking.OrderFor(n.vessel);
                if (o != null && !o.suspended && o.task != C2Task.Intercept) continue;
                var cur = n.wm.currentTarget != null ? n.wm.currentTarget.Vessel : null;
                if (o != null && o.task == C2Task.Intercept) { if (o.track?.vessel != null) Claim(o.track.vessel); continue; } // ordered target
                NetTrack best = null; float bestScore = 0, curScore = 0;
                foreach (var t in bandits)
                {
                    if (t.targetInfo == null) continue;
                    float s = Score(n, t);
                    if (t.vessel == cur) curScore = s;
                    if (s > bestScore) { bestScore = s; best = t; }
                }
                if (best == null) { if (cur != null) Claim(cur); continue; }
                // Changing target costs a lock: only for a clearly better one, and never with a missile already on its way.
                bool committed = cur != null && curScore > 0 && n.wm.GetMissilesAway(n.wm.currentTarget).numAway > 0;
                if (best.vessel != cur && !committed && bestScore > curScore * 1.35f) { n.wm.SetOverrideTarget(best.targetInfo); cur = best.vessel; }
                if (cur != null) Claim(cur);
            }
        }

        void Claim(Vessel v) { claims.TryGetValue(v, out int c); claims[v] = c + 1; }

        float Score(NetNode n, NetTrack t)
        {
            Vector3 rel = t.position - n.vessel.CoM; float d = Mathf.Max(100f, rel.magnitude);
            Vector3 dir = rel / d;
            float s = 1f / (1f + d / 15000f);
            s *= 1f + 0.4f * Vector3.Dot(n.vessel.Velocity().normalized, dir);                       // in front of us
            s *= 1f + 0.3f * Mathf.Clamp(-Vector3.Dot(t.velocity, dir) / 400f, -1f, 1f);             // closing
            var their = t.vessel.ActiveController().WM;
            if (their != null && their.currentTarget != null && their.currentTarget.Vessel == n.vessel) s *= 1.3f; // it's after us
            claims.TryGetValue(t.vessel, out int c);
            return s / (1f + 0.8f * c);                                                               // someone has it already
        }

        // ---- Speed on a leg ----

        /// <summary>BDArmory flies fly-to orders at idle speed. On a tactical leg that would get the pilot killed.</summary>
        [HarmonyPatch(typeof(BDModulePilotAI), "FlyOrbit")]
        static class Patch_FlyOrbit_Speed
        {
            static void Prefix(BDModulePilotAI __instance, ref float speed)
            {
                if (OnLeg(__instance.vessel)) speed = __instance.maxSpeed;
            }
        }
    }
}
