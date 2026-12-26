using HarmonyLib;
using UnityEngine;

using BDArmory.Targeting;

namespace BDArmory.Avionics
{
    /// <summary>
    /// BDArmory turns the camera and the housing around it separately, so they must hang side by side on something that stands still.
    /// Our sights had the camera inside the housing: each step the housing turned after the camera and carried the camera with it, and
    /// the view ran away from the player. This rebuilds that spot when the part starts: base (stands still) with housing and camera next to each other.
    /// On a turret it also keeps the picture steady while the turret turns underneath.
    /// </summary>
    public class ELECameraBase : MonoBehaviour
    {
        public const string Name = "ELECameraBase";
        public Transform cam, part; Quaternion last; bool known;

        public static ELECameraBase Mount(ModuleTargetingCamera m)
        {
            if (m == null || m.part == null || string.IsNullOrEmpty(m.eyeHolderTransformName)) return null;
            var cam = m.part.FindModelTransform(m.cameraTransformName); var holder = m.part.FindModelTransform(m.eyeHolderTransformName);
            if (cam == null || holder == null) return null;
            var old = cam.parent != null ? cam.parent.GetComponent<ELECameraBase>() : null;
            if (old != null) { old.cam = cam; old.part = m.part.transform; old.known = false; return old; }   // a copied part brings its base along
            if (cam == holder || !cam.IsChildOf(holder)) return null;                                          // built the way BDArmory expects
            var eye = cam.parent;
            var b = new GameObject(Name).transform; b.SetParent(holder.parent, false); b.SetPositionAndRotation(holder.position, holder.rotation);
            // the camera turns about the middle of its eye, so it never swings out of the housing
            var pivot = eye != holder ? eye.position : cam.position;
            holder.SetParent(b, true); cam.SetParent(b, true); cam.SetPositionAndRotation(pivot, b.rotation);
            if (eye != holder) eye.SetParent(cam, true);
            var c = b.gameObject.AddComponent<ELECameraBase>(); c.cam = cam; c.part = m.part.transform;
            Debug.Log($"[BDArmoryAvionics]: camera mount of {m.part.partInfo?.title} set up");
            return c;
        }

        /// <summary>Take the turret's turn since the last step back out of the camera.</summary>
        public void Steady()
        {
            if (cam == null || part == null) return;
            var now = Quaternion.Inverse(part.rotation) * transform.rotation;
            if (known && Quaternion.Angle(now, last) > .001f) cam.rotation = part.rotation * last * Quaternion.Inverse(now) * Quaternion.Inverse(part.rotation) * cam.rotation;
            last = now; known = true;
        }
    }

    [HarmonyPatch(typeof(ModuleTargetingCamera), nameof(ModuleTargetingCamera.OnStart))]
    static class Patch_TargetingCamera_Mount { static void Prefix(ModuleTargetingCamera __instance) { if (HighLogic.LoadedSceneIsFlight) ELECameraBase.Mount(__instance); } }

    [HarmonyPatch(typeof(ModuleTargetingCamera), "CameraTracking")]
    static class Patch_TargetingCamera_Steady
    {
        static void Prefix(ModuleTargetingCamera __instance)
        {
            var c = __instance.cameraParentTransform; if (c == null || c.parent == null) return;
            var b = c.parent.GetComponent<ELECameraBase>(); if (b != null) b.Steady();
        }
    }
}
