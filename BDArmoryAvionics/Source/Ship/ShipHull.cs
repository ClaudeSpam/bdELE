using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Floats a hull section by its real shape. The section's own frames (from the model) are cut at the water surface; the area under
    /// water times the spacing is the water pushed aside, and the lift acts at the middle of that volume, on both sides of the keel.
    /// So the ship trims, heels, rolls and sinks the way its lines and its load say. Part space: y forward, minus z up.
    /// </summary>
    public class ModuleELEShipHull : PartModule
    {
        [KSPField] public string frames = "";          // y:x,up;x,up...|y:... right half, keel to deck edge
        [KSPField] public float roughness = 1f;
        [KSPField(guiActive = true, guiName = "Water")] public string status = "Dry";

        class Frame { public float y; public Vector2[] p; }
        Frame[] fr;
        /// <summary>Tonnes of water this section pushed aside at the last step.</summary>
        public float Displaced { get; private set; }

        public override void OnStart(StartState state)
        {
            part.buoyancy = 0f;     // done here instead
            fr = frames.Split('|').Where(s => s.Contains(':')).Select(s =>
            {
                var a = s.Split(':'); float F(string q) => float.Parse(q, CultureInfo.InvariantCulture);
                return new Frame { y = F(a[0]), p = a[1].Split(';').Select(q => { var c = q.Split(','); return new Vector2(F(c[0]), F(c[1])); }).ToArray() };
            }).OrderBy(f => f.y).ToArray();
        }

        struct Cut { public float area, x, up, wet, width, depth; }
        /// <summary>One side of a frame under water. side is +1 or -1; w0 + wx*x + wu*up is the depth of a point.</summary>
        static Cut Slice(Vector2[] h, float side, float w0, float wx, float wu)
        {
            var c = new Cut(); float ax = 0, au = 0, hiU = -1e9f, loU = 1e9f, hiX = 0;
            // the half section is the outline plus its centre line
            int n = h.Length + 2; Vector2 P(int i) => i == n - 1 || i < 0 ? new Vector2(0, h[0].y) : i == n - 2 ? new Vector2(0, h[h.Length - 1].y) : new Vector2(h[i].x * side, h[i].y);
            Vector2 first = default, prevOut = default; bool any = false;
            void Add(Vector2 q, bool skin)
            {
                if (!any) { first = q; any = true; }
                else
                {
                    float t = ((prevOut.x - first.x) * (q.y - first.y) - (prevOut.y - first.y) * (q.x - first.x)) * 0.5f;
                    c.area += t; ax += t * (first.x + prevOut.x + q.x) / 3f; au += t * (first.y + prevOut.y + q.y) / 3f;
                    if (skin) c.wet += (q - prevOut).magnitude;
                }
                prevOut = q; hiU = Mathf.Max(hiU, q.y); loU = Mathf.Min(loU, q.y); hiX = Mathf.Max(hiX, Mathf.Abs(q.x));
            }
            for (int i = 0; i < n; i++)
            {
                Vector2 a = P(i), b = P((i + 1) % n); bool skin = i < h.Length - 1;
                float da = w0 + wx * a.x + wu * a.y, db = w0 + wx * b.x + wu * b.y;
                if (da > 0) Add(a, i > 0 && i <= h.Length - 1);
                if (da > 0 != db > 0) Add(Vector2.Lerp(a, b, da / (da - db)), skin);
            }
            if (Mathf.Abs(c.area) < 1e-5f) return new Cut();
            c.x = ax / c.area; c.up = au / c.area; c.area = Mathf.Abs(c.area); c.width = hiX; c.depth = hiU - loU; return c;
        }

        void FixedUpdate()
        {
            Displaced = 0f;
            if (!HighLogic.LoadedSceneIsFlight || fr == null || fr.Length < 2 || part.rb == null || vessel == null || vessel.packed) return;
            var body = vessel.mainBody; if (!body.ocean || vessel.altitude > 500) { status = "Dry"; return; }
            var tr = part.transform; Vector3 o = tr.position;
            Vector3 up = (o - (Vector3)body.position).normalized; if (((Vector3d)o - body.position).sqrMagnitude > 0) up = (Vector3)((Vector3d)o - body.position).normalized;
            float d0 = (float)(body.Radius - ((Vector3d)o - body.position).magnitude);
            float ux = Vector3.Dot(up, tr.right), uy = Vector3.Dot(up, tr.up), uu = -Vector3.Dot(up, tr.forward);
            float g = (float)FlightGlobals.getGeeForceAtPosition(o).magnitude, rho = (float)body.oceanDensity;
            Vector3 still = (Vector3)vessel.srf_velocity - vessel.rb_velocity;   // turns body velocity into velocity through the water
            Vector3 fwd = tr.up, side = Vector3.Cross(up, fwd).normalized;
            foreach (float s in new[] { 1f, -1f })
            {
                Cut a = default; 
                for (int i = 0; i < fr.Length; i++)
                {
                    var f = fr[i]; Cut b = Slice(f.p, s, d0 - uy * f.y, -ux, -uu);
                    if (i > 0 && (a.area > 0 || b.area > 0))
                    {
                        float dy = f.y - fr[i - 1].y, v = (a.area + b.area) * 0.5f * dy, k = a.area + b.area, wa = a.area / k, wb = b.area / k;
                        Vector3 c = tr.TransformPoint(new Vector3(a.x * wa + b.x * wb, fr[i - 1].y * wa + f.y * wb, -(a.up * wa + b.up * wb)));
                        Displaced += v * rho;
                        Vector3 rel = part.rb.GetPointVelocity(c) + still;
                        float vf = Vector3.Dot(rel, fwd), vs = Vector3.Dot(rel, side), vu = Vector3.Dot(rel, up);
                        float wet = (a.wet + b.wet) * 0.5f * dy, wide = (a.width + b.width) * 0.5f * dy, deep = (a.depth + b.depth) * 0.5f * dy;
                        Vector3 force = up * (rho * g * v)
                            - fwd * (0.5f * rho * roughness * vf * Mathf.Abs(vf) * (0.0045f * wet + 0.05f * Mathf.Abs(b.area - a.area)))
                            - side * (rho * deep * vs * (0.35f + 0.45f * Mathf.Abs(vs)))         // the hull holds its track
                            - up * (rho * wide * vu * (3.2f + 0.6f * Mathf.Abs(vu)));            // makes waves as it heaves, pitches and rolls
                        part.rb.AddForceAtPosition(force, c, ForceMode.Force);
                    }
                    a = b;
                }
            }
            status = Displaced > 0 ? $"pushes aside {Displaced:F0} t" : "Dry";
        }

        public static IEnumerable<ModuleELEShipHull> On(Vessel v) => v == null ? Enumerable.Empty<ModuleELEShipHull>() : v.FindPartModulesImplementing<ModuleELEShipHull>();
    }

    /// <summary>Two shafts and a rudder. The throttle drives the propellers, yaw turns the rudder; both only work under water.</summary>
    public class ModuleELEShipDrive : PartModule
    {
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Shaft power", guiUnits = " MW"), UI_FloatRange(minValue = 2, maxValue = 40, stepIncrement = 1, scene = UI_Scene.All)] public float powerMW = 24f;   // each shaft
        [KSPField(isPersistant = true, guiActive = true, guiName = "Engines"), UI_Toggle(disabledText = "Ahead", enabledText = "Astern", scene = UI_Scene.Flight)] public bool astern;
        [KSPField] public float maxThrust = 1300f;     // kN for one shaft when stopped
        [KSPField] public float rudderArea = 13f;
        [KSPField] public float rudderAngle = 35f;
        [KSPField] public float fuelPerMWh = 38f;      // units of liquid fuel
        [KSPField] public Vector3 shaft = new(2.35f, 0, 0);
        [KSPField] public Vector3 rudderAt = Vector3.zero;
        [KSPField(guiActive = true, guiName = "Speed")] public string speedText = "0 kn";
        [KSPField(guiActive = true, guiName = "Thrust", guiFormat = "F0", guiUnits = " kN")] public float thrust;

        Transform propR, propL, blade; float power, turn, spin; int lf;

        public override void OnStart(StartState state)
        {
            propR = part.FindModelTransform("propR"); propL = part.FindModelTransform("propL"); blade = part.FindModelTransform("rudder");
            lf = PartResourceLibrary.Instance.GetDefinition("LiquidFuel").id;
        }
        [KSPAction("Toggle astern", KSPActionGroup.Brakes)] public void Astern(KSPActionParam p) => astern = p.type == KSPActionType.Activate || p.type != KSPActionType.Deactivate && !astern;

        float Depth(Vector3 w) { var b = vessel.mainBody; return b.ocean ? (float)(b.Radius - ((Vector3d)w - b.position).magnitude) : -1f; }

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed || part.rb == null) return;
            float dt = Time.fixedDeltaTime, want = vessel.ctrlState.mainThrottle * (astern ? -0.6f : 1f);
            power = Mathf.MoveTowards(power, want, 0.22f * dt);                 // turbines and shafts take their time
            Vector3 still = (Vector3)vessel.srf_velocity - vessel.rb_velocity;
            float v = Vector3.Dot(vessel.srf_velocity, part.transform.up); thrust = 0;
            if (Mathf.Abs(power) > 0.005f)
            {
                double need = Mathf.Abs(power) * powerMW * 2 * fuelPerMWh * dt / 3600.0, got = part.RequestResource(lf, need, ResourceFlowMode.ALL_VESSEL);
                float fed = CheatOptions.InfinitePropellant ? 1f : need > 0 ? (float)(got / need) : fuelPerMWh <= 0 ? 1f : 0f;   // a reactor needs none
                foreach (float s in new[] { 1f, -1f })
                {
                    Vector3 at = part.transform.TransformPoint(new Vector3(shaft.x * s, shaft.y, shaft.z)); if (Depth(at) < 0.3f) continue;
                    float f = Mathf.Min(maxThrust, 0.68f * powerMW * 1000f / Mathf.Max(1f, Mathf.Abs(v))) * power * fed * (1f + 0.35f * s * -vessel.ctrlState.yaw * -1f * 0.5f);
                    thrust += f; part.rb.AddForceAtPosition(part.transform.up * f, at, ForceMode.Force);
                }
            }
            turn = Mathf.MoveTowards(turn, vessel.ctrlState.yaw, 0.55f * dt);
            Vector3 r = part.transform.TransformPoint(rudderAt);
            if (Depth(r) > 0)
            {
                Vector3 rel = part.rb.GetPointVelocity(r) + still; float along = Vector3.Dot(rel, part.transform.up), across = Vector3.Dot(rel, part.transform.right);
                along += 3.5f * Mathf.Max(0, power);                             // wash from the propellers
                float a = -turn * rudderAngle * Mathf.Deg2Rad * Mathf.Sign(along) - Mathf.Atan2(across, Mathf.Max(0.5f, Mathf.Abs(along)));
                float cl = Mathf.Clamp(3.6f * Mathf.Sin(a), -1.35f, 1.35f), q = 0.5f * (float)vessel.mainBody.oceanDensity * along * along * rudderArea;
                part.rb.AddForceAtPosition(part.transform.right * (q * cl) - part.transform.up * (Mathf.Sign(along) * q * 0.05f * cl * cl), r, ForceMode.Force);
            }
        }
        void Update()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null) return;
            spin = Mathf.Repeat(spin + power * 900f * TimeWarp.deltaTime, 360f);
            if (propR) propR.localRotation = Quaternion.Euler(0, spin, 0);
            if (propL) propL.localRotation = Quaternion.Euler(0, -spin, 0);
            if (blade) blade.localRotation = Quaternion.Euler(0, 0, turn * rudderAngle);
            speedText = $"{vessel.srfSpeed * 1.944:F1} kn ({vessel.srfSpeed:F1} m/s)";
        }
    }

    /// <summary>Moves a ship from the runway out to the nearest deep water, and shows what she displaces.</summary>
    public class ModuleELEShipyard : PartModule
    {
        [KSPField] public float aboveWater = 0f;     // height of this part's origin over the design waterline
        [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Launch in"), UI_Toggle(disabledText = "Runway", enabledText = "Water", scene = UI_Scene.Editor)] public bool autoSea = true;
        [KSPField] public float minDepth = 40f;        // submarines ask for more water
        [KSPField(isPersistant = true)] public bool done;
        [KSPField(guiActive = true, guiName = "Displacement")] public string status = "";
        bool busy;

        public override void OnStart(StartState state) { if (HighLogic.LoadedSceneIsFlight && autoSea && !done && vessel.situation == Vessel.Situations.PRELAUNCH) StartCoroutine(Go()); }
        [KSPEvent(guiActive = true, guiName = "Put to sea")] public void PutToSea() { if (!busy) StartCoroutine(Go()); }

        /// <summary>Deep enough all round, searched eastwards from here.</summary>
        static bool Find(CelestialBody b, double lat0, double lon0, float need, out double lat, out double lon)
        {
            lat = lat0; lon = lon0; if (!b.ocean || b.pqsController == null) return false;
            for (int ring = 0; ring < 400; ring++)
                foreach (double off in new[] { 0.0, 0.08, -0.08 })
                {
                    double la = lat0 + off, lo = lon0 + ring * 0.02; bool ok = true;
                    foreach (var (x, y) in new[] { (0.0, 0.0), (0.03, 0.0), (-0.03, 0.0), (0.0, 0.03), (0.0, -0.03) }) if (b.TerrainAltitude(la + x, lo + y, true) > -need) { ok = false; break; }
                    if (ok) { lat = la; lon = lo; return true; }
                }
            return false;
        }

        IEnumerator Go()
        {
            busy = true; var v = vessel; float t = Time.time;
            while (v != null && v.packed && Time.time - t < 60f) yield return new WaitForFixedUpdate();
            if (v == null || !Find(v.mainBody, v.latitude, v.longitude, minDepth, out var lat, out var lon)) { ScreenMessages.PostScreenMessage("No deep water near here", 4f, ScreenMessageStyle.UPPER_CENTER); busy = false; yield break; }
            var b = v.mainBody;
            for (int i = 0; i < 40 && v != null; i++)
            {
                Vector3d at = b.GetWorldSurfacePosition(lat, lon, 0), n = b.GetSurfaceNVector(lat, lon); Vector3 up = (Vector3)n, north = Vector3.ProjectOnPlane((Vector3)b.transform.up, up).normalized, east = Vector3.Cross(up, north).normalized;
                Quaternion want = Quaternion.LookRotation(-up, east), root = want * Quaternion.Inverse(Quaternion.Inverse(v.rootPart.transform.rotation) * part.transform.rotation);
                Vector3 mine = Quaternion.Inverse(v.rootPart.transform.rotation) * (part.transform.position - v.rootPart.transform.position);
                foreach (var p in v.parts) if (p.collisionEnhancer != null) p.collisionEnhancer.framesToSkip = 10;      // the jump is not a crash through the ground
                v.IgnoreGForces(240); v.SetRotation(root); v.SetPosition(at + n * (aboveWater + 0.15) - (Vector3d)(root * mine)); v.SetWorldVelocity(Vector3d.zero);
                foreach (var p in v.parts) if (p.rb != null) { p.rb.angularVelocity = Vector3.zero; p.rb.velocity = Vector3.zero; }
                v.Landed = false; v.landedAt = ""; v.Splashed = true; if (v.situation == Vessel.Situations.PRELAUNCH) v.situation = Vessel.Situations.SPLASHED;
                yield return new WaitForFixedUpdate();
            }
            done = true; busy = false; if (v != null) v.IgnoreGForces(120);
            Debug.Log($"[BDArmoryAvionics]: put to sea at {lat:F3}, {lon:F3}");
        }
        void Update()
        {
            if (HighLogic.LoadedSceneIsFlight && vessel != null && Time.frameCount % 20 == 0) status = $"{ModuleELEShipHull.On(vessel).Sum(h => h.Displaced):F0} t of water, ship {vessel.GetTotalMass():F0} t";
        }
    }
}
