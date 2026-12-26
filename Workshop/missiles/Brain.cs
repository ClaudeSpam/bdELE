using System;
using HarmonyLib;
using UnityEngine;

using BDArmory.Extensions;
using BDArmory.Weapons.Missiles;

namespace ELEMissiles
{
    [KSPAddon(KSPAddon.Startup.Instantly, true)]
    public class Loader : MonoBehaviour
    {
        void Awake()
        {
            var h = new Harmony("ELEMissiles");
            int ok = 0, failed = 0;
            foreach (var t in typeof(Loader).Assembly.GetTypes())
            {
                if (t.GetCustomAttributes(typeof(HarmonyPatch), false).Length == 0) continue;
                try { h.CreateClassProcessor(t).Patch(); ok++; }
                catch (Exception e) { failed++; Debug.LogError($"[ELEMissiles]: {t.Name}: {e}"); }
            }
            Debug.Log($"[ELEMissiles]: {ok} hooks ok, {failed} failed");
        }
    }

    /// <summary>
    /// Flies a modular missile. This is game handling, not a flight control model: the whole missile is turned and pushed as one body,
    /// up to the chosen agility, as long as it has a burning motor or enough air to work with. Turning costs speed.
    /// </summary>
    public class ModuleMissileBrain : PartModule
    {
        const string G = "eleMissile";

        [KSPField(isPersistant = true, guiActiveEditor = true, guiActive = true, guiName = "Flight control", groupName = G, groupDisplayName = "ELE missile"),
         UI_ChooseOption(options = ["Assisted", "Original"], scene = UI_Scene.Editor)]
        public string control = "Assisted";

        [KSPField(isPersistant = true, guiActiveEditor = true, guiActive = true, guiName = "Agility", groupName = G),
         UI_ChooseOption(options = ["Low", "Normal", "High", "Extreme"], scene = UI_Scene.Editor)]
        public string agility = "Normal";

        [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Expert settings", groupName = G),
         UI_Toggle(enabledText = "Shown", disabledText = "Hidden", scene = UI_Scene.Editor)]
        public bool expert;

        // BDArmory settings the assisted flight doesn't use, or that rarely need touching.
        static readonly string[] expertFields = ["MaxSteer", "SteerDamping", "SteerMult", "RollCorrection", "MinSpeedGuidance", "StagesNumber",
            "MissileCMRange", "MissileCMInterval", "minStaticLaunchRange", "clearanceRadius", "clearanceLength", "ChaffEffectivity"];

        BDModularGuidance guidance;
        Vector3 aim;
        float aimTime = -1f;

        public bool Assisted => control == "Assisted";
        public static ModuleMissileBrain For(BDModularGuidance m) => m != null && m.part != null ? m.part.FindModuleImplementing<ModuleMissileBrain>() : null;
        public static bool Flies(BDModularGuidance m) => For(m) is { Assisted: true };
        public void SetAim(Vector3 p) { aim = p; aimTime = Time.fixedTime; }

        float MaxAccel => 9.81f * (agility switch { "Low" => 12f, "High" => 40f, "Extreme" => 70f, _ => 25f });

        public override string GetModuleDisplayName() => "ELE missile flight control";
        public override string GetInfo() => "Steers the missile itself: fins are optional.\nStages fire bottom first and drop when empty, no action groups needed.";

        public override void OnStart(StartState state)
        {
            guidance = part.FindModuleImplementing<BDModularGuidance>();
            if (!HighLogic.LoadedSceneIsEditor || guidance == null) return;
            foreach (var f in new[] { nameof(expert), nameof(control) }) Fields[f].uiControlEditor.onFieldChanged += (_, _) => ShowExpert();
            StartCoroutine(Later());
        }

        System.Collections.IEnumerator Later() { yield return null; ShowExpert(); } // after BDArmory has set its own menu up

        void ShowExpert()
        {
            foreach (var n in expertFields) { var f = guidance.Fields[n]; if (f != null) f.guiActiveEditor = expert || !Assisted; }
        }

        public void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || guidance == null || !guidance.HasFired || !guidance.guidanceActive || !Assisted) return;
            if (vessel == null || !vessel.loaded || vessel.packed || part.rb == null) return;
            if (Time.fixedTime - aimTime > 0.1f || guidance.TimeIndex < guidance.dropTime + 0.5f) return;
            if (vessel.LandedOrSplashed && vessel.srfSpeed < 5) return;

            if (vessel.ActionGroups[KSPActionGroup.SAS]) vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, false);

            bool burning = false;
            foreach (var p in vessel.parts)
                foreach (var pm in p.Modules)
                    if (pm is ModuleEngines { EngineIgnited: true } e && e.finalThrust > 0f) burning = true;

            Vector3 com = vessel.CoM, vel = vessel.Velocity(), up = vessel.up;
            float speed = vel.magnitude;
            Vector3 nose = guidance.GetForwardTransform();
            Vector3 want = (aim - com).normalized;
            // Clear the pad before turning over.
            if (burning && guidance.TimeIndex < guidance.dropTime + 6f && speed < 60f && vessel.heightFromTerrain < 60f && Vector3.Angle(nose, up) < 45f) want = up;
            Vector3 course = speed > 5f ? vel / speed : nose;

            float air = Mathf.Clamp01((float)(vessel.atmDensity * speed * speed) * 0.5f / 4000f);
            float grip = Mathf.Max(air, burning ? 0.6f : 0f);

            // Bend the course towards the aim point.
            Vector3 push = Vector3.zero;
            float off = Vector3.Angle(course, want) * Mathf.Deg2Rad;
            if (grip > 0f && speed > 5f)
            {
                Vector3 side = Vector3.ProjectOnPlane(want, course);
                side = side.sqrMagnitude > 1e-8f ? side.normalized : Vector3.ProjectOnPlane(nose, course).normalized;
                push = side * (Mathf.Min(off, 1.2f) * 4f * speed);
                push += Vector3.ProjectOnPlane(up, course) * 9.81f;
                push = Vector3.ClampMagnitude(push, MaxAccel * grip);
                push -= course * (push.magnitude * 0.12f); // turning costs speed
            }

            // Nose along the course, leading into the turn while the motor burns.
            float lead = Mathf.Lerp(80f, burning ? 20f : 6f, Mathf.InverseLerp(20f, 120f, speed)) * Mathf.Deg2Rad;
            Vector3 face = Vector3.RotateTowards(course, want, lead, 0f);
            Vector3 axis = Vector3.Cross(nose, face);
            float err = Vector3.Angle(nose, face) * Mathf.Deg2Rad;
            if (axis.sqrMagnitude < 1e-8f) axis = err > 1f ? part.transform.right : Vector3.zero;
            Vector3 spin = axis.normalized * Mathf.Min(err * 6f, 4f);
            Vector3 turn = Vector3.ClampMagnitude((spin - part.rb.angularVelocity) / 0.12f, 60f) * Mathf.Max(grip, 0.15f);

            foreach (var p in vessel.parts)
            {
                if (p == null || p.rb == null) continue;
                p.rb.AddForce(push + Vector3.Cross(turn, p.rb.worldCenterOfMass - com), ForceMode.Acceleration);
                p.rb.AddTorque(turn, ForceMode.Acceleration);
            }
        }
    }
}
