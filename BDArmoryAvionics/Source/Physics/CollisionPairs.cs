using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Which colliders may touch. KSP goes through every pair of colliders in the world whenever any craft changes: a launch or a lost
    /// part among 30 planes is millions of pairs. Different craft touch by default, so only pairs inside one craft, and pairs that have
    /// just been parted, need a word - and of those only the ones where something changed.
    /// </summary>
    [HarmonyPatch(typeof(CollisionManager), "UpdatePartCollisionIgnores")]
    static class CollisionPairs
    {
        struct Seen { public Collider c; public int vessel, body; public uint part; public bool touchy; }
        class Craft { public Vessel v; public int parts; public float at, until; public bool stale; public List<Seen> all = new(); }
        static readonly Dictionary<Collider, Seen> known = new(); static readonly Dictionary<int, Craft> craft = new();
        static readonly List<Collider> found = new(); static readonly List<int> gone = new(); static readonly HashSet<Collider> fresh = new(), here = new();
        static readonly List<(Craft now, List<Seen> before)> looked = new(); static readonly List<Seen> changed = new(), moved = new(); static readonly Dictionary<int, List<Seen>> left = new(); static bool hooked;
        public static int Pairs;
        /// <summary>This craft's bodies or parts are not what they were.</summary>
        public static void Stale(Vessel v) { if (v is not null && craft.TryGetValue(v.GetInstanceID(), out var k)) k.stale = true; }
        static void Clear() { known.Clear(); craft.Clear(); apart.Clear(); }

        /// <summary>Two craft that must not touch for a while (a plane on its tug, a pallet on the winch). Every refresh would let them touch again, so they are kept here until freed.</summary>
        static readonly Dictionary<object, List<(Collider a, Collider b)>> apart = new();
        public static void KeepApart(object owner, List<(Collider a, Collider b)> pairs) { apart[owner] = pairs; foreach (var (a, b) in pairs) if (a != null && b != null) Physics.IgnoreCollision(a, b, true); }
        public static void Free(object owner, bool touch = true) { if (!apart.TryGetValue(owner, out var l)) return; apart.Remove(owner); if (touch) foreach (var (a, b) in l) if (a != null && b != null) Physics.IgnoreCollision(a, b, false); }
        static void Postfix() { foreach (var l in apart.Values) { l.RemoveAll(q => q.a == null || q.b == null); foreach (var (a, b) in l) Physics.IgnoreCollision(a, b, true); } }

        static bool Prefix()
        {
            if (!hooked) { hooked = true; GameEvents.onVesselWasModified.Add(v => Stale(v)); GameEvents.onVesselPartCountChanged.Add(v => Stale(v)); GameEvents.onVesselGoOffRails.Add(v => Stale(v)); GameEvents.onGameSceneLoadRequested.Add(_ => Clear()); }
            Pairs = 0; bool walkers = false; float t = Time.time; foreach (var v in FlightGlobals.VesselsLoaded) if (v != null && v.isEVA) walkers = true; bool own = !walkers && AvionicsSettings.SolidPlanes;
            foreach (var k in craft) if (k.Value.v == null || !k.Value.v.loaded) gone.Add(k.Key);
            looked.Clear(); changed.Clear(); moved.Clear(); left.Clear(); fresh.Clear();
            foreach (var v in FlightGlobals.VesselsLoaded)
            {
                if (v == null) continue; int id = v.GetInstanceID(); if (craft.TryGetValue(id, out var k) && own && !k.stale && k.parts == v.parts.Count && t - k.at < (t > k.until ? 20f : .5f) && !v.packed) continue;
                if (k == null) craft[id] = k = new Craft { v = v }; var before = k.all; k.all = new List<Seen>(before.Count + 8); if (k.stale || k.parts != v.parts.Count || k.at == 0 || v.packed) k.until = t + 5; k.parts = v.parts.Count; k.at = t; k.stale = false;      // bodies and colliders come and go for a while after a change
                here.Clear(); looked.Add((k, before)); left[id] = before;
                foreach (var p in v.parts)
                {
                    p.partTransform.GetComponentsInChildren(false, found);
                    foreach (var c in found) { if (!c.enabled || !here.Add(c)) continue; var rb = c.attachedRigidbody; k.all.Add(new Seen { c = c, vessel = id, body = rb != null ? rb.GetInstanceID() : 0, part = p.persistentId, touchy = p.sameVesselCollision }); }
                }
            }
            foreach (var (k, _) in looked) foreach (var s in k.all) { bool was = known.TryGetValue(s.c, out var l); if (was && l.vessel == s.vessel && l.body == s.body && l.touchy == s.touchy) continue; changed.Add(s); fresh.Add(s.c); if (was && l.vessel != s.vessel) moved.Add(l); }
            foreach (var g in gone) { if (craft.TryGetValue(g, out var k)) { left[g] = k.all; craft.Remove(g); } } gone.Clear();
            foreach (var (_, before) in looked) foreach (var s in before) if (known.TryGetValue(s.c, out var l) && l.vessel == s.vessel) known.Remove(s.c);
            foreach (var l in left) if (!craft.ContainsKey(l.Key)) foreach (var s in l.Value) if (known.TryGetValue(s.c, out var o) && o.vessel == s.vessel) known.Remove(s.c);
            foreach (var (k, _) in looked) foreach (var s in k.all) known[s.c] = s;
            if (!own) return true;      // ladders and hatches: KSP's own rules
            foreach (var a in changed)
                foreach (var b in craft[a.vessel].all)
                {
                    if (a.c == b.c || a.body == b.body && a.body != 0 || fresh.Contains(b.c) && a.c.GetInstanceID() > b.c.GetInstanceID()) continue;
                    Physics.IgnoreCollision(a.c, b.c, !(a.touchy && b.touchy && a.part != b.part)); Pairs++;
                }
            foreach (var a in moved)
            {
                if (!known.TryGetValue(a.c, out var an)) continue; if (!left.TryGetValue(a.vessel, out var o)) { if (!craft.TryGetValue(a.vessel, out var k)) continue; o = k.all; }
                foreach (var b in o) if (b.c != null && b.c != a.c && known.TryGetValue(b.c, out var bn) && bn.vessel != an.vessel) { Physics.IgnoreCollision(a.c, b.c, false); Pairs++; }
            }
            return false;
        }
    }
}
