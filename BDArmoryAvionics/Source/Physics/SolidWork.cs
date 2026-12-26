using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// The per-part code of merged craft. KSP runs every part's bookkeeping (weight, heat limits, pressure limits, module calls) every
    /// step. For a merged part none of whose modules asks to be called, that is the same answer each time, so those parts take turns.
    /// The craft being flown keeps its frame updates (mouse, right-click windows); heat runs at KSP's own coarser step elsewhere.
    /// </summary>
    static class SolidWork
    {
        const int Turns = 8; static int HeatTurns => craft.Count < 40 ? 4 : 8;
        class Idle { public bool step, frame; public int turn; }
        static readonly Dictionary<Part, Idle> idle = new(); static readonly HashSet<Vessel> craft = new(); static readonly Dictionary<Type, (bool step, bool frame)> asks = new();
        static int next; public static int Steps, Frames;

        static (bool step, bool frame) Asks(Type t)
        {
            if (asks.TryGetValue(t, out var a)) return a; var none = Type.EmptyTypes;
            bool Own(string n) => t.GetMethod(n, none)?.DeclaringType != typeof(PartModule);
            return asks[t] = (Own("OnFixedUpdate"), Own("OnUpdate"));
        }
        public static void Add(Part p)
        {
            var i = new Idle { step = p.protoModuleCrew.Count == 0 && p.GetType() == typeof(Part), frame = p.protoModuleCrew.Count == 0 && p.GetType() == typeof(Part), turn = next++ % Turns };
            foreach (PartModule m in p.Modules) { var a = Asks(m.GetType()); if (m is Weapons.Missiles.MissileLauncher l && l.reloadableRail == null) a.step = false;     // does nothing until fired, and has its own body by then
                if (a.step) i.step = false; if (a.frame) i.frame = false; }
            if (i.step || i.frame) idle[p] = i; if (p.vessel != null) craft.Add(p.vessel);
        }
        public static void Remove(Part p) { LightCraft.Leaves(p); Wake(p); idle.Remove(p); }
        public static void Forget(Vessel v) { craft.Remove(v); CrowdTurns.Forget(v); }
        public static void Clear() { idle.Clear(); craft.Clear(); asleep.Clear(); beds.Clear(); CrowdTurns.Clear(); }
        /// <summary>Counts physics steps. Working it out from the clock goes wrong when the step length changes.</summary>
        public static int Tick { get { if (Time.fixedTime != tickAt) { tickAt = Time.fixedTime; tick++; } return tick; } } static float tickAt = -1; static int tick;
        public static int Craft => craft.Count; public static bool Has(Vessel v) => craft.Contains(v);

        // ---- parts with nothing to do in either loop are switched off, and called by hand on their turn ----
        static readonly HashSet<Part> asleep = new(); static readonly List<Part> beds = new(); static int stepAt, frameAt;
        public static int Asleep => asleep.Count; static int Rest => craft.Count < 40 ? Turns : 2 * Turns;
        /// <summary>No module on it that still wants to be called.</summary>
        public static bool CanRest(Part p) { if (p.protoModuleCrew.Count > 0 || p.GetType() != typeof(Part) || p == p.vessel.rootPart) return false; foreach (PartModule m in p.Modules) { if (!m.enabled || m is Weapons.Missiles.MissileLauncher) continue; var a = Asks(m.GetType()); if (a.step || a.frame) return false; } return true; }
        internal static void Sleep(Part p) { if (!asleep.Add(p)) return; beds.Add(p); p.enabled = false; Part.allParts.AddUnique(p); Glow(p, false); }
        internal static void Wake(Part p) { if (!asleep.Remove(p)) return; beds.Remove(p); if (p != null) { p.enabled = true; Glow(p, true); } }
        static void Glow(Part p, bool on) { var h = p.highlighter; if (h != null) h.enabled = on; }
        /// <summary>Every half second: craft being flown are awake, others asleep.</summary>
        public static void Beds()
        {
            for (int i = beds.Count - 1; i >= 0; i--) { var p = beds[i]; if (p == null) { asleep.Remove(p); beds.RemoveAt(i); } else if (p.vessel == null || p.vessel == FlightGlobals.ActiveVessel || p.vessel.packed || p.State == PartStates.DEAD || Craft < 10) Wake(p); }
            if (Craft < 10) return; foreach (var i in idle) { var p = i.Key; if (i.Value.step && i.Value.frame && p != null && p.vessel != null && !p.vessel.packed && p.vessel != FlightGlobals.ActiveVessel && p.State != PartStates.DEAD && p.started && !asleep.Contains(p)) Sleep(p); }
        }
        public static void WakeAll(Vessel v) { if (v != null) foreach (var p in v.parts) Wake(p); }
        public static void Step() { int n = beds.Count; if (n == 0) return; for (int k = (n + Rest - 1) / Rest; k > 0 && beds.Count > 0; k--) { stepAt = (stepAt + 1) % beds.Count; var p = beds[stepAt]; if (p != null) p.FixedUpdate(); } }
        public static void Frame() { int n = beds.Count; if (n == 0) return; for (int k = (n + 2 * Rest - 1) / (2 * Rest); k > 0 && beds.Count > 0; k--) { frameAt = (frameAt + 1) % beds.Count; var p = beds[frameAt]; if (p != null) p.Update(); } }
        public static string Tell(Vessel v) => $"{v.parts.Count(p => idle.TryGetValue(p, out var i) && i.step)} parts take turns at steps, {v.parts.Count(p => idle.TryGetValue(p, out var i) && i.frame)} at frames";

        static int step => SolidWork.Tick;

        [HarmonyPatch(typeof(Part), nameof(Part.FixedUpdate))]
        static class Patch_Step { static bool Prefix(Part __instance) { if (idle.Count == 0 || !idle.TryGetValue(__instance, out var i) || !i.step || !__instance.enabled || (step + i.turn) % Turns == 0) return true; Steps++; return false; } }

        [HarmonyPatch(typeof(Part), nameof(Part.Update))]
        static class Patch_Frame { static bool Prefix(Part __instance) { if (idle.Count == 0 || !__instance.enabled) return true; if (SolidLook.IsFar(__instance.vessel) && __instance.vessel != FlightGlobals.ActiveVessel && Time.frameCount % 3 != (__instance.GetInstanceID() & 255) % 3) return false; if (!idle.TryGetValue(__instance, out var i) || !i.frame || __instance.vessel == FlightGlobals.ActiveVessel || (Time.frameCount + i.turn) % Turns == 0) return true; Frames++; return false; } }

        /// <summary>Which parts shade which: a ray of work per part, asked twenty times a second. Once in six frames elsewhere.</summary>
        [HarmonyPatch(typeof(FlightIntegrator), "UpdateOcclusion")]
        static class Patch_Shade
        {
            static readonly AccessTools.FieldRef<FlightIntegrator, Vessel> of = AccessTools.FieldRefAccess<FlightIntegrator, Vessel>("vessel");
            static bool Prefix(FlightIntegrator __instance, bool all) { if (all || craft.Count == 0) return true; var v = of(__instance); return v == null || v == FlightGlobals.ActiveVessel || !craft.Contains(v) || (Time.frameCount + (v.GetInstanceID() & 255)) % 6 == 0; }
        }

        /// <summary>Every flame and smoke source in the world refreshes its settings each frame, lit or not. The unlit ones have nothing to do.</summary>
        [HarmonyPatch(typeof(KSPParticleEmitter), "Update")]
        static class Patch_Smoke
        {
            static readonly AccessTools.FieldRef<KSPParticleEmitter, int> age = AccessTools.FieldRefAccess<KSPParticleEmitter, int>("framesAlive");
            static bool Prefix(KSPParticleEmitter __instance) => craft.Count == 0 || __instance.emit || age(__instance) < 4 || (Time.frameCount + (__instance.GetInstanceID() & 255)) % 16 == 0;
        }

        [HarmonyPatch(typeof(FlightIntegrator), "UpdateThermodynamics")]
        static class Patch_Heat
        {
            static readonly AccessTools.FieldRef<FlightIntegrator, double> waited = AccessTools.FieldRefAccess<FlightIntegrator, double>("fTimeSinceThermo"), dt = AccessTools.FieldRefAccess<FlightIntegrator, double>("fDeltaTime");
            static readonly AccessTools.FieldRef<FlightIntegrator, Vessel> of = AccessTools.FieldRefAccess<FlightIntegrator, Vessel>("vessel");
            static bool Prefix(FlightIntegrator __instance)
            {
                if (craft.Count == 0) return true; var v = of(__instance); if (v == null || v.packed || v == FlightGlobals.ActiveVessel || !craft.Contains(v) || (step + (v.GetInstanceID() & 255)) % HeatTurns == 0) return true;
                waited(__instance) += dt(__instance); return false;
            }
        }
    }
}
