using UnityEngine;

using BDArmory.Control;
using BDArmory.Weapons;

namespace BDArmory.Avionics
{
    /// <summary>The launcher cannot fire low over its own cab. When the target is dead ahead and the cab is in the way, the crew drives a short curve until it is off to one side.</summary>
    public class ModuleELECabClear : PartModule
    {
        [KSPField] public string weapon = ""; [KSPField] public float enough = 55;
        ModuleWeapon gun; MissileFire wm; float blocked, turned; int way; bool turning;

        public override void OnStart(StartState s) { if (!HighLogic.LoadedSceneIsFlight) return; foreach (var g in part.FindModulesImplementing<ModuleWeapon>()) if (g.shortName == weapon) gun = g; wm = part.FindModuleImplementing<MissileFire>(); }
        void OnDestroy() { if (vessel != null) vessel.OnFlyByWire -= Drive; }
        void Drive(FlightCtrlState c) { c.wheelThrottle = vessel.srfSpeed < 6 ? .6f : 0; c.wheelSteer = way; }
        void End() { if (!turning) return; turning = false; blocked = 0; vessel.OnFlyByWire -= Drive; vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, true); }

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || gun == null || wm == null || vessel == null || vessel.packed) return;
            var t = wm.currentTarget?.Vessel; if (!wm.guardMode || t == null || !t.LandedOrSplashed || !vessel.Landed) { End(); return; }
            Vector3 up = vessel.upAxis; float off = Vector3.SignedAngle(Vector3.ProjectOnPlane(part.transform.up, up), Vector3.ProjectOnPlane((Vector3)t.CoM - part.transform.position, up), up);
            if (turning) { if (Mathf.Abs(off) > enough || Time.time - turned > 20) End(); return; }
            // only from a standstill: a truck on its way somewhere is left alone
            bool cab = gun.pointingAtSelf && Mathf.Abs(off) < enough && gun.weaponState == ModuleWeapon.WeaponStates.Enabled && vessel.srfSpeed < .5f; blocked = cab ? blocked + Time.fixedDeltaTime : 0;
            if (blocked < 3) return; turning = true; turned = Time.time; way = off > 0 ? 1 : -1; vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, false); vessel.OnFlyByWire += Drive;
        }
    }
}
