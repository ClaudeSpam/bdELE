using System;
using System.Linq;
using BDArmory.Settings;
using BDArmory.UI;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>Orders, formation settings, what the pilot knows about the aeroplane, and what it may do by itself. Alt+J.</summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public partial class PilotWindow : MonoBehaviour
    {
        public static bool Show; const int ID = 71730390; static Rect rect = new(120, 120, 520, 400); static int page; bool picking; float y, w; Vessel v; SmartPilot p;
        static readonly string[] Pages = { "Fly", "Formation", "Drones", "Aircraft", "Automatic", "Missions" }, Shapes = { "Finger four", "Echelon right", "Echelon left", "Vic", "Line abreast", "Trail", "Diamond", "Fluid pair", "Wall" };

        void Update()
        {
            if ((Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)) && Input.GetKeyDown(KeyCode.J)) Show = !Show;
            if (!picking) return; if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape)) { picking = false; return; }
            if (Input.GetMouseButtonDown(0) && !rect.Contains(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y))) { picking = false; if (p != null && Physics.Raycast(FlightCamera.fetch.mainCamera.ScreenPointToRay(Input.mousePosition), out var h, 8000f, 1 << 15)) p.TaxiTo(h.point); }
        }
        void OnDestroy() => PilotSettings.Save();
        void OnGUI() { if (!Show || !BDArmorySetup.GAME_UI_ENABLED) return; rect = AvionicsCore.DrawWindow(ID, rect, Draw, "Pilot", ELETheme.Skin); }

        bool Btn(float x, float width, string t, bool on = false, bool can = true) { GUI.enabled = can; bool r = GUI.Button(new Rect(x, y, width, 24), t, on ? ELETheme.Selected : ELETheme.Button); GUI.enabled = true; return r; }
        void Head(string t) { y += 4; GUI.Label(new Rect(8, y, w, 18), t, ELETheme.Title); y += 20; }
        void Line(string a, string b) { GUI.Label(new Rect(8, y, w * 0.55f, 18), a, ELETheme.Body); GUI.Label(new Rect(8 + w * 0.55f, y, w * 0.45f, 18), b, ELETheme.Value); y += 18; }
        void Switch(ref bool on, string t, string help) { if (GUI.Button(new Rect(8, y, 56, 22), on ? "On" : "Off", on ? ELETheme.Selected : ELETheme.Button)) { on = !on; PilotSettings.Save(); } GUI.Label(new Rect(72, y + 1, w - 70, 18), t, ELETheme.Body); y += 23; if (help != null) { GUI.Label(new Rect(72, y - 4, w - 70, 16), help, ELETheme.Small); y += 15; } }
        bool Num(ref float x, string t, float lo, float hi, float step, string f)
        {
            GUI.Label(new Rect(8, y, w * 0.38f, 20), t, ELETheme.Body); float n = GUI.HorizontalSlider(new Rect(8 + w * 0.38f, y + 5, w * 0.4f, 12), x, lo, hi); n = Mathf.Round(n / step) * step; GUI.Label(new Rect(14 + w * 0.8f, y, w * 0.2f, 20), n <= lo && lo == 0 ? "auto" : n.ToString(f), ELETheme.Value); y += 24; if (Mathf.Abs(n - x) < 1e-4f) return false; x = n; return true;
        }

        void Draw(int id)
        {
            v = FlightGlobals.ActiveVessel; p = SmartPilot.Of(v); w = rect.width - 16; if (GUI.Button(new Rect(rect.width - 20, 2, 18, 18), " X", ELETheme.Close)) { Show = false; PilotSettings.Save(); return; }
            y = 26; for (int i = 0; i < 6; i++) if (Btn(8 + i * w / 6, w / 6 - 3, Pages[i], page == i)) page = i; y += 30;
            if (page == 2) DronePage(); else
            if (p == null || !p.Flies) GUI.Label(new Rect(8, y, w, 40), "This craft has no wings or no engine, so there is nothing for the pilot to fly.", ELETheme.Body);
            else switch (page) { case 0: FlyPage(); break; case 1: FormPage(); break; case 3: PlanePage(); break; case 5: MissionPage(); break; default: AutoPage(); break; }
            if (page == 4 && (p == null || !p.Flies)) { y += 40; AutoPage(); }
            if (Event.current.type == EventType.Repaint) rect.height = Mathf.Max(200, y + 14); GUI.DragWindow(new Rect(0, 0, rect.width - 22, 20));
        }

        void FlyPage()
        {
            bool g = v.LandedOrSplashed; float h = w / 3; Line(p.job == PilotJob.None ? "You are flying" : "Pilot is flying", ""); if (p.status.Length > 0 && p.job != PilotJob.None) { GUI.Label(new Rect(8, y, w, 18), p.status, ELETheme.Small); y += 20; }
            if (Btn(8, h - 4, "Take off", p.job == PilotJob.TakeOff, g)) p.Player(PilotJob.TakeOff); if (Btn(8 + h, h - 4, "Hold course", p.job == PilotJob.Cruise, !g)) p.Player(PilotJob.Cruise); if (Btn(8 + 2 * h, h - 4, "Land", p.job == PilotJob.Land, !g)) p.Player(PilotJob.Land); y += 28;
            if (Btn(8, h - 4, "Taxi to runway", false, g)) p.TaxiToRunway(); if (Btn(8 + h, h - 4, picking ? "Click the ground" : "Taxi to a place", picking, g)) picking = !picking; if (Btn(8 + 2 * h, h - 4, "Take fuel", p.job == PilotJob.Refuel, !g && p.CanTakeFuel)) p.Player(PilotJob.Refuel); y += 28;
            if (Btn(8, h - 4, "Tanker track", p.job == PilotJob.Tanker, !g && p.IsTanker)) p.Player(PilotJob.Tanker); if (Btn(8 + h, h - 4, "Wait here", p.job == PilotJob.Station && p.mission == null, !g)) p.HoldHere(); if (Btn(8 + 2 * h, h - 4, "I have control", false, p.job != PilotJob.None)) p.Player(PilotJob.None); y += 30;
            if (p.job == PilotJob.Cruise || p.job == PilotJob.Tanker || p.job == PilotJob.Station && p.mission == null) { Head("Course"); Num(ref p.heading, "Heading", 0.01f, 360, 5, "0°"); Num(ref p.altitude, "Height above sea", 100, 15000, 100, "0 m"); Num(ref p.speed, "Speed", 30, 700, 5, "0 m/s"); }
            GUI.Label(new Rect(8, y, w, 16), "Pull the stick (SAS off) at any time to take over.", ELETheme.Small); y += 18;
        }

        void FormPage()
        {
            Head("Fly on"); bool any = false; foreach (var q in FlightGlobals.VesselsLoaded.Where(q => q != v && !q.isEVA && SmartPilot.Of(q)?.a != null && SmartPilot.Of(q).Flies).OrderBy(q => (q.CoMD - v.CoMD).sqrMagnitude).Take(6)) { any = true; if (Btn(8, w - 4, $"{q.vesselName}   {(q.CoMD - v.CoMD).magnitude / 1000:F1} km", p.job == PilotJob.Formation && p.lead == q)) p.Player(PilotJob.Formation, q); y += 26; }
            if (!any) { GUI.Label(new Rect(8, y, w, 18), "No other aircraft near.", ELETheme.Small); y += 20; }
            Head("Shape"); for (int i = 0; i < Shapes.Length; i++) { if (Btn(8 + i % 3 * w / 3, w / 3 - 4, Shapes[i], PilotSettings.Shape == i)) { PilotSettings.Shape = i; PilotSettings.Save(); } if (i % 3 == 2) y += 26; }
            Diagram(); float n = p.slot; if (Num(ref n, "My place", 1, 7, 1, "0")) p.slot = (int)n; Num(ref PilotSettings.Gap, "Spacing", 0, 300, 2, PilotSettings.Gap > 0 ? "0 m" : "'auto'"); Num(ref PilotSettings.Step, "Step down", 0.5f, 20, 0.5f, "0.0 m"); Switch(ref PilotSettings.BankWithLeader, "Roll with the leader", "Display style: the slot tilts as the leader banks.");
        }
        void Diagram()
        {
            var r = new Rect(8, y, w - 4, 96); ELETheme.Fill(r, ELETheme.Raised); y += 102; Vector2 o = new(r.center.x, r.y + 16); var pts = Enumerable.Range(1, 5).Select(i => FormationOps.Slot((FormationShape)PilotSettings.Shape, i, 1f, 1f)).ToArray(); float big = Mathf.Max(1f, pts.Max(q => Mathf.Max(Mathf.Abs(q.x) * 0.5f, q.y))), k = 66f / big;
            ELETheme.Fill(new Rect(o.x - 5, o.y - 5, 10, 10), ELETheme.Accent); for (int i = 0; i < pts.Length; i++) { var c = o + new Vector2(pts[i].x, pts[i].y) * k; ELETheme.Fill(new Rect(c.x - 4, c.y - 4, 8, 8), i + 1 == p.slot ? Color.white : ELETheme.Muted); }
        }

        public static void Drones() => page = 2;
        static readonly string[] Orders = { "By itself", "Stay close", "Attack my target", "Cover me", "Scout ahead", "Go home" };
        void DronePage()
        {
            var all = ModuleELEWingman.All.Where(m => m != null && m.vessel != null && m.vessel.loaded).ToList(); Head("Orders for all drones");
            for (int i = 0; i < Orders.Length; i++) { if (Btn(8 + i % 3 * w / 3, w / 3 - 4, Orders[i], all.Count > 0 && all.All(m => (int)m.order == i), all.Count > 0)) foreach (var m in all) m.Give((DroneOrder)i); if (i % 3 == 2) y += 28; }
            Head("Drones"); if (all.Count == 0) { GUI.Label(new Rect(8, y, w, 36), "None near. Launch an ELE Remora Drone, then your own jet: it takes off after you.", ELETheme.Small); y += 38; return; }
            foreach (var m in all)
            {
                GUI.Label(new Rect(8, y + 2, w * .62f, 18), $"{m.Number}  {m.vessel.vesselName}: {m.note}", ELETheme.Body); if (Btn(8 + w * .64f, w * .22f, Orders[(int)m.order])) m.Give((DroneOrder)(((int)m.order + 1) % Orders.Length)); if (Btn(8 + w * .87f, w * .12f, "Go to", false, m.vessel != v)) FlightGlobals.SetActiveVessel(m.vessel); y += 27;
            }
            GUI.Label(new Rect(8, y, w, 16), "Click a drone's order to change it for that one only.", ELETheme.Small); y += 18;
        }

        void PlanePage()
        {
            var a = p.a; float rho = Mathf.Max(0.05f, (float)v.atmDensity), m = (float)v.totalMass, g = 9.81f; Head(v.vesselName); Line("Kind", a.Agile ? "Agile" : "Heavy"); Line("Stalls at", $"{a.Stall(rho, m, g):F0} m/s"); Line("Leaves the ground at", $"{a.Rotate(rho, m, g):F0} m/s"); Line("Approach speed", $"{a.Approach(rho, m, g):F0} m/s"); if (a.Agile) Line("Turns tightest at", $"{a.Corner(rho, m, g):F0} m/s"); if (a.topSpeed > 0) Line("Fastest seen", $"{a.topSpeed:F0} m/s"); Line("Tail touches at", $"{a.tailStrike:F0}° nose up"); Line("Flown by the pilot", a.hours < 1 ? $"{a.hours * 60:F0} min" : $"{a.hours:F1} h");
            Head("Limits"); bool ch = Num(ref a.userG, "Most G", 0, 15, 0.5f, "0.0"); ch |= Num(ref a.userAoA, "Most nose angle", 0, 35, 1, "0°"); ch |= Num(ref a.userBank, "Most bank", 0, 85, 5, "0°"); if (ch) AirframeScan.Save(v, a); if (Btn(8, w - 4, "Look at the aircraft again and forget what was learned")) { for (int i = 0; i < 3; i++) a.scale[i] = 1; a.liftScale = 1; a.liftZero = 0; a.alphaCap = 90; a.hours = 0; AirframeScan.Save(v, a); p.Look(); } y += 28;
        }

        void AutoPage()
        {
            Head("Your base"); Switch(ref PilotSettings.Scramble, "Parked jets take off to meet attackers", "Only craft in guard mode. They land again when the sky is clear."); Switch(ref PilotSettings.Resupply, "Trucks bring weapons and fuel by themselves", "A loader or fuel truck must be parked within 4 km.");
            Switch(ref PilotSettings.QuickTurn, "Quick turnaround", "Crews service a plane as soon as it parks: chocks, repairs, fuel and weapons at once, on the clock."); Switch(ref PilotSettings.WarBases, "Military buildings at bases", null);
            if (Btn(8, w * .5f, "Call the trucks to me", false, v != null && v.LandedOrSplashed)) GroundCrewDuty.Call(v, true); y += 28; foreach (var r in GroundCrewDuty.Runs) { GUI.Label(new Rect(8, y, w, 18), $"{r.truck?.vesselName}: {r.note}", ELETheme.Small); y += 18; }
            Head("Pilot");             Switch(ref PilotSettings.On, "Smart pilot", "Off: AI aircraft go back to BDArmory's own pilot."); Switch(ref PilotSettings.Dogfight, "Plan dogfights", null); Switch(ref PilotSettings.Evade, "Dodge missiles", null); Switch(ref PilotSettings.GoodShots, "Wait for a good missile shot", null); Switch(ref PilotSettings.AutoTaxi, "Taxi by itself", "To the runway for take-off, and off it after landing."); Switch(ref PilotSettings.AutoRefuel, "Refuel in the air when low", null); Switch(ref PilotSettings.AutoLand, "Land when fuel runs out", null); if (Num(ref PilotSettings.Bingo, "Low fuel means", 0.05f, 0.6f, 0.05f, "0%")) PilotSettings.Save();
        }
    }
}
