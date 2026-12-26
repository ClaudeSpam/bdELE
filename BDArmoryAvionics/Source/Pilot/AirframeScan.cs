using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>Works out what an aeroplane can do from its parts, and remembers what it learned by flying. Works on any craft, so new designs need nothing extra.</summary>
    public static class AirframeScan
    {
        static string Folder => Path.Combine(KSPUtil.ApplicationRootPath, "GameData/BDArmoryAvionics/PluginData/Pilot");
        static string FileOf(Vessel v) { string n = v.vesselName ?? "craft"; foreach (char c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_'); return Path.Combine(Folder, n + ".cfg"); }

        public static Airframe Scan(Vessel v)
        {
            var a = new Airframe(); var rt = v.ReferenceTransform; Vector3 nose = rt.up, top = -rt.forward, right = rt.right, com = v.CoM; float mass = Mathf.Max(0.1f, (float)v.totalMass);
            var (k, c) = AeroPredict.ControlPower(v); for (int i = 0; i < 3; i++) { a.perKPa[i] = Mathf.Max(0.01f, k[i]); a.fixedPower[i] = c[i]; }
            float lift = 0, thrust = 0; Vector3 lo = Vector3.one * 1e6f, hi = -lo; int guns = 0;
            foreach (var p in v.parts)
            {
                foreach (PartModule m in p.Modules)
                {
                    if (m is ModuleLiftingSurface w && !(m is ModuleAeroSurface)) { lift += w.deflectionLiftCoeff * Mathf.Abs(Vector3.Dot(OnePiece.Up(w), top)); }
                    else if (m is ModuleEngines e) thrust += e.maxThrust * e.thrustPercentage * 0.01f * (p.FindModuleImplementing<MultiModeEngine>() != null ? 0.5f : 1f);
                    else if (m is BDArmory.Weapons.ModuleWeapon || m is BDArmory.Weapons.Missiles.MissileBase) guns++;
                }
                Vector3 r = p.transform.position - com, b = new Vector3(Vector3.Dot(r, right), Vector3.Dot(r, nose), Vector3.Dot(r, top)); lo = Vector3.Min(lo, b); hi = Vector3.Max(hi, b);
            }
            // how fast the surfaces move, weighted by how much each one does about each axis
            var sw = new float[3]; var sn = new float[3]; foreach (var cs in v.FindPartModulesImplementing<ModuleControlSurface>()) { Vector3 r = OnePiece.Place(cs) - com, tq = Vector3.Cross(r, OnePiece.Up(cs)) * cs.deflectionLiftCoeff * cs.ctrlSurfaceArea * cs.ctrlSurfaceRange; bool[] on = { !cs.ignorePitch, !cs.ignoreYaw, !cs.ignoreRoll }; Vector3[] ax = { right, top, nose }; for (int i = 0; i < 3; i++) if (on[i]) { float w = Mathf.Abs(Vector3.Dot(tq, ax[i])); sn[i] += w; sw[i] += w * Mathf.Clamp(cs.actuatorSpeed / Mathf.Max(1f, cs.ctrlSurfaceRange), 0.3f, 10f); } }
            for (int i = 0; i < 3; i++) a.slew[i] = sn[i] > 0 ? sw[i] / sn[i] : 8f;
            foreach (var p in v.parts) if (p.FindModuleImplementing<BDArmory.Weapons.Missiles.MissileBase>() == null) foreach (var r in p.FindModelComponents<MeshRenderer>())
                    { if (r == null || !r.enabled) continue; var q = r.bounds; Vector3 e = q.extents; for (int i = 0; i < 2; i++) { Vector3 x = q.center - com; float X = Vector3.Dot(x, right), Y = Vector3.Dot(x, nose); lo.x = Mathf.Min(lo.x, X); hi.x = Mathf.Max(hi.x, X); lo.y = Mathf.Min(lo.y, Y); hi.y = Mathf.Max(hi.y, Y); } }
            a.liftSlope = Mathf.Clamp(1000f * 0.036f * 1.965f * lift / mass, 1.5f, 400f); a.scanMass = mass; a.twr = thrust / (mass * 9.81f); a.span = Mathf.Clamp(hi.x - lo.x, 3f, 120f); a.length = Mathf.Clamp(hi.y - lo.y, 4f, 150f); a.armed = guns > 0;
            Wheels(v, a, com, nose, top); Load(v, a);
            Debug.Log($"[ELE Pilot] {v.vesselName}: {mass:F1} t, TWR {a.twr:F2}, lift {a.liftSlope:F0}, span {a.span:F0}, length {a.length:F0}, wheelbase {a.wheelbase:F1}, tail strike {a.tailStrike:F1} deg, tips back at {a.tip:F1} deg, power {string.Join("/", a.perKPa.Select(x => x.ToString("F2")))}, {(a.Agile ? "agile" : "heavy")}, stall {a.Stall(1.2f, mass, 9.81f):F0} m/s");
            return a;
        }

        /// <summary>Wheelbase, height on its wheels, and how far the nose can come up before the tail touches. Only with the gear out.</summary>
        public static void Wheels(Vessel v, Airframe a, Vector3 com, Vector3 nose, Vector3 top)
        {
            float front = -1e6f, rear = 1e6f, low = 1e6f; int n = 0;
            foreach (var w in v.FindPartModulesImplementing<ModuleWheelBase>())
            {
                Vector3 r = (w.wheelColliderHost != null ? w.wheelColliderHost.position : w.part.transform.position) - com; float y = Vector3.Dot(r, nose), z = Vector3.Dot(r, top) - w.radius; n++; front = Mathf.Max(front, y); rear = Mathf.Min(rear, y); low = Mathf.Min(low, z);
            }
            if (n < 2) return; a.wheelbase = Mathf.Clamp(front - rear, 1.5f, 60f); a.gearHeight = Mathf.Clamp(v.Landed ? v.heightFromTerrain > 0 ? Mathf.Min(v.heightFromTerrain, -low) : -low : -low, 0.5f, 12f);
            float axle = 1e6f; foreach (var w in v.FindPartModulesImplementing<ModuleWheelBase>()) { float y = Vector3.Dot((w.wheelColliderHost != null ? w.wheelColliderHost.position : w.part.transform.position) - com, nose); if (y < front - 0.45f * (front - rear)) axle = Mathf.Min(axle, y); }
            float best = 25f; foreach (var p in v.parts)
            {
                if (p.FindModuleImplementing<ModuleWheelBase>() != null && !OnePiece.Is(p)) continue;
                foreach (var mf in p.FindModelComponents<MeshFilter>())
                {
                    var m = mf.sharedMesh; if (m == null) continue; var t = mf.transform; Vector3[] pts; if (m.isReadable && m.vertexCount < 60000) pts = m.vertices; else { var b = m.bounds; pts = new[] { b.center, b.center + Vector3.Scale(b.extents, Vector3.up), b.center - Vector3.Scale(b.extents, Vector3.up), b.center + Vector3.Scale(b.extents, Vector3.forward), b.center - Vector3.Scale(b.extents, Vector3.forward) }; }
                    int step = Mathf.Max(1, pts.Length / 1500); for (int i = 0; i < pts.Length; i += step) { Vector3 r = t.TransformPoint(pts[i]) - com; float y = Vector3.Dot(r, nose), z = Vector3.Dot(r, top); float aft = axle - y; if (aft < 1f || z < low) continue; best = Mathf.Min(best, Mathf.Atan2(z - low, aft) * Mathf.Rad2Deg); }
                }
            }
            a.tailStrike = Mathf.Clamp(best, 6f, 18f); a.tip = axle < 1e5f ? Mathf.Clamp(Mathf.Atan2(-axle, Mathf.Max(0.3f, -low)) * Mathf.Rad2Deg, 0f, 40f) : 30f;
        }

        static float F(ConfigNode n, string k, float d) => float.TryParse(n.GetValue(k), NumberStyles.Float, CultureInfo.InvariantCulture, out float f) && !float.IsNaN(f) ? f : d;
        public static void Load(Vessel v, Airframe a)
        {
            try
            {
                string f = FileOf(v); if (!File.Exists(f)) return; var n = ConfigNode.Load(f); if (n == null) return; a.userG = F(n, "userG", 0); a.userAoA = F(n, "userAoA", 0); a.userBank = F(n, "userBank", 0); if (F(n, "version", 1) < 2) return;
                if (Mathf.Abs(F(n, "parts", 0) - v.parts.Count) > 0.15f * v.parts.Count + 1) return;                  // rebuilt since: keep the limits, learn the rest again
                a.scale[0] = Mathf.Clamp(F(n, "pitch", 1), 0.15f, 2.5f); a.damp[0] = Mathf.Clamp(F(n, "pitchDamp", 0), 0f, 12f); a.scale[1] = Mathf.Clamp(F(n, "yaw", 1), 0.15f, 2.5f); a.damp[1] = Mathf.Clamp(F(n, "yawDamp", 0), 0f, 12f); a.scale[2] = Mathf.Clamp(F(n, "roll", 1), 0.06f, 2.5f); a.damp[2] = Mathf.Clamp(F(n, "rollDamp", 0), 0f, 12f); a.liftScale = Mathf.Clamp(F(n, "lift", 1), 0.35f, 3f); a.liftZero = F(n, "liftZero", 0); a.trim = Mathf.Clamp(F(n, "trim", 0), 0, 1f); a.alphaCap = 90f; /* found anew each flight: battle damage used to stay in the file as a limit for the whole type */ a.topSpeed = F(n, "topSpeed", 0); a.hours = F(n, "hours", 0);
            }
            catch (Exception e) { Debug.LogWarning($"[ELE Pilot] could not read what was learned: {e.Message}"); }
        }
        public static void Save(Vessel v, Airframe a)
        {
            try
            {
                Directory.CreateDirectory(Folder); var n = new ConfigNode(); void S(string k, float x) => n.AddValue(k, x.ToString("0.####", CultureInfo.InvariantCulture));
                S("parts", v.parts.Count); S("pitch", a.scale[0]); S("yaw", a.scale[1]); S("roll", a.scale[2]); S("lift", a.liftScale); S("liftZero", a.liftZero); S("alphaCap", a.alphaCap); S("topSpeed", a.topSpeed); S("hours", a.hours); S("trim", a.trim); S("version", 2); S("pitchDamp", a.damp[0]); S("yawDamp", a.damp[1]); S("rollDamp", a.damp[2]); S("userG", a.userG); S("userAoA", a.userAoA); S("userBank", a.userBank); n.Save(FileOf(v));
            }
            catch (Exception e) { Debug.LogWarning($"[ELE Pilot] could not save what was learned: {e.Message}"); }
        }
    }
}
