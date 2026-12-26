using System;
using System.Collections.Generic;
using System.Linq;
using BDArmory.Damage;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// A parked aeroplane gets everything at once, against the clock: wheel chocks, repairs, fuel and weapons. The two repairers come with the first service truck that arrives;
    /// they walk to each damaged part, kneel and mend it. The best time of every type is kept.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class Turnaround : MonoBehaviour
    {
        public class Turn { public Vessel v; public float start, end = -1, called; public bool fuel, arms, crewDone; public Crew crew; public string Clock => $"{(int)(T / 60)}:{(int)T % 60:00}"; public float T => (end > 0 ? end : Time.time) - start; }
        public static readonly List<Turn> Turns = new(); static readonly Dictionary<string, float> best = new(); static Rect rect = new(Screen.width - 330, 90, 300, 150);
        static string File => System.IO.Path.Combine(KSPUtil.ApplicationRootPath, "GameData/BDArmoryAvionics/PluginData/Pilot/turnarounds.cfg");
        void Awake() { Turns.Clear(); GroundControl.Clear(); try { var n = System.IO.File.Exists(File) ? ConfigNode.Load(File) : null; if (n != null) foreach (var t in n.GetNodes("TYPE")) if (float.TryParse(t.GetValue("time"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float x)) best[t.GetValue("name")] = x; } catch (Exception e) { Debug.LogWarning("[ELE Turnaround] " + e.Message); } }
        void OnDestroy() { foreach (var t in Turns) t.crew?.Away(); Turns.Clear(); }
        static void Keep() { try { System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(File)); var n = new ConfigNode(); foreach (var k in best) { var t = n.AddNode("TYPE"); t.AddValue("name", k.Key); t.AddValue("time", k.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)); } n.Save(File); } catch (Exception e) { Debug.LogWarning("[ELE Turnaround] " + e.Message); } }
        public static bool Working(Vessel v) => Turns.Any(t => t.v == v && t.end < 0);
        public static void Arrived(Vessel v) { if (PilotSettings.QuickTurn) Begin(v); }
        public static void Begin(Vessel v) { if (v == null || Working(v)) return; Turns.RemoveAll(t => t.v == v); Turns.Add(new Turn { v = v, start = Time.time }); Debug.Log($"[ELE Turnaround] {v.vesselName}: start"); }

        static bool Truck(Vessel q) => q.FindPartModuleImplementing<ModuleELELoader>() != null || q.FindPartModuleImplementing<ModuleELEFueler>() != null;
        void Update()
        {
            foreach (var t in Turns.ToList())
            {
                if (t.v == null || !t.v.loaded || t.v.state == Vessel.State.DEAD) { t.crew?.Away(); Turns.Remove(t); continue; } if (t.v.packed) continue; if (t.end > 0) { if (Time.time - t.end > 20) Turns.Remove(t); continue; }
                if (!t.v.LandedOrSplashed || t.v.srfSpeed > 2 || t.T > 1500) { t.crew?.Away(); Turns.Remove(t); continue; }
                if (Time.time > t.called) { t.called = Time.time + 6; GroundCrewDuty.Call(t.v, false); }
                var runs = GroundCrewDuty.Runs.Where(r => r.client == t.v && r.step < 2).ToList(); t.arms = !runs.Any(r => r.loader != null); t.fuel = !runs.Any(r => r.fueler != null);
                if (t.crew == null && !t.crewDone) { var near = FlightGlobals.VesselsLoaded.FirstOrDefault(q => q != null && q != t.v && q.LandedOrSplashed && !q.packed && q.srfSpeed < .3 && Truck(q) && (q.CoM - t.v.CoM).magnitude < 45); if (near != null) try { t.crew = new Crew(t.v, near); } catch (Exception e) { Debug.Log("[ELE Turnaround] no crew: " + e.Message); t.crewDone = true; } else if (t.T > 25 && runs.Count == 0) t.crewDone = true; }
                if (t.crew != null && t.crew.Tick(t.arms && t.fuel)) { t.crew.Away(); t.crew = null; t.crewDone = true; }
                if (t.crewDone && t.arms && t.fuel && t.T > 12) { t.end = Time.time; if (t.T > 20) { string n = t.v.vesselName; bool record = !best.TryGetValue(n, out float b) || t.T < b; if (record) { best[n] = t.T; Keep(); } ScreenMessages.PostScreenMessage($"{n} is ready: {t.Clock}{(record ? ", a new best" : $", best {(int)(b / 60)}:{(int)b % 60:00}")}", 6, ScreenMessageStyle.UPPER_CENTER); } Debug.Log($"[ELE Turnaround] {t.v.vesselName}: ready after {t.T:0} s"); }
            }
        }
        void OnGUI()
        {
            var l = Turns.Where(t => t.v != null && (t.end < 0 || Time.time - t.end < 15) && t.T > 2 && (t.v.CoM - FlightGlobals.ActiveVessel.CoM).magnitude < 600).ToList(); if (l.Count == 0 || !BDArmory.UI.BDArmorySetup.GAME_UI_ENABLED || MapView.MapIsEnabled) return; rect.height = 30 + l.Count * 62; rect = AvionicsCore.DrawWindow(71730397, rect, id =>
            {
                float y = 24; foreach (var t in l) { GUI.Label(new Rect(8, y, 200, 18), t.v.vesselName, ELETheme.Body); GUI.Label(new Rect(210, y, 80, 18), t.Clock, ELETheme.Value); y += 19; string S(bool d) => d ? "done" : "working"; GUI.Label(new Rect(8, y, 290, 16), $"Fuel {S(t.fuel)}    Weapons {S(t.arms)}    Repairs {(t.crew != null ? "working" : t.crewDone ? "done" : "waiting")}", ELETheme.Small); y += 17; GUI.Label(new Rect(8, y, 290, 16), t.end > 0 ? "Ready to go" : t.crew?.note ?? "Trucks are on their way", ELETheme.Small); y += 24; }
                GUI.DragWindow();
            }, "Turnaround", ELETheme.Skin);
        }

        /// <summary>Two kerbals with a job list. Each takes the nearest open job; if one is hurt the other goes on.</summary>
        public class Crew
        {
            class Task { public Part part; public Vector3 at; public string name; public float need, did; public Hand by; public Func<float, bool> work; public Action end; }
            class Hand { public LoaderCrew.Rig rig; public CrewBrain brain; public Vector3 at; public float yaw, walk, side = 1, kneel; public Task task; public bool gone; }
            readonly Vessel v, truck; readonly Transform P; readonly GameObject root; readonly List<Task> tasks = new(); readonly List<Hand> hands = new(); readonly List<GameObject> chocks = new(); float last = Time.time, scan; bool closing; public string note = "Crew on the way"; Vector3 Up => v.upAxis;
            readonly Light arc; static Material yellow;
            public Crew(Vessel v, Vessel truck)
            {
                this.v = v; this.truck = truck; P = v.rootPart.transform; root = new GameObject("turnCrew"); root.transform.SetParent(P, false); string team = ModuleELEFueler.Team(v); Vector3 from = Floor(Vector3.MoveTowards(truck.CoM, v.CoM, 2.6f));
                for (int i = 0; i < 2; i++) { var h = new Hand { rig = new LoaderCrew.Rig(i == 1) }; h.rig.root.transform.SetParent(root.transform, false); var w = Floor(from + Vector3.Cross(Up, (Vector3)(v.CoM - truck.CoM)).normalized * (i * .7f - .35f)); h.at = P.InverseTransformPoint(w); h.brain = new CrewBrain(P, team, w); hands.Add(h); }
                arc = new GameObject("arc").AddComponent<Light>(); arc.transform.SetParent(root.transform, false); arc.range = 5; arc.color = new Color(.65f, .8f, 1); arc.intensity = 0;
                foreach (var w in v.FindPartModulesImplementing<ModuleWheelBase>().Where(q => q.wheelType == WheelType.MOTORIZED || q.part.FindModuleImplementing<ModuleWheels.ModuleWheelSteering>() == null).Take(4)) { var t = w.wheelColliderTransformName.Length > 0 ? w.part.FindModelTransform(w.wheelColliderTransformName) : null; var g = Floor(t != null ? t.position : w.part.transform.position); if (Chocked(g)) continue; Add(w.part, g, "Chocks in", 1.2f, null, () => Chock(g, w.radius)); }
                Scan();
            }
            bool Chocked(Vector3 g) => tasks.Any(t => (W(t.at) - g).magnitude < .4f); Vector3 W(Vector3 l) => P.TransformPoint(l);
            void Add(Part p, Vector3 at, string name, float need, Func<float, bool> work, Action end) => tasks.Add(new Task { part = p, at = P.InverseTransformPoint(at), name = name, need = need, work = work, end = end });
            void Chock(Vector3 g, float r)
            {
                if (yellow == null) yellow = new Material(Shader.Find("KSP/Diffuse")) { color = new Color(.9f, .7f, .05f) }; var f = Vector3.ProjectOnPlane(v.ReferenceTransform.up, Up).normalized; r = Mathf.Clamp(r, .15f, .8f);
                foreach (int s in new[] { 1, -1 }) { var c = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(c.GetComponent<Collider>()); c.transform.SetParent(root.transform, false); c.transform.position = g + f * (s * r * .85f) + Up * (r * .16f); c.transform.rotation = Quaternion.LookRotation(f, Up) * Quaternion.Euler(s * 24, 0, 0); c.transform.localScale = new Vector3(r * .8f, r * .32f, r * .42f); c.GetComponent<Renderer>().material = yellow; chocks.Add(c); }
            }
            /// <summary>Everything with a dent, a flat tyre or bent metal gets a job.</summary>
            void Scan()
            {
                scan = Time.time + 5; foreach (var p in v.parts)
                {
                    if (p == null || tasks.Any(t => t.part == p && t.name == "Repairing")) continue; var hp = p.FindModuleImplementing<HitpointTracker>(); float most = hp != null ? hp.GetMaxHitpoints() : 0; bool worn = hp != null && most > 0 && hp.Hitpoints < most * .97f && hp.Hitpoints > 0; var wheels = p.FindModulesImplementing<ModuleWheels.ModuleWheelDamage>(); bool flat = wheels.Any(q => q.isDamaged); if (!worn && !flat) continue;
                    float hurt = worn ? 1 - hp.Hitpoints / most : .2f; var body = p.transform.position; var side = Vector3.ProjectOnPlane(body - (Vector3)v.CoM, Up); if (side.magnitude < .5f) side = v.ReferenceTransform.right; if (Physics.Raycast(body + side.normalized * 14f, -side.normalized, out var h, 16f, 1 << 0) && h.collider.GetComponentInParent<Part>() == p) body = h.point; var g = Floor(body + side.normalized * .35f); float need = 6 + hurt * 24, start = hp != null ? hp.Hitpoints : 0;
                    Add(p, g, "Repairing", need, k => { if (hp != null && p != null) hp.Hitpoints = Mathf.Max(hp.Hitpoints, Mathf.Lerp(start, most, k)); return p != null; }, () => { foreach (var q in wheels) if (q != null && q.isDamaged) q.SetDamaged(false); });
                }
            }
            Vector3 Floor(Vector3 p) { float b = 1e9f; Vector3 at = p; foreach (var h in Physics.RaycastAll(p + Up * .8f, -Up, 14f, 1 << 0 | 1 << 15, QueryTriggerInteraction.Ignore)) { if (h.collider.gameObject.layer == 0 && h.collider.GetComponentInParent<Part>() != null || h.distance >= b) continue; b = h.distance; at = h.point; } return at; }
            Vector3 Steer(Hand h, Vector3 p, Vector3 dir, float far) { foreach (var x in new[] { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 120f, -120f }) { var d = Quaternion.AngleAxis(x * h.side, Up) * dir; bool hit = false; foreach (var c in Physics.SphereCastAll(p + Up * .42f, .15f, d, Mathf.Min(.6f, far), 1 << 0, QueryTriggerInteraction.Ignore)) if (c.distance > 0) { hit = true; break; } if (!hit) { if (x != 0) h.side = Mathf.Sign(x) * h.side; return d; } } return dir; }
            /// <summary>One frame. True when the crew is back in its truck.</summary>
            public bool Tick(bool othersDone)
            {
                float dt = Mathf.Min(Time.time - last, .05f); last = Time.time; if (root == null) return true; if (!closing && Time.time > scan) Scan(); var up = Up; bool spark = false;
                if (!closing && othersDone && tasks.All(t => t.did >= t.need) && hands.All(h => h.task == null && !h.brain.Alarm)) { closing = true; note = "Chocks away"; if (chocks.Count > 0) { var g = chocks[0].transform.position; Add(null, Floor(g), "Chocks away", 1.2f, null, () => { foreach (var c in chocks) Destroy(c); chocks.Clear(); }); } }
                foreach (var h in hands)
                {
                    if (h.gone) continue; var pos = W(h.at); float Heading(Vector3 d) { d = Vector3.ProjectOnPlane(d, up); return d.sqrMagnitude < 1e-6f ? h.yaw : Vector3.SignedAngle(Vector3.ProjectOnPlane(P.up, up), d, up); }
                    if (h.brain.Tick(dt, true, h.rig, ref pos, ref h.yaw, ref h.walk, up, Heading, (p, d, f) => Steer(h, p, d, f), Floor)) { h.at = P.InverseTransformPoint(pos); if (h.task != null) { h.task.by = null; h.task = null; } continue; }
                    if (h.task == null) { h.task = tasks.Where(t => t.did < t.need && t.by == null).OrderBy(t => (W(t.at) - pos).sqrMagnitude).FirstOrDefault(); if (h.task != null) h.task.by = h; }
                    Vector3 goal = h.task != null ? W(h.task.at) : closing && truck != null && tasks.All(t => t.did >= t.need) ? Floor(Vector3.MoveTowards(truck.CoM, pos, 1.6f)) : pos; var way = Vector3.ProjectOnPlane(goal - pos, up); float far = way.magnitude, go = 0; Vector3 face = Vector3.zero;
                    if (far > .45f) { var d = Steer(h, pos, way / far, far); go = Mathf.Min(2.1f * h.brain.Pace, far * 5); pos += d * Mathf.Min(go * dt, far); face = d; h.kneel = Mathf.MoveTowards(h.kneel, 0, dt * 3); }
                    else if (h.task != null)
                    {
                        var t = h.task; h.kneel = Mathf.MoveTowards(h.kneel, 1, dt * 2.5f); face = t.part != null ? t.part.transform.position - pos : way; note = t.name + (t.part != null && t.name == "Repairing" ? " " + t.part.partInfo.title : ""); if (h.kneel >= 1) { t.did += dt; if (t.name == "Repairing") { spark = true; arc.transform.position = pos + Vector3.ProjectOnPlane(face, up).normalized * .35f + up * .3f; } if (t.work != null && !t.work(Mathf.Clamp01(t.did / t.need))) t.did = t.need; if (t.did >= t.need) { t.end?.Invoke(); t.by = null; h.task = null; } }
                    }
                    else if (closing && tasks.All(t => t.did >= t.need)) { h.gone = true; h.rig.root.SetActive(false); h.brain.Gone(); continue; }
                    else h.kneel = Mathf.MoveTowards(h.kneel, 0, dt * 3);
                    var fl = Floor(pos); pos += up * Mathf.Clamp(Vector3.Dot(fl - pos, up), -3 * dt, 3 * dt); h.at = P.InverseTransformPoint(pos); h.brain.At = pos; h.yaw = Mathf.MoveTowardsAngle(h.yaw, Heading(face), 420 * dt); h.walk += go * dt / .38f * Mathf.PI * 2; var fwd = Quaternion.AngleAxis(h.yaw, up) * Vector3.ProjectOnPlane(P.up, up).normalized; var right = Vector3.Cross(up, fwd); var rot = Quaternion.LookRotation(fwd, up);
                    if (h.kneel > .3f) { float m = Mathf.Sin(Time.time * 7 + h.yaw) * .025f; var reach = pos + up * .26f + fwd * .3f; h.rig.Body(pos + up * Mathf.Lerp(.27f, .19f, h.kneel), rot, reach - right * .06f + up * m, reach + right * .06f - up * m, pos + fwd * .08f - right * .07f, pos - fwd * .14f + right * .07f, 22 * h.kneel, -10); } else h.rig.Pose(pos + up * (Mathf.Abs(Mathf.Sin(h.walk)) * .02f), rot, null, null, h.walk, Mathf.Clamp01(go / 1.1f) * 1.2f, false, go > .3f ? 10 : 2, 0);
                }
                arc.intensity = spark ? UnityEngine.Random.Range(.4f, 3.2f) : 0; return hands.All(h => h.gone);
            }
            public void Away() { foreach (var h in hands) h.brain.Gone(); if (root != null) Destroy(root); }
        }
    }
}
