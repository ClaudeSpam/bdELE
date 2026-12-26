using System.Linq; using HarmonyLib; using UnityEngine;
namespace BDArmory.Avionics
{
    /// <summary>
    /// KSP picks which of two mirrored flaps is the reversed one from their turn relative to their parent. On an outer wing piece both
    /// sides have the same turn, so both flaps go the same way in part space and one ends up going up. Our wings go by their side of the craft.
    /// </summary>
    static class FlapSides
    {
        static bool Ours(Part p) => p != null && p.partInfo != null && p.partInfo.name.StartsWith("ELE.");
        [HarmonyPatch(typeof(ModuleControlSurface), "CtrlSurfaceEditorUpdate")] static class Patch_Editor
        {
            
            static void Postfix(ModuleControlSurface __instance)
            {
                if (__instance is ModuleELEFlap f) { f.mirrorDeploy = f.at.x < 0; return; } var p = __instance.part; var root = EditorLogic.RootPart; if (!Ours(p) || root == null || !__instance.usesMirrorDeploy || p.localRoot != root) return;
                float x = root.transform.InverseTransformPoint(p.transform.position).x; if (Mathf.Abs(x) > .02f) __instance.mirrorDeploy = x < 0;
            }
        }
        /// <summary>Planes saved while both sides were marked alike: let KSP go by the position instead, as it does for a craft never opened in the hangar.</summary>
        [HarmonyPatch(typeof(ModuleControlSurface), "OnStart")] static class Patch_Start
        {
            static void Postfix(ModuleControlSurface __instance)
            {
                var m = __instance; if (!HighLogic.LoadedSceneIsFlight || !m.usesMirrorDeploy || !Ours(m.part) || m.vessel == null || m.vessel.rootPart == null) return;
                var root = m.vessel.rootPart; if (Mathf.Abs(m.part.orgPos.x - root.orgPos.x) > .02f) m.usesMirrorDeploy = false;
            }
        }
    }
}
