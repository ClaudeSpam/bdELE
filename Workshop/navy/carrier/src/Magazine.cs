using System.Collections; using System.Linq; using BDArmory.Avionics; using BDArmory.Control; using UnityEngine;
namespace ELESupercarrier
{
    /// <summary>
    /// Missiles of the ship's launcher. In their cells they are only shapes that belong to the ship. When her weapons are armed, the next one becomes
    /// a real missile in the same place, so BDArmory can aim and fire it; when she stands down again it turns back into stock.
    /// </summary>
    public class ModuleELECarrierMagazine : PartModule, IPartMassModifier, IPartCostModifier
    {
        [KSPField] public string missile = "ELE.ShipSAM", model = "BDArmoryAvionics/Parts/Destroyer/ShipSAM", use = "1,2,3,4,5,6,7,8", label = "Forward"; [KSPField] public int ready = 1; [KSPField] public float interval = 1.2f, standDown = 20f;
        [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Missiles"), UI_FloatRange(minValue = 0, maxValue = 8, stepIncrement = 1, scene = UI_Scene.Editor)] public float rounds = 8;
        [KSPField(isPersistant = true)] public int turn; [KSPField(guiActive = true, guiName = "Missiles")] public string status = "";
        AttachNode[] cell; GameObject[] shape; MissileFire wm; bool busy; float next, calm, unitMass = -1, unitCost; int failed;

        void Unit() { if (unitMass >= 0) return; var i = PartLoader.getPartInfoByName(missile); if (i == null) return; unitMass = i.partPrefab.mass; unitCost = i.cost; }
        public float GetModuleMass(float d, ModifierStagingSituation s) { Unit(); return rounds * Mathf.Max(0, unitMass); }
        public float GetModuleCost(float d, ModifierStagingSituation s) { Unit(); return rounds * unitCost; }
        public ModifierChangeWhen GetModuleMassChangeWhen() => ModifierChangeWhen.CONSTANTLY; public ModifierChangeWhen GetModuleCostChangeWhen() => ModifierChangeWhen.CONSTANTLY;

        public override void OnStart(StartState s)
        {
            cell = use.Split(',').Select(i => part.FindAttachNode("cell" + i.Trim())).ToArray(); shape = new GameObject[cell.Length]; Fields[nameof(rounds)].guiName = Fields[nameof(status)].guiName = label + " missiles";
            var vls = part.FindModuleImplementing<ModuleELEVLS>(); if (vls != null) vls.Fields["status"].guiActive = vls.Fields["status"].guiActiveEditor = false;       // counts real parts only
            for (int i = 0; i < cell.Length; i++)
            {
                if (cell[i] == null) continue; var g = GameDatabase.Instance.GetModel(model); if (g == null) { Debug.LogWarning("[ELE carrier]: no model " + model); break; }
                foreach (var c in g.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c); g.name = "shape" + i; g.transform.SetParent(part.transform, false); g.transform.localPosition = cell[i].position + new Vector3(0, 0, -2.05f); g.transform.localRotation = Quaternion.LookRotation(Vector3.back, Vector3.up); shape[i] = g;
            }
            wm = part.FindModuleImplementing<MissileFire>(); next = Time.time + 3f; if (HighLogic.LoadedSceneIsEditor && Fields[nameof(rounds)].uiControlEditor is UI_FloatRange u) u.onFieldChanged = (a, b) => Show(); Show();
        }
        bool Full(int i) => cell[i] != null && cell[i].attachedPart != null; int Held() { int n = 0; for (int i = 0; i < cell.Length; i++) if (Full(i)) n++; return n; }
        /// <summary>The stock stands in the cells that will be used next.</summary>
        void Show() { int left = (int)rounds; for (int k = 0; k < cell.Length; k++) { int i = (turn + k) % cell.Length; if (shape[i] == null) continue; bool on = left > 0 && !Full(i) && part.State != PartStates.DEAD; if (on) left--; if (shape[i].activeSelf != on) shape[i].SetActive(on); } }

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || cell == null || busy || Time.time < next || vessel == null || vessel.packed) return; next = Time.time + .4f;
            bool armed = wm != null && (wm.guardMode || wm.isArmed); if (armed) calm = Time.time; int held = Held(); status = failed > 4 ? "Jammed" : $"{rounds + held:F0}" + (held > 0 ? $", {held} ready" : ""); Show();
            if (armed && rounds >= 1 && held < ready && failed < 5) { for (int k = 0; k < cell.Length; k++) { int i = (turn + k) % cell.Length; if (cell[i] == null || Full(i)) continue; StartCoroutine(Load(i)); return; } }
            if (!armed && held > 0 && Time.time - calm > standDown) for (int i = cell.Length - 1; i >= 0; i--) if (Full(i)) { var p = cell[i].attachedPart; var ml = p.FindModuleImplementing<BDArmory.Weapons.Missiles.MissileBase>(); if (ml == null || ml.HasFired) continue; p.Die(); cell[i].attachedPart = null; rounds++; turn = i; wm?.UpdateList(); Show(); return; }
        }
        IEnumerator Load(int i)
        {
            busy = true; var n = cell[i]; var o = n.orientation.normalized; var h = new Hardpoint { parent = part, node = n.id, at = n.position, outward = o, nose = o, axial = true, asBuilt = missile };
            yield return StartCoroutine(Hardpoints.Create(missile, h));
            if (h.held != null && h.held.parent == part) { rounds--; turn = (i + 1) % cell.Length; failed = 0; } else { failed++; Debug.LogWarning($"[ELE carrier]: could not make {missile} ready in cell {n.id}"); }
            Show(); busy = false; next = Time.time + interval;
        }
        void OnDestroy() { if (shape != null) foreach (var g in shape) if (g != null) Destroy(g); }
    }
}
