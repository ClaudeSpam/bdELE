using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>Flight deck switches, yokes and throttles of the ELE airlifter. Meshes called btn_* become buttons.</summary>
    public class InternalELEAirlifter : InternalModule
    {
        [KSPField] public float yokeTurn = 70f;
        [KSPField] public float throttleTurn = 55f;
        static readonly string[] Names = { "gear", "flaps", "brake", "light", "engine", "reverse", "sas", "ramp", "ramp2", "latch", "release", "drop", "hold", "auto", "bell", "exit" };
        readonly Material[] mats = new Material[Names.Length];
        readonly Transform[] yokes = new Transform[2]; readonly Quaternion[] yokeRest = new Quaternion[2];
        Transform lever; Quaternion leverRest; float next, roll, power; AudioSource bell;

        public override void OnAwake()
        {
            for (int i = 0; i < 2; i++) { yokes[i] = internalProp.FindModelTransform(i == 0 ? "yokeL" : "yokeR"); if (yokes[i] != null) yokeRest[i] = yokes[i].localRotation; }
            lever = internalProp.FindModelTransform("throttle"); if (lever != null) leverRest = lever.localRotation;
            for (int i = 0; i < Names.Length; i++)
            {
                var t = internalProp.FindModelTransform("btn_" + Names[i]);
                if (t == null) continue;
                string n = Names[i];
                InternalButton.Create(t.gameObject).OnTap(() => { Press(n); next = 0; });
                var r = t.GetComponent<Renderer>(); if (r != null) mats[i] = r.material;
            }
        }

        IEnumerable<ModuleEngines> Engines() => vessel.FindPartModulesImplementing<ModuleEngines>().Where(e => e.part.partInfo.name.StartsWith("ELE.Lift"));
        IEnumerable<ModuleControlSurface> Flaps() => vessel.FindPartModulesImplementing<ModuleControlSurface>().Where(c => c.part.partInfo.name.StartsWith("ELE.LiftWingIn"));
        IEnumerable<ModuleAnimateGeneric> Reversers() => vessel.FindPartModulesImplementing<ModuleAnimateGeneric>().Where(a => a.animationName == "Reverser");
        ModuleELETiedown Floor => vessel.FindPartModuleImplementing<ModuleELETiedown>();
        ModuleELERamp Ramp => vessel.FindPartModuleImplementing<ModuleELERamp>();

        /// <summary>What each switch does; public so it can be tested.</summary>
        public void Press(string n)
        {
            if (vessel == null) return;
            switch (n)
            {
                case "gear": vessel.ActionGroups.ToggleGroup(KSPActionGroup.Gear); break;
                case "brake": vessel.ActionGroups.ToggleGroup(KSPActionGroup.Brakes); break;
                case "light": vessel.ActionGroups.ToggleGroup(KSPActionGroup.Light); break;
                case "sas": vessel.ActionGroups.ToggleGroup(KSPActionGroup.SAS); break;
                case "flaps": bool f = !On("flaps"); foreach (var c in Flaps()) c.deploy = f; break;
                case "engine": bool e = !On("engine"); foreach (var m in Engines().ToArray()) if (e) m.Activate(); else m.Shutdown(); break;
                case "reverse": bool r = !On("reverse"); foreach (var a in Reversers()) if ((a.animTime > 0.5f) != r) a.Toggle(); break;
                case "ramp": case "ramp2": if (Ramp != null) Ramp.Toggle(); break;
                case "latch": if (Floor != null) Floor.Latch(); break;
                case "release": if (Floor != null) Floor.Release(); break;
                case "drop": if (Floor != null) Floor.Drop(); break;
                case "hold": bool h = !On("hold"); foreach (var l in vessel.FindPartModulesImplementing<ModuleELEHoldLights>()) l.on = h; break;
                case "auto": bool a2 = !On("auto"); foreach (var t in ModuleELETiedown.On(vessel)) t.auto = a2; break;
                case "bell": Bell(); break;
                case "exit":
                    var k = CameraManager.Instance.IVACameraActiveKerbal;
                    if (k == null && part.protoModuleCrew.Count > 0) k = part.protoModuleCrew[0].KerbalRef;
                    if (k != null) FlightEVA.SpawnEVA(k);
                    break;
            }
        }
        void Bell()
        {
            if (bell == null)
            {
                var clip = GameDatabase.Instance.GetAudioClip("BDArmoryAvionics/Sounds/truck_horn"); if (clip == null) return;
                bell = part.gameObject.AddComponent<AudioSource>(); bell.clip = clip; bell.playOnAwake = false; bell.spatialBlend = 1f; bell.minDistance = 8f; bell.maxDistance = 200f; bell.pitch = 1.4f;
            }
            bell.volume = GameSettings.SHIP_VOLUME; bell.Play();
        }

        public bool On(string n)
        {
            switch (n)
            {
                case "gear": return vessel.ActionGroups[KSPActionGroup.Gear];
                case "brake": return vessel.ActionGroups[KSPActionGroup.Brakes];
                case "light": return vessel.ActionGroups[KSPActionGroup.Light];
                case "sas": return vessel.ActionGroups[KSPActionGroup.SAS];
                case "flaps": return Flaps().Any(c => c.deploy);
                case "engine": return Engines().Any(m => m.EngineIgnited);
                case "reverse": return Reversers().Any(a => a.animTime > 0.5f);
                case "ramp": case "ramp2": return Ramp != null && Ramp.Open;
                case "latch": return ModuleELETiedown.Count(vessel) > 0;
                case "hold": return vessel.FindPartModulesImplementing<ModuleELEHoldLights>().Any(l => l.on);
                case "auto": return ModuleELETiedown.On(vessel).Any(t => t.auto);
                default: return false;
            }
        }

        public override void OnUpdate()
        {
            if (vessel == null) return;
            roll = Mathf.MoveTowards(roll, vessel.ctrlState.roll, 4f * Time.deltaTime); power = Mathf.MoveTowards(power, vessel.ctrlState.mainThrottle, 2f * Time.deltaTime);
            for (int i = 0; i < 2; i++) if (yokes[i] != null) yokes[i].localRotation = yokeRest[i] * Quaternion.AngleAxis(roll * yokeTurn, Vector3.forward);
            if (lever != null) lever.localRotation = leverRest * Quaternion.AngleAxis(power * throttleTurn - throttleTurn * 0.5f, Vector3.right);
            if (Time.time < next) return;
            next = Time.time + 0.25f;
            for (int i = 0; i < Names.Length; i++)
            {
                if (mats[i] == null) continue;
                bool on = On(Names[i]);
                mats[i].SetColor("_EmissiveColor", on ? new Color(.35f, 2.2f, .6f) : Color.white);
                mats[i].SetColor("_Color", on ? new Color(.5f, 1f, .6f) : Color.white);
            }
        }
    }

    /// <summary>
    /// Lets a crew member walk in the hold among the real vehicles. The hold's interior is only invisible walls; this adds the tied-down
    /// vehicles to it, and shows each cabin's inside only while the camera is in that cabin, so cabins never draw over the hold.
    /// </summary>
    public class ModuleELEHoldWalk : PartModule
    {
        GameObject cargo; int seen = -1; float next;
        readonly Dictionary<InternalModel, bool> shown = new();
        readonly Dictionary<InternalModel, Collider> shells = new();

        static bool InCabin => CameraManager.Instance != null && (CameraManager.Instance.currentCameraMode == CameraManager.CameraMode.IVA || CameraManager.Instance.currentCameraMode == CameraManager.CameraMode.Internal);
        bool Lead => vessel.FindPartModuleImplementing<ModuleELEHoldWalk>() == this;

        void LateUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel != FlightGlobals.ActiveVessel) return;
            if (!InCabin) { if (shown.Count > 0) { foreach (var k in shown.Keys) if (k != null) k.SetVisible(true); shown.Clear(); shells.Clear(); } return; }
            Obstacles();
            if (Lead) Cabins();
        }

        void Cabins()
        {
            var cam = InternalCamera.Instance; if (cam == null) return;
            var at = cam.transform.position;
            foreach (var p in vessel.parts)
            {
                var m = p.internalModel; if (m == null) continue;
                if (!shells.TryGetValue(m, out var shell)) { var t = m.FindModelTransform("shellCollider"); shells[m] = shell = t != null ? t.GetComponent<Collider>() : null; }
                if (shell == null) continue;
                bool inside = Inside(shell, at);
                if (shown.TryGetValue(m, out bool was) && was == inside) continue;
                shown[m] = inside; m.SetVisible(inside);
            }
        }
        /// <summary>Within the shell's own box, so a banked aircraft makes no difference.</summary>
        static bool Inside(Collider c, Vector3 at)
        {
            var b = c is MeshCollider mc && mc.sharedMesh != null ? mc.sharedMesh.bounds : new Bounds(c.transform.InverseTransformPoint(c.bounds.center), c.bounds.size);
            b.Expand(0.02f); return b.Contains(c.transform.InverseTransformPoint(at));
        }

        /// <summary>Copies the collision shapes of the vehicles tied to this section into the walking space.</summary>
        void Obstacles()
        {
            var tie = part.FindModuleImplementing<ModuleELETiedown>();
            if (tie == null || part.internalModel == null) { return; }
            int now = tie.loads.Count == 0 ? 0 : tie.loads.Aggregate(17, (a, l) => a * 31 + (int)l.root);
            if (cargo != null && now == seen) return;
            if (Time.time < next) return; next = Time.time + 0.5f;
            seen = now; if (cargo != null) Destroy(cargo);
            cargo = new GameObject("cargoShapes"); cargo.transform.SetParent(part.internalModel.transform, false);
            foreach (var l in tie.loads) foreach (var p in tie.PartsOf(l)) foreach (var c in p.FindModelComponents<Collider>())
            {
                if (c.isTrigger || !c.enabled || c.GetType().Name == "WheelCollider") continue;
                var g = new GameObject(c.name) { layer = 16 }; var t = g.transform;
                t.position = InternalSpace.WorldToInternal(c.transform.position); t.rotation = InternalSpace.WorldToInternal(c.transform.rotation); t.localScale = c.transform.lossyScale; t.SetParent(cargo.transform, true);
                if (c is BoxCollider b) { var n = g.AddComponent<BoxCollider>(); n.center = b.center; n.size = b.size; }
                else if (c is SphereCollider s) { var n = g.AddComponent<SphereCollider>(); n.center = s.center; n.radius = s.radius; }
                else if (c is CapsuleCollider k) { var n = g.AddComponent<CapsuleCollider>(); n.center = k.center; n.radius = k.radius; n.height = k.height; n.direction = k.direction; }
                else if (c is MeshCollider m) { var n = g.AddComponent<MeshCollider>(); n.sharedMesh = m.sharedMesh; n.convex = m.convex; }
            }
        }
        void OnDestroy() { if (cargo != null) Destroy(cargo); }
    }
}
