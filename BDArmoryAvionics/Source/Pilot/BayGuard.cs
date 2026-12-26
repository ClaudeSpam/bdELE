using BDArmory.Control;
using BDArmory.Weapons.Missiles;
using HarmonyLib;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// BDArmory waits for a weapons bay only when that same order started the doors. If they were already on their way, the missile left at once and hit
    /// its own aircraft. This holds the shot until the doors of the missile's bay are fully open; guard mode simply tries again.
    /// </summary>
    [HarmonyPatch(typeof(MissileFire), "FireCurrentMissile")]
    static class Patch_BayGuard
    {
        static bool Prefix(MissileBase missile, ref bool __result)
        {
            if (missile == null || missile.part == null || Clear(missile.part)) return true;
            __result = false; return false;
        }
        static bool Clear(Part m)
        {
            // the bay it hangs in: the one it is fixed to, or one that covers it
            foreach (var bay in m.vessel.FindPartModulesImplementing<ModuleCargoBay>())
            {
                if (bay == null || bay.part != m.parent && !m.airstreamShields.Contains(bay)) continue;
                if (bay.part == m.parent && (m.transform.position - bay.part.transform.TransformPoint(bay.lookupCenter)).magnitude > bay.lookupRadius) continue;      // under the wing of the same part
                var door = bay.DeployModuleIndex >= 0 && bay.DeployModuleIndex < bay.part.Modules.Count ? bay.part.Modules[bay.DeployModuleIndex] as ModuleAnimateGeneric : null; if (door == null) continue;
                if (Mathf.Abs(door.animTime - bay.closedPosition) > 0.97f && door.aniState != ModuleAnimateGeneric.animationStates.MOVING) continue;
                if (door.aniState != ModuleAnimateGeneric.animationStates.MOVING) door.Toggle(); return false;
            }
            return true;
        }
    }

    /// <summary>
    /// A missile that has just left still overlaps its rail or bay, and the game takes the first touch for a crash that breaks the aeroplane.
    /// For its first three seconds a missile and the craft that fired it pass through each other.
    /// </summary>
    [HarmonyPatch(typeof(MissileLauncher), nameof(MissileLauncher.FireMissile))]
    static class Patch_CleanLaunch
    {
        class Shot { public Part missile; public System.Collections.Generic.List<Collider> mine = new(), theirs = new(); public float until; }
        static readonly System.Collections.Generic.List<Shot> shots = new();
        static void Prefix(MissileLauncher __instance)
        {
            var p = __instance.part; if (__instance.HasFired || p == null || p.vessel == null || p.vessel.rootPart == p) return;
            var s = new Shot { missile = p, until = Time.time + 3f }; s.mine.AddRange(p.GetComponentsInChildren<Collider>());
            foreach (var q in p.vessel.parts) if (q != p) foreach (var c in q.GetComponentsInChildren<Collider>()) if (!c.isTrigger && !s.mine.Contains(c)) s.theirs.Add(c);
            shots.Add(s); Apart(s); __instance.StartCoroutine(Hold(s));
        }
        static void Apart(Shot s) { foreach (var a in s.mine) if (a != null) foreach (var b in s.theirs) if (b != null) Physics.IgnoreCollision(a, b, true); }
        static System.Collections.IEnumerator Hold(Shot s) { while (s.missile != null && Time.time < s.until) yield return new WaitForFixedUpdate(); shots.Remove(s); if (s.missile != null) foreach (var a in s.mine) if (a != null) foreach (var b in s.theirs) if (b != null) Physics.IgnoreCollision(a, b, false); }
        /// <summary>The game sorts out anew who may touch whom whenever a craft changes, as it does at the launch itself.</summary>
        [HarmonyPatch(typeof(CollisionManager), "UpdatePartCollisionIgnores")]
        static class Again { static void Postfix() { for (int i = shots.Count - 1; i >= 0; i--) if (shots[i].missile == null || Time.time > shots[i].until + 1f) shots.RemoveAt(i); else Apart(shots[i]); } }
    }
}
