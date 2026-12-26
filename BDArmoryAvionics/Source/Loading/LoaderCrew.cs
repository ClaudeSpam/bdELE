using System; using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine;
namespace BDArmory.Avionics
{
    /// <summary>
    /// The loader's own crew: three light kerbal models, no vessels and no physics. They jump out when a job starts, stay out until the
    /// whole list is done, guide each munition by its ends and climb back in. Two handle the munition, the third works the arm.
    /// </summary>
    public class LoaderCrew : MonoBehaviour
    {
        public ModuleELELoader loader; Part part; readonly List<Hand> hands = new(); bool outside; float quiet; GameObject root;
        public static bool Wanted = true; public bool Out => outside; public int Count => hands.Count; public string Note() => string.Join("; ", hands.Select(h => h.Note()));
        Vector3 Up => (Vector3)part.vessel.upAxis;
        public static LoaderCrew On(ModuleELELoader l) { var c = l.gameObject.AddComponent<LoaderCrew>(); c.loader = l; c.part = l.part; return c; }

        // ---------------- in and out
        void Doors(out Vector3 sill, out Vector3 ground)
        {
            var c = loader.target != null ? loader.target.CoM : part.transform.position + part.transform.right * -5; Transform best = null; float bd = 1e9f;
            foreach (var n in new[] { "airlockLeft", "airlockRight" }) { var t = part.FindModelTransform(n); if (t == null) continue; float d = ((Vector3)c - t.position).sqrMagnitude; if (d < bd) { bd = d; best = t; } }
            var p = best != null ? best.position : part.transform.position - part.transform.right * 1.2f + part.transform.up * 1.5f; var side = Vector3.ProjectOnPlane(p - part.transform.position, part.transform.up); side = Vector3.ProjectOnPlane(side, Up).normalized;
            sill = Floor(p) + Up * .8f - side * .35f; ground = Floor(p + side * .55f);
        }
        public Vector3 Floor(Vector3 p, float from = 1f, float reach = 6f)
        {
            float best = 1e9f; Vector3 at = p; foreach (var h in Physics.RaycastAll(p + Up * from, -Up, reach, (1 << 0) | (1 << 15), QueryTriggerInteraction.Ignore)) { var q = h.collider.gameObject.layer == 0 ? h.collider.GetComponentInParent<Part>() : null; if (q != null && (q.vessel == part.vessel || loader.target != null && q.vessel == loader.target)) continue; if (h.distance < best) { best = h.distance; at = h.point; } }
            return at;
        }
        IEnumerator Leave()
        {
            outside = true; Doors(out var sill, out var ground); root = new GameObject("loaderCrew"); root.transform.SetParent(part.transform, false);
            for (int i = 0; i < 3 && loader.Busy; i++) { Hand h = null; try { h = new Hand(this, i, root.transform); } catch (Exception e) { Debug.Log("[ELELoader] no crew: " + e); yield break; } hands.Add(h); h.Jump(sill, ground, false); yield return new WaitForSeconds(.8f); }
        }
        IEnumerator Return()
        {
            foreach (var h in hands) h.job = Hand.Do.Cheer; yield return new WaitForSeconds(2f);
            Doors(out var sill, out var ground); float left = 20; foreach (var h in hands) { h.job = Hand.Do.Home; h.home = ground; }
            foreach (var h in hands) { while (left > 0 && !h.Near(ground, .35f)) { if (!hands.Any(q => q.brain.Busy)) left -= Time.deltaTime; if (loader.Busy) { foreach (var q in hands) q.job = Hand.Do.Work; back = null; yield break; } yield return null; } h.Jump(ground, sill, true); yield return new WaitForSeconds(.7f); }
            yield return new WaitForSeconds(.3f); Away(); back = null;
        }
        Coroutine back;
        void Away() { foreach (var h in hands) h.brain.Gone(); hands.Clear(); if (root != null) Destroy(root); root = null; outside = false; }
        void OnDestroy() { foreach (var h in hands) h.brain.Gone(); if (root != null) Destroy(root); }
        void Update()
        {
            if (part == null || loader == null) { Destroy(this); return; } if (part.State == PartStates.DEAD || part.vessel == null || part.vessel.packed) { if (outside) { StopAllCoroutines(); back = null; Away(); } return; }
            if (loader.Busy) { quiet = 0; if (!outside && Wanted) StartCoroutine(Leave()); } else if (outside && back == null) { quiet += Time.deltaTime; if (quiet > 2.5f && hands.Count > 0) back = StartCoroutine(Return()); }      // a short pause between two jobs keeps them outside
        }
        void LateUpdate() { if (!outside || part == null || part.vessel == null) return; float dt = Mathf.Min(Time.deltaTime, .05f); var cam = FlightCamera.fetch?.mainCamera; bool seen = cam == null || (cam.transform.position - part.transform.position).sqrMagnitude < 250 * 250; TakeOver(); foreach (var h in hands) h.Tick(dt, seen); }
        /// <summary>Somebody is in danger: the arm stops where it is.</summary>
        public bool Alarm => outside && hands.Any(h => h.brain.Alarm);
        /// <summary>A hurt one at the munition is replaced by the one with the remote.</summary>
        void TakeOver() { if (hands.Count < 3) return; for (int i = 0; i < 2; i++) if (hands[i].brain.Down && !hands[2].brain.Busy) { hands[i].Swap(hands[2]); break; } }

        // ---------------- what the munition needs of them
        public struct Task { public bool on, high; public Vector3 end, stand; public float stool; }
        /// <summary>Where hand i belongs for a munition at this pose: off its nose or its tail, on the ground, with a stool or steps if it hangs high, a pole if there is no room.</summary>
        public Task For(int i, Vector3 mid, Vector3 nose, float len)
        {
            var flat = Vector3.ProjectOnPlane(nose, Up); var t = new Task(); if (flat.magnitude < .5f) return t; flat.Normalize(); float s = i == 0 ? 1 : -1; t.end = mid + nose * (s * (len / 2 - .12f));
            // room to stand? if not, further out along the munition, then to the side
            Vector3 pick = Vector3.zero; bool found = false; var side = Vector3.Cross(Up, flat); foreach (var k in new[] { 0f, .3f, .6f, .9f, 1.3f }) { foreach (var w in new[] { 0f, .45f, -.45f, .9f, -.9f }) { var p = Floor(t.end + flat * (s * (.24f + k)) + side * w); if (!Room(p)) continue; pick = p; found = true; break; } if (found) break; }
            if (!found) pick = Floor(t.end + flat * (s * 1.4f)); t.stand = pick; float h = Vector3.Dot(t.end - pick, Up); t.stool = h > .66f && (pick - t.end - Vector3.Project(pick - t.end, Up)).magnitude < .5f ? Mathf.Clamp(h - .58f, .12f, 1.25f) : 0; if (t.stool > 0 && Physics.CheckSphere(pick + Up * (t.stool + .6f), .1f, 1 << 0, QueryTriggerInteraction.Ignore) && !Room(pick + Up * t.stool)) t.stool = 0;
            t.high = h > 2.2f; t.on = true; return t;
        }
        bool Room(Vector3 p) { foreach (var c in Physics.OverlapCapsule(p + Up * .2f, p + Up * .72f, .12f, 1 << 0, QueryTriggerInteraction.Ignore)) { var q = c.GetComponentInParent<Part>(); if (q != null && !loader.Moving(q)) return false; } return true; }
        /// <summary>Holds the arm until both are at the munition, but never for long.</summary>
        public IEnumerator Gate(Func<bool> here, float most = 6f) { float to = Time.time + most; while (here() && outside && Time.time < to && hands.Count >= 2 && !((hands[0].ready || hands[0].brain.Down) && (hands[1].ready || hands[1].brain.Down))) { if (hands.Any(h => h.brain.Busy)) to += Time.deltaTime; yield return null; } }

        // ---------------- one kerbal
        class Hand
        {
            public enum Do { Work, Cheer, Home } public Do job; public Vector3 home; public bool ready;
            public CrewBrain brain; readonly LoaderCrew c; readonly int i; Transform t => rig.root.transform; Rig rig; readonly GameObject stool, remote, pole; Vector3 at; float yaw, walk, hopT = -1, hopD, step; Vector3 hopA, hopB; bool hopIn, gone; float side; Vector3 stoolAt; bool stoolDown; float lift, grip, stoolH = .25f;
            Transform P => c.part.transform; Vector3 W(Vector3 v) => P.TransformPoint(v); Vector3 L(Vector3 v) => P.InverseTransformPoint(v);
            public Hand(LoaderCrew crew, int n, Transform parent)
            {
                c = crew; i = n; rig = new Rig(n == 1); t.SetParent(parent, false); at = L(crew.part.transform.position); brain = new CrewBrain(P, ModuleELEFueler.Team(crew.part.vessel), crew.part.transform.position); if (n < 2) { stool = Stool(parent); pole = Box(new Color(.85f, .55f, .08f), parent); pole.SetActive(false); } else { remote = Box(new Color(.85f, .55f, .08f), parent); remote.transform.localScale = new Vector3(.15f, .05f, .09f); }
                yaw = Heading(-c.part.transform.right);
            }
            /// <summary>The two change places: who they are and where they stand, not what the job needs.</summary>
            public void Swap(Hand o) { (rig, o.rig) = (o.rig, rig); (brain, o.brain) = (o.brain, brain); (at, o.at) = (o.at, at); (yaw, o.yaw) = (o.yaw, yaw); (walk, o.walk) = (o.walk, walk); step = o.step = 0; }
            public string Note() => $"{i} {job} {brain.Note} at {at.x:0.0},{at.y:0.0},{at.z:0.0} ready {ready} stool {stoolH:0.00} step {step:0.00} {rig.Note}";
            public bool Near(Vector3 p, float d) => !brain.Busy && Vector3.ProjectOnPlane(W(at) - p, c.Up).magnitude < d;
            public void Jump(Vector3 a, Vector3 b, bool vanish) { hopA = L(a); hopB = L(b); hopT = 0; hopD = .65f; hopIn = vanish; at = hopA; }
            float Heading(Vector3 d) { var f = Vector3.ProjectOnPlane(c.part.transform.up, c.Up); d = Vector3.ProjectOnPlane(d, c.Up); return d.sqrMagnitude < 1e-6f ? yaw : Vector3.SignedAngle(f, d, c.Up); }
            public void Tick(float dt, bool seen)
            {
                if (gone) return; var up = c.Up; var pos = W(at); float go = 0; Vector3 face = Vector3.zero; Vector3? lh = null, rh = null; float lean = 0, look = 0; bool air = false; var L0 = c.loader; ready = false; bool carry = false; if (pole != null) pole.SetActive(false);
                if (hopT >= 0)
                {
                    hopT += dt / hopD; float u = Mathf.Min(1, hopT); pos = Vector3.Lerp(W(hopA), W(hopB), u) + up * (Mathf.Sin(u * Mathf.PI) * (hopIn ? .45f : .28f)); at = L(pos); face = W(hopB) - W(hopA); air = true; if (hopT >= 1) { hopT = -1; if (hopIn) { gone = true; rig.root.SetActive(false); if (stool != null) stool.SetActive(false); return; } }
                }
                else
                {
                    if (brain.Tick(dt, seen, rig, ref pos, ref yaw, ref walk, up, Heading, Steer, p => c.Floor(p, .6f, 2.5f))) { at = L(pos); step = 0; if (stool != null && !stoolDown) stool.SetActive(false); if (remote != null) remote.SetActive(false); return; } if (remote != null) remote.SetActive(true);
                    Vector3 goal = pos; float speed = 1.55f; bool load = L0.Load(out var mid, out var nose, out var len); bool slot = L0.Slot(out var sm, out var sn, out var sl); step = Mathf.MoveTowards(step, 0, 0);
                    if (job == Do.Home) { goal = home; step = Mathf.MoveTowards(step, 0, dt * 3); carry = stool != null; }
                    else if (job == Do.Cheer) { float h = Mathf.Abs(Mathf.Sin(Time.time * 6 + i)); lift = h * .10f; lh = pos + up * (.64f + lift) - t.right * .3f; rh = pos + up * (.64f + lift) + t.right * .3f; step = Mathf.MoveTowards(step, 0, dt * 3); face = L0.target != null ? (Vector3)L0.target.CoM - pos : t.forward; }
                    else if (i == 2)
                    {   // the one with the remote: beside the cab, clear of the arm, eyes on the munition
                        c.Doors(out _, out var g); goal = c.Floor(g + Vector3.ProjectOnPlane(c.part.transform.up, up).normalized * 1.3f + Vector3.ProjectOnPlane(g - P.position, P.up).normalized * .5f); face = (load ? mid : P.position) - pos;
                        var hold = pos + up * .29f + t.forward * .17f; lh = hold - t.right * .08f; rh = hold + t.right * .08f; if (load && Mathf.Repeat(Time.time, 7f) < 1.6f) rh = pos + up * (.60f + .05f * Mathf.Sin(Time.time * 9)) + t.right * .26f;
                    }
                    else if (slot || load)
                    {
                        var final = slot ? c.For(i, sm, sn, sl) : default; var now = load ? c.For(i, mid, nose, len) : default; bool close = slot && load && Vector3.ProjectOnPlane(mid - sm, up).magnitude < .35f; float hNow = load && now.on ? Vector3.Dot(now.end - now.stand, up) : 99;
                        bool guide = load && now.on && hNow < 1.15f; if (stool != null && final.on && final.stool > 0) stoolH = final.stool;
                        if (!stoolDown && final.on && final.stool > 0) { carry = true; goal = final.stand; if (Near(goal, .12f)) { stoolDown = true; stoolAt = L(goal); } face = goal - pos; }
                        else if (stoolDown && final.on && final.stool > 0 && (W(stoolAt) - final.stand).magnitude > .35f && step < .01f && !close) { goal = W(stoolAt); if (Near(goal, .3f)) stoolDown = false; }      // next mount: take the stool along
                        else if (close && final.on) { goal = final.stand; face = sm - pos; if (Near(goal, .16f)) step = Mathf.MoveTowards(step, final.stool > 0 ? 1 : 0, dt * 2.5f); ready = Near(goal, .2f) && (final.stool <= 0 || step > .9f); Reach(now.on ? now.end : final.end, mid, out lh, out rh, ref lean, ref look, pos); }
                        else if (guide) { step = Mathf.MoveTowards(step, 0, dt * 3); goal = now.stand; speed = 2.2f; face = mid - pos; ready = Near(goal, .25f); if (Near(goal, .6f)) Reach(now.end, mid, out lh, out rh, ref lean, ref look, pos); }
                        else { step = Mathf.MoveTowards(step, 0, dt * 3); if (final.on) { var side = Vector3.ProjectOnPlane(final.stand - sm, up); goal = c.Floor(final.stand + Vector3.ProjectOnPlane(P.position - sm, up).normalized * .7f + side.normalized * .25f); } ready = Near(goal, .5f); face = (load ? mid : P.position) - pos; look = load ? 16 : 0; if (i == 0 && load && Near(goal, .5f)) rh = pos + up * (.56f + .05f * Mathf.Sin(Time.time * 9)) + t.right * (.22f + .06f * Mathf.Sin(Time.time * 9)); }
                    }
                    else { step = Mathf.MoveTowards(step, 0, dt * 3); face = P.position - pos; }
                    // walking, round whatever stands in the way
                    if (step < .02f) { var d = Vector3.ProjectOnPlane(goal - pos, up); float far = d.magnitude; if (far > .06f) { var dir = Steer(pos, d / far, far); go = Mathf.Min(speed * brain.Pace, far * 5); pos += dir * Mathf.Min(go * dt, far); if (go > .35f && !(lh.HasValue && far < .8f)) face = dir; else if (face == Vector3.zero) face = dir; } var f = c.Floor(pos, .6f, 2.5f); float gap = Vector3.Dot(f - pos, up); pos += up * Mathf.Clamp(gap, -3f * dt, 3f * dt); at = L(pos); }
                }
                yaw = Mathf.MoveTowardsAngle(yaw, Heading(face), 420 * dt); var fwd = Quaternion.AngleAxis(yaw, up) * Vector3.ProjectOnPlane(c.part.transform.up, up).normalized; walk += go * dt / .36f * Mathf.PI * 2; float amp = air ? 0 : Mathf.Clamp01(go / 1.1f);
                float hs = step <= 0 ? 0 : step * stoolH + Mathf.Sin(step * Mathf.PI) * .1f; if (job != Do.Cheer) lift = 0; var foot = pos + up * (hs + lift + Mathf.Abs(Mathf.Sin(walk)) * .018f * amp);
                if (stool != null) { stool.SetActive(c.outside); var s = stool.transform; float h = Mathf.Max(stoolH, .2f); s.localScale = new Vector3(1, h, 1); if (stoolDown && !carry) { s.position = W(stoolAt); } else if (carry && !air) { stoolDown = false; s.position = foot + up * .14f + fwd * .24f; s.rotation = Quaternion.LookRotation(fwd, up); if (h > .4f) s.localScale = new Vector3(1, .4f, 1); var r = Vector3.Cross(up, fwd); float hh = Mathf.Min(h, .4f); lh = s.position + up * (hh * .6f) - r * .19f; rh = s.position + up * (hh * .6f) + r * .19f; } else if (!stoolDown) stool.SetActive(false); }
                if (!seen) { t.SetPositionAndRotation(foot, Quaternion.LookRotation(fwd, up)); return; }
                rig.Pose(foot, Quaternion.LookRotation(fwd, up), lh, rh, walk, amp, air, lean + 7 * amp, look); if (remote != null) { remote.transform.position = foot + up * .29f + fwd * .17f; remote.transform.rotation = t.rotation; }
            }
            void Reach(Vector3 end, Vector3 mid, out Vector3? l, out Vector3? r, ref float lean, ref float look, Vector3 pos)
            {
                var up = c.Up; float hs = step * stoolH; var sh = pos + up * (hs + .36f); var d = end - sh; var right = t.right; if (d.magnitude < .55f) { l = end - right * .08f - up * .02f; r = end + right * .08f - up * .02f; look = Vector3.Dot(d, up) > .15f ? 14 : 0; lean = Vector3.Dot(d, up) < -.05f ? 18 : 6; return; }
                var hand = sh + d.normalized * .22f; l = hand - right * .05f; r = hand + d.normalized * .07f + right * .04f; if (pole != null) { pole.SetActive(true); var a = sh + d.normalized * .1f; pole.transform.position = (a + end) / 2; pole.transform.rotation = Quaternion.FromToRotation(Vector3.up, end - a); pole.transform.localScale = new Vector3(.025f, (end - a).magnitude, .025f); } look = 12;
            }
            Vector3 Steer(Vector3 p, Vector3 dir, float far)
            {
                var up = c.Up; foreach (var a in new[] { 0f, 30f, -30f, 60f, -60f, 90f, -90f }) { var d = Quaternion.AngleAxis(side >= 0 ? a : -a, up) * dir; bool hit = false; foreach (var h in Physics.SphereCastAll(p + up * .42f, .13f, d, Mathf.Min(.55f, far), 1 << 0, QueryTriggerInteraction.Ignore)) { if (h.distance <= 0) continue; var q = h.collider.GetComponentInParent<Part>(); if (q != null && !c.loader.Moving(q)) { hit = true; break; } } if (!hit) { if (a != 0) side = side >= 0 ? a : -a; return d; } }
                return dir;
            }
            static GameObject Box(Color k, Transform p) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); DestroyImmediate(g.GetComponent<Collider>()); g.name = "crewBox"; g.GetComponent<Renderer>().sharedMaterial = Paint(k); g.transform.SetParent(p, false); return g; }
            static readonly Dictionary<Color, Material> paints = new(); static Material Paint(Color k) { if (!paints.TryGetValue(k, out var m) || m == null) paints[k] = m = new Material(Shader.Find("KSP/Diffuse")) { color = k }; return m; }
            static GameObject Stool(Transform p) { var g = new GameObject("crewStool"); g.transform.SetParent(p, false); void B(Color k, Vector3 s, Vector3 a) { var b = Box(k, g.transform); b.transform.localScale = s; b.transform.localPosition = a; } var y = new Color(.85f, .55f, .08f); var d = new Color(.06f, .06f, .06f); B(y, new Vector3(.44f, .10f, .30f), new Vector3(0, .95f, 0)); B(d, new Vector3(.03f, .9f, .26f), new Vector3(-.18f, .45f, 0)); B(d, new Vector3(.03f, .9f, .26f), new Vector3(.18f, .45f, 0)); B(y, new Vector3(.34f, .05f, .10f), new Vector3(0, .45f, -.14f)); g.SetActive(false); return g; }
        }

        // ---------------- the body: the game's own slim-suit kerbal, moved by two-bone reaches
        internal class Rig
        {
            public readonly GameObject root; public string Note = ""; readonly Dictionary<string, Transform> b = new(); readonly Dictionary<string, (Vector3 p, Quaternion q)> rest = new(); readonly Dictionary<string, Vector3> J = new();
            public Vector3 Hip => J["bn_spA01"]; public float Sole => J["bn_l_foot01"].y - .093f; public GameObject headGear;
            public Rig(bool her, string suitPath = "ELEUniforms/Suits/crewSuit", string kind = "Crew", string bumpPath = "ELEUniforms/Suits/crewSuit_NRM", string gearTex = null, bool bare = false)
            {
                var info = PartLoader.getPartInfoByName(her ? "kerbalEVASlimSuitFemale" : "kerbalEVASlimSuit") ?? PartLoader.getPartInfoByName("kerbalEVASlimSuit") ?? PartLoader.getPartInfoByName("kerbalEVA"); var src = info.partPrefab.transform; root = new GameObject("loaderHand");
                var skins = src.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh != null && Keep(r.transform, src)).ToList(); var tops = new HashSet<Transform>(); Transform Top(Transform x) { while (x.parent != null && x.parent != src) x = x.parent; return x; }
                var map = new Dictionary<Transform, Transform>(); Transform Twin(Transform x) { if (x == src || x == null) return root.transform; if (map.TryGetValue(x, out var y)) return y; var g = new GameObject(x.name).transform; g.SetParent(Twin(x.parent), false); g.localPosition = x.localPosition; g.localRotation = x.localRotation; g.localScale = x.localScale; return map[x] = g; }
                var suit = GameDatabase.Instance.GetTexture(suitPath, false); var bump = GameDatabase.Instance.GetTexture(bumpPath, true); var head = GameDatabase.Instance.GetModel("ELEUniforms/Gear/" + kind + "Head"); var vest = GameDatabase.Instance.GetModel("ELEUniforms/Gear/" + kind + "Vest"); bool gear = head != null && vest != null; if (bare) { if (head != null) UnityEngine.Object.Destroy(head); if (vest != null) UnityEngine.Object.Destroy(vest); head = vest = null; gear = false; }
                foreach (var s in skins)
                {
                    if ((gear || bare) && s.name.EndsWith("pCube1")) continue; var r = Twin(s.transform).gameObject.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = s.sharedMesh; r.bones = s.bones.Select(Twin).ToArray(); r.rootBone = s.rootBone != null ? Twin(s.rootBone) : null; r.localBounds = s.localBounds; r.sharedMaterials = s.sharedMaterials; r.quality = SkinQuality.Bone2; r.updateWhenOffscreen = false;
                    if (s.name.EndsWith("body01") && suit != null) { var m = r.material; m.mainTexture = suit; m.mainTextureScale = new Vector2(1, -1); if (bump != null && m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", bump); m.SetTextureScale("_BumpMap", new Vector2(1, -1)); } }
                }
                var all = root.GetComponentsInChildren<Transform>(true).Where(x => x.name.StartsWith("bn_") || x.name.StartsWith("be_")).ToList(); Transform F(string n) => all.Where(x => x.name == n && !Under(x, "jetpack")).OrderByDescending(x => Depth(x)).FirstOrDefault();
                foreach (var n in new[] { "bn_spA01", "bn_spB01", "bn_neck01", "bn_l_hip01", "bn_l_knee_a01", "bn_l_foot01", "bn_r_hip01", "bn_r_knee_a01", "bn_r_foot01", "bn_l_elbow_a01", "bn_r_elbow_a01", "bn_l_mid_a01", "bn_r_mid_a01" }) { var x = F(n) ?? throw new Exception("no bone " + n); b[n] = x; }
                foreach (var s in "lr") { var x = b[$"bn_{s}_elbow_a01"].parent; b[$"arm_{s}"] = x; }
                foreach (var k in b) { rest[k.Key] = (root.transform.InverseTransformPoint(k.Value.position), Quaternion.Inverse(root.transform.rotation) * k.Value.rotation); J[k.Key] = rest[k.Key].p; }
                headGear = head; var gt = gearTex == null ? null : GameDatabase.Instance.GetTexture(gearTex, false); if (gear && gt != null) foreach (var g in new[] { head, vest }) foreach (var r in g.GetComponentsInChildren<Renderer>(true)) if (r.name != "Lens") r.material.mainTexture = gt;
                if (gear) { Put(head, F("bn_headPivot_b01") ?? b["bn_neck01"], new Vector3(0, .24318f, .00029f), Quaternion.LookRotation(Vector3.right, new Vector3(0, .78228f, -.62293f))); Put(vest, F("bn_spc01") ?? b["bn_spB01"], new Vector3(0, .01702f, -.03328f), Quaternion.LookRotation(Vector3.right, Vector3.back)); }
                Note = $"{skins.Count} skins, gear {gear}, suit {suit != null}, shoulder {J["arm_l"].x:0.000},{J["arm_l"].y:0.000}";
            }
            static int Depth(Transform t) { int n = 0; while (t != null) { n++; t = t.parent; } return n; }
            static bool Under(Transform t, string s) { while (t != null) { if (t.name.ToLower().Contains(s)) return true; t = t.parent; } return false; }
            static bool Keep(Transform t, Transform top) { for (var x = t; x != null && x != top; x = x.parent) { var n = x.name.ToLower(); if (n.Contains("jetpack") || n.Contains("helmet") || n.Contains("visor") || n.Contains("parachute") || n.Contains("backpack") || n.Contains("flare") || n.Contains("neckring") || n.Contains("cargo") || n.Contains("storage")) return false; } return true; }
            static void Put(GameObject g, Transform bone, Vector3 at, Quaternion turn) { g.SetActive(true); g.transform.SetParent(bone, false); var q = Quaternion.Inverse(turn); g.transform.localRotation = q; g.transform.localPosition = q * -at; foreach (var c in g.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c); foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { r.gameObject.layer = 0; if (r.name == "Lens") r.enabled = false; } }
            void Set(string n, Vector3 pivot, Quaternion turn, Vector3 to) { var (p, q) = rest[n]; var x = b[n]; x.position = root.transform.TransformPoint(to + turn * (p - pivot)); x.rotation = root.transform.rotation * (turn * q); }
            /// <summary>Any pose: where the hips, hands and soles are in the world, and which way the body faces.</summary>
            public void Body(Vector3 hip, Quaternion rot, Vector3 lh, Vector3 rh, Vector3 lf, Vector3 rf, float lean, float look)
            {
                root.transform.rotation = rot; root.transform.position = hip - rot * J["bn_spA01"]; Vector3 In(Vector3 v) => Quaternion.Inverse(rot) * (v - root.transform.position); var id = Quaternion.identity;
                var pe = J["bn_spA01"]; Set("bn_spA01", pe, id, pe); var sp = J["bn_spB01"]; var tor = Quaternion.AngleAxis(lean, Vector3.right); Set("bn_spB01", sp, tor, sp); var nk = J["bn_neck01"]; Set("bn_neck01", nk, tor * Quaternion.AngleAxis(-look, Vector3.right), sp + tor * (nk - sp));
                for (int i = 0; i < 2; i++)
                {
                    string s = i == 0 ? "l" : "r"; float sg = i == 0 ? -1 : 1; Vector3 a = J["arm_" + s], e = J[$"bn_{s}_elbow_a01"], w = J[$"bn_{s}_mid_a01"], A = sp + tor * (a - sp);
                    Limb(a, e, w, A, In(i == 0 ? lh : rh), new Vector3(sg * .6f, -.6f, -.5f), out var q1, out var E, out var q2); Set("arm_" + s, a, q1, A); Set($"bn_{s}_elbow_a01", e, q2, E);
                    Vector3 h = J[$"bn_{s}_hip01"], k = J[$"bn_{s}_knee_a01"], f = J[$"bn_{s}_foot01"]; Limb(h, k, f, h, In(i == 0 ? lf : rf) + new Vector3(0, .093f, 0), new Vector3(sg * .1f, .35f, 1f), out q1, out E, out q2); Set($"bn_{s}_hip01", h, q1, h); Set($"bn_{s}_knee_a01", k, q2, E); Set($"bn_{s}_foot01", f, id, E + q2 * (f - k));
                }
            }
            public void Pose(Vector3 foot, Quaternion rot, Vector3? lh, Vector3? rh, float walk, float amp, bool air, float lean, float look)
            {
                float sole = -(J["bn_l_foot01"].y - .093f); root.transform.SetPositionAndRotation(foot + rot * Vector3.up * sole, rot); Vector3 In(Vector3 v) => root.transform.InverseTransformPoint(v);
                var id = Quaternion.identity; var pe = J["bn_spA01"]; Set("bn_spA01", pe, id, pe); var sp = J["bn_spB01"]; var tor = Quaternion.AngleAxis(lean, Vector3.right); Set("bn_spB01", sp, tor, sp); var nk = J["bn_neck01"]; Set("bn_neck01", nk, tor * Quaternion.AngleAxis(-look, Vector3.right), sp + tor * (nk - sp));
                for (int i = 0; i < 2; i++)
                {
                    string s = i == 0 ? "l" : "r"; float sg = i == 0 ? -1 : 1, ph = walk + i * Mathf.PI; var want = i == 0 ? lh : rh;
                    Vector3 a = J["arm_" + s], e = J[$"bn_{s}_elbow_a01"], w = J[$"bn_{s}_mid_a01"], A = sp + tor * (a - sp); var C = air && want == null ? new Vector3(sg * .33f, .16f, .05f) : want != null ? In(want.Value) : new Vector3(sg * .17f, -.13f, .05f - .11f * Mathf.Cos(ph) * amp); Limb(a, e, w, A, C, new Vector3(sg * .6f, -.6f, -.5f), out var q1, out var E, out var q2); Set("arm_" + s, a, q1, A); Set($"bn_{s}_elbow_a01", e, q2, E);
                    Vector3 h = J[$"bn_{s}_hip01"], k = J[$"bn_{s}_knee_a01"], f = J[$"bn_{s}_foot01"]; float dz = air ? (i == 0 ? .05f : -.03f) : Mathf.Cos(ph) * .075f * amp, dy = air ? .04f : Mathf.Max(0, -Mathf.Sin(ph)) * .055f * amp; var T = f + new Vector3(0, dy, dz); Limb(h, k, f, h, T, Vector3.forward, out q1, out E, out q2); Set($"bn_{s}_hip01", h, q1, h); Set($"bn_{s}_knee_a01", k, q2, E); Set($"bn_{s}_foot01", f, id, E + q2 * (f - k));
                }
            }
            // ---------------- infantry: the whole body from one stance, with the torso and head turned freely
            static Quaternion Q(Vector3 a) => Quaternion.AngleAxis(-a.z, Vector3.up) * Quaternion.AngleAxis(-a.x, Vector3.right) * Quaternion.AngleAxis(-a.y, Vector3.forward);
            static Vector3 C(Vector3 v) => new Vector3(v.x, v.z, v.y);
            /// <summary>From the gear's space to the body's.</summary>
            public Vector3 Shift => J["bn_r_hip01"] - new Vector3(.064f, -.061f, -.028f);
            /// <summary>Fixes a piece of gear, modelled round the resting body, to one bone. Only before the first pose.</summary>
            public void Wear(GameObject g, string bone) { var t = g.transform; t.SetParent(root.transform, false); t.localPosition = Shift; t.localRotation = Quaternion.identity; t.SetParent(b[bone], true); }
            public Vector3 At(string bone) => b[bone].position;
            public void Take(Stance s, Transform gun)
            {
                var sh = Shift; Vector3 P(Vector3 v) => C(v) + sh; (Quaternion q, Vector3 t) About(Vector3 pivot, Vector3 a, (Quaternion q, Vector3 t) on) { var r = Q(a); return (on.q * r, on.q * (P(pivot) - r * P(pivot)) + on.t); }
                var pel = About(new Vector3(0, -.03f, -.05f), s.pel, (Quaternion.identity, C(s.off))); var che = About(new Vector3(0, -.033f, -.022f), s.chest, pel); var hea = About(new Vector3(0, -.045f, .125f), s.head, che);
                var pe = J["bn_spA01"]; Set("bn_spA01", pe, pel.q, pel.q * pe + pel.t); var sp = J["bn_spB01"]; Set("bn_spB01", sp, che.q, che.q * sp + che.t); var nk = J["bn_neck01"]; Set("bn_neck01", nk, hea.q, hea.q * nk + hea.t);
                var gq = Q(s.ga); var gt = P(s.gp); if (gun != null) { gun.position = root.transform.TransformPoint(gt); gun.rotation = root.transform.rotation * gq; } Vector3 rh = gt + gq * C(new Vector3(0, -.005f, s.gripZ)), lh = Vector3.Lerp(gt + gq * C(new Vector3(0, s.foreY, s.foreZ)), P(s.wave), s.free);
                for (int i = 0; i < 2; i++)
                {
                    string n = i == 0 ? "l" : "r"; float sg = i == 0 ? -1 : 1; Vector3 a = J["arm_" + n], e = J[$"bn_{n}_elbow_a01"], w = J[$"bn_{n}_mid_a01"], A = che.q * a + che.t; Limb(a, e, w, A, i == 0 ? lh : rh, C(i == 0 ? s.el : s.er), out var q1, out var E, out var q2); Set("arm_" + n, a, q1, A); Set($"bn_{n}_elbow_a01", e, q2, E);
                    Vector3 h = J[$"bn_{n}_hip01"], k = J[$"bn_{n}_knee_a01"], f = J[$"bn_{n}_foot01"], H = pel.q * h + pel.t, F = P(i == 0 ? s.fl : s.fr) + f - P(new Vector3(sg * .078f, -.038f, -.190f)); Limb(h, k, f, H, F, C(i == 0 ? s.kl : s.kr), out q1, out E, out q2); Set($"bn_{n}_hip01", h, q1, H); Set($"bn_{n}_knee_a01", k, q2, E); Set($"bn_{n}_foot01", f, Q(new Vector3(i == 0 ? s.tl : s.tr, 0, -sg * 8)), E + q2 * (f - k));
                }
            }
            static void Limb(Vector3 a, Vector3 b, Vector3 c, Vector3 A, Vector3 C, Vector3 pole, out Quaternion q1, out Vector3 E, out Quaternion q2)
            {
                float l1 = (b - a).magnitude, l2 = (c - b).magnitude; var d = C - A; float n = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + .01f, (l1 + l2) * .995f); var u = d.sqrMagnitude < 1e-8f ? Vector3.down : d.normalized; float x = (l1 * l1 - l2 * l2 + n * n) / (2 * n), h = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x)); var p = Vector3.ProjectOnPlane(pole, u).normalized; E = A + u * x + p * h; q1 = Quaternion.FromToRotation(b - a, E - A); q2 = Quaternion.FromToRotation(c - b, A + u * n - E);
            }
        }
    }
}
