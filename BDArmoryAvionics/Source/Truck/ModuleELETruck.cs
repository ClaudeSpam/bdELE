using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BDArmory.Control;
using BDArmory.Radar;
using BDArmory.Targeting;
using BDArmory.Weapons;

namespace BDArmory.Avionics
{
    /// <summary>Head and tail lamps that follow the vessel's light and brake switches. Works on trucks and trailers.</summary>
    public class ModuleELELamps : PartModule
    {
        [KSPField] public string frontName = "LampF";
        [KSPField] public string rearName = "LampR";
        [KSPField] public string lightName = "headlight";
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Lamps"), UI_Toggle(disabledText = "Off", enabledText = "On", scene = UI_Scene.All)] public bool on;
        readonly List<Light> lights = new();
        Material[] front, rear;
        int shown = -1;

        public override void OnStart(StartState state)
        {
            foreach (var l in part.FindModelComponents<Light>()) lights.Add(l);
            front = Find(frontName); rear = Find(rearName);
        }
        Material[] Find(string n) => part.FindModelTransforms(n).Select(t => t.GetComponent<Renderer>()).Where(r => r != null).Select(r => r.material).ToArray();

        void Update()
        {
            bool brake = HighLogic.LoadedSceneIsFlight && vessel != null && vessel.ActionGroups[KSPActionGroup.Brakes];
            int want = (on ? 1 : 0) + (brake ? 2 : 0);
            if (want == shown) return;
            shown = want;
            foreach (var l in lights) if (l != null) l.enabled = on;
            foreach (var m in front) m.SetColor("_EmissiveColor", on ? Color.white : Color.black);
            foreach (var m in rear) m.SetColor("_EmissiveColor", brake ? Color.white : on ? new Color(.4f, .4f, .4f) : Color.black);
        }
        [KSPAction("Toggle lamps", KSPActionGroup.Light)] public void Toggle(KSPActionParam p) => on = p.type != KSPActionType.Deactivate;
    }

    /// <summary>Diesel generator, horn and engine sound.</summary>
    public class ModuleELETruck : PartModule
    {
        [KSPField(isPersistant = true, guiActive = true, guiName = "Engine"), UI_Toggle(disabledText = "Off", enabledText = "Running", scene = UI_Scene.Flight)] public bool running = true;
        [KSPField] public string fuel = "LiquidFuel";
        [KSPField] public float idleBurn = 0.0008f;     // units a second
        [KSPField] public float loadBurn = 0.012f;      // extra at full output
        [KSPField] public float chargeRate = 45f;       // electric charge a second
        [KSPField] public string engineSound = "BDArmoryAvionics/Sounds/truck_engine";
        [KSPField] public string hornSound = "BDArmoryAvionics/Sounds/truck_horn";
        AudioSource engine, horn;
        float rev;
        PartResourceDefinition ec;

        public override void OnStart(StartState state)
        {
            if (!HighLogic.LoadedSceneIsFlight) return;
            ec = PartResourceLibrary.Instance.GetDefinition("ElectricCharge");
            engine = Source(engineSound, true); horn = Source(hornSound, false);
        }
        AudioSource Source(string url, bool loop)
        {
            var clip = GameDatabase.Instance.GetAudioClip(url);
            if (clip == null) { Debug.LogWarning("[BDArmoryAvionics]: no sound " + url); return null; }
            var a = part.gameObject.AddComponent<AudioSource>();
            a.clip = clip; a.loop = loop; a.playOnAwake = false; a.spatialBlend = 1f; a.minDistance = 4f; a.maxDistance = 400f; a.rolloffMode = AudioRolloffMode.Logarithmic; a.dopplerLevel = 0f;
            return a;
        }

        public void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed || !running) return;
            part.GetConnectedResourceTotals(ec.id, out double have, out double max);
            float load = max > 0 ? Mathf.Clamp01((float)(max - have) / (chargeRate * 2f)) : 0f;
            double want = (idleBurn + loadBurn * load) * TimeWarp.fixedDeltaTime;
            double got = CheatOptions.InfinitePropellant ? want : part.RequestResource(fuel, want);
            if (got < want * 0.1) { running = false; ScreenMessages.PostScreenMessage("Truck is out of fuel", 4f, ScreenMessageStyle.UPPER_CENTER); return; }
            if (load > 0) part.RequestResource(ec.id, -(double)(chargeRate * load * TimeWarp.fixedDeltaTime));
        }

        void Update()
        {
            if (!HighLogic.LoadedSceneIsFlight || engine == null || vessel == null) return;
            bool play = running && !vessel.packed && !FlightDriver.Pause;
            if (play != engine.isPlaying) { if (play) engine.Play(); else engine.Stop(); }
            if (!play) return;
            float throttle = Mathf.Abs(vessel.ctrlState.wheelThrottle), v = (float)vessel.srfSpeed;
            float gear = Mathf.Repeat(v, 7f) / 7f;                       // climbs and drops back like gear changes
            rev = Mathf.MoveTowards(rev, Mathf.Clamp01(throttle * 0.45f + (v > 1f ? gear * 0.55f : 0f)), Time.deltaTime * 1.4f);
            engine.pitch = 0.8f + rev * 0.9f; engine.volume = GameSettings.SHIP_VOLUME * (0.35f + rev * 0.35f);
        }

        [KSPEvent(guiActive = true, guiName = "Horn")] public void Horn() { if (horn != null) { horn.volume = GameSettings.SHIP_VOLUME; horn.Play(); } }
        [KSPAction("Horn")] public void HornAction(KSPActionParam p) => Horn();
        [KSPAction("Toggle engine")] public void EngineAction(KSPActionParam p) => running = !running;
    }

    /// <summary>The truck's dash: clickable buttons from the seat, in first person or on foot with FreeIva, and a steering wheel that turns.</summary>
    public class InternalELETruck : InternalModule
    {
        [KSPField] public float steerTurn = 200f;   // degrees each way
        static readonly string[] Names = { "light", "brake", "hitch", "legs", "horn", "engine", "sas", "exit", "jacks", "stow", "stow2", "guard", "guard2", "radar", "lock", "drop", "guns", "missile", "fire", "guard3", "coax", "sight", "rear", "rear2", "loader", "smoke", "smoke2", "hatchD", "hatchC", "hatchG", "rotor", "gear", "bays", "flares", "auto", "hatchP", "eye" };
        readonly Material[] mats = new Material[Names.Length];
        readonly bool[] lit = new bool[Names.Length];
        Transform wheel; Quaternion rest; float turned, next;

        public override void OnAwake()
        {
            wheel = internalProp.FindModelTransform("steering");
            if (wheel != null) rest = wheel.localRotation;
            for (int i = 0; i < Names.Length; i++)
            {
                var t = internalProp.FindModelTransform("btn_" + Names[i]);
                if (t == null) continue;
                string n = Names[i];
                InternalButton.Create(t.gameObject).OnTap(() => { Press(n); next = 0; });
                var r = t.GetComponent<Renderer>(); if (r != null) mats[i] = r.material;
            }
        }

        /// <summary>What each button does; public so it can be tested.</summary>
        public void Press(string n)
        {
            if (vessel == null) return;
            var truck = part.FindModuleImplementing<ModuleELETruck>() ?? vessel.FindPartModuleImplementing<ModuleELETruck>();
            var tank = vessel.FindPartModuleImplementing<ModuleELETank>();
            switch (n)
            {
                case "rear": case "rear2": if (tank != null) tank.Swap(); break;
                case "loader": if (tank != null) tank.Demo(); break;
                case "smoke": case "smoke2": if (tank != null) tank.Smoke(); break;
                case "hatchD": case "hatchC": case "hatchG": var hatch = Hatch(n); if (hatch != null) hatch.Toggle(); break;
                case "rotor": var ship = vessel.FindPartModuleImplementing<ModuleELEGunship>(); if (ship != null) ship.Engines(); break;
                case "gear": vessel.ActionGroups.ToggleGroup(KSPActionGroup.Gear); break;
                case "bays": var bays = vessel.FindPartModuleImplementing<ModuleELEGunship>(); if (bays != null) bays.bayHeld = !bays.bayHeld; break;
                case "flares": var fl = vessel.FindPartModuleImplementing<ModuleELEGunship>(); if (fl != null) fl.Flares(); break;
                case "auto": var ai = vessel.FindPartModuleImplementing<ModuleELEGunshipAI>(); if (ai != null) ai.TogglePilot(); break;
                case "hatchP": var canopy = Hatch(n); if (canopy != null) canopy.Toggle(); break;
                case "eye": bool lit2 = On("eye"); foreach (var e in vessel.FindPartModulesImplementing<ModuleTargetingCamera>()) if (lit2) e.DisableCamera(); else { e.EnableCamera(); break; } break;
                case "sight": var eye = vessel.FindPartModuleImplementing<ModuleTargetingCamera>(); if (eye != null) { if (eye.cameraEnabled) eye.DisableCamera(); else eye.EnableCamera(); } break;
                case "light": vessel.ActionGroups.ToggleGroup(KSPActionGroup.Light); break;
                case "brake": vessel.ActionGroups.ToggleGroup(KSPActionGroup.Brakes); break;
                case "sas": vessel.ActionGroups.ToggleGroup(KSPActionGroup.SAS); break;
                case "horn": if (truck != null) truck.Horn(); break;
                case "engine": if (truck != null) truck.running = !truck.running; break;
                case "hitch": var h = part.FindModuleImplementing<ModuleELEHitch>(); if (h != null) h.Release(); break;
                case "legs": case "jacks": foreach (var a in Legs()) a.Toggle(); break;
                default: Weapons(n); break;
                case "exit":
                    var k = CameraManager.Instance.IVACameraActiveKerbal;
                    if (k == null && part.protoModuleCrew.Count > 0) k = part.protoModuleCrew[0].KerbalRef;
                    if (k != null) FlightEVA.SpawnEVA(k);
                    break;
            }
        }

        ModuleELEHatch Hatch(string n) { foreach (var p in vessel.parts) foreach (var m in p.Modules) if (m is ModuleELEHatch h && "hatch" + h.id == n) return h; return null; }

        IEnumerable<ModuleAnimateGeneric> Legs()
        {
            foreach (var p in vessel.parts) foreach (var m in p.Modules) if (m is ModuleAnimateGeneric a && (a.animationName == "TrailerLegs" || a.animationName == "Jacks")) yield return a;
        }

        MissileFire WM => vessel.FindPartModuleImplementing<MissileFire>();
        IEnumerable<ModuleRadar> Radars() => vessel.FindPartModulesImplementing<ModuleRadar>().Where(r => r.canScan);

        /// <summary>The gunner's and radar operator's buttons, all through BDArmory's weapon manager.</summary>
        void Weapons(string n)
        {
            var wm = WM;
            if (wm == null) { ScreenMessages.PostScreenMessage("No weapon manager on this vehicle", 3f, ScreenMessageStyle.UPPER_CENTER); return; }
            switch (n)
            {
                case "guard": case "guard2": case "guard3": wm.ToggleGuardMode(); break;
                case "radar": bool off = On("radar"); foreach (var r in Radars()) if (off) r.DisableRadar(); else r.EnableRadar(); break;
                case "lock":
                    if (!On("radar")) Press("radar");
                    var enemies = AvionicsContacts.Contacts;
                    if (AvionicsContacts.Selected == null || AvionicsContacts.Selected.radarLocked) AvionicsContacts.Cycle(1);
                    if (AvionicsContacts.Selected != null) { AvionicsContacts.Lock(AvionicsContacts.Selected); if (wm.vesselRadarData != null) wm.vesselRadarData.SlaveTurrets(); }
                    else ScreenMessages.PostScreenMessage(enemies.Count == 0 ? "Nothing on radar" : "No target selected", 2f, ScreenMessageStyle.UPPER_CENTER);
                    break;
                case "drop": foreach (var r in Radars()) r.UnlockAllTargets(); break;
                case "guns": Choose(wm, WeaponClasses.Gun, false); break;
                case "coax": Choose(wm, WeaponClasses.Gun, true); break;
                case "missile": Choose(wm, WeaponClasses.Missile, false); break;
                case "stow": case "stow2": if (wm.guardMode) wm.ToggleGuardMode(); wm.CycleWeapon(0); break;
                case "fire":
                    if (wm.guardMode) { ScreenMessages.PostScreenMessage("GUARD is on: the crew is firing for itself", 3f, ScreenMessageStyle.UPPER_CENTER); break; }
                    if (wm.selectedWeapon == null) { ScreenMessages.PostScreenMessage("Pick GUNS or MISSILE first", 2f, ScreenMessageStyle.UPPER_CENTER); break; }
                    if (wm.selectedWeapon.GetWeaponClass() == WeaponClasses.Gun) burstEnd = Time.time + 1.5f;
                    else wm.AGFire(new KSPActionParam(KSPActionGroup.None, KSPActionType.Activate));
                    break;
            }
        }
        float burstEnd; bool bursting;

        static bool Second(BDArmory.Weapons.IBDWeapon w) => w.GetShortName().StartsWith("Coax");
        static void Choose(MissileFire wm, WeaponClasses kind, bool coax)
        {
            if (wm.guardMode) wm.ToggleGuardMode();
            // BDArmory only counts a gun's rounds once it has been switched on, and drops a gun that seems empty
            if (kind == WeaponClasses.Gun) foreach (var g in wm.vessel.FindPartModulesImplementing<ModuleWeapon>())
                if (g.ammoCount <= 0) { g.part.GetConnectedResourceTotals(PartResourceLibrary.Instance.GetDefinition(g.ammoName).id, out double have, out double _); g.ammoCount = have; }
            for (int i = 1; i < wm.weaponArray.Length; i++) if (wm.weaponArray[i] != null && wm.weaponArray[i].GetWeaponClass() == kind && Second(wm.weaponArray[i]) == coax) { wm.CycleWeapon(i); return; }
            ScreenMessages.PostScreenMessage("None left", 2f, ScreenMessageStyle.UPPER_CENTER);
        }

        void Burst()
        {
            bool want = Time.time < burstEnd;
            if (want == bursting) return;
            bursting = want;
            var wm = WM; if (wm != null) wm.AGFireGunsToggle(new KSPActionParam(KSPActionGroup.None, want ? KSPActionType.Activate : KSPActionType.Deactivate));
        }

        public override void OnUpdate()
        {
            if (vessel == null) return;
            if (wheel != null)
            {
                turned = Mathf.MoveTowards(turned, vessel.ctrlState.wheelSteer * steerTurn, 420f * Time.deltaTime);
                wheel.localRotation = rest * Quaternion.AngleAxis(turned, Vector3.forward);
            }
            Burst();
            if (Time.time < next) return;
            next = Time.time + 0.2f;
            for (int i = 0; i < Names.Length; i++)
            {
                if (mats[i] == null) continue;
                bool on = On(Names[i]); lit[i] = on;
                mats[i].SetColor("_EmissiveColor", on ? new Color(.35f, 2.2f, .6f) : Color.white);
                mats[i].SetColor("_Color", on ? new Color(.5f, 1f, .6f) : Color.white);
            }
        }

        public bool On(string n)
        {
            switch (n)
            {
                case "light": return vessel.ActionGroups[KSPActionGroup.Light];
                case "brake": return vessel.ActionGroups[KSPActionGroup.Brakes];
                case "sas": return vessel.ActionGroups[KSPActionGroup.SAS];
                case "engine": var t = part.FindModuleImplementing<ModuleELETruck>() ?? vessel.FindPartModuleImplementing<ModuleELETruck>(); return t != null && t.running;
                case "hitch": var h = part.FindModuleImplementing<ModuleELEHitch>(); return h != null && h.Coupled != null;
                case "legs": foreach (var a in Legs()) return a.animTime < 0.5f; return false;
                case "jacks": foreach (var a in Legs()) return a.animTime > 0.5f; return false;
                case "guard3": case "guard": case "guard2": var w = WM; return w != null && w.guardMode;
                case "radar": foreach (var r in Radars()) if (r.radarEnabled) return true; return false;
                case "lock": foreach (var r in Radars()) if (r.locked) return true; return false;
                case "guns": case "missile": var s = WM?.selectedWeapon; return s != null && s.GetWeaponClass() == (n == "guns" ? WeaponClasses.Gun : WeaponClasses.Missile) && !Second(s);
                case "coax": var c = WM?.selectedWeapon; return c != null && Second(c);
                case "rear": case "rear2": var k = vessel.FindPartModuleImplementing<ModuleELETank>(); return k != null && k.rear;
                case "loader": var l = vessel.FindPartModuleImplementing<ModuleELETank>(); return l != null && l.Loading >= 0f;
                case "sight": var e = vessel.FindPartModuleImplementing<ModuleTargetingCamera>(); return e != null && e.cameraEnabled;
                case "rotor": var g = vessel.FindPartModuleImplementing<ModuleELEGunship>(); return g != null && g.running;
                case "gear": return vessel.ActionGroups[KSPActionGroup.Gear];
                case "bays": var b = vessel.FindPartModuleImplementing<ModuleELEGunship>(); return b != null && b.BayOpen > .5f;
                case "auto": var ai = vessel.FindPartModuleImplementing<ModuleELEGunshipAI>(); return ai != null && ai.pilotEnabled;
                case "eye": foreach (var cam in vessel.FindPartModulesImplementing<ModuleTargetingCamera>()) if (cam.cameraEnabled) return true; return false;
                case "hatchD": case "hatchC": case "hatchG": case "hatchP": var o = Hatch(n); return o != null && o.open;
                default: return false;
            }
        }
    }
}
