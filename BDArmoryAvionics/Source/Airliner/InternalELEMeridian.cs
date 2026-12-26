using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Switches, yokes, throttles and cabin lamps of the ELE Meridian family. Meshes called btn_* become buttons; a digit at the end
    /// only tells copies apart, so btn_boom and btn_boom2 do the same thing. Switches for gear a version lacks say so and do nothing.
    /// </summary>
    public class InternalELEMeridian : InternalModule
    {
        [KSPField] public float yokeTurn = 60f;
        [KSPField] public float throttleTurn = 55f;
        [KSPField] public string buttons = "gear,flaps,brake,light,engine,reverse,sas,trim,ramp,door,boom,radar,cabin,chime,spoil,exit";
        class Button { public string name; public Material mat; }
        readonly List<Button> list = new();
        readonly Transform[] yokes = new Transform[2]; readonly Quaternion[] yokeRest = new Quaternion[2];
        Transform lever; Quaternion leverRest; float next, roll, power; AudioSource bell;

        public override void OnAwake()
        {
            for (int i = 0; i < 2; i++) { yokes[i] = internalProp.FindModelTransform(i == 0 ? "yokeL" : "yokeR"); if (yokes[i] != null) yokeRest[i] = yokes[i].localRotation; }
            lever = internalProp.FindModelTransform("throttle"); if (lever != null) leverRest = lever.localRotation;
            foreach (var raw in buttons.Split(','))
            {
                var t = internalProp.FindModelTransform("btn_" + raw.Trim()); if (t == null) continue;
                string n = raw.Trim().TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
                InternalButton.Create(t.gameObject).OnTap(() => { Press(n); next = 0; });
                var r = t.GetComponent<Renderer>(); list.Add(new Button { name = n, mat = r != null ? r.material : null });
            }
        }

        bool Ours(PartModule m, string kind = "") => m.part.partInfo.name.StartsWith("ELE.Mer" + kind);
        IEnumerable<ModuleEngines> Engines() => vessel.FindPartModulesImplementing<ModuleEngines>().Where(e => Ours(e));
        IEnumerable<ModuleControlSurface> Flaps() => vessel.FindPartModulesImplementing<ModuleControlSurface>().Where(c => Ours(c, "Wing") && (c.transformName.StartsWith("Flap") && c.transformName != "Flaperon" || c.transformName.StartsWith("Slat")));
        IEnumerable<ModuleAeroSurface> Spoilers() => vessel.FindPartModulesImplementing<ModuleAeroSurface>().Where(c => Ours(c, "Wing"));
        IEnumerable<ModuleAnimateGeneric> Anims(string clip) => vessel.FindPartModulesImplementing<ModuleAnimateGeneric>().Where(a => Ours(a) && a.animationName == clip);
        ModuleELERamp Ramp => vessel.FindPartModuleImplementing<ModuleELERamp>();
        ModuleELEAutoTrim Trim => vessel.FindPartModuleImplementing<ModuleELEAutoTrim>();
        BDArmory.Radar.ModuleRadar Radar => vessel.FindPartModulesImplementing<BDArmory.Radar.ModuleRadar>().Where(r => Ours(r)).OrderByDescending(r => r.omnidirectional).FirstOrDefault();
        static void Say(string s) => ScreenMessages.PostScreenMessage(s, 3f, ScreenMessageStyle.UPPER_CENTER);
        void Flip(string clip) { bool a = !Anims(clip).Any(x => x.animTime > 0.5f); foreach (var x in Anims(clip)) if (x.animTime > 0.5f != a) x.Toggle(); }

        /// <summary>What each switch does; public so it can be tested.</summary>
        public void Press(string n)
        {
            if (vessel == null) return;
            switch (n)
            {
                case "gear": vessel.ActionGroups.ToggleGroup(KSPActionGroup.Gear); break;
                case "brake": vessel.ActionGroups.ToggleGroup(KSPActionGroup.Brakes); break;
                case "light": case "lamp": vessel.ActionGroups.ToggleGroup(KSPActionGroup.Light); break;
                case "sas": vessel.ActionGroups.ToggleGroup(KSPActionGroup.SAS); break;
                case "flaps": bool f = !On("flaps"); foreach (var c in Flaps()) c.deploy = f; break;
                case "spoil": bool s = !On("spoil"); foreach (var c in Spoilers()) c.deploy = s; break;
                case "engine": bool e = !On("engine"); foreach (var m in Engines().ToArray()) if (e) m.Activate(); else m.Shutdown(); break;
                case "reverse": Flip("Reverser"); break;
                case "trim": if (Trim != null) Trim.on = !Trim.on; break;
                case "ramp": if (Ramp != null) Ramp.Toggle(); else Say("No ramp on this aircraft"); break;
                case "door": if (Anims("CargoDoor").Any()) Flip("CargoDoor"); else Say("No cargo door on this aircraft"); break;
                case "boom": var b = ELERefuel.Boom(vessel); if (b == null) Say("No refuelling boom on this aircraft"); else ELERefuel.Lower(b, !ELERefuel.Down(b)); break;
                case "radar": var r = Radar; if (r == null) Say("No radar on this aircraft"); else r.Toggle(); break;
                case "cabin": ModuleELECabinLight.Set(vessel, !On("cabin")); break;
                case "chime": Chime(); break;
                case "exit":
                    var k = CameraManager.Instance.IVACameraActiveKerbal;
                    if (k == null && part.protoModuleCrew.Count > 0) k = part.protoModuleCrew[0].KerbalRef;
                    if (k != null) FlightEVA.SpawnEVA(k);
                    break;
            }
        }
        void Chime()
        {
            if (bell == null)
            {
                const int rate = 22050; var d = new float[rate];
                for (int i = 0; i < d.Length; i++) { float t = (float)i / rate; d[i] = 0.35f * (Mathf.Sin(6.2832f * 587f * t) * Mathf.Exp(-t * 5f) + (t > 0.35f ? Mathf.Sin(6.2832f * 494f * (t - 0.35f)) * Mathf.Exp(-(t - 0.35f) * 5f) : 0f)); }
                var clip = AudioClip.Create("ELE chime", rate, 1, rate, false); clip.SetData(d, 0);
                bell = part.gameObject.AddComponent<AudioSource>(); bell.clip = clip; bell.playOnAwake = false; bell.spatialBlend = 0f;
            }
            bell.volume = GameSettings.SHIP_VOLUME; bell.Play();
        }

        public bool On(string n)
        {
            switch (n)
            {
                case "gear": return vessel.ActionGroups[KSPActionGroup.Gear];
                case "brake": return vessel.ActionGroups[KSPActionGroup.Brakes];
                case "light": case "lamp": return vessel.ActionGroups[KSPActionGroup.Light];
                case "sas": return vessel.ActionGroups[KSPActionGroup.SAS];
                case "flaps": return Flaps().Any(c => c.deploy);
                case "spoil": return Spoilers().Any(c => c.deploy);
                case "engine": return Engines().Any(m => m.EngineIgnited);
                case "reverse": return Anims("Reverser").Any(a => a.animTime > 0.5f);
                case "trim": return Trim != null && Trim.on;
                case "ramp": return Ramp != null && Ramp.Open;
                case "door": return Anims("CargoDoor").Any(a => a.animTime > 0.5f);
                case "boom": var b = ELERefuel.Boom(vessel); return b != null && ELERefuel.Down(b);
                case "radar": var r = Radar; return r != null && r.radarEnabled;
                case "cabin": return ModuleELECabinLight.Lit(vessel);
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
            foreach (var b in list)
            {
                if (b.mat == null) continue;
                bool on = On(b.name);
                b.mat.SetColor("_EmissiveColor", on ? new Color(.35f, 2.2f, .6f) : Color.white);
                b.mat.SetColor("_Color", on ? new Color(.5f, 1f, .6f) : Color.white);
            }
        }
    }

    /// <summary>Cabin lamps inside one part, switched for the whole aircraft.</summary>
    public class ModuleELECabinLight : PartModule
    {
        [KSPField(isPersistant = true, guiActive = true, guiName = "Cabin lights"), UI_Toggle(disabledText = "Dim", enabledText = "On", scene = UI_Scene.Flight)] public bool on = true;
        InternalModel seen; Light[] lights; float[] full; bool shown;
        static IEnumerable<ModuleELECabinLight> All(Vessel v) => v.FindPartModulesImplementing<ModuleELECabinLight>();
        public static bool Lit(Vessel v) => All(v).Any(m => m.on);
        public static void Set(Vessel v, bool on) { foreach (var m in All(v)) m.on = on; }
        void Update()
        {
            if (!HighLogic.LoadedSceneIsFlight || part.internalModel == null) return;
            if (seen != part.internalModel) { seen = part.internalModel; lights = seen.GetComponentsInChildren<Light>(true).Where(l => l.name.StartsWith("cabinLight")).ToArray(); full = lights.Select(l => l.intensity).ToArray(); shown = !on; }
            if (shown == on) return;
            shown = on; for (int i = 0; i < lights.Length; i++) if (lights[i] != null) lights[i].intensity = full[i] * (on ? 1f : 0.2f);
        }
    }

    /// <summary>Belly doors of the freighter: they swing out of the way as the ramp leaves its seat.</summary>
    public class ModuleELEPetals : PartModule
    {
        [KSPField] public string right = "PetalR";
        [KSPField] public string left = "PetalL";
        [KSPField] public float open = 105f;
        [KSPField] public float lead = 6f;           // ramp degrees over which the doors open fully
        Transform r, l; Quaternion r0, l0; ModuleELERamp ramp; float at = -1f;
        public override void OnStart(StartState state)
        {
            ramp = part.FindModuleImplementing<ModuleELERamp>(); r = part.FindModelTransform(right); l = part.FindModelTransform(left);
            if (r != null) r0 = r.localRotation; if (l != null) l0 = l.localRotation;
        }
        void LateUpdate()
        {
            if (ramp == null || r == null || l == null) return;
            float a = Mathf.SmoothStep(0f, open, Mathf.Clamp01(ramp.angle / lead));
            if (Mathf.Abs(a - at) < 0.01f) return;
            at = a; r.localRotation = r0 * Quaternion.AngleAxis(-a, Vector3.right); l.localRotation = l0 * Quaternion.AngleAxis(-a, Vector3.right);
        }
    }

    /// <summary>The big picture at the boom operator's desk: a camera under the tail looking along the boom.</summary>
    public class InternalELEBoomView : InternalModule
    {
        [KSPField] public string screen = "screenBoom";
        [KSPField] public float width = 1.48f;
        [KSPField] public float height = 0.62f;
        [KSPField] public float fov = 62f;
        [KSPField] public float rate = 15f;
        RenderTexture rt; Camera far, near; GameObject quad; float next; Transform eye;

        void Build()
        {
            var t = internalProp.FindModelTransform(screen); if (t == null) return;
            rt = new RenderTexture(1024, Mathf.RoundToInt(1024 * height / width), 24);
            quad = new GameObject("boomPicture") { layer = 20 }; quad.transform.SetParent(t, false);
            var m = new Mesh { vertices = new[] { new Vector3(-width / 2, -height / 2), new Vector3(width / 2, -height / 2), new Vector3(width / 2, height / 2), new Vector3(-width / 2, height / 2) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 } };
            quad.AddComponent<MeshFilter>().sharedMesh = m; quad.AddComponent<MeshRenderer>().material = new Material(Shader.Find("KSP/Unlit")) { mainTexture = rt };
        }
        Camera Copy(Camera from, string n) { var g = new GameObject("ELE " + n); var c = g.AddComponent<Camera>(); c.CopyFrom(from); c.enabled = false; c.targetTexture = rt; c.fieldOfView = fov; c.aspect = width / height; return c; }

        public override void OnUpdate()
        {
            if (vessel == null || Time.time < next) return;
            next = Time.time + 1f / rate;
            if (eye == null) { foreach (var p in vessel.parts) { eye = p.partInfo.name.StartsWith("ELE.Mer") ? p.FindModelTransform("boomEye") : null; if (eye != null) break; } if (eye == null) return; }
            if (rt == null) { Build(); if (rt == null) return; }
            var main = FlightCamera.fetch.cameras.FirstOrDefault(c => c != null && c.name == "Camera 00"); if (main == null) main = FlightCamera.fetch.mainCamera;
            var sky = ScaledCamera.Instance != null ? ScaledCamera.Instance.cam : null;
            if (near == null) { near = Copy(main, "boom camera"); near.nearClipPlane = 0.1f; near.farClipPlane = 60000f; if (sky != null) far = Copy(sky, "boom sky"); }
            if (far != null) { far.transform.SetPositionAndRotation(ScaledSpace.LocalToScaledSpace(eye.position), eye.rotation); far.Render(); near.clearFlags = CameraClearFlags.Depth; }
            near.transform.SetPositionAndRotation(eye.position, eye.rotation); near.Render();
        }
        void OnDestroy() { if (near != null) Destroy(near.gameObject); if (far != null) Destroy(far.gameObject); if (quad != null) Destroy(quad); if (rt != null) { rt.Release(); Destroy(rt); } }
    }
}

namespace BDArmory.Avionics
{
    /// <summary>Both axles of a four-wheel leg roll with the one wheel the game simulates.</summary>
    public class ModuleELEBogie : PartModule
    {
        [KSPField] public string wheel = "WheelPivot";
        [KSPField] public string pairs = "pair0,pair1";
        Transform w; Transform[] p;
        public override void OnStart(StartState state) { w = part.FindModelTransform(wheel); p = pairs.Split(',').Select(n => part.FindModelTransform(n)).Where(t => t != null).ToArray(); }
        void LateUpdate() { if (w != null && p != null && HighLogic.LoadedSceneIsFlight) foreach (var t in p) t.localRotation = w.localRotation; }
    }
}
