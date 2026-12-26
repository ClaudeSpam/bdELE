using System.Linq;
using BDArmory.Radar;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Lays a tall radar dish flat so the vehicle under it fits in a cargo hold. The dish hangs on a hinge put in at load;
    /// while it is down the radar stays off and its colliders lie down with it.
    /// </summary>
    public class ModuleELEFoldRadar : PartModule
    {
        [KSPField] public string dish = "rotationParent";       // what folds
        [KSPField] public string spin = "rotationTransform";    // the scanning part, held straight while folded
        [KSPField] public float angle = -102f;                  // about the part's right hand axis, minus is back
        [KSPField] public float seconds = 3f;
        [KSPField(isPersistant = true)] public bool stowed;
        float at; Transform hinge, turn; Quaternion rest, restLocal; ModuleRadar radar;

        public override void OnStart(StartState state)
        {
            var d = part.FindModelTransform(dish); turn = part.FindModelTransform(spin); radar = part.FindModuleImplementing<ModuleRadar>();
            if (d == null) { enabled = false; Events["Toggle"].active = false; return; }
            hinge = new GameObject("eleFold").transform; hinge.SetParent(d.parent, false); hinge.localPosition = d.localPosition; hinge.localRotation = d.localRotation; d.SetParent(hinge, true);
            restLocal = hinge.localRotation; rest = Quaternion.Inverse(part.transform.rotation) * hinge.rotation; at = stowed ? 1f : 0f; Name(); Pose();
        }

        void Name() => Events["Toggle"].guiName = stowed ? "Raise radar" : "Fold radar for loading";
        void Pose()
        {
            // the hinge's rest pose is kept relative to its parent, so the radar's own yaw still carries it
            float k = Mathf.SmoothStep(0, 1, at); hinge.rotation = part.transform.rotation * Quaternion.AngleAxis(angle * k, Vector3.right) * rest;
            if (at == 0f) hinge.localRotation = restLocal;
            if (turn != null && k > 0) turn.localRotation = Quaternion.Slerp(turn.localRotation, Quaternion.identity, k);
        }

        public void LateUpdate()
        {
            if (hinge == null) return; float want = stowed ? 1f : 0f; if (at == want && at == 0f) return;
            at = Mathf.MoveTowards(at, want, Time.deltaTime / seconds); Pose();
            if (HighLogic.LoadedSceneIsFlight && radar != null && radar.radarEnabled && stowed) radar.DisableRadar();
        }

        [KSPEvent(guiActive = true, guiActiveEditor = true, guiName = "Fold radar for loading", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 60f)]
        public void Toggle() { stowed = !stowed; Name(); }
        [KSPAction("Fold or raise radar")] public void ToggleAction(KSPActionParam p) => Toggle();

        /// <summary>Folds or raises every folding radar on loaded craft within reach. Returns how many moved.</summary>
        public static int All(Vector3 from, float reach, bool down)
        {
            int n = 0;
            foreach (var v in FlightGlobals.VesselsLoaded.ToList()) if ((v.transform.position - from).sqrMagnitude < reach * reach)
                foreach (var m in v.FindPartModulesImplementing<ModuleELEFoldRadar>()) if (m.stowed != down) { m.Toggle(); n++; }
            return n;
        }
    }

    /// <summary>Loadmaster's order from the ramp: fold the radars of the vehicles waiting outside.</summary>
    public class ModuleELELoadmaster : PartModule
    {
        [KSPField] public float reach = 70f;
        [KSPEvent(guiActive = true, guiName = "Fold radars on nearby vehicles")]
        public void FoldNear() { int n = ModuleELEFoldRadar.All(part.transform.position, reach, true); ScreenMessages.PostScreenMessage(n == 0 ? "No raised radars nearby" : $"Folding {n} radar{(n == 1 ? "" : "s")}", 4f); }
    }
}
