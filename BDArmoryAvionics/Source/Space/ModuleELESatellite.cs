using System;
using UnityEngine;

namespace BDArmory.Avionics.Orbital
{
    /// <summary>
    /// One satellite: unfolds after release, turns its arrays to the sun, lives on what they give, and raises itself to its final orbit if the
    /// lifter left it on a transfer orbit. What it sees and carries is worked out by Constellation from its real orbit, loaded or not.
    /// </summary>
    public class ModuleELESatellite : PartModule
    {
        [KSPField] public string kind = "Eye", poses = "SpaceEye", sunNodes = "", clothFile = "";
        [KSPField] public float power = 6, needs = 2, unfoldTime = 14, turnRate = 8;
        [KSPField(isPersistant = true)] public string team = "";
        [KSPField(isPersistant = true)] public bool open, free, raise; [KSPField(isPersistant = true)] public float unfolded; [KSPField(isPersistant = true)] public double raiseTo;
        [KSPField(isPersistant = true)] public bool works;          // read by Constellation from the save while the satellite is not loaded
        [KSPField(guiActive = true, guiName = "Satellite")] public string state = "Folded";
        [KSPField(guiActive = true, guiName = "Power from the sun", guiFormat = "0.0", guiUnits = " /s")] public float sun;

        PoseSet pose; Transform[] wings = new Transform[0];  Vector3[] foldV, foldN, openV, openN, nowV, nowN; Mesh cloth; float clothAt = -1; float next, freeAt = -1; ModuleEngines motor; Vessel tied; Vector3 want; bool steer; float best = 1e9f; bool flight; double asked;
        static readonly int EC = PartResourceLibrary.Instance.GetDefinition("ElectricCharge").id;

        public override void OnStart(StartState s)
        {
            pose = new PoseSet(part, poses); flight = HighLogic.LoadedSceneIsFlight; pose.Set("unfold", unfolded); Cloth(); motor = part.FindModuleImplementing<ModuleEngines>();
            if (sunNodes.Length > 0) { var n = sunNodes.Split(','); wings = new Transform[n.Length]; for (int i = 0; i < n.Length; i++) wings[i] = part.FindModelTransform(n[i].Trim()); wings = Array.FindAll(wings, w => w != null); }
            Jets(free || part.parent == null); Buttons(); if (flight && team == "") team = Constellation.PlayerTeam;
        }
        void OnDestroy() => Tie(null);
        /// <summary>The umbrella dish: the model holds it folded, a small file beside it holds the open shape corner by corner.</summary>
        void Cloth()
        {
            if (clothFile.Length == 0) return;
            if (cloth == null)
            {
                var tr = part.FindModelTransform("Umbrella"); var mf = tr != null ? tr.GetComponentInChildren<MeshFilter>() : null; var file = KSPUtil.ApplicationRootPath + "GameData/" + clothFile; if (mf == null || !System.IO.File.Exists(file)) { clothFile = ""; return; }
                var b = System.IO.File.ReadAllBytes(file); cloth = mf.mesh; foldV = cloth.vertices; foldN = cloth.normals; if (b.Length != foldV.Length * 24) { Debug.LogWarning("[ELE.Space]: the open dish does not fit the model"); clothFile = ""; return; }
                openV = new Vector3[foldV.Length]; openN = new Vector3[foldV.Length]; nowV = new Vector3[foldV.Length]; nowN = new Vector3[foldV.Length]; Vector3 V(int i) => new(BitConverter.ToSingle(b, i), BitConverter.ToSingle(b, i + 4), BitConverter.ToSingle(b, i + 8)); for (int i = 0; i < openV.Length; i++) { openV[i] = V(i * 24); openN[i] = V(i * 24 + 12); }
            }
            float t = Mathf.SmoothStep(0, 1, (unfolded - .45f) / .55f); if (t == clothAt) return; clothAt = t; for (int i = 0; i < nowV.Length; i++) { nowV[i] = Vector3.LerpUnclamped(foldV[i], openV[i], t); nowN[i] = Vector3.LerpUnclamped(foldN[i], openN[i], t).normalized; } cloth.vertices = nowV; cloth.normals = nowN; cloth.RecalculateBounds();
        }
        void Tie(Vessel v) { if (tied == v) return; if (tied != null) tied.OnFlyByWire -= Steer; tied = v; if (tied != null) tied.OnFlyByWire += Steer; }
        /// <summary>Its own jets stay off in the bay, so they do not spend its fuel steering the lifter.</summary>
        void Jets(bool on) { if (flight) foreach (var r in part.FindModulesImplementing<ModuleRCS>()) r.rcsEnabled = on; }
        void Buttons() { Events[nameof(Unfold)].guiName = open ? "Fold" : "Unfold"; Events[nameof(Raise)].active = flight && free && !raise; }
        /// <summary>Called by the lifter at the moment of release.</summary>
        public void Free(ModuleELESatLifter by) { free = true; Jets(true); freeAt = Time.time; raise = by.brain.height > LifterBrain.Direct; raiseTo = by.brain.height; }

        [KSPEvent(guiActive = true, guiActiveEditor = true, guiName = "Unfold")] public void Unfold() { open = !open; if (!flight) { unfolded = open ? 1 : 0; pose.Set("unfold", unfolded); Cloth(); } Buttons(); }
        [KSPEvent(guiActive = true, guiName = "Make the orbit round at its high point", active = false)] public void Raise() { raise = true; raiseTo = vessel.orbit.ApA; Buttons(); }
        [KSPEvent(guiActive = true, guiName = "Satellites and passes")] public void ShowWindow() => SpaceWindow.Show = !SpaceWindow.Show;
        [KSPAction("Unfold or fold")] public void UnfoldAction(KSPActionParam p) => Unfold();

        public override void OnUpdate()
        {
            if (!flight) return; float w = open ? 1 : 0; if (unfolded != w) { unfolded = Mathf.MoveTowards(unfolded, w, TimeWarp.deltaTime / unfoldTime); pose.Set("unfold", unfolded); Cloth(); }
            if (unfolded < 1 || wings.Length == 0 || vessel.LandedOrSplashed) return;     // arrays follow the sun round their boom
            var dir = (Vector3)(Planetarium.fetch.Sun.position - vessel.CoMD).normalized;
            foreach (var t in wings) { var l = t.InverseTransformDirection(dir); if (l.x * l.x + l.y * l.y < 1e-4f) continue; float a = Mathf.Atan2(l.x, l.y) * Mathf.Rad2Deg; if (Mathf.Abs(a) > .3f) t.localRotation *= Quaternion.Euler(0, 0, -Mathf.Clamp(a, -turnRate * TimeWarp.deltaTime, turnRate * TimeWarp.deltaTime)); }
        }
        public void FixedUpdate()
        {
            if (!flight || vessel == null) return;
            if (free && freeAt > 0 && Time.time - freeAt > 12) { freeAt = -1; open = true; part.force_activate(); vessel.vesselName = Constellation.NewName(kind); vessel.vesselType = kind == "Relay" ? VesselType.Relay : VesselType.Probe; GameEvents.onVesselRename.Fire(new GameEvents.HostedFromToAction<Vessel, string>(vessel, "", vessel.vesselName)); Buttons(); }
            if (raise) Raising(); else if (steer) { steer = false; Tie(null); }
            if (Time.time < next) return; next = Time.time + .5f; Power((float)Math.Min(20, .5 * TimeWarp.CurrentRate));
        }
        void Power(float dt)
        {
            var b = vessel.mainBody; sun = 0; if (unfolded >= 1 && SpaceUtil.Sunlit(vessel.CoMD, b, out var dir)) { float f = 1; if (wings.Length > 0) f = Mathf.Max(0, Vector3.Dot(wings[0].up, dir)); double far = (Planetarium.fetch.Sun.position - vessel.CoMD).magnitude / 13599840256.0; sun = (float)(power * f / (far * far)); }
            part.RequestResource(EC, (double)(-sun * dt)); bool on = unfolded >= 1 && free; double got = on ? part.RequestResource(EC, (double)(needs * dt)) : 0; works = on && got > needs * dt * .5 && vessel.altitude > 70000 && !raise;
            if (!raise) state = !free ? "In the bay" : unfolded < 1 ? (open ? "Unfolding" : "Folded") : works ? "At work" : vessel.altitude < 70000 ? "Too low" : "No power";
        }

        /// <summary>The last burn of a high delivery: at the top of the transfer orbit, until the orbit is round.</summary>
        void Raising()
        {
            var o = vessel.orbit; if (motor == null || o == null || o.eccentricity >= 1) { raise = false; return; } double now = Planetarium.GetUniversalTime(), left = o.timeToAp; var b = vessel.mainBody; Vector3d r = vessel.CoMD - b.position, v = vessel.obt_velocity, up = r.normalized; var need = Vector3d.Exclude(up, v).normalized * Math.Sqrt(b.gravParameter / r.magnitude) - v; double burn = need.magnitude * vessel.totalMass / Math.Max(1, motor.maxThrust);
            if (vessel.packed) { state = $"Last burn in {left:0} s"; if (vessel.isActiveVessel && left < 60 && left > burn && TimeWarp.CurrentRateIndex > 0) TimeWarp.SetRate(0, true, false); return; }
            if (unfolded < 1) { state = "Unfolding"; return; } Tie(vessel); steer = true; bool started = motor.independentThrottlePercentage > 0; want = need.normalized; motor.independentThrottle = true;
            if (!started && left > burn / 2 && left < o.period * .75) { state = $"Last burn in {left:0} s"; if (left > burn / 2 + 120 && vessel.isActiveVessel && TimeWarp.CurrentRateIndex == 0 && now > asked + 4 && Vector3.Angle(part.transform.up, want) < 4) { asked = now; TimeWarp.fetch.WarpTo(now + left - burn / 2 - 40); } return; }
            float m = (float)need.magnitude; best = Mathf.Min(best, m); state = $"Last burn, {m:0} m/s to go"; if (m < .2f || (m < 5 && m > best + .1f) || motor.flameout && m < 30) { motor.independentThrottlePercentage = 0; motor.Shutdown(); raise = false; best = 1e9f; Tie(null); Buttons(); return; }
            if (!motor.EngineIgnited) motor.Activate(); motor.independentThrottlePercentage = Vector3.Angle(part.transform.up, want) < 6 ? Mathf.Clamp((float)(m * vessel.totalMass / motor.maxThrust) * 80, 2, 100) : started ? .01f : 0;
        }
        void Steer(FlightCtrlState c)
        {
            if (!steer || part.Rigidbody == null) return; vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, false); var tr = vessel.ReferenceTransform; float a = Vector3.Angle(part.transform.up, want) * Mathf.Deg2Rad; var ax = Vector3.Cross(part.transform.up, want); if (ax.sqrMagnitude < 1e-8f) ax = a > 1 ? tr.right : Vector3.zero;
            var err = ax.normalized * Mathf.Min(.15f, a * .5f) - part.Rigidbody.angularVelocity; var l = Quaternion.Inverse(tr.rotation) * err * 12f; c.pitch = Mathf.Clamp(-l.x, -1, 1); c.roll = Mathf.Clamp(-l.y, -1, 1); c.yaw = Mathf.Clamp(-l.z, -1, 1); c.mainThrottle = 0;
        }
        public override string GetInfo() => Constellation.Describe(kind) + $"\n\nArrays give {power:0} electric charge per second in full sun and it needs {needs:0.#}. Unfolds itself after release.";
    }
}
