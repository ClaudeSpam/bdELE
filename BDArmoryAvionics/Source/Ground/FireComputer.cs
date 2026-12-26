using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

using BDArmory.Control;
using BDArmory.Weapons;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Works out how to lay a howitzer or a rocket truck on a point it cannot see. It flies the round in small steps with the same sums the game uses for the real one
    /// (pull of the ground, air, the rocket's burn), in the upright plane through gun and target, and turns the barrel until the round comes down on the point.
    /// </summary>
    public static class Lay
    {
        public struct Answer { public bool ok; public float up, time, top; }
        public struct Round { public bool rocket; public float speed, drag, push, burn; }

        public static Round Of(ModuleWeapon g)
        {
            if (g.eWeaponType == ModuleWeapon.WeaponTypes.Rocket) return new Round { rocket = true, push = g.thrust / Mathf.Max(.001f, g.rocketMass), burn = g.thrustTime };
            var b = BDArmory.Bullets.BulletInfo.bullets[g.currentType]; return new Round { speed = b.bulletVelocity, drag = g.bulletDragType == BDArmory.Bullets.PooledBullet.BulletDragTypes.None ? 0 : b.bulletBallisticCoefficient };
        }

        /// <summary>Distance over ground at which the round comes down to the target's height, for one barrel angle.</summary>
        static float Reach(Round r, float up, double from, double to, CelestialBody b, float[] air, out float time, out float top)
        {
            float dt = r.rocket ? .02f : .05f; double R = b.Radius, x = 0, y = R + from, c = System.Math.Cos(up * Mathf.Deg2Rad), s = System.Math.Sin(up * Mathf.Deg2Rad), vx = r.speed * c, vy = r.speed * s, high = from, nose = up * Mathf.Deg2Rad; float t = 0; int step = 0, burnt = Mathf.FloorToInt(r.burn / .02f + .001f);
            for (; t < 400; t += dt)
            {
                bool lit = r.rocket && step++ < burnt; 
                double d = System.Math.Sqrt(x * x + y * y), g = b.gravParameter / (d * d), ax = -g * x / d, ay = -g * y / d, v = System.Math.Sqrt(vx * vx + vy * vy), h = d - R; if (h > high) high = h;
                // the motor pushes where the nose points, and the nose only slowly follows the flight path as the air takes hold of it
                if (lit) { ax += r.push * System.Math.Cos(nose); ay += r.push * System.Math.Sin(nose); if (v > 1e-3) { double way = System.Math.Atan2(vy, vx), most = System.Math.Min(1, 2.5 * air[Mathf.Clamp((int)(h / 250), 0, air.Length - 1)]) * .006 * v * v * dt * Mathf.Deg2Rad; nose += System.Math.Max(-most, System.Math.Min(most, way - nose)); } }
                if (r.drag > 0) { double k = .5 * air[Mathf.Clamp((int)(h / 250), 0, air.Length - 1)] * v / r.drag; ax -= k * vx; ay -= k * vy; }
                vx += ax * dt; vy += ay * dt; double nx = x + vx * dt, ny = y + vy * dt, nh = System.Math.Sqrt(nx * nx + ny * ny) - R;
                if (nh < to && nh < h) { double f = h <= to ? 0 : (h - to) / (h - nh); x += (nx - x) * f; y += (ny - y) * f; t += dt * (float)f; time = t; top = (float)high; return h < to && high < to ? -1 : (float)(System.Math.Atan2(x, y) * (R + to)); }
                x = nx; y = ny;
            }
            time = t; top = (float)high; return -1;
        }

        static float[] air; static CelestialBody airOf;
        /// <summary>One barrel angle for the point: the flat path when there is one and it is not asked to go high, otherwise the steep one.</summary>
        public static Answer Solve(Round r, Vector3d gun, Vector3d point, float minUp, float maxUp, bool high)
        {
            var b = FlightGlobals.currentMainBody; if (airOf != b || air == null) { airOf = b; air = new float[160]; for (int i = 0; i < air.Length; i++) air[i] = (float)FlightGlobals.getAtmDensity(FlightGlobals.getStaticPressure(i * 250.0, b), b.GetTemperature(i * 250.0), b); }
            double a0 = b.GetAltitude(gun), a1 = b.GetAltitude(point); float want = (float)(Vector3d.Angle(gun - b.position, point - b.position) * Mathf.Deg2Rad * (b.Radius + a1)); float F(float u, out float t, out float top) => Reach(r, u, a0, a1, b, air, out t, out top) - want;
            float best = minUp, far = float.MinValue; for (float u = minUp; u <= maxUp + .01f; u += 4) { float f = F(u, out _, out _); if (f > far) { far = f; best = u; } } if (far < 0) return default;
            float lo = high ? best : minUp, hi = high ? maxUp : best, fl = F(lo, out _, out _), fh = F(hi, out _, out _); if (fl * fh > 0) { if (high) return Solve(r, gun, point, minUp, maxUp, false); lo = best; hi = maxUp; fl = far; fh = F(hi, out _, out _); if (fl * fh > 0) return default; }
            for (int i = 0; i < 18; i++) { float m = (lo + hi) * .5f, f = F(m, out _, out _); if (f * fl > 0) { lo = m; fl = f; } else hi = m; }
            var ans = new Answer { ok = true, up = (lo + hi) * .5f }; F(ans.up, out ans.time, out ans.top); return ans;
        }
    }

    public enum Fires { One, Effect, Together, Shift }

    /// <summary>One gun's part in a fire order.</summary>
    public class GunJob
    {
        public ModuleWeapon gun; public MissileFire wm; public Vector3d at; public int left; public float open, done; public bool high, direct; public Lay.Answer ans; public string state = "getting ready", block = ""; public bool ready, fire, ended; public Vector3 dir; float solved = -9; int had = -1; float began = Time.time, shut; bool turned; float steady; Transform muzzle;
        public Vector3 Point { get { var b = FlightGlobals.currentMainBody; return b.GetWorldSurfacePosition(at.x, at.y, at.z); } }
        public Transform Muzzle => muzzle != null ? muzzle : muzzle = gun.rocketPod ? gun.part.FindModelTransform("rockets") : gun.fireTransforms[0];
        public int Stock { get { gun.vessel.GetConnectedResourceTotals(PartResourceLibrary.Instance.GetDefinition(gun.ammoName).id, out double n, out _); return (int)n; } }

        /// <summary>Called by the weapon itself each physics step, in place of its own aiming.</summary>
        public void Step()
        {
            fire = false; ready = false; if (ended) return; int n = Stock; if (had >= 0 && n < had) { left -= had - n; done = Time.time; } had = n; if (left <= 0) { End("rounds away"); return; } if (n <= 0) { End("no rounds left"); return; }
            // BDArmory pushes every rocket sideways at random, up to a degree and a half, whatever the ammunition says; these are spin steadied and fly truer
            if (gun.ammoName == "ELE240mmRocket") gun.thrustDeviation = .003f;
            var m = Muzzle; if (Time.time - solved > 1 || solved > Time.time) { solved = Time.time; ans = Lay.Solve(Lay.Of(gun), m.position, Point, direct ? gun.minPitch : Low(gun, Point), gun.maxPitch, high); } if (!ans.ok) { End("out of reach"); return; }
            Vector3 up = FlightGlobals.getUpAxis(m.position), flat = Vector3.ProjectOnPlane(Point - m.position, up).normalized; dir = Quaternion.AngleAxis(-ans.up, Vector3.Cross(up, flat)) * flat; gun.finalAimTarget = m.position + dir * 5000; gun.turret?.AimToTarget(gun.finalAimTarget);
            float off = Vector3.Angle(m.forward, dir), far = Mathf.Max(200, (Point - m.position).magnitude), tight = Mathf.Clamp(Mathf.Max(12, far * .005f) / far * Mathf.Sin(Mathf.Max(ans.up, 1.5f) * Mathf.Deg2Rad) * Mathf.Rad2Deg, .025f, .12f); if (gun.vessel.srfSpeed > .5f) { state = "halt to fire"; return; } if (off > (direct ? 1 : tight)) { state = $"laying, {off:0.0}° off"; if (Time.time - began > 45 && done < began) End("cannot point there"); steady = 0; return; }
            // the barrel comes in from one side: firing at the edge of the tolerance would put every round short or long, so let it finish its swing
            if (!direct && off > .008f && steady < .8f && Time.time > done + 1) { steady += Time.fixedDeltaTime; state = "settling"; return; }
            if (gun.pointingAtSelf && !direct) { shut += Time.fixedDeltaTime; state = "own hull in the way"; if (shut > 1) { shut = 0; if (turned) End("own hull in the way"); else { turned = true; high = true; solved = -9; began = Time.time; } } return; } shut = 0;
            ready = true; if (Time.time < open) { state = $"ready, fires in {open - Time.time:0} s"; return; } if (Friend()) { state = "check fire: own troops there"; return; } state = $"firing, {left} to go"; fire = true;
        }
        /// <summary>The lowest barrel for a computed shot. Rocket pods lie behind the cab and have to clear it.</summary>
        /// <summary>Lowest barrel worth using. Rockets leave right over the cab when firing ahead, so there they need more height; to the side or behind the way is clear.</summary>
        public static float Low(ModuleWeapon g, Vector3 at) { if (!g.rocketPod) return Mathf.Max(g.minPitch, 1); var v = g.vessel; bool ahead = Vector3.Angle(Vector3.ProjectOnPlane(v.ReferenceTransform.up, v.upAxis), Vector3.ProjectOnPlane(at - v.CoM, v.upAxis)) < 40; return Mathf.Max(g.minPitch, ahead ? 11.5f : 4); }
        bool Friend() { var p = Point; foreach (var v in FlightGlobals.VesselsLoaded) { if (v == gun.vessel || (v.CoM - p).sqrMagnitude > (direct ? 144 : 14400)) continue; var w = v.FindPartModuleImplementing<MissileFire>(); if (w != null && w.Team == wm.Team) return true; } return false; }
        public void End(string why) { if (ended) return; ended = true; fire = false; state = why; gun.aiControlled = false; gun.DisableWeapon(); gun.turret?.ReturnTurret(); }
    }

    /// <summary>
    /// The artillery computer: which gun shoots at what, how many rounds, and when. Rounds from guns at different distances can be made to land together,
    /// the fall of shot is watched and put right, and the guns may drive off after shooting.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class FireComputer : MonoBehaviour
    {
        public static readonly Dictionary<ModuleWeapon, GunJob> Jobs = new(); static readonly List<(GunJob j, float at)> move = new();
        void Start()
        {
            Jobs.Clear(); move.Clear();
            // every BDArmory rocket ends itself after ten seconds and the setting is not read from the config, so a long shot never arrived
            foreach (var n in new[] { "ELE240mm", "ELE240mmCluster" }) { var r = BDArmory.Bullets.RocketInfo.rockets?[n]; if (r != null && r.name == n) AccessTools.Property(typeof(BDArmory.Bullets.RocketInfo), "lifeTime").SetValue(r, 120f); }
        }
        public static ModuleWeapon Gun(Vessel v) => v == null ? null : v.FindPartModulesImplementing<ModuleWeapon>().Where(w => !w.shortName.StartsWith("Roof") && w.GetEngageRange() > 5000).OrderByDescending(w => w.GetEngageRange()).FirstOrDefault();
        public static Lay.Answer Check(ModuleWeapon g, Vector3 p, bool high) => Lay.Solve(Lay.Of(g), g.fireTransforms[0].position, p, GunJob.Low(g, p), g.maxPitch, high);

        /// <summary>Gives a fire order. Returns how many guns took it.</summary>
        public static int Order(IEnumerable<Vessel> guns, Vector3 p, Fires kind, int rounds, bool high, bool leave = false)
        {
            var b = FlightGlobals.currentMainBody; b.GetLatLonAlt(p, out double la, out double lo, out double al); var l = new List<GunJob>();
            foreach (var v in guns) { var g = Gun(v); var w = v.FindPartModuleImplementing<MissileFire>(); if (g == null || w == null) continue; var a = Check(g, p, high); if (!a.ok) continue; Stop(g); if (w.guardMode) w.ToggleGuardMode(); g.EnableWeapon(); g.aiControlled = true; var j = new GunJob { gun = g, wm = w, at = new Vector3d(la, lo, al), high = high, ans = a, left = Mathf.Max(1, kind == Fires.One ? 1 : rounds) }; Jobs[g] = j; l.Add(j); if (leave) move.Add((j, 0)); }
            if (kind == Fires.Together && l.Count > 0) { float slow = l.Max(j => j.ans.time) + 14; foreach (var j in l) j.open = Time.time + slow - j.ans.time; } return l.Count;
        }
        /// <summary>A squad keeps heads down at a place: its machine gun and rifles fire there, whether or not they see anybody.</summary>
        public static int Suppress(ModuleELESquad q, Vector3 p, int rounds)
        {
            var b = FlightGlobals.currentMainBody; b.GetLatLonAlt(p + (Vector3)q.vessel.upAxis * .5f, out double la, out double lo, out double al); int n = 0;
            foreach (var g in q.part.FindModulesImplementing<ModuleWeapon>()) { if (g.eWeaponType != ModuleWeapon.WeaponTypes.Ballistic) continue; Stop(g); g.EnableWeapon(); g.aiControlled = true; Jobs[g] = new GunJob { gun = g, wm = q.WM, at = new Vector3d(la, lo, al), direct = true, left = rounds }; n++; } return n;
        }
        public static void Stop(ModuleWeapon g) { if (Jobs.TryGetValue(g, out var j)) { j.End("stopped"); Jobs.Remove(g); } }
        /// <summary>Moves the point of every gun still shooting there, in metres north and east.</summary>
        public static void Adjust(float north, float east) { var b = FlightGlobals.currentMainBody; foreach (var j in Jobs.Values) { if (j.ended) continue; var p = j.Point; Vector3 up = FlightGlobals.getUpAxis(p), n = Soldier.North(up); p += n * north + Vector3.Cross(up, n) * east; b.GetLatLonAlt(p, out double la, out double lo, out _); j.at = new Vector3d(la, lo, System.Math.Max(0, b.TerrainAltitude(la, lo))); } }

        void FixedUpdate()
        {
            foreach (var kv in Jobs) if (kv.Key is ModuleWeapon g && kv.Value is GunJob j && g != null && !j.ended) { g.aiControlled = true; if (g.weaponState != ModuleWeapon.WeaponStates.Enabled) { if (g.weaponState != ModuleWeapon.WeaponStates.PoweringUp) g.EnableWeapon(); j.state = $"gun {g.weaponState}".ToLower(); } }
            foreach (var g in Jobs.Keys.Where(k => k == null || k.vessel == null || Jobs[k].ended && Time.time - Jobs[k].done > 20).ToList()) Jobs.Remove(g);
            for (int i = move.Count - 1; i >= 0; i--) { var (j, at) = move[i]; if (j.gun == null || j.gun.vessel == null) { move.RemoveAt(i); continue; } if (!j.ended) continue; if (at == 0) { move[i] = (j, Time.time + 2); continue; } if (Time.time < at) continue; move.RemoveAt(i); if (j.state != "rounds away") continue; var u = GroundForce.Of(j.gun.vessel); if (u == null) continue; var up = u.v.upAxis; u.Move(u.At + Quaternion.AngleAxis(Random.Range(-40f, 40f), up) * Vector3.ProjectOnPlane(u.At - j.Point, up).normalized * 350); }
        }
    }

    /// <summary>While a fire order runs the weapon leaves its aiming and its trigger to the computer.</summary>
    [HarmonyPatch(typeof(ModuleWeapon))]
    static class FireComputerHooks
    {
        [HarmonyPatch("Aim"), HarmonyPrefix] static bool Aim(ModuleWeapon __instance) { if (FireComputer.Jobs.Count == 0 || !FireComputer.Jobs.TryGetValue(__instance, out var j) || j.ended) return true; j.Step(); return false; }
        /// <summary>A pod is judged from the tubes its rockets leave by, not from its hinge behind the cab.</summary>
        [HarmonyPatch("CheckWeaponSafety"), HarmonyPostfix] static void Tubes(ModuleWeapon __instance)
        {
            if (!__instance.rocketPod || !__instance.pointingAtSelf || !FireComputer.Jobs.TryGetValue(__instance, out var j) || j.ended) return; var m = j.Muzzle; if (m == null || m.childCount == 0) return;
            for (int i = 0; i < m.childCount; i++) { var c = m.GetChild(i); if (Physics.Raycast(c.position, m.forward, out var h, 60, 76185601) && h.collider.GetComponentInParent<Part>() is Part p && p.vessel == __instance.vessel) { j.block = $"{h.collider.name} {h.distance:0.0} m ahead of tube {i}"; return; } }
            __instance.pointingAtSelf = false;
        }
        [HarmonyPatch("CheckFinalFire"), HarmonyPostfix] static void Fire(ModuleWeapon __instance, ref bool ___finalFire, bool ___pointingAtSelf) { if (FireComputer.Jobs.Count == 0 || !FireComputer.Jobs.TryGetValue(__instance, out var j) || j.ended) return; ___finalFire = j.fire && !___pointingAtSelf && !__instance.isReloading && !__instance.isOverheated; }
    }
}
