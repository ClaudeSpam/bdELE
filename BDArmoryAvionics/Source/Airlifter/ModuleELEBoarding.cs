using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// The crew side of a one-seat cockpit: a pilot who can be seen through the canopy, climbing in and out by a ladder, and the ejection seat.
    /// The climb is acted by the same moving figure as the loading crew; the real EVA kerbal takes over at the foot of the ladder.
    /// </summary>
    public class ModuleELEBoarding : PartModule
    {
        [KSPField] public string canopyClip = "Canopy", stepsClip = "Steps", flapClip = "FuelDoor";
        // model coordinates: x right, y to the nose, z up
        [KSPField] public Vector3 skin, origin, seat, mastFoot, mastTop, edge, sill, railUp = Vector3.forward;
        [KSPField(isPersistant = true)] public bool seatGone;
        /// <summary>Set while the ejection system itself puts a kerbal outside, so the climb does not get in the way.</summary>
        public static bool Direct;
        const float Shown = 500f;           // metres: beyond this the pilot is not drawn

        ModuleAnimateGeneric canopy, steps; float next; LoaderCrew.Rig rig; ProtoCrewMember worn; string wornSuit; Transform chair, glass, lid; Vector3 chairAt; bool acting; Coroutine act; Renderer[] figure = new Renderer[0];
        static ModuleAnimateGeneric Clip(Part p, string n) => p.FindModulesImplementing<ModuleAnimateGeneric>().FirstOrDefault(a => a.animationName == n);
        /// <summary>Where the clip is going: open or on its way there.</summary>
        static bool Open(ModuleAnimateGeneric a) => a != null && !a.animSwitch;
        static void Set(ModuleAnimateGeneric a, bool open) { if (a != null && Open(a) != open) a.Toggle(); }
        public bool IsOpen => Open(canopy);
        public bool Acting => acting;
        public string Step { get; private set; } = "";
        public GameObject Figure => rig?.root;

        public override void OnStart(StartState state)
        {
            canopy = Clip(part, canopyClip); steps = Clip(part, stepsClip); chair = part.FindModelTransform("EjSeat"); if (chair != null) chairAt = chair.localPosition; lid = part.FindModelTransform("Canopy"); glass = part.FindModelTransform("CanGlass");
            if (glass != null)
            {   // tinted glass: half see-through, one gold sheet over the frame
                var sh = Shader.Find("KSP/Alpha/Translucent Specular") ?? Shader.Find("KSP/Alpha/Translucent"); var m = new Material(sh) { mainTexture = Texture2D.whiteTexture, color = new Color(.62f, .42f, .12f, .30f), renderQueue = 3000 }; if (m.HasProperty("_SpecColor")) m.SetColor("_SpecColor", new Color(1f, .9f, .6f)); if (m.HasProperty("_Shininess")) m.SetFloat("_Shininess", .8f);
                foreach (var r in glass.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = m;      // two sheets of 30 % make 51 %
            }
            if (seatGone) Bare();
            if (HighLogic.LoadedSceneIsFlight) { GameEvents.onCrewOnEva.Add(Out); GameEvents.onCrewBoardVessel.Add(In); }
        }
        void OnDestroy() { GameEvents.onCrewOnEva.Remove(Out); GameEvents.onCrewBoardVessel.Remove(In); Undress(); }
        void Bare() { if (chair != null) chair.gameObject.SetActive(false); if (lid != null) lid.gameObject.SetActive(false); }
        void Out(GameEvents.FromToAction<Part, Part> e) { if (e.from == part && vessel != null && vessel.LandedOrSplashed && !Direct) { Set(canopy, true); Set(steps, true); } }
        /// <summary>One switch for both.</summary>
        public void Both() { bool o = !IsOpen; if (o && vessel.srfSpeed > 3) { ScreenMessages.PostScreenMessage("Stop before opening the canopy", 3f, ScreenMessageStyle.UPPER_CENTER); return; } Set(canopy, o); Set(steps, o); }
        public void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed || Time.time < next) return; next = Time.time + .5f;
            if (vessel.srfSpeed > 5) { Set(canopy, false); Set(steps, false); }
        }
        /// <summary>Opens or shuts the fuel flap of an aircraft that has one.</summary>
        public static void Flap(Vessel v, bool open) { if (v == null) return; foreach (var m in v.FindPartModulesImplementing<ModuleELEBoarding>()) Set(Clip(m.part, m.flapClip), open); }

        // ---------------- the pilot seen from outside ----------------
        Vector3 L(Vector3 m) => new Vector3(m.x - origin.x, m.y - origin.y, -(m.z - origin.z));
        Vector3 W(Vector3 m) => part.transform.TransformPoint(L(m));
        Quaternion Face(float yaw) => part.transform.rotation * Quaternion.LookRotation(Vector3.up, Vector3.back) * Quaternion.AngleAxis(yaw, Vector3.up);
        bool Built => origin != Vector3.zero || seat != Vector3.zero;
        void Undress() { if (rig != null && rig.root != null) Destroy(rig.root); rig = null; worn = null; figure = new Renderer[0]; }
        bool Dress(ProtoCrewMember c)
        {
            if (rig != null && worn == c && wornSuit == c.SuitTexturePath) return true; Undress(); worn = c; wornSuit = c.SuitTexturePath;
            try
            {
                bool pilot = c.ComboId == null || !c.ComboId.StartsWith("ELE_crew"), ours = c.ComboId != null && c.ComboId.StartsWith("ELE_"); string k = pilot ? "Pilot" : "Crew";
                rig = new LoaderCrew.Rig(c.gender == ProtoCrewMember.Gender.Female, ours && !string.IsNullOrEmpty(c.SuitTexturePath) ? c.SuitTexturePath : "ELEUniforms/Suits/" + k.ToLower() + "Suit", k, "ELEUniforms/Suits/" + k.ToLower() + "Suit_NRM", ours && c.ComboId.Contains("Pact") ? "ELEFactions/Gear/" + k.ToLower() + "Gear" : null);
            }
            catch (System.Exception e) { Debug.LogWarning("[BDArmoryAvionics]: no pilot figure: " + e.Message); rig = null; return false; }
            rig.root.name = "cockpitPilot"; rig.root.transform.SetParent(part.transform, true); figure = rig.root.GetComponentsInChildren<Renderer>(true).Where(r => r.name != "Lens").ToArray(); Sit(); return true;
        }
        static readonly float[] Seated = { 0f, 0f };
        /// <summary>In the seat: hands on stick and throttle, feet on the pedals. up = how far the seat has gone up its rails.</summary>
        void Sit(float up = 0) { var d = railUp.normalized * up; Now(Seat(d)); }
        struct P { public Vector3 hip, lh, rh, lf, rf; public float yaw, lean, look; }
        P Seat(Vector3 d) => new P { hip = seat + new Vector3(0, -.06f, .085f) + d, lh = seat + new Vector3(-.20f, .16f, .16f) + d, rh = seat + new Vector3(.20f, .16f, .16f) + d, lf = seat + new Vector3(-.085f, .23f, -.10f) + d, rf = seat + new Vector3(.085f, .23f, -.10f) + d, lean = -8, look = 4 };
        void Now(P p) => rig?.Body(W(p.hip), Face(p.yaw), W(p.lh), W(p.rh), W(p.lf), W(p.rf), p.lean, p.look);
        static P Mix(P a, P b, float t) { t = Mathf.Clamp01(t); t = t * t * (3 - 2 * t); return new P { hip = Vector3.Lerp(a.hip, b.hip, t), lh = Vector3.Lerp(a.lh, b.lh, t), rh = Vector3.Lerp(a.rh, b.rh, t), lf = Vector3.Lerp(a.lf, b.lf, t), rf = Vector3.Lerp(a.rf, b.rf, t), yaw = Mathf.Lerp(a.yaw, b.yaw, t), lean = Mathf.Lerp(a.lean, b.lean, t), look = Mathf.Lerp(a.look, b.look, t) }; }

        void LateUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || !Built || part == null || vessel == null || FlightCamera.fetch == null) return;
            var c = part.protoModuleCrew.Count > 0 ? part.protoModuleCrew[0] : null; if (c == null && !acting) { if (rig != null) Undress(); return; }
            bool near = vessel.loaded && (FlightCamera.fetch.transform.position - part.transform.position).sqrMagnitude < Shown * Shown; if (c != null && near) Dress(c); if (rig == null) return;
            var cm = CameraManager.Instance; bool inside = cm != null && vessel.isActiveVessel && (cm.currentCameraMode == CameraManager.CameraMode.IVA || cm.currentCameraMode == CameraManager.CameraMode.Internal); bool show = near && !inside;
            foreach (var r in figure) if (r != null && r.enabled != show) r.enabled = show;
        }

        // ---------------- climbing in and out ----------------
        const float Hold = .17f;            // how far the body hangs off the mast
        float HipUp => rig.Hip.y - rig.Sole;
        P Stand(Vector3 floor, float yaw, float walk = 0, float amp = 0)
        {
            var q = Quaternion.AngleAxis(yaw, Vector3.forward); Vector3 F = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad), 0), R = new Vector3(F.y, -F.x, 0), U = Vector3.forward; float h = HipUp; Vector3 hip = floor + U * (h - .012f * amp);
            Vector3 Foot(float s, float ph) => floor + R * (s * .06f) + F * (Mathf.Cos(ph) * .075f * amp) + U * (Mathf.Max(0, -Mathf.Sin(ph)) * .055f * amp); Vector3 Hand(float s, float ph) => hip + R * (s * .17f) + U * .04f + F * (.04f - .10f * Mathf.Cos(ph) * amp);
            return new P { hip = hip, yaw = yaw, lf = Foot(-1, walk), rf = Foot(1, walk + Mathf.PI), lh = Hand(-1, walk), rh = Hand(1, walk + Mathf.PI), lean = 5 * amp, look = -4 };
        }
        /// <summary>On the mast, facing the aircraft: hands and feet go from hold to hold in turn while the body slides evenly.</summary>
        P Climb(float down)
        {
            Vector3 a = mastTop, b = mastFoot, d = b - a; float len = d.magnitude; d /= len; Vector3 at(float s) => a + d * Mathf.Clamp(s, -.05f, len - .02f); const float rung = .22f; float s0 = Mathf.Lerp(.16f, len - HipUp, down);
            float Go(float s, float off) { float u = (s + off) / (2 * rung), n = Mathf.Floor(u), f = Mathf.Clamp01((u - n - .55f) / .45f); f = f * f * (3 - 2 * f); return (n + f) * 2 * rung - off; } float Lift(float s, float off) { float u = (s + off) / (2 * rung); u -= Mathf.Floor(u); return u > .55f ? Mathf.Sin((u - .55f) / .45f * Mathf.PI) * .05f : 0; }
            Vector3 o = Vector3.left; Vector3 hip = at(s0) + o * Hold; float fs = s0 + HipUp - .09f, hs = s0 - .26f;
            return new P { hip = hip, yaw = 90, lf = at(Go(fs, 0)) + o * (.045f + Lift(fs, 0)) + Vector3.up * .055f, rf = at(Go(fs, rung)) + o * (.045f + Lift(fs, rung)) - Vector3.up * .055f, lh = at(Go(hs, rung)) + o * (.03f + Lift(hs, rung)) + Vector3.up * .03f, rh = at(Go(hs, 0)) + o * (.03f + Lift(hs, 0)) - Vector3.up * .03f, lean = 6, look = 10 };
        }
        const float T1 = 1.0f, T2 = 1.9f, T3 = 3.0f, T4 = 4.0f, T5 = 7.0f, T6 = 7.8f;
        /// <summary>The whole way from the seat (0) to the ground beside the ladder (T6 seconds). Run backwards it is the way in.</summary>
        P Way(float t)
        {
            var sit = Seat(Vector3.zero); Vector3 up = Vector3.forward, cushion = seat + new Vector3(0, .02f, .02f), outside = new Vector3(edge.x + .17f, edge.y, 0), ground = new Vector3(mastFoot.x - Hold - .06f, mastFoot.y, mastFoot.z); float Skin(Vector3 q) => skin.x + skin.y * q.x + skin.z * q.y; outside.z = Skin(outside);
            var stood = Stand(cushion, 0); stood.lh = new Vector3(sill.x, seat.y + .2f, sill.z + .03f); stood.rh = new Vector3(-sill.x, seat.y + .2f, sill.z + .03f);
            var turn = Stand(cushion + up * .02f, -60); turn.lh = new Vector3(sill.x, sill.y - .12f, sill.z + .03f); turn.rh = new Vector3(sill.x, sill.y + .12f, sill.z + .03f); var over = Stand(new Vector3(sill.x - .06f, sill.y, sill.z), -60); over.lf = turn.lf; over.rf = new Vector3(sill.x - .08f, sill.y + .05f, sill.z + .01f); over.hip = Vector3.Lerp(turn.hip, over.hip, .55f) + up * .06f; over.lh = new Vector3(sill.x, sill.y - .15f, sill.z + .02f); over.rh = over.hip + new Vector3(-.1f, .15f, .12f);
            if (t < T1) return Mix(sit, stood, t / T1);
            if (t < T2) { float u = (t - T1) / (T2 - T1); return u < .45f ? Mix(stood, turn, u / .45f) : Mix(turn, over, (u - .45f) / .55f); }
            Vector3 from = new Vector3(sill.x - .06f, sill.y, sill.z); if (t < T3)
            {   // a few steps across the skin to the edge
                float u = (t - T2) / (T3 - T2), k = Mathf.Clamp01(u * 3f), g = Mathf.Clamp01((u - .15f) / .85f); var at = Vector3.Lerp(from, outside, g); at.z = Mathf.Lerp(from.z, Skin(at), g * 6); var w = Stand(at, -60, g * 9f, Mathf.Clamp01(Mathf.Min(u, 1 - u) * 6)); return Mix(over, w, k);
            }
            var last = Stand(outside, -60); var top = Climb(0); if (t < T4)
            {   // turn round, kneel at the edge, one foot down to the first step
                float u = (t - T3) / (T4 - T3); var kneel = Stand(outside + new Vector3(-.03f, 0, 0), 90); kneel.hip -= up * .10f; kneel.lh = outside + new Vector3(.16f, .10f, .08f); kneel.rh = outside + new Vector3(.16f, -.10f, .08f); kneel.lean = 35; last.yaw = -60; var turned = Stand(outside, 90); turned.yaw = -270; last.yaw = -60;
                var spin = Stand(outside, Mathf.Lerp(-60, 90, Mathf.Clamp01(u / .4f)), u * 14, .5f); if (u < .4f) return Mix(last, spin, u / .1f); return u < .65f ? Mix(turned = Stand(outside, 90), kneel, (u - .4f) / .25f) : Mix(kneel, top, (u - .65f) / .35f);
            }
            if (t < T5) return Climb((t - T4) / (T5 - T4)); float v = (t - T5) / (T6 - T5); return Mix(Climb(1), Stand(ground, 90, v * 4, v < .9f ? .5f : 0), v * 1.6f);
        }

        bool Ready => Built && !seatGone && vessel != null && vessel.loaded && !vessel.packed && vessel.Landed && vessel.srfSpeed < 1.5f && canopy != null && steps != null;
        /// <summary>Starts the climb out. False when the normal KSP exit should be used instead.</summary>
        public bool ClimbOut(ProtoCrewMember c) { if (acting) return true; if (!Ready || !Dress(c)) return false; act = StartCoroutine(DoOut(c)); return true; }
        IEnumerator DoOut(ProtoCrewMember c)
        {
            acting = true; if (vessel.isActiveVessel && CameraManager.Instance != null && CameraManager.Instance.currentCameraMode != CameraManager.CameraMode.Flight) CameraManager.Instance.SetCameraFlight(); var wait = new WaitForEndOfFrame();
            Step = "opening"; Set(canopy, true); Set(steps, true); for (float t = 0; t < 8 && (canopy.animTime < .97f || steps.animTime < .97f); t += Time.deltaTime) yield return null;
            Step = "climbing out"; for (float t = 0; t < T6; t += Time.deltaTime) { if (vessel == null || rig == null || vessel.srfSpeed > 4 || !part.protoModuleCrew.Contains(c)) { Stop(); yield break; } Now(Way(t)); yield return null; }
            Step = "on the ground"; KerbalEVA eva; Direct = true; try { eva = FlightEVA.fetch.spawnEVA(c, part, part.airlock, true); } finally { Direct = false; }
            if (eva == null) { Stop(); yield break; }
            eva.autoGrabLadderOnStart = false; Undress(); acting = false; act = null; Step = "";
        }
        void Stop() { acting = false; act = null; Step = ""; if (rig != null) Sit(); }
        void In(GameEvents.FromToAction<Part, Part> e)
        {
            if (e.to != part || !Ready || part.protoModuleCrew.Count == 0) return; var c = part.protoModuleCrew[0]; if (!Dress(c)) return; if (act != null) StopCoroutine(act); act = StartCoroutine(DoIn(c));
        }
        IEnumerator DoIn(ProtoCrewMember c)
        {
            acting = true; Step = "opening"; Now(Way(T6)); Set(canopy, true); Set(steps, true); for (float t = 0; t < 8 && (canopy.animTime < .97f || steps.animTime < .97f); t += Time.deltaTime) { if (rig == null) break; Now(Way(T6)); yield return null; }
            Step = "climbing in"; for (float t = T6; t > 0; t -= Time.deltaTime * 1.1f) { if (vessel == null || rig == null || vessel.srfSpeed > 4 || !part.protoModuleCrew.Contains(c)) break; Now(Way(t)); yield return null; }
            Stop(); Set(canopy, false); Set(steps, false);
        }
        [HarmonyPatch(typeof(FlightEVA), nameof(FlightEVA.spawnEVA), typeof(ProtoCrewMember), typeof(Part), typeof(Transform), typeof(bool))]
        static class Climb_Patch { static bool Prefix(ProtoCrewMember pCrew, Part fromPart, ref KerbalEVA __result) { if (Direct || fromPart == null || pCrew == null) return true; var m = fromPart.FindModuleImplementing<ModuleELEBoarding>(); if (m == null || !fromPart.protoModuleCrew.Contains(pCrew) || !m.ClimbOut(pCrew)) return true; __result = null; return false; } }

        // ---------------- the ejection seat ----------------
        public bool HasSeat => chair != null && !seatGone;
        const float RailLength = 1.05f, RailTime = .24f;
        public Vector3 RailTop => W(seat + railUp.normalized * RailLength + new Vector3(0, 0, .22f));
        /// <summary>Blows the canopy off and drives the seat up its rails with the pilot in it.</summary>
        public IEnumerator Fire()
        {
            if (act != null) { StopCoroutine(act); Stop(); } var cm = CameraManager.Instance; if (vessel.isActiveVessel && cm != null && cm.currentCameraMode != CameraManager.CameraMode.Flight) cm.SetCameraFlight();
            if (part.protoModuleCrew.Count > 0) Dress(part.protoModuleCrew[0]); acting = true; Step = "canopy";
            if (lid != null) { var up = part.transform.TransformDirection(new Vector3(0, -.35f, -1)).normalized; Cast(Instantiate(lid.gameObject, lid.position, lid.rotation), .06f, vessel.rb_velocity + up * 13f, part.transform.right * -5f, 12f); lid.gameObject.SetActive(false); Puff(W(new Vector3(0, seat.y, sill.z + .2f)), up); }
            yield return new WaitForSeconds(.35f); Step = "rails"; var d = railUp.normalized; Vector3 dl = new Vector3(d.x, d.y, -d.z);
            for (float t = 0; t < RailTime; t += Time.deltaTime) { float s = RailLength * (t / RailTime) * (t / RailTime); if (chair == null || part == null) yield break; chair.localPosition = chairAt + chair.parent.InverseTransformVector(part.transform.TransformVector(dl)) * s; if (rig != null) Sit(s); yield return null; }
            Step = "away";
        }
        /// <summary>The seat and the seated figure go along with the real kerbal, who stays out of sight until they part.</summary>
        public Ride Leave(KerbalEVA eva)
        {
            if (chair == null) return null; var g = Instantiate(chair.gameObject); g.name = "ejectedSeat"; g.transform.SetPositionAndRotation(chair.position, chair.rotation); g.transform.localScale = chair.lossyScale; var r = eva.gameObject.AddComponent<Ride>(); r.seat = g.transform; if (rig != null) { r.doll = rig.root.transform; r.doll.SetParent(g.transform, true); rig = null; }
            r.eva = eva; r.turn = Quaternion.Inverse(eva.transform.rotation) * g.transform.rotation; r.at = part.transform.InverseTransformDirection(chair.position - RailTop); r.frame = part.transform.rotation; r.hidden = eva.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(x => x.enabled).Cast<Renderer>().ToList(); seatGone = true; acting = false; Undress(); Bare(); return r;
        }
        public class Ride : MonoBehaviour
        {
            public Transform seat, doll; public KerbalEVA eva; public Quaternion turn, frame; public Vector3 at; public List<Renderer> hidden; bool gone;
            void LateUpdate() { if (gone || eva == null || seat == null) return; foreach (var r in hidden) if (r != null) r.enabled = false; seat.SetPositionAndRotation(eva.transform.position + frame * at, frame); }
            /// <summary>Lets go of the seat: it falls away by itself and the kerbal is on their own.</summary>
            public void Part() { if (gone) return; gone = true; if (doll != null) Destroy(doll.gameObject); foreach (var r in hidden) if (r != null) r.enabled = true; if (seat != null) Cast(seat.gameObject, .09f, eva != null && eva.part != null && eva.part.Rigidbody != null ? eva.part.Rigidbody.velocity - frame * Vector3.back * 3f : Vector3.zero, frame * Vector3.right * 2f, 15f); Destroy(this); }
            void OnDestroy() { if (!gone) { if (doll != null) Destroy(doll.gameObject); if (seat != null) Destroy(seat.gameObject); foreach (var r in hidden) if (r != null) r.enabled = true; } }
        }
        /// <summary>A loose piece that KSP moves along with its own world shifts.</summary>
        static void Cast(GameObject g, float tons, Vector3 v, Vector3 spin, float life)
        {
            foreach (var c in g.GetComponentsInChildren<Collider>(true)) Destroy(c); g.transform.parent = null; g.SetActive(true); var rb = g.AddComponent<Rigidbody>(); rb.mass = tons; rb.useGravity = false; rb.velocity = v; rb.angularVelocity = spin; var p = g.AddComponent<physicalObject>(); p.rb = rb; g.AddComponent<Fall>(); Destroy(g, life);
        }
        class Fall : MonoBehaviour { Rigidbody rb; void Start() => rb = GetComponent<Rigidbody>(); void FixedUpdate() { if (rb == null || FlightGlobals.ActiveVessel == null) return; Vector3 g = FlightGlobals.getGeeForceAtPosition(rb.position), v = rb.velocity + Krakensbane.GetFrameVelocityV3f(); rb.AddForce(g - v * Mathf.Min(.02f * v.magnitude, 3f), ForceMode.Acceleration); } }
        static void Puff(Vector3 at, Vector3 up) { try { var fx = GameDatabase.Instance.GetModel("BDArmory/Models/exhaust/smallExhaust"); if (fx == null) return; fx.SetActive(true); fx.transform.SetPositionAndRotation(at, Quaternion.LookRotation(-up)); foreach (var e in fx.GetComponentsInChildren<KSPParticleEmitter>(true)) e.emit = true; Destroy(fx, .35f); } catch { } }
    }
}
