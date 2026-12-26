// Launcher magazine: the missiles are kept as stock inside the launcher and become real parts only shortly before they are fired.
using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine; using BDArmory.Avionics; using BDArmory.Weapons.Missiles;
#if AMPHIB
namespace ELEAmphib { public class ModuleELEAmphibMagazine
#else
namespace ELEStealthDestroyer { public class ModuleELEMagazine
#endif
  : PartModule, IPartMassModifier, IPartCostModifier {
    [KSPField] public string kinds = "ELE.ShipZenith,ELE.ShipPike,ELE.ShipCruise";
    [KSPField] public string use = "1,2,3,4,5,6,7,8", label = ""; int cells; [KSPField] public int ready = 2;                                    // cells of the launcher; missiles kept as real parts, able to fire at once
    [KSPField] public float interval = 1.2f;                                      // seconds between two missiles being made ready
    [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Missiles inside"), UI_ChooseOption(scene = UI_Scene.Editor)] public string missile = "ELE.ShipZenith";
    [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Rounds"), UI_FloatRange(minValue = 0, maxValue = 8, stepIncrement = 1, scene = UI_Scene.Editor)] public float rounds = 8;
    [KSPField(isPersistant = true)] public int turn;                              // next cell
    [KSPField(guiActive = true, guiName = "Magazine")] public string status = "";
    AttachNode[] node; bool busy; float next, unitMass, unitCost; string known; int failed;

    void Unit() { if (known == missile) return; known = missile; var i = PartLoader.getPartInfoByName(missile); unitMass = i != null ? i.partPrefab.mass : 0; unitCost = i != null ? i.cost : 0; }
    public float GetModuleMass(float d, ModifierStagingSituation s) { Unit(); return rounds * unitMass; }
    public ModifierChangeWhen GetModuleMassChangeWhen() => ModifierChangeWhen.CONSTANTLY;
    public float GetModuleCost(float d, ModifierStagingSituation s) { Unit(); return rounds * unitCost; }
    public ModifierChangeWhen GetModuleCostChangeWhen() => ModifierChangeWhen.CONSTANTLY;

    public override void OnStart(StartState s) { if (missile == "ELE.ShipSAM") missile = kinds.Split(',')[0];   /* ships saved with the old Kestrel */
      node = use.Split(',').Select(i => part.FindAttachNode("cell" + i.Trim())).ToArray(); cells = node.Length;
      if (label != "") { Fields[nameof(missile)].guiName = label + " missiles"; Fields[nameof(rounds)].guiName = label + " rounds"; Fields[nameof(status)].guiName = label + " magazine"; }
      var k = kinds.Split(','); if (Fields[nameof(missile)].uiControlEditor is UI_ChooseOption u) { u.options = k; u.display = k.Select(Hardpoints.Title).ToArray(); }
      next = Time.time + 3f; }

    void FixedUpdate() {
      if (!HighLogic.LoadedSceneIsFlight || node == null || busy || Time.time < next || vessel == null || vessel.packed) return; next = Time.time + interval;
      int held = 0; for (int i = 0; i < cells; i++) if (node[i] != null && node[i].attachedPart != null) held++;
      status = failed > 4 ? "Jammed" : $"{rounds + held:F0} missiles";
      if (rounds < 1 || held >= ready || failed > 4) return;
      for (int i = 0; i < cells; i++) { int c = (turn + i) % cells; if (node[c] == null || node[c].attachedPart != null) continue; StartCoroutine(Load(c)); return; } }

    IEnumerator Load(int c) {
      busy = true; var n = node[c]; var o = n.orientation.normalized; var ship = vessel;
      var h = new Hardpoint { parent = part, node = n.id, at = n.position, outward = o, nose = o, axial = true, asBuilt = missile };
      rounds--;                                                                    // its weight moves from the stock to the part
      yield return StartCoroutine(Hardpoints.Create(missile, h));
      if (h.held != null && h.held.parent == part) { turn = (c + 1) % cells; failed = 0; } else { rounds++; failed++; Debug.LogWarning($"[ELE magazine]: could not ready {missile} on {ship?.vesselName}"); }
      busy = false; next = Time.time + interval; }
  }
}
