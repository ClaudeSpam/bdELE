using System.Collections.Generic; using System.Globalization; using System.Linq; using UnityEngine;
namespace ELESupercarrier
{
    /// <summary>
    /// The people on deck. Shapes without weight or colliders that walk, signal and work, driven by what the machinery really does.
    /// Poses come from the config: name:lean,left arm forward,left arm out,right arm forward,right arm out,arm swing,leg swing,swings a second.
    /// </summary>
    public class ModuleELEDeckHands : PartModule
    {
        [KSPField] public string model = "ELESupercarrier/Parts/CarCrew", hands = "", poses = ""; [KSPField] public float lane = 12.4f, see = 260f;
        [KSPField(isPersistant = true, guiActive = true, guiName = "Crew on deck"), UI_Toggle(disabledText = "Below", enabledText = "On deck", scene = UI_Scene.Flight)] public bool show = true;
        class Pose { public float lean, lf, lo, rf, ro, arm, leg, rate; }
        class Hand { public string role; public int index; public Vector3 home, at; public float face, homeFace, phase; public GameObject g; public Transform body, armL, armR, legL, legR; public Pose now = new(), want; public readonly List<Vector3> way = new(); public Vector3 goal; public bool run; }
        readonly List<Hand> all = new(); readonly Dictionary<string, Pose> pose = new(); ModuleELECatapult[] cats; ModuleELEDeckLift[] lifts; ModuleELEArrestor wires; ModuleELELandingAid aid; ModuleELEDeckCrew crew; ModuleELECarrierGear gear; ModuleELEFlightDeck deck; float next; bool seen;
        static float F(string s) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : 0;
        static readonly Dictionary<string, Color> vest = new() { ["cat"] = new Color(1f, .82f, .12f), ["lift"] = new Color(.25f, .45f, 1f), ["fuel"] = new Color(.62f, .25f, .85f), ["arms"] = new Color(.95f, .18f, .14f), ["wire"] = new Color(.2f, .75f, .3f), ["lso"] = new Color(1f, 1f, 1f) };

        public override void OnStart(StartState s)
        {
            if (!HighLogic.LoadedSceneIsFlight) return;
            foreach (var q in poses.Split('|').Select(p => p.Split(':')).Where(p => p.Length == 2)) { var v = q[1].Split(',').Select(F).ToArray(); if (v.Length > 7) pose[q[0].Trim()] = new Pose { lean = v[0], lf = v[1], lo = v[2], rf = v[3], ro = v[4], arm = v[5], leg = v[6], rate = v[7] }; }
            deck = part.FindModuleImplementing<ModuleELEFlightDeck>(); cats = part.FindModulesImplementing<ModuleELECatapult>().ToArray(); lifts = part.FindModulesImplementing<ModuleELEDeckLift>().ToArray(); wires = part.FindModuleImplementing<ModuleELEArrestor>(); aid = part.FindModuleImplementing<ModuleELELandingAid>(); crew = part.FindModuleImplementing<ModuleELEDeckCrew>(); gear = part.FindModuleImplementing<ModuleELECarrierGear>();
            foreach (var q in hands.Split('|').Select(p => p.Split(',')).Where(p => p.Length > 4))      // role,index,x,y,heading
            {
                var g = GameDatabase.Instance.GetModel(model); if (g == null) { Debug.LogWarning("[ELE carrier]: no crew model " + model); return; }
                var h = new Hand { role = q[0].Trim(), index = (int)F(q[1]), home = new Vector3(F(q[2]), F(q[3])), homeFace = F(q[4]), g = g, phase = all.Count * 1.7f, want = P("Stand") }; h.at = h.goal = h.home; h.face = h.homeFace;
                foreach (var c in g.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c); g.name = "deckhand"; g.transform.SetParent(part.transform, false); g.SetActive(false);
                Transform Find(string n) => g.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == n); h.body = Find("body"); h.armL = Find("armL"); h.armR = Find("armR"); h.legL = Find("legL"); h.legR = Find("legR");
                if (vest.TryGetValue(h.role, out var col)) foreach (var r in g.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("vest")) r.material.SetColor("_Color", col);
                all.Add(h);
            }
        }
        void OnDestroy() { foreach (var h in all) if (h.g != null) Destroy(h.g); }
        Pose P(string n) => pose.TryGetValue(n, out var p) ? p : new Pose();

        /// <summary>Along the open lane beside the landing strip, so nobody walks through the island or an open lift.</summary>
        void Go(Hand h, Vector3 to, bool run)
        {
            if ((to - h.goal).sqrMagnitude < 1f) return; h.goal = to; h.run = run; h.way.Clear(); var round = gear != null && (to - h.at).sqrMagnitude > 16f && Mathf.Abs(to.x) < 24f ? gear.Way(h.at, to, .5f, .5f, crew != null && (h.role == "fuel" || h.role == "arms") ? crew.current : null) : null; if (round != null) { h.way.AddRange(round); return; } if (Mathf.Abs(to.y - h.at.y) > 6f && to.x > 0 && h.at.x > 0) { h.way.Add(new Vector3(lane, h.at.y)); h.way.Add(new Vector3(lane, to.y)); } h.way.Add(to);
        }
        /// <summary>What everybody should be doing, four times a second.</summary>
        void Orders()
        {
            foreach (var h in all)
            {
                string p = "Stand"; Vector3 to = h.home; bool run = false; float face = h.homeFace;
                switch (h.role)
                {
                    case "cat": if (h.index < cats.Length) { var c = cats[h.index]; p = c.state == ModuleELECatapult.Do.Pull ? "Come" : c.state == ModuleELECatapult.Do.Go ? "Launch" : c.Tense ? "Tension" : c.state == ModuleELECatapult.Do.Ready ? "Hold" : "Stand"; if (c.state == ModuleELECatapult.Do.Go) face = 0; } break;
                    case "lift": if (h.index < lifts.Length && lifts[h.index].Speed != 0) p = "Halt"; break;
                    case "fuel": case "arms":
                        var g = crew != null ? crew.current : null; if (g != null && g.Alive) { var at = deck.Local(g.v.CoM); if (at.z > -2f && at.z < 8f) { float side = h.role == "fuel" ? 1 : -1; to = new Vector3(at.x + side * 2.4f, at.y + (h.index == 0 ? 1.6f : -1.8f)); run = true; p = "Work"; face = side > 0 ? 270 : 90; } } break;
                    case "wire": if (wires != null && wires.Busy) { var t = wires.Tip + wires.Along * 9f; to = new Vector3(t.x + (h.index == 0 ? 6f : 7.5f), t.y + h.index * 3f); run = true; p = "Come"; face = 200; } break;
                    case "lso": if (aid != null && Time.time - aid.Seen < 1f && aid.Dist < 3000f) { p = Blocked() ? "WaveOff" : aid.High > .8f ? "High" : aid.High < -.6f ? "Low" : "Level"; } break;
                }
                Go(h, to, run); h.want = h.way.Count > 0 ? P(h.run ? "Run" : "Walk") : P(p); if (h.way.Count == 0) h.face = Mathf.MoveTowardsAngle(h.face, face, 60f);
            }
        }
        /// <summary>Is a craft standing on the wires?</summary>
        bool Blocked() { foreach (var g in deck.guests) if (!g.ignore && g.Alive && g.joint != null) { var p = deck.Local(g.v.CoM); if (p.y < -55f && p.y > -95f && p.x < 6f && p.x > -13f) return true; } return false; }

        void LateUpdate()
        {
            if (all.Count == 0 || FlightCamera.fetch == null) return; bool can = show && vessel != null && !vessel.packed && deck != null && part.State != PartStates.DEAD;
            if (Time.time > next) { next = Time.time + .25f; seen = can && (part.transform.InverseTransformPoint(FlightCamera.fetch.transform.position) is Vector3 c) && Mathf.Max(0, Mathf.Abs(c.y) - 100f) + Mathf.Abs(c.x) + Mathf.Abs(c.z) < see; foreach (var h in all) if (h.g.activeSelf != seen) h.g.SetActive(seen); if (seen) Orders(); }
            if (!seen) return; float dt = Time.deltaTime, k = 1 - Mathf.Exp(-9f * dt);
            for (int i = 0; i < all.Count; i++)
            {
                var h = all[i];
                if (h.way.Count > 0) { var d = h.way[0] - h.at; float step = (h.run ? 3.2f : 1.5f) * dt; if (d.magnitude <= step) { h.at = h.way[0]; h.way.RemoveAt(0); } else { h.at += d.normalized * step; h.face = Mathf.MoveTowardsAngle(h.face, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 400f * dt); } }
                var a = h.now; var b = h.want; a.lean += (b.lean - a.lean) * k; a.lf += (b.lf - a.lf) * k; a.lo += (b.lo - a.lo) * k; a.rf += (b.rf - a.rf) * k; a.ro += (b.ro - a.ro) * k; a.arm += (b.arm - a.arm) * k; a.leg += (b.leg - a.leg) * k; a.rate += (b.rate - a.rate) * k;
                h.phase += a.rate * 2 * Mathf.PI * dt; float s = Mathf.Sin(h.phase); var f = h.face * Mathf.Deg2Rad;
                h.g.transform.localPosition = new Vector3(h.at.x, h.at.y, 0); h.g.transform.localRotation = Quaternion.LookRotation(new Vector3(Mathf.Sin(f), Mathf.Cos(f), 0), Vector3.back);
                if (h.body) h.body.localRotation = Quaternion.Euler(a.lean, 0, 0); if (h.legL) h.legL.localRotation = Quaternion.Euler(-a.leg * s, 0, 0); if (h.legR) h.legR.localRotation = Quaternion.Euler(a.leg * s, 0, 0);
                bool walk = a.leg > 5f; Arm(h.armL, a.lf + (walk ? -1 : 1) * a.arm * s, -a.lo); Arm(h.armR, a.rf + a.arm * s, a.ro);
            }
        }
        static void Arm(Transform t, float forward, float side) { if (t) t.localRotation = Quaternion.AngleAxis(side, Vector3.forward) * Quaternion.AngleAxis(-forward, Vector3.right); }
    }
}
