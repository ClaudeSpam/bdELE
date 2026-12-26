using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

using BDArmory.Damage;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Damage of surface ships. Every hull section (ModuleELEShipHull) is a watertight compartment. A hit that goes through the side is a hole at the place it struck;
    /// a hole under water lets the sea in as fast as its depth and size say, and the water weighs the ship down on that side, so she lists, trims, capsizes or sinks by herself.
    /// The crew pumps and plugs. A section shot weak and full of water breaks at its joint. Dents, torn plates and hulks are DynamicDamage and Wrecks; submarines keep their own flooding.
    /// Works on every ship without anything in its config. An undamaged ship costs nothing.
    /// </summary>
    public class ShipDamage : VesselModule
    {
        class Hole { public Vector3 at; public float area; }
        class Room
        {
            public Part part; public HitpointTracker hp; public float volume, half, y0, y1, low, high, water, side; public readonly List<Hole> holes = new(); public bool told, full; public readonly List<(PartModule m, FieldInfo f)> own = new();
            /// <summary>Tonnes of water the ship carries on purpose (trim tanks, flooded well deck): takes room, is never pumped out here.</summary>
            public float Ballast { get { float t = 0; foreach (var (m, f) in own) if (m != null) t += Mathf.Max(0, (float)f.GetValue(m)); return t; } }
            public float Fill => volume > 0 ? water / volume : 0; public float Health => hp == null || hp.maxHitPoints <= 0 ? 1 : Mathf.Clamp01(hp.Hitpoints / hp.maxHitPoints);
        }
        readonly List<Room> rooms = new(); bool hurt, sub; PartModule one; FieldInfo oneFlood;      // sub: submarines and one-part ships (ModuleELEOneHull) look after their own water
         int counted = -1; float next, crewT, total; ConfigNode saved;
        const float Flow = .6f, Air = .92f;                 // discharge through a torn hole; share of a section that can fill

        public override Activation GetActivation() => Activation.LoadedVessels; public override bool ShouldBeActive() => HighLogic.LoadedSceneIsFlight && vessel.loaded;
        /// <summary>For the fleet AI and displays: 0 = dry, 1 = every section full.</summary>
        public float Flooded => one != null && oneFlood?.GetValue(one) is float own ? own : total > 0 ? rooms.Sum(r => r.water) / total : 0; public string Status { get; private set; } = "";
        public static ShipDamage Of(Vessel v) => v == null ? null : v.vesselModules.OfType<ShipDamage>().FirstOrDefault();

        void Scan()
        {
            if (vessel.parts == null || vessel.parts.Count == counted) return; counted = vessel.parts.Count; one = vessel.parts.SelectMany(p => p.Modules.Cast<PartModule>()).FirstOrDefault(m => m.moduleName is "ModuleELEOneHull" or "ModuleELEAmphibHull"); oneFlood = one?.GetType().GetField("Flooded"); sub = one != null || vessel.FindPartModuleImplementing<ModuleELEBallast>() != null; var old = rooms.ToList(); rooms.Clear(); if (sub) return;
            foreach (var h in ModuleELEShipHull.On(vessel)) { var r = old.Find(q => q.part == h.part) ?? Measure(h); if (r != null) rooms.Add(r); }
            total = rooms.Sum(r => r.volume);
            // sections that broke off take their water and holes along: the new craft's own module asks the parts
            foreach (var r in rooms) { var m = r.part.GetComponent<Mark>(); if (m == null) (m = r.part.gameObject.AddComponent<Mark>()).room = r; else if (m.room is Room k && k != r) { r.water = k.water; r.side = k.side; r.holes.Clear(); r.holes.AddRange(k.holes); m.room = r; } if (r.holes.Count > 0 || r.water > 0) hurt = true; }
            if (saved != null) { foreach (var n in saved.GetNodes("ROOM")) { var r = rooms.Find(q => q.part.persistentId.ToString() == n.GetValue("part")); if (r == null) continue; r.water = F(n.GetValue("water")); r.side = F(n.GetValue("side")); foreach (var v in n.GetValues("hole")) { var a = v.Split(','); if (a.Length == 4) r.holes.Add(new Hole { at = new Vector3(F(a[0]), F(a[1]), F(a[2])), area = F(a[3]) }); } hurt = true; } saved = null; }
        }
        public class Mark : MonoBehaviour { public object room; }

        static float F(string s) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : 0;
        static Room Measure(ModuleELEShipHull h)
        {
            var r = new Room { part = h.part, hp = h.part.FindModuleImplementing<HitpointTracker>(), low = 99, high = -99 }; float ya = 0, aa = 0; bool any = false; float rho = (float)(h.vessel?.mainBody?.oceanDensity ?? 1);
            foreach (var f in h.frames.Split('|').Where(q => q.Contains(':')).Select(q => q.Split(':')).OrderBy(q => F(q[0])))
            {
                float y = F(f[0]), a = 0; var p = f[1].Split(';').Select(q => q.Split(',')).Where(q => q.Length > 1).Select(q => new Vector2(F(q[0]), F(q[1]))).ToArray(); for (int i = 1; i < p.Length; i++) a += (p[i].x + p[i - 1].x) * Mathf.Abs(p[i].y - p[i - 1].y);
                foreach (var q in p) { r.half = Mathf.Max(r.half, q.x); r.low = Mathf.Min(r.low, q.y); r.high = Mathf.Max(r.high, q.y); } if (any) r.volume += (a + aa) * .5f * (y - ya); else r.y0 = y; any = true; ya = y; aa = a; r.y1 = y;
            }
            foreach (PartModule m in h.part.Modules) if (m.moduleName.EndsWith("TrimTank") || m.moduleName.EndsWith("WellWater")) { var w = m.GetType().GetField("water"); if (w != null && w.FieldType == typeof(float)) r.own.Add((m, w)); }
            r.volume *= rho; return r.volume > 0 ? r : null;
        }

        protected override void OnSave(ConfigNode node)
        {
            var c = CultureInfo.InvariantCulture; if (!hurt) { if (saved != null) foreach (var n in saved.GetNodes("ROOM")) node.AddNode(n.CreateCopy()); return; }
            foreach (var r in rooms) { if (r.part == null || r.holes.Count == 0 && r.water < .1f) continue; var n = node.AddNode("ROOM"); n.AddValue("part", r.part.persistentId); n.AddValue("water", r.water.ToString("0.0", c)); n.AddValue("side", r.side.ToString("0.000", c)); foreach (var h in r.holes) n.AddValue("hole", string.Format(c, "{0:0.00},{1:0.00},{2:0.00},{3:0.0000}", h.at.x, h.at.y, h.at.z, h.area)); }
        }
        protected override void OnLoad(ConfigNode node) { if (node.HasNode("ROOM")) saved = node.CreateCopy(); }

        /// <summary>A hole of so many square metres at a point of a part. Hits on a deckhouse or a gun let no water in.</summary>
        public static void Open(Part p, Vector3 point, float area)
        {
            if (area < 2e-4f || p == null || p.vessel == null || !p.vessel.loaded || p.FindModuleImplementing<ModuleELEShipHull>() == null) return; var d = Of(p.vessel); if (d == null) return; d.Scan(); var r = d.rooms.Find(q => q.part == p); if (r == null) return;
            var at = p.transform.InverseTransformPoint(point); at.x = Mathf.Clamp(at.x, -r.half, r.half); at.y = Mathf.Clamp(at.y, r.y0, r.y1); at.z = -Mathf.Clamp(-at.z, r.low, r.high); var same = r.holes.Find(q => (q.at - at).sqrMagnitude < 2.2f);
            if (same != null) same.area += area; else if (r.holes.Count < 10) r.holes.Add(new Hole { at = at, area = area }); else r.holes.OrderBy(q => (q.at - at).sqrMagnitude).First().area += area; d.hurt = true;
        }

        void FixedUpdate()
        {
            if (vessel == null || !HighLogic.LoadedSceneIsFlight || !vessel.loaded || vessel.packed) return; if (Time.time > next) { next = Time.time + (hurt ? .5f : 2f); Scan(); }
            if (!hurt || sub || rooms.Count == 0) return; var body = vessel.mainBody; if (!body.ocean || vessel.altitude > 500) return;
            float dt = Time.fixedDeltaTime, rho = (float)body.oceanDensity, g = (float)FlightGlobals.getGeeForceAtPosition(vessel.CoM).magnitude; Vector3 up = vessel.upAxis;
            float Depth(Vector3 w) => (float)(body.Radius - ((Vector3d)w - body.position).magnitude);
            bool crew = vessel.GetCrewCount() > 0 || vessel.isActiveVessel; float pumps = total * (crew ? .0012f : .0004f); int wetRooms = 0; foreach (var r in rooms) if (r.water > .1f) wetRooms++;
            for (int i = 0; i < rooms.Count; i++)
            {
                var r = rooms[i]; if (r.part == null || r.part.rb == null) continue; var t = r.part.transform; float heel = Vector3.Dot(up, t.right), cap = Mathf.Max(0, r.volume * Air - r.Ballast);
                foreach (var h in r.holes) { float d = Depth(t.TransformPoint(h.at)); if (d <= 0 || r.water >= cap) continue; float into = Flow * h.area * Mathf.Sqrt(2 * g * d) * rho * dt * (1 - r.Fill * .8f); r.water += into; r.side += (Mathf.Sign(h.at.x) * Mathf.Min(1, Mathf.Abs(h.at.x) / Mathf.Max(1, r.half)) - r.side) * Mathf.Min(1, into / Mathf.Max(5, r.water)); }
                if (r.water <= 0) continue; r.water = Mathf.Clamp(r.water - pumps / Mathf.Max(1, wetRooms) * dt, 0, cap);
                // loose water runs to the lower side; it only stays where it came in while there is little of it
                float lateral = Mathf.Clamp(r.side * (1 - r.Fill) * .45f - heel * 1.6f * (1 - r.Fill), -.7f, .7f) * r.half, level = Mathf.Lerp(r.low, r.high, r.Fill * .5f + .08f);
                r.part.rb.AddForceAtPosition(-up * (r.water * g), t.TransformPoint(new Vector3(lateral, (r.y0 + r.y1) / 2, -level)), ForceMode.Force);
                // a full section with weak bulkheads leaks into its neighbours
                if (r.Fill > .55f && r.Health < .6f) foreach (var o in rooms) if (o != r && o.part != null && (o.part == r.part.parent || o.part.parent == r.part) && o.Fill < r.Fill) { float move = r.volume * .004f * (.6f - r.Health) / .6f * dt; r.water -= move; o.water = Mathf.Min(Mathf.Max(o.water, o.volume * Air - o.Ballast), o.water + move); }
            }
            crewT += dt; if (crewT < 1) return; DamageControl(crew, crewT); crewT = 0;
        }

        static void Say(string s) => ScreenMessages.PostScreenMessage(s, 5f, ScreenMessageStyle.UPPER_CENTER);
        /// <summary>Once a second: plugging holes, reports, and breaking up.</summary>
        void DamageControl(bool crew, float dt)
        {
            bool mine = vessel.isActiveVessel, any = false; float work = crew ? .010f * dt : 0; Room snap = null;
            foreach (var r in rooms)
            {
                if (r.part == null) continue;
                // small holes can be plugged, a torpedo's cannot: only made a little smaller
                foreach (var h in r.holes) if (work > 0 && h.area < 1.5f) { float k = Mathf.Min(work, h.area); h.area -= k; work -= k; } r.holes.RemoveAll(h => h.area <= 1e-4f); any |= r.holes.Count > 0 || r.water > .1f;
                if (mine && !r.told && r.Fill > .03f) { r.told = true; Say($"{r.part.partInfo.title}: taking on water"); } if (mine && !r.full && r.Fill > .8f) { r.full = true; Say($"{r.part.partInfo.title}: flooded"); }
                if (r.Health < .2f && r.Fill > .5f && rooms.Count > 1) snap ??= r;
            }
            float f = Flooded; Status = !any ? "" : $"{f * 100:0} % flooded, list {Mathf.Abs(Mathf.Asin(Mathf.Clamp(Vector3.Dot(vessel.upAxis, vessel.ReferenceTransform.right), -1, 1)) * Mathf.Rad2Deg):0}°"; if (!any) { hurt = false; foreach (var r in rooms) r.told = r.full = false; }
            if (snap != null && snap.part.parent != null) { Debug.Log("[ELE ShipDamage] " + vessel.vesselName + " breaks at " + snap.part.partInfo.name); if (mine) Say("Her back is broken!"); snap.part.decouple(); counted = -1; }
            else if (snap != null) { var o = rooms.Find(q => q.part != null && q.part.parent == snap.part); if (o != null) { if (mine) Say("Her back is broken!"); o.part.decouple(); counted = -1; } }
        }

        /// <summary>Plate thickness of a part in metres.</summary>
        static float Plate(Part p) { var h = p.FindModuleImplementing<HitpointTracker>(); return Mathf.Max(.008f, h != null ? h.Armor / 1000f : 0); }
        public static float Shell(Part p, float calibre, float energy) => calibre < .018f || Mathf.Sqrt(energy / (calibre * 1.5e9f)) < Plate(p) ? 0 : calibre * calibre * 2f;
        /// <summary>A warhead tears a hole if it goes off within about one hole's width of the plate.</summary>
        public static float Burst(Part p, float tnt, float distance) { float r = .25f * Mathf.Pow(Mathf.Max(0, tnt), 1f / 3f); if (r < .1f || distance > r * 1.6f) return 0; r *= Mathf.Clamp(Mathf.Sqrt(.02f / Plate(p)), .25f, 1f) * (1 - .5f * distance / (r * 1.6f)); return Mathf.Min(20, Mathf.PI * r * r); }
    }

    [HarmonyPatch(typeof(DynamicDamage), nameof(DynamicDamage.Bullet))]
    static class Patch_ShipShell { static void Postfix(Part p, Vector3 point, float caliber, float speed, float mass) { if (p != null) ShipDamage.Open(p, point, ShipDamage.Shell(p, caliber / 1000f, .5f * Mathf.Max(.01f, mass) * speed * speed)); } }
    [HarmonyPatch(typeof(DynamicDamage), nameof(DynamicDamage.Blast))]
    static class Patch_ShipBlast { static void Postfix(Part p, Vector3 hitPoint, float power, float distance, int shielded) { if (p != null) ShipDamage.Open(p, hitPoint, ShipDamage.Burst(p, power / (1 + 3f * shielded), distance)); } }
}
