using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>One moving piece of a vehicle: a ramp, spade, mast, blade or crane joint. It turns or slides one or more nodes, by switch or by slider.</summary>
    public class ModuleELEMover : PartModule
    {
        [KSPField] public string nodes = "", label = "Ramp", id = "";
        [KSPField] public Vector3 axis = Vector3.right;            // in the node's own space
        [KSPField] public bool slide;                                // metres along the axis instead of degrees round it
        [KSPField] public float from = 0f, to = 90f, speed = 40f;    // units a second
        [KSPField] public bool slider;                               // free setting instead of in and out
        [KSPField] public float maxMove = -1f;                       // folds away by itself above this speed in m/s; -1 is never
        [KSPField(isPersistant = true, guiActive = false, guiActiveEditor = false, guiName = "Set"), UI_FloatRange(minValue = 0f, maxValue = 1f, stepIncrement = 0.01f, scene = UI_Scene.All)] public float want;
        [KSPField] public string nodes2 = ""; [KSPField] public float from2, to2;      // a second stage that moves with it
        public float Now { get; private set; }
        public bool Out => Now > .98f; public bool In => Now < .02f;
        readonly List<(Transform t, Quaternion r, Vector3 p)> rest = new(), rest2 = new();

        public override void OnStart(StartState state)
        {
            foreach (var n in nodes.Split(',')) foreach (var t in part.FindModelTransforms(n.Trim())) rest.Add((t, t.localRotation, t.localPosition));
            foreach (var n in nodes2.Split(',')) if (n.Trim() != "") foreach (var t in part.FindModelTransforms(n.Trim())) rest2.Add((t, t.localRotation, t.localPosition));
            if (rest.Count == 0) Debug.LogWarning($"[ELE mover]: no node {nodes} on {part.name}");
            Fields[nameof(want)].guiActive = Fields[nameof(want)].guiActiveEditor = slider; Fields[nameof(want)].guiName = label;
            Events[nameof(Toggle)].active = !slider; Actions[nameof(Flip)].guiName = "Toggle " + label.ToLower(); Now = want; Place(); Label();
        }
        void Label() => Events[nameof(Toggle)].guiName = label + (want > .5f ? ": put away" : ": put out");
        [KSPEvent(guiActive = true, guiActiveEditor = true, guiName = "Move")] public void Toggle() { want = want > .5f ? 0f : 1f; Label(); }
        [KSPAction("Move")] public void Flip(KSPActionParam p) => Toggle();
        public void Go(bool o) { if (want > .5f != o) Toggle(); }
        void Place()
        {
            Set(rest, Mathf.Lerp(from, to, Now)); Set(rest2, Mathf.Lerp(from2, to2, Now));
        }
        void Set(List<(Transform t, Quaternion r, Vector3 p)> l, float v)
        {
            foreach (var (t, r, p) in l) if (t != null) { if (slide) t.localPosition = p + r * (axis * v); else t.localRotation = r * Quaternion.AngleAxis(v, axis); }
        }
        void FixedUpdate()
        {
            if (HighLogic.LoadedSceneIsFlight && maxMove >= 0f && want > 0f && !slider && vessel != null && !vessel.packed && vessel.srfSpeed > maxMove) Go(false);
            if (Mathf.Approximately(Now, want)) return;
            Now = Mathf.MoveTowards(Now, want, speed / Mathf.Max(.01f, Mathf.Abs(to - from)) * Time.fixedDeltaTime); Place();
        }
        public static ModuleELEMover Find(Part p, string id) => p.FindModulesImplementing<ModuleELEMover>().FirstOrDefault(m => m.id == id);
    }
}
