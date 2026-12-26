using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

using BDArmory.Damage;
using BDArmory.Extensions;
using BDArmory.FX;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Dynamic damage: hits leave a mark on the craft.
    ///   Dents:   shell hits and blasts push the part's mesh in around the impact. Blast dents grow with the cube root of
    ///            the warhead, shrink with distance and armour, and stay in proportion to the part.
    ///   Holes:   a big warhead against thin plating tears it open: jagged edge, burnt pocket behind it.
    ///   Torn ends: where a neighbouring section is blown off, the end that is left is ragged, bent and burnt.
    ///   No flat burn or bullet-hole pictures: they float in the air once the metal under them has moved.
    ///   Bending: parts that drop below 50% / 25% HP bend a few degrees (the part's model and everything on it: a bent
    ///            barrel shoots off, a bent rotor shakes), and their joint gets weaker.
    /// Budgets: a few dents per frame from a queue, vertex cap per mesh, nothing for vessels far away.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class DynamicDamage : MonoBehaviour
    {
        public static DynamicDamage Instance;
        const float MaxRange = 3000f;

        internal enum Kind { Blast, Shell, Tear, Wreck }
        /// <summary>One hit, in the part's own space (the part moves on before a free core gets to it).</summary>
        internal struct Hit { public Part part; public Kind kind; public Vector3 from, point, into; public float power, plate, calibre, gain; }
        readonly Queue<Hit> queue = new();
        void Awake() { Instance = this; GameEvents.onPartWillDie.Add(PartGone); GameEvents.onPartJointBreak.Add(JointGone); }
        void OnDestroy() { GameEvents.onPartWillDie.Remove(PartGone); GameEvents.onPartJointBreak.Remove(JointGone); if (Instance == this) Instance = null; }

        void PartGone(Part p)
        {
            if (!On || p == null || p.vessel == null || p.vessel.packed || !Near(p) || p.FindModuleImplementing<MissileBase>() != null) return;
            TearEnd(p.parent, p); foreach (var c in p.children) TearEnd(c, p);
        }
        void JointGone(PartJoint j, float force)
        {
            if (!On || force <= 0 || j == null || j.Child == null || j.Parent == null || !Near(j.Child)) return;      // no force: KSP rebuilding a joint, or staging
            if (j.Child.FindModuleImplementing<MissileBase>() != null || j.Parent.FindModuleImplementing<MissileBase>() != null) return;
            StartCoroutine(IfApart(j.Child, j.Parent, Ends(j.Child, j.Parent), Ends(j.Parent, j.Child)));
        }
        static AttachNode Ends(Part a, Part b) => a.FindAttachNodeByPart(b);
        System.Collections.IEnumerator IfApart(Part a, Part b, AttachNode na, AttachNode nb)
        {
            for (int i = 0; i < 5; i++) yield return new WaitForFixedUpdate();
            if (a == null || b == null || a.vessel != b.vessel) { TearEnd(a, na); TearEnd(b, nb); }
        }
        /// <summary>Two parts about to be torn from each other.</summary>
        public static void Part2(Part a, Part b) { if (On && Near(a)) { Instance.TearEnd(a, b); Instance.TearEnd(b, a); } }
        /// <summary>A part that was shot out: caved in and torn open where it was hit last.</summary>
        public static void Wreck(Part p)
        {
            if (!On || !Near(p)) return; var s = p.GetComponent<PartDamageState>() ?? p.gameObject.AddComponent<PartDamageState>();
            if (s.lastInto == Vector3.zero) { s.lastInto = Random.onUnitSphere; s.lastPoint = p.CoMOffset; }
            Instance.Enqueue(new Hit { part = p, kind = Kind.Wreck, point = s.lastPoint, into = s.lastInto, gain = AvionicsSettings.DamageIntensity });
        }

        /// <summary>Queues the ragged end on 'left', where 'gone' was stacked onto it.</summary>
        void TearEnd(Part left, Part gone) { if (left != null) TearEnd(left, left.FindAttachNodeByPart(gone)); }
        void TearEnd(Part left, AttachNode n)
        {
            if (left == null || left.State == PartStates.DEAD || left.FindModuleImplementing<ModuleELETracks>() != null) return;
            if (n == null || n.nodeType != AttachNode.NodeType.Stack) return;
            var s = left.GetComponent<PartDamageState>() ?? left.gameObject.AddComponent<PartDamageState>(); if (!s.torn.Add(n.id)) return;
            Vector3 o = n.orientation.normalized; if (Vector3.Dot(o, n.position) < 0) o = -o;
            Enqueue(new Hit { part = left, kind = Kind.Tear, point = n.position, into = o, gain = AvionicsSettings.DamageIntensity });
        }

        public static bool On => AvionicsSettings.DynamicDamage && Instance != null;

        /// <summary>Plate thickness in metres: the part's armour, or its thin skin.</summary>
        static float Plate(Part p)
        {
            // BDArmory writes "10 mm" on every part with armour type None. That is no plate: an aircraft has about 2 mm of aluminium, which bends like 1.1 mm of steel.
            var hp = p.FindModuleImplementing<HitpointTracker>();
            if (hp != null && hp.ArmorTypeNum <= 1 && p.FindModuleImplementing<ModuleELEShipHull>() == null && p.FindModuleImplementing<ModuleELETank>() == null && p.FindModuleImplementing<ModuleELETracks>() == null) return Skin;
            return Steel(p);
        }
        const float Skin = .0011f;
        static float Steel(Part p) { float mm = PartExtensions.GetArmorThickness(p); return Mathf.Clamp(float.IsNaN(mm) ? 0 : mm, 4f, 1500f) / 1000f; }
        static void Add(Part p, Kind kind, Vector3 from, Vector3 point, Vector3 into, float power, float calibre)
        {
            var t = p.transform; if (kind == Kind.Blast) { var s = p.GetComponent<PartDamageState>() ?? p.gameObject.AddComponent<PartDamageState>(); s.lastPoint = t.InverseTransformPoint(point); s.lastInto = t.InverseTransformDirection(into); }
            Instance.Enqueue(new Hit { part = p, kind = kind, from = t.InverseTransformPoint(from), point = t.InverseTransformPoint(point), into = t.InverseTransformDirection(into), power = power, calibre = calibre, plate = Plate(p), gain = AvionicsSettings.DamageIntensity });
        }

        /// <summary>Shell hit: caliber in mm, impact speed in m/s, mass in kg.</summary>
        public static void Bullet(Part p, Vector3 point, Vector3 dir, float caliber, float speed, float mass, bool explosive)
        {
            if (!On || p == null || !Near(p)) return;
            Add(p, Kind.Shell, point, point, dir, 0.5f * Mathf.Max(0.01f, mass) * speed * speed, caliber / 1000f);
        }

        /// <summary>Warhead fragments and rods that reached a part: a few real holes, not one for each of hundreds.</summary>
        public static void Fragment(Part p, Vector3 point, Vector3 into, float tnt)
        {
            if (!On || p == null || !Near(p)) return;
            Add(p, Kind.Shell, point, point, into, 2e6f, Mathf.Clamp(.04f * Mathf.Pow(tnt, 1f / 3f), .03f, .2f) * Random.Range(.6f, 1.2f));
        }

        /// <summary>Blast on a part: power in kg TNT, normal of the surface it struck (zero if unknown), parts in between.</summary>
        public static void Blast(Part p, Vector3 center, Vector3 hitPoint, Vector3 normal, float power, float distance, int shielded)
        {
            if (!On || p == null || !Near(p)) return;
            power /= 1f + 3f * shielded; if (distance > 12f * Mathf.Pow(Mathf.Max(power, 0.01f), 1f / 3f)) return;       // too weak to bend anything
            var dir = (hitPoint - center).sqrMagnitude > 0.0025f ? (hitPoint - center).normalized : (p.transform.position - center).normalized;
            if (normal.sqrMagnitude > 0.5f) dir = -normal;
            Add(p, Kind.Blast, center, hitPoint, dir, power, 0);
        }

        static bool Near(Part p) => FlightGlobals.ActiveVessel != null && (p.transform.position - FlightGlobals.ActiveVessel.CoM).sqrMagnitude < MaxRange * MaxRange
            || FlightCamera.fetch != null && (p.transform.position - FlightCamera.fetch.transform.position).sqrMagnitude < MaxRange * MaxRange;

        void Enqueue(Hit h) { if (queue.Count < 300) queue.Enqueue(h); }

        void Update()
        {
            while (queue.Count > 0)
            {
                var h = queue.Dequeue(); if (h.part == null || h.part.transform == null) continue; SolidLook.Hurt(h.part.vessel);
                (h.part.GetComponent<PartDamageState>() ?? h.part.gameObject.AddComponent<PartDamageState>()).Take(h);
            }
        }

        /// <summary>How bent a part is, 0..1 (used for rotor vibration).</summary>
        public static float Bend(Part p) => p != null && p.GetComponent<PartDamageState>() is PartDamageState s ? s.bend : 0;
    }

    /// <summary>Per-part damage state: deformed mesh copies, and the bend applied at HP thresholds.</summary>
    public class PartDamageState : MonoBehaviour
    {
        class MeshDent { public MeshFilter mf; public MeshRenderer mr; public Mesh mesh; public Vector3[] verts; public bool plain; public int subs, burnt = -1; }
        readonly List<MeshDent> meshes = new(); readonly List<DynamicDamage.Hit> waiting = new(); bool working;
        static int jobs; const int MaxJobs = 2, MaxHits = 60;
        public readonly HashSet<string> torn = new(); internal Vector3 lastPoint, lastInto;
        float middle = 1f, longest = 1f;      // the part's size, for keeping damage in proportion
        public float bend;
        Part part; HitpointTracker hp; bool scanned; int stage; float nextCheck;

        void Awake() { part = GetComponent<Part>(); }

        void Scan()
        {
            if (part == null) part = GetComponent<Part>();
            if (part == null || part.partTransform == null || part.transform.Find("model") == null) return;       // already destroyed, or not a normal part
            scanned = true;
            foreach (var mf in part.FindModelComponents<MeshFilter>())
            {
                if (mf == null) continue;
                var shared = mf.sharedMesh;
                if (shared == null || !shared.isReadable || shared.vertexCount > 40000 || mf.name.StartsWith("ELE_Belt") || mf.GetComponent<MeshRenderer>() == null || !mf.GetComponent<MeshRenderer>().enabled) continue;
                var m = mf.mesh; // per-part copy
                var mr = mf.GetComponent<MeshRenderer>();
                meshes.Add(new MeshDent { mf = mf, mr = mr, mesh = m, verts = m.vertices, subs = m.subMeshCount, plain = m.colors32.Length == 0 && mr.sharedMaterials.Length == m.subMeshCount && !Clear(mr) });
                var z = Vector3.Scale(m.bounds.size, mf.transform.lossyScale); float x = Mathf.Abs(z.x), y = Mathf.Abs(z.y), w = Mathf.Abs(z.z), hi = Mathf.Max(x, y, w);
                if (hi > longest || meshes.Count == 1) { longest = hi; middle = x + y + w - hi - Mathf.Min(x, y, w); }
            }
        }

        static bool Clear(Renderer r) { foreach (var m in r.sharedMaterials) if (m == null || m.renderQueue > 2500) return true; return false; }

        internal void Take(DynamicDamage.Hit h) { if (waiting.Count < MaxHits) waiting.Add(h); if (!working) StartCoroutine(Work()); }

        static Material burntMat;
        /// <summary>One extra material on the mesh itself for torn metal.</summary>
        static bool Skins(MeshDent d)
        {
            if (d.burnt >= 0) return true;
            if (burntMat == null)
            {
                var sh = Shader.Find("KSP/Diffuse"); if (sh == null) return false;
                var tx = new Texture2D(64, 64, TextureFormat.RGB24, true); var px = new Color[64 * 64];
                for (int i = 0; i < px.Length; i++) { float n = Mathf.PerlinNoise(i % 64 * .19f, i / 64 * .19f), q = Mathf.PerlinNoise(i % 64 * .47f + 9, i / 64 * .47f), rust = Mathf.Clamp01(n * 2.4f - 1.3f), g = .045f + .06f * q; px[i] = new Color(g + rust * .13f, g + rust * .05f, g); }
                tx.SetPixels(px); tx.Apply(true); burntMat = new Material(sh) { mainTexture = tx, name = "ELE burnt metal" };
            }
            d.burnt = d.subs; d.mesh.subMeshCount = d.subs + 1;
            var ms = new List<Material>(d.mr.sharedMaterials) { burntMat }; d.mr.sharedMaterials = ms.ToArray(); return true;
        }

        /// <summary>
        /// Takes everything that hit the part since last time, lets a spare core work out the metal (PlateSim), then swaps the mesh in.
        /// The game only waits for the copy out and the copy back; one mesh a frame.
        /// </summary>
        System.Collections.IEnumerator Work()
        {
            working = true; yield return null;
            while (waiting.Count > 0)
            {
                if (!scanned) Scan(); if (!scanned) { waiting.Clear(); break; }
                while (jobs >= MaxJobs) yield return null;
                var hits = waiting.ToArray(); waiting.Clear();
                foreach (var d in meshes)
                {
                    if (d.mf == null || d.mf.transform == null) continue;
                    // into the mesh's own space, in metres
                    var tr = d.mf.transform; float scale = Mathf.Max(.001f, tr.lossyScale.magnitude / 1.732f); var mine = new List<DynamicDamage.Hit>(); var b = d.mesh.bounds;
                    foreach (var h0 in hits)
                    {
                        var h = h0; Vector3 lp = tr.InverseTransformPoint(part.transform.TransformPoint(h.point)); h.into = tr.InverseTransformDirection(part.transform.TransformDirection(h.into)).normalized;
                        float reach = (h.kind == DynamicDamage.Kind.Wreck ? middle * 1.2f : h.kind == DynamicDamage.Kind.Tear ? middle : h.kind == DynamicDamage.Kind.Shell ? .3f : Mathf.Min(middle, .8f * h.gain * Mathf.Pow(h.power, 1f / 3f))) / scale; if (b.SqrDistance(lp) > reach * reach) continue;
                        h.from = tr.InverseTransformPoint(part.transform.TransformPoint(h.from)) * scale; h.point = lp * scale; mine.Add(h);
                    }
                    if (mine.Count == 0) continue;
                    if (d.plain && d.burnt < 0 && !Skins(d)) d.plain = false;
                    var s = new PlateSim { cuts = d.plain }; var m = d.mesh; s.v.Capacity = d.verts.Length * 2;
                    m.GetNormals(s.n); m.GetTangents(s.t); m.GetUVs(0, s.u);
                    s.tris = new List<int>[d.subs]; for (int i = 0; i < d.subs; i++) { s.tris[i] = new List<int>(); m.GetTriangles(s.tris[i], i); } if (d.plain) m.GetTriangles(s.burnt, d.burnt);
                    float deep = middle * .15f, wide = middle; var src = d.verts; Vector3[] done = null; double ms = 0; System.Exception bad = null;
                    System.Threading.Interlocked.Increment(ref jobs);
                    var job = System.Threading.Tasks.Task.Run(() =>
                    {
                        try
                        {
                            var sw = System.Diagnostics.Stopwatch.StartNew(); foreach (var p in src) s.v.Add(p * scale);
                            foreach (var h in mine)
                                if (h.kind == DynamicDamage.Kind.Blast) s.Blast(h.from, h.point, h.into, h.power, h.plate, h.gain, wide);
                                else if (h.kind == DynamicDamage.Kind.Shell) s.Shell(h.point, h.into, h.calibre, h.power, h.plate, h.gain, deep);
                                else if (h.kind == DynamicDamage.Kind.Wreck) s.Wreck(h.point, h.into, wide, h.gain);
                                else s.Tear(h.point, h.into, wide, h.gain);
                            done = new Vector3[s.v.Count]; for (int i = 0; i < done.Length; i++) done[i] = s.v[i] / scale;
                            ms = sw.Elapsed.TotalMilliseconds;
                        }
                        catch (System.Exception e) { bad = e; }
                        finally { System.Threading.Interlocked.Decrement(ref jobs); }      // here, so the slot comes back even if the part is gone
                    });
                    while (!job.IsCompleted) yield return null;
                    if (bad != null) { Debug.LogWarning("[BDArmoryAvionics]: damage maths failed on " + part.name + ": " + bad); continue; }
                    if (d.mf == null || d.mesh == null) continue;
                    var up = System.Diagnostics.Stopwatch.StartNew();
                    if (done.Length > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    m.vertices = done; if (s.n.Count > 0) m.SetNormals(s.n); if (s.t.Count > 0) m.SetTangents(s.t); if (s.u.Count > 0) m.SetUVs(0, s.u);
                    for (int i = 0; i < d.subs; i++) m.SetTriangles(s.tris[i], i, false); if (s.cuts) m.SetTriangles(s.burnt, d.burnt, false);
                    m.RecalculateNormals(); if (s.n.Count == done.Length) { var fresh = m.normals; foreach (int i in s.loose) s.n[i] = fresh[i]; m.SetNormals(s.n); } m.RecalculateBounds(); d.verts = done;
                    if (ms > 20 || s.torn > 0) Debug.Log($"[BDArmoryAvionics]: metal {part.partInfo.name}/{d.mf.name}: {mine.Count} hits, {ms:F0} ms on a spare core, {up.Elapsed.TotalMilliseconds:F1} ms in the game, {src.Length}->{done.Length} points, {s.torn} pieces torn");
                    yield return null;
                }
            }
            working = false;
        }

        void FixedUpdate()
        {
            if (Time.time < nextCheck || part == null) return;
            nextCheck = Time.time + 0.5f;
            if (hp == null) hp = part.FindModuleImplementing<HitpointTracker>();
            if (hp == null || hp.GetMaxHitpoints() <= 0) return;
            float f = hp.Hitpoints / hp.GetMaxHitpoints();
            int want = f < 0.25f ? 2 : f < 0.5f ? 1 : 0;
            if (want <= stage || !AvionicsSettings.DynamicDamage) return;
            stage = want;
            var model = part.transform.Find("model");
            if (model == null) return;
            // a tank stays square on its tracks; what bends is the gun barrel
            if (part.FindModuleImplementing<ModuleELETracks>() != null) return;
            if (part.FindModuleImplementing<ModuleELETank>() != null) { model = part.FindModelTransform("barrel"); if (model == null) return; }
            part.breakingForce *= 0.7f; part.breakingTorque *= 0.7f; if (part.attachJoint != null) part.attachJoint.SetBreakingForces(part.breakingForce, part.breakingTorque);
            // tilting a whole section opens gaps at its seams: only gun barrels and small end pieces bend
            if (part.FindModuleImplementing<ModuleELETank>() == null) { if (!scanned) Scan(); if (part.children.Count > 0 || longest > 3f) return; }
            float deg = Random.Range(2f, 5f) * AvionicsSettings.DamageIntensity;
            var axis = Vector3.Cross(Random.onUnitSphere, Vector3.up).normalized; if (axis.sqrMagnitude < 0.1f) axis = Vector3.right;
            model.localRotation = Quaternion.AngleAxis(deg, axis) * model.localRotation;
            bend += deg / 10f;
        }
    }

    // ---- hooks ----

    /// <summary>BDArmory's own bullet-hole picture, skipped while parts really dent (paintball keeps its splats).</summary>
    [HarmonyPatch(typeof(BulletHitFX), nameof(BulletHitFX.SpawnDecal))]
    static class Patch_NoBulletHolePicture
    {
        static bool Prefix() => !DynamicDamage.On || BDArmory.Settings.BDArmorySettings.PAINTBALL_MODE;
    }

    [HarmonyPatch]
    static class Patch_DamageBullet
    {
        static System.Reflection.MethodBase TargetMethod() => AccessTools.Method("BDArmory.Utils.ProjectileUtils:ApplyDamage");
        static void Postfix(Part hitPart, RaycastHit hit, float caliber, float projmass, float impactVelocity, bool explosive)
        {
            try { DynamicDamage.Bullet(hitPart, hit.point, hit.normal.sqrMagnitude > 0 ? -hit.normal : Vector3.forward, caliber, impactVelocity, projmass, explosive); } catch { }
        }
    }

    [HarmonyPatch]
    static class Patch_DamageBlast
    {
        static System.Reflection.MethodBase TargetMethod() => AccessTools.Method("BDArmory.FX.ExplosionFx:ExecutePartBlastEvent");
        static readonly Dictionary<string, System.Reflection.PropertyInfo> props = new();
        static object Get(object o, string n)
        {
            if (!props.TryGetValue(n, out var p)) props[n] = p = AccessTools.Property(o.GetType(), n);
            return p?.GetValue(o);
        }
        static void Prefix(ExplosionFx __instance, object __0)
        {
            try
            {
                ShipStrength.Part = null;
                if (__0 == null || Get(__0, "IsNegativePressure") is true) return;      // the suction after a blast has no place of impact
                var part = Get(__0, "Part") as Part;
                if (part == null) return;
                ShipStrength.Begin(part, __instance.Power); MissileStrength.Begin(part, __instance, __0, Get);
                if (!DynamicDamage.On) return;
                var hitPoint = Get(__0, "HitPoint") is Vector3 h ? h : part.transform.position;
                float dist = Get(__0, "Distance") is float d ? d : (hitPoint - __instance.Position).magnitude;
                var normal = Get(__0, "Hit") is RaycastHit rh ? rh.normal : Vector3.zero;
                DynamicDamage.Blast(part, __instance.Position, hitPoint, normal, __instance.Power, dist, (Get(__0, "IntermediateParts") as System.Collections.ICollection)?.Count ?? 0);
            }
            catch { }
        }
        static void Finalizer() { ShipStrength.Part = null; MissileStrength.End(); }
    }

    /// <summary>
    /// What a missile warhead does to a thin-skinned craft. BDArmory counts only the air pressure on the nearest point, which is little
    /// a few metres out, where proximity fuses go off. Real warheads kill with fragments and rods there. So a missile takes at least a
    /// share of a section's hitpoints: more for a bigger warhead, less for a bigger section, distance, parts in between and armour.
    /// A direct hit from 20 kg shoots out a fighter's section. BDArmory's own damage stands whenever it is higher.
    /// </summary>
    static class MissileStrength
    {
        static Part part; static HitpointTracker hp; static float before, least;
        public static float Share(float kg, float metres, float size, int between, float plate)
        {
            float c = Mathf.Pow(Mathf.Max(kg, .01f), 1f / 3f), far = metres / (2.2f * c);      // half strength at 6 m for an AMRAAM, whose fuze goes off within 11 m
            // a craft made of one part is not tougher for it: it counts as sections of 5 m. The limit comes last, so a big warhead still kills a few metres out
            return Mathf.Min(1.05f, Mathf.Min(4.5f, 1.35f * c * c / Mathf.Clamp(size, 1.5f, 5f)) / (1f + far * far) / (1f + 1.5f * between) / (1f + Mathf.Max(0, plate - .01f) / .02f));
        }
        /// <summary>A missile can be shot down by a burst beside it, but not by its sisters from the same ship, nor while it still hangs on its rail.</summary>
        static bool Own(MissileBase m, ExplosionFx fx) => m != null && (!m.HasFired || m.SourceVessel == null || m.SourceVessel.GetName() == fx.SourceVesselName);
        public static void Begin(Part p, ExplosionFx fx, object e, System.Func<object, string, object> get)
        {
            part = null; if (!AvionicsSettings.DynamicDamage || fx.ExplosionSource != BDArmory.Extensions.ExplosionSourceType.Missile || p.vessel == null || Own(p.FindModuleImplementing<MissileBase>(), fx) || p.FindModuleImplementing<KerbalEVA>() != null) return;
            if (ELEWreck.Heavy(p.vessel)) return;      // ships and tanks have their own rules
            var h = p.FindModuleImplementing<HitpointTracker>(); if (h == null || h.Hitpoints <= 0) return; float dist = get(e, "Distance") is float d ? d : 0;
            float share = Share(fx.Power, dist, p.GetAverageBoundSize(), (get(e, "IntermediateParts") as System.Collections.ICollection)?.Count ?? 0, h.ArmorTypeNum <= 1 ? 0 : PartExtensions.GetArmorThickness(p) / 1000f);
            if (share < .02f || BDArmory.Settings.BDArmorySettings.PAINTBALL_MODE) return; part = p; hp = h; before = h.Hitpoints; least = share * h.GetMaxHitpoints() * BDArmory.Settings.BDArmorySettings.DMG_MULTIPLIER / 100f;
        }
        public static void End()
        {
            var p = part; part = null; if (p == null || hp == null || p.State == PartStates.DEAD || p.GetComponent<ELEWreck>() is ELEWreck w && w.Fresh) return;
            float left = least - (before - hp.Hitpoints); if (left > 0) hp.AddDamage(left);
        }
    }

    /// <summary>
    /// A ship's hull section is many compartments, but BDArmory counts it as one box: a shaped charge's jet does its full
    /// damage to every part it passes. One blast can take at most a share of a section's hitpoints, growing with the warhead:
    /// 85 kg about a quarter, 260 kg about 60 %, half a tonne all of it.
    /// </summary>
    static class ShipStrength
    {
        public static Part Part; static float left;
        public static void Begin(Part p, float power)
        {
            if (p.FindModuleImplementing<ModuleELEShipHull>() == null) return;
            var hp = p.FindModuleImplementing<HitpointTracker>(); if (hp == null) return;
            Part = p; left = hp.GetMaxHitpoints() * 0.27f * Mathf.Pow(Mathf.Max(power, 0.01f) / 85f, 0.75f);
        }
        public static float Take(float damage) { damage = Mathf.Min(damage, left); left -= Mathf.Max(0, damage); return damage; }
    }

    [HarmonyPatch(typeof(HitpointTracker), nameof(HitpointTracker.AddDamage))]
    static class Patch_ShipStrength
    {
        static void Prefix(HitpointTracker __instance, ref float partdamage) { if (ShipStrength.Part != null && __instance.part == ShipStrength.Part) partdamage = ShipStrength.Take(partdamage); }
    }
}
