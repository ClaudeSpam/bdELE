// Missile Foundry: firing a missile that is the first part of its craft. KSP can only separate a part from its parent, and a first part has none,
// so here everything attached to the missile lets go of it instead. The player stays with that, and the missile flies off on its own.
using System;
using BDArmory.Weapons.Missiles;
using HarmonyLib;
using UnityEngine;
namespace MissileFoundry
{
    [KSPAddon(KSPAddon.Startup.MainMenu, true)]
    public class FirstPart : MonoBehaviour
    {
        static Part alone; // the missile being fired right now; it already is a vessel of its own
        void Start()
        {
            try
            {
                var h = new Harmony("MissileFoundry.FirstPart"); var me = typeof(FirstPart); h.Patch(AccessTools.Method(typeof(MissileLauncher), "FireMissile", new Type[0]), new HarmonyMethod(me, "Before"), null, null, new HarmonyMethod(me, "After"));
                h.Patch(AccessTools.Method(typeof(Part), "decouple", new[] { typeof(float) }), new HarmonyMethod(me, "Separate"));
                h.Patch(AccessTools.Method(typeof(ModuleMissileRearm), "SpawnMissile"), new HarmonyMethod(me, "Pack"), null, null, new HarmonyMethod(me, "Unpack"));
            }
            catch (Exception e) { Debug.LogError("[MissileFoundry] missiles that are the first part of a craft will not separate cleanly: " + e); }
        }
        /// <summary>The design a released warhead takes on while it is being made; null at all other times.</summary>
        public static string Carried;
        static void Pack(ModuleMissileRearm __instance) { var m = __instance.part ? __instance.part.FindModuleImplementing<ModuleFoundryMissile>() : null; if (m == null || m.Plan == null || !m.D.Carries) return; var one = Payload.One(m.D); if (one != null) Carried = DesignText.Write(one); }
        static void Unpack() { Carried = null; }
        static void Before(MissileLauncher __instance)
        {
            var q = __instance.part; if (!__instance.HasFired && !__instance.launched && q != null && q.parent != null && q.FindModuleImplementing<ModuleFoundryMissile>() != null) { var low = q.attachNodes.Find(n => n.id == "bottom"); if (low != null && low.attachedPart != null && low.attachedPart != q.parent) low.attachedPart.decouple(); } // whatever sits on its tail stays behind
            var ml = __instance; var p = ml.part; if (ml.HasFired || ml.launched || p == null || p.parent != null || p.vessel == null || p.vessel.rootPart != p || p.FindModuleImplementing<ModuleFoundryMissile>() == null) return;
            var was = p.vessel; bool mine = was.isActiveVessel; string name = was.vesselName; Vessel stay = null; foreach (var c in p.children.ToArray()) { c.decouple(); if (c.vessel != null && c.vessel != was && (stay == null || c.vessel.parts.Count > stay.parts.Count)) stay = c.vessel; }
            alone = p; if (stay == null) return; stay.vesselName = name; ml.SourceVessel = stay; if (mine) FlightGlobals.ForceSetActiveVessel(stay);
        }
        static void After() { alone = null; }
        static bool Separate(Part __instance) { return alone == null || __instance != alone; }
    }
}
