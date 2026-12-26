using System.Collections.Generic;
using UnityEngine;
using BDArmory.Control;
using BDArmory.Radar;

namespace BDArmory.Avionics
{
    /// <summary>
    /// The moving parts of the radar trailer: a mast that slides up and a tracking array that folds up and turns to its target.
    /// They follow the radars (BDArmory's ModuleRadar does the detecting and turns the search antenna), or a switch of their own.
    /// </summary>
    public class ModuleELERadarTrailer : PartModule
    {
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Radar mast"), UI_Toggle(disabledText = "Automatic", enabledText = "Kept up", scene = UI_Scene.All)] public bool keepUp;
        [KSPField(isPersistant = true)] public float up;      // 0 folded, 1 raised
        [KSPField] public float mastTravel = 0.95f, arrayAngle = 72f, raiseTime = 7f, turnSpeed = 30f;
        [KSPField(guiActive = true, guiName = "Array")] public string status = "Folded";

        Transform mast, tilt, yaw;
        readonly Transform[] ram = new Transform[2], rod = new Transform[2];
        List<ModuleRadar> radars;
        float yawNow;

        public override void OnStart(StartState state)
        {
            mast = part.FindModelTransform("mastSlide");
            tilt = part.FindModelTransform("arrayTilt");
            yaw = part.FindModelTransform("arrayYaw");
            for (int i = 0; i < 2; i++) { ram[i] = part.FindModelTransform(i == 0 ? "ramL" : "ramR"); rod[i] = part.FindModelTransform(i == 0 ? "rodL" : "rodR"); }
            radars = part.FindModulesImplementing<ModuleRadar>();
            Pose();
        }

        void FixedUpdate()
        {
            if (mast == null || tilt == null || yaw == null || radars == null) return;
            bool flight = HighLogic.LoadedSceneIsFlight;
            if (flight && (vessel == null || vessel.packed)) return;
            if (flight && Time.time >= nextCheck) { nextCheck = Time.time + 1f; OnItsOwn(); }
            bool on = false;
            Vector3? aim = null;
            if (flight)
                foreach (var r in radars)
                {
                    if (r == null || !r.radarEnabled) continue;
                    on = true;
                    if (aim == null && r.canLock && r.locked) aim = r.lockedTarget.predictedPosition;
                }
            bool want = on || keepUp;
            // The face looks backwards when it stands up, so yaw 0 is dead astern.
            float yawGoal = 0f;
            if (want && up >= 1f && aim.HasValue)
            {
                var d = yaw.parent.InverseTransformPoint(aim.Value);
                yawGoal = Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg;
            }
            float up0 = up, yaw0 = yawNow;
            if (up >= 1f || yawNow != 0f) yawNow = Mathf.Repeat(Mathf.MoveTowardsAngle(yawNow, yawGoal, turnSpeed * Time.fixedDeltaTime) + 180f, 360f) - 180f;
            if (want || Mathf.Abs(yawNow) < 0.01f) { if (!want) yawNow = 0f; up = Mathf.MoveTowards(up, want ? 1f : 0f, Time.fixedDeltaTime / raiseTime); }
            if (up != up0 || yawNow != yaw0) Pose();
            status = up <= 0f ? "Folded" : up < 1f ? (want ? "Raising" : "Folding") : aim.HasValue ? "Tracking" : on ? "Searching" : "Up";
        }

        float nextCheck;
        /// <summary>
        /// Unhitched it is a radar station: a probe with its own weapon manager, so it has a team, locks targets and is on the data link.
        /// On a truck it follows the truck's team, and keeps it when let go.
        /// </summary>
        void OnItsOwn()
        {
            var mine = part.FindModuleImplementing<MissileFire>();
            if (mine == null) return;
            foreach (var other in vessel.FindPartModulesImplementing<MissileFire>())
                if (other != mine && other.part != part && other.part.FindModuleImplementing<ModuleELERadarTrailer>() == null) { if (other.Team != mine.Team) mine.Team = other.Team; return; }
            if (vessel.vesselType != VesselType.Debris) return;
            vessel.vesselType = VesselType.Probe;
            if (vessel.vesselName != null && vessel.vesselName.EndsWith(" Debris")) vessel.vesselName = vessel.vesselName.Substring(0, vessel.vesselName.Length - 7) + " Station";
        }

        void Pose()
        {
            if (mast == null || tilt == null || yaw == null) return;
            float s = Mathf.SmoothStep(0f, 1f, up);
            mast.localPosition = new Vector3(0f, mastTravel * s, 0f);
            tilt.localRotation = Quaternion.Euler(-arrayAngle * s, 0f, 0f);
            yaw.localRotation = Quaternion.Euler(0f, yawNow, 0f);
            for (int i = 0; i < 2; i++)
            {
                if (ram[i] == null || rod[i] == null) continue;
                var line = rod[i].position - ram[i].position;
                ram[i].rotation = Quaternion.LookRotation(line, yaw.right);
                rod[i].rotation = Quaternion.LookRotation(-line, yaw.right);
            }
        }

        [KSPAction("Keep radar mast up")] public void KeepUpAction(KSPActionParam p) => keepUp = !keepUp;
    }
}
