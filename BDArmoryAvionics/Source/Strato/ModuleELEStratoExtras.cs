using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using BDArmory.Control;
using BDArmory.CounterMeasure;
using BDArmory.FX;
using BDArmory.UI;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    /// <summary>Missile warning, towed decoys, fuel hoses, crew doors, and what is drawn only from close by. The jammer and the flares are BDArmory's own.</summary>
    public partial class ModuleELEStrato
    {
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Self defence"), UI_Toggle(disabledText = "By hand", enabledText = "Automatic", scene = UI_Scene.All)] public bool defend = true;
        [KSPField(guiActive = true, guiName = "Missile warning")] public string warning = "Clear"; [KSPField(isPersistant = true)] public bool decoysOut, hosesOut, crewOpen; [KSPField] public float armour = .55f, fuelRate = 80f, hoseReach = 60f; [KSPField(guiActive = true, guiName = "Fuel hoses")] public string hoses = "In";
        public int Incoming { get; private set; } public float Soonest { get; private set; } = 99; float nextWatch, nextFlare, nextChaff, clearAt, decoy, crewDoor; bool jamming; Transform[] tow, crewDoors, stairs, inside; Vector3[] tow0, crew0; readonly LineRenderer[] lines = new LineRenderer[2]; readonly GameObject[] ends = new GameObject[2]; Collider[] crewWall; bool found, near = true; List<CMDropper> droppers; ModuleECMJammer jammer; readonly Vessel[] thirsty = new Vessel[2]; float nextHose;

        [KSPEvent(guiActive = true, guiName = "Towed decoys out")] public void Decoys() { decoysOut = !decoysOut; if (decoysOut) hosesOut = false; }
        [KSPEvent(guiActive = true, guiName = "Fuel hoses out")] public void Hoses() { hosesOut = !hosesOut; if (hosesOut) decoysOut = false; }
        [KSPEvent(guiActive = true, guiActiveEditor = true, guiActiveUnfocused = true, unfocusedRange = 20, guiName = "Crew doors and stairs")] public void CrewDoors() { if (HighLogic.LoadedSceneIsFlight && !crewOpen && vessel.srfSpeed > 3) { Say("Stand still first"); return; } crewOpen = !crewOpen; }
        [KSPAction("Towed decoys")] public void DecoyAction(KSPActionParam p) => Decoys(); [KSPAction("Fuel hoses")] public void HoseAction(KSPActionParam p) => Hoses(); [KSPAction("Crew doors and stairs")] public void CrewAction(KSPActionParam p) => CrewDoors();

        void Extras()
        {
            if (!found)
            {
                found = true; Transform F(string n) => part.FindModelTransform(n); inside = new[] { F("Inside") }.Where(t => t != null).ToArray(); tow = new[] { F("towPointR"), F("towPointL") }; tow0 = tow.Select(t => t != null ? t.localPosition : Vector3.zero).ToArray(); crewDoors = new[] { F("CrewDoorR"), F("CrewDoorL") }; crew0 = crewDoors.Select(t => t != null ? t.localPosition : Vector3.zero).ToArray(); stairs = new[] { F("StairR"), F("StairL") }; crewWall = new[] { F("col_crewR"), F("col_crewL") }.Where(t => t != null).Select(t => t.GetComponent<Collider>()).Where(c => c != null).ToArray(); droppers = part.FindModulesImplementing<CMDropper>(); jammer = part.FindModuleImplementing<ModuleECMJammer>(); crewDoor = crewOpen ? 1 : 0; ShowStairs();
            }
            float goal = crewOpen ? 1 : 0; if (HighLogic.LoadedSceneIsFlight && vessel.srfSpeed > 5) crewOpen = false; if (crewDoor != goal || Time.frameCount % 300 == 0) { crewDoor = Mathf.MoveTowards(crewDoor, goal, Time.deltaTime / 2); float o = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .25f, crewDoor)) * .2f, s = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.2f, 1, crewDoor)) * 1.2f; for (int i = 0; i < 2; i++) if (crewDoors[i] != null) crewDoors[i].localPosition = crew0[i] + new Vector3(i == 0 ? o : -o, -s, 0); foreach (var c in crewWall) c.enabled = crewDoor < .6f; ShowStairs(); }
            if (!HighLogic.LoadedSceneIsFlight) return; var cam = FlightCamera.fetch?.mainCamera; if (cam != null && Time.frameCount % 10 == 0) { bool n = (cam.transform.position - part.transform.position).sqrMagnitude < 320 * 320; if (n != near) { near = n; foreach (var t in inside) t.gameObject.SetActive(n); for (int i = 0; i < 2; i++) { var c = part.FindModelTransform("crane" + i); if (c != null) c.gameObject.SetActive(n); } } }
            if (vessel.packed) return; Watch(); Trail(); Events[nameof(Decoys)].guiName = decoysOut ? "Towed decoys in" : "Towed decoys out"; Events[nameof(Hoses)].guiName = hosesOut ? "Fuel hoses in" : "Fuel hoses out";
        }
        void ShowStairs() { bool on = crewDoor > .5f && (!HighLogic.LoadedSceneIsFlight || WheelsDown > 0); foreach (var s in stairs) if (s != null && s.gameObject.activeSelf != on) s.gameObject.SetActive(on); }

        // ---------------- missiles
        void Watch()
        {
            if (Time.time > nextWatch)
            {
                nextWatch = Time.time + .2f; Incoming = 0; Soonest = 99; bool heat = false, radar = false; var wm = vessel.FindPartModuleImplementing<MissileFire>(); Vector3 me = vessel.CoM, mv = vessel.srf_velocity;
                if (BDATargetManager.FiredMissiles != null) foreach (var w in BDATargetManager.FiredMissiles)
                {
                    var m = w as MissileBase; if (m == null || m.vessel == null || m.vessel == vessel || wm != null && m.Team != null && wm.Team != null && !wm.Team.IsEnemy(m.Team)) continue; Vector3 d = me - m.transform.position, v = (Vector3)m.vessel.srf_velocity - mv; if (d.sqrMagnitude > 4e8f || v.sqrMagnitude < 900) continue; float along = Vector3.Dot(d, v.normalized); if (along < 0) continue; float eta = along / v.magnitude, miss = (d - v.normalized * along).magnitude; if (eta > 25 || miss > 120 + along * .30f) continue; Incoming++; Soonest = Mathf.Min(Soonest, eta); if (m.TargetingMode == MissileBase.TargetingModes.Heat) heat = true; else radar = true;
                }
                if (Incoming > 0) { clearAt = Time.time + 6; if (warning == "Clear") Say("MISSILE WARNING"); } warning = Incoming > 0 ? $"{Incoming} coming, {Soonest:0} s" : "Clear"; if (defend && Incoming > 0) { if (jammer != null && !jammer.jammerEnabled) { jammer.EnableJammer(); jamming = true; } if (WheelsDown == 0 && !hosesOut) decoysOut = true; } if (defend && Time.time > clearAt) { if (jamming && jammer != null) { jammer.DisableJammer(); jamming = false; } if (clearAt > 0) { decoysOut = false; clearAt = 0; } } hot = heat; dark = radar;
            }
            if (!defend || Incoming == 0 || Soonest > 9) return; if (hot && Time.time > nextFlare) { nextFlare = Time.time + .45f; Throw(CMDropper.CountermeasureTypes.Flare); } if (dark && Time.time > nextChaff) { nextChaff = Time.time + .7f; Throw(CMDropper.CountermeasureTypes.Chaff); }
        }
        bool hot, dark; void Throw(CMDropper.CountermeasureTypes t) { foreach (var d in droppers) if (d != null && d.cmType == t) d.DropCM(); }

        // ---------------- what trails behind the tail: decoys on a cable, or fuel hoses
        void Trail()
        {
            bool fly = WheelsDown == 0 && vessel.srfSpeed > 40; if (!fly) { if (WheelsDown > 0) decoysOut = hosesOut = false; } float goal = fly && (decoysOut || hosesOut) ? 1 : 0; decoy = Mathf.MoveTowards(decoy, goal, Time.deltaTime / 4); if (decoy <= 0) { for (int i = 0; i < 2; i++) { if (lines[i] != null) lines[i].enabled = false; if (ends[i] != null) ends[i].SetActive(false); if (tow[i] != null) tow[i].localPosition = tow0[i]; thirsty[i] = null; } hoses = "In"; return; }
            float len = (hosesOut ? 26 : 90) * decoy; Vector3 back = -((Vector3)vessel.srf_velocity).normalized; if (hosesOut && Time.time > nextHose) { FindThirsty(); }
            for (int i = 0; i < 2; i++)
            {
                if (tow[i] == null) continue; if (lines[i] == null) { lines[i] = new GameObject("strato line").AddComponent<LineRenderer>(); lines[i].transform.SetParent(part.transform, false); lines[i].useWorldSpace = true; lines[i].positionCount = 10; lines[i].material = new Material(Shader.Find("KSP/Diffuse") ?? Shader.Find("Diffuse")) { color = new Color(.1f, .1f, .11f) }; ends[i] = GameObject.CreatePrimitive(PrimitiveType.Capsule); Destroy(ends[i].GetComponent<Collider>()); ends[i].GetComponent<Renderer>().material = new Material(Shader.Find("KSP/Diffuse") ?? Shader.Find("Diffuse")) { color = new Color(.45f, .47f, .48f) }; ends[i].transform.localScale = new Vector3(.35f, .7f, .35f); }
                Vector3 a = tow[i].parent.TransformPoint(tow0[i]), b = a + back * len - (Vector3)vessel.upAxis * len * .10f; if (thirsty[i] != null) b = PortOf(thirsty[i]); lines[i].enabled = true; lines[i].startWidth = lines[i].endWidth = hosesOut ? .16f : .05f; for (int k = 0; k < 10; k++) { float u = k / 9f; lines[i].SetPosition(k, Vector3.Lerp(a, b, u) - (Vector3)vessel.upAxis * (4 * u * (1 - u) * len * .04f)); } ends[i].SetActive(true); ends[i].transform.position = b; ends[i].transform.rotation = Quaternion.FromToRotation(Vector3.up, back); if (!hosesOut) tow[i].position = b;
            }
            if (!hosesOut) { hoses = "In"; return; } hoses = decoy < 1 ? "Going out" : thirsty.Any(v => v != null) ? "Giving fuel: " + string.Join(", ", thirsty.Where(v => v != null).Select(v => v.vesselName)) : "Out, nobody on it";
        }
        static Vector3 PortOf(Vessel v) { foreach (var p in v.parts) { var t = p.FindModelTransform("ProbeTransform"); if (t != null) return t.position; } return v.CoM; }
        /// <summary>An aircraft of our side that keeps its place close behind the tail gets a hose.</summary>
        void FindThirsty()
        {
            float dt = 1f; nextHose = Time.time + dt; if (decoy < 1) return; var wm = vessel.FindPartModuleImplementing<MissileFire>(); for (int i = 0; i < 2; i++) { var a = tow[i].parent.TransformPoint(tow0[i]); bool Fits(Vessel v) { if (v == null || v == vessel || v.packed || !v.loaded || v.LandedOrSplashed || v == thirsty[1 - i]) return false; var d = PortOf(v) - a; if (d.magnitude > hoseReach || Vector3.Dot(d, -Ahead) < 3 || ((Vector3)(v.srf_velocity - vessel.srf_velocity)).magnitude > 8) return false; var o = v.FindPartModuleImplementing<MissileFire>(); if (wm != null && o != null && wm.Team != null && o.Team != null && wm.Team.IsEnemy(o.Team)) return false; return v.FindPartModuleImplementing<ModuleEngines>() != null && Tanks(v).Any(r => r.amount < r.maxAmount * .995); } if (!Fits(thirsty[i])) thirsty[i] = FlightGlobals.VesselsLoaded.Where(Fits).OrderBy(v => (PortOf(v) - a).sqrMagnitude).FirstOrDefault(); if (thirsty[i] == null) continue; var mine = part.Resources["LiquidFuel"]; if (mine == null || mine.amount < mine.maxAmount * .12) { hosesOut = false; Say("No more fuel to give"); return; } double left = fuelRate * dt; foreach (var r in Tanks(thirsty[i])) { double g = System.Math.Min(System.Math.Min(left, r.maxAmount - r.amount), mine.amount); r.amount += g; mine.amount -= g; left -= g; if (left <= 0) break; } }
        }
        static IEnumerable<PartResource> Tanks(Vessel v) => v.parts.SelectMany(p => p.Resources.Cast<PartResource>()).Where(r => r.resourceName == "LiquidFuel" && r.flowState);

        // ---------------- armour: a blast near a fan hurts that fan, not the others
        [HarmonyPatch(typeof(ExplosionFx), nameof(ExplosionFx.CreateExplosion))]
        static class Patch_StratoBlast
        {
            static void Postfix(Vector3 position, float tntMassEquivalent)
            {
                if (All.Count == 0 || tntMassEquivalent <= .02f) return; float k = Mathf.Pow(tntMassEquivalent, 1f / 3f); foreach (var s in All) { if (s == null || s.vessel == null || s.vessel.packed || s.fans.Count < 4) continue; for (int i = 0; i < 4; i++) { float z = Mathf.Max(0, (s.FanAt(i) - position).magnitude - 4) / k; if (z < 3) s.HurtFan(i, (1 - z / 3) * Mathf.Clamp(k * .55f, .1f, 3) * (1 - s.armour)); } }
            }
        }
    }
}
