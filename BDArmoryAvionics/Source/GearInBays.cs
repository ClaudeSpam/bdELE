using ModuleWheels;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// The game will not lower landing gear that lies inside a closed bay, and only says so in a short message: a jet whose folded legs share the belly with its
    /// weapon bay then lands on its belly. Our gear has its own doors, so it may always come down, also on craft saved before the part files said so.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class GearInBays : MonoBehaviour
    {
        void Start() { GameEvents.onVesselGoOffRails.Add(Free); GameEvents.onVesselLoaded.Add(Free); foreach (var v in FlightGlobals.VesselsLoaded) Free(v); }
        void OnDestroy() { GameEvents.onVesselGoOffRails.Remove(Free); GameEvents.onVesselLoaded.Remove(Free); }
        void Free(Vessel v)   // not static: the game cannot take a static method as an event handler
        {
            if (v == null || v.parts == null) return;
            foreach (var p in v.parts) if (p != null && p.partInfo != null && p.partInfo.name.StartsWith("ELE.")) foreach (var d in p.FindModulesImplementing<ModuleWheelDeployment>()) if (!d.shieldedCanDeploy) { d.shieldedCanDeploy = true; Debug.Log($"[BDArmoryAvionics]: gear {p.partInfo.name} on {v.vesselName} may come down inside a bay"); }
        }
    }
}
