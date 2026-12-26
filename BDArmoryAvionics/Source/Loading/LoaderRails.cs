using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// The adjustable bed of the heavy loader: one to four pairs of rails that slide apart. Fewer rails leave room for bigger missiles.
    /// Every missile is seated for its own size: resting on its two rails, tail and fins clear of the bed, balanced over the axles.
    /// </summary>
    public partial class ModuleELELoader
    {
        [KSPField] public bool heavy;                    // has the adjustable bed, lifts out of open cradles and off launch tables
        [KSPField] public float railTop = .4f, bedTop = .14f;       // heights above the part's origin
        [KSPField] public float railFront = -2.5f, railMid = -7.5f; // where noses must end, and where missiles are centred
        [KSPField] public float bedEnd = -13f, barHalf = .75f;          // half the length of the spreader bar
        [KSPField(isPersistant = true, guiActive = false, guiActiveEditor = false, guiName = "Rails"), UI_FloatRange(minValue = 1, maxValue = 4, stepIncrement = 1, scene = UI_Scene.All)] public float rails = 4;
        [KSPField(guiActive = false, guiActiveEditor = false, guiName = "Widest missile")] public string widest = "";

        static readonly float[][] places = { new[] { 0f }, new[] { -.70f, .70f }, new[] { -.86f, 0f, .86f }, new[] { -.96f, -.32f, .32f, .96f } };
        static readonly float[] gauge = { .50f, .30f, .22f, .14f }, room = { 3.2f, 1.38f, .84f, .64f };
        public int Rails => Mathf.Clamp(Mathf.RoundToInt(rails), 1, 4);
        public float Room => heavy ? room[Rails - 1] : 99f;
        int shownRails;

        void StartRails()
        {
            foreach (var n in new[] { nameof(rails), nameof(widest) }) { Fields[n].guiActive = Fields[n].guiActiveEditor = heavy; }
            if (!heavy) return;
            shownRails = Rails; Arrange();
            foreach (var c in new[] { Fields[nameof(rails)].uiControlEditor, Fields[nameof(rails)].uiControlFlight }) c.onFieldChanged = (_, _) => SetRails(Rails);
            if (HighLogic.LoadedSceneIsEditor) { GameEvents.onEditorPartEvent.Add(Edited); StartCoroutine(Settled()); }
        }
        /// <summary>A craft from file gets its missiles after its first part has started.</summary>
        System.Collections.IEnumerator Settled() { yield return null; yield return null; Arrange(); }
        void StopRails() => GameEvents.onEditorPartEvent.Remove(Edited);

        int Number(string node) => node != null && node.StartsWith("rail") && int.TryParse(node.Substring(4), out int i) ? i : 0;
        IEnumerable<AttachNode> RailNodes => part.attachNodes.Where(n => Number(n.id) > 0);

        /// <summary>Slides the rails. In flight the bed has to be empty; in the hangar the missiles move along.</summary>
        public string SetRails(int count)
        {
            count = Mathf.Clamp(count, 1, 4); string no = null;
            if (count != shownRails)
            {
                if (Busy) no = "Still working";
                else if (HighLogic.LoadedSceneIsFlight && RailNodes.Any(n => n.attachedPart != null)) no = "Empty the rails first";
                else if (RailNodes.Any(n => n.attachedPart != null && Number(n.id) > count)) no = "Take the missile off the outer rail first";
            }
            rails = no == null ? count : shownRails; shownRails = Rails; Arrange();
            if (HighLogic.LoadedSceneIsEditor) Reseat();
            if (no != null) Say(no);
            return no ?? $"{count} rail{(count == 1 ? "" : "s")}, missiles up to {Room:0.0} m wide";
        }

        void Arrange()
        {
            int c = Rails; widest = $"{Room:0.0} m";
            for (int i = 1; i <= 4; i++) foreach (var side in new[] { -1, 1 })
            {
                var t = part.FindModelTransform("rail" + i + (side < 0 ? "L" : "R")); if (t == null) continue;
                t.gameObject.SetActive(i <= c); if (i <= c) { var p = t.localPosition; p.x = places[c - 1][i - 1] + side * gauge[c - 1]; t.localPosition = p; }
            }
            foreach (var n in RailNodes)
            {
                int i = Number(n.id); bool on = i <= c; n.nodeType = on ? AttachNode.NodeType.Stack : AttachNode.NodeType.Dock; n.radius = on ? .4f : .001f;
                if (n.attachedPart != null) { var own = n.attachedPart.FindAttachNodeByPart(part); if (own != null) n.position = n.originalPosition = part.transform.InverseTransformPoint(n.attachedPart.transform.TransformPoint(own.position)); }
                else n.position = n.originalPosition = new Vector3(places[c - 1][Mathf.Min(i, c) - 1], railMid - 2.9f, -railTop - .3f);
            }
        }

        /// <summary>The rails carry a missile along its whole length, so it does not hang on its tail alone.</summary>
        float bracedAt;
        public void FixedUpdate()
        {
            if (!heavy || !HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed || Time.time < bracedAt) return; bracedAt = Time.time + .5f; Brace();
        }
        void Brace() { if (heavy) foreach (var n in RailNodes) if (n.attachedPart != null && n.attachedPart.attachJoint != null) n.attachedPart.attachJoint.SetBreakingForces(1e5f, 1e5f); }

        // ---------------- hangar
        void Edited(ConstructionEventType what, Part p)
        {
            if (what != ConstructionEventType.PartAttached || p == null || part == null || !RailNodes.Any(n => n.attachedPart != null)) return;
            if (p.parent != part && !p.symmetryCounterparts.Any(q => q != null && q.parent == part)) return;
            Reseat(); if (Number(part.FindAttachNodeByPart(p)?.id) > 0 && Wide(p) > Room) Say($"{p.partInfo.title} is {Wide(p):0.0} m wide: set fewer rails");
        }
        void Reseat()
        {
            foreach (var n in RailNodes)
            {
                var m = n.attachedPart; if (m == null) continue; var own = m.FindAttachNodeByPart(part); if (own == null) continue;
                var rot = Quaternion.Inverse(part.transform.rotation) * m.transform.rotation;
                n.position = n.originalPosition = Seat(m, Number(n.id), rot, own.position);
                m.transform.position = part.transform.TransformPoint(n.position) - m.transform.rotation * own.position; m.attPos0 = m.transform.localPosition;
            }
        }

        // ---------------- how a missile sits
        static readonly Dictionary<string, Vector3[]> outlines = new();
        static Vector3[] Outline(Part m)
        {
            if (outlines.TryGetValue(m.partInfo.name, out var got)) return got;
            var pre = m.partInfo.partPrefab; var dots = new HashSet<Vector3>();
            foreach (var f in pre.transform.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = f.GetComponent<Renderer>(); if (f.sharedMesh == null || r == null || !r.enabled) continue;
                if (f.sharedMesh.isReadable) foreach (var v in f.sharedMesh.vertices) { var q = pre.transform.InverseTransformPoint(f.transform.TransformPoint(v)); dots.Add(new Vector3(Mathf.Round(q.x * 100) / 100, Mathf.Round(q.y * 100) / 100, Mathf.Round(q.z * 100) / 100)); }
            }
            if (dots.Count < 20) { var s = Hardpoints.Size(pre); for (int i = 0; i < 8; i++) dots.Add(s.center + Vector3.Scale(s.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))); }
            return outlines[m.partInfo.name] = dots.ToArray();
        }
        static Quaternion Lying(Part m) { var nose = Hardpoints.NoseOf(m); return Quaternion.LookRotation(Vector3.up, Vector3.back) * Quaternion.Inverse(Quaternion.LookRotation(nose, Mathf.Abs(Vector3.Dot(nose, Vector3.up)) < .7f ? Vector3.up : Vector3.back)); }
        /// <summary>Radius of the body without its fins: the middle one of all distances from the axis.</summary>
        static float Body(Part m) { var nose = Hardpoints.NoseOf(m); var c = Hardpoints.Size(m).center; var d = Outline(m).Select(q => Vector3.ProjectOnPlane(q - c, nose).magnitude).OrderBy(q => q).ToList(); return Mathf.Max(.06f, d[d.Count / 2] * 1.03f); }
        public static float Wide(Part m) { var rot = Lying(m); float a = 99, b = -99; foreach (var q in Outline(m)) { float x = (rot * q).x; a = Mathf.Min(a, x); b = Mathf.Max(b, x); } return b - a; }

        Vector3 Seat(Part m, int number, Quaternion rot, Vector3 own)
        {
            float low = 0, front = -99, back = 99; var at = rot * own; foreach (var q in Outline(m)) { var p = rot * q - at; front = Mathf.Max(front, p.y); back = Mathf.Min(back, p.y); }
            float y = Mathf.Min(railMid - (front + back) / 2f, railFront - front); foreach (var q in Outline(m)) { var p = rot * q - at; if (p.y + y > bedEnd) low = Mathf.Max(low, p.z); }      // fins behind the bed hang free
            int c = Rails; float r = Body(m), h = gauge[c - 1]; float up = Mathf.Max(railTop + (r > h * 1.15f ? Mathf.Sqrt(r * r - h * h) : r * .55f), bedTop + .04f + low);
            return new Vector3(places[c - 1][Mathf.Clamp(number, 1, c) - 1], y, -up);
        }
        /// <summary>The rack place as it will be with this munition in it.</summary>
        Hardpoint For(Part m, Hardpoint r)
        {
            if (!heavy || r.held == m || m == null) return r; m = Rest(m);
            var own = Hardpoints.OwnNode(m, r); var nose = Hardpoints.NoseOf(m); var tail = own != null ? own.position : Hardpoints.Size(m).center - nose * Hardpoints.Length(m) / 2f;
            return new Hardpoint { parent = r.parent, node = r.node, outward = r.outward, nose = r.nose, axial = r.axial, asBuilt = r.asBuilt, held = r.held, at = Seat(m, Number(r.node), Lying(m), tail) };
        }
        /// <summary>Moves the real node there, right before the part arrives.</summary>
        void Ready(Part m, Hardpoint r) { if (!heavy || m == null || r.held == m) return; r.at = For(m, r).at; var n = part.FindAttachNode(r.node); if (n != null) n.position = n.originalPosition = r.at; }

        // ---------------- open cradles and launch tables
        /// <summary>True when nothing covers the munition from above, or it stands on a table: it is lifted out instead of sliding out along its length.</summary>
        bool Open(Part m, Hardpoint s, Vector3 at, Vector3 nose)
        {
            if (!heavy || s.node != null && (s.node.StartsWith("tube") || s.node.StartsWith("cell"))) return false;
            var up = (Vector3)vessel.upAxis; if (Vector3.Dot(nose, up) > .7f || Hardpoints.Length(m) > 6.5f) return true;        // nothing that long slides out lengthwise
            foreach (var x in new[] { 0f, .25f, -.25f })
            {
                var ray = new Ray(at + nose * Hardpoints.Length(m) * x + up * 6f, -up);
                foreach (var c in s.parent.GetComponentsInChildren<Collider>()) if (c.enabled && !c.isTrigger && c.GetComponentInParent<Part>() == s.parent && c.Raycast(ray, out _, 6f - .05f)) return false;
            }
            return true;
        }
        List<Pose> WayOut(Pose home, Vector3 nose, float lift = 1.2f)
        {
            var up = (Vector3)vessel.upAxis; var clear = new Pose(home.position + (Vector3.Dot(nose, up) < .7f ? up : nose.normalized) * lift, home.rotation); if (Vector3.Dot(nose, up) < .7f) return new() { home, clear };
            // standing: up off the table, aside, and tipped over on the crane, across the line to the truck
            var to = Vector3.ProjectOnPlane(Pivot - home.position, up); var off = new Pose(clear.position + to.normalized * Mathf.Clamp(to.magnitude - 5f, 0f, 3f), home.rotation);
            var flat = Vector3.Cross(up, to).normalized; if (Vector3.Dot(flat, part.transform.up) < 0) flat = -flat;
            return new() { home, clear, off, new Pose(off.position, Quaternion.FromToRotation(nose, flat) * home.rotation) };
        }

        // ---------------- the hook
        Vector3 cargoNose = Vector3.forward; float cargoLong = 2f, cargoBody = .2f;
        void Cargo(Part m) { cargoNose = Hardpoints.NoseOf(m); cargoLong = Hardpoints.Length(m); cargoBody = Body(m); }
        static float Standing(Vector3 nose, Vector3 up) { float s = Mathf.Clamp01(Vector3.Dot(nose, up)); return s * s * (3 - 2 * s); }
        /// <summary>Lying munitions hang from their middle, standing ones from their nose.</summary>
        Vector3 Hang(Pose p) { var n = p.rotation * cargoNose; return p.position + n * cargoLong * .46f * Standing(n, Up); }
        /// <summary>The boom cannot be shorter than its first section: close in, it stands steeper and lets out more rope.</summary>
        Vector3 HeavyTip(Pose p) { var h = Hang(p); var d = h - Pivot; float z = Vector3.Dot(d, Up), flat = (d - Up * z).magnitude; return h + Up * Mathf.Max(1.7f, Mathf.Sqrt(Mathf.Max(0, retracted * retracted - flat * flat)) - z); }
        void HeavyHead(Pose p)
        {
            var n = p.rotation * cargoNose; float s = Standing(n, Up); var hang = Hang(p); var along = Vector3.ProjectOnPlane(n, Up); if (along.magnitude > .05f) barAlong = part.transform.InverseTransformDirection(along.normalized); var bar = part.transform.TransformDirection(barAlong);
            head.rotation = Quaternion.LookRotation(bar, Up); head.position = hang + Up * (Mathf.Lerp(cargoBody + .35f, .8f, s));
            var tip = pitch.position + pitch.forward * aLen; cables ??= Enumerable.Range(0, 4).Select(_ => Rope()).ToArray(); var e1 = head.position + bar * barHalf; var e2 = head.position - bar * barHalf; Line(cables[0], tip, e1); Line(cables[1], tip, e2);
            float reach = Mathf.Min(barHalf, cargoLong * .4f) * (1 - s); Line(cables[2], e1, hang + n * reach, load != null); Line(cables[3], e2, hang - n * reach, load != null);
        }
        Vector3 barAlong = Vector3.up;
    }
}
