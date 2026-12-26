using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

using BDArmory.WeaponMounts;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Rails in a closed weapons bay. BDArmory's own deployable rail decides when they go out and lets the weapons go; this adds what it lacks:
    /// the doors open first, the rails have a length and a reach you can set, only weapons in the bay ride on them (not those under the wings),
    /// and weapons hung on later by a loader are taken along. The place a weapon is attached is always the stowed one.
    /// </summary>
    public class ModuleELERails : BDDeployableRail
    {
        const string G = "elerails";
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Rail length", guiUnits = " m", groupName = G, groupDisplayName = "Bay rails", groupStartCollapsed = true), UI_FloatRange(minValue = .6f, maxValue = 3f, stepIncrement = .1f, scene = UI_Scene.All)] public float length = 1.4f;
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Rail reach", guiUnits = " m", groupName = G), UI_FloatRange(minValue = .05f, maxValue = .42f, stepIncrement = .01f, scene = UI_Scene.All)] public float reach = .34f;
        [KSPField(isPersistant = true, guiActive = false, guiActiveEditor = true, guiName = "Rails forward or back", guiUnits = " m", groupName = G), UI_FloatRange(minValue = -.6f, maxValue = .6f, stepIncrement = .05f, scene = UI_Scene.Editor)] public float shift = 0f;
        [KSPField] public string nodes = "mount", door = "BayDoors"; [KSPField] public int rails = 4; [KSPField] public float baseLength = 1.35f, doorsFirst = .7f; [KSPField] public Vector3 down = Vector3.forward;
        Transform drive, carrier; Vector3 home; bool stowedOnce; int children = -1; float next, moved; ModuleAnimateGeneric doors; readonly List<(Transform t, Vector3 at, bool beam)> pieces = new();
        readonly Dictionary<string, Vector3> nodeAt = new();
        public float Out { get; private set; }

        public override void OnStart(StartState state)
        {
            drive = part.FindModelTransform("railDrive")?.Find("drv"); carrier = part.FindModelTransform(deployTransformName); if (carrier != null) home = carrier.localPosition;
            for (int i = 1; i <= rails; i++) foreach (var n in new[] { "RailBeam", "RailLug", "RailPost" }) { var t = part.FindModelTransform(n + i); if (t != null) pieces.Add((t, t.localPosition, n == "RailBeam")); }
            var prefab = part.partInfo?.partPrefab; foreach (var n in part.attachNodes) if (n.id.StartsWith(nodes)) { var o = prefab?.FindAttachNode(n.id); nodeAt[n.id] = o != null ? o.position : n.position; }
            doors = part.FindModulesImplementing<ModuleAnimateGeneric>().FirstOrDefault(a => a.animationName == door); moved = shift; Place(false); Shape();
            base.OnStart(state); if (HighLogic.LoadedSceneIsEditor) StartCoroutine(OnStartDeploy());   // BDArmory starts them out; begin stowed here as well
        }
        void Shape() { foreach (var p in pieces) { if (p.t == null) continue; p.t.localPosition = p.at + Vector3.up * shift; if (p.beam) p.t.localScale = new Vector3(1, length / baseLength, 1); } }
        /// <summary>Moves the attachment points with the rails, and in the hangar the weapons on them.</summary>
        void Place(bool carry)
        {
            foreach (var n in part.attachNodes) if (nodeAt.TryGetValue(n.id, out var a)) n.position = n.originalPosition = a + Vector3.up * shift;
            if (carry) foreach (var c in part.children.Where(InBay)) c.transform.position += part.transform.TransformVector(Vector3.up * (shift - moved)); moved = shift;
        }
        public bool InBay(Part c) { var n = part.FindAttachNodeByPart(c); return n != null && n.id.StartsWith(nodes); }

        void Update()
        {
            if (carrier == null || drive == null) return; float d = Mathf.Clamp01(drive.localPosition.z); if (d < .001f) stowedOnce = true;
            float u = stowedOnce ? Mathf.Clamp01((d - doorsFirst) / (1f - doorsFirst)) : 0f; if (doors != null && HighLogic.LoadedSceneIsFlight && doors.animTime < .8f) u = Mathf.Min(u, Out); Out = u; u = u * u * (3 - 2 * u);
            var p = home + down * (reach * u); if ((carrier.localPosition - p).sqrMagnitude > 1e-8f) { carrier.localPosition = p; UpdateChildrenPos(); }
            if (HighLogic.LoadedSceneIsEditor && !Mathf.Approximately(moved, shift)) Place(true); Shape();
            if (Time.time < next) return; next = Time.time + .5f; int k = part.children.Count(InBay); if (k == children || !stowedOnce) return;
            if (Out > .01f) { if (k > children) DisableRail(); return; }                                    // something new was hung on: come in first, then take it over
            children = k; UpdateMissileChildren();
        }
        /// <summary>The loader wants to work in the bay: rails in, doors open.</summary>
        public void ForLoading() { if (IsDeployed) DisableRail(); }

        /// <summary>BDArmory counts every weapon on the part as standing on the rail; here only those in the bay do.</summary>
        [HarmonyPatch(typeof(BDDeployableRail), nameof(UpdateMissileChildren))]
        static class Patch_Children
        {
            static void Prefix(BDDeployableRail __instance, out List<Part> __state)
            {
                __state = null; if (!(__instance is ModuleELERails r)) return; var all = r.part.children; var other = all.Where(c => c == null || !r.InBay(c)).ToList(); if (other.Count == 0) return;
                __state = all.ToList(); foreach (var c in other) all.Remove(c);
            }
            static void Finalizer(BDDeployableRail __instance, List<Part> __state) { if (__state == null) return; var all = __instance.part.children; all.Clear(); all.AddRange(__state); }
        }
    }
}
