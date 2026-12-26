// Missile Foundry: the part. Builds the shape from the design text and fills in BDArmory's own missile and warhead settings. BDArmory then does all targeting, guidance and flying.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BDArmory.Modules;
using BDArmory.Weapons;
using BDArmory.Weapons.Missiles;
using UnityEngine;
#if KSP_RETOOLED
// KSP Retooled (1.13 and later) prefers this DLL over MissileFoundry.dll; older KSP skips it because of the KSP version.
[assembly: KSPAssemblyVariant("MissileFoundry", 1, 0)]
[assembly: KSPAssemblyDependency("KSP", 1, 13)]
#else
[assembly: KSPAssembly("MissileFoundry", 1, 0)]
#endif
[assembly: KSPAssemblyDependency("BDArmory", 1, 0)]
namespace MissileFoundry
{
    public class ModuleFoundryMissile : PartModule, IPartMassModifier, IPartCostModifier
    {
        [KSPField(isPersistant = true)] public string design = "";
        [KSPField(isPersistant = true)] public string tuned = "";   // which starting values BDArmory's saved sliders were last given; a player's own slider changes are kept until the design changes
        [KSPField] public bool locked;                               // a finished part: the shape is fixed
        public MissileDesign D; public MissileSpec Spec; string built; Mesh[] own; Mesh spin;

        static readonly Dictionary<string, Mesh[]> cache = new Dictionary<string, Mesh[]>();
        Transform Find(string n) { return part.FindModelTransform(n); }
        MissileLauncher Launcher { get { return part.FindModuleImplementing<MissileLauncher>(); } }
        public Transform Body { get { return Find("mfBody"); } }

        public override void OnLoad(ConfigNode node) { base.OnLoad(node); if (FirstPart.Carried != null) { design = FirstPart.Carried; tuned = ""; locked = true; } try { Setup(); } catch (Exception e) { Debug.LogError("[MissileFoundry] could not build " + part.name + ": " + e); } }
        public override void OnStart(StartState state)
        {
            base.OnStart(state); Events["Shape"].guiActiveEditor = !locked;
            try { Setup(); Configure(false); if (HighLogic.LoadedSceneIsFlight) Nuke(); } catch (Exception e) { Debug.LogError("[MissileFoundry] could not start " + part.name + ": " + e); }
            if (HighLogic.LoadedSceneIsEditor || HighLogic.LoadedSceneIsFlight) DragCube();
        }
        void OnDestroy() { if (spin) Destroy(spin); if (own != null) foreach (var q in own) if (q) Destroy(q); }

        [KSPEvent(guiActiveEditor = true, guiActive = false, guiName = "Shape this missile")] public void Shape() { FoundryWindow.Open(this); }

        void Setup()
        {
            var d = DesignText.Read(design); if (d == null) { if (!string.IsNullOrEmpty(design)) Debug.LogWarning("[MissileFoundry] unreadable design on " + part.name + ", using the Pike"); d = Presets.All()[1]; design = DesignText.Write(d); }
            if (part.attachRules != null) part.attachRules.allowStack = part.attachRules.allowSrfAttach = true; // may be the first part; also for parts saved by version 1.0
            Hang(); D = d; Spec = MissileSpec.Of(d); if (built != design || Body.GetComponent<MeshFilter>().sharedMesh == null) Build(false); Place(false);
        }
        /// <summary>Launchers and turrets that tilt a missile move its "missileTransform". Everything you can see or hit has to hang under it, or the missile stays behind until it is fired.</summary>
        void Hang() { var root = Find("missileTransform"); if (!root) return; var o = new List<Transform>(); foreach (var n in new[] { "mfBody", "mfCollider", "exhaustTransform", "boostTransform" }) foreach (var t in part.FindModelTransforms(n)) if (t != root && !t.IsChildOf(root)) o.Add(t); foreach (var t in o) t.SetParent(root, false); }
        /// <summary>The nuclear warhead is BDArmory's own module, added in flight with the yield from the design.</summary>
        void Nuke()
        {
            if (D.yield <= 0 || part.Modules.Contains("BDModuleNuke")) return; var n = part.AddModule("BDModuleNuke"); if (n == null) { Debug.LogError("[MissileFoundry] this BDArmory has no nuclear warhead"); return; }
            foreach (var q in new Dictionary<string, object> { { "yield", D.yield }, { "thermalRadius", MissileSpec.NukeReach(D.yield) }, { "fluence", 1f }, { "isEMP", D.emp }, { "reportingName", D.name + " " + MissileSpec.Size(D.yield) + " warhead" } }) { var f = n.GetType().GetField(q.Key); if (f != null) f.SetValue(n, q.Value); }
        }
        /// <summary>Called by the editor after every change. quick = still dragging.</summary>
        public void Apply(MissileDesign d, bool quick)
        {
            D = d; design = DesignText.Write(d); Spec = MissileSpec.Of(d); Build(quick); Place(true); if (!quick) { Configure(true); DragCube(); }
            foreach (var q in part.symmetryCounterparts) { var m = q.FindModuleImplementing<ModuleFoundryMissile>(); if (m == null || m == this) continue; m.D = DesignText.Copy(d); m.design = design; m.Spec = MissileSpec.Of(m.D); m.Build(quick); m.Place(true); if (!quick) { m.Configure(true); m.DragCube(); } }
        }

        // ---------------- shape
        static Mesh Convert(MeshMaker m, float half)
        {
            int n = m.v.Count; var v = new Vector3[n]; var N = new Vector3[n]; var uv = new Vector2[n]; for (int i = 0; i < n; i++) { var p = m.v[i]; v[i] = new Vector3(p.x, p.y, p.z - half); var q = m.n[i]; N[i] = new Vector3(q.x, q.y, q.z); uv[i] = new Vector2(m.uv[2 * i], m.uv[2 * i + 1]); }
            var o = new Mesh { name = "FoundryMissile" }; if (n > 65000) o.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; o.vertices = v; o.normals = N; o.uv = uv; o.subMeshCount = MeshMaker.Slots; for (int s = 0; s < MeshMaker.Slots; s++) o.SetTriangles(m.tri[s], s); o.RecalculateBounds(); o.RecalculateTangents(); return o;
        }
        /// <summary>Simple closed skin for collisions: few enough faces for KSP's convex colliders.</summary>
        static Mesh Hull(MissileDesign d)
        {
            const int S = 10; float L = d.Length, half = L / 2; float[] at = { 0, .3f, .6f, .8f, .93f, .995f }; var v = new List<Vector3>(); var t = new List<int>();
            foreach (float k in at) { var c = MeshMaker.At(d.points, k); for (int i = 0; i < S; i++) { float a = i * Mathf.PI * 2 / S; var p = MeshMaker.Skin(c, Mathf.Sin(a), Mathf.Cos(a), Mathf.Max(.012f, d.RadiusAt(k * L)), d.diameter / 2, k * L); v.Add(new Vector3(p.x, p.y, p.z - half)); } }
            for (int r = 0; r + 1 < at.Length; r++) for (int i = 0; i < S; i++) { int a = r * S + i, b = r * S + (i + 1) % S; t.AddRange(new[] { a, b, b + S, a, b + S, a + S }); }
            int e = (at.Length - 1) * S; for (int i = 1; i + 1 < S; i++) { t.AddRange(new[] { 0, i + 1, i }); t.AddRange(new[] { e, e + i, e + i + 1 }); }
            var o = new Mesh { name = "FoundryHull" }; o.SetVertices(v); o.SetTriangles(t, 0); o.RecalculateNormals(); o.RecalculateBounds(); return o;
        }
        static Mesh StageHull(MissileDesign d, int i)
        {
            const int S = 10; var g = d.stages[i]; float top = MeshMaker.StageTop(d, i), half = d.Length / 2; var c = MeshMaker.At(d.points, 0); var v = new List<Vector3>(); var t = new List<int>();
            foreach (float z in new[] { top - g.length, top - .01f }) for (int k = 0; k < S; k++) { float a = k * Mathf.PI * 2 / S; var p = MeshMaker.Skin(c, Mathf.Sin(a), Mathf.Cos(a), g.diameter / 2, d.diameter / 2, z); v.Add(new Vector3(p.x, p.y, p.z - half)); }
            for (int k = 0; k < S; k++) { int b = (k + 1) % S; t.AddRange(new[] { k, b, b + S, k, b + S, k + S }); } for (int k = 1; k + 1 < S; k++) t.AddRange(new[] { 0, k + 1, k, S, S + k, S + k + 1 });
            var o = new Mesh { name = "FoundryHull" }; o.SetVertices(v); o.SetTriangles(t, 0); o.RecalculateNormals(); o.RecalculateBounds(); return o;
        }
        /// <summary>Missile and its collision skin, then the same two for every rocket stage.</summary>
        Mesh[] Shapes(int fine) { var o = new List<Mesh> { Convert(MeshMaker.Build(D, fine), Spec.halfLength), Hull(D) }; for (int i = 0; i < D.stages.Count; i++) { o.Add(Convert(MeshMaker.Booster(D, i, fine), Spec.halfLength)); o.Add(StageHull(D, i)); } return o.ToArray(); }
        /// <summary>The objects BDArmory drops when the boost ends: one for each stage, 0 = right behind the missile.</summary>
        List<Transform> StageObjects()
        {
            var o = new List<Transform>(); foreach (var t in part.FindModelTransforms("boostTransform")) o.Add(t); if (o.Count == 0) return o; int want = Mathf.Max(1, D.stages.Count);
            while (o.Count > want) { var t = o[o.Count - 1]; o.RemoveAt(o.Count - 1); DestroyImmediate(t.gameObject); } while (o.Count < want) { var t = Instantiate(o[0].gameObject, o[0].parent, false); t.name = "boostTransform"; o.Add(t.transform); } return o;
        }
        static void Skin(GameObject g, Mesh hull) { var mc = g.GetComponent<MeshCollider>(); if (!mc) return; mc.sharedMesh = null; mc.convex = true; mc.sharedMesh = hull; }
        void Build(bool quick)
        {
            bool live = HighLogic.LoadedSceneIsEditor && FoundryWindow.Target != null || quick; // shapes still being edited are not worth keeping for reuse
            Mesh[] c, old = own; if (live) own = c = Shapes(quick ? 24 : 48);
            else { if (!cache.TryGetValue(design, out c) || Array.Exists(c, q => !q)) cache[design] = c = Shapes(48); own = null; }
            var b = Body; var paint = Paint.For(D.colours); b.GetComponent<MeshFilter>().sharedMesh = c[0]; b.GetComponent<MeshRenderer>().sharedMaterials = paint; var col = Find("mfCollider"); if (col) Skin(col.gameObject, c[1]);
            bool added = false; var st = StageObjects();
            for (int i = 0; i < st.Count; i++)
            {
                var t = st[i].Find("mfStage"); if (i >= D.stages.Count) { if (t) { DestroyImmediate(t.gameObject); added = true; } continue; }
                if (!t) { var g = new GameObject("mfStage", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider)); g.layer = b.gameObject.layer; t = g.transform; t.SetParent(st[i], false); added = true; }
                t.GetComponent<MeshFilter>().sharedMesh = c[2 + 2 * i]; t.GetComponent<MeshRenderer>().sharedMaterials = paint; Skin(t.gameObject, c[3 + 2 * i]);
            }
            var prop = Find("mfProp"); if (D.engine == EngineKind.Prop) { if (!prop) { prop = new GameObject("mfProp", typeof(MeshFilter), typeof(MeshRenderer)).transform; prop.gameObject.layer = b.gameObject.layer; prop.SetParent(b, false); added = true; } var pf = prop.GetComponent<MeshFilter>(); if (spin) Destroy(spin); pf.sharedMesh = spin = Convert(MeshMaker.Propeller(D), 0); prop.GetComponent<MeshRenderer>().sharedMaterials = paint; } else if (prop) { DestroyImmediate(prop.gameObject); added = true; }
            if (added && HighLogic.LoadedSceneIsEditor && part.partInfo != null && part.partInfo.partPrefab != part) part.RefreshHighlighter();
            if (old != null) foreach (var q in old) if (q) Destroy(q); built = design;
        }
        /// <summary>Moves the attachment points, exhaust and balance to fit the shape.</summary>
        void Place(bool moveInEditor)
        {
            var mid = MeshMaker.At(D.points, .5f); float R = D.diameter / 2, top = MissileSpec.MountTop(D); var at = new Vector3(mid.shift * R, top, D.MountZ - Spec.halfLength);
            var srf = part.srfAttachNode; Vector3 old = srf != null ? srf.position : at; if (srf != null) srf.position = srf.originalPosition = at; var e3 = MissileSpec.Tail(D); var end = new Vector3(e3.x, e3.y, e3.z); var low = part.attachNodes.Find(q => q.id == "bottom");
            if (low == null) { low = new AttachNode { id = "bottom", position = end, originalPosition = end, orientation = Vector3.back, originalOrientation = Vector3.back, nodeType = AttachNode.NodeType.Stack, attachMethod = AttachNodeMethod.FIXED_JOINT, radius = .4f, size = 0, owner = part }; part.attachNodes.Add(low); } // also for parts saved by version 1.1
            Vector3 oldEnd = low.position; low.position = low.originalPosition = end; low.size = MissileSpec.NodeSize(D); foreach (var n in part.attachNodes) if (n.id == "top") n.position = n.originalPosition = at;
            if (moveInEditor)
            {   // parts stay seated: the missile moves if it hangs on something, and what is on its nodes moves with the node
                bool byTail = part.parent != null && low.attachedPart == part.parent; Vector3 slip = part.parent == null ? Vector3.zero : byTail ? oldEnd - end : old - at; if (slip.sqrMagnitude > 1e-10f) { part.transform.position += part.transform.rotation * slip; part.attPos0 = part.transform.localPosition; }
                foreach (var n in part.attachNodes) { var c = n.attachedPart; if (c == null || c == part.parent || c.parent != part) continue; Vector3 go = n == low ? end - oldEnd : n.id == "top" ? at - old : Vector3.zero; if (go.sqrMagnitude < 1e-10f) continue; c.transform.position += part.transform.rotation * go; c.attPos0 = c.transform.localPosition; }
            }
            var tail = MeshMaker.At(D.points, 0); var back = new Vector3(tail.shift * R, tail.lift * R, -Spec.halfLength + (D.engine == EngineKind.Liquid ? -R * .8f : R * .25f)); var prop = Find("mfProp"); if (prop) prop.localPosition = new Vector3(back.x, back.y, -Spec.halfLength); var own1 = Find("exhaustTransform"); if (own1) own1.localPosition = back;
            var st = StageObjects(); for (int i = 0; i < st.Count; i++)
            {
                if (D.stages.Count == 0) { st[i].localPosition = back; continue; } var g = D.stages[i]; st[i].localPosition = new Vector3(back.x, back.y, MeshMaker.StageTop(D, i) - g.length - Spec.halfLength + g.diameter * (g.engine == EngineKind.Liquid ? -.4f : .125f));
                var skin = st[i].Find("mfStage"); if (skin) { skin.position = Body.position; skin.rotation = Body.rotation; }
            }
            part.CoMOffset = new Vector3(0, 0, Spec.phys.centreOfMass - Spec.halfLength); if (part.partInfo != null && part.partInfo.partPrefab != part) part.mass = Spec.mass;
        }
        void DragCube()
        {
            if (part.partInfo == null || part.partInfo.partPrefab == part || design == PrefabDesign) return;
            try { var c = DragCubeSystem.Instance.RenderProceduralDragCube(part); part.DragCubes.ClearCubes(); part.DragCubes.Cubes.Add(c); part.DragCubes.ResetCubeWeights(); part.DragCubes.ForceUpdate(true, true, false); } catch (Exception e) { Debug.LogWarning("[MissileFoundry] drag shape not updated: " + e.Message); }
        }
        string PrefabDesign { get { var m = part.partInfo.partPrefab.FindModuleImplementing<ModuleFoundryMissile>(); return m ? m.design : null; } }
        public float GetModuleMass(float defaultMass, ModifierStagingSituation sit) { return Spec == null ? 0 : Spec.mass - defaultMass - dropped; }
        public ModifierChangeWhen GetModuleMassChangeWhen() { return ModifierChangeWhen.CONSTANTLY; }
        public float GetModuleCost(float defaultCost, ModifierStagingSituation sit) { return Spec == null ? 0 : Spec.cost - defaultCost; }
        public ModifierChangeWhen GetModuleCostChangeWhen() { return ModifierChangeWhen.CONSTANTLY; }

        // ---------------- in flight. BDArmory drops the last stage by itself when its boost ends; a stage below that one is dropped here in the same way.
        static readonly FieldInfo Boosters = typeof(MissileLauncher).GetField("boosters", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        MissileLauncher flying; int aboard = -1; float dropped, burnt; Transform[] stack; Transform blades; bool away; float burst; public Flight Plan; public int StagesLeft { get { return aboard < 0 ? D.stages.Count : aboard; } }
        static void Flame(Transform stage, bool on) { foreach (Transform t in stage) if (t.name != "mfStage") t.gameObject.SetActive(on); }
        public override void OnStartFinished(StartState state)
        {
            base.OnStartFinished(state); if (!HighLogic.LoadedSceneIsFlight || D == null) return; flying = Launcher; blades = Find("mfProp"); if (flying == null) return;
            float fast; if (float.TryParse(Spec.launcher["CruiseSpeed"], NumberStyles.Float, CultureInfo.InvariantCulture, out fast)) { flying.maxCruiseSpeed = Mathf.Max(fast, 60); if (first) flying.CruiseSpeed = fast; } // BDArmory took this limit from the plain part
            if (D.yield > 0) flying.blastRadius = Mathf.Sqrt(D.yield) * 500; float high; if (D.tune.TryGetValue("burst", out high) && Spec.launcher["altitudeFuzeMode"] == "-1") { burst = high; flying.altitudeFuze = 0; } // the height fuse is armed once it has been above that height, or it would go off on the launcher
            var low = part.attachNodes.Find(q => q.id == "bottom"); if (part.parent != null && low != null && low.attachedPart == part.parent) { flying.decoupleForward = true; flying.dropTime = 0; } // standing on its tail: leave nose first
            if (D.stages.Count == 0) return; stack = StageObjects().ToArray(); for (int i = 0; i + 1 < stack.Length; i++) Flame(stack[i], false); // upper stages light later
        }
        void Balance(int k) { part.CoMOffset = new Vector3(0, 0, Spec.phys.com[k] - Spec.halfLength); if (part.rb != null) part.rb.centerOfMass = part.CoMOffset; }
        void Update() { if (blades && Plan != null && (Plan.Burning || !D.Managed)) blades.Rotate(0, 0, 1900 * Time.deltaTime, Space.Self); }
        void FixedUpdate()
        {
            if (flying == null || !flying.HasFired || flying.HasExploded) return;
            if (!away) { away = true; Balance(Mathf.Min(D.stages.Count, Spec.phys.com.Length - 1)); } // a turret holds all shapeable missiles at one balance point, because it goes by the part's name
            if (Plan == null) { if (flying.MissileState == MissileBase.MissileStates.Idle || vessel == null || vessel.parts.Count > 1) return; Plan = new Flight(this, flying); }
            if (burst > 0 && vessel.radarAltitude > burst + 60) { burst = 0; flying.altitudeFuze = (MissileLauncher.AltitudeFuzeMode)(-1); }
            Stack(); Plan.Step();
        }
        void Stack()
        {
            if (stack == null || stack.Length == 0 || aboard == 0) return; if (aboard < 0) aboard = stack.Length;
            var last = stack[0]; if (last == null || !last.IsChildOf(part.transform)) { aboard = 0; Balance(0); return; } if (aboard < 2) return;
            float need = 0; for (int i = aboard - 1; i < stack.Length; i++) need += Spec.phys.stageFuel[i] / 1000; burnt = -flying.GetModuleMass(0, ModifierStagingSituation.CURRENT); if (burnt < need - 1e-4f) return;
            var t = stack[--aboard]; dropped += Spec.phys.stageDry[aboard] / 1000; var list = Boosters == null ? null : Boosters.GetValue(flying) as List<GameObject>; if (list != null) list.Remove(t.gameObject);
            t.gameObject.AddComponent<BDArmory.Utils.DecoupledBooster>().DecoupleBooster(part.rb.velocity, flying.boosterDecoupleSpeed); Flame(stack[aboard - 1], true); Balance(aboard);
        }
        // ---------------- BDArmory settings
        static readonly FieldInfo StartTnt = typeof(BDExplosivePart).GetField("startuptntMass", BindingFlags.Instance | BindingFlags.NonPublic); // BDArmory puts the explosive weight back to this one, so it has to follow the design
        bool first; void Configure(bool refresh)
        {
            var ml = Launcher; var ex = part.FindModuleImplementing<BDExplosivePart>(); if (ml == null) { Debug.LogError("[MissileFoundry] no BDArmory missile module on " + part.name); return; }
            string key = Fingerprint(ml); first = tuned != key; if (first) tuned = key;
            Fill(ml, Spec.launcher, first); if (ex != null) { Fill(ex, Spec.blast, true); if (StartTnt != null) StartTnt.SetValue(ex, ex.tntMass); ex.ParseWarheadType(); ex.GetBlastRadius(); }
            if (!refresh) return; // BDArmory's own start-up reads the values next
            ml.ParseLiftDragSteerTorque(); var f = ml.Fields["terminalGuidanceShouldActivate"]; string label = f != null ? f.guiName : null; ml.SetFields(); if (f != null) f.guiName = label;
        }
        /// <summary>BDArmory settings that are saved with a craft are the player's to change, so they are only filled in when the design is new or has changed.</summary>
        string Fingerprint(PartModule ml) { uint h = 2166136261; foreach (var q in Spec.launcher) { var f = ml.Fields[q.Key]; if (f != null && f.isPersistant && !(D.seeker2 < 0 && q.Key == "terminalGuidanceShouldActivate")) foreach (char c in q.Key + "=" + q.Value + ";") h = (h ^ c) * 16777619; } return h.ToString("x8"); }
        void Fill(PartModule m, Dictionary<string, string> values, bool saved)
        {
            foreach (var q in values)
            {
                var kf = m.Fields[q.Key]; if (kf != null && kf.isPersistant && !saved) continue; var f = m.GetType().GetField(q.Key, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy); if (f == null) { Debug.LogWarning("[MissileFoundry] this BDArmory has no setting called " + q.Key); continue; }
                object v = q.Value; if (f.FieldType == typeof(float)) v = float.Parse(q.Value, CultureInfo.InvariantCulture); else if (f.FieldType == typeof(bool)) v = q.Value == "True"; else if (f.FieldType == typeof(int)) v = (int)float.Parse(q.Value, CultureInfo.InvariantCulture); else if (f.FieldType != typeof(string)) { Debug.LogWarning("[MissileFoundry] setting " + q.Key + " has an unexpected type " + f.FieldType); continue; }
                f.SetValue(m, v);
            }
        }
        public override string GetInfo() { return Spec == null ? "" : Spec.about + "\nLength " + D.Length.ToString("0.00") + " m, weight " + (Spec.mass * 1000).ToString("0") + " kg" + (D.yield > 0 ? "\nNuclear, " + MissileSpec.Size(D.yield) : D.Carries ? "\nCarries " + D.loadCount + " warheads" : "\nBlast, as TNT " + Spec.phys.tnt.ToString("0") + " kg") + (locked ? "" : "\n<color=#b9d532>Right-click it in the editor to shape it</color>"); }
        public override string GetModuleDisplayName() { return "Missile Foundry"; }
    }

    /// <summary>Materials: one shared texture, tinted per paint slot. Missiles with the same paint share their materials.</summary>
    static class Paint
    {
        static readonly Dictionary<string, Material[]> cache = new Dictionary<string, Material[]>();
        public static Material[] For(float[][] c)
        {
            string key = ""; foreach (var q in c) key += (int)(q[0] * 255) + "," + (int)(q[1] * 255) + "," + (int)(q[2] * 255) + ";"; Material[] o; if (cache.TryGetValue(key, out o) && o[0]) return o;
            if (cache.Count > 200) cache.Clear(); // parts keep the ones they use
            var tex = GameDatabase.Instance.GetTexture("MissileFoundry/Parts/Skin", false); var nrm = GameDatabase.Instance.GetTexture("MissileFoundry/Parts/Skin_NRM", true); var cut = GameDatabase.Instance.GetTexture("MissileFoundry/Parts/Skin_cut", false); o = new Material[MeshMaker.Slots];
            for (int i = 0; i < o.Length; i++)
            {
                bool ink = i == MeshMaker.Dark || i == MeshMaker.Accent; var sh = Shader.Find(ink ? "KSP/Alpha/Cutoff Bumped" : "KSP/Bumped Specular"); if (sh == null) { ink = false; sh = Shader.Find("KSP/Bumped Specular"); }
                var m = o[i] = new Material(sh) { name = "Foundry" + i, color = new Color(c[i][0], c[i][1], c[i][2], 1) }; m.SetTexture("_MainTex", ink ? cut : tex); m.SetTexture("_BumpMap", nrm);
                if (ink) m.SetFloat("_Cutoff", .5f); else { bool metal = i == MeshMaker.Metal, glass = i == MeshMaker.Glass; m.SetColor("_SpecColor", glass ? new Color(.9f, .95f, 1) : metal ? new Color(.65f, .65f, .68f) : new Color(.32f, .32f, .34f)); m.SetFloat("_Shininess", glass ? .75f : metal ? .35f : .2f); }
            }
            return cache[key] = o;
        }
    }
}
