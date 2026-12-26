using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>Cockpit switches, stick and throttle of the ELE fighter. Meshes called btn_* become buttons.</summary>
    public class InternalELEFighter : InternalModule
    {
        [KSPField] public float stickTurn = 14f, throttleTravel = .11f;
        static readonly string[] Names = { "engine", "gear", "flaps", "bays", "sas", "brake", "light", "exit", "auto", "guard", "radar", "fuel", "canopy" };
        readonly Material[] mats = new Material[Names.Length]; readonly Transform[] arms = new Transform[Names.Length]; readonly Quaternion[] armRest = new Quaternion[Names.Length]; readonly Vector3[] armAt = new Vector3[Names.Length]; readonly float[] throwAt = new float[Names.Length], pushed = new float[Names.Length]; readonly bool[] state = new bool[Names.Length];
        Transform stick, throttle; Quaternion stickRest; Vector3 throttleRest, lean; float power, next; Renderer[] canopy;

        public override void OnAwake()
        {
            stick = internalProp.FindModelTransform("stick"); if (stick != null) stickRest = stick.localRotation;
            throttle = internalProp.FindModelTransform("throttle"); if (throttle != null) throttleRest = throttle.localPosition;
            for (int i = 0; i < Names.Length; i++)
            {
                var t = internalProp.FindModelTransform("btn_" + Names[i]); if (t == null) continue;
                string n = Names[i]; int id = i; InternalButton.Create(t.gameObject).OnTap(() => { pushed[id] = 1; Press(n); next = 0; });
                var lamp = internalProp.FindModelTransform("lamp_" + n); if (lamp != null) { arms[i] = t; armRest[i] = t.localRotation; armAt[i] = t.localPosition; throwAt[i] = -1; }   // a real switch: it moves, and a small lamp beside it shows the state
                var r = (lamp ?? t).GetComponent<Renderer>(); if (r != null) mats[i] = r.material;
            }
        }
        /// <summary>The canopy is solid gold outside; from the seat it is left out so the pilot can see. It keeps its shadow.</summary>
        void Glass(bool inside)
        {
            if (canopy == null) { var t = part.FindModelTransform("Canopy"); canopy = t == null ? new Renderer[0] : t.GetComponentsInChildren<Renderer>(); }
            var want = inside ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
            foreach (var r in canopy) if (r != null && r.shadowCastingMode != want) r.shadowCastingMode = want;
        }
        void LateUpdate()
        {
            if (part == null || !HighLogic.LoadedSceneIsFlight || CameraManager.Instance == null) return;
            var m = CameraManager.Instance.currentCameraMode; Glass(vessel != null && vessel.isActiveVessel && (m == CameraManager.CameraMode.IVA || m == CameraManager.CameraMode.Internal));
        }
        void OnDestroy() { if (canopy != null) Glass(false); }
        /// <summary>Moves a switch to where its system is: toggles flip, the radar knob turns, levers and handles swing, the push button dips.</summary>
        void Throw(int i)
        {
            pushed[i] = Mathf.MoveTowards(pushed[i], 0, Time.deltaTime * 4f); float want = state[i] ? 1 : 0; if (Names[i] == "exit") { arms[i].localPosition = armAt[i] - armRest[i] * Vector3.forward * (.006f * pushed[i]); return; }
            if (throwAt[i] == want) return; throwAt[i] = throwAt[i] < 0 ? want : Mathf.MoveTowards(throwAt[i], want, Time.deltaTime * (Names[i] == "gear" ? 3f : 7f)); float k = throwAt[i];
            arms[i].localRotation = armRest[i] * (Names[i] == "radar" ? Quaternion.Euler(0, 0, Mathf.Lerp(40, -40, k)) : Quaternion.Euler(Names[i] == "gear" ? Mathf.Lerp(-32, 32, k) : Names[i] == "canopy" || Names[i] == "brake" ? Mathf.Lerp(12, -42, k) : Mathf.Lerp(20, -20, k), 0, 0));
        }
        static KSPActionGroup Group(string n)
        {
            switch (n) { case "gear": return KSPActionGroup.Gear; case "brake": return KSPActionGroup.Brakes; case "light": return KSPActionGroup.Light; case "sas": return KSPActionGroup.SAS; default: return KSPActionGroup.None; }
        }
        ModuleControlSurface[] Flaps() => vessel.FindPartModulesImplementing<ModuleControlSurface>().Where(c => c.transformName.StartsWith("Flap") || c.transformName.StartsWith("Slat")).ToArray();
        ModuleAnimateGeneric Bay() => vessel.FindPartModulesImplementing<ModuleAnimateGeneric>().FirstOrDefault(a => a.animationName == "BayDoors");

        /// <summary>What each switch does; public so it can be tested.</summary>
        public void Press(string n)
        {
            if (vessel == null) return;
            var g = Group(n); if (g != KSPActionGroup.None) { vessel.ActionGroups.ToggleGroup(g); return; }
            switch (n)
            {
                case "engine": bool e = !On(n); foreach (var p in vessel.parts.Where(q => q.partInfo.name.StartsWith("ELE.FtrEngine"))) { var mm = p.FindModuleImplementing<MultiModeEngine>(); var all = p.FindModulesImplementing<ModuleEngines>(); if (e) { if (all.Count > 0) (mm != null && !mm.runningPrimary ? all.Last() : all[0]).Activate(); } else foreach (var m in all) m.Shutdown(); }
                    var own = part.FindModuleImplementing<MultiModeEngine>(); foreach (var m in part.FindModulesImplementing<ModuleEngines>()) if (!e) m.Shutdown(); else if (own == null || (m.engineID == own.primaryEngineID) == own.runningPrimary) m.Activate(); break;   // engines built into the cockpit part
                case "flaps": bool f = !On(n); foreach (var c in Flaps()) c.deploy = f; break;
                case "bays": var b = Bay(); if (b != null) b.Toggle(); break;
                case "auto": var ai = vessel.FindPartModuleImplementing<BDArmory.Control.BDModulePilotAI>(); if (ai != null) ai.TogglePilot(); break;
                case "guard": var wm = vessel.FindPartModuleImplementing<BDArmory.Control.MissileFire>(); if (wm != null) wm.ToggleGuardMode(); break;
                case "radar": var rd = vessel.FindPartModulesImplementing<BDArmory.Radar.ModuleRadar>(); bool ro = !On(n); foreach (var q in rd) if (ro) q.EnableRadar(); else q.DisableRadar(); break;
                case "fuel": vessel.FindPartModuleImplementing<ModuleELEReceiver>()?.Begin(); break;
                case "canopy": part.FindModuleImplementing<ModuleELEBoarding>()?.Both(); break;
                case "exit": var k = CameraManager.Instance.IVACameraActiveKerbal; if (k == null && part.protoModuleCrew.Count > 0) k = part.protoModuleCrew[0].KerbalRef; if (k != null) FlightEVA.SpawnEVA(k); break;
            }
        }
        public bool On(string n)
        {
            var g = Group(n); if (g != KSPActionGroup.None) return vessel.ActionGroups[g];
            switch (n)
            {
                case "engine": return vessel.FindPartModulesImplementing<ModuleEngines>().Any(m => m.EngineIgnited);
                case "flaps": return Flaps().Any(c => c.deploy);
                case "auto": var ai = vessel.FindPartModuleImplementing<BDArmory.Control.BDModulePilotAI>(); return ai != null && ai.pilotEnabled;
                case "guard": var wm = vessel.FindPartModuleImplementing<BDArmory.Control.MissileFire>(); return wm != null && wm.guardMode;
                case "radar": return vessel.FindPartModulesImplementing<BDArmory.Radar.ModuleRadar>().Any(q => q.radarEnabled);
                case "fuel": var fp = vessel.FindPartModuleImplementing<ModuleELEReceiver>(); return fp != null && fp.Busy;
                case "canopy": var bo = part.FindModuleImplementing<ModuleELEBoarding>(); return bo != null && bo.IsOpen;
                case "bays": var b = Bay(); return b != null && b.animTime > .5f;
                default: return false;
            }
        }
        public override void OnUpdate()
        {
            if (vessel == null) return;
            var s = vessel.ctrlState; lean = Vector3.MoveTowards(lean, new Vector3(s.pitch, s.yaw, s.roll), 6f * Time.deltaTime); power = Mathf.MoveTowards(power, s.mainThrottle, 2f * Time.deltaTime);
            if (stick != null) stick.localRotation = stickRest * Quaternion.Euler(lean.x * stickTurn, lean.y * stickTurn, lean.z * stickTurn);
            if (throttle != null) throttle.localPosition = throttleRest - Vector3.forward * (power * throttleTravel);
            for (int i = 0; i < arms.Length; i++) if (arms[i] != null) Throw(i);
            if (Time.time < next) return; next = Time.time + .25f;
            for (int i = 0; i < Names.Length; i++) { if (mats[i] == null) continue; bool on = On(Names[i]); state[i] = on; mats[i].SetColor("_EmissiveColor", on ? new Color(.35f, 2.2f, .6f) : Color.white); mats[i].SetColor("_Color", on ? new Color(.5f, 1f, .6f) : Color.white); }
        }
    }
}
