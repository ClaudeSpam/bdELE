using HarmonyLib;
using ModuleWheels;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// When a craft appears, KSP measures how far it reaches down and sets it on the ground. It misses the ELE truck wheels,
    /// so it used to push the truck half a metre into the ground, which threw it back out. This adds the wheels to the measurement.
    /// </summary>
    [HarmonyPatch(typeof(Vessel), "getLowestPoint")]
    static class Patch_Vessel_WheelSeating
    {
        static void Postfix(Vessel __instance, ref float __result)
        {
            float down = 0f; var up = (Vector3)__instance.upAxis; var from = __instance.vesselTransform.position;
            foreach (var p in __instance.parts)
            {
                if (!p.partInfo.name.StartsWith("ELE.")) continue;
                var tr = p.FindModuleImplementing<ModuleELETracks>(); if (tr != null) { down = Mathf.Max(down, Vector3.Dot(from - p.partTransform.position, up) + tr.groundOffset); continue; }
                var w = p.FindModuleImplementing<ModuleWheelBase>(); if (w == null) continue;
                var all = p.FindModulesImplementing<ModuleWheelBase>(); if (all.Count > 1) { foreach (var q in all) { var c = p.FindModelTransform(q.wheelColliderTransformName); if (c != null) down = Mathf.Max(down, Vector3.Dot(from - c.position, up) + q.radius); } continue; }
                down = Mathf.Max(down, Vector3.Dot(from - p.partTransform.position, up) + w.radius);
            }
            if (down > 0f && (float.IsInfinity(__result) || down > Mathf.Abs(__result))) __result = down;
        }
    }
}
