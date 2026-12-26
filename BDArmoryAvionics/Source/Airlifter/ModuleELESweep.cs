using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>A wing that swings back at speed. By itself it follows the speed; the pilot can also hold it forward or back. The lift and its centre move with it.</summary>
    public class ModuleELESweep : PartModule
    {
        [KSPField] public string swingName = "Swing"; [KSPField] public float maxAngle = 42; [KSPField] public float rate = 9; [KSPField] public float startMach = .55f; [KSPField] public float endMach = .95f;
        [KSPField] public float sweptLift = .74f;
        [KSPField(isPersistant = true, guiActive = true, guiName = "Wing sweep", guiFormat = "0", guiUnits = "°")] public float angle;
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Wing sweep mode"), UI_ChooseOption(options = new[] { "0", "1", "2" }, display = new[] { "By speed", "Forward", "Swept back" }, affectSymCounterparts = UI_Scene.All)] public string mode = "0";
        Transform swing; Vector3 pivot, col, cop; ModuleLiftingSurface[] lift; float[] coeff;

        public override void OnStart(StartState state)
        {
            swing = part.FindModelTransform(swingName); if (swing == null) { enabled = false; return; }
            pivot = part.transform.InverseTransformPoint(swing.position); col = part.CoLOffset; cop = part.CoPOffset; lift = part.FindModulesImplementing<ModuleLiftingSurface>().ToArray(); coeff = lift.Select(l => l.deflectionLiftCoeff).ToArray(); Set(angle);
        }
        [KSPAction("Wing sweep: next mode", KSPActionGroup.Custom02)] public void Next(KSPActionParam p) { mode = mode == "0" ? "1" : mode == "1" ? "2" : "0"; }
        [KSPAction("Wings forward / back")] public void Toggle(KSPActionParam p) { mode = mode == "2" ? "1" : "2"; }
        void Set(float a)
        {
            angle = a; float k = maxAngle > 0 ? a / maxAngle : 0; swing.localRotation = Quaternion.Euler(0, 0, -a); if (!HighLogic.LoadedSceneIsFlight) return;
            // the part's own turn, so it holds for the mirrored wing too
            Quaternion q = Quaternion.AngleAxis(-a, Vector3.forward); part.CoLOffset = pivot + q * (col - pivot); part.CoPOffset = pivot + q * (cop - pivot); for (int i = 0; i < lift.Length; i++) lift[i].deflectionLiftCoeff = coeff[i] * Mathf.Lerp(1, sweptLift, k);
        }
        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || swing == null || vessel == null) return; bool gear = vessel.ActionGroups[KSPActionGroup.Gear];
            float want = mode == "1" ? 0 : mode == "2" ? maxAngle : gear && vessel.mach < .7 ? 0 : maxAngle * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(startMach, endMach, (float)vessel.mach)); if (vessel.LandedOrSplashed && mode != "2") want = 0;
            if (Mathf.Abs(want - angle) > .01f) Set(Mathf.MoveTowards(angle, want, rate * Time.fixedDeltaTime));
        }
    }
}
