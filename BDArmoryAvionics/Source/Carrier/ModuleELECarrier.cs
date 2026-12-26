using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using BDArmory.Control;
using BDArmory.WeaponMounts;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    /// <summary>
    /// A launcher truck for long ground-to-ground missiles, one or two tubes of any size, closed by a hinged hatch or a cap that is blown off.
    /// Missiles are ordinary parts held by the tail inside a tube. BDArmory's MissileTurret fires them and ModuleELEErector raises them;
    /// this module sizes the truck, opens the tube before the shot and keeps the missile straight until its tail is out.
    /// </summary>
    public partial class ModuleELECarrier : PartModule, IPartMassModifier, IPartCostModifier
    {
        const string G = "elecarrier";
        [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Tube diameter", guiFormat = "0.00", guiUnits = " m", groupName = G, groupDisplayName = "Launch tubes"), UI_FloatRange(minValue = CarrierPlan.MinWide, maxValue = CarrierPlan.MaxWide, stepIncrement = .05f, scene = UI_Scene.Editor)] public float diameter = 1.1f;
        [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Tube length", guiFormat = "0.00", guiUnits = " m", groupName = G), UI_FloatRange(minValue = CarrierPlan.MinLong, maxValue = CarrierPlan.MaxLong, stepIncrement = .25f, scene = UI_Scene.Editor)] public float length = 10.5f;
        [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Tubes", groupName = G), UI_ChooseOption(options = new[] { "1", "2" }, scene = UI_Scene.Editor)] public string tubes = "1";
        [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Tube cap", groupName = G), UI_ChooseOption(options = new[] { "hatch", "blast" }, display = new[] { "Hinged hatch", "Explosive cap" }, scene = UI_Scene.Editor)] public string cap = "hatch";
        [KSPField(guiActiveEditor = true, guiName = "Truck", groupName = G)] public string size = "";
        [KSPField(guiActive = true, guiActiveEditor = true, guiName = "Tube 1", groupName = G, groupDisplayName = "Launch tubes")] public string tube1 = "";
        [KSPField(guiActive = true, guiActiveEditor = true, guiName = "Tube 2", groupName = G)] public string tube2 = "";
        [KSPField(isPersistant = true)] public bool open;             // hatches opened by hand
        [KSPField] public float eject = 12f;                          // m/s the tube pushes the missile out with
        [KSPField] public string steerWheel = "ELE.HeavyWheelSteer", driveWheel = "ELE.HeavyWheelDrive";

        public int TubeCount => tubes == "2" ? 2 : 1;
        public bool Hatch => cap != "blast";
        MissileTurret mount; ModuleELEErector erector; bool loading, started; readonly bool[] firing = new bool[2], ready = new bool[2]; readonly float[] lid = new float[2]; float stand, lookNext; string shown = "";

        // ---------------- set-up
        public override void OnLoad(ConfigNode node) { loading = true; Shape(); loading = false; }
        public override void OnStart(StartState state)
        {
            mount = part.FindModuleImplementing<MissileTurret>(); erector = part.FindModuleImplementing<ModuleELEErector>();
            loading = true; Shape(); loading = false; if (mount != null) mount.railLength = length;
            foreach (var f in new[] { nameof(diameter), nameof(length), nameof(tubes), nameof(cap) }) Fields[f].uiControlEditor.onFieldChanged = (_, _) => Resize();
            if (state == StartState.Editor) GameEvents.onEditorPartEvent.Add(Edited); shown = tubes; Menu(); Look(); started = true;
        }
        void OnDestroy() { GameEvents.onEditorPartEvent.Remove(Edited); foreach (var m in made) if (m != null && part != null && part.partInfo != null && part != part.partInfo.partPrefab) Destroy(m); }
        void Menu()
        {
            ((UI_FloatRange)Fields[nameof(diameter)].uiControlEditor).maxValue = TubeCount == 2 ? CarrierPlan.MaxTwin : CarrierPlan.MaxWide; Fields[nameof(tube2)].guiActive = Fields[nameof(tube2)].guiActiveEditor = TubeCount == 2;
            if (part.FindModuleImplementing<ModuleELERoadWheels>() != null) { Events[nameof(FitWheels)].guiActiveEditor = false; Events[nameof(FitTubes)].guiActiveEditor = false; } var e = Events[nameof(Lids)]; e.guiActive = e.guiActiveEditor = Hatch; e.guiName = open ? "Close hatches" : "Open hatches";
        }
        public float GetModuleMass(float defaultMass, ModifierStagingSituation sit) => plan == null ? 0 : plan.Mass - defaultMass;
        public ModifierChangeWhen GetModuleMassChangeWhen() => ModifierChangeWhen.FIXED;
        public float GetModuleCost(float defaultCost, ModifierStagingSituation sit) => plan == null ? 0 : plan.Cost - defaultCost;
        public ModifierChangeWhen GetModuleCostChangeWhen() => ModifierChangeWhen.FIXED;
        static void Say(string t) => ScreenMessages.PostScreenMessage(t, 5f, ScreenMessageStyle.UPPER_CENTER);

        [KSPEvent(guiActive = true, guiActiveEditor = true, guiName = "Open hatches", groupName = G)] public void Lids() { open = !open; Menu(); }
        [KSPAction("Open or close hatches")] public void LidsAction(KSPActionParam p) { if (Hatch) Lids(); }

        // ---------------- hangar
        /// <summary>Applies the menu's settings: truck, nodes, missiles and wheels follow.</summary>
        public void Resize()
        {
            if (tubes == "1" && shown == "2" && Held(1) != null) { tubes = "2"; Say("Take the missile out of tube 2 first"); }
            if (TubeCount == 2 && diameter > CarrierPlan.MaxTwin) { diameter = CarrierPlan.MaxTwin; Say($"Two tubes side by side go up to {CarrierPlan.MaxTwin:0.0} m each"); }
            shown = tubes; Shape(); Menu(); Look(); if (mount != null) mount.railLength = length;
            if (!HighLogic.LoadedSceneIsEditor || EditorLogic.fetch?.ship == null || !EditorLogic.fetch.ship.Contains(part)) return;
            GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship); wheelsAt = Time.realtimeSinceStartup + .3f;
        }
        float wheelsAt = -1;
        IEnumerable<AttachNode> WheelNodes => part.attachNodes.Where(n => n.id.StartsWith("wheel"));

        [KSPEvent(guiActiveEditor = true, guiName = "Fit tubes to missile", groupName = G)]
        public void FitTubes()
        {
            var ms = Enumerable.Range(0, 2).Select(Held).Where(m => m != null).ToList(); if (ms.Count == 0) { Say("Put a missile in the tube first"); return; }
            float d = 0, l = 0; foreach (var m in ms) { Measure(m, Turn(m), out var b, out float across); d = Mathf.Max(d, across + .06f); l = Mathf.Max(l, b.size.y + .25f); }
            diameter = Mathf.Max(CarrierPlan.MinWide, Mathf.Ceil(d * 20 - .001f) / 20); length = Mathf.Max(CarrierPlan.MinLong, Mathf.Ceil(l * 4 - .001f) / 4);
            if (diameter > CarrierPlan.MaxWide || length > CarrierPlan.MaxLong) Say("That missile is bigger than the biggest tube"); diameter = Mathf.Min(diameter, CarrierPlan.MaxWide); length = Mathf.Min(length, CarrierPlan.MaxLong); Resize();
        }

        [KSPEvent(guiActiveEditor = true, guiName = "Fit wheels", groupName = G)]
        public void FitWheels()
        {
            var ed = EditorLogic.fetch; if (ed == null || ed.ship == null || !ed.ship.Contains(part)) { Say("Place the truck first"); return; }
            bool any = false;
            foreach (var n in WheelNodes.ToList())
            {
                int a = n.id[5] - '0'; bool on = a <= plan.Axles.Length;
                if (!on && n.attachedPart != null) { Drop(n.attachedPart); n.attachedPart = null; any = true; }
                else if (on && n.attachedPart == null) { any |= Wheel(n, a <= 4 ? steerWheel : driveWheel); }
            }
            Nodes(); if (any) { ed.SetBackup(); }
        }
        static void Drop(Part w)
        {
            foreach (var s in w.symmetryCounterparts) if (s != null) s.symmetryCounterparts.Remove(w); w.symmetryCounterparts.Clear();
            foreach (var q in EditorLogicBase.FindPartsInChildren(w)) { if (EditorLogic.fetch.ship.Contains(q)) EditorLogic.fetch.ship.Remove(q); q.OnDelete(); }
            if (w.parent != null) w.parent.children.Remove(w); w.transform.parent = null; Destroy(w.gameObject);
        }
        bool Wheel(AttachNode n, string name)
        {
            var info = PartLoader.getPartInfoByName(name); if (info == null) { Say("Heavy wheels are missing"); return false; }
            var p = Instantiate(info.partPrefab); p.gameObject.SetActive(true); p.name = info.name; p.partInfo = info; p.persistentId = FlightGlobals.CheckPartpersistentId(p.persistentId, p, false, true); p.InitializeModules();
            bool left = n.id.EndsWith("L"); p.transform.rotation = part.transform.rotation * Quaternion.Inverse(new Quaternion(.7071068f, 0, 0, .7071068f)) * (left ? Quaternion.identity : new Quaternion(0, 1, 0, 0)); var own = p.FindAttachNode("hub");
            p.transform.position = part.transform.TransformPoint(n.position) - p.transform.rotation * own.position; p.isAttached = true; EditorLogic.fetch.ship.Add(p); p.setParent(part); p.transform.parent = part.transform; own.attachedPart = part; n.attachedPart = p;
            p.attPos0 = p.transform.localPosition; p.attRotation0 = p.transform.localRotation; p.onAttach(part); for (int i = 0; i < p.Modules.Count; i++) p.Modules[i].enabled = true; return true;
        }

        void Edited(ConstructionEventType what, Part p)
        {
            if (part == null || part.partInfo == null || plan == null) return;
            if (what == ConstructionEventType.PartAttached || what == ConstructionEventType.PartDetached || what == ConstructionEventType.PartDeleted)
            {
                Nodes(); Look(); if (what != ConstructionEventType.PartAttached || p == null) return;
                for (int i = 0; i < 2; i++) if (Held(i) == p && Bad(p, i) is string no) Say($"{p.partInfo.title}: {no}");
            }
        }

        // ---------------- missiles
        public Part Held(int i) => part.FindAttachNode("tube" + (i + 1))?.attachedPart is Part a && a != part.parent ? a : part.FindAttachNode("tubeRail" + (i + 1))?.attachedPart is Part b && b != part.parent ? b : null;
        int TubeOf(Part m) { for (int i = 0; i < TubeCount; i++) if (Held(i) == m) return i; return -1; }
        Quaternion Turn(Part m) => Quaternion.Inverse(part.transform.rotation) * m.transform.rotation;

        static readonly Dictionary<string, Vector3[]> outlines = new();
        /// <summary>Every visible corner of the missile, in its own space.</summary>
        static Vector3[] Outline(Part m)
        {
            if (outlines.TryGetValue(m.partInfo.name, out var got)) return got; var pre = m.partInfo.partPrefab; var dots = new List<Vector3>(); var known = new HashSet<long>();
            foreach (var f in pre.transform.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = f.GetComponent<Renderer>(); if (f.sharedMesh == null || r == null || !r.enabled || !f.sharedMesh.isReadable) continue; bool seen = true; for (var t = f.transform; t != null && t != pre.transform; t = t.parent) seen &= t.gameObject.activeSelf; if (!seen) continue;
                foreach (var v in f.sharedMesh.vertices) { var q = pre.transform.InverseTransformPoint(f.transform.TransformPoint(v)); int x = Mathf.RoundToInt(q.x * 100), y = Mathf.RoundToInt(q.y * 100), z = Mathf.RoundToInt(q.z * 100); if (known.Add(((long)(x + 100000) << 40) | ((long)(y + 100000) << 20) | (long)(uint)(z + 100000))) dots.Add(new Vector3(x / 100f, y / 100f, z / 100f)); }
            }
            if (dots.Count < 20) { var s = Hardpoints.Size(pre); for (int i = 0; i < 8; i++) dots.Add(s.center + Vector3.Scale(s.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))); }
            return outlines[m.partInfo.name] = dots.ToArray();
        }
        /// <summary>Box round the missile in the truck's axes, and the bore it needs.</summary>
        static void Measure(Part m, Quaternion turn, out Bounds box, out float across)
        {
            var o = Outline(m); box = new Bounds(turn * o[0], Vector3.zero); foreach (var q in o) box.Encapsulate(turn * q); float far = 0; var c = box.center;
            foreach (var q in o) { var p = turn * q - c; far = Mathf.Max(far, p.x * p.x + p.z * p.z); } across = 2 * Mathf.Sqrt(far);
        }
        /// <summary>What is wrong with this missile in this tube, or null.</summary>
        string Bad(Part m, int i)
        {
            if (m.FindModuleImplementing<MissileLauncher>() == null) return "not a missile"; var turn = Turn(m); if ((turn * Hardpoints.NoseOf(m)).y < .9f) return "turn it nose to the hatch";
            Measure(m, turn, out var b, out float across); float room = length - .15f; var no = new List<string>();
            if (across > diameter + .005f) no.Add($"too wide, needs {Mathf.Ceil(across * 20) / 20:0.00} m"); if (b.size.y > room + .005f) no.Add($"too long, needs {Mathf.Ceil((b.size.y + .15f) * 4) / 4:0.00} m"); return no.Count == 0 ? null : string.Join("; ", no);
        }
        /// <summary>Centres the missile in its tube with its tail on the base plate.</summary>
        void Seat(Part m, AttachNode n, int i)
        {
            var own = m.FindAttachNodeByPart(part); if (own == null) return; var turn = Turn(m); Measure(m, turn, out var b, out _); var to = plan.TubeNode(Mathf.Min(i, plan.Tubes - 1));
            var at = new Vector3(to.x - b.center.x, to.y - b.min.y, to.z - b.center.z); m.transform.position = part.transform.TransformPoint(at); m.attPos0 = m.transform.localPosition; n.position = n.originalPosition = at + turn * own.position;
        }
        void Look() { tube1 = State(0); tube2 = State(1); }
        string State(int i)
        {
            if (firing[i]) return "Launching"; var m = Held(i); if (m == null) return "Empty"; string t = m.partInfo.title; if (t.Length > 26) t = t.Substring(0, 25) + "…"; var no = Bad(m, i); return no == null ? t + ": fits" : $"<color=#ff7a50>{t}: {no}</color>";
        }

        // ---------------- working
        public void Update()
        {
            if (!started || plan == null) return;
            if (wheelsAt > 0 && Time.realtimeSinceStartup > wheelsAt) { wheelsAt = -1; if (WheelNodes.Any(n => n.attachedPart != null)) FitWheels(); }
            if (Time.time > lookNext) { lookNext = Time.time + .7f; if (UIPartActionController.Instance?.GetItem(part) != null) Look(); }
            float up = erector != null ? erector.Angle : 0; bool flight = HighLogic.LoadedSceneIsFlight; if (up != upWas) { upWas = up; upAt = Time.time; }
            bool serving = flight && up > 25 && Time.time - upAt > .3f && Served();
            for (int i = 0; i < plan.Tubes; i++)
            {
                if (Hatch)
                {
                    bool want = open || serving || firing[i] || flight && up > 25 && Held(i) == null; float to = want ? 110 : 0; if (lid[i] == to) continue;
                    lid[i] = Mathf.MoveTowards(lid[i], to, 55 * Time.deltaTime); caps[i].localRotation = Quaternion.Euler(-lid[i], 0, 0); capWall[i].enabled = lid[i] == 0;
                }
                else { bool on = !flight || !serving && !ready[i] && Held(i) != null; if (caps[i].gameObject.activeSelf != on) caps[i].gameObject.SetActive(on); }      // a new missile comes with a new cap
            }
        }

        float turned;
        public void FixedUpdate()
        {
            if (!started || !HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed || erector == null) return;
            if (erector.Angle != turned) { turned = erector.Angle; Rams(); Balance(turned); if (part.rb != null) part.rb.centerOfMass = part.CoMOffset; }
            Firm(); bool want = (erector.raised || erector.Angle > 0 || mount.turretEnabled) && vessel.srfSpeed < 1f; float s = Mathf.MoveTowards(stand, want ? 1 : 0, Time.fixedDeltaTime / 1.5f); if (s != stand) Stand(s);
        }
        /// <summary>Puts the jacks down to the ground, whatever its slope, before the tubes go up.</summary>
        void Stand(float s)
        {
            stand = s; float drop = .33f; if (s > 0) { drop = 0; foreach (var a in legAt) { var from = bed.TransformPoint(a + new Vector3(0, -.6f, 0)); drop = Mathf.Max(drop, Physics.Raycast(from, -bed.up, out var h, 1.4f, 1 << 15, QueryTriggerInteraction.Ignore) ? h.distance - .17f : .33f); } }
            // the legs are one piece: they go down until the first foot rests
            if (s > 0) { float least = 9; foreach (var a in legAt) if (Physics.Raycast(bed.TransformPoint(a + new Vector3(0, -.6f, 0)), -bed.up, out var h, 1.4f, 1 << 15, QueryTriggerInteraction.Ignore)) least = Mathf.Min(least, h.distance - .17f); drop = least > 2 ? .33f : Mathf.Clamp(least, 0, .7f); }
            legs.localPosition = new Vector3(0, -drop * s, 0); foreach (var f in feet) f.enabled = s == 1;
        }

        float upWas, upAt, servedAt; bool served;
        /// <summary>True while a loader works on this truck.</summary>
        bool Served()
        {
            if (Time.time - servedAt < .5f) return served; servedAt = Time.time; served = false;
            foreach (var v in FlightGlobals.VesselsLoaded) if (v != vessel) foreach (var l in v.FindPartModulesImplementing<ModuleELELoader>()) if (l.Busy && l.target == vessel) return served = true;
            return false;
        }
        readonly PartJoint[] firm = new PartJoint[2];
        /// <summary>The tube holds its missile without play, however heavy it is.</summary>
        void Firm()
        {
            for (int i = 0; i < 2; i++)
            {
                var j = Held(i)?.attachJoint; if (j == null || j == firm[i]) continue; firm[i] = j; j.SetBreakingForces(1e5f, 1e5f);      // or a hard landing shakes a heavy missile loose
                foreach (var c in j.joints) if (c != null) { c.xMotion = c.yMotion = c.zMotion = c.angularXMotion = c.angularYMotion = c.angularZMotion = ConfigurableJointMotion.Locked; }
            }
        }
        /// <summary>True when the tube is open and the missile may go. Otherwise it opens the tube and fires when that is done.</summary>
        public bool Release(MissileLauncher ml, Vessel target, MissileFire.TargetData data)
        {
            int i = ml == null || ml.part == null ? -1 : TubeOf(ml.part); if (i < 0 || ready[i]) return true;
            if (!firing[i]) { firing[i] = true; StartCoroutine(Launch(i, ml, target, data)); } return false;
        }
        IEnumerator Launch(int i, MissileLauncher ml, Vessel target, MissileFire.TargetData data)
        {
            Look(); var fixedStep = new WaitForFixedUpdate(); if (Hatch) while (lid[i] < 105) yield return fixedStep;
            if (ml != null && ml.part != null && ml.vessel == vessel && !ml.HasFired)
            {
                var m = ml.part; if (!Hatch) { ready[i] = true; CarrierBlast.Off(part, caps[i], plan); caps[i].gameObject.SetActive(false); for (int k = 0; k < 6; k++) yield return fixedStep; }
                yield return null; if (ml == null || ml.part == null || ml.vessel != vessel) { ready[i] = firing[i] = false; yield break; }      // the old joint only goes at the end of the frame: no physics step may come between, or it throws truck and missile apart
                ready[i] = true; ml.decoupleForward = true; float pull = ml.thrust / Mathf.Max(.01f, m.mass * 9.81f); ml.decoupleSpeed = Mathf.Max(ml.decoupleSpeed, pull < 2f ? eject * 2.5f : eject);      // a weak engine needs height before it can carry the missile
                var turn = Quaternion.Inverse(pitchT.rotation) * ml.MissileReferenceTransform.rotation; if (m.rb != null) m.rb.detectCollisions = false;      // from before it is let go, or a touching wall throws both of them
                mount.FireMissile(ml, target, data); if (ml != null && !ml.HasFired && m != null && m.rb != null) m.rb.detectCollisions = true;
                if (ml != null && ml.HasFired) { CarrierBlast.Breath(pitchT.TransformPoint(new Vector3(plan.X[i], plan.Rise, plan.Base - plan.Pivot + plan.L)), pitchT.forward, plan.D); yield return Guide(ml, turn); }
            }
            ready[i] = false; yield return new WaitForSeconds(2.5f); firing[i] = false; Look();
        }
        /// <summary>The tube wall holds the missile straight until its tail is out.</summary>
        IEnumerator Guide(MissileLauncher ml, Quaternion turn)
        {
            var step = new WaitForFixedUpdate(); yield return step; if (ml == null || ml.part == null || ml.part.rb == null) yield break; var p = ml.part;
            var from = pitchT.InverseTransformPoint(ml.part.transform.position); float t0 = Time.time, long_ = plan.L; var fix = Quaternion.Inverse(ml.MissileReferenceTransform.rotation) * ml.part.transform.rotation;
            while (ml != null && ml.part != null && ml.part.rb != null && Time.time - t0 < 6 && !vessel.packed)
            {
                ml.part.rb.detectCollisions = false;
                float out_ = pitchT.InverseTransformPoint(ml.part.transform.position).z - from.z; if (out_ > long_ + .2f) break; var rb = ml.part.rb; var axis = pitchT.forward; var truck = part.rb.GetPointVelocity(rb.position);
                float go = Vector3.Dot(rb.velocity - truck, axis); if (go < 0 && out_ < .05f) go = 0; rb.velocity = truck + axis * go; rb.angularVelocity = part.rb.angularVelocity; ml.part.transform.rotation = pitchT.rotation * turn * fix; yield return step;
            }
            if (p != null && p.rb != null) p.rb.detectCollisions = true;
        }
    }

    [HarmonyPatch(typeof(MissileTurret), nameof(MissileTurret.FireMissile), typeof(MissileLauncher), typeof(Vessel), typeof(MissileFire.TargetData))]
    static class Patch_MissileTurret_Carrier
    {
        [HarmonyPriority(Priority.Low)]      // after ModuleELEErector has the tubes up
        static bool Prefix(MissileTurret __instance, MissileLauncher ml, Vessel targetVessel, MissileFire.TargetData targetData, bool __runOriginal)
        {
            if (!__runOriginal) return false; var c = __instance.part.FindModuleImplementing<ModuleELECarrier>(); return c == null || c.Release(ml, targetVessel, targetData);
        }
    }

    /// <summary>The cap flying off in four pieces, and the puff at the mouth.</summary>
    static class CarrierBlast
    {
        static Material dust; static Mesh[] quarter = new Mesh[4]; static float made;
        static ParticleSystem Puffs(Vector3 at, Vector3 dir, float wide, int count, float speed, float life, Color tint)
        {
            if (dust == null)
            {
                var t = new Texture2D(64, 64, TextureFormat.ARGB32, false); for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float r = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f; t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - r), 1.6f))); } t.Apply();
                dust = new Material(Shader.Find("KSP/Particles/Alpha Blended")) { mainTexture = t };
            }
            var g = new GameObject("carrier puff"); g.transform.position = at; g.transform.rotation = Quaternion.LookRotation(dir); var ps = g.AddComponent<ParticleSystem>(); ps.Stop(); var m = ps.main; m.loop = false; m.duration = .3f; m.startLifetime = new ParticleSystem.MinMaxCurve(life * .6f, life); m.startSpeed = new ParticleSystem.MinMaxCurve(speed * .3f, speed); m.startSize = new ParticleSystem.MinMaxCurve(wide * .5f, wide * 1.1f); m.startColor = tint; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = count;
            var e = ps.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) }); var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 38; s.radius = wide * .45f; var c = ps.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(.55f, 0), new GradientAlphaKey(0, 1) }); c.color = gr;
            var z = ps.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .6f, 1, 1.8f)); var l = ps.limitVelocityOverLifetime; l.enabled = true; l.dampen = .12f; l.limit = speed * .2f; g.GetComponent<ParticleSystemRenderer>().sharedMaterial = dust; ps.Play(); Object.Destroy(g, life + 1); return ps;
        }
        public static void Breath(Vector3 at, Vector3 dir, float wide) => Puffs(at, dir, wide * .8f, 26, 14, 1.6f, new Color(.88f, .87f, .84f, .6f));
        public static void Off(Part p, Transform cap, CarrierPlan plan)
        {
            var whole = cap.GetComponent<MeshFilter>().sharedMesh; var skin = cap.GetComponent<MeshRenderer>().sharedMaterial; var dir = cap.forward; var vel = p.rb.velocity;
            if (made != plan.D || quarter[0] == null)
            {
                foreach (var q in quarter) if (q != null) Object.Destroy(q); made = plan.D; int nv = whole.vertexCount / 4, nt = whole.triangles.Length / 4; var v = whole.vertices; var n = whole.normals; var t = whole.tangents; var u = whole.uv; var tr = whole.triangles;
                for (int k = 0; k < 4; k++) quarter[k] = new Mesh { name = "cap quarter", vertices = v.Skip(k * nv).Take(nv).ToArray(), normals = n.Skip(k * nv).Take(nv).ToArray(), tangents = t.Skip(k * nv).Take(nv).ToArray(), uv = u.Skip(k * nv).Take(nv).ToArray(), triangles = tr.Skip(k * nt).Take(nt).Select(i => i - k * nv).ToArray() };
            }
            for (int k = 0; k < 4; k++)
            {
                var g = new GameObject("carrier cap piece"); g.transform.SetPositionAndRotation(cap.position, cap.rotation); g.AddComponent<MeshFilter>().sharedMesh = quarter[k]; g.AddComponent<MeshRenderer>().sharedMaterial = skin; var c = quarter[k].bounds.center; var away = cap.TransformDirection(new Vector3(c.x, c.y, 0).normalized);
                var rb = g.AddComponent<Rigidbody>(); rb.mass = .02f; rb.centerOfMass = c; rb.velocity = vel + away * Random.Range(9f, 13f) + dir * Random.Range(7f, 11f); rb.angularVelocity = Random.onUnitSphere * 5 + Vector3.Cross(dir, away) * 6; physicalObject.ConvertToPhysicalObject(p, g).rb = rb; g.AddComponent<CarrierDebris>(); Object.Destroy(g, 14);
            }
            Puffs(cap.position, dir, plan.D * .6f, 24, 18, .9f, new Color(1f, .93f, .8f, .8f)); var clip = GameDatabase.Instance.GetAudioClip("Squad/Sounds/sound_decoupler_fire") ?? GameDatabase.Instance.GetAudioClip("BDArmory/Sounds/launch");
            if (clip != null) { var a = new GameObject("carrier bang").AddComponent<AudioSource>(); a.transform.position = cap.position; a.spatialBlend = 1; a.minDistance = 15; a.maxDistance = 1500; a.volume = GameSettings.SHIP_VOLUME; a.PlayOneShot(clip); Object.Destroy(a.gameObject, 4); }
        }
    }
    /// <summary>Gets its wall a moment after the blast, clear of the tube and the missile.</summary>
    class CarrierDebris : MonoBehaviour { IEnumerator Start() { yield return new WaitForSeconds(1.2f); var b = GetComponent<MeshFilter>().sharedMesh.bounds; var c = gameObject.AddComponent<BoxCollider>(); c.center = b.center; c.size = b.size * .8f; } }
}
