using ELEFleet.Core;
using System.Collections;
using System.Linq;
using UnityEngine;
using BDArmory.Avionics;

namespace ELEFleet
{
    /// <summary>The player takes over the lead ship of a group from the map.</summary>
    static class FleetJump
    {
        static bool hooked;
        public static void Hook()
        {
            if (hooked) return; hooked = true; WorldKeeper.Owners.Add(id => FleetScenario.W != null && FleetScenario.W.groups.Any(g => g.ships.Any(s => s.vessel == id && !s.own))); WorldKeeper.Makers.Add(o => o is Group g ? Target(g) : null);
        }
        static JumpTarget Target(Group g)
        {
            var w = FleetScenario.W; var s = g.ships.FirstOrDefault(q => q.c != null && !Catalog.Bad.Contains(q.cls)); if (w == null || s == null) return null; var p = w.Where(g, Planetarium.GetUniversalTime()); if (g.InPort) { var port = w.PortBy(g.at); if (port != null && w.grid != null) p = port.Sea(w.grid, s.c.Need); } int gid = g.id, sid = s.id; double course = g.course, speed = g.InPort ? 0 : g.Speed;
            return new JumpTarget { name = $"{s.name} ({s.c.name})", path = s.c.path, lat = p.lat, lon = p.lon, alt = 1, course = (float)course, speed = 0, ship = true, made = id => s.vessel = id, ready = (v, dir) => FleetFlight.It?.StartCoroutine(Arrive(gid, sid, v, p, course, speed)) };
        }
        static IEnumerator Arrive(int gid, int sid, Vessel v, Geo p, double course, double speed)
        {
            yield return FleetFlight.Settle(v, p, course, speed); if (v == null) yield break; var g = FleetScenario.W?.By(gid); var s = g?.ships.FirstOrDefault(q => q.id == sid); if (s == null) yield break;
            if (!FleetFlight.hands.TryGetValue(v.persistentId, out var h)) { FleetFlight.Take(g, s, v); h = FleetFlight.hands[v.persistentId]; } FleetFlight.Dress(h);
        }
    }
}
