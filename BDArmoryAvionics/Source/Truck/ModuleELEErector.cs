using System.Collections;
using HarmonyLib;
using UnityEngine;
using BDArmory.Control;
using BDArmory.WeaponMounts;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Raises a launcher trailer's frame to a fixed angle instead of swinging it at the target, and holds fire until it is up.
    /// Carrying, selecting and firing the missiles is BDArmory's MissileTurret; the missiles turn towards the target after launch.
    /// </summary>
    public class ModuleELEErector : PartModule
    {
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Launch angle"), UI_FloatRange(minValue = 35, maxValue = 90, stepIncrement = 5, scene = UI_Scene.All)] public float launchAngle = 60f;
        [KSPField(isPersistant = true, guiActive = true, guiName = "Launcher"), UI_Toggle(disabledText = "Lowered", enabledText = "Raised", scene = UI_Scene.Flight)] public bool raised;
        [KSPField] public float speed = 14f;     // degrees a second
        [KSPField(guiActive = true, guiName = "Frame")] public string status = "Down";

        static readonly System.Reflection.MethodInfo follow = AccessTools.Method(typeof(MissileTurret), "UpdateMissilePositions");
        MissileTurret mount;
        Transform frame;
        bool waiting;
        float holdUntil;

        public float Angle { get; private set; }
        public bool Up => Mathf.Abs(Angle - launchAngle) < 1f;

        public override void OnStart(StartState state)
        {
            mount = part.FindModuleImplementing<MissileTurret>();
            frame = part.FindModelTransform("pitchTransform");
        }

        /// <summary>Runs in place of the turret's own update.</summary>
        public void Drive()
        {
            if (mount == null || frame == null || vessel == null || vessel.packed) return;
            bool want = raised || mount.turretEnabled || waiting || Time.time < holdUntil;
            float goal = want ? launchAngle : 0f;
            if (Angle != goal)
            {
                float near = Mathf.Clamp(Mathf.Abs(goal - Angle) / 8f, 0.15f, 1f);      // eases into the stops
                Angle = Mathf.MoveTowards(Angle, goal, speed * near * Time.fixedDeltaTime);
                frame.localRotation = Quaternion.Euler(-Angle, 0f, 0f);
            }
            if (Angle > 0f || goal > 0f) follow.Invoke(mount, null);
            status = Angle == 0f ? "Down" : Up ? "Ready to fire" : want ? "Raising" : "Lowering";
            var back = mount.Events["ReturnTurret"]; if (back != null && back.guiActive) back.guiActive = false;
        }

        /// <summary>True if the shot has to wait; it is then fired as soon as the frame is up.</summary>
        public bool Hold(MissileLauncher ml, Vessel target, MissileFire.TargetData data)
        {
            holdUntil = Time.time + 6f;      // stay up while the missile clears the rail
            if (Up) return false;
            if (!waiting) StartCoroutine(FireWhenUp(ml, target, data));
            return true;
        }

        IEnumerator FireWhenUp(MissileLauncher ml, Vessel target, MissileFire.TargetData data)
        {
            waiting = true;
            while (!Up) yield return new WaitForFixedUpdate();
            waiting = false;
            if (ml != null && ml.part != null && ml.vessel == vessel && !ml.HasFired) mount.FireMissile(ml, target, data);
        }

        [KSPAction("Raise or lower launcher")] public void RaiseAction(KSPActionParam p) => raised = !raised;
    }

    [HarmonyPatch(typeof(MissileTurret), nameof(MissileTurret.OnFixedUpdate))]
    static class Patch_MissileTurret_Erector
    {
        static bool Prefix(MissileTurret __instance)
        {
            var e = __instance.part.FindModuleImplementing<ModuleELEErector>();
            if (e == null) return true;
            e.Drive(); return false;
        }
    }

    [HarmonyPatch(typeof(MissileTurret), nameof(MissileTurret.FireMissile), typeof(MissileLauncher), typeof(Vessel), typeof(MissileFire.TargetData))]
    static class Patch_MissileTurret_HoldFire
    {
        static bool Prefix(MissileTurret __instance, MissileLauncher ml, Vessel targetVessel, MissileFire.TargetData targetData)
        {
            var e = __instance.part.FindModuleImplementing<ModuleELEErector>();
            return e == null || !e.Hold(ml, targetVessel, targetData);
        }
    }
}
