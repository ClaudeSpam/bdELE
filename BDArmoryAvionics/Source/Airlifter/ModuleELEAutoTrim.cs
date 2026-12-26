using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Pitch trim that follows the load. Cargo moves the balance, so a fixed trim would dive or climb once the stick is let go.
    /// Stick centred: keeps the flight path. SAS or autopilot flying: takes over their steady pull, so they keep full travel.
    /// </summary>
    public class ModuleELEAutoTrim : PartModule
    {
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Automatic trim"), UI_Toggle(disabledText = "Off", enabledText = "On", scene = UI_Scene.All)] public bool on = true;
        [KSPField(guiActive = true, guiName = "Pitch trim", guiFormat = "F2")] public float trim;
        [KSPField] public float minSpeed = 45f, maxAoA = 9f, limit = 0.9f;
        Vessel hooked; float path, lastPath; bool held;

        void Hook(Vessel v)
        {
            if (hooked == v) return;
            if (hooked != null) hooked.OnFlyByWire -= Fly;
            hooked = v; if (v != null) v.OnFlyByWire += Fly;
            held = false;
        }
        void FixedUpdate() { if (HighLogic.LoadedSceneIsFlight) Hook(vessel); }
        void OnDestroy() => Hook(null);

        void Fly(FlightCtrlState s)
        {
            if (vessel == null || vessel.packed) return;
            float dt = Time.fixedDeltaTime;
            if (!on || vessel.LandedOrSplashed || vessel.srfSpeed < minSpeed || vessel.atmDensity < 0.01) { trim = Mathf.MoveTowards(trim, 0f, dt); held = false; return; }

            Vector3 up = (Vector3)vessel.upAxis, v = (Vector3)vessel.srf_velocity, nose = part.transform.up;
            float now = Mathf.Asin(Mathf.Clamp(Vector3.Dot(v.normalized, up), -1f, 1f)) * Mathf.Rad2Deg, rate = (now - lastPath) / dt; lastPath = now;
            float aoa = Vector3.SignedAngle(nose, Vector3.ProjectOnPlane(v, part.transform.right), part.transform.right);
            float asked = s.pitch;
            if (vessel.ActionGroups[KSPActionGroup.SAS] || Mathf.Abs(asked) > 0.03f)
            {
                trim += asked * 0.35f * dt; held = false;                                   // someone is flying: only carry the steady part
            }
            else
            {
                if (!held) { held = true; path = Mathf.Clamp(now, -8f, 12f); rate = 0f; }
                trim += Mathf.Clamp((path - now) * 0.05f - rate * 0.12f, -0.5f, 0.5f) * dt;  // stick centred: hold the flight path
                s.pitch += Mathf.Clamp((path - now) * 0.02f - rate * 0.05f, -0.3f, 0.3f);
            }
            if (aoa > maxAoA) trim -= (aoa - maxAoA) * 0.1f * dt;                           // never trims into a stall
            trim = Mathf.Clamp(trim, -limit, limit);
            s.pitch = Mathf.Clamp(s.pitch + trim, -1f, 1f);
        }
    }
}
