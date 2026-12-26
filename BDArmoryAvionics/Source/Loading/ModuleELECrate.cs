using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    /// <summary>
    /// A weapon crate on a pallet. What is inside is only counted and drawn, so a full crate is still one part and no weapon manager
    /// can fire it. Loaders take munitions out one by one and "Refresh" fills it up again. Part x = right, y = forward, minus z = up.
    /// </summary>
    public partial class ModuleELECrate : PartModule, IPartMassModifier, IPartCostModifier
    {
        [KSPField] public Vector3 inner = new(1.3f, 4.3f, .9f);     // room inside: width, length, height
        [KSPField] public Vector3 outer = new(1.5f, 4.5f, 1.2f);    // the whole crate
        [KSPField] public float deck = .2f;                         // height of the floor boards above the underside
        [KSPField] public float under = -.6f;                       // height of the underside in part space
        [KSPField] public float maxLoad = 3.5f;                     // t
        [KSPField] public bool open;                                // a flat pallet: no walls, the load is strapped down
        [KSPField(isPersistant = true)] public string munition = "bahaAim120";
        [KSPField(isPersistant = true)] public int count = -1;       // -1: not opened yet, so full
        [KSPField(guiActive = true, guiActiveEditor = true, guiName = "Crate")] public string status = "";
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Refresh by itself"), UI_Toggle(disabledText = "Off", enabledText = "On")] public bool auto;

        readonly List<Pose> cells = new(); readonly List<GameObject> shown = new(); Transform box; float refillAt; static Material plank;
        public int Capacity => cells.Count;
        public Part Prefab => PartLoader.getPartInfoByName(munition)?.partPrefab;
        public static readonly List<ModuleELECrate> All = new();

        // ---------------- what can go in
        static List<AvailablePart> kinds;
        /// <summary>Every munition BDArmory and other mods have loaded that a crate could hold.</summary>
        public static Vector3 Room(Part m) => Lying(m).b.size;
        public static List<AvailablePart> Kinds => kinds ??= PartLoader.LoadedPartsList.Where(p => p.partPrefab != null && Hardpoints.Munition(p.partPrefab) != null).OrderBy(p => p.title).ToList();
        static readonly Dictionary<string, (Quaternion rot, Bounds b, float body)> sizes = new();
        /// <summary>How a munition lies in a crate, nose forward and the right way up, and the space it takes.</summary>
        static (Quaternion rot, Bounds b, float body) Lying(Part m)
        {
            if (sizes.TryGetValue(m.partInfo.name, out var got)) return got;
            var nose = Hardpoints.NoseOf(m); var top = m.attachNodes.FirstOrDefault(n => n.id == "top" && Mathf.Abs(Vector3.Dot(n.orientation.normalized, nose)) < .5f);
            var up = top != null ? top.orientation.normalized : Mathf.Abs(Vector3.Dot(nose, Vector3.up)) < .7f ? Vector3.up : Vector3.back;
            var rot = Quaternion.LookRotation(Vector3.up, Vector3.back) * Quaternion.Inverse(Quaternion.LookRotation(nose, up)); var s = Hardpoints.Size(m); var b = new Bounds(rot * s.center, Vector3.zero);
            for (int i = 0; i < 8; i++) b.Encapsulate(rot * (s.center + Vector3.Scale(s.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
// the real outline, as it stands and rolled an eighth of a turn, which packs crossed fins tighter
            var dots = new List<Vector3>(); foreach (var f in m.transform.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.isReadable) { var r = f.GetComponent<Renderer>(); if (r == null || !r.enabled) continue; foreach (var v in f.sharedMesh.vertices) dots.Add(m.transform.InverseTransformPoint(f.transform.TransformPoint(v))); }
            float body = Mathf.Min(b.size.x, b.size.z);
            if (dots.Count > 20)
            {
                Bounds Around(Quaternion q) { var o = new Bounds(q * dots[0], Vector3.zero); foreach (var d in dots) o.Encapsulate(q * d); return o; }
                var rolled = Quaternion.AngleAxis(45f, Vector3.up) * rot; Bounds a = Around(rot), c = Around(rolled); if (Mathf.Max(c.size.x, c.size.z) < Mathf.Max(a.size.x, a.size.z) * .92f) { rot = rolled; a = c; }
                b = a; var far = dots.Select(d => { var q = rot * d - b.center; return new Vector2(q.x, q.z).magnitude; }).OrderBy(d => d).ToList(); body = far[far.Count / 2] * 2.1f;      // body without fins: the middle one of all distances from the axis
            }
            return sizes[m.partInfo.name] = (rot, b, Mathf.Clamp(body, Mathf.Min(b.size.x, b.size.z) * .3f, Mathf.Min(b.size.x, b.size.z)));
        }
        const float Gap = .06f;
        /// <summary>Distance between neighbours: fins may pass each other, bodies may not touch.</summary>
        static float Pitch(float size, float body) => Mathf.Clamp(body + .08f, size * .5f, size + Gap);
        /// <summary>Places for this munition, bottom layer first. Empty when it does not fit.</summary>
        public List<Pose> Places(Part m)
        {
            var o = new List<Pose>(); if (m == null) return o; var (rot, b, body) = Lying(m); float w = b.size.x, l = b.size.y, h = b.size.z, px = Pitch(w, body), pz = Pitch(h, body), high = inner.z + .1f;
            if (w > inner.x || l > inner.y || h > high) return o; int most = Mathf.Min(12, Mathf.FloorToInt(maxLoad / Mathf.Max(.01f, m.mass)));
            int nx = Mathf.Min(4, 1 + Mathf.FloorToInt((inner.x - w) / px)), ny = 1 + Mathf.FloorToInt((inner.y - l) / (l + .1f)), nz = 1 + Mathf.FloorToInt((high - h) / pz); if (nx > 1) px = Mathf.Min((inner.x - w) / (nx - 1), w + .15f);
            for (int k = 0; k < nz; k++) for (int j = 0; j < ny; j++) for (int i = 0; i < nx && o.Count < most; i++)
                o.Add(new Pose(new Vector3((i - (nx - 1) / 2f) * px, (j - (ny - 1) / 2f) * (l + .1f), -(under + deck + Gap + h / 2f + k * pz)) - b.center, rot));
            return o;
        }

        // ---------------- life
        public override void OnStart(StartState state)
        {
            if (Prefab == null) munition = Kinds.FirstOrDefault(k => Places(k.partPrefab).Count > 0)?.name ?? munition;
            box = new GameObject("crateContents").transform; box.SetParent(part.transform, false);
            if (open) { Events[nameof(Refresh)].guiName = "Refresh pallet"; Fields[nameof(status)].guiName = "Pallet"; if (HighLogic.LoadedSceneIsFlight) { solid = new GameObject("palletLoad").AddComponent<BoxCollider>(); solid.transform.SetParent(part.transform, false); } }
            Fill(count);
            if (HighLogic.LoadedSceneIsFlight) All.Add(this);
        }
        public override void OnStartFinished(StartState state) { if (HighLogic.LoadedSceneIsFlight && vessel != null && vessel.rootPart == part && vessel.vesselType == VesselType.Debris) vessel.vesselType = VesselType.Base; if (HighLogic.LoadedSceneIsFlight && Uppers.Any()) Frame(true); }
        void OnDestroy() => All.Remove(this);

        /// <summary>Lays out this many, all of them for -1.</summary>
        void Fill(int n)
        {
            foreach (var g in shown) if (g != null) Destroy(g); shown.Clear(); cells.Clear(); var m = Prefab; cells.AddRange(Places(m)); count = n < 0 ? cells.Count : Mathf.Min(n, cells.Count);
            float last = float.NaN; var (_, bb, body) = m != null ? Lying(m) : default; float floor = under + deck;
            for (int i = 0; i < count; i++)
            {
                var g = Hardpoints.Looks(m); g.transform.SetParent(box, false); g.transform.localPosition = cells[i].position; g.transform.localRotation = cells[i].rotation; shown.Add(g);
                float mid = -(cells[i].position.z + bb.center.z), low = mid - body / 2f; if (Mathf.Abs(mid - last) < .01f && i > 0 && Mathf.Abs(cells[i].position.y - cells[i - 1].position.y) < .01f) continue;
                float thick = Mathf.Abs(mid - (floor + Gap + bb.size.z / 2f)) < .01f ? low - floor : Mathf.Max(.03f, Pitch(bb.size.z, body) - body); last = mid;      // timber under each layer
                foreach (var y in new[] { -.28f, .28f }) Board(g.transform, new Vector3(0, cells[i].position.y + bb.center.y + y * bb.size.y, -(low - thick / 2)), thick);
            }
            Tell(); Strap();
        }
        void Board(Transform with, Vector3 at, float thick)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); DestroyImmediate(g.GetComponent<Collider>()); plank ??= new Material(Shader.Find("KSP/Diffuse")) { color = new Color(.50f, .39f, .26f) };
            g.GetComponent<Renderer>().sharedMaterial = plank; g.transform.SetParent(box, false); g.transform.localPosition = at; g.transform.localScale = new Vector3(inner.x, .09f, thick); g.transform.SetParent(with, true);
        }
        // ---------------- a flat pallet's load
        BoxCollider solid; GameObject webbing; static Material web; float tall;
        /// <summary>Height of everything above the underside.</summary>
        public float Top => open ? Mathf.Max(outer.z, tall) : outer.z;
        /// <summary>Straps over what is left, and something solid where it lies.</summary>
        void Strap()
        {
            if (!open) return; tall = 0; if (webbing != null) { Destroy(webbing.GetComponent<MeshFilter>().sharedMesh); Destroy(webbing); }
            var m = Prefab; if (m == null || count < 1) { if (solid != null) { solid.center = new Vector3(0, 0, -under - .1f); solid.size = Vector3.one * .02f; } return; }
            var (_, b, body) = Lying(m); var mids = cells.Take(count).Select(c => c.position + b.center).ToList(); float High(Vector3 p) => -p.z - under; float deckAt = outer.z;
            tall = mids.Max(High) + b.size.z / 2f;
            if (solid != null) { float x0 = mids.Min(p => p.x) - body / 2f, x1 = mids.Max(p => p.x) + body / 2f, y0 = mids.Min(p => p.y) - b.size.y / 2f, y1 = mids.Max(p => p.y) + b.size.y / 2f, t = mids.Max(High) + body / 2f; solid.center = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, -(under + (deck + t) / 2f)); solid.size = new Vector3(x1 - x0, y1 - y0, t - deck); }
            var v = new List<Vector3>(); var tri = new List<int>();
            foreach (var row in mids.GroupBy(p => Mathf.Round(p.y * 20f)))
            {
                float l = row.Min(p => p.x), r = row.Max(p => p.x), top = row.Max(High) + body / 2f + .012f, mid = row.First().y, e = outer.x / 2f - .02f, bl = body + .024f;
                var line = new List<Vector2> { new(-e, deckAt) }; if (l - bl / 2f > -e) line.Add(new(l - bl / 2f, top - .293f * bl)); line.Add(new(l - .207f * bl, top)); line.Add(new(r + .207f * bl, top)); if (r + bl / 2f < e) line.Add(new(r + bl / 2f, top - .293f * bl)); line.Add(new(e, deckAt));
                foreach (float at in b.size.y > 5f ? new[] { -.33f, -.11f, .11f, .30f } : new[] { -.19f, .19f }) for (int i = 0; i + 1 < line.Count; i++)
                {
                    float y = mid + at * b.size.y; int k = v.Count; foreach (var q in new[] { line[i], line[i + 1] }) foreach (float w in new[] { -.03f, .03f }) for (int d = 0; d < 2; d++) v.Add(new Vector3(q.x, y + w, -(under + q.y)));
                    tri.AddRange(new[] { k, k + 4, k + 2, k + 2, k + 4, k + 6, k + 1, k + 3, k + 5, k + 3, k + 7, k + 5 });      // both faces, each with its own light
                }
            }
            webbing = new GameObject("palletStraps"); webbing.transform.SetParent(box, false); webbing.layer = part.gameObject.layer; var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            web ??= new Material(Shader.Find("KSP/Diffuse")) { color = new Color(.80f, .43f, .13f) }; webbing.AddComponent<MeshFilter>().sharedMesh = mesh; webbing.AddComponent<MeshRenderer>().sharedMaterial = web;
        }
        void Tell() => status = cells.Count == 0 ? "Empty" : $"{count} of {cells.Count} {Hardpoints.Title(munition)}";

        [KSPEvent(guiActive = true, guiActiveEditor = true, guiName = "Refresh crate", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 60f)]
        public void Refresh() { Fill(-1); Changed(); }
        [KSPEvent(guiActive = true, guiActiveEditor = true, guiName = "Choose weapon", guiActiveUnfocused = true, externalToEVAOnly = false, unfocusedRange = 60f)]
        public void Choose() => CratePanel.Open(this);
        [KSPAction("Refresh crate")] public void RefreshAction(KSPActionParam p) => Refresh();
        public void Load(string kind) { munition = kind; Fill(-1); Changed(); }
        void Changed() { if (HighLogic.LoadedSceneIsEditor && EditorLogic.fetch != null) GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship); }

        /// <summary>Where munition i lies now, in the world.</summary>
        public Pose Cell(int i) => new(part.transform.TransformPoint(cells[i].position), part.transform.rotation * cells[i].rotation);
        /// <summary>Takes the top one out.</summary>
        public void Take()
        {
            if (count < 1) return; count--; if (shown.Count > count) { Destroy(shown[count]); shown.RemoveAt(count); } refillAt = Time.time + 3f; Tell(); Strap();
        }
        void Update() { if (open && HighLogic.LoadedSceneIsEditor && Time.time > look) { look = Time.time + .5f; Frame(Uppers.Any()); } if (auto && HighLogic.LoadedSceneIsFlight && refillAt > 0 && Time.time > refillAt && count < cells.Count) { refillAt = 0; Fill(-1); } }

        public float GetModuleMass(float d, ModifierStagingSituation s) { var m = Prefab; return m == null || count == 0 ? 0 : m.mass * (count < 0 ? Places(m).Count : count); }
        public ModifierChangeWhen GetModuleMassChangeWhen() => ModifierChangeWhen.CONSTANTLY;
        public float GetModuleCost(float d, ModifierStagingSituation s) { var m = Prefab; return m == null || count == 0 ? 0 : m.partInfo.cost * (count < 0 ? Places(m).Count : count); }
        public ModifierChangeWhen GetModuleCostChangeWhen() => ModifierChangeWhen.CONSTANTLY;
        public override string GetInfo() => $"Room inside: {inner.x:0.0} x {inner.y:0.0} x {inner.z:0.0} m\nHolds up to {maxLoad:0.0} t of any one BDArmory weapon that fits.\nRefresh fills it again, as often as you like.\nCrates and pallets stack: set one on another and it lines itself up.";
    }

    /// <summary>A truck bed that pallets, crates and small vehicles are tied down on, with the cargo aircraft's chains.</summary>
    public class ModuleELEPalletBed : ModuleELETiedown
    {
        [KSPField] public float front = -.75f;       // the bed starts here, behind the cab
        public override bool Over(Vector3 world, float slack = 0f) => part.transform.InverseTransformPoint(world).y < front + slack && base.Over(world, slack) && !ModuleELECrate.All.Any(c => c != null && (c.part.transform.position - world).sqrMagnitude < .0001f && (c.Gliding || ModuleELELifter.Carrier(c.vessel) != null));      // not while it still hangs on a lift or slides into line
        /// <summary>Where along the bed a crate of this half length goes, nearest to y and clear of what is there already.</summary>
        public bool Seat(ModuleELECrate me, float y, float half, out float at)
        {
            float a = -halfLength + .05f + half, b = front - .05f - half; at = y; if (a > b + .1f || y < a - 1.5f || y > b + 1.5f) return false; if (a > b) a = b = (a + b) / 2f; at = Mathf.Clamp(y, a, b);
            var there = new List<(float y, float h)>(); foreach (var c in ModuleELECrate.All) { if (c == null || c == me || c.vessel == null || c.vessel == me.vessel || c.Lower != null || ModuleELELifter.Carrier(c.vessel) != null || !base.Over(c.part.transform.position)) continue; there.Add((part.transform.InverseTransformPoint(c.part.transform.position).y, c.outer.y / 2f)); }
            bool Clear(float q) => q >= a - .001f && q <= b + .001f && there.All(t => Mathf.Abs(t.y - q) >= t.h + half + .02f); if (Clear(at)) return true; float want = at, best = 99f; foreach (var t in there) foreach (float q in new[] { t.y - t.h - half - .05f, t.y + t.h + half + .05f }) if (Clear(q) && Mathf.Abs(q - want) < best) { best = Mathf.Abs(q - want); at = q; } return best < 2.5f;
        }
        public override void OnStart(StartState state) { base.OnStart(state); Events[nameof(Drop)].guiActive = Events[nameof(Drop)].active = false; }
    }

    /// <summary>Picks what a crate holds. Works in the editor and in flight.</summary>
    [KSPAddon(KSPAddon.Startup.FlightAndEditor, false)]
    public class CratePanel : MonoBehaviour
    {
        const int WindowID = 71730342; static ModuleELECrate crate; static Rect rect = new(620, 120, 400, 470); static int kind; Vector2 scroll; ModuleELECrate listed; int listedKind = -1; List<(AvailablePart p, int n)> list = new(); int big; bool hideUI;
        static readonly string[] Tabs = { "All", "Air", "Ground", "Bombs" };
        public static void Open(ModuleELECrate c) => crate = crate == c ? null : c;
        void Start() { GameEvents.onHideUI.Add(Off); GameEvents.onShowUI.Add(On); }
        void OnDestroy() { GameEvents.onHideUI.Remove(Off); GameEvents.onShowUI.Remove(On); crate = null; }
        void Off() => hideUI = true; void On() => hideUI = false;
        static bool Of(AvailablePart p, int k)
        {
            var m = p.partPrefab.FindModuleImplementing<MissileLauncher>(); bool bomb = m.missileType != null && m.missileType.ToLower() == "bomb";
            return k == 0 || (k == 3 ? bomb : !bomb && (k == 1 ? m.engageAir : m.engageGround || m.engageSLW));
        }
        void OnGUI()
        {
            if (crate == null || hideUI) return;
            if (listed != crate || listedKind != kind) { listed = crate; listedKind = kind; var all = ModuleELECrate.Kinds.Where(p => Of(p, kind)).Select(p => (p, crate.Places(p.partPrefab).Count)).ToList(); list = all.Where(a => a.Item2 > 0).ToList(); big = all.Count - list.Count; scroll = Vector2.zero; }
            rect = AvionicsCore.DrawWindow(WindowID, rect, Draw, crate.open ? "Munitions pallet" : "Weapon crate", ELETheme.Skin);
        }
        void Draw(int id)
        {
            float w = rect.width - 16, y = 28; if (GUI.Button(new Rect(rect.width - 24, 3, 18, 16), "x", ELETheme.Button)) { crate = null; return; }
            ELETheme.Label(new Rect(8, y, w, 18), "Inside: " + crate.status, AvionicsDraw.Label, AvionicsDraw.Friendly); y += 22; float q = (w - 12) / 4;
            for (int i = 0; i < 4; i++) if (GUI.Button(new Rect(8 + i * (q + 4), y, q, 22), Tabs[i], kind == i ? ELETheme.Selected : ELETheme.Button)) kind = i; y += 28;
            var view = new Rect(8, y, w, rect.height - y - 58); GUI.Box(view, "", ELETheme.Skin.box); scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, w - 18, list.Count * 24 + 4)); float r = 2;
            foreach (var (p, n) in list) { var t = p.title.Length > 40 ? p.title.Substring(0, 39) + "…" : p.title; if (GUI.Button(new Rect(2, r, w - 70, 22), t, crate.munition == p.name ? ELETheme.Selected : ELETheme.Button)) crate.Load(p.name); ELETheme.Label(new Rect(w - 62, r + 3, 40, 18), "x " + n, AvionicsDraw.Label, ELETheme.Muted); r += 24; }
            GUI.EndScrollView(); y = rect.height - 52; if (GUI.Button(new Rect(8, y, w, 22), crate.open ? "Refresh pallet" : "Refresh crate", ELETheme.Button)) crate.Refresh(); y += 26;
            ELETheme.Label(new Rect(8, y, w, 18), big > 0 ? $"{big} more need a bigger {(crate.open ? "pallet" : "crate")}" : "", AvionicsDraw.Label, ELETheme.Muted); GUI.DragWindow(new Rect(0, 0, 10000, 22));
        }
    }
}
