using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>The two jacks that hold the ramp: the cylinder hangs in the tail, the rod in the ramp, and both always point at each other.</summary>
    public class ModuleELEStratoRamp : PartModule
    {
        class Jack { public Transform top, foot, tube, rod; public Vector3 line; } readonly Jack[] jacks = new Jack[2]; float last = -99; ModuleELERamp ramp;
        public override void OnStart(StartState state)
        {
            ramp = part.FindModuleImplementing<ModuleELERamp>(); for (int i = 0; i < 2; i++) { string s = i == 0 ? "R" : "L"; var j = new Jack { top = part.FindModelTransform("jackTop" + s), foot = part.FindModelTransform("jackFoot" + s), tube = part.FindModelTransform("jackOut" + s), rod = part.FindModelTransform("jackRod" + s) }; var rest = part.FindModelTransform("jackRest" + s); if (j.top == null || j.foot == null || j.tube == null || j.rod == null || rest == null) continue; j.line = (rest.localPosition - j.top.localPosition).normalized; jacks[i] = j; }
        }
        void LateUpdate()
        {
            if (ramp == null || ramp.angle == last) return; last = ramp.angle; foreach (var j in jacks) { if (j == null) continue; var home = j.top.parent; Vector3 a = j.top.localPosition, b = home.InverseTransformPoint(j.foot.position); var q = Quaternion.FromToRotation(j.line, (b - a).normalized); j.tube.localRotation = q; j.rod.localRotation = q; j.rod.localPosition = b; }
        }
    }
}
