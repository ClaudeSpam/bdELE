using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>The wheels: twelve bogies on long springs, two feelers under each. They lift straight up into their bays, and let the whole aircraft down to load (kneeling).</summary>
    public partial class ModuleELEStrato
    {
        [KSPField] public float sag = .25f, bump = .55f, droop = .40f, gearLift = 2.6f, kneelDrop = 1.1f, wheelRadius = .72f, grip = .85f, brakeGrip = .55f, axleReach = 1.62f;
        [KSPField(isPersistant = true)] public bool gearDown = true; [KSPField(isPersistant = true)] public float gear = 1, kneel; [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Kneel to load"), UI_Toggle(disabledText = "Standing", enabledText = "Kneeling", scene = UI_Scene.All)] public bool kneeling;
        [KSPField(guiActive = true, guiName = "Landing gear")] public string gearStatus = "Down";
        class Bogie { public Transform body, leg; public Vector3 at, body0; public Transform[] wheels, doors; public Quaternion[] wheels0, doors0; public bool nose; public float ride, tilt, weight, roll, steer; public readonly Vector3[] slip = new Vector3[2]; public readonly float[] ridden = new float[2]; } readonly List<Bogie> bogies = new();
        readonly RaycastHit[] hits = new RaycastHit[24]; const int Ground = (1 << 0) | (1 << 15) | (1 << 19); bool contact, gearSet; float airTime, nextShare;

        [KSPAction("Landing gear", KSPActionGroup.Gear)] public void GearAction(KSPActionParam p) { bool w = p.type != KSPActionType.Deactivate; if (!w && WheelsDown > 0) { Say("The gear stays down on the ground"); return; } gearDown = w; }
        [KSPAction("Kneel to load")] public void KneelAction(KSPActionParam p) => kneeling = !kneeling;
        void GearTo(bool down) { if (gearDown == down) return; gearDown = down; vessel.ActionGroups.SetGroup(KSPActionGroup.Gear, down); gearDown = down; }

        void GearStart()
        {
            for (int i = 0; i < 12; i++)
            {
                var t = part.FindModelTransform("Gear" + i); var b = part.FindModelTransform("bogie" + i); if (t == null || b == null) continue; var g = new Bogie { body = b, at = part.transform.InverseTransformPoint(t.position), body0 = b.localPosition, nose = i >= 10, weight = 1 / 12f, leg = t.Find("leg") };
                g.wheels = Enumerable.Range(0, 4).Select(k => part.FindModelTransform($"wheel{i}_{k}")).Where(x => x != null).ToArray(); g.wheels0 = g.wheels.Select(x => x.localRotation).ToArray(); g.doors = new[] { "R", "L" }.Select(s => part.FindModelTransform($"door{i}_{s}")).Where(x => x != null).ToArray(); g.doors0 = g.doors.Select(x => x.localRotation).ToArray(); bogies.Add(g);
            }
            GearPose(true);
        }
        void GearRest() { foreach (var b in bogies) b.slip[0] = b.slip[1] = Vector3.zero; }

        /// <summary>How much of the weight each bogie takes so that the aircraft stands level, whatever is in the hold.</summary>
        void ShareWeight()
        {
            if (Time.time < nextShare || bogies.Count == 0) return; nextShare = Time.time + .5f; Vector3 c = part.transform.InverseTransformPoint(vessel.CoM); var on = bogies.ToList();
            for (int k = 0; k < 8; k++)
            {
                float fix = 0, fixY = 0; foreach (var b in bogies) if (!on.Contains(b)) { b.weight = .015f; fix += b.weight; fixY += b.weight * b.at.y; } int n = on.Count; if (n < 4) break; float my = on.Average(b => b.at.y), vy = on.Sum(b => (b.at.y - my) * (b.at.y - my)), left = 1 - fix, want = c.y - fixY, tilt = vy > 1 ? (want - left * my) / vy : 0;
                foreach (var b in on) b.weight = left / n + tilt * (b.at.y - my); var low = on.Where(b => b.weight < .015f).ToList(); if (low.Count == 0) break; foreach (var b in low) on.Remove(b);
            }
            foreach (var b in bogies) b.weight = Mathf.Clamp(b.weight, .01f, .4f);
        }

        void MeasureGap(Vector3 up)
        {
            Vector3 from = part.transform.TransformPoint(new Vector3(0, 0, bogies.Count > 0 ? bogies[0].at.z : 6.5f)); float best = 9999; int n = Physics.RaycastNonAlloc(from + up * 6, -up, hits, 1500, Ground, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { var rb = hits[i].rigidbody; if (rb != null && Own(rb)) continue; best = Mathf.Min(best, hits[i].distance - 6); }
            if (vessel.mainBody.ocean) best = Mathf.Min(best, (float)FlightGlobals.getAltitudeAtPos((Vector3d)from)); if (best > 9000) best = Mathf.Max(0, (float)vessel.radarAltitude - 6); Gap = best;
        }

        void GearWork(Vector3 up, float dt, float m, float g)
        {
            if (!gearSet) { gearSet = true; bool q = gearDown; vessel.ActionGroups.SetGroup(KSPActionGroup.Gear, q); gearDown = q; }
            gear = Mathf.MoveTowards(gear, gearDown ? 1 : 0, dt / 7f); if (vessel.srfSpeed > 1.5 && kneeling) kneeling = false; kneel = Mathf.MoveTowards(kneel, kneeling && WheelsDown > 0 ? 1 : 0, dt / 9f); gearStatus = gear >= 1 ? kneel > .98f ? "Kneeling" : kneel > .01f ? "Moving" : "Down" : gear <= 0 ? "Up" : "Moving"; ShareWeight();
            int down = 0; Vector3 U = Up; float W = m * g, k = W / (24 * sag), vs = Vector3.Dot((Vector3)vessel.srf_velocity, up), speed = (float)vessel.srfSpeed; bool fixedNow = vessel.ActionGroups[KSPActionGroup.Brakes]; float lower = kneel * kneel * (3 - 2 * kneel) * kneelDrop;
            var c = vessel.ctrlState; float wheel = Mathf.Clamp(c.yaw - c.wheelSteer, -1, 1) * Mathf.Lerp(42, 3, Mathf.Clamp01(speed / 45)); if (job != StratoJob.Off) wheel = 0;
            foreach (var b in bogies)
            {
                b.steer = Mathf.MoveTowards(b.steer, b.nose ? wheel : b.at.y < 0 ? -wheel * .35f : b.at.y > 15 ? wheel * .35f : 0, 40 * dt);
                for (int e = 0; e < 2; e++)
                {
                    if (gear < .93f) { b.slip[e] = Vector3.zero; b.ridden[e] = -droop; continue; }
                    Vector3 foot = part.transform.TransformPoint(b.at + new Vector3(0, e == 0 ? axleReach : -axleReach, -lower)), from = foot + U * 2.2f; if (!Find(from, -U, 2.2f + droop, out var hit)) { b.ridden[e] = Mathf.MoveTowards(b.ridden[e], -droop, 2 * dt); b.slip[e] = Vector3.zero; continue; }
                    down++; float x = 2.2f - hit.distance; b.ridden[e] = Mathf.Clamp(x, -droop, bump); var rb = hit.rigidbody; Vector3 frame = Krakensbane.GetFrameVelocity(), v = part.rb.GetPointVelocity(hit.point) + (rb != null ? -rb.GetPointVelocity(hit.point) : frame);
                    float still = W * b.weight * .5f, load = still + k * Mathf.Min(x, bump) + (x > bump ? k * 6 * (x - bump) : 0) - .9f * Mathf.Sqrt(k * m / 24) * Vector3.Dot(v, U); load = Mathf.Clamp(load, 0, W * .35f); if (load <= 0) { b.slip[e] = Vector3.zero; continue; }
                    Vector3 n = Vector3.Dot(hit.normal, U) < .5f ? U : hit.normal, f = Vector3.ProjectOnPlane(Quaternion.AngleAxis(b.steer, U) * Ahead, n).normalized, s = Vector3.ProjectOnPlane(v, n); float roll = Vector3.Dot(s, f); b.roll = roll; float gk = W / 24 / .05f, gd = 1.0f * Mathf.Sqrt(gk * m / 24);
                    // sideways the tyres hold; along the way they roll, or brake
                    Vector3 side = s - f * roll; b.slip[e] = Vector3.ProjectOnPlane(b.slip[e], n) + (fixedNow ? s : side) * dt; if (!fixedNow) b.slip[e] -= Vector3.Project(b.slip[e], f); Vector3 p = -(b.slip[e] * gk + (fixedNow ? s : side) * gd); float most = load * (fixedNow ? brakeGrip : grip); if (p.magnitude > most) { p = p.normalized * most; b.slip[e] = -p / gk; } if (!fixedNow) p -= f * Mathf.Clamp(roll, -1, 1) * load * .015f;
                    part.rb.AddForceAtPosition(U * load + p, hit.point); if (rb != null && !rb.isKinematic) rb.AddForceAtPosition(-(U * load + p), hit.point);
                }
            }
            if (down > 0) { if (airTime > 2) { TouchSink = -vs; TouchDrift = Vector3.ProjectOnPlane(vessel.srf_velocity, up).magnitude; TouchLean = Vector3.Angle(U, up); } airTime = 0; } else airTime += dt;
            WheelsDown = down; Touch(down > 0);
        }
        bool Find(Vector3 from, Vector3 dir, float reach, out RaycastHit best)
        {
            best = default; float near = float.MaxValue; int n = Physics.RaycastNonAlloc(from, dir, hits, reach, Ground, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { if (hits[i].distance >= near) continue; var rb = hits[i].rigidbody; if (rb != null && Own(rb)) continue; best = hits[i]; near = hits[i].distance; } return near < float.MaxValue;
        }
        bool Own(Rigidbody rb) { if (rb == part.rb) return true; var p = rb.GetComponent<Part>(); return p != null && p.vessel == vessel; }
        /// <summary>Rays are not collisions, so KSP is told that the part stands on something.</summary>
        void Touch(bool on) { if (on) { part.GroundContact = true; if (!vessel.GroundContacts.Contains(part)) vessel.GroundContacts.Add(part); } else if (contact) { part.GroundContact = false; vessel.GroundContacts.Remove(part); } if (on ? !vessel.Landed : contact) vessel.checkLanded(); contact = on; }

        /// <summary>Height of the ground under the wheels in part space (minus z).</summary>
        public float GroundHeight => bogies.Count == 0 ? -6.5f : -bogies[0].at.z + Mathf.SmoothStep(0, 1, kneel) * kneelDrop;
        float posedGear = -1;
        void GearPose(bool all = false)
        {
            // doors open, bogie goes up, doors close
            if (HighLogic.LoadedSceneIsEditor) { gear = gearDown ? 1 : 0; kneel = kneeling ? 1 : 0; } float up01 = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.2f, .85f, gear)), door = gear >= .2f ? 1 : gear <= 0 ? 0 : Mathf.SmoothStep(0, 1, gear / .2f), low = Mathf.SmoothStep(0, 1, kneel) * kneelDrop; bool moved = all || Mathf.Abs(posedGear - (gear + kneel * 2)) > .0005f; posedGear = gear + kneel * 2;
            foreach (var b in bogies)
            {
                float ride = Mathf.Clamp((b.ridden[0] + b.ridden[1]) / 2, -droop, bump) * (gear > .9f ? 1 : 0); b.ride = Mathf.Lerp(b.ride, ride, all ? 1 : Time.deltaTime * 14); b.tilt = Mathf.Lerp(b.tilt, Mathf.Atan2(b.ridden[0] - b.ridden[1], 2 * axleReach) * Mathf.Rad2Deg * (gear > .9f ? 1 : 0), all ? 1 : Time.deltaTime * 14);
                b.body.localPosition = b.body0 - Vector3.forward * (up01 * gearLift + b.ride + low); b.body.localRotation = Quaternion.AngleAxis(b.steer, -Vector3.forward) * Quaternion.AngleAxis(-b.tilt, Vector3.right);
                if (b.nose && moved && b.leg != null) { float s = (4.2f - Mathf.Lerp(1.72f, 2.55f, up01)) / 2.08f; b.leg.localScale = new Vector3(1, 1, s); b.leg.localPosition = new Vector3(0, 0, -4.2f + 4.2f * s); }      // the nose leg is a telescope: its bay is too low for a whole one
                if (moved) { float at = Mathf.Lerp(140, 165, kneel); for (int i = 0; i < b.doors.Length; i++) b.doors[i].localRotation = b.doors0[i] * Quaternion.AngleAxis(door * at, Vector3.up); }
                if (WheelsDown > 0 && Mathf.Abs(b.roll) > .05f) { float d = b.roll / wheelRadius * Mathf.Rad2Deg * Time.deltaTime; for (int i = 0; i < b.wheels.Length; i++) b.wheels[i].localRotation *= Quaternion.AngleAxis(d, -Vector3.right); }
            }
        }
    }
}
