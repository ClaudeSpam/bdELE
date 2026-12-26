using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using BDArmory.CounterMeasure;
using BDArmory.WeaponMounts;
using BDArmory.Weapons;

namespace BDArmory.Avionics
{
    /// <summary>Tank turret: recoil, the port that throws the spent case out, the turret's rest direction, smoke, and the loader's clock.</summary>
    public class ModuleELETank : PartModule
    {
        [KSPField] public string mainGun = "120mm Gun";
        [KSPField] public float recoil = 0.32f;
        [KSPField(isPersistant = true)] public bool rear;       // gun over the engine deck, to save length in a transport
        static readonly AccessTools.FieldRef<ModuleTurret, Quaternion> standby = AccessTools.FieldRefAccess<ModuleTurret, Quaternion>("standbyLocalRotation");
        readonly List<ModuleWeapon> guns = new(); ModuleTurret turret; ModuleWeapon main; Transform barrel, flap; Vector3 barrelRest; Quaternion flapRest;
        float shot = -99f, demo = -99f;

        public float Yaw => turret != null && turret.yawTransform != null ? Mathf.DeltaAngle(0f, turret.yawTransform.localEulerAngles.y) : 0f;
        public float Pitch => turret != null && turret.pitchTransform != null ? -Mathf.DeltaAngle(0f, turret.pitchTransform.localEulerAngles.x) : 0f;
        public ModuleWeapon Main => main;
        public float Cycle => main != null && main.roundsPerMinute > 0 ? 60f / main.roundsPerMinute : 6f;
        /// <summary>Seconds into a loading cycle, scaled so a full cycle is 6; negative when the loader is resting.</summary>
        public float Loading { get { float t = (Time.time - Mathf.Max(shot, demo)) * 6f / Mathf.Min(Cycle, 8f); return t < 6f ? t : -1f; } }
        public bool Fired => shot > demo;
        public int Rounds { get { if (main == null) return 16; if (main.ammoCount > 0) return (int)main.ammoCount; var r = part.Resources[main.ammoName]; return r != null ? (int)r.amount : 0; } }

        public bool Busy { get { foreach (var g in guns) if (g.weaponState == ModuleWeapon.WeaponStates.Enabled || g.weaponState == ModuleWeapon.WeaponStates.PoweringUp) return true; return false; } }

        public override void OnStart(StartState state)
        {
            turret = part.FindModuleImplementing<ModuleTurret>(); guns.AddRange(part.FindModulesImplementing<ModuleWeapon>());
            foreach (var g in guns) if (g.shortName == mainGun) main = g;
            barrel = part.FindModelTransform("barrel"); if (barrel != null) barrelRest = barrel.localPosition;
            flap = part.FindModelTransform("flap"); if (flap != null) flapRest = flap.localRotation; Label();
        }

        [KSPEvent(guiActive = true, guiActiveEditor = false, guiName = "Gun to the rear")] public void Swap() { rear = !rear; Label(); }
        [KSPAction("Gun front / rear")] public void SwapAction(KSPActionParam p) => Swap();
        void Label() => Events["Swap"].guiName = rear ? "Gun to the front" : "Gun to the rear";
        [KSPEvent(guiActive = true, guiName = "Run the autoloader")] public void Demo() { if (Loading < 0f) demo = Time.time; }
        [KSPEvent(guiActive = true, guiName = "Smoke screen")] public void Smoke() { foreach (var d in part.FindModulesImplementing<CMDropper>()) if (d.countermeasureType == "smoke") d.DropCM(); }
        [KSPAction("Smoke screen")] public void SmokeAction(KSPActionParam p) => Smoke();

        public void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || turret == null || vessel == null || vessel.packed || turret.yawTransform == null) return;
            standby(turret) = Quaternion.AngleAxis(rear ? 180f : 0f, Vector3.up);
            if (!Busy) turret.ReturnTurret();
        }

        // ---- laying the gun from inside: it holds its direction, and the translate keys (IJKL) move it ----
        [System.NonSerialized] public bool holdAim; Vector3 hold; bool holding; float pushed;
        public bool Manual(ModuleWeapon g)
        {
            if (vessel == null || !vessel.isActiveVessel || g.aiControlled || g.slaved || g.turret != turret || turret.pitchTransform == null) return false;
            return holdAim || CameraManager.Instance != null && CameraManager.Instance.currentCameraMode != CameraManager.CameraMode.Flight && CameraManager.Instance.currentCameraMode != CameraManager.CameraMode.Map;
        }
        public Vector3 AimPoint => turret.pitchTransform.position + hold * 2000f;
        void Lay()
        {
            ModuleWeapon on = null; foreach (var g in guns) if (g.weaponState == ModuleWeapon.WeaponStates.Enabled) on = g;
            if (on == null || !Manual(on)) { holding = false; return; }
            if (!holding) { holding = true; hold = turret.pitchTransform.forward; }
            float x = (GameSettings.TRANSLATE_RIGHT.GetKey() ? 1 : 0) - (GameSettings.TRANSLATE_LEFT.GetKey() ? 1 : 0), y = (GameSettings.TRANSLATE_DOWN.GetKey() ? 1 : 0) - (GameSettings.TRANSLATE_UP.GetKey() ? 1 : 0);
            pushed = x == 0 && y == 0 ? 0f : pushed + Time.deltaTime; if (pushed == 0f) return;
            float step = Mathf.Lerp(1f, 30f, (pushed - .25f) / 1.5f) * Time.deltaTime; Vector3 up = turret.yawTransform.parent.up, side = Vector3.Cross(up, hold).normalized;
            hold = Quaternion.AngleAxis(x * step, up) * hold; float el = 90f - Vector3.Angle(up, hold), want = Mathf.Clamp(el + y * step, turret.minPitch, turret.maxPitch); hold = Quaternion.AngleAxis(el - want, side) * hold;
        }

        public static float Kick(float t) => t < 0f ? 0f : t < .06f ? t / .06f : t < .75f ? 1f - Mathf.SmoothStep(0f, 1f, (t - .06f) / .69f) : 0f;

        void Update()
        {
            if (!HighLogic.LoadedSceneIsFlight) return;
            Lay();
            if (main != null && main.timeFired > shot && main.timeFired > 0f) shot = main.timeFired;
            if (barrel != null) barrel.localPosition = barrelRest + Vector3.back * (recoil * Kick(Time.time - shot));
            float t = Loading, a = t < 0f ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.Min((t - .45f) / .2f, (1.7f - t) / .4f));
            if (flap != null) flap.localRotation = flapRest * Quaternion.AngleAxis(75f * a, Vector3.right);
        }
    }

    [HarmonyPatch(typeof(ModuleTurret), nameof(ModuleTurret.ReturnTurret))]
    static class Patch_ModuleTurret_TankMount
    {
        static bool Prefix(ModuleTurret __instance, ref bool __result)
        {
            var m = __instance.part.FindModuleImplementing<ModuleELETank>();
            if (m == null || !m.Busy) return true;
            __result = true; return false;
        }
    }

    [HarmonyPatch(typeof(ModuleWeapon), "Aim")]
    static class Patch_ModuleWeapon_TankLay
    {
        static void Prefix(ModuleWeapon __instance) => Patch_ModuleTurret_TankLay.by = __instance;
        static void Postfix(ModuleWeapon __instance)
        {
            Patch_ModuleTurret_TankLay.by = null; if (__instance.turret == null) return;
            var m = __instance.part.FindModuleImplementing<ModuleELETank>(); if (m != null && m.Manual(__instance)) __instance.finalAimTarget = m.AimPoint;
        }
    }
    [HarmonyPatch(typeof(ModuleTurret), nameof(ModuleTurret.AimToTarget))]
    static class Patch_ModuleTurret_TankLay
    {
        public static ModuleWeapon by;
        static void Prefix(ref Vector3 targetPosition) { if (by == null) return; var m = by.part.FindModuleImplementing<ModuleELETank>(); if (m != null && m.Manual(by)) targetPosition = m.AimPoint; }
    }

    /// <summary>Tank cabin: the usual buttons, plus, in the turret, a basket that turns with the gun and the autoloader working behind the crew.</summary>
    public class InternalELETank : InternalELETruck
    {
        [KSPField] public string root = "basket";
        Transform basket, trunnion, breech, block, door, ram, stub; Quaternion baseRot; Vector3 breech0, block0, door0, ram0, stub0;
        readonly Transform[] rounds = new Transform[16]; ModuleELETank tank; int advance; float last = -1f; bool taken, set;

        public override void OnAwake()
        {
            base.OnAwake(); basket = internalProp.FindModelTransform(root); if (basket == null) return;
            baseRot = basket.localRotation; trunnion = Get("trunnion"); breech = Get("breech"); block = Get("block"); door = Get("door"); ram = Get("ram"); stub = Get("stub");
            breech0 = At(breech); block0 = At(block); door0 = At(door); ram0 = At(ram); stub0 = At(stub);
            for (int i = 0; i < 16; i++) rounds[i] = Get("round" + i);
            if (stub != null) stub.gameObject.SetActive(false);
        }
        Transform Get(string n) => internalProp.FindModelTransform(n);
        static Vector3 At(Transform t) => t != null ? t.localPosition : Vector3.zero;

        /// <summary>Screens are placed in the cabin's own upright frame, then ride with it.</summary>
        void Attach()
        {
            set = true; if (internalModel == null) return;
            foreach (var p in internalModel.props) if (p != null && p != internalProp && p.transform.parent != basket) p.transform.SetParent(basket, false);
        }

        /// <summary>The conveyor: slot 3 is the bottom middle, in line with the bore.</summary>
        static Vector3 Slot(float s)
        {
            s = Mathf.Repeat(s, 16f); int i = (int)s; return Vector3.Lerp(Point(i), Point((i + 1) % 16), s - i);
        }
        static Vector3 Point(int i) => i < 7 ? new Vector3(-.42f + .14f * i, .36f, -1.15f) : i == 7 ? new Vector3(.50f, .435f, -1.15f) : i < 15 ? new Vector3(.42f - .14f * (i - 8), .51f, -1.15f) : new Vector3(-.50f, .435f, -1.15f);
        static float Ease(float t, float a, float b) => Mathf.SmoothStep(0f, 1f, (t - a) / (b - a));

        public override void OnUpdate()
        {
            base.OnUpdate(); Animate();
        }
        /// <summary>KSP only updates a cabin while somebody looks out of it; with a hatch open it is seen from outside too.</summary>
        void LateUpdate() { if (HighLogic.LoadedSceneIsFlight && CameraManager.Instance != null && CameraManager.Instance.currentCameraMode == CameraManager.CameraMode.Flight) Animate(); }

        protected virtual void Extra() { }
        void Animate()
        {
            if (basket == null || vessel == null) return;
            if (!set) Attach();
            Extra();
            if (trunnion == null) return;
            if (tank == null) { tank = part.FindModuleImplementing<ModuleELETank>(); if (tank == null) return; }
            basket.localRotation = baseRot * Quaternion.AngleAxis(tank.Yaw, Vector3.up);
            float t = tank.Loading; if (t >= 0f && last < 0f || t >= 0f && t < last) taken = false;
            bool run = t >= 0f; float level = run ? Ease(t, .9f, 1.4f) * (1f - Ease(t, 4.3f, 4.9f)) : 0f;
            trunnion.localRotation = Quaternion.AngleAxis(-tank.Pitch * (1f - level), Vector3.right);
            breech.localPosition = breech0 + Vector3.back * (.22f * (run && tank.Fired ? ModuleELETank.Kick(t) : 0f));
            float openB = run ? Ease(t, .3f, .6f) * (1f - Ease(t, 3.6f, 4.0f)) : 0f; block.localPosition = block0 + Vector3.down * (.20f * openB);
            float openD = run ? Ease(t, 1.2f, 1.6f) * (1f - Ease(t, 3.8f, 4.2f)) : 0f; door.localPosition = door0 + Vector3.right * (.215f * openD);
            // spent case: straight back out of the breech, then up through the roof port
            bool stubOn = run && tank.Fired && t > .45f && t < 1.25f; if (stub.gameObject.activeSelf != stubOn) stub.gameObject.SetActive(stubOn);
            if (stubOn) { float u = (t - .45f) / .8f; stub.localPosition = stub0 + new Vector3(0f, .30f * u * u, -.42f * Mathf.Sqrt(u)); stub.localRotation = Quaternion.AngleAxis(-70f * u, Vector3.right); }
            // conveyor moves one place on, then the ram drives that round home
            float move = run ? Ease(t, .7f, 1.5f) : 0f, push = run ? Ease(t, 1.7f, 3.2f) : 0f, back = run ? Ease(t, 3.25f, 3.75f) : 0f;
            float travel = 1.40f; ram.localPosition = ram0 + Vector3.forward * (travel * push * (1f - back));
            int left = Mathf.Min(16, tank.Rounds);
            for (int i = 0; i < 16; i++)
            {
                var r = rounds[i]; if (r == null) continue;
                int order = (int)Mathf.Repeat(i - advance, 16f); bool next = order == 0;       // order 0 is the next round to go
                Vector3 p = Slot(2f - order + move);
                bool show = order < left || next && run; if (next && run) { p += Vector3.forward * (travel * push); if (t > 3.9f) show = false; }
                r.localPosition = p; if (r.gameObject.activeSelf != show) r.gameObject.SetActive(show);
            }
            if (run && t > 5.7f && !taken) { taken = true; advance = (advance + 1) % 16; }
            last = t;
        }

    }
}
