using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    public enum StratoTrip { Off, Load, Check, Up, Fly, Down, Unload, Drop, Hold, Done }

    /// <summary>
    /// The delivery computer: takes on the load, checks itself, goes up on the fans, flies there, picks level and empty ground, sets down, unloads or drops, and comes home.
    /// It decides for itself when a fan is lost, the fuel runs short, the landing place is no good or a missile is on its way.
    /// </summary>
    public partial class ModuleELEStrato
    {
        [KSPField(isPersistant = true)] public StratoTrip trip; [KSPField(isPersistant = true)] public bool homeward, tripLoad = true, tripDrop, tripReturn = true, goPlace; [KSPField(isPersistant = true)] public double toLat, toLon, homeLat, homeLon, goLat, goLon; [KSPField(isPersistant = true)] public string toName = "";
        [KSPField(guiActive = true, guiName = "Delivery")] public string tripStatus = "None"; readonly List<string> tripLog = new(); float tripAt, tripLook, clearSince; bool refined, asked, show; Rect win = new(80, 160, 380, 440); Vector2 scroll; ModuleELEStratoHold hold; ModuleELEStratoHold Hold => hold != null ? hold : hold = part.FindModuleImplementing<ModuleELEStratoHold>();
        public IReadOnlyList<string> TripLog => tripLog;

        [KSPEvent(guiActive = true, guiName = "Delivery computer")] public void DeliveryWindow() => show = !show;
        [KSPAction("Delivery computer")] public void DeliveryAction(KSPActionParam p) => DeliveryWindow();

        /// <summary>Where the landing goes: the delivery's place, or else the player's target.</summary>
        bool Goal(out Vector3 at) { if (goPlace) { at = vessel.mainBody.GetWorldSurfacePosition(goLat, goLon, vessel.altitude); return true; } var t = vessel.targetObject?.GetTransform(); at = t != null ? t.position : Vector3.zero; return t != null; }
        double Soil(double lat, double lon) => vessel.mainBody.TerrainAltitude(lat, lon, true);
        Vector3 ToPoint(double lat, double lon) { var up = (Vector3)vessel.upAxis; return Vector3.ProjectOnPlane((Vector3)(vessel.mainBody.GetWorldSurfacePosition(lat, lon, vessel.altitude) - vessel.CoMD), up); }
        double Way(double lat, double lon) { var b = vessel.mainBody; return Vector3d.Angle(b.GetSurfaceNVector(vessel.latitude, vessel.longitude), b.GetSurfaceNVector(lat, lon)) * System.Math.PI / 180 * b.Radius; }
        double DestLat => homeward ? homeLat : toLat; double DestLon => homeward ? homeLon : toLon;

        void Note(string s) { tripLog.Add(KSPUtil.PrintTimeCompact(vessel.missionTime, false) + "  " + s); if (tripLog.Count > 40) tripLog.RemoveAt(0); tripStatus = s; Say(s); Debug.Log($"[ELE Delivery] {vessel.vesselName}: {trip}, {s}"); }
        void Step(StratoTrip t, string s) { trip = t; tripAt = Time.time; asked = false; Note(s); }

        public void StartTrip(double lat, double lon, string name)
        {
            toLat = lat; toLon = lon; toName = name; homeLat = vessel.latitude; homeLon = vessel.longitude; homeward = false; tripLog.Clear();
            if (vessel.LandedOrSplashed) Step(tripLoad ? StratoTrip.Load : StratoTrip.Check, tripLoad ? "Taking on the pallets nearby" : "Checking the aircraft"); else Step(StratoTrip.Fly, "Already flying: on the way to " + name);
        }
        public void StopTrip(string why = "Delivery stopped, you have control") { goPlace = false; Step(StratoTrip.Off, why); }

        /// <summary>What speaks against going. Empty means go.</summary>
        public string Trouble()
        {
            float weight = (float)(vessel.totalMass * vessel.graviticAcceleration.magnitude), lift = health.Sum() * fanMax; if (health.Any(h => h < .35f)) return "A lift fan is broken"; if (weight * 1.1f > lift) return $"Too heavy: {vessel.totalMass:0} t, the fans carry {lift / 1.1f / vessel.graviticAcceleration.magnitude:0} t";
            if (pilot == null) Look(true); if (pilot == null || !pilot.Flies) return "No pilot"; if (pilot.FuelLeft < .15f) return "Too little fuel"; if (Hold != null && Hold.Busy) return "The crew is still busy"; return "";
        }

        /// <summary>Level, dry, empty ground close to the point. The best of 49 places.</summary>
        bool Level(double lat, double lon, out double la, out double lo)
        {
            la = lat; lo = lon; var b = vessel.mainBody; double m = 180 / (System.Math.PI * b.Radius), c = System.Math.Max(.05, System.Math.Cos(lat * System.Math.PI / 180)); float best = float.MaxValue;
            for (int r = 0; r <= 6; r++) for (int k = 0; k < (r == 0 ? 1 : 8); k++)
                {
                    double a = k * System.Math.PI / 4 + r * .4, y = lat + System.Math.Cos(a) * r * 70 * m, x = lon + System.Math.Sin(a) * r * 70 * m / c, h = Soil(y, x); if (b.ocean && h < 1) continue; float worst = 0;
                    for (int i = 0; i < 8; i++) { double q = i * System.Math.PI / 4; worst = Mathf.Max(worst, Mathf.Abs((float)(Soil(y + System.Math.Cos(q) * 32 * m, x + System.Math.Sin(q) * 32 * m / c) - h))); }
                    if (worst > 3.2f) continue; float cost = worst * 60 + r * 70; if (cost >= best) continue; if (!Empty(b.GetWorldSurfacePosition(y, x, h + 6))) continue; best = cost; la = y; lo = x;
                }
            return best < float.MaxValue;
        }
        static readonly Collider[] around = new Collider[48];
        bool Empty(Vector3 at) { int n = Physics.OverlapSphereNonAlloc(at, 38, around, 1 << 15 | 1, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { if (around[i] == null || around[i].GetComponentInParent<PQ>() != null || around[i].GetComponentInParent<PQS>() != null && around[i].bounds.size.y < 3) continue; var p = around[i].GetComponentInParent<Part>(); if (p != null && p.vessel == vessel) continue; return false; } return true; }

        void Update() { if (!HighLogic.LoadedSceneIsFlight || trip == StratoTrip.Off || vessel == null || vessel.packed || Time.time < tripLook) return; tripLook = Time.time + .5f; Trip(); }
        void Trip()
        {
            if (pilot == null) Look(true); float t = Time.time - tripAt; double way = Way(DestLat, DestLon);
            switch (trip)
            {
                case StratoTrip.Load:
                    if (Hold == null) { Step(StratoTrip.Check, "Checking the aircraft"); break; }
                    if (!asked) { asked = true; Hold.LoadPallets(); break; } if (t < 3 || Hold.Busy) { tripStatus = Hold.crew; break; } Step(StratoTrip.Check, $"{Hold.PalletCount} pallets aboard, checking the aircraft"); break;
                case StratoTrip.Check:
                    if (t < 2) break; var no = Trouble(); if (no.Length > 0) { if (no == "The crew is still busy" && t < 180) break; Step(StratoTrip.Off, "Not going: " + no); goPlace = false; break; } TakeOff(); Step(StratoTrip.Up, homeward ? "Going up, then home" : "Going up, then to " + toName); break;
                case StratoTrip.Up:
                    if (job == StratoJob.TakeOff) { if (t > 60 && health.Any(h => h < .35f) && Gap < 200 && step >= 1 && vessel.srfSpeed < 40) { goPlace = false; Note("A fan is lost: going straight back down"); Begin(StratoJob.Land); trip = StratoTrip.Hold; homeward = true; } break; }
                    if (vessel.LandedOrSplashed) { Step(StratoTrip.Off, "It did not get off the ground: " + jobStatus); break; } Step(StratoTrip.Fly, homeward ? "Flying home" : "Flying to " + toName); break;
                case StratoTrip.Fly:
                    if (pilot == null) break; if (pilot.job != PilotJob.Cruise) { if (pilot.job != PilotJob.None && t > 3) { tripStatus = "Waiting: the pilot is doing something else"; break; } pilot.Order(PilotJob.Cruise); pilot.speed = 180; }
                    {
                        var to = ToPoint(DestLat, DestLon); var up = (Vector3)vessel.upAxis; var n = Vector3.ProjectOnPlane(vessel.mainBody.transform.up, up); pilot.heading = (Vector3.SignedAngle(n, to, up) + 360) % 360; double high = System.Math.Max(0, Soil(vessel.latitude, vessel.longitude));
                        for (int i = 1; i <= 8; i++) { if (i * 2500 > way + 3000) break; vessel.mainBody.GetLatLonAlt(vessel.CoMD + (Vector3d)(to.normalized * i * 2500), out var la, out var lo, out _); high = System.Math.Max(high, Soil(la, lo)); }
                        pilot.altitude = (float)high + (way > 40000 ? 1500 : 600); tripStatus = $"{(homeward ? "Home" : toName)}: {way / 1000:0} km";
                        if (!homeward && pilot.FuelLeft < .18f && Way(homeLat, homeLon) < way) { homeward = true; Note("Fuel is short: turning back"); break; }
                        if (Incoming > 0 && way < 20000) { Step(StratoTrip.Hold, "Missile on the way: staying off the landing place"); break; }
                        if (tripDrop && !homeward) { if (way < 25 + vessel.srfSpeed * 9) Step(StratoTrip.Drop, "Over the place: dropping the load"); break; }
                        if (way < 14000) { if (!Level(DestLat, DestLon, out goLat, out goLon)) { if (homeward) { Note("No level ground at home: landing as near as it gets"); goLat = DestLat; goLon = DestLon; } else { homeward = true; Note("No level, empty ground there: taking the load home"); break; } } goPlace = true; refined = false; Begin(StratoJob.Land); Step(StratoTrip.Down, "Level ground found, coming in"); }
                    }
                    break;
                case StratoTrip.Down:
                    if (vessel.LandedOrSplashed && job == StratoJob.Off) { goPlace = false; if (homeward) Step(StratoTrip.Done, "Home again"); else Step(StratoTrip.Unload, "Down, unloading"); break; }
                    if (job != StratoJob.Land) { if (t > 3) Step(StratoTrip.Fly, "Landing broken off: coming round again"); break; }
                    if (step == 0 && Incoming > 0) { End("Broken off"); Step(StratoTrip.Hold, "Missile on the way: breaking off the landing"); break; }
                    if (!refined && Way(goLat, goLon) < 3500) { refined = true; if (Level(DestLat, DestLon, out var a, out var o) && (System.Math.Abs(a - goLat) + System.Math.Abs(o - goLon)) > 1e-6) { goLat = a; goLon = o; Note("Something stands there: landing beside it"); } }      // houses and vehicles are only there once it is close
                    tripStatus = jobStatus; break;
                case StratoTrip.Hold:
                    if (homeward && job == StratoJob.Land) { tripStatus = jobStatus; break; } if (vessel.LandedOrSplashed) { if (job == StratoJob.Off) Step(StratoTrip.Off, "Down. It needs repairs"); break; }
                    if (pilot != null) { if (pilot.job != PilotJob.Cruise) { pilot.Order(PilotJob.Cruise); pilot.speed = 200; } var away = -ToPoint(DestLat, DestLon); var u = (Vector3)vessel.upAxis; pilot.heading = (Vector3.SignedAngle(Vector3.ProjectOnPlane(vessel.mainBody.transform.up, u), away, u) + 360) % 360; }
                    if (Incoming > 0) clearSince = Time.time; if (Time.time - clearSince > 20 && t > 20) Step(StratoTrip.Fly, "Clear: going in again"); break;
                case StratoTrip.Unload:
                    if (Hold == null) { Step(StratoTrip.Done, "Delivered"); break; } if (t < 4) break; if (!asked) { asked = true; Hold.UnloadAll(); tripAt = Time.time; break; } if (Hold.Busy) { tripStatus = Hold.crew; break; } Delivered(); break;
                case StratoTrip.Drop:
                    if (!asked) { asked = true; if (Hold != null) Hold.Airdrop(999); break; } if (t < 4 || Hold != null && Hold.Busy) { tripStatus = "Dropping the load"; break; } Delivered(); break;
                case StratoTrip.Done: trip = StratoTrip.Off; break;
            }
        }
        void Delivered() { if (!tripReturn) { Step(StratoTrip.Done, "Delivered"); return; } homeward = true; if (vessel.LandedOrSplashed) Step(StratoTrip.Check, "Delivered. Checking for the way home"); else Step(StratoTrip.Fly, "Dropped. Flying home"); }

        void OnGUI() { if (!show || !HighLogic.LoadedSceneIsFlight || vessel != FlightGlobals.ActiveVessel || PauseMenu.isOpen) return; var old = GUI.skin; GUI.skin = ELETheme.Skin; win = GUI.Window(GetInstanceID(), win, Window, "Stratolifter delivery"); win.x = Mathf.Clamp(win.x, 60 - win.width, Screen.width - 60); win.y = Mathf.Clamp(win.y, 0, Screen.height - 40); GUI.skin = old; }
        void Window(int id)
        {
            GUILayout.Space(4); GUILayout.Label($"{vessel.totalMass:0} t of {health.Sum() * fanMax / 1.1f / vessel.graviticAcceleration.magnitude:0} t the fans can lift    fuel {(pilot != null ? pilot.FuelLeft * 100 : 0):0} %"); GUILayout.Label($"Fans  {string.Join("  ", health.Select(h => $"{h * 100:0} %"))}      Missiles: {warning}");
            if (trip != StratoTrip.Off)
            {
                GUILayout.Label("Now: " + tripStatus); scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(250)); foreach (var s in Enumerable.Reverse(tripLog)) GUILayout.Label(s, ELETheme.Small); GUILayout.EndScrollView(); if (GUILayout.Button("Stop and give me control")) StopTrip();
            }
            else
            {
                tripLoad = GUILayout.Toggle(tripLoad, " Load the pallets nearby first"); tripDrop = GUILayout.Toggle(tripDrop, " Drop by parachute, do not land"); tripReturn = GUILayout.Toggle(tripReturn, " Come home afterwards"); GUILayout.Label(tripLog.Count > 0 ? "Last: " + tripLog[tripLog.Count - 1] : "Where to?"); scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(220));
                var tg = vessel.targetObject; if (tg?.GetVessel() is Vessel tv && tv != vessel && tv.mainBody == vessel.mainBody && GUILayout.Button($"Your target: {tv.vesselName}, {Way(tv.latitude, tv.longitude) / 1000:0} km")) StartTrip(tv.latitude, tv.longitude, tv.vesselName);
                foreach (var p in ports) if (GUILayout.Button($"{p.name}, {Way(p.lat, p.lon) / 1000:0} km")) StartTrip(p.lat, p.lon, p.name); if (Event.current.type == EventType.Layout && Time.time > portsAt) { portsAt = Time.time + 5; ports = Airports.All(vessel.mainBody).OrderBy(p => Way(p.lat, p.lon)).ToList(); } GUILayout.EndScrollView();
            }
            if (GUILayout.Button("Close")) show = false; GUI.DragWindow(new Rect(0, 0, 400, 24));
        }
        List<Airports.Port> ports = new(); float portsAt;
    }
}
