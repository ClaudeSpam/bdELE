using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>Kerbals on foot move AvionicsSettings.KerbalSpeed times as fast: walking, running, climbing and swimming. (Free IVA has speeds of its own in its settings.cfg.)</summary>
    [HarmonyPatch(typeof(KerbalEVA), nameof(KerbalEVA.OnStart))]
    static class KerbalPace
    {
        static readonly HashSet<int> done = new();
        static void Postfix(KerbalEVA __instance)
        {
            if (!HighLogic.LoadedSceneIsFlight || !done.Add(__instance.GetInstanceID())) return;
            float k = Mathf.Clamp(AvionicsSettings.KerbalSpeed, 1f, 4f);
            var e = __instance;
            e.walkSpeed *= k; e.runSpeed *= k; e.strafeSpeed *= k; e.boundSpeed *= k; e.swimSpeed *= k; e.ladderClimbSpeed *= k;
            e.stumbleThreshold *= k;    // else a bump at the new pace knocks them over
            // legs keep up with the ground, though not all the way or they blur
            float legs = Mathf.Lerp(1f, k, .55f); var a = e.Animations;
            if (a == null) return;
            foreach (var s in new[] { a.walkFwd, a.walkBack, a.strafeLeft, a.strafeRight, a.run }) if (s != null && s.State != null) s.State.speed *= legs;
        }
    }
}
