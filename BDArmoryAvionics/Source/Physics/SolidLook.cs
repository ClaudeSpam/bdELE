using System.Collections.Generic;
using System.Linq;
using BDArmory.WeaponMounts;
using BDArmory.Weapons;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>A merged craft seen from afar: the meshes of its fixed parts joined into one per material. Close up the real parts show.</summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class SolidLook : MonoBehaviour
    {
        const float Far = 250f, Near = 200f;
        class Look { public GameObject go; public readonly List<Renderer> hidden = new(); public readonly List<Mesh> meshes = new(); public int parts; }
        static readonly Dictionary<Vessel, Look> looks = new(); static readonly Dictionary<Vessel, float> hold = new(); float next;
        /// <summary>Distance override for tests: 0 = as normal.</summary>
        public static float Force;
        public static bool IsFar(Vessel v) => v is not null && looks.ContainsKey(v);
        public static int Drawn => looks.Values.Sum(l => l.meshes.Count); public static int Replaced => looks.Values.Sum(l => l.hidden.Count);

        void Awake() { looks.Clear(); hold.Clear(); GameEvents.onVesselWasModified.Add(OnDrop); GameEvents.onVesselDestroy.Add(Gone); GameEvents.onVesselGoOnRails.Add(OnDrop); }
        void OnDestroy() { GameEvents.onVesselWasModified.Remove(OnDrop); GameEvents.onVesselDestroy.Remove(Gone); GameEvents.onVesselGoOnRails.Remove(OnDrop); foreach (var v in looks.Keys.ToArray()) Undo(v); looks.Clear(); hold.Clear(); }
        // KSP's events refuse static handlers
        void OnDrop(Vessel v) => Drop(v);
        void Gone(Vessel v) { Undo(v); hold.Remove(v); }
        public static void Drop(Vessel v) { if (Undo(v)) hold[v] = Time.time + 3f; }
        /// <summary>A craft that is hit shows its real parts while the metal bends; the joined model is made again from the bent ones.</summary>
        public static void Hurt(Vessel v) { if (v == null) return; Undo(v); if (SolidCraft.IsSolid(v)) hold[v] = Time.time + 6f; }
        static bool Undo(Vessel v)
        {
            if (ReferenceEquals(v, null) || !looks.TryGetValue(v, out var l)) return false; looks.Remove(v);
            foreach (var r in l.hidden) if (r != null) r.enabled = true; if (l.go != null) Destroy(l.go); foreach (var m in l.meshes) if (m != null) Destroy(m); return true;
        }

        void Update()
        {
            if (Time.time < next || !FlightGlobals.ready || FlightCamera.fetch == null) return; next = Time.time + .2f;
            var eye = FlightCamera.fetch.transform.position; bool built = false;
            foreach (var v in looks.Keys.ToArray()) if (v == null || !v.loaded || !SolidCraft.IsSolid(v) || looks[v].go == null || looks[v].parts != v.parts.Count || Force <= 0 && Vector3.Distance(eye, v.transform.position) < Near) Undo(v);
            foreach (var v in FlightGlobals.VesselsLoaded)
            {
                if (built || v == null || v.packed || looks.ContainsKey(v) || !SolidCraft.IsSolid(v) || hold.TryGetValue(v, out float t) && Time.time < t) continue;
                if (Force > 0 || Vector3.Distance(eye, v.transform.position) > Far) { Build(v); built = true; }     // one craft at a time
            }
        }

        static bool Still(Part p) => p != null && p.State != PartStates.DEAD && !p.Modules.Cast<PartModule>().Any(m => m is ModuleControlSurface || m is Weapons.Missiles.MissileBase || m is ModuleTurret || m is ModuleWeapon || m is MissileTurret || m.moduleName.StartsWith("ModuleELE")) && p.GetComponentInChildren<Animation>(true) == null && p.GetComponentInChildren<Animator>(true) == null;

        static void Build(Vessel v)
        {
            var look = new Look { parts = v.parts.Count }; looks[v] = look; var sw = System.Diagnostics.Stopwatch.StartNew();
            var home = v.rootPart.transform; var groups = new Dictionary<string, (Material mat, bool shadows, List<CombineInstance> list, int verts)>(); var used = new List<Renderer>(); var flipped = new List<Mesh>();
            foreach (var p in v.parts)
            {
                if (p != v.rootPart && !SolidCraft.IsMerged(p) || SolidCraft.Carrier(p) != v.rootPart || !Still(p)) continue;
                foreach (var r in p.FindModelRenderersCached())
                {
                    if (!(r is MeshRenderer) || !r.enabled || !r.gameObject.activeInHierarchy) continue; var f = r.GetComponent<MeshFilter>(); var mesh = f != null ? f.sharedMesh : null;
                    var mats = r.sharedMaterials; if (mesh == null || !mesh.isReadable || mats.Length != mesh.subMeshCount || mats.Any(m => m == null || m.renderQueue > 2500) || r.GetComponentInParent<Part>() != p) continue;
                    var to = home.worldToLocalMatrix * r.transform.localToWorldMatrix; if (to.determinant < 0) { mesh = Turned(mesh); flipped.Add(mesh); }
                    for (int i = 0; i < mats.Length; i++)
                    {
                        var m = mats[i]; string key = m.shader.name + "|" + Tex(m, "_MainTex") + "|" + Tex(m, "_BumpMap") + "|" + Tex(m, "_Emissive") + "|" + (m.HasProperty("_Color") ? m.color.ToString() : "") + "|" + (r.shadowCastingMode != 0);
                        if (!groups.TryGetValue(key, out var g)) g = (m, r.shadowCastingMode != 0, new List<CombineInstance>(), 0); g.list.Add(new CombineInstance { mesh = mesh, subMeshIndex = i, transform = to }); g.verts += mesh.vertexCount; groups[key] = g;
                    }
                    used.Add(r);
                }
            }
            if (used.Count >= groups.Count + 4)
            {
                look.go = new GameObject("ELE_OneModel"); look.go.transform.SetParent(home, false);
                foreach (var g in groups.Values)
                {
                    var m = new Mesh { name = "ELE_OneModel", indexFormat = g.verts > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; m.CombineMeshes(g.list.ToArray(), true, true);
                    // where one mesh has colours and the next has none, joining fills in black, and the part shader multiplies by it
                    if (m.colors32.Length > 0) { var white = new Color32[m.vertexCount]; for (int i = 0; i < white.Length; i++) white[i] = new Color32(255, 255, 255, 255); m.colors32 = white; }
                    m.UploadMeshData(true); look.meshes.Add(m);
                    var o = new GameObject("ELE_OneModel"); o.transform.SetParent(look.go.transform, false); o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = g.mat; r.shadowCastingMode = g.shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                foreach (var r in used) { r.enabled = false; look.hidden.Add(r); }
                Debug.Log($"[BDArmoryAvionics]: {v.vesselName}: {used.Count} meshes drawn as {look.meshes.Count} ({sw.Elapsed.TotalMilliseconds:F0} ms)");
            }
            else { looks.Remove(v); hold[v] = Time.time + 60f; Debug.Log($"[BDArmoryAvionics]: {v.vesselName}: only {used.Count} meshes in {groups.Count} materials can join, left alone"); }
            foreach (var m in flipped) Destroy(m);
        }
        static string Tex(Material m, string n) { if (!m.HasProperty(n)) return "-"; var t = m.GetTexture(n); return (t != null ? t.GetInstanceID() : 0) + "" + m.GetTextureOffset(n) + m.GetTextureScale(n); }
        static Mesh Turned(Mesh a) { var m = Instantiate(a); for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); for (int i = 0; i + 2 < t.Length; i += 3) (t[i], t[i + 1]) = (t[i + 1], t[i]); m.SetTriangles(t, s); } return m; }
    }
}
