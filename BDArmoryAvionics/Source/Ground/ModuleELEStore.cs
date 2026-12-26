using System.Collections;
using System.Linq;
using UnityEngine;
using BDArmory.Control;
using BDArmory.WeaponMounts;
using BDArmory.Weapons;

namespace BDArmory.Avionics
{
    /// <summary>Missiles kept as stock inside a one-part launcher, as on the warships. Only the next few are real parts, so a full launcher costs almost nothing.</summary>
    public class ModuleELEStore : PartModule, IPartMassModifier, IPartCostModifier
    {
        [KSPField] public string kinds = "", use = "1,2", label = "", prefix = "cell";      // missiles it can take, and its cell nodes
        [KSPField] public string fits = "";                                  // for a launcher whose tubes change size: missile,diameter,length,tubes,cap,hangs; one after another
        [KSPField] public bool hang;                                         // hangs under the node like on a wing, instead of standing on it
        [KSPField] public bool sleep = true;                                 // a parked, unwatched launcher stays a single part
        [KSPField] public int ready = 2, maxRounds = 2;
        [KSPField] public float interval = 2f;                               // seconds between two missiles being made ready
        [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Missiles inside"), UI_ChooseOption(scene = UI_Scene.Editor)] public string missile = "";
        [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Rounds"), UI_FloatRange(minValue = 0, maxValue = 8, stepIncrement = 1, scene = UI_Scene.Editor)] public float rounds = 2;
        [KSPField(isPersistant = true)] public int turn;
        [KSPField(guiActive = true, guiName = "Magazine")] public string status = "";
        AttachNode[] node; bool busy; float next, unitMass, unitCost; string known; int failed; MissileTurret mount; Transform rail; Pose[] seat; Vector3 noseOn;

        void Unit() { if (known == missile) return; known = missile; var i = PartLoader.getPartInfoByName(missile); unitMass = i != null ? i.partPrefab.mass : 0; unitCost = i != null ? i.cost : 0; }
        public float GetModuleMass(float d, ModifierStagingSituation s) { Unit(); return rounds * unitMass; }
        public ModifierChangeWhen GetModuleMassChangeWhen() => ModifierChangeWhen.CONSTANTLY;
        public float GetModuleCost(float d, ModifierStagingSituation s) { Unit(); return rounds * unitCost; }
        public ModifierChangeWhen GetModuleCostChangeWhen() => ModifierChangeWhen.CONSTANTLY;
        public int Held => node == null ? 0 : node.Count(n => n != null && n.attachedPart != null);
        public int Left => (int)rounds + Held;

        ModuleELECarrier tubes; string fitted;
        /// <summary>Sets the launcher's tubes for the chosen missile.</summary>
        void Fit(bool resize)
        {
            if (fits == "") return; tubes = part.FindModuleImplementing<ModuleELECarrier>(); var f = fits.Split(';').Select(x => x.Split(',').Select(y => y.Trim()).ToArray()).FirstOrDefault(x => x[0] == missile); fitted = missile; if (tubes == null || f == null) return;
            hang = f[5] == "1"; prefix = hang ? "tubeRail" : "tube"; if (resize) { tubes.diameter = float.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture); tubes.length = float.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture); tubes.tubes = f[3]; tubes.cap = f[4]; tubes.Resize(); rounds = tubes.TubeCount; }
            use = tubes.TubeCount == 2 ? "1,2" : "1"; ready = tubes.TubeCount;
        }
        void Update() { if (fits != "" && HighLogic.LoadedSceneIsEditor && fitted != null && fitted != missile) { Fit(true); MonoUtilities.RefreshContextWindows(part); } else if (tubes != null && HighLogic.LoadedSceneIsEditor && rounds > tubes.TubeCount) rounds = tubes.TubeCount; }

        public override void OnStart(StartState s)
        {
            if (fits != "") { var k0 = fits.Split(';').Select(x => x.Split(',')[0].Trim()).Where(x => PartLoader.getPartInfoByName(x) != null).ToList(); kinds = string.Join(",", k0); if (missile == "" && k0.Count > 0) missile = k0[0]; Fit(false); }
            node = use.Split(',').Select(i => part.FindAttachNode(prefix + i.Trim())).ToArray(); mount = part.FindModuleImplementing<MissileTurret>();
            rail = mount != null ? part.FindModelTransform(mount.finalTransformName) : null;                  // the tubes turn with the launcher: remember where each sits on it
            if (rail != null) noseOn = rail.InverseTransformDirection(part.transform.up);
            if (rail != null) seat = node.Select(n => n == null ? Pose.identity : new Pose(rail.InverseTransformPoint(part.transform.TransformPoint(n.position)), Quaternion.LookRotation(rail.InverseTransformDirection(part.transform.TransformDirection(n.orientation))))).ToArray();
            var k = kinds.Split(',').Select(x => x.Trim()).Where(x => PartLoader.getPartInfoByName(x) != null).ToArray(); if ((missile == "" || PartLoader.getPartInfoByName(missile) == null) && k.Length > 0) missile = k[0];
            if (label != "") { Fields[nameof(missile)].guiName = label; Fields[nameof(rounds)].guiName = label + " carried"; Fields[nameof(status)].guiName = label; }
            if (Fields[nameof(missile)].uiControlEditor is UI_ChooseOption u) { u.options = k; u.display = k.Select(Hardpoints.Title).ToArray(); }
            if (Fields[nameof(rounds)].uiControlEditor is UI_FloatRange f) f.maxValue = maxRounds;
            next = Time.time + 3f;
        }
        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || node == null || busy || Time.time < next || vessel == null || vessel.packed) return; next = Time.time + interval;
            int held = Held; status = failed > 4 ? "Jammed" : $"{rounds + held:F0} left";
            if (rounds < 1 || held >= ready || failed > 4) return; if (sleep && !Watched()) return;
            for (int i = 0; i < node.Length; i++) { int c = (turn + i) % node.Length; if (node[c] == null || node[c].attachedPart != null) continue; StartCoroutine(Load(c)); return; }
        }
        MissileFire wm;
        bool Watched() { if (vessel.isActiveVessel) return true; if (wm == null || wm.vessel != vessel) wm = vessel.FindPartModuleImplementing<MissileFire>(); return wm != null && wm.guardMode; }
        IEnumerator Load(int c)
        {
            busy = true; var n = node[c]; var o = n.orientation.normalized; var p = n.position; Vector3 nose = Vector3.up;
            if (rail != null) { p = part.transform.InverseTransformPoint(rail.TransformPoint(seat[c].position)); o = part.transform.InverseTransformDirection(rail.TransformDirection(seat[c].rotation * Vector3.forward)); nose = part.transform.InverseTransformDirection(rail.TransformDirection(noseOn)); }
            var h = hang ? new Hardpoint { parent = part, node = n.id, at = p, outward = o, nose = nose, asBuilt = missile } : new Hardpoint { parent = part, node = n.id, at = p, outward = o, nose = o, axial = true, asBuilt = missile };
            rounds--;                                        // its weight moves from the stock to the part
            yield return StartCoroutine(Hardpoints.Create(missile, h));
            if (h.held != null && h.held.parent == part) { turn = (c + 1) % node.Length; failed = 0; if (mount != null) mount.UpdateMissileChildren(); }
            else { rounds++; failed++; Debug.LogWarning($"[ELE store]: could not ready {missile} on {vessel?.vesselName}"); }
            busy = false; next = Time.time + interval;
        }
    }
}
