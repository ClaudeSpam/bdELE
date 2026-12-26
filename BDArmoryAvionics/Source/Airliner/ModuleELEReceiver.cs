using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Bridge to the Automated Aerial Refueling System by IcecoveryStudio (CC BY-SA 4.0), which does the actual contact and fuel transfer.
    /// Found by name at run time, so this plugin also loads without it.
    /// </summary>
    public static class ELERefuel
    {
        const BindingFlags B = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        public static PartModule Find(Part p, string module) { foreach (PartModule m in p.Modules) if (m.moduleName == module) return m; return null; }
        public static bool Flag(PartModule m, string field) => m != null && m.GetType().GetField(field, B)?.GetValue(m) is bool b && b;
        public static void Call(PartModule m, string method) => m?.GetType().GetMethod(method, B, null, Type.EmptyTypes, null)?.Invoke(m, null);
        public static PartModule Boom(Vessel v) => v == null ? null : v.parts.Select(p => Find(p, "FuelBoom")).FirstOrDefault(m => m != null);
        public static bool Down(PartModule boom) => Flag(boom, "IsDeployed");
        public static void Lower(PartModule boom, bool down) => Call(boom, down ? "Activate" : "Deactivate");
        /// <summary>The boom tip, when the boom is out and nobody hangs on it.</summary>
        public static Transform Tip(Vessel v) { var b = Boom(v); return b != null && Down(b) ? b.part.FindModelTransform("Trigger") : null; }
    }

    /// <summary>
    /// Marks a refuelling part: the mod steers by each part's own physics body, so the one-piece aircraft must not absorb it.
    /// (SolidCraft leaves every part with a ModuleELE… module alone.)
    /// </summary>
    public class ModuleELEOwnBody : PartModule { }

    /// <summary>
    /// Flush refuelling port: one button finds the nearest tanker with its boom down, opens the door, makes the tanker the target
    /// and starts the hook-up. The door shuts by itself when the tank is full or the boom lets go.
    /// </summary>
    public class ModuleELEReceiver : PartModule
    {
        [KSPField] public float range = 60f;             // the pull only makes sense from close behind the tanker
        [KSPField] public string doorClip = "PortDoor";
        [KSPField(guiActive = true, guiName = "Refuelling")] public string status = "Shut";
        ModuleAnimateGeneric door; PartModule probe; bool busy; float since; public bool Busy => busy;

        public override void OnStart(StartState state)
        {
            door = part.FindModulesImplementing<ModuleAnimateGeneric>().FirstOrDefault(a => a.animationName == doorClip);
            probe = ELERefuel.Find(part, "FuelProbe"); if (probe == null) status = "Needs the refuelling mod";
        }
        void Door(bool open) { if (door != null && door.animTime > 0.5f != open && door.aniState != ModuleAnimateGeneric.animationStates.MOVING) door.Toggle(); }

        [KSPEvent(guiActive = true, guiName = "Take on fuel")]
        public void Begin()
        {
            if (busy) { Stop("Stopped"); return; }
            if (probe == null) return;
            Vessel best = null; float d = range;
            foreach (var v in FlightGlobals.VesselsLoaded)
            {
                if (v == vessel) continue; var tip = ELERefuel.Tip(v); if (tip == null) continue;
                float q = (tip.position - part.transform.position).magnitude; if (q < d) { d = q; best = v; }
            }
            if (best == null) { ScreenMessages.PostScreenMessage($"No tanker with its boom down within {range:0} m", 4f, ScreenMessageStyle.UPPER_CENTER); return; }
            FlightGlobals.fetch.SetVesselTarget(best, true); Door(true); busy = true; since = Time.time; Events["Begin"].guiName = "Break off"; status = "Closing in";
        }
        [KSPAction("Take on fuel")] public void BeginAction(KSPActionParam p) => Begin();

        void Stop(string why) { busy = false; if (ELERefuel.Flag(probe, "IsActivate")) ELERefuel.Call(probe, "Deactivate"); Door(false); Events["Begin"].guiName = "Take on fuel"; status = why; started = false; }
        bool started;
        public void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || !busy || vessel == null || vessel.packed) return;
            if (!started) { if (Time.time - since > 1.2f) { started = true; since = Time.time; ELERefuel.Call(probe, "Activate"); } return; }
            if (ELERefuel.Flag(probe, "IsContact")) status = "Fuel flowing";
            else if (!ELERefuel.Flag(probe, "IsActivate")) Stop(status == "Fuel flowing" ? "Finished" : "Lost the boom");
            else if (status == "Fuel flowing" || Time.time - since > 60f) Stop("Lost the boom");
        }
    }
}
