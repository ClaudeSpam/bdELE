using System.Collections.Generic; using System.Linq; using UnityEngine;
namespace BDArmory.Avionics
{
    /// <summary>
    /// Stacking. A crate set down on another one lines itself up, is locked to it and from then on belongs to the same vessel, so a stack is lifted, tied down and driven as one load.
    /// Flat pallets put up a steel frame round their load to carry the next one. The lower crate is always the parent part of the upper one.
    /// </summary>
    public partial class ModuleELECrate
    {
        [KSPField(isPersistant = true)] public string ownName = ""; [KSPField(isPersistant = true)] public string ownType = "Base";
        /// <summary>Height above my underside where the next crate stands.</summary>
        public float StackTop => open ? deck + inner.z + .2f : outer.z + .02f;
        public ModuleELECrate Lower => part.parent != null ? part.parent.FindModuleImplementing<ModuleELECrate>() : null;
        public IEnumerable<ModuleELECrate> Uppers => part.children.Select(c => c.FindModuleImplementing<ModuleELECrate>()).Where(c => c != null);
        /// <summary>From my underside to the top of everything standing on me.</summary>
        public float Height { get { float h = 0; foreach (var u in Uppers) h = Mathf.Max(h, u.Height); return h > 0 ? StackTop + h : Top; } }
        public List<Part> Tree() { var l = new List<Part>(); void Add(Part p) { l.Add(p); foreach (var c in p.children) Add(c); } Add(part); return l; }
        public float Weight => Tree().Sum(p => p.mass + p.GetResourceMass()); public int Levels => 1 + (Uppers.Any() ? Uppers.Max(u => u.Levels) : 0);
        static Vector3 V(float x, float y, float h) => new(x, y, -h);

        /// <summary>A place a crate can be set down in line: on another crate, or on a truck bed.</summary>
        public struct Berth { public ModuleELECrate low; public Part on; public Vector3 pos; public Quaternion rot; public float off, high; }     // pos: where the underside's middle goes; off: how far beside it now; high: how far above it
        /// <summary>The nearest free place under this crate if its underside were at that spot.</summary>
        public bool Find(Vector3 at, Quaternion turn, float reach, out Berth best)
        {
            best = default; float score = 99f; bool any = false; var up = (Vector3)vessel.upAxis;
            bool Look(Transform t, Vector3 seat, out Vector3 pos, out Quaternion rot, out float off, out float high)
            {
                pos = t.TransformPoint(seat); rot = t.rotation; off = high = 99; if (Vector3.Dot(-t.forward, up) < .9f) return false; var d = t.InverseTransformPoint(at) - seat; off = new Vector2(d.x, d.y).magnitude; high = -d.z; if (off > reach || high < -.35f || high > 4f) return false;
                var f = Quaternion.Inverse(t.rotation) * (turn * Vector3.up); float a = Mathf.Atan2(f.x, f.y) * Mathf.Rad2Deg; bool back = Mathf.Abs(a) > 90f; if (Mathf.Abs(Mathf.DeltaAngle(back ? 180f : 0f, a)) > 40f) return false; if (back) rot *= Quaternion.AngleAxis(180f, Vector3.forward); return true;
            }
            foreach (var c in All)
            {
                if (c == null || c == this || c.vessel == null || c.vessel == vessel || c.vessel.packed || ModuleELELifter.Carrier(c.vessel) != null || (c.part.transform.position - at).sqrMagnitude > 400f) continue;
                foreach (float y in c.Slots(this)) if (Look(c.part.transform, V(0, y, c.under + c.StackTop), out var p, out var q, out float off, out float high) && off + high * .5f < score) { score = off + high * .5f; any = true; best = new Berth { low = c, on = c.part, pos = p, rot = q, off = off, high = high }; }
            }
            if (any) return true;
            foreach (var v in FlightGlobals.VesselsLoaded)
            {
                if (v == null || v == vessel || v.packed || v.srfSpeed > .5) continue; var bed = v.FindPartModuleImplementing<ModuleELEPalletBed>(); if (bed == null) continue; var t = bed.part.transform; var here = t.InverseTransformPoint(at); float half = outer.y / 2f;
                if (bed.Seat(this, here.y, half, out float y) && Look(t, V(0, y, bed.floor), out var p, out var q, out float off, out float high) && off + high * .5f < score) { score = off + high * .5f; any = true; best = new Berth { on = bed.part, pos = p, rot = q, off = off, high = high }; }
            }
            return any;
        }
        /// <summary>Free places on top of me for that crate, along my length.</summary>
        IEnumerable<float> Slots(ModuleELECrate up)
        {
            if (up.outer.x > outer.x + .35f || up.outer.y > outer.y + .4f) yield break; float pitch = up.outer.y + .05f; int n = Mathf.Max(1, Mathf.FloorToInt((outer.y + .1f) / pitch)); var taken = Uppers.Select(u => (part.transform.InverseTransformPoint(u.part.transform.position).y, u.outer.y)).ToList();
            for (int i = 0; i < n; i++) { float y = (i - (n - 1) / 2f) * pitch; if (!taken.Any(t => Mathf.Abs(t.Item1 - y) < (t.Item2 + up.outer.y) / 2f - .12f)) yield return y; }
        }
        Vector3 Under => part.transform.TransformPoint(V(0, 0, under));

        // ---------------- joining and parting
        /// <summary>Puts the whole vessel this crate is the root of exactly there.</summary>
        void Place(Vector3 pos, Quaternion rot, Vector3 speed)
        {
            var from = part.transform.position; var turn = rot * Quaternion.Inverse(part.transform.rotation); var to = pos - rot * V(0, 0, under);
            foreach (var p in vessel.parts.ToArray()) { p.transform.SetPositionAndRotation(to + turn * (p.transform.position - from), turn * p.transform.rotation); if (p.rb != null) { p.rb.position = p.transform.position; p.rb.rotation = p.transform.rotation; p.rb.velocity = speed; p.rb.angularVelocity = Vector3.zero; } }
        }
        public bool StackOn(Berth b)
        {
            var low = b.low; if (low == null || low.vessel == null || vessel == null || vessel.rootPart != part || vessel == low.vessel || vessel.packed || low.vessel.packed) return false;
            Place(b.pos, b.rot, low.part.Rigidbody.velocity); ownName = vessel.vesselName; ownType = vessel.vesselType.ToString(); var v = vessel; var host = low.vessel; bool flown = v == FlightGlobals.ActiveVessel; var parts = v.parts.ToArray();
            GameEvents.onActiveJointNeedUpdate.Fire(host); GameEvents.onActiveJointNeedUpdate.Fire(v); v.IgnoreGForces(20); host.IgnoreGForces(20); part.Couple(low.part);
            if (flown) { FlightGlobals.ForceSetActiveVessel(host); FlightInputHandler.SetNeutralControls(); }
            foreach (var p in parts)
            {
                if (!FlightGlobals.PersistentLoadedPartIds.ContainsKey(p.persistentId)) FlightGlobals.PersistentLoadedPartIds.Add(p.persistentId, p);
                if (p.protoPartSnapshot != null && !FlightGlobals.PersistentUnloadedPartIds.ContainsKey(p.protoPartSnapshot.persistentId)) FlightGlobals.PersistentUnloadedPartIds.Add(p.protoPartSnapshot.persistentId, p.protoPartSnapshot);
            }
            Lock(); low.Frame(true); Debug.Log($"[ELECrate] {ownName} stacked on {low.part.partInfo.name}"); return true;
        }
        void Lock() { if (part.attachJoint != null && Lower != null) part.attachJoint.SetUnbreakable(true, true); }
        /// <summary>Lifts this crate, and what stands on it, off the one below. Returns the vessel it is now.</summary>
        public Vessel Unstack()
        {
            var low = Lower; if (low == null) return vessel; var all = Tree(); var host = vessel;
            // the truck's chains go to every heavy piece of a stack
            foreach (var bed in ModuleELETiedown.On(host)) foreach (var l in bed.loads) l.chains.RemoveAll(j => { if (j == null) return true; if (!all.Contains(j.GetComponent<Part>())) return false; j.connectedBody = null; DestroyImmediate(j); return true; });
            var speed = part.Rigidbody.velocity; host.IgnoreGForces(20); System.Enum.TryParse(ownType, out VesselType type); if (type == VesselType.Debris) type = VesselType.Base; var name = string.IsNullOrEmpty(ownName) ? part.partInfo.title : ownName;
            foreach (var n in part.attachNodes) if (n.attachedPart == low.part) n.attachedPart = null; foreach (var n in low.part.attachNodes) if (n.attachedPart == part) n.attachedPart = null;
            part.Undock(new DockedVesselInfo { name = name, vesselType = type, rootPartUId = part.flightID }); var v = part.vessel; if (v == host) return v; v.vesselName = name; v.vesselType = type; v.IgnoreGForces(20); v.ActionGroups.SetGroup(KSPActionGroup.Brakes, true); foreach (var p in all) if (p.Rigidbody != null) p.Rigidbody.velocity = speed; frameUntil = Time.time + 3f; return v;
        }

        // ---------------- a crate put down askew straightens itself
        float look, calm, glide = -1; public bool Gliding => glide >= 0; Berth berth; Vector3 g0; Quaternion q0; float frameUntil; Vessel locked; float lockAt;
        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed || part.Rigidbody == null) { locked = null; return; }
            if (locked != vessel) { locked = vessel; lockAt = Time.time + .5f; } if (lockAt > 0 && Time.time > lockAt) { lockAt = 0; Lock(); }
            if (glide >= 0)
            {
                if (berth.on == null || berth.on.vessel == null || berth.on.vessel.packed || berth.on.vessel.srfSpeed > 1f || vessel.rootPart != part || ModuleELELifter.Carrier(vessel) != null) { glide = -1; return; }
                glide += Time.fixedDeltaTime / 1.1f; float u = Mathf.Min(1, glide), s = u * u * (3 - 2 * u); Place(Vector3.Lerp(g0, berth.pos, s) + (Vector3)vessel.upAxis * (Mathf.Sin(u * Mathf.PI) * .05f), Quaternion.Slerp(q0, berth.rot, s), berth.on.Rigidbody.velocity);
                if (glide >= 1) { glide = -1; calm = 0; if (berth.low != null) StackOn(berth); } return;
            }
            if (Time.time < look) return; look = Time.time + .5f; if (open || posts != null) Frame(Uppers.Any() || Time.time < frameUntil);
            if (vessel.rootPart != part || !vessel.LandedOrSplashed || vessel.srfSpeed > .3 || ModuleELELifter.Carrier(vessel) != null || !Find(Under, part.transform.rotation, .95f, out var b) || b.high > .3f || b.low == null && b.off < .04f && Quaternion.Angle(part.transform.rotation, b.rot) < 1f) { calm = 0; return; }
            if (b.low != null) b.low.Expect(); if ((calm += .5f) < 1f) return; berth = b; g0 = Under; q0 = part.transform.rotation; glide = 0;
        }
        /// <summary>Something is about to be set down on me: put the frame up.</summary>
        public void Expect() { frameUntil = Time.time + 3f; Frame(true); }

        // ---------------- the frame that carries the next pallet
        GameObject posts; static Material steel, cap;
        void Frame(bool on)
        {
            if (!open) return; if (posts == null) { if (!on) return; Build(); } if (posts.activeSelf != on) posts.SetActive(on);
        }
        void Build()
        {
            posts = new GameObject("stackFrame"); posts.transform.SetParent(part.transform, false); var sh = Shader.Find("KSP/Diffuse"); if (steel == null) steel = new Material(sh) { color = new Color(.38f, .41f, .29f) }; if (cap == null) cap = new Material(sh) { color = new Color(.85f, .47f, .13f) };
            void B(Vector3 at, Vector3 size, Material m) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); DestroyImmediate(g.GetComponent<Collider>()); g.name = "stackBar"; g.layer = part.gameObject.layer; g.GetComponent<Renderer>().sharedMaterial = m; g.transform.SetParent(posts.transform, false); g.transform.localPosition = V(at.x, at.y, under + at.z); g.transform.localScale = size; }
            float x = outer.x / 2f - .05f, y = outer.y / 2f - .05f, t = StackTop, d = outer.z; int bays = outer.y > 8f ? 4 : outer.y > 4f ? 2 : 1, bars = Mathf.CeilToInt(outer.y / 1.1f);
            foreach (float s in new[] { -1f, 1f })
            {
                for (int i = 0; i <= bays; i++) { float q = Mathf.Lerp(-y, y, i / (float)bays); B(new Vector3(s * x, q, (d + t) / 2f), new Vector3(.07f, .07f, t - d), steel); if (i == 0 || i == bays) B(new Vector3(s * x, q, t - .04f), new Vector3(.10f, .10f, .08f), cap); }
                B(new Vector3(s * x, 0, t - .04f), new Vector3(.06f, outer.y - .1f, .07f), steel);
            }
            for (int i = 0; i <= bars; i++) B(new Vector3(0, Mathf.Lerp(-y, y, i / (float)bars), t - .035f), new Vector3(outer.x - .1f, .06f, .05f), steel);
            var c = new GameObject("stackDeck").AddComponent<BoxCollider>(); c.transform.SetParent(posts.transform, false); c.gameObject.layer = part.gameObject.layer; c.center = V(0, 0, under + t - .04f); c.size = new Vector3(outer.x, outer.y, .08f);
        }
    }
}
