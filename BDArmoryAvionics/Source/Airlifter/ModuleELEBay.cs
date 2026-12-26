using BDArmory.Weapons.Missiles;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Sits next to a ModuleCargoBay and marks the missiles hanging in it as bay missiles, so BDArmory opens the doors by itself
    /// when one is picked. BDArmory looks for that only once at start, before the game has worked out what the bay covers.
    /// </summary>
    public class ModuleELEBay : PartModule
    {
        ModuleCargoBay bay; float next;
        public override void OnStart(StartState state) { bay = part.FindModuleImplementing<ModuleCargoBay>(); }
        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || bay == null || vessel == null || !vessel.loaded || Time.time < next) return;
            next = Time.time + 1f;
            foreach (var m in vessel.FindPartModulesImplementing<MissileBase>())
                if (m != null && !m.inCargoBay && m.part.airstreamShields.Contains(bay)) m.inCargoBay = true;
        }
    }
}
