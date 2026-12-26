using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>Builds the bed, erector and tubes for the chosen size: fixed end pieces with repeated sections between them, so nothing is pulled out of shape.</summary>
    public partial class ModuleELECarrier
    {
        CarrierPlan plan; Transform bed, yawT, pitchT, rest, legs; readonly Transform[] caps = new Transform[2], rams = new Transform[3]; readonly List<Mesh> made = new(); Material skin;
        readonly BoxCollider[] capWall = new BoxCollider[2]; readonly List<BoxCollider> feet = new(); readonly List<Vector3> legAt = new();
        float ramFoot, ramHead, ramLong;
        public CarrierPlan Plan => plan;

        Transform Kid(Transform on, string name)
        {
            var k = on.Find(name); if (k != null) return k;
            k = new GameObject(name).transform; k.SetParent(on, false); k.gameObject.layer = part.gameObject.layer; return k;
        }
        void Show(Transform on, Mesh m)
        {
            made.Add(m); var f = on.GetComponent<MeshFilter>(); if (f == null) f = on.gameObject.AddComponent<MeshFilter>(); f.sharedMesh = m;
            var r = on.GetComponent<MeshRenderer>(); if (r == null) { r = on.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = skin; }
        }
        BoxCollider Wall(Transform on, string name, Vector3 at, Vector3 size, float roll = 0)
        {
            var k = Kid(on, name); k.localPosition = at; k.localRotation = Quaternion.Euler(0, 0, roll); var c = k.GetComponent<BoxCollider>(); if (c == null) c = k.gameObject.AddComponent<BoxCollider>(); c.size = size; c.enabled = true; return c;
        }

        void Shape()
        {
            plan = new CarrierPlan(diameter, length, TubeCount); var p = plan;
            bed = part.FindModelTransform("bedRoot"); yawT = part.FindModelTransform("yawTransform"); pitchT = part.FindModelTransform("pitchTransform"); rest = part.FindModelTransform("restPose"); if (bed == null || pitchT == null) { Debug.LogError("[BDArmoryAvionics]: carrier model is incomplete"); return; }
            var tpl = part.FindModelTransform("templates"); if (skin == null) skin = tpl.GetComponentInChildren<MeshRenderer>(true).sharedMaterial; CarrierWeld.Piece G(string n) => CarrierWeld.Get(part, n);
            tpl.gameObject.SetActive(false); foreach (var m in made) if (m != null) Destroy(m); made.Clear();
            pitchT.localRotation = Quaternion.identity; pitchT.localPosition = rest.localPosition = new Vector3(0, CarrierPlan.Hinge, p.Pivot);

            // the bed
            Vector3 wide(Vector3 v, float z, float k = 1) => new(v.x + (Mathf.Abs(v.x) > .4f ? Mathf.Sign(v.x) * p.Spread : 0), v.y, z + v.z * k);
            var w = new CarrierWeld(); int n = Mathf.Max(1, Mathf.RoundToInt(p.Bed / 1.5f)); float s = p.Bed / n / 1.5f;
            for (int i = 0; i < n; i++) { float z = CarrierPlan.DeckFront - i * 1.5f * s; w.Add(G("bed"), v => wide(v, z, s)); }
            w.Add(G("tail"), v => wide(v, p.End)); foreach (float a in p.Axles.Skip(2)) w.Add(G("axle"), v => wide(v, a));
            float room = -1.3f - (p.Axles.Last() + .65f); int lockers = Mathf.FloorToInt(room); for (int i = 0; i < lockers; i++) { float z = -1.3f - (room - lockers) / 2 - .5f - i; w.Add(G(i % 3 == 1 ? "tank" : "locker"), v => wide(v, z)); }
            var foot = new CarrierWeld(); legAt.Clear(); foreach (float z in new[] { -1.02f, p.End + .22f }) { w.Add(G("jackbox"), v => wide(v, z)); foot.Add(G("jackleg"), v => wide(v, z)); foreach (int q in new[] { -1, 1 }) legAt.Add(new Vector3(q * (.95f + p.Spread), 0, z)); }
            Show(Kid(bed, "gen_bed"), w.Build("carrier bed")); legs = Kid(bed, "gen_legs"); Show(legs, foot.Build("carrier legs")); legs.localPosition = Vector3.zero;
            var lamp = part.FindModelTransform("LampR"); if (lamp != null) { lamp.localPosition = new Vector3(0, 0, p.End); lamp.localScale = new Vector3((.92f + p.Spread) / .92f, 1, 1); }
            float mid = (CarrierPlan.DeckFront + .5f + p.End) / 2, run = CarrierPlan.DeckFront + .5f - p.End; Wall(bed, "col_deck", new Vector3(0, .105f, mid), new Vector3(p.Width, .07f, run)); Wall(bed, "col_frame", new Vector3(0, -.12f, mid), new Vector3(.76f, .37f, run));
            feet.Clear(); for (int i = 0; i < 4; i++) { var c = Wall(legs, "col_foot" + i, legAt[i] + new Vector3(0, -.74f, 0), new Vector3(.46f, .06f, .42f)); c.enabled = false; feet.Add(c); }

            // erector and tubes, about the hinge line
            var u = new CarrierWeld(); float cl = p.L - .65f; n = Mathf.Max(1, Mathf.RoundToInt(cl / 1.5f)); s = cl / n / 1.5f; for (int i = 0; i < n; i++) { float z = i * 1.5f * s; u.Add(G("beam"), v => new Vector3(v.x, v.y, z + v.z * s)); }
            u.Add(G("hinge"), v => v); u.Add(G("tip"), v => new Vector3(v.x, v.y, cl + v.z)); float half = p.Tubes > 1 ? p.Width / 2 - .12f : Mathf.Max(.62f, p.Ro * .8f); int cross = Mathf.Max(2, Mathf.RoundToInt(cl / 3) + 1);
            for (int i = 0; i < cross; i++)
            {
                float z = .35f + (cl - .7f) * i / (cross - 1); u.Add(G("cross"), v => new Vector3(Mathf.Abs(v.x) > .5f ? v.x + Mathf.Sign(v.x) * (half - 1) : v.x, v.y, z + v.z));
                foreach (float x in p.X) foreach (int q in new[] { -1, 1 }) { float o = .55f * p.Ro, high = p.Rise - Mathf.Sqrt(p.Ro * p.Ro - o * o) - .12f; u.Add(G("chock"), v => new Vector3(x + q * o + v.x, .12f + v.y * high, z + v.z)); }
            }
            Vector3 round(Vector3 v, float x, float y, float z, float k = 1)
            {
                float r = Mathf.Sqrt(v.x * v.x + v.y * v.y), to = r <= CarrierPlan.Template + 1e-4f ? r * p.D / 2 / CarrierPlan.Template : r + p.D / 2 - CarrierPlan.Template, c = r > 1e-6f ? to / r : 0; return new Vector3(x + v.x * c, y + v.y * c, z + v.z * k);
            }
            float zb = p.Base - p.Pivot, zm = zb + p.L; float body = p.L - .65f; n = Mathf.Max(1, Mathf.RoundToInt(body / 3)); s = body / n / 3;
            foreach (float x in p.X)
            {
                u.Add(G("tbase"), v => round(v, x, p.Rise, zb)); u.Add(G("tmouth"), v => round(v, x, p.Rise, zm - .2f)); for (int i = 0; i < n; i++) { float z = zb + .45f + i * 3 * s; u.Add(G("tseg"), v => round(v, x, p.Rise, z, s), i % 2 * 2); }
            }
            Show(Kid(pitchT, "gen_tubes"), u.Build("carrier tubes"));
            for (int i = 0; i < 2; i++)
            {
                bool on = i < p.Tubes; for (int k = 0; k < 8; k++) { var g = Kid(pitchT, $"col_t{i}_{k}"); g.gameObject.SetActive(on); if (!on) continue; float a = k * 45f, r = p.D / 2 + CarrierPlan.Wall / 2; Wall(pitchT, g.name, new Vector3(p.X[i] - Mathf.Sin(a * Mathf.Deg2Rad) * r, p.Rise + Mathf.Cos(a * Mathf.Deg2Rad) * r, zb + p.L / 2), new Vector3(2 * Mathf.Tan(22.5f * Mathf.Deg2Rad) * p.Ro, CarrierPlan.Wall, p.L), a); }
                var plate = Kid(pitchT, "col_base" + i); plate.gameObject.SetActive(on); if (on) Wall(pitchT, plate.name, new Vector3(p.X[i], p.Rise, zb + .06f), new Vector3(1.4f * p.Ro, 1.4f * p.Ro, .1f));
                var cap = caps[i] = Kid(pitchT, "cap" + i); cap.gameObject.SetActive(on); if (!on) continue;
                float hz = .69f + p.D / 2 - CarrierPlan.Template; var cw = new CarrierWeld(); cap.localRotation = Quaternion.identity;
                if (Hatch) { cap.localPosition = new Vector3(p.X[i], p.Rise + hz, zm); cw.Add(G("hatch"), v => round(v, 0, -hz, 0)); }
                else { cap.localPosition = new Vector3(p.X[i], p.Rise, zm); for (int k = 0; k < 4; k++) cw.Add(G("petal"), v => round(v, 0, 0, 0), k); }
                Show(cap, cw.Build("carrier cap")); capWall[i] = Wall(cap, "col_cap", new Vector3(0, Hatch ? -hz : 0, .06f), new Vector3(1.4f * p.Ro, 1.4f * p.Ro, .1f));
            }

            // the lifting ram, three stages
            ramHead = Mathf.Clamp(.42f * p.L, 1.3f, 6f); ramFoot = .45f * ramHead; ramLong = .5f * ramHead; string[] stage = { "ramA", "ramB", "ramC" };
            for (int i = 0; i < 3; i++) { var r = new CarrierWeld(); foreach (int q in new[] { -1, 1 }) r.Add(G(stage[i]), v => new Vector3(v.x + q * .26f, v.y, v.z * ramLong)); rams[i] = Kid(yawT, "gen_ram" + i); Show(rams[i], r.Build("carrier ram")); }
            Rams(); Nodes(); Balance(0);
            if (part.DragCubes != null && HighLogic.LoadedScene != GameScenes.LOADING) { part.DragCubes.Procedural = true; if (HighLogic.LoadedSceneIsFlight) part.DragCubes.ForceUpdate(true, true, true); }
            part.ResetModelRenderersCache(); part.ResetModelMeshRenderersCache(); part.ResetModelSkinnedMeshRenderersCache();
            size = $"{p.Length:0.0} m, {2 + p.Rear} axles, {p.Mass:0.0} t";
        }

        void Rams()
        {
            var from = new Vector3(0, CarrierPlan.Hinge - .14f, plan.Pivot + ramFoot); var to = pitchT.localPosition + pitchT.localRotation * new Vector3(0, .02f, ramHead); var d = to - from; var rot = Quaternion.LookRotation(d, Vector3.back);
            for (int i = 0; i < 3; i++) { rams[i].localPosition = from + d.normalized * ((d.magnitude - ramLong) * i / 2); rams[i].localRotation = rot; }
        }

        /// <summary>Where the weight is; the tubes take theirs along when they go up.</summary> The chassis is ballasted low so it corners flat.
        void Balance(float angle)
        {
            var p = plan; var t = new Vector3(0, CarrierPlan.Hinge, p.Pivot) + Quaternion.Euler(-angle, 0, 0) * new Vector3(0, p.Rise * .85f, p.L / 2 - .3f); float axles = .33f * p.Rear, back = p.Axles.Skip(2).Average();
            var c = (new Vector3(0, -.25f, .55f) * 7.2f + new Vector3(0, -.05f, (CarrierPlan.DeckFront + p.End) / 2) * p.FrameMass + t * p.TubeMass + new Vector3(0, -.5f, back) * axles) / p.Mass; part.CoMOffset = CarrierPlan.P(c.x, Mathf.Min(c.y - .35f, -.35f), c.z);
        }

        // ---------------- attach nodes
        void Nodes()
        {
            foreach (var n in part.attachNodes)
            {
                bool on; Vector3 at; float r = .4f; int i = n.id.Length > 0 ? n.id[n.id.Length - 1] - '1' : 0;
                if (n.id.StartsWith("wheel")) { int a = n.id[5] - '0'; on = a <= plan.Axles.Length; at = plan.WheelNode(Mathf.Min(a, plan.Axles.Length), n.id.EndsWith("L") ? -1 : 1); r = .25f; }
                else if (n.id.StartsWith("tubeRail")) { on = i < plan.Tubes && part.FindAttachNode("tube" + (i + 1))?.attachedPart == null; at = plan.RailNode(Mathf.Min(i, plan.Tubes - 1)); r = .25f; }
                else if (n.id.StartsWith("tube")) { on = i < plan.Tubes && part.FindAttachNode("tubeRail" + (i + 1))?.attachedPart == null; at = plan.TubeNode(Mathf.Min(i, plan.Tubes - 1)); }
                else continue;
                n.nodeType = on || n.attachedPart != null ? AttachNode.NodeType.Stack : AttachNode.NodeType.Dock; n.radius = on || n.attachedPart != null ? r : .001f; var m = n.attachedPart;
                if (m == null || m == part.parent) { n.position = n.originalPosition = at; continue; }
                if (HighLogic.LoadedSceneIsFlight) { var own = m.FindAttachNodeByPart(part); if (own != null) n.position = n.originalPosition = part.transform.InverseTransformPoint(m.transform.TransformPoint(own.position)); continue; }
                if (!HighLogic.LoadedSceneIsEditor || loading) { n.position = n.originalPosition = at; continue; }
                if (n.id.StartsWith("tube")) { Seat(m, n, i); continue; }
                var by = part.transform.TransformVector(at - n.position); n.position = n.originalPosition = at; m.transform.position += by; m.attPos0 = m.transform.localPosition;
            }
        }
    }

}
