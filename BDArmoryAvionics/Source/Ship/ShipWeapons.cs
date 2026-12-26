using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using BDArmory.Radar;
using BDArmory.Weapons.Missiles;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Vertical launcher. Every cell carries one missile as a real part. When BDArmory fires it, the shot waits until that cell's lid is
    /// open; the missile then leaves without touching the ship, and the lid shuts behind it.
    /// </summary>
    public class ModuleELEVLS : PartModule
    {
        [KSPField] public int cells = 8;
        [KSPField] public float openAngle = 105f;
        [KSPField] public float openTime = 0.55f;
        [KSPField] public float clearTime = 5f;        // seconds during which the missile cannot hit its own ship
        [KSPField] public float tipTime = 0.45f, tipRate = 130f, tipLoft = 8f;      // seconds of straight climb, degrees a second, degrees above the target
        [KSPField(guiActive = true, guiActiveEditor = true, guiName = "Cells")] public string status = "";
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Lids"), UI_Toggle(disabledText = "Shut", enabledText = "Open", scene = UI_Scene.All)] public bool allOpen;

        [KSPField] public bool sideways;               // lids open to port and starboard, odd cells to starboard
        [KSPField] public float gasSpeed = 24f;        // metres a second at which gas carries a missile up to the surface

        Transform[] lid; float[] now, until; readonly HashSet<MissileLauncher> waiting = new();

        public override void OnStart(StartState state)
        {
            lid = Enumerable.Range(1, cells).Select(i => part.FindModelTransform("lid" + i)).ToArray(); now = new float[cells]; until = new float[cells];
        }
        int CellOf(Part p) { var n = part.FindAttachNodeByPart(p); return n != null && n.id.StartsWith("cell") && int.TryParse(n.id.Substring(4), out int i) ? i - 1 : -1; }

        /// <summary>True if the shot has to wait; it is then fired as soon as the lid is up.</summary>
        public bool Hold(MissileLauncher ml)
        {
            int c = CellOf(ml.part); if (c < 0 || c >= cells || lid[c] == null) return false;
            until[c] = Time.time + 3.5f;
            if (now[c] >= 0.98f) { Clear(ml); return false; }
            if (waiting.Add(ml)) StartCoroutine(Fire(ml, c));
            return true;
        }
        IEnumerator Fire(MissileLauncher ml, int c)
        {
            while (now[c] < 0.98f) yield return new WaitForFixedUpdate();
            waiting.Remove(ml);
            if (ml != null && ml.part != null && ml.vessel == vessel && !ml.HasFired) ml.FireMissile();
        }
        void Clear(MissileLauncher ml)
        {
            var mine = ml.part.GetComponentsInChildren<Collider>(true).Where(k => !k.isTrigger).ToList();
            var ship = vessel.parts.Where(p => p != ml.part).SelectMany(p => p.GetComponentsInChildren<Collider>(true)).Where(k => !k.isTrigger).ToList();
            float deep = -(float)FlightGlobals.getAltitudeAtPos(ml.part.transform.position); if (deep > 0.5f) { ml.dropTime = (deep + 6f) / gasSpeed; StartCoroutine(Rise(ml)); }
            StartCoroutine(Pass(mine, ship)); StartCoroutine(TipOver(ml)); StartCoroutine(Ghost(ml));
        }
        /// <summary>Nothing can touch the missile until it is out of the cell and past its neighbours.</summary>
        IEnumerator Ghost(MissileLauncher ml)
        {
            float t0 = Time.time;
            while (ml != null && ml.part != null && Time.time - t0 < 0.7f)
            {
                if (ml.part.rb != null) ml.part.rb.detectCollisions = false;
                yield return new WaitForFixedUpdate();
            }
            if (ml != null && ml.part != null && ml.part.rb != null) ml.part.rb.detectCollisions = true;
        }
        /// <summary>Under water the missile rides a bubble of gas straight up; its motor lights in the air.</summary>
        IEnumerator Rise(MissileLauncher ml)
        {
            float t0 = Time.time; while (ml != null && ml.vessel == vessel && Time.time - t0 < 2f) yield return new WaitForFixedUpdate();
            t0 = Time.time;
            while (ml != null && ml.part != null && Time.time - t0 < 30f)
            {
                if (ml.vessel == null || ml.vessel == vessel || ml.part.rb == null) { if (Time.time - t0 > 3f) yield break; yield return new WaitForFixedUpdate(); continue; }   // not yet its own craft
                ml.part.rb.drag = 0f; var up = (Vector3)ml.vessel.upAxis; var rb = ml.part.rb; float h = (float)FlightGlobals.getAltitudeAtPos(ml.part.transform.position); if (h > 5f) yield break;
                var still = (Vector3)ml.vessel.srf_velocity - ml.vessel.rb_velocity; ml.part.buoyancy = 0f;     // lateral drift dies out on the way
                var side = Vector3.ProjectOnPlane(rb.velocity + still, up) * 0.97f; rb.velocity = up * gasSpeed + side - still; rb.angularVelocity = Vector3.zero;
                rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, Quaternion.FromToRotation(ml.GetForwardTransform(), up) * rb.rotation, 40f * Time.fixedDeltaTime));
                yield return new WaitForFixedUpdate();
            }
        }
        /// <summary>Turns an air-defence missile towards its target just above the deck, while it is still slow, so a low target is not overflown.</summary>
        IEnumerator TipOver(MissileLauncher ml)
        {
            if (ml.homingType != "aam") yield break;
            float t0 = Time.time; while (ml != null && (!ml.HasFired || ml.vessel == vessel) && Time.time - t0 < 2f) yield return new WaitForFixedUpdate();
            t0 = Time.time;
            while (ml != null && ml.part != null && ml.part.rb != null && ml.vessel != vessel && Time.time - t0 < tipTime + 2f)
            {
                yield return new WaitForFixedUpdate();
                if (Time.time - t0 < tipTime || ml == null || ml.part == null || ml.part.rb == null || !ml.TargetAcquired) continue;
                Vector3 up = (ml.part.transform.position - (Vector3)vessel.mainBody.position).normalized, to = (ml.TargetPosition - ml.part.transform.position).normalized, nose = ml.GetForwardTransform();
                Vector3 flat = Vector3.ProjectOnPlane(to, up).normalized; float el = Mathf.Max(Mathf.Asin(Mathf.Clamp(Vector3.Dot(to, up), -1, 1)) * Mathf.Rad2Deg + tipLoft, tipLoft + 4f);
                Vector3 want = el > 85f || flat == Vector3.zero ? to : (Quaternion.AngleAxis(el, Vector3.Cross(flat, up)) * flat).normalized;
                if (Vector3.Angle(nose, want) < 3f) yield break;
                var turn = Quaternion.FromToRotation(nose, Vector3.RotateTowards(nose, want, tipRate * Mathf.Deg2Rad * Time.fixedDeltaTime, 0f));
                var rb = ml.part.rb; Vector3 v = (Vector3)ml.vessel.srf_velocity; rb.MoveRotation(turn * rb.rotation); rb.velocity += turn * v - v; rb.angularVelocity = Vector3.zero;
            }
        }
        IEnumerator Pass(List<Collider> a, List<Collider> b)
        {
            // KSP sets these again when the missile becomes its own craft, so repeat it for the first moments
            for (float t = 0; t < clearTime; t += Time.fixedDeltaTime)
            {
                if (t < 0.4f) foreach (var x in a) foreach (var y in b) if (x != null && y != null) Physics.IgnoreCollision(x, y, true);
                yield return new WaitForFixedUpdate();
            }
            foreach (var x in a) foreach (var y in b) if (x != null && y != null) Physics.IgnoreCollision(x, y, false);
        }

        void Update()
        {
            if (lid == null) return;
            for (int i = 0; i < cells; i++)
            {
                if (lid[i] == null) continue;
                float goal = allOpen || Time.time < until[i] ? 1f : 0f; if (now[i] == goal) continue;
                now[i] = Mathf.MoveTowards(now[i], goal, Time.deltaTime / (goal > 0 ? openTime : 1.6f));
                float s = now[i] * now[i] * (3 - 2 * now[i]); lid[i].localRotation = sideways ? Quaternion.Euler(0, (i % 2 == 0 ? -1 : 1) * openAngle * s, 0) : Quaternion.Euler((i < cells / 2 ? -1 : 1) * openAngle * s, 0, 0);
            }
            if (Time.frameCount % 30 == 0) { int n = part.children.Count(p => CellOf(p) >= 0); status = $"{n} of {cells} loaded"; }
        }
        [KSPAction("Open or shut all lids")] public void LidAction(KSPActionParam p) => allOpen = !allOpen;
    }

    /// <summary>Deck torpedo tubes: compressed air throws the torpedo over the side; its motor starts in the water.</summary>
    public class ModuleELETubes : PartModule
    {
        [KSPField] public float throwSpeed = 12f;
        [KSPField] public float clearTime = 0.9f;      // seconds during which it cannot catch on tube, rail or hull
        [KSPField(guiActive = true, guiActiveEditor = true, guiName = "Torpedoes")] public string status = "";

        public void Throw(MissileLauncher ml) => StartCoroutine(Go(ml));
        IEnumerator Go(MissileLauncher ml)
        {
            Vector3 along = ml.GetForwardTransform(), up = (part.transform.position - (Vector3)vessel.mainBody.position).normalized; bool thrown = false; float t0 = Time.time;
            while (ml != null && ml.part != null && Time.time - t0 < clearTime)
            {
                var rb = ml.part.rb;
                if (rb != null)
                {
                    rb.detectCollisions = false;
                    if (!thrown && ml.HasFired && ml.vessel != vessel) { rb.velocity = part.Rigidbody.velocity + along * throwSpeed + up * 1.5f; rb.angularVelocity = Vector3.zero; thrown = true; }
                }
                yield return new WaitForFixedUpdate();
            }
            if (ml != null && ml.part != null && ml.part.rb != null) ml.part.rb.detectCollisions = true;
        }
        void Update() { if (Time.frameCount % 30 == 0) status = $"{part.children.Count(p => p.FindModuleImplementing<MissileLauncher>() != null)} of 3 loaded"; }
    }

    [HarmonyPatch(typeof(MissileLauncher), nameof(MissileLauncher.FireMissile))]
    static class Patch_MissileLauncher_VLS
    {
        static bool Prefix(MissileLauncher __instance)
        {
            var p = __instance.part != null ? __instance.part.parent : null; if (p == null || __instance.HasFired || __instance.launched) return true;
            var bow = p.FindModuleImplementing<ModuleELESubTubes>(); if (bow != null && bow.Hold(__instance)) return false;
            var tubes = p.FindModuleImplementing<ModuleELETubes>(); if (tubes != null) { tubes.Throw(__instance); return true; }
            var v = p.FindModuleImplementing<ModuleELEVLS>(); return v == null || !v.Hold(__instance);
        }
    }

    /// <summary>Winch with a long cable and a listening body behind the ship. The passive sonar only hears while it is out.</summary>
    public class ModuleELETowedArray : PartModule
    {
        [KSPField] public float length = 90f;
        [KSPField] public float speed = 9f;
        [KSPField(isPersistant = true, guiActive = true, guiName = "Towed array"), UI_Toggle(disabledText = "Stowed", enabledText = "Streamed", scene = UI_Scene.Flight)] public bool streamed;
        [KSPField(isPersistant = true)] public float paid;
        [KSPField(guiActive = true, guiName = "Cable", guiFormat = "F0", guiUnits = " m")] public float cableOut;
        Transform cable, fish; ModuleRadar ears; bool on;

        public override void OnStart(StartState state) { cable = part.FindModelTransform("cable"); fish = part.FindModelTransform("fish"); ears = part.FindModuleImplementing<ModuleRadar>(); Pose(); }
        [KSPAction("Stream or recover array")] public void ArrayAction(KSPActionParam p) => streamed = !streamed;
        void Pose()
        {
            if (cable == null || fish == null) return;
            bool show = paid > 0.5f; cable.gameObject.SetActive(show); fish.gameObject.SetActive(show); cable.localScale = new Vector3(1, Mathf.Max(0.01f, paid), 1);
            float dip = Mathf.Asin(Mathf.Clamp(9f / Mathf.Max(9.5f, paid), 0, 0.9f)) * Mathf.Rad2Deg; var q = Quaternion.Euler(-dip, 0, 0);   // hangs about nine metres down
            cable.localRotation = q; fish.localPosition = cable.localPosition + q * Vector3.down * paid;
        }
        void Update()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed) return;
            float was = paid; paid = Mathf.MoveTowards(paid, streamed && vessel.Splashed ? length : 0, speed * Time.deltaTime); cableOut = paid; if (paid != was) Pose();
            bool want = paid >= length * 0.98f; if (ears == null || want == on) return;
            on = want; if (want) ears.EnableRadar(); else ears.DisableRadar();
        }
    }
}
