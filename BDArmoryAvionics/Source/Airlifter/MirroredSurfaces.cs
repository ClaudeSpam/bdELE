using HarmonyLib;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// The Stratohaul's left and right surfaces are one model, mirrored. KSP works out the lift from the part, which is not mirrored, but turns the
    /// surface inside the model, which is, so a mirrored surface was seen to turn against its own lift. This draws it the way it pushes.
    /// </summary>
    [HarmonyPatch]
    static class MirroredSurfaces
    {
        static readonly AccessTools.FieldRef<ModuleControlSurface, Transform> surface = AccessTools.FieldRefAccess<ModuleControlSurface, Transform>("ctrlSurface");
        static readonly AccessTools.FieldRef<ModuleControlSurface, Quaternion> rest = AccessTools.FieldRefAccess<ModuleControlSurface, Quaternion>("neutral");
        static readonly AccessTools.FieldRef<ModuleControlSurface, float> bend = AccessTools.FieldRefAccess<ModuleControlSurface, float>("deflection");

        static bool Ours(PartModule m) => m.part != null && m.part.partInfo != null && m.part.partInfo.name.StartsWith("ELE.Lift");

        static void Draw(ModuleControlSurface m)
        {
            var mirror = m.part.mirrorVector; var t = surface(m);
            if (t == null || m.displaceVelocity || mirror.y * mirror.z >= 0f) return;      // a turn about x only comes out reversed when y or z is mirrored
            t.localRotation = Quaternion.AngleAxis(-bend(m), Vector3.right) * rest(m);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ModuleControlSurface), "CtrlSurfaceUpdate")]
        static void Flight(ModuleControlSurface __instance) { if (Ours(__instance)) Draw(__instance); }

        // in the hangar only a surface with a symmetry partner is given its own deploy direction; without one both already look alike
        [HarmonyPostfix, HarmonyPatch(typeof(ModuleControlSurface), "CtrlSurfaceEditorUpdate")]
        static void Hangar(ModuleControlSurface __instance) { if (Ours(__instance) && __instance.part.symmetryCounterparts.Count > 0) Draw(__instance); }

        /// <summary>The ready-made planes have no symmetry partners, so the hangar saves both flaps with one direction and they would push opposite ways. In flight KSP can tell left from right by itself.</summary>
        [HarmonyPostfix, HarmonyPatch(typeof(ModuleControlSurface), "OnStart")]
        static void Start(ModuleControlSurface __instance) { if (HighLogic.LoadedSceneIsFlight && Ours(__instance) && __instance.part.symmetryCounterparts.Count == 0) __instance.usesMirrorDeploy = false; }
    }
}
