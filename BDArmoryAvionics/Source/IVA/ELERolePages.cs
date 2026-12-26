using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

using BDArmory.Control;
using BDArmory.Weapons;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Crew station screens for RasterPropMonitor: one prop per job (ELE_RPM_DRIVER, _COMMANDER, _GUNNER, _PILOT, _LOADMASTER).
    /// Seven keys along the bottom pick the page, seven along the top act at once whatever page is up, and the side keys work the page.
    /// </summary>
    public partial class ELERPMPages
    {
        [KSPField] public string role = "";

        class Job { public string title; public string[] pages, keys, names; }
        static readonly Dictionary<string, Job> jobs = new()
        {
            ["DRIVER"] = new Job { title = "DRIVER", pages = new[] { "DRIVE", "CAM", "MAP", "ENG", "SYS" }, names = new[] { "DRIVE", "VIEW", "MAP", "ENGN", "DAMG" }, keys = new[] { "engine:ENG", "brake:BRK", "light:LAMP", "sas:SAS", "horn:HORN", "smoke:SMK", "hatchD:HATCH" } },
            ["COMMANDER"] = new Job { title = "COMMANDER", pages = new[] { "SIT", "C2", "SIGHT", "WPN", "LOAD", "SYS" }, names = new[] { "SITU", "WARN", "SIGHT", "WPNS", "LOADR", "DAMG" }, keys = new[] { "radar:RADAR", "lock:LOCK", "drop:DROP", "guard:GRD", "smoke:SMOKE", "rear:REAR", "hatchC:HATCH" } },
            ["GUNNER"] = new Job { title = "GUNNER", pages = new[] { "SIGHT", "WPN", "LOAD", "SIT", "SYS" }, names = new[] { "SIGHT", "WPNS", "LOADR", "SITU", "DAMG" }, keys = new[] { "guns:GUN", "coax:COAX", "missile:MISSL", "round:AMMO", "lock:LOCK", "stow:SAFE", "hatchG:HATCH" } },
            ["PILOT"] = new Job { title = "PILOT", pages = new[] { "FLY", "CAM", "SIT", "C2", "WPN", "ENG", "AP" }, names = new[] { "FLY", "VIEW", "SITU", "WARN", "WEAPN", "ENGN", "AUTO" }, keys = new[] { "gear:GEAR", "brake:BRK", "light:LAMP", "sas:SAS", "rcs:RCS", "radar:RDR", "guard:GUARD" } },
            ["LOADMASTER"] = new Job { title = "LOADMASTER", pages = new[] { "CAM", "SYS", "ENG", "MAP", "C2" }, names = new[] { "VIEW", "DAMG", "ENGN", "MAP", "WARN" }, keys = new[] { "ag1:RAMP", "ag2:TIE", "ag3:FREE", "ag4:FLAP", "ag5:REV", "light:LAMP", "brake:BRAKE" } },
        };
        static readonly int[] keyCol = { 1, 7, 12, 18, 23, 29, 34 };
        Job Me => jobs.TryGetValue(role, out var j) ? j : null;

        // ---------------- frame: key names top and bottom, 18 lines between ----------------
        string Framed(string body)
        {
            var j = Me; var sb = new StringBuilder(); int at = 0;
            for (int i = 0; i < 7; i++) { var k = Key(i); sb.Append(' ', Mathf.Max(0, keyCol[i] - at)).Append(k.on ? A : W).Append(k.label); at = keyCol[i] + k.label.Length; }
            sb.Append('\n'); var lines = body.Split('\n');
            for (int i = 0; i < 18; i++) sb.Append(i < lines.Length ? lines[i] : "").Append('\n');
            at = 0; for (int i = 0; i < j.pages.Length; i++) { sb.Append(' ', Mathf.Max(0, keyCol[i] - at)).Append(j.pages[i] == page ? A : W).Append(j.names[i]); at = keyCol[i] + j.names[i].Length; }
            return sb.ToString();
        }

        (string act, string label, bool on) Key(int i) { var p = Me.keys[i].Split(':'); return (p[0], p[1], IsOn(p[0])); }

        InternalELETruck desk; bool looked;
        InternalELETruck Desk { get { if (!looked) { looked = true; desk = internalModel != null ? internalModel.GetComponentInChildren<InternalELETruck>(true) : null; } return desk; } }
        static readonly Dictionary<string, KSPActionGroup> groups = new()
        {
            ["gear"] = KSPActionGroup.Gear, ["rcs"] = KSPActionGroup.RCS, ["brake"] = KSPActionGroup.Brakes, ["light"] = KSPActionGroup.Light, ["sas"] = KSPActionGroup.SAS,
            ["ag1"] = KSPActionGroup.Custom01, ["ag2"] = KSPActionGroup.Custom02, ["ag3"] = KSPActionGroup.Custom03, ["ag4"] = KSPActionGroup.Custom04, ["ag5"] = KSPActionGroup.Custom05,
        };

        bool IsOn(string act)
        {
            if (vessel == null) return false;
            if (groups.TryGetValue(act, out var g)) return vessel.ActionGroups[g];
            if (act == "guard") { var wm = WM; return wm != null && wm.guardMode; }
            if (act == "radar") return vessel.FindPartModulesImplementing<BDArmory.Radar.ModuleRadar>().Any(r => r.radarEnabled);
            return Desk != null && Desk.On(act);
        }

        /// <summary>A key along the top; public so it can be tested.</summary>
        public void Soft(int i)
        {
            var act = Key(i).act;
            if (groups.TryGetValue(act, out var g)) { vessel.ActionGroups.ToggleGroup(g); return; }
            if (act == "round") { NextRound(); return; }
            if (Desk != null) { Desk.Press(act); return; }
            if (act == "guard") { if (WM != null) WM.ToggleGuardMode(); }
            else if (act == "radar") { bool off = IsOn("radar"); foreach (var r in vessel.FindPartModulesImplementing<BDArmory.Radar.ModuleRadar>()) if (off) r.DisableRadar(); else r.EnableRadar(); }
            else Flash("NOT FITTED");
        }

        MissileFire WM => vessel.FindPartModuleImplementing<MissileFire>();
        ModuleWeapon Gun => WM?.selectedWeapon?.GetWeaponModule() as ModuleWeapon;

        void NextRound()
        {
            var g = Gun; if (g == null || g.ammoList == null || g.ammoList.Count < 2) { Flash("ONE ROUND TYPE"); return; }
            foreach (var x in vessel.FindPartModulesImplementing<ModuleWeapon>()) if (x.WeaponName == g.WeaponName) { x.AmmoTypeNum = x.AmmoTypeNum % x.ammoList.Count + 1; x.SetupAmmo(null, null); }
            Flash("ROUND " + g.currentType);
        }

        // ---------------- pages ----------------
        bool RoleText(StringBuilder sb)
        {
            switch (page)
            {
                case "DRIVE": Drive(sb); return true;
                case "FLY": Fly(sb); return true;
                case "SIGHT": Sight(sb); return true;
                case "LOAD": Load(sb); return true;
                case "SIT": case "MAP": Situation(sb); return true;
                default: return false;
            }
        }
        static string At(int col, string s, int len) => new string(' ', Mathf.Max(0, col - len)) + s;

        float Heading() { var up = vessel.upAxis; var f = Vector3.ProjectOnPlane(Ahead(), up); return Mathf.Repeat(Vector3.SignedAngle(Vector3.ProjectOnPlane(vessel.mainBody.transform.up, up), f, up), 360f); }
        /// <summary>The hull, even from the turret, where KSP takes the turret as the reference.</summary>
        Transform Frame0 { get { var t = vessel.FindPartModuleImplementing<ModuleELETracks>()?.transform; if (t == null) t = vessel.FindPartModuleImplementing<ModuleELETruck>()?.transform; return t != null ? t : vessel.ReferenceTransform; } }
        Vector3 Ahead() { Vector3 up = vessel.upAxis, f = Frame0.up; return Mathf.Abs(Vector3.Dot(f, up)) > .8f ? -Frame0.forward : f; }
        float Pitch() => 90f - Vector3.Angle(Ahead(), vessel.upAxis);
        float Roll() { var f = Ahead(); return Vector3.SignedAngle(Vector3.ProjectOnPlane(vessel.upAxis, f), -Frame0.forward, f); }
        float Share(string res) { var d = PartResourceLibrary.Instance.GetDefinition(res); if (d == null) return 0; vessel.GetConnectedResourceTotals(d.id, out double a, out double m); return m > 0 ? (float)(a / m) : 0; }
        ModuleELETank Tank => vessel.FindPartModuleImplementing<ModuleELETank>();
        BDArmory.WeaponMounts.ModuleTurret Mount { get { foreach (var g in vessel.FindPartModulesImplementing<ModuleWeapon>()) if (g.turret != null && g.turret.yawTransform != null) return g.turret; return null; } }

        /// <summary>Where the gun points, in degrees right of the bow.</summary>
        bool GunBearing(out float deg)
        {
            deg = 0; var t = Mount; if (t == null) return false;
            Vector3 up = vessel.upAxis; deg = Vector3.SignedAngle(Vector3.ProjectOnPlane(Ahead(), up), Vector3.ProjectOnPlane(t.yawTransform.forward, up), up); return true;
        }

        void Drive(StringBuilder sb)
        {
            var truck = vessel.FindPartModuleImplementing<ModuleELETruck>(); float f = Share("LiquidFuel"), e = Share("ElectricCharge");
            string gear = vessel.ActionGroups[KSPActionGroup.Brakes] ? R + "BRAKES ON" : Vector3.Dot(vessel.srf_velocity, Ahead()) < -.3f ? A + "REVERSE" : vessel.srfSpeed < .3 ? D + "STOPPED" : G + "FORWARD";
            sb.Append($"\n\n\n\n\n\n\n                   {D}km/h   {gear}\n\n");
            sb.Append($"{(truck == null || truck.running ? G + "ENGINE RUNNING" : A + "ENGINE OFF")}\n\n");
            sb.Append($"{(f < .2f ? A : G)}FUEL  {W}{f * 100,3:F0}%\n\n{(e < .2f ? A : G)}POWER {W}{e * 100,3:F0}%\n\n");
            sb.Append($"{G}SLOPE {W}{Pitch(),3:F0}{D} up  {G}LEAN {W}{Roll(),3:F0}\n");
            if (GunBearing(out float b)) sb.Append(Mathf.Abs(b) < 3 ? $"{G}GUN AHEAD" : $"{A}GUN {Mathf.Abs(b):F0} {(b > 0 ? "RIGHT" : "LEFT")}{(Mathf.Abs(b) > 20 && Mathf.Abs(b) < 160 ? "  OVER THE SIDE" : "")}");
        }

        void Fly(StringBuilder sb)
        {
            sb.Append($"\n\n\n{G}SPD {W}{vessel.srfSpeed,5:F0}{D} m/s         {G}ALT {W}{vessel.altitude,6:F0}{D} m\n{G}MACH{W}{vessel.mach,5:F2}             {G}AGL {W}{vessel.radarAltitude,6:F0}{D} m\n");
            sb.Append("\n\n\n\n\n\n\n\n\n\n");
            sb.Append($"{G}CLIMB {W}{vessel.verticalSpeed,5:F0}{D} m/s     {G}THR {W}{vessel.ctrlState.mainThrottle * 100,3:F0}%\n{G}G {W}{vessel.geeForce,4:F1}   {G}FUEL {W}{Share("LiquidFuel") * 100:F0}%");
        }

        float laser = -1, laserAt;
        /// <summary>The gunner's sight: the targeting camera if there is one, otherwise the gun itself.</summary>
        bool Eye(out CamFeed.Source s)
        {
            s = default; var l = CamFeed.Sources(vessel);
            foreach (var x in l) if (x.t.root == vessel.transform.root && x.name.IndexOf("turret", StringComparison.OrdinalIgnoreCase) >= 0 || l.Count == 1) { s = x; return true; }
            if (l.Count > 0) { s = l[0]; return true; }
            var g = Gun ?? vessel.FindPartModuleImplementing<ModuleWeapon>(); if (g == null || g.fireTransforms == null || g.fireTransforms.Length == 0) return false;
            s = new CamFeed.Source { name = "GUN", t = g.fireTransforms[0], fwd = Vector3.forward, up = Vector3.up }; return true;
        }

        void Sight(StringBuilder sb)
        {
            var wm = WM; var g = Gun; var st = S; var t = Tank;
            if (Time.time > laserAt && Eye(out var s))
            {
                laserAt = Time.time + .25f; laser = -1; var fwd = s.t.TransformDirection(s.fwd);
                foreach (var h in Physics.RaycastAll(s.t.TransformPoint(s.pos) + fwd * .3f, fwd, 8000f, (1 << 0) | (1 << 15) | (1 << 19), QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) { var p = h.collider.GetComponentInParent<Part>(); if (p == null || p.vessel != vessel) { laser = h.distance; break; } }
            }
            string ready = t != null && t.Main == g && g != null && t.Loading >= 0 ? A + "LOADING" : g != null && (g.isOverheated || g.isReloading) ? A + "WAIT" : g != null ? G + "READY" : D + "SAFE";
            sb.Append($"{G}{(wm == null ? "NO WEAPONS" : wm.selectedWeapon == null ? "NO WEAPON PICKED" : wm.selectedWeaponString)}   {ready}{(wm != null && wm.guardMode ? A + "   GUARD" : "")}\n");
            sb.Append(g != null ? $"{D}{g.currentType}  {W}{g.ammoCount:F0} left\n" : "\n");
            sb.Append("\n\n\n\n\n\n\n\n\n\n\n\n");
            var c = AvionicsContacts.Selected; sb.Append(c != null ? $"{(c.radarLocked ? A + "LOCK " : D + "TGT  ")}{W}{c.name} {c.range / 1000:F1} km\n" : "\n");
            sb.Append($"{G}RANGE {W}{(laser > 0 ? laser.ToString("F0") + " m" : "----")}   {G}ZOOM {W}x{60f / st.fov:0.#}\n");
            sb.Append($"{D}UP/DN zoom  IJKL aim  ENT next target");
        }

        void Load(StringBuilder sb)
        {
            var t = Tank; if (t == null) { Wpn(sb); return; }
            var g = t.Main; float l = t.Loading; string step = l < 0 ? G + "GUN LOADED" : A + (l < .9f ? "CASE OUT" : l < 1.6f ? "NEXT ROUND" : l < 3.3f ? "RAMMING" : l < 4.2f ? "BREECH CLOSING" : "RETURNING");
            sb.Append($"{G}AUTOLOADER   {step}\n{D}round {W}{g?.currentType}\n\n\n\n\n\n\n\n\n\n\n\n\n");
            sb.Append($"{G}IN THE LOADER {W}{Mathf.Min(16, t.Rounds)}   {G}ABOARD {W}{t.Rounds}\n");
            var x = vessel.FindPartModulesImplementing<ModuleWeapon>().FirstOrDefault(w => w != g); if (x != null) sb.Append($"{G}{x.shortName} {W}{x.part.Resources[x.ammoName]?.amount:F0}\n"); else sb.Append("\n");
            sb.Append($"{D}ENT run loader   RIGHT round type");
        }

        void Situation(StringBuilder sb)
        {
            var list = InRange(); bool map = page == "MAP";
            sb.Append($"{G}{(map ? "MAP" : "SITUATION")}  {W}{S.range / 1000:0.#} km   {list.Count(c => c.iff == IFF.Hostile)}{D} hostile  {W}{list.Count(c => c.iff == IFF.Friendly)}{D} friendly\n");
            var c0 = AvionicsContacts.Selected; if (!map && c0 != null) sb.Append($"{A}{c0.name}  {c0.IFFString}  {c0.range / 1000:F1} km{(c0.radarLocked ? "  LOCK" : "")}\n"); else sb.Append(map ? $"{D}{vessel.latitude:F3}  {vessel.longitude:F3}  {W}{Landed()}\n" : $"{D}nothing selected\n");
            sb.Append("\n\n\n\n\n\n\n\n\n\n\n\n\n\n"); sb.Append(map ? $"{D}UP/DN range" : $"{D}UP/DN range  ENT next  RIGHT lock");
        }
        string Landed() => string.IsNullOrEmpty(vessel.landedAt) ? vessel.SituationString : Vessel.GetLandedAtString(vessel.landedAt);

        /// <summary>Side keys on the role pages; true when handled.</summary>
        bool RoleKey(int id)
        {
            var st = S;
            if (id >= 9) { if (id < 16) Soft(id - 9); return true; }
            switch (page)
            {
                case "DRIVE": case "FLY": return true;
                case "SIGHT":
                    if (id == 0) st.fov = Mathf.Max(1f, st.fov / 1.6f); else if (id == 1) st.fov = Mathf.Min(60f, st.fov * 1.6f); else if (id == 4) st.fov = 40f; else if (id == 2) AvionicsContacts.Cycle(1); else if (id == 5) NextRound();
                    return true;
                case "LOAD": if (id == 2) Tank?.Demo(); else if (id == 5) NextRound(); return true;
                case "SIT": case "MAP":
                    if (id == 0) st.range = Mathf.Max(1250f, st.range / 2); else if (id == 1) st.range = Mathf.Min(320000f, st.range * 2); else if (page == "MAP") return true;
                    else if (id == 2) AvionicsContacts.Cycle(1); else if (id == 5) { if (AvionicsContacts.Selected is Contact c) AvionicsContacts.Lock(c); } else if (id == 3) Desk?.Press("drop");
                    return true;
                default: return false;
            }
        }

        // ---------------- pictures, in a 640 by 640 frame with y down ----------------
        static readonly Color cG = new(.25f, 1f, .4f), cD = new(.08f, .36f, .16f), cA = new(1f, .72f, .2f), cR = new(1f, .28f, .2f), cW = new(.85f, .95f, 1f), cP = new(.03f, .09f, .06f);

        bool RolePicture(RenderTexture rt)
        {
            if (page == "SIGHT")
            {
                if (!Eye(out var s)) return false;
                CamFeed.Render(s, S.fov, rt); Start(rt, false); Reticle(s); Stop(); return true;
            }
            if (page == "CAM")
            {
                var src = CamFeed.Sources(vessel); if (src.Count == 0) return false;
                var st = S; st.cam = (st.cam % src.Count + src.Count) % src.Count; CamFeed.Render(src[st.cam], st.fov, rt); Start(rt, false); Bars(); Stop(); return true;
            }
            Start(rt, true); Bars();
            switch (page) { case "DRIVE": DrawDrive(); break; case "FLY": DrawFly(); break; case "LOAD": DrawLoad(); break; case "SIT": case "MAP": DrawScope(); break; }
            Stop(); return true;
        }

        static RenderTexture before;
        static void Start(RenderTexture rt, bool clear) { before = RenderTexture.active; Begin(rt, clear); GL.LoadPixelMatrix(0, 640, 640, 0); }
        static void Stop() { GL.PopMatrix(); RenderTexture.active = before; }
        static void Box(float x, float y, float w, float h, Color c) { GL.Begin(GL.QUADS); GL.Color(c); GL.Vertex3(x, y, 0); GL.Vertex3(x + w, y, 0); GL.Vertex3(x + w, y + h, 0); GL.Vertex3(x, y + h, 0); GL.End(); }
        static void Stroke(float x0, float y0, float x1, float y1, float w, Color c)
        {
            var d = new Vector2(x1 - x0, y1 - y0); if (d.sqrMagnitude < 1e-4f) return; d = d.normalized * w / 2; GL.Begin(GL.QUADS); GL.Color(c);
            GL.Vertex3(x0 - d.y, y0 + d.x, 0); GL.Vertex3(x1 - d.y, y1 + d.x, 0); GL.Vertex3(x1 + d.y, y1 - d.x, 0); GL.Vertex3(x0 + d.y, y0 - d.x, 0); GL.End();
        }
        static Vector2 Dir(float deg) => new(Mathf.Sin(deg * Mathf.Deg2Rad), -Mathf.Cos(deg * Mathf.Deg2Rad));      // 0 is up, clockwise
        static void Arc(float x, float y, float r, float a, float b, float w, Color c) { int n = Mathf.Max(2, (int)(Mathf.Abs(b - a) / 6)); for (int i = 0; i < n; i++) { var p = Dir(Mathf.Lerp(a, b, i / (float)n)) * r; var q = Dir(Mathf.Lerp(a, b, (i + 1f) / n)) * r; Stroke(x + p.x, y + p.y, x + q.x, y + q.y, w, c); } }
        static void Frame(float x, float y, float w, float h, float t, Color c) { Box(x, y, w, t, c); Box(x, y + h - t, w, t, c); Box(x, y, t, h, c); Box(x + w - t, y, t, h, c); }
        static void Gauge(float x, float y, float w, float h, float k, Color c) { Box(x, y, w, h, cP); Box(x + 3, y + 3, (w - 6) * Mathf.Clamp01(k), h - 6, c); Frame(x, y, w, h, 2, cD); }
        static readonly int[] segs = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F };
        static void Digits(string s, float x, float y, float h, Color c)
        {
            float w = h * .55f, t = h * .13f;
            foreach (char ch in s)
            {
                if (ch >= '0' && ch <= '9')
                {
                    int m = segs[ch - '0'], half = 0; float u = h / 2;
                    if ((m & 1) != 0) Box(x + t, y, w - 2 * t, t, c); if ((m & 2) != 0) Box(x + w - t, y + t / 2, t, u - t / 2 + half, c); if ((m & 4) != 0) Box(x + w - t, y + u, t, u - t / 2, c);
                    if ((m & 8) != 0) Box(x + t, y + h - t, w - 2 * t, t, c); if ((m & 16) != 0) Box(x, y + u, t, u - t / 2, c); if ((m & 32) != 0) Box(x, y + t / 2, t, u - t / 2, c); if ((m & 64) != 0) Box(x + t, y + u - t / 2, w - 2 * t, t, c);
                }
                else if (ch == '-') Box(x + t, y + h / 2 - t / 2, w - 2 * t, t, c);
                x += w * 1.35f;
            }
        }
        static float Wide(string s, float h) => s.Length * h * .55f * 1.35f - h * .19f;

        /// <summary>Bands behind the key names, lit where a switch is on.</summary>
        void Bars()
        {
            Box(0, 0, 640, 32, new Color(.02f, .05f, .04f, 1)); Box(0, 608, 640, 32, new Color(.02f, .05f, .04f, 1)); Box(0, 32, 640, 2, cD); Box(0, 606, 640, 2, cD);
            for (int i = 0; i < 7; i++) { var k = Key(i); if (k.on) Box(keyCol[i] * 16 - 6, 2, k.label.Length * 16 + 12, 28, new Color(.42f, .26f, .02f)); }
            var j = Me; int p = Array.IndexOf(j.pages, page); if (p >= 0) Box(keyCol[p] * 16 - 6, 610, j.names[p].Length * 16 + 12, 28, new Color(.42f, .26f, .02f));
        }

        void Tape(float y)
        {
            float h = Heading(); Box(120, y, 400, 34, cP);
            for (int a = Mathf.CeilToInt((h - 45) / 5) * 5; a <= h + 45; a += 5) { float x = 320 + (a - h) * 4.4f; bool ten = a % 30 == 0; Stroke(x, y + 34, x, y + (ten ? 14 : 24), 2, ten ? cG : cD); if (Mathf.Repeat(a, 90) < .1f) Box(x - 5, y + 3, 10, 9, Mathf.Repeat(a, 360) < .1f ? cR : cG); }
            Stroke(320, y + 36, 312, y + 46, 3, cW); Stroke(320, y + 36, 328, y + 46, 3, cW); string s = Mathf.RoundToInt(h) % 360 + ""; s = s.PadLeft(3, '0'); Box(286, y - 1, 68, 36, Color.black); Digits(s, 320 - Wide(s, 26) / 2, y + 4, 26, cW);
        }

        void DrawDrive()
        {
            // speed dial
            float kmh = (float)vessel.srfSpeed * 3.6f, x = 320, y = 208, r = 128, top = 90; Arc(x, y, r, -120, 120, 4, cD); Arc(x, y, r - 10, -120, -120 + 240 * Mathf.Clamp01(kmh / top), 12, kmh > 75 ? cA : cG);
            for (int k = 0; k <= 9; k++) { var d = Dir(-120 + 240f * k / 9); Stroke(x + d.x * (r + 4), y + d.y * (r + 4), x + d.x * (r + (k % 3 == 0 ? 18 : 11)), y + d.y * (r + (k % 3 == 0 ? 18 : 11)), 3, cG); }
            string s = kmh.ToString("F0"); Digits(s, x - Wide(s, 76) / 2, y - 50, 76, cW);
            // fuel and power
            float f = Share("LiquidFuel"), e = Share("ElectricCharge"); Gauge(176, 390, 150, 22, f, f < .2f ? cA : cG); Gauge(176, 454, 150, 22, e, e < .2f ? cA : cG);
            // plan view: hull, tracks or wheels, gun
            x = 500; y = 440; Box(x - 44, y - 78, 88, 156, cP); Frame(x - 44, y - 78, 88, 156, 3, cG); Stroke(x - 30, y - 78, x, y - 92, 3, cG); Stroke(x + 30, y - 78, x, y - 92, 3, cG);
            for (int k = -3; k <= 3; k++) { Box(x - 58, y + k * 22 - 8, 12, 16, cD); Box(x + 46, y + k * 22 - 8, 12, 16, cD); }
            if (GunBearing(out float b)) { bool side = Mathf.Abs(b) > 20 && Mathf.Abs(b) < 160; var d = Dir(b); Arc(x, y + 6, 27, 0, 360, 4, side ? cA : cG); Stroke(x + d.x * 27, y + 6 + d.y * 27, x + d.x * 104, y + 6 + d.y * 104, 7, side ? cA : cG); }
        }

        void DrawFly()
        {
            float p = Pitch(), a = Roll(), x = 320, y = 330, r = 150; var u = Dir(-a); var v = new Vector2(-u.y, u.x);
            for (float h = -r; h < r; h += 4) { float half = Mathf.Sqrt(r * r - h * h); Box(x - half, y + h, half * 2, 4, new Color(.05f, .16f, .30f)); }
            // ground below the horizon line
            float off = -p * 4f; for (float h = -r; h < r; h += 4) { float half = Mathf.Sqrt(r * r - h * h); for (float q = -half; q < half; q += 8) if (q * u.x + h * u.y < off) Box(x + q, y + h, Mathf.Min(8, half - q), 4, new Color(.20f, .13f, .05f)); }
            for (int k = -90; k <= 90; k += 10) { float d = (k - p) * 4f; if (Mathf.Abs(d) > r - 20) continue; float w = k == 0 ? 120 : k % 20 == 0 ? 50 : 28; var c = new Vector2(x, y) + u * d; Stroke(c.x - v.x * w, c.y - v.y * w, c.x + v.x * w, c.y + v.y * w, k == 0 ? 4 : 2, k == 0 ? cW : cG); }
            Arc(x, y, r, 0, 360, 4, cD); Stroke(x - 60, y, x - 20, y, 5, cA); Stroke(x + 20, y, x + 60, y, 5, cA); Box(x - 4, y - 4, 8, 8, cA); Stroke(x, y - r - 2, x, y - r + 16, 4, cA); Tape(44);
        }

        void Reticle(CamFeed.Source s)
        {
            Bars(); float f = 320f / Mathf.Tan(S.fov * .5f * Mathf.Deg2Rad); var q = Quaternion.LookRotation(s.t.TransformDirection(s.fwd), s.t.TransformDirection(s.up)); var eye = s.t.TransformPoint(s.pos);
            Vector2 On(Vector3 w, out bool ok) { var l = Quaternion.Inverse(q) * (w - eye); ok = l.z > 1; return ok ? new Vector2(320 + l.x / l.z * f, 320 - l.y / l.z * f) : Vector2.zero; }
            Stroke(180, 320, 296, 320, 3, cG); Stroke(344, 320, 460, 320, 3, cG); Stroke(320, 230, 320, 300, 3, cG); Stroke(320, 340, 320, 430, 3, cG); for (int k = 1; k <= 3; k++) Stroke(320 - 24 + k * 5, 340 + k * 24, 320 + 24 - k * 5, 340 + k * 24, 2, cG);
            Frame(150, 180, 340, 280, 1.5f, new Color(.25f, 1f, .4f, .35f));
            // where the gun itself is pointing
            var g = Gun; if (g != null && g.fireTransforms != null && g.fireTransforms.Length > 0) { var ft = g.fireTransforms[0]; var p = On(ft.position + ft.forward * (laser > 0 ? laser : 2000f), out bool ok); if (ok && p.x > 20 && p.x < 620 && p.y > 50 && p.y < 590) Arc(p.x, p.y, 13, 0, 360, 4, cA); }
            foreach (var c in AvionicsContacts.Contacts) { if (c.vessel == vessel) continue; var p = On(c.position, out bool ok); if (!ok || p.x < 20 || p.x > 620 || p.y < 100 || p.y > 500) continue; float w = c.Key == AvionicsContacts.SelectedKey ? 22 : 13; Frame(p.x - w, p.y - w, 2 * w, 2 * w, 2.5f, c.iff == IFF.Friendly ? cG : c.iff == IFF.Hostile ? cR : cA); }
            // turret on the hull
            if (GunBearing(out float b)) { Frame(560, 118, 34, 58, 2.5f, cG); var d = Dir(b); Stroke(577, 147, 577 + d.x * 46, 147 + d.y * 46, 4, cA); }
        }

        void DrawLoad()
        {
            var t = Tank; if (t == null) return; float l = t.Loading; int left = Mathf.Min(16, t.Rounds), moved = 0;
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * 640f, x, y; int k = i;        // a flat loop of sixteen places, seen from behind
                if (k < 7) { x = 180 + k * 46; y = 300; } else if (k == 7) { x = 506; y = 252; } else if (k < 15) { x = 456 - (k - 8) * 46; y = 204; } else { x = 130; y = 252; }
                int order = (int)Mathf.Repeat(3 - k + moved, 16); bool full = order < left - (l >= 1.7f ? 0 : 0); bool next = k == 3;
                Arc(x, y, 18, 0, 360, next ? 5 : 3, next ? cA : cD); if (full && !(next && l > 1.7f && l < 5f)) Arc(x, y, 8, 0, 360, 12, next ? cA : cG);
            }
            // breech and rammer from the side
            float ram = l < 0 ? 0 : l < 1.7f ? 0 : l < 3.2f ? (l - 1.7f) / 1.5f : Mathf.Clamp01(1 - (l - 3.25f) * 2); bool open = l > .4f && l < 3.8f; Box(60, 392, 520, 4, cD); Frame(360, 356, 150, 34, 3, cG); Box(510, 364, 70, 18, cD); Box(346, open ? 384 : 352, 12, 42, open ? cA : cG);
            if (l >= 1.7f && l < 3.3f) { Box(110 + ram * 250, 364, 80, 18, cA); Box(140 + ram * 250, 360, 0, 0, cA); }
            Box(70, 368, 36 + (l >= 1.7f ? ram * 250 : 0), 10, cW); Gauge(60, 420, 520, 18, l < 0 ? 1 : l / 6f, l < 0 ? cG : cA);
        }

        void DrawScope()
        {
            float x = 320, y = 336, r = 214; for (int i = 1; i <= 4; i++) Arc(x, y, r * i / 4, 0, 360, i == 4 ? 3 : 1.5f, cD); Stroke(x, y - r, x, y + r, 1.5f, cD); Stroke(x - r, y, x + r, y, 1.5f, cD);
            Vector3 up = vessel.upAxis, fwd = Vector3.ProjectOnPlane(Ahead(), up).normalized, right = Vector3.Cross(up, fwd); float range = S.range;
            float h = Heading(); for (int a = 0; a < 360; a += 30) { var d = Dir(a - h); bool n = a == 0; Stroke(x + d.x * r, y + d.y * r, x + d.x * (r + (n ? 20 : 9)), y + d.y * (r + (n ? 20 : 9)), n ? 7 : 3, n ? cR : cG); }
            if (GunBearing(out float b)) { var e0 = Dir(b - 6) * r; var e1 = Dir(b + 6) * r; Stroke(x, y, x + e0.x, y + e0.y, 1.5f, cA); Stroke(x, y, x + e1.x, y + e1.y, 1.5f, cA); }
            Stroke(x, y - 14, x - 9, y + 10, 3, cW); Stroke(x, y - 14, x + 9, y + 10, 3, cW); Stroke(x - 9, y + 10, x + 9, y + 10, 3, cW);
            foreach (var c in InRange())
            {
                var d = c.position - (Vector3)vessel.CoM; float px = x + Vector3.Dot(d, right) / range * r, py = y - Vector3.Dot(d, fwd) / range * r; bool sel = c.Key == AvionicsContacts.SelectedKey; var k = c.iff == IFF.Friendly ? cG : c.iff == IFF.Hostile ? cR : cA; float s = sel ? 11 : 7;
                if (c.isMissile) { Stroke(px - s, py - s, px + s, py + s, 3, k); Stroke(px - s, py + s, px + s, py - s, 3, k); } else if (c.iff == IFF.Hostile) { Stroke(px, py - s * 1.3f, px + s * 1.3f, py, 3, k); Stroke(px + s * 1.3f, py, px, py + s * 1.3f, 3, k); Stroke(px, py + s * 1.3f, px - s * 1.3f, py, 3, k); Stroke(px - s * 1.3f, py, px, py - s * 1.3f, 3, k); } else Frame(px - s, py - s, 2 * s, 2 * s, 3, k);
                if (sel) Arc(px, py, 20, 0, 360, 2, cW);
            }
        }
    }
}
