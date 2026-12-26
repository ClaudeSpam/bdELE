using System.Collections.Generic; using BDArmory.Control; using BDArmory.Weapons.Missiles; using HarmonyLib; using ModuleWheels; using UnityEngine;
namespace ELESupercarrier
{
    /// <summary>A craft on or just over the ship.</summary>
    public class Guest
    {
        public Vessel v; public Part root; public ModuleWheelBase[] wheels; public bool ignore;
        public ConfigurableJoint joint; public Part floor;       // what it stands on while it is held
        public object user;                                      // catapult, lift or wire that has it now
        public float still, freeUntil, launched = -99f, lastS = 1e9f; public bool serviced;
        public bool railed; public Vector3 at; public Quaternion turn;      // place in the floor's space during time warp
        public bool Alive => v != null && root != null && v.rootPart == root && v.loaded && v.state != Vessel.State.DEAD;
        public bool Power => v.ctrlState.mainThrottle > .03f || Mathf.Abs(v.ctrlState.wheelThrottle) > .05f;
    }

    /// <summary>
    /// The flight deck looks after everything that stands on the ship. KSP's wheels already roll relative to the deck, so taxiing needs no help.
    /// A craft that stands still for a second is pinned to the part under it: it cannot slide or turn, but stays free to sit on its springs.
    /// It is still its own craft, and the pin goes as soon as its throttle or wheel drive is used. Part space: x right, y forward, minus z up, deck at 0.
    /// </summary>
    public class ModuleELEFlightDeck : PartModule
    {
        [KSPField] public float halfWidth = 34f, halfLength = 140f, below = 9f, above = 25f;
        [KSPField(isPersistant = true, guiActive = true, guiName = "Hold parked craft"), UI_Toggle(disabledText = "Off", enabledText = "On", scene = UI_Scene.Flight)] public bool hold = true;
        [KSPField(guiActive = true, guiName = "Aboard")] public string status = "No craft";
        public static readonly List<ModuleELEFlightDeck> All = new();
        public readonly List<Guest> guests = new(); public ModuleELEDeckLift[] lifts = new ModuleELEDeckLift[0]; float next;

        public static void Say(string s) => ScreenMessages.PostScreenMessage(s, 4f, ScreenMessageStyle.UPPER_CENTER);
        /// <summary>World point to right, forward, up over the deck.</summary>
        public Vector3 Local(Vector3 w) { var p = part.transform.InverseTransformPoint(w); return new Vector3(p.x, p.y, -p.z); }
        public Vector3 Dir(Vector3 d) => part.transform.TransformDirection(new Vector3(d.x, d.y, -d.z));
        public Vector3 Up => -part.transform.forward;

        public override void OnStart(StartState s)
        {
            if (!HighLogic.LoadedSceneIsFlight) return;
            lifts = part.FindModulesImplementing<ModuleELEDeckLift>().ToArray(); All.Add(this);
            GameEvents.onVesselGoOnRails.Add(Pack); GameEvents.onVesselGoOffRails.Add(Unpack);
        }
        void OnDestroy() { All.Remove(this); GameEvents.onVesselGoOnRails.Remove(Pack); GameEvents.onVesselGoOffRails.Remove(Unpack); foreach (var g in guests) Release(g); }

        public Guest Of(Vessel v) { for (int i = 0; i < guests.Count; i++) if (guests[i].v == v) return guests[i]; return null; }
        void Scan()
        {
            for (int i = guests.Count - 1; i >= 0; i--)
            {
                var g = guests[i]; if (g.Alive && g.v != vessel && (g.railed || g.user != null || Near(g.v))) continue;
                Release(g); guests.RemoveAt(i);
            }
            var l = FlightGlobals.VesselsLoaded;
            for (int i = 0; i < l.Count; i++)
            {
                var v = l[i]; if (v == null || v == vessel || v.isEVA || v.packed || v.rootPart == null || v.rootPart.rb == null || Of(v) != null || !Near(v)) continue;
                var g = new Guest { v = v, root = v.rootPart, wheels = v.FindPartModulesImplementing<ModuleWheelBase>().ToArray() };
                g.ignore = v.vesselType == VesselType.Debris || g.wheels.Length == 0 && v.parts.Count < 4 && v.FindPartModuleImplementing<MissileBase>() != null; guests.Add(g);
            }
            int held = 0, real = 0; string one = null; for (int i = 0; i < guests.Count; i++) { if (guests[i].ignore) continue; real++; if (guests[i].joint != null) held++; one = guests[i].v.vesselName; }
            status = real == 0 ? "No craft" : real == 1 ? one + (held == 1 ? " (held)" : "") : $"{real} craft, {held} held";
        }
        bool Near(Vessel v) { var p = Local(v.CoM); return Mathf.Abs(p.x) < halfWidth && Mathf.Abs(p.y) < halfLength && p.z > -below && p.z < above; }

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed || part.rb == null) return;
            if (Time.time > next) { next = Time.time + .25f; Scan(); }
            for (int i = 0; i < guests.Count; i++)
            {
                var g = guests[i]; if (g.ignore || g.user != null || !g.Alive || g.v.packed || g.root.rb == null) continue;
                if (g.railed) { if (g.floor == null || g.floor.rb == null) { g.railed = false; continue; } Settle(g); continue; }
                if (g.joint != null) { if (g.Power || !hold || g.joint.connectedBody == null) Release(g); continue; }
                float speed = (g.root.rb.velocity - part.rb.GetPointVelocity(g.root.rb.worldCenterOfMass)).magnitude;
                if (!hold || g.Power || speed > .4f || Time.time < g.freeUntil) { g.still = 0; continue; }
                if ((g.still += Time.fixedDeltaTime) > 1f && !Hold(g)) g.still = 0;
            }
        }

        // ---------------- pinning
        static readonly RaycastHit[] hits = new RaycastHit[24];
        Part Floor(Guest g, out Collider c)
        {
            c = null; Part best = null; float d = 7f; int n = Physics.RaycastNonAlloc(g.v.CoM, -Up, hits, 7f, 1 << 0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) { if (hits[i].distance >= d) continue; var p = hits[i].collider.GetComponentInParent<Part>(); if (p == null || p.vessel != vessel) continue; d = hits[i].distance; best = p; c = hits[i].collider; }
            return best;
        }
        /// <summary>Pins a craft where it stands. rigid also holds its height, for the lifts.</summary>
        public bool Hold(Guest g, bool rigid = false)
        {
            if (!g.Alive || g.root.rb == null) return false; Release(g);
            var f = Floor(g, out _); if (f == null || f.rb == null) return false;
            if (!rigid && g.wheels.Length > 0) { bool down = false; foreach (var w in g.wheels) if (w != null && w.isGrounded) { down = true; break; } if (!down) return false; }
            var t = g.root.transform; var at = g.v.CoM; var j = g.root.gameObject.AddComponent<ConfigurableJoint>();
            j.autoConfigureConnectedAnchor = false; j.enableCollision = true; j.connectedBody = f.rb; j.axis = t.InverseTransformDirection(Up); j.secondaryAxis = t.InverseTransformDirection(part.transform.up);
            j.anchor = t.InverseTransformPoint(at); j.connectedAnchor = f.transform.InverseTransformPoint(at); j.breakForce = j.breakTorque = float.PositiveInfinity;
            j.xMotion = rigid ? ConfigurableJointMotion.Locked : ConfigurableJointMotion.Free; j.yMotion = j.zMotion = j.angularXMotion = ConfigurableJointMotion.Locked;
            j.angularYMotion = j.angularZMotion = rigid ? ConfigurableJointMotion.Locked : ConfigurableJointMotion.Free;
            g.joint = j; g.floor = f; g.still = 0; return true;
        }
        public void Release(Guest g) { if (g.joint != null) { g.joint.connectedBody = null; DestroyImmediate(g.joint); } g.joint = null; g.still = 0; }

        // ---------------- time warp: a parked craft is kept where it stands, like a landed one
        void Pack(Vessel v)
        {
            var g = Of(v); if (g == null || g.joint == null || g.floor == null) return;
            g.at = g.floor.transform.InverseTransformPoint(g.root.transform.position); g.turn = Quaternion.Inverse(g.floor.transform.rotation) * g.root.transform.rotation; g.railed = true;
            v.Landed = true; v.situation = Vessel.Situations.LANDED; v.skipGroundPositioning = true; Release(g);
        }
        void Unpack(Vessel v) { var g = Of(v); if (g != null && g.railed) v.skipGroundPositioning = true; }
        void Settle(Guest g)
        {
            var f = g.floor.transform; g.v.IgnoreGForces(20); g.v.SetRotation(f.rotation * g.turn); g.v.SetPosition(f.TransformPoint(g.at));
            for (int i = 0; i < g.v.parts.Count; i++) { var r = g.v.parts[i].rb; if (r != null) { r.velocity = g.floor.rb.GetPointVelocity(r.worldCenterOfMass); r.angularVelocity = g.floor.rb.angularVelocity; } }
            g.railed = false; g.still = .8f;
        }

        // ---------------- moving a whole craft without straining it: every part gets the same change of speed
        /// <summary>dir: way to go; speed: over the deck along it; off: metres right of the line; k: strongest change along the line, m/s per step.</summary>
        public void Push(Guest g, Vector3 dir, float speed, float off, float k, bool down)
        {
            Vector3 up = Up, com = g.v.CoM, side = Vector3.Cross(up, dir), rel = g.root.rb.velocity + Vector3.Cross(g.root.rb.angularVelocity, com - g.root.rb.worldCenterOfMass) - part.rb.GetPointVelocity(com);
            var dv = dir * Mathf.Clamp(speed - Vector3.Dot(rel, dir), -k, k) + side * Mathf.Clamp(Mathf.Clamp(-off * 2f, -1.5f, 1.5f) - Vector3.Dot(rel, side), -.4f, .4f);
            float rise = Vector3.Dot(rel, up); if (down && rise > .3f) dv -= up * (rise - .3f);
            float yaw = Vector3.SignedAngle(Vector3.ProjectOnPlane(g.v.ReferenceTransform.up, up), dir, up) * Mathf.Deg2Rad;
            float spin = Mathf.Clamp(Mathf.Clamp(yaw * 2f, -.4f, .4f) - Vector3.Dot(g.root.rb.angularVelocity - part.rb.angularVelocity, up), -.15f, .15f); var dw = up * spin;
            for (int i = 0; i < g.v.parts.Count; i++)
            {
                var r = g.v.parts[i].rb; if (r == null) continue;
                r.AddForce(dv + Vector3.Cross(dw, r.worldCenterOfMass - com), ForceMode.VelocityChange); r.AddTorque(dw, ForceMode.VelocityChange);
            }
            g.v.IgnoreGForces(3);
        }

        /// <summary>For other plugins: sends a craft that stands behind a catapult off the deck.</summary>
        public static bool Launch(Vessel v)
        {
            foreach (var d in All) foreach (var c in d.part.FindModulesImplementing<ModuleELECatapult>()) if (c.Hook(v)) { c.orders = true; return true; }
            return false;
        }

        /// <summary>Speed of the ship under a kerbal's boots.</summary>
        public static bool Under(Vessel eva, out Vector3 speed)
        {
            speed = Vector3.zero; if (All.Count == 0) return false; var h = eva.HeightFromSurfaceHit; if (h.collider == null || h.distance > 1.3f) return false; var rb = h.collider.attachedRigidbody; if (rb == null) return false;
            for (int i = 0; i < All.Count; i++)
            {
                var d = All[i]; if (d.vessel == null || d.vessel.packed || !d.Owns(rb)) continue; speed = rb.GetPointVelocity(eva.transform.position);
                for (int k = 0; k < d.lifts.Length; k++) if (d.lifts[k].Speed != 0 && d.lifts[k].IsPlatform(h.collider)) speed += d.Up * d.lifts[k].Speed;
                return true;
            }
            return false;
        }
        Rigidbody last; bool lastOwn;
        bool Owns(Rigidbody rb) { if (rb == last) return lastOwn; last = rb; var p = rb.GetComponent<Part>(); return lastOwn = p != null && p.vessel == vessel; }
    }

    /// <summary>KSP sets a walking kerbal's speed in world space, so a moving deck would slide away under it. Here its legs work in the deck's frame.</summary>
    [HarmonyPatch(typeof(KerbalEVA), "UpdateMovement")]
    static class Patch_SeaLegs
    {
        static void Prefix(KerbalEVA __instance, ref Vector3 __state)
        {
            __state = Vector3.zero; if (ModuleELEFlightDeck.All.Count == 0 || __instance.vessel == null || __instance.vessel.packed || __instance.part.rb == null) return;
            if (ModuleELEFlightDeck.Under(__instance.vessel, out var s)) { __state = s; __instance.part.rb.velocity -= s; }
        }
        static void Postfix(KerbalEVA __instance, Vector3 __state) { if (__state != Vector3.zero) __instance.part.rb.velocity += __state; }
    }
    [KSPAddon(KSPAddon.Startup.Instantly, true)] public class Loader : MonoBehaviour { void Awake() => new Harmony("ELESupercarrier").PatchAll(typeof(Loader).Assembly); }

    /// <summary>Chains for saving, leaving the scene or a storm: the craft becomes part of the ship until it is released.</summary>
    public class ModuleELEDeckChains : BDArmory.Avionics.ModuleELETiedown
    {
        [KSPField] public float low = -8.2f;
        public override bool Over(Vector3 world, float slack = 0f) { var p = part.transform.InverseTransformPoint(world); return Mathf.Abs(p.x) < halfWidth + slack && Mathf.Abs(p.y) < halfLength + slack && -p.z > low && -p.z < height + slack; }
        public override void OnStart(StartState s)
        {
            base.OnStart(s); Events["Latch"].guiName = "Chain down all craft (before saving)"; Events["Release"].guiName = "Take off chains"; Events["Drop"].guiActive = Events["Drop"].active = false; Fields["auto"].guiActive = false; Fields["status"].guiName = "Chains";
        }
    }
}
