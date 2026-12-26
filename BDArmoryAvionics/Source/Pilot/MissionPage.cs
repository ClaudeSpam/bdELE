using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>Gives the aeroplane a mission: an area to guard, a route to fly, or a flight between two airports.</summary>
    public partial class PilotWindow
    {
        static readonly FlightPlan plan = new(); static float bearing = 90, away = 40; static bool pickFrom, pickTo; Vector2 portScroll;
        static readonly string[] Kinds = { "Combat air patrol", "Patrol route", "Airport to airport" };
        void Pick(ref bool open, ref string name, string label)
        {
            GUI.Label(new Rect(8, y + 2, w * .25f, 20), label, ELETheme.Body); if (Btn(8 + w * .27f, w * .73f - 4, name.Length > 0 ? name : "Nearest", open)) open = !open; y += 27; if (!open) return;
            var l = Airports.All(v.mainBody).OrderBy(q => q.name).ToList(); var box = new Rect(8 + w * .27f, y, w * .73f - 4, 130); portScroll = GUI.BeginScrollView(box, portScroll, new Rect(0, 0, box.width - 18, l.Count * 24)); for (int i = 0; i < l.Count; i++) if (GUI.Button(new Rect(0, i * 24, box.width - 20, 22), $"{l[i].name}   {(l[i].At(v.altitude) - v.CoMD).magnitude / 1000:F0} km", l[i].name == name ? ELETheme.Selected : ELETheme.Button)) { name = l[i].name; open = false; } GUI.EndScrollView(); y += 134;
        }
        /// <summary>A place given as direction and distance from the plane's own airport.</summary>
        Vector2d Place()
        {
            var b = v.mainBody; var p = Airports.Find(b, plan.from) ?? Airports.Nearest(v); double la0 = (p?.lat ?? v.latitude) * Mathf.Deg2Rad, lo0 = (p?.lon ?? v.longitude) * Mathf.Deg2Rad, d = away * 1000 / b.Radius, t = bearing * Mathf.Deg2Rad; double la = System.Math.Asin(System.Math.Sin(la0) * System.Math.Cos(d) + System.Math.Cos(la0) * System.Math.Sin(d) * System.Math.Cos(t)), lo = lo0 + System.Math.Atan2(System.Math.Sin(t) * System.Math.Sin(d) * System.Math.Cos(la0), System.Math.Cos(d) - System.Math.Sin(la0) * System.Math.Sin(la));
            return new Vector2d(la * Mathf.Rad2Deg, lo * Mathf.Rad2Deg);
        }
        void MissionPage()
        {
            var m = p.mission; if (m != null)
            {
                Head(m.Title); Line("Now", m.paused ? "Waiting for you" : p.status.Length > 0 ? p.status : m.step.ToString()); if (m.why.Length > 0) Line("Note", m.why); if (m.kind == MissionKind.Cap) Line("On station", $"{m.onStation / 60:F0} of {m.minutes:F0} min"); Line("Fuel", $"{p.FuelLeft * 100:F0} %");
                if (Btn(8, w / 2 - 4, m.paused ? "Go on" : "Pause and give me control")) { if (m.paused) p.Resume(); else p.Player(PilotJob.None); } if (Btn(8 + w / 2, w / 2 - 4, "Cancel the mission")) p.EndMission(); y += 30; return;
            }
            Head("Mission"); for (int i = 0; i < 3; i++) if (Btn(8 + i * w / 3, w / 3 - 4, Kinds[i], (int)plan.kind == i)) plan.kind = (MissionKind)i; y += 30; Pick(ref pickFrom, ref plan.from, plan.kind == MissionKind.Transport ? "From" : "Home base");
            if (plan.kind == MissionKind.Transport) Pick(ref pickTo, ref plan.to, "To");
            else
            {
                Num(ref bearing, plan.kind == MissionKind.Cap ? "Area lies" : "Next point lies", 0.01f, 360, 5, "0°"); Num(ref away, "Distance", 5, 400, 5, "0 km");
                if (plan.kind == MissionKind.Route) { if (Btn(8, w / 3 - 4, "Add this point")) plan.points.Add(Place()); if (Btn(8 + w / 3, w / 3 - 4, "Add where I am")) plan.points.Add(new Vector2d(v.latitude, v.longitude)); if (Btn(8 + 2 * w / 3, w / 3 - 4, "Remove last", false, plan.points.Count > 0)) plan.points.RemoveAt(plan.points.Count - 1); y += 28; Line("Points", plan.points.Count == 0 ? "none yet" : $"{plan.points.Count}"); }
                else { Num(ref plan.legHeading, "Patrol line runs", 0.01f, 360, 5, "0°"); float L = plan.legLength / 1000; if (Num(ref L, "Line length", 5, 60, 1, "0 km")) plan.legLength = L * 1000; Num(ref plan.minutes, "Time on station", 5, 180, 5, "0 min"); }
                Switch(ref plan.fire, "Attack enemy aircraft", null); if (plan.fire) { float e = plan.engage / 1000, c = plan.chase / 1000; if (Num(ref e, "Attack within", 5, 120, 5, "0 km")) plan.engage = e * 1000; if (plan.kind == MissionKind.Cap && Num(ref c, "Chase up to", 5, 200, 5, "0 km")) plan.chase = c * 1000; }
            }
            Num(ref plan.altitude, "Height", 500, 15000, 250, "0 m"); Num(ref plan.speed, "Speed", 0, 600, 10, "0 m/s"); Switch(ref plan.repeat, plan.kind == MissionKind.Transport ? "Fly back and forth" : "Do it again after a turnaround", null);
            bool ok = plan.kind == MissionKind.Route ? plan.points.Count > 0 : plan.kind != MissionKind.Transport || plan.to.Length > 0; if (Btn(8, w - 4, plan.kind == MissionKind.Transport && plan.to.Length == 0 ? "Pick where to fly" : ok ? "Start: taxi, take off, fly it, land and park" : "Add a point first", false, ok)) { var g = FlightPlan.Load(plan.Save()); if (g.kind == MissionKind.Cap) { var c = Place(); g.lat = c.x; g.lon = c.y; } p.Begin(g); } y += 30;
            GUI.Label(new Rect(8, y, w, 16), "Planes that leave your loading range are not flown on. Ride along or stay near.", ELETheme.Small); y += 18;
        }
    }
    public partial class SmartPilot { public float FuelLeft => Fuel(); }
}
