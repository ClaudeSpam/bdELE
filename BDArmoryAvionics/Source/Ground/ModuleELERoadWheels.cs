using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>Puts plain wheel models on a one-part truck, for ModuleELETracks to roll and steer. They are looks only, not parts.</summary>
    public class ModuleELERoadWheels : PartModule
    {
        [KSPField] public string model = "BDArmoryAvionics/Parts/Truck/MilWheel";
        [KSPField] public string axles = "";             // distance ahead of the part's middle, one for each axle; empty takes the part's own wheel nodes
        [KSPField] public float side = .8f, drop = .6f, reach = .17f, size = 1f;
        [KSPField] public string pose = "";              // an animation held at its end, such as trailer legs that stay up
        GameObject[] made = new GameObject[0]; string shown = "";

        public override void OnStart(StartState state) { Build(); if (pose != "") foreach (var a in part.FindModelAnimators(pose)) { var c = a[pose]; c.enabled = true; c.weight = 1; c.normalizedTime = 1; a.Sample(); c.enabled = false; } }
        void Update() { if (HighLogic.LoadedSceneIsEditor && axles == "" && Key() != shown) Build(); }
        AttachNode[] Own() => part.attachNodes.Where(n => n.id.StartsWith("wheel") && n.radius > .01f).ToArray();
        string Key() => string.Join(";", Own().Select(n => n.position.ToString("F2")));
        void Build()
        {
            shown = Key(); foreach (var g in made) if (g != null) { g.name = "gone"; Destroy(g); }
            var pre = GameDatabase.Instance.GetModelPrefab(model); var root = part.transform.Find("model"); if (pre == null || root == null) { Debug.LogWarning("[ELE wheels]: no model " + model); return; }
            Vector3[] at = axles != "" ? axles.Split(',').SelectMany(a => new[] { new Vector3(-side, float.Parse(a, System.Globalization.CultureInfo.InvariantCulture), drop), new Vector3(side, float.Parse(a, System.Globalization.CultureInfo.InvariantCulture), drop) }).ToArray()
                : Own().Select(n => n.position + new Vector3(Mathf.Sign(n.position.x) * reach, 0, 0)).GroupBy(p => p.ToString("F2")).Select(g => g.First()).ToArray();
            int l = 0, r = 0; made = at.Select(p =>
            {
                bool left = p.x < 0; var hub = new GameObject("road" + (left ? "L" + l++ : "R" + r++)); hub.transform.SetParent(root, false); hub.transform.position = part.transform.TransformPoint(p);
                hub.transform.rotation = part.transform.rotation * Quaternion.LookRotation(new Vector3(0, left ? -1 : 1, 0), Vector3.back);                    // its x points away from the truck
                var w = Instantiate(pre, hub.transform); w.SetActive(true); w.transform.localPosition = Vector3.zero; w.transform.localRotation = Quaternion.Euler(0, 0, 180); w.transform.localScale = Vector3.one * size;
                foreach (var c in w.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c); return hub;
            }).ToArray();
        }
        void OnDestroy() { foreach (var g in made) if (g != null) Destroy(g); }
    }
}
