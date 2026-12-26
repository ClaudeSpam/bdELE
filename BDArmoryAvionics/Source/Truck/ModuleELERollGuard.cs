using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>Eases off the steering when a turn is getting hard enough to tip the vehicle over.</summary>
    public class ModuleELERollGuard : PartModule
    {
        [KSPField] public float maxSideways = 5f;       // m/s2
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Rollover guard"), UI_Toggle(disabledText = "Off", enabledText = "On")] public bool on = true;

        float allow = 1f;
        Vessel hooked;

        public override void OnStart(StartState state) { if (HighLogic.LoadedSceneIsFlight) Hook(vessel); }
        void OnDestroy() => Hook(null);
        void FixedUpdate() { if (HighLogic.LoadedSceneIsFlight && hooked != vessel) Hook(vessel); }     // coupling and undocking change the vessel

        void Hook(Vessel v)
        {
            if (hooked != null) hooked.OnPostAutopilotUpdate -= Steer;
            hooked = v;
            if (v != null) v.OnPostAutopilotUpdate += Steer;
        }

        void Steer(FlightCtrlState s)
        {
            if (!on || part.rb == null || vessel == null || vessel.packed || !vessel.Landed) { allow = 1f; return; }
            float speed = (float)vessel.srfSpeed;
            float side = speed * Mathf.Abs(Vector3.Dot(part.rb.angularVelocity, vessel.upAxis));
            float goal = speed < 4f ? 1f : Mathf.Clamp(allow * maxSideways / Mathf.Max(side, 0.5f), 0.08f, 1f);
            allow = Mathf.MoveTowards(allow, goal, (goal < allow ? 6f : 0.8f) * Time.fixedDeltaTime);
            s.wheelSteer = Mathf.Clamp(s.wheelSteer, -allow, allow);
        }
    }
}
