using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using BDArmory.Control;
using BDArmory.WeaponMounts;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    /// <summary>A place a munition hangs or sits: a pylon, rail, bay node, launcher tube, or a position on a loader's rack.</summary>
    public class Hardpoint
    {
        public Part parent; public string node;      // null when the munition is stuck to the surface
        public Vector3 at, outward, nose;            // in the parent part's space, launcher at rest
        public bool axial;                           // the munition is held by its tail and slides in along its length
        public string asBuilt = "";                  // what hung here when the craft was first seen
        public Part held;

        /// <summary>Same on every copy of the craft, so a saved loadout fits all of them.</summary>
        public string Key => Id(parent.craftID, node, at);
        public string Memory => Id(parent.flightID, node, at);
        static string Id(uint p, string n, Vector3 a) => p + "/" + (n ?? $"srf{Mathf.RoundToInt(a.x * 20)}_{Mathf.RoundToInt(a.y * 20)}_{Mathf.RoundToInt(a.z * 20)}");
        public Vector3 World => parent.transform.TransformPoint(at);
        public Vector3 Out => parent.transform.TransformDirection(outward);
        public Vector3 Nose => parent.transform.TransformDirection(nose);
    }

    /// <summary>Finds the hardpoints of a vessel and moves real munition parts between them.</summary>
    public static class Hardpoints
    {
        static readonly Regex Named = new("^(rail|tube|cell|missile|rack|pylon|bay|hardpoint|weapon)\\d*$", RegexOptions.IgnoreCase);
        /// <summary>Hardpoints seen holding something, by parent part. Kept in the save.</summary>
        public static readonly Dictionary<uint, List<ConfigNode>> Seen = new();

        public static MissileLauncher Munition(Part p)
        {
            var ml = p != null ? p.FindModuleImplementing<MissileLauncher>() : null;
            // pods and launch cells with munitions of their own inside are launchers, not something to hang on a pylon
            return ml == null || ml.HasFired || p.FindModuleImplementing<MultiMissileLauncher>() != null || p.FindModuleImplementing<MissileTurret>() != null ? null : ml;
        }
        public static string Title(string part) => PartLoader.getPartInfoByName(part)?.title ?? part;
        public static Vector3 NoseOf(Part m) { var t = m.FindModelTransform("missileTransform"); return t != null ? m.transform.InverseTransformDirection(t.forward) : Vector3.forward; }
        static bool Rack(Part p) => p.FindModuleImplementing<ModuleELELoader>() != null;

        static Hardpoint Of(Part m)
        {
            var p = m.parent; var pn = p.FindAttachNodeByPart(m); var own = m.FindAttachNodeByPart(p) ?? m.srfAttachNode;
            var h = new Hardpoint { parent = p, held = m, node = pn != null && pn != p.srfAttachNode ? pn.id : null, asBuilt = m.partInfo.name };
            var nose = m.transform.TransformDirection(NoseOf(m)); var dir = own != null && own.orientation.sqrMagnitude > .01f ? m.transform.TransformDirection(own.orientation.normalized) : m.transform.up;
            h.axial = Mathf.Abs(Vector3.Dot(dir, nose)) > .7f;
            h.at = p.transform.InverseTransformPoint(own != null ? m.transform.TransformPoint(own.position) : m.transform.position);
            h.outward = p.transform.InverseTransformDirection(-dir); h.nose = p.transform.InverseTransformDirection(nose);
            return h;
        }

        public static List<Hardpoint> On(Vessel v, bool rack = false)
        {
            var list = new List<Hardpoint>();
            if (v == null || !v.loaded) return list;
            foreach (var p in v.parts)
            {
                if (Rack(p) != rack || p.FindModuleImplementing<BDRotaryRail>() != null) continue;
                var here = new List<Hardpoint>();
                foreach (var c in p.children) if (Munition(c) != null) here.Add(Of(c));
                if (!rack)
                {
                    foreach (var h in here) Remember(h);
                    if (Seen.TryGetValue(p.flightID, out var old)) foreach (var n in old)
                    {
                        var h = Read(n, p); var now = here.FirstOrDefault(q => q.Memory == h.Memory);
                        if (now != null) { now.asBuilt = h.asBuilt; continue; }
                        var an = h.node == null ? null : p.FindAttachNode(h.node);
                        if (an != null && an.attachedPart != null) continue;       // something else is there now
                        here.Add(h);
                    }
                }
                foreach (var n in p.attachNodes)
                {
                    if (n.attachedPart != null || here.Any(h => h.node == n.id)) continue;
                    bool rail = p.FindModuleImplementing<BDAdjustableRail>() != null && n.id == "bottom" && p.children.Count == 0 && here.Count == 0;
                    if (!rail && !Named.IsMatch(n.id) && !(n.id.StartsWith("mount") && p.FindModuleImplementing<ModuleELEBay>() != null)) continue;
                    here.Add(FromNode(p, n));
                }
                list.AddRange(here);
            }
            return list;
        }

        static Hardpoint FromNode(Part p, AttachNode n)
        {
            var o = n.orientation.normalized; var turret = p.FindModuleImplementing<MissileTurret>();
            var fwd = turret != null && p.FindModelTransform(turret.finalTransformName) is Transform f ? f.forward : p.vessel.ReferenceTransform.up;
            var lf = p.transform.InverseTransformDirection(fwd);
            // a node looking along the launcher, or straight up out of a deck, takes the munition by its tail
            bool cell = n.id.StartsWith("cell"); bool axial = cell || Vector3.Dot(o, lf) > .7f;
            return new Hardpoint { parent = p, node = n.id, at = n.position, outward = o, axial = axial, nose = axial ? o : Vector3.ProjectOnPlane(lf, o).normalized };
        }

        // ---------------- memory
        static readonly System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
        static void Remember(Hardpoint h)
        {
            if (!Seen.TryGetValue(h.parent.flightID, out var l)) Seen[h.parent.flightID] = l = new();
            if (l.Any(n => Read(n, h.parent).Memory == h.Memory)) return;
            var c = new ConfigNode("SLOT"); c.AddValue("part", h.parent.flightID); if (h.node != null) c.AddValue("node", h.node);
            c.AddValue("at", ConfigNode.WriteVector(h.at)); c.AddValue("out", ConfigNode.WriteVector(h.outward)); c.AddValue("nose", ConfigNode.WriteVector(h.nose)); c.AddValue("axial", h.axial); c.AddValue("munition", h.asBuilt); l.Add(c);
        }
        static Hardpoint Read(ConfigNode n, Part p) => new() { parent = p, node = n.GetValue("node"), at = ConfigNode.ParseVector3(n.GetValue("at")), outward = ConfigNode.ParseVector3(n.GetValue("out")), nose = ConfigNode.ParseVector3(n.GetValue("nose")), axial = n.GetValue("axial") == "True", asBuilt = n.GetValue("munition") ?? "" };

        // ---------------- fitting
        /// <summary>The munition's own node for this hardpoint; null means it is held by its body.</summary>
        public static AttachNode OwnNode(Part m, Hardpoint h)
        {
            var nose = NoseOf(m);
            if (h.axial) return m.attachNodes.FirstOrDefault(n => Vector3.Dot(n.orientation.normalized, nose) < -.7f);
            var top = m.attachNodes.FirstOrDefault(n => n.id == "top" && Mathf.Abs(Vector3.Dot(n.orientation.normalized, nose)) < .5f);
            var srf = m.srfAttachNode != null && m.srfAttachNode.orientation.sqrMagnitude > .01f && Mathf.Abs(Vector3.Dot(m.srfAttachNode.orientation.normalized, nose)) < .5f ? m.srfAttachNode : null;
            return h.node != null ? top ?? srf : srf ?? top;
        }
        /// <summary>Size of the munition along its nose, and its widest across.</summary>
        public static Bounds Size(Part m)
        {
            var b = new Bounds(); bool any = false;
            foreach (var r in m.FindModelComponents<MeshFilter>())
            {
                if (r.sharedMesh == null) continue; var mb = r.sharedMesh.bounds; var rr = r.GetComponent<Renderer>(); if (rr == null) continue;
                for (int i = 0; i < 8; i++)
                {
                    var q = m.transform.InverseTransformPoint(r.transform.TransformPoint(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
                    if (!any) { b = new Bounds(q, Vector3.zero); any = true; } else b.Encapsulate(q);
                }
            }
            return b;
        }
        public static float Length(Part m) { var s = Size(m).size; var n = NoseOf(m); return Mathf.Abs(Vector3.Dot(s, new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z)))); }

        /// <summary>Where the munition part ends up when it hangs here, in the parent part's space.</summary>
        public static Pose Fit(Part m, Hardpoint h)
        {
            var own = OwnNode(m, h); var nose = NoseOf(m); Vector3 pos, up, wantUp;
            if (h.axial)
            {
                pos = own != null ? own.position : Size(m).center - nose * Length(m) / 2f;
                up = Mathf.Abs(Vector3.Dot(nose, Vector3.up)) < .7f ? Vector3.up : Vector3.back;
                wantUp = -h.parent.transform.InverseTransformDirection(h.parent.vessel.ReferenceTransform.forward); if (Mathf.Abs(Vector3.Dot(wantUp, h.nose)) > .9f) wantUp = h.parent.transform.InverseTransformDirection(h.parent.vessel.ReferenceTransform.up);
            }
            else { pos = own != null ? own.position : Vector3.zero; up = own != null ? own.orientation.normalized : Vector3.up; wantUp = -h.outward; }
            var rot = Quaternion.LookRotation(h.nose, wantUp) * Quaternion.Inverse(Quaternion.LookRotation(nose, up));
            return new Pose(h.at - rot * pos, rot);
        }

        // ---------------- moving the real part
        static void Clear(Part m, Part p)
        {
            foreach (var n in p.attachNodes) if (n.attachedPart == m) n.attachedPart = null;
            foreach (var n in m.attachNodes) if (n.attachedPart == p) n.attachedPart = null;
            if (m.srfAttachNode != null && m.srfAttachNode.attachedPart == p) m.srfAttachNode.attachedPart = null;
            foreach (var s in m.symmetryCounterparts.ToArray()) if (s != null) s.symmetryCounterparts.Remove(m);
            m.symmetryCounterparts.Clear();
        }
        static void Refresh(Vessel v)
        {
            if (v == null) return;
            foreach (var t in v.FindPartModulesImplementing<MissileTurret>()) t.UpdateMissileChildren();
            foreach (var r in v.FindPartModulesImplementing<BDDeployableRail>()) r.UpdateChildrenPos();
            foreach (var w in v.FindPartModulesImplementing<MissileFire>()) w.UpdateList();
        }

        /// <summary>Takes the munition off whatever holds it. It is a vessel of its own, held still, until it is put somewhere.</summary>
        static void Take(Part m)
        {
            var from = m.vessel; var p = m.parent; Calm(from);
            GameEvents.onActiveJointNeedUpdate.Fire(from); from.IgnoreGForces(20);
            var ml = m.FindModuleImplementing<MissileLauncher>(); if (ml != null) { ml.missileTurret = null; ml.deployableRail = null; ml.inCargoBay = false; }
            m.decouple(); Clear(m, p);
            foreach (var t in from.FindPartModulesImplementing<MissileTurret>()) t.UpdateMissileChildren();        // or it goes on putting the munition back in its place
            if (m.vessel != null) { m.vessel.IgnoreGForces(20); m.vessel.vesselType = VesselType.DroppedPart; }
            if (m.rb != null) m.rb.isKinematic = true;
            foreach (var c in m.GetComponentsInChildren<Collider>()) if (from.rootPart != null) foreach (var q in from.parts) foreach (var d in q.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, d, true);
        }
        /// <summary>KSP takes the jolt of a changed load for a crash and blows the parked vehicle up; it looks away while munitions change hands.</summary>
        static void Calm(Vessel v) { if (v == null) return; v.IgnoreGForces(30); foreach (var p in v.parts) { var c = p.collisionEnhancer; if (c != null) c.framesToSkip = Mathf.Max(c.framesToSkip, 30); } }
        static void Put(Part m, Hardpoint h)
        {
            var to = h.parent; var fit = Fit(m, h);
            // before it arrives: fins may stand in the bed or against the next munition
            var mine = m.GetComponentsInChildren<Collider>(); foreach (var q in to.vessel.parts) foreach (var d in q.GetComponentsInChildren<Collider>()) foreach (var c in mine) if (c != d) Physics.IgnoreCollision(c, d, true);
            var own = OwnNode(m, h) ?? m.srfAttachNode; var theirs = h.node == null ? null : to.FindAttachNode(h.node);
            m.vessel.SetRotation(to.transform.rotation * fit.rotation); m.vessel.SetPosition(to.transform.TransformPoint(fit.position), true);
            m.transform.SetPositionAndRotation(to.transform.TransformPoint(fit.position), to.transform.rotation * fit.rotation);
            if (m.rb != null) { m.rb.isKinematic = false; m.rb.velocity = to.Rigidbody.velocity; m.rb.angularVelocity = Vector3.zero; }
            if (own != null) { own.attachedPart = to; own.attachedPartId = to.flightID; }
            if (theirs != null) { theirs.attachedPart = m; theirs.attachedPartId = m.flightID; }
            m.attachMode = own == null || own == m.srfAttachNode ? AttachModes.SRF_ATTACH : AttachModes.STACK;
            GameEvents.onActiveJointNeedUpdate.Fire(to.vessel); to.vessel.IgnoreGForces(20);
            var all = m.vessel.parts.ToArray();
            m.Couple(to);
            foreach (var p in all)
            {
                if (!FlightGlobals.PersistentLoadedPartIds.ContainsKey(p.persistentId)) FlightGlobals.PersistentLoadedPartIds.Add(p.persistentId, p);
                if (p.protoPartSnapshot != null && !FlightGlobals.PersistentUnloadedPartIds.ContainsKey(p.protoPartSnapshot.persistentId)) FlightGlobals.PersistentUnloadedPartIds.Add(p.protoPartSnapshot.persistentId, p.protoPartSnapshot);
            }
            h.held = m; Calm(to.vessel);
        }

        /// <summary>Set while munitions are put away: they are not destroyed, so no wreckage or blast.</summary>
        public static bool Quiet;
        [HarmonyLib.HarmonyPatch(typeof(VolumetricExplosionFX.Ksp.FlightController), "OnWillDie")] static class Patch_QuietBefore { static bool Prefix() => !Quiet; }
        [HarmonyLib.HarmonyPatch(typeof(VolumetricExplosionFX.Ksp.FlightController), "OnDie")] static class Patch_QuietAfter { static bool Prefix() => !Quiet; }

        /// <summary>The munition's looks without the part. Works on a part in flight and on a prefab.</summary>
        public static GameObject Looks(Part m)
        {
            var g = new GameObject("loaderMunition"); g.transform.SetPositionAndRotation(m.transform.position, m.transform.rotation); var model = m.transform.Find("model"); if (model == null) return g;
            var c = Object.Instantiate(model.gameObject, model.position, model.rotation, g.transform); c.transform.localScale = model.localScale; c.SetActive(true);
            foreach (var k in c.GetComponentsInChildren<Component>(true)) if (k != null && !(k is Transform || k is MeshFilter || k is Renderer)) Object.DestroyImmediate(k);
            foreach (var r in c.GetComponentsInChildren<Renderer>(true)) if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) r.enabled = false;
            return g;
        }

        /// <summary>Makes a new munition and puts it on a free hardpoint. Uses BDArmory's own rearming code to build the part.</summary>
        public static IEnumerator Create(string name, Hardpoint to)
        {
            var info = PartLoader.getPartInfoByName(name); if (info == null || to.parent == null || to.held != null) yield break;
            var fit = Fit(info.partPrefab, to); var t = to.parent.transform; var m = ModuleMissileRearm.CreatePart(ModuleMissileRearm.PartSnapshot(info.partPrefab), t.TransformPoint(fit.position), t.rotation * fit.rotation, to.parent);
            float end = Time.time + 6f; var ml = m.FindModuleImplementing<MissileLauncher>();
            while (m != null && Time.time < end && !(m.started && m.vessel != null && m.vessel != to.parent.vessel && m.rb != null && ml.SetupComplete)) { if (m.rb != null) m.rb.isKinematic = true; yield return new WaitForFixedUpdate(); }
            if (m == null || to.parent == null || m.vessel == null || m.vessel == to.parent.vessel) { Debug.LogWarning($"[BDArmoryAvionics]: could not make {name}"); yield break; }
            foreach (var c in m.GetComponentsInChildren<Collider>()) c.enabled = true;
            var v = to.parent.vessel; Put(m, to); yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate(); Refresh(v);
            Debug.Log($"[BDArmoryAvionics]: {name} from a crate onto {v.vesselName} {to.node}");
        }

        /// <summary>Moves a munition to a hardpoint; with one already there, that one goes where the first came from.</summary>
        public static IEnumerator Exchange(Hardpoint from, Hardpoint to)
        {
            Part a = from.held, b = to.held; Vessel va = from.parent.vessel, vb = to.parent.vessel; var step = new WaitForFixedUpdate();
            if (a != null) Take(a); if (b != null) Take(b);
            yield return step; yield return step;       // lets the old joints go before anything moves
            from.held = to.held = null;
            if (a != null && to.parent != null) Put(a, to);
            if (b != null && from.parent != null) Put(b, from);
            yield return step; yield return step;
            Refresh(va); if (vb != va) Refresh(vb);
            Debug.Log($"[BDArmoryAvionics]: loader moved {(a != null ? a.partInfo.name : "nothing")} to {vb?.vesselName} {to.parent.partInfo.name}/{to.node ?? "surface"}{(b != null ? ", brought back " + b.partInfo.name : "")}");
        }
    }

    /// <summary>Keeps the memory of empty pylons with the save.</summary>
    [KSPScenario(ScenarioCreationOptions.AddToAllGames, GameScenes.FLIGHT, GameScenes.SPACECENTER, GameScenes.TRACKSTATION)]
    public class HardpointScenario : ScenarioModule
    {
        public override void OnLoad(ConfigNode node)
        {
            Hardpoints.Seen.Clear();
            foreach (var n in node.GetNodes("SLOT")) if (uint.TryParse(n.GetValue("part"), out uint id)) { if (!Hardpoints.Seen.TryGetValue(id, out var l)) Hardpoints.Seen[id] = l = new(); l.Add(n); }
        }
        public override void OnSave(ConfigNode node)
        {
            var alive = new HashSet<uint>();
            foreach (var v in FlightGlobals.Vessels) { if (v == null) continue; if (v.loaded) foreach (var p in v.parts) alive.Add(p.flightID); else if (v.protoVessel != null) foreach (var p in v.protoVessel.protoPartSnapshots) alive.Add(p.flightID); }
            foreach (var k in Hardpoints.Seen) if (FlightGlobals.Vessels.Count == 0 || alive.Contains(k.Key)) foreach (var n in k.Value) node.AddNode(n);
        }
        float next;
        void Update()
        {
            if (!HighLogic.LoadedSceneIsFlight || Time.time < next) return; next = Time.time + 3f;
            foreach (var v in FlightGlobals.VesselsLoaded) if (v != null && !v.isEVA && !v.packed && v.parts.Count > 0 && known.Add(v.id)) Hardpoints.On(v);       // sees what every craft carries before it fires
        }
        readonly HashSet<System.Guid> known = new();
    }
}
