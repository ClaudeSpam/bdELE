using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>The tower's other half: who parks where, who is next for the runway, who waits short of it.</summary>
    public static class GroundControl
    {
        class Stand { public Vessel v; public Vector3d geo; public float r; public int number; }
        static readonly List<Stand> held = new(); static readonly List<(Vessel v, string rw)> queue = new(); static readonly Dictionary<uint, Vector3d> home = new();
        public static void Clear() { held.Clear(); queue.Clear(); home.Clear(); }
        static Vector3 W(Vessel v, Vector3d g) => v.mainBody.GetWorldSurfacePosition(g.x, g.y, g.z);
        static void Prune()
        {
            held.RemoveAll(s => s.v == null || !s.v.loaded || !s.v.LandedOrSplashed && SmartPilot.Of(s.v)?.job != PilotJob.Land); queue.RemoveAll(q => q.v == null || !q.v.loaded || !q.v.LandedOrSplashed || SmartPilot.Of(q.v)?.job is null or PilotJob.None && !q.v.isActiveVessel && q.v.srfSpeed < .2f && AirOps.PilotOf(q.v)?.pilotEnabled != true);
        }
        /// <summary>The craft leaves this place for the runway: it comes back here if it can.</summary>
        public static void Leaves(Vessel v) { home[v.persistentId] = TruckDriver.Geo(v, v.CoM); held.RemoveAll(s => s.v == v); }
        public static bool Home(Vessel v, out Vector3 at) { at = default; if (!home.TryGetValue(v.persistentId, out var g)) return false; at = W(v, g); return true; }
        public static bool Free(Vessel me, Vector3 at, float r)
        {
            Prune(); Vector3 up = me.up; foreach (var s in held) if (s.v != me && Vector3.ProjectOnPlane(W(me, s.geo) - at, up).magnitude < s.r + r + 4f) return false;
            foreach (var q in FlightGlobals.VesselsLoaded) if (q != me && q.LandedOrSplashed && !q.isEVA && Vector3.ProjectOnPlane((Vector3)q.CoM - at, up).magnitude < r + Mathf.Max(3f, Mathf.Max(q.vesselSize.x, q.vesselSize.z) * .5f) + 3f) return false; return true;
        }
        public static int Take(Vessel v, Vector3 at, float r) { held.RemoveAll(s => s.v == v); int n = 1; while (held.Any(s => s.number == n)) n++; held.Add(new Stand { v = v, geo = TruckDriver.Geo(v, at), r = r, number = n }); return n; }
        public static int StandOf(Vessel v) => held.FirstOrDefault(s => s.v == v)?.number ?? 0;

        public static int Queue(Vessel v, string runway) { Prune(); string b = Runways.BaseName(runway); if (!queue.Any(q => q.v == v)) { queue.Add((v, b)); int n = Number(v); ATC.Tell(v, $"taxi to holding point runway {b}{(n > 1 ? $", number {n} for departure" : "")}"); } return Number(v); }
        public static int Number(Vessel v) { int i = queue.FindIndex(q => q.v == v); return i < 0 ? 0 : queue.Take(i + 1).Count(q => q.rw == queue[i].rw); }
        public static void Gone(Vessel v) => queue.RemoveAll(q => q.v == v);
        /// <summary>May this craft roll onto the runway now?</summary>
        public static bool Enter(Vessel v, string runway) { if (!ATC.On) return true; if (Number(v) > 1 && !queue.Where(q => q.rw == Runways.BaseName(runway)).TakeWhile(q => q.v != v).All(q => q.v.srfSpeed < .3f && Time.time - (SmartPilot.Of(q.v)?.moved ?? 0) > 45f)) return false; if (!ATC.RunwayFree(v, runway, true)) return false; ATC.Cleared(v, runway); return true; }
    }

    public partial class SmartPilot
    {
        internal float moved; bool entered, waits; float blockT;
        /// <summary>Stops the taxi just short of the runway until the tower lets it on.</summary>
        bool HoldShort(Strip r)
        {
            if (s.V > .5f) moved = Time.time; if (entered || strip == null) return false; float d = Mathf.Max(Mathf.Abs(r.side) - r.width * .5f, Mathf.Max(-r.along, r.along - r.length)), stop = a.length * .5f + 14f + s.V * s.V / 3f; int n = GroundControl.Queue(vessel, strip.name); if (d > stop + (waits ? 12f : 0f)) { waits = false; return false; } waits = true; // once stopped it stays stopped, instead of creeping up a metre at a time
            if (d < 0 || GroundControl.Enter(vessel, strip.name)) { entered = true; waits = false; return false; } AirportOps.Stop(s, o); status = $"Holding short of {Runways.BaseName(strip.name)}{(n > 1 ? $", number {n}" : "")}"; return true;
        }
        /// <summary>Two aeroplanes nose to nose would wait for each other forever: after a while one of them looks for another way round.</summary>
        void Unblock(float ahead) { if (s.V > .5f || ahead > a.length * .5f + 12f) { blockT = 0; return; } blockT += s.dt; if (blockT < 8f + vessel.persistentId % 7 * 2) return; blockT = 0; if (route.Count == 0) return; var b = vessel.mainBody; var q = route[route.Count - 1]; var way = TaxiRoute.Find(vessel, b.GetWorldSurfacePosition(q.x, q.y, vessel.altitude), a.span); if (way != null) { route.Clear(); route.AddRange(way); } }
        void ShutDown() { foreach (var e in vessel.FindPartModulesImplementing<ModuleEngines>()) if (e.EngineIgnited && e.allowShutdown) { e.Shutdown(); e.engineShutdown = false; } }
    }
}
