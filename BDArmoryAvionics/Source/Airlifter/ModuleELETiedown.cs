using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BDArmory.Control;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Cargo floor. Ties down any vehicle whose root part stands inside this section, by joining it to the floor part and chaining
    /// its heavy pieces, and lets it go again on the ground or in the air. Several sections on one aircraft work together.
    /// Section space: part x = right, part y = forward, minus part z = up.
    /// </summary>
    public class ModuleELETiedown : PartModule
    {
        [KSPField] public float halfWidth = 3.85f;
        [KSPField] public float halfLength = 2.5f;
        [KSPField] public float floor = -2.0f;       // height of the deck in part space
        [KSPField] public float height = 4.6f;
        [KSPField] public float maxSpeed = 0.6f;      // fastest a vehicle may be rolling when the chains go on
        [KSPField] public float dropSpeed = 9f;       // how fast the floor rollers push a load out
        [KSPField(guiActive = true, guiName = "Cargo")] public string status = "Empty";
        [KSPField(isPersistant = true, guiActive = true, guiName = "Auto tie-down"), UI_Toggle(disabledText = "Off", enabledText = "On", scene = UI_Scene.Flight)] public bool auto;

        /// <summary>One vehicle on the chains.</summary>
        public class Cargo
        {
            public uint root; public string name; public VesselType type; public bool ready;
            public readonly List<ConfigurableJoint> chains = new();
            public readonly List<PartResource> locked = new();
            public readonly List<KSPWheelController> wheels = new();
            public readonly List<ModuleCommand> commands = new();
        }
        public readonly List<Cargo> loads = new();
        readonly Dictionary<uint, float> still = new();
        readonly HashSet<uint> letGo = new();        // released here; auto leaves it alone until it has left the floor
        float next;

        static void Say(string s) => ScreenMessages.PostScreenMessage(s, 4f, ScreenMessageStyle.UPPER_CENTER);
        public static IEnumerable<ModuleELETiedown> On(Vessel v) => v == null ? Enumerable.Empty<ModuleELETiedown>() : v.FindPartModulesImplementing<ModuleELETiedown>();
        public static int Count(Vessel v) => On(v).Sum(t => t.loads.Count);

        /// <summary>Is this spot above my deck?</summary>
        public virtual bool Over(Vector3 world, float slack = 0f)
        {
            var p = part.transform.InverseTransformPoint(world); float up = -p.z - floor;
            return Mathf.Abs(p.x) < halfWidth + slack && Mathf.Abs(p.y) <= halfLength + slack && up > -0.3f && up < height + slack;
        }
        /// <summary>Vehicles standing on this section and not tied to the aircraft yet.</summary>
        public IEnumerable<Vessel> Waiting()
        {
            foreach (var v in FlightGlobals.VesselsLoaded.ToArray())
                if (v != null && v != vessel && !v.isEVA && !v.packed && v.rootPart != null && Over(v.rootPart.transform.position)) yield return v;
        }

        // ---------------- tying down
        [KSPEvent(guiActive = true, guiName = "Tie down cargo", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 40f)]
        public void Latch()
        {
            int n = 0; string why = null;
            foreach (var t in On(vessel).ToArray()) foreach (var v in t.Waiting().ToArray()) { var e = t.Tie(v); if (e == null) n++; else why = e; }
            Say(n > 0 ? $"{n} vehicle{(n == 1 ? "" : "s")} tied down" : why ?? "Nothing to tie down in the hold");
        }

        /// <summary>Returns null when it worked, otherwise what stopped it.</summary>
        public string Tie(Vessel v)
        {
            if (vessel.packed || v.packed) return "Leave time warp first";
            if ((v.rootPart.Rigidbody.velocity - part.Rigidbody.velocity).magnitude > maxSpeed) return v.vesselName + " is still moving";
            var root = v.rootPart;
            var load = new Cargo { root = root.flightID, name = v.vesselName, type = v.vesselType };
            var plane = vessel; bool drove = v == FlightGlobals.ActiveVessel;
            foreach (var wm in v.FindPartModulesImplementing<MissileFire>()) if (wm.guardMode) wm.ToggleGuardMode();
            GameEvents.onActiveJointNeedUpdate.Fire(plane); GameEvents.onActiveJointNeedUpdate.Fire(v);
            v.IgnoreGForces(20); plane.IgnoreGForces(20);
            var parts = v.parts.ToArray();
            root.Couple(part);
            loads.Add(load);
            if (drove) { FlightGlobals.ForceSetActiveVessel(plane); FlightInputHandler.SetNeutralControls(); }
            foreach (var p in parts)
            {
                if (!FlightGlobals.PersistentLoadedPartIds.ContainsKey(p.persistentId)) FlightGlobals.PersistentLoadedPartIds.Add(p.persistentId, p);
                if (p.protoPartSnapshot != null && !FlightGlobals.PersistentUnloadedPartIds.ContainsKey(p.protoPartSnapshot.persistentId)) FlightGlobals.PersistentUnloadedPartIds.Add(p.protoPartSnapshot.persistentId, p.protoPartSnapshot);
            }
            Secure(load);
            Debug.Log($"[BDArmoryAvionics]: tied down {load.name} on {part.partInfo.name}");
            return null;
        }

        static void Tree(Part p, List<Part> into) { into.Add(p); foreach (var c in p.children) Tree(c, into); }
        public List<Part> PartsOf(Cargo l) { var list = new List<Part>(); var r = vessel[l.root]; if (r != null) Tree(r, list); return list; }

        /// <summary>Chains, wheels off, fuel locked. Runs after tying down and again whenever the aircraft is loaded.</summary>
        void Secure(Cargo l)
        {
            var root = vessel[l.root];
            if (root == null) return;
            if (root.attachJoint != null) root.attachJoint.SetUnbreakable(true, true);
            foreach (var p in PartsOf(l))
            {
                foreach (var w in p.FindModulesImplementing<ModuleWheelBase>()) if (w.Wheel != null) { w.Wheel.enabled = false; l.wheels.Add(w.Wheel); }
                // the aircraft's engines would otherwise drink the truck's tank
                foreach (var r in p.Resources) if (r.flowState && r.info.density > 0) { r.flowState = false; l.locked.Add(r); }
                var truck = p.FindModuleImplementing<ModuleELETruck>(); if (truck != null) truck.running = false;
                if (p == root || p.Rigidbody == null || p.physicalSignificance != Part.PhysicalSignificance.FULL || p.mass < 0.8f || p.FindModuleImplementing<ModuleWheelBase>() != null) continue;
                var j = p.gameObject.AddComponent<ConfigurableJoint>();
                j.connectedBody = part.Rigidbody;
                j.xMotion = j.yMotion = j.zMotion = j.angularXMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Locked;
                j.breakForce = j.breakTorque = float.PositiveInfinity;
                l.chains.Add(j);
            }
            l.ready = true;
        }
        void Unsecure(Cargo l)
        {
            foreach (var j in l.chains) if (j != null) { j.connectedBody = null; DestroyImmediate(j); }
            foreach (var w in l.wheels) if (w != null) w.enabled = true;
            foreach (var r in l.locked) if (r != null) r.flowState = true;
            l.chains.Clear(); l.wheels.Clear(); l.locked.Clear(); l.ready = false;
        }

        // ---------------- letting go
        [KSPEvent(guiActive = true, guiName = "Release cargo", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 40f)]
        public void Release()
        {
            int n = 0; foreach (var t in On(vessel).ToArray()) foreach (var l in t.loads.ToArray()) if (t.Free(l) != null) n++;
            Say(n > 0 ? $"{n} vehicle{(n == 1 ? "" : "s")} released" : "Nothing is tied down");
        }
        /// <summary>Lets one vehicle go and returns it.</summary>
        public Vessel Free(Cargo l)
        {
            var root = vessel != null ? vessel[l.root] : null;
            loads.Remove(l); Unsecure(l);
            if (root == null || root.parent != part) return null;
            var speed = part.Rigidbody.velocity; var all = new List<Part>(); Tree(root, all);
            vessel.IgnoreGForces(20);
            root.Undock(new DockedVesselInfo { name = l.name, vesselType = l.type, rootPartUId = l.root });
            var v = root.vessel;
            v.vesselName = l.name; v.vesselType = l.type; v.IgnoreGForces(20);
            v.ActionGroups.SetGroup(KSPActionGroup.Brakes, true);
            foreach (var p in all) if (p.Rigidbody != null) p.Rigidbody.velocity = speed;
            letGo.Add(v.persistentId);
            Debug.Log($"[BDArmoryAvionics]: released {l.name}");
            return v;
        }

        [KSPEvent(guiActive = true, guiName = "Airdrop cargo")]
        public void Drop()
        {
            var ramp = vessel.FindPartModuleImplementing<ModuleELERamp>();
            if (ramp != null && ramp.angle < ramp.levelAngle - 4f) { Say("Open the ramp first"); return; }
            var all = On(vessel).SelectMany(t => t.loads.Select(l => (t, l))).ToList();
            if (all.Count == 0) { Say("Nothing is tied down"); return; }
            // furthest aft goes first; two in the same row leave one after the other
            var o = vessel.ReferenceTransform.up;
            all = all.OrderBy(x => Vector3.Dot(x.t.vessel[x.l.root] != null ? x.t.vessel[x.l.root].transform.position : Vector3.zero, o)).ToList();
            StartCoroutine(DropAll(all, ramp));
        }
        IEnumerator DropAll(List<(ModuleELETiedown t, Cargo l)> all, ModuleELERamp ramp)
        {
            foreach (var (t, l) in all)
            {
                if (vessel == null) yield break;
                var v = t.Free(l); if (v == null) continue;
                v.ActionGroups.SetGroup(KSPActionGroup.Brakes, false);
                Say("Load away: " + l.name);
                // the rails carry the load straight and level until all of it is behind the ramp, so its nose cannot tip up into the tail
                var me = part.transform; var root = v.rootPart; float end = Time.time + 12f, push = 0f;
                var pose = Quaternion.Inverse(me.rotation) * root.transform.rotation; var at = me.InverseTransformPoint(root.transform.position);
                float front = 0f; foreach (var p in v.parts) front = Mathf.Max(front, me.InverseTransformPoint(p.transform.position).y - at.y);
                float edge = (ramp != null ? me.InverseTransformPoint(ramp.part.transform.position).y - 7f : -14f) - front - 2f;
                while (v != null && v.rootPart == root && vessel != null && part.Rigidbody != null && Time.time < end)
                {
                    var now = me.InverseTransformPoint(root.transform.position); if (now.y < edge) break;
                    push = Mathf.Min(dropSpeed, push + 8f * Time.fixedDeltaTime);
                    var fix = me.rotation * pose * Quaternion.Inverse(root.transform.rotation); fix.ToAngleAxis(out var ang, out var axis); if (ang > 180f) ang -= 360f;
                    var spin = part.Rigidbody.angularVelocity + (Mathf.Abs(ang) < .01f ? Vector3.zero : axis.normalized * Mathf.Clamp(ang * Mathf.Deg2Rad * 4f, -.5f, .5f));
                    var slide = me.TransformDirection(new Vector3(Mathf.Clamp((at.x - now.x) * 5f, -1f, 1f), -push, Mathf.Clamp((at.z - now.z) * 5f, -1f, 1f)));
                    var hub = root.Rigidbody.worldCenterOfMass; var carry = part.Rigidbody.GetPointVelocity(hub) + slide;
                    foreach (var p in v.parts) if (p.rb != null) { p.rb.angularVelocity = spin; p.rb.velocity = carry + Vector3.Cross(spin, p.rb.worldCenterOfMass - hub); }
                    yield return new WaitForFixedUpdate();
                }
                if (v != null && !vessel.LandedOrSplashed) DropChute.On(v); yield return new WaitForSeconds(0.6f);
            }
        }

        [KSPAction("Tie down cargo", KSPActionGroup.Custom02)] public void LatchAction(KSPActionParam p) => Latch();
        [KSPAction("Release cargo", KSPActionGroup.Custom03)] public void ReleaseAction(KSPActionParam p) => Release();
        [KSPAction("Airdrop cargo")] public void DropAction(KSPActionParam p) => Drop();

        // ---------------- keeping it going
        public void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed) return;
            foreach (var l in loads) if (!l.ready) Secure(l);
            if (Time.time < next) return;
            next = Time.time + 0.5f;
            for (int i = loads.Count - 1; i >= 0; i--) { var r = vessel[loads[i].root]; if (r == null || r.vessel != vessel) { Unsecure(loads[i]); loads.RemoveAt(i); } }
            var here = Waiting().ToList();
            status = loads.Count > 0 ? "Tied: " + string.Join(", ", loads.Select(l => l.name)) : here.Count > 0 ? here[0].vesselName + " (loose)" : "Empty";
            letGo.RemoveWhere(id => here.All(v => v.persistentId != id));
            if (!auto) { still.Clear(); return; }
            foreach (var v in here)
            {
                if (letGo.Contains(v.persistentId)) continue;
                bool slow = (v.rootPart.Rigidbody.velocity - part.Rigidbody.velocity).magnitude < 0.08f && v.ActionGroups[KSPActionGroup.Brakes];
                if (!slow) { still.Remove(v.persistentId); continue; }
                if (!still.TryGetValue(v.persistentId, out float t0)) still[v.persistentId] = Time.time;
                else if (Time.time - t0 > 2f) { still.Remove(v.persistentId); if (Tie(v) == null) Say(v.vesselName + " tied down"); break; }
            }
        }
        // wheels and joints are rebuilt by KSP when time warp ends
        public void Awaken(Vessel v) { if (v == vessel) foreach (var l in loads) if (l.ready) { Unsecure(l); } }
        public override void OnStart(StartState state) { if (HighLogic.LoadedSceneIsFlight) GameEvents.onVesselGoOffRails.Add(Awaken); }
        void OnDestroy() => GameEvents.onVesselGoOffRails.Remove(Awaken);

        public override void OnSave(ConfigNode node)
        {
            foreach (var l in loads) { var n = node.AddNode("TIED"); n.AddValue("root", l.root); n.AddValue("name", l.name); n.AddValue("type", l.type.ToString()); 
                foreach (var r in l.locked) if (r != null && r.part != null) n.AddValue("tank", r.part.flightID + "," + r.resourceName); }
        }
        public override void OnLoad(ConfigNode node)
        {
            if (!node.HasNode("TIED")) return;
            loads.Clear();
            foreach (var n in node.GetNodes("TIED"))
            {
                var l = new Cargo { name = n.GetValue("name") }; uint.TryParse(n.GetValue("root"), out l.root); System.Enum.TryParse(n.GetValue("type"), out l.type);
                loads.Add(l); foreach (var t in n.GetValues("tank")) { var s = t.Split(','); if (uint.TryParse(s[0], out uint id)) tanks.Add((l, id, s[1])); }
            }
        }
        readonly List<(Cargo, uint, string)> tanks = new();
        // a saved tank comes back switched off; remember that the chains did it
        public override void OnStartFinished(StartState state)
        {
            if (vessel == null) return;
            foreach (var (l, id, res) in tanks) { var p = vessel[id]; var r = p != null ? p.Resources[res] : null; if (r != null) r.flowState = true; }
            tanks.Clear();
        }
    }

    /// <summary>Cargo ramp: shut, level for airdrops, or down until its edge rests on the ground.</summary>
    public class ModuleELERamp : PartModule
    {
        [KSPField] public string rampName = "ramp";
        [KSPField] public string toeName = "rampToe";
        [KSPField] public float levelAngle = 39.5f;
        [KSPField] public float maxAngle = 60f;
        [KSPField] public float speed = 9f;                 // degrees a second
        [KSPField] public string sound = "";
        [KSPField(isPersistant = true)] public float angle;
        [KSPField(isPersistant = true)] public int want;    // 0 shut, 1 level, 2 down
        [KSPField(guiActive = true, guiName = "Ramp")] public string status = "Shut";
        Transform ramp, toe; Quaternion rest; 

        public override void OnStart(StartState state)
        {
            ramp = part.FindModelTransform(rampName); toe = part.FindModelTransform(toeName);
            if (ramp != null) { rest = ramp.localRotation; Pose(); }
        }
        void Pose() => ramp.localRotation = rest * Quaternion.AngleAxis(-angle, Vector3.right);     // part z points down

        public bool Open => want != 0;
        [KSPEvent(guiActive = true, guiActiveEditor = true, guiName = "Toggle ramp", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 40f)]
        public void Toggle() => want = want != 0 ? 0 : HighLogic.LoadedSceneIsFlight && !vessel.LandedOrSplashed ? 1 : 2;
        [KSPAction("Toggle ramp", KSPActionGroup.Custom01)] public void ToggleAction(KSPActionParam p) => Toggle();

        List<ModuleWheelBase> mains;
        /// <summary>True when the ramp holds the tail so high that no main wheel touches the ground.</summary>
        bool Propped()
        {
            if (!vessel.LandedOrSplashed) return false;
            mains ??= vessel.FindPartModulesImplementing<ModuleWheelBase>().Where(w => w.part.partInfo.name.Contains("LiftGearMain")).ToList();
            bool any = false;
            foreach (var w in mains) { if (w == null || w.vessel != vessel) continue; if (w.isGrounded) return false; any = true; }
            return any;
        }

        /// <summary>Distance from the ramp's edge down to whatever is under it.</summary>
        float Clearance()
        {
            if (toe == null) return 99f;
            float best = 99f; var up = -FlightGlobals.getGeeForceAtPosition(toe.position).normalized;
            for (int s = -1; s <= 1; s++)
                foreach (var h in Physics.RaycastAll(toe.position + part.transform.right * (s * 3f) + up * 1.5f, -up, 12f, LayerUtil.DefaultEquivalent | (1 << 15), QueryTriggerInteraction.Ignore))
                {
                    var p = h.collider.GetComponentInParent<Part>();
                    if (p != null) continue;
                    best = Mathf.Min(best, h.distance - 1.5f);
                }
            return best;
        }
        void FixedUpdate()
        {
            if (ramp == null) return;
            float goal = want == 0 ? 0f : want == 1 ? levelAngle : maxAngle, step = speed * Time.fixedDeltaTime;
            if (HighLogic.LoadedSceneIsFlight && !vessel.packed && want == 2)
            {
                float c = Clearance();
                if (c < 0.02f) goal = Mathf.Max(levelAngle, angle - (c < -0.02f ? step * 0.4f : 0f));        // resting: ease up if the edge digs in
                if (c < 0.08f && Propped()) goal = Mathf.Max(levelAngle, angle - step * 0.5f);               // carrying the aircraft: let her down on her wheels
                if (c >= 0.02f && c < 0.6f) step *= Mathf.Clamp(c / 0.6f, 0.08f, 1f);
            }
            if (Mathf.Abs(goal - angle) > 1e-3f) { angle = Mathf.MoveTowards(angle, goal, step); Pose(); }
            status = want == 0 ? angle < 0.5f ? "Shut" : "Closing" : Mathf.Abs(goal - angle) > 0.5f ? "Opening" : want == 1 ? "Level" : "Down";
        }
        public override void OnUpdate()
        {
            if (vessel != null && want == 2 && !vessel.LandedOrSplashed && vessel.heightFromTerrain > 15f) want = 1;
            // rolling with the ramp on the ground drags the tail and stops the nose coming up
            if (vessel != null && want == 2 && vessel.LandedOrSplashed && vessel.srfSpeed > 3.0)
            {
                want = 0; ScreenMessages.PostScreenMessage("Ramp closing: the aircraft is moving", 5f, ScreenMessageStyle.UPPER_CENTER);
            }
        }
    }

    /// <summary>Lamps in the hold, on the light group or by their own switch.</summary>
    public class ModuleELEHoldLights : PartModule
    {
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Hold lights"), UI_Toggle(disabledText = "Off", enabledText = "On", scene = UI_Scene.All)] public bool on = true;
        [KSPField] public string lightName = "holdLight";
        List<Light> lights; bool shown = true;
        public override void OnStart(StartState state) => lights = part.FindModelComponents<Light>().Where(l => l.name.StartsWith(lightName)).ToList();
        void Update() { if (lights == null || shown == on) return; shown = on; foreach (var l in lights) if (l != null) l.enabled = on; }
        [KSPAction("Toggle hold lights")] public void Toggle(KSPActionParam p) => on = !on;
    }
}
