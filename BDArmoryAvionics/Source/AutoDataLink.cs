using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

using BDArmory.Radar;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Links every connected team craft to every teammate's running radar by itself. BDArmory's own link is made by hand in the radar
    /// window and is dropped by craft that carry no radar; here a launcher without one gets the picture, and the locks, of whatever
    /// radar the team has on the network. Who is connected is DataLinkNetwork's business (CommNet by default).
    /// </summary>
    public static class AutoDataLink
    {
        static readonly AccessTools.FieldRef<VesselRadarData, List<VesselRadarData>> ExternalVRDs = AccessTools.FieldRefAccess<VesselRadarData, List<VesselRadarData>>("externalVRDs");
        static readonly AccessTools.FieldRef<VesselRadarData, List<ModuleRadar>> ExternalRadars = AccessTools.FieldRefAccess<VesselRadarData, List<ModuleRadar>>("externalRadars");
        static readonly AccessTools.FieldRef<VesselRadarData, List<ModuleRadar>> Radars = AccessTools.FieldRefAccess<VesselRadarData, List<ModuleRadar>>("availableRadars");
        static readonly AccessTools.FieldRef<VesselRadarData, bool> LocksDirty = AccessTools.FieldRefAccess<VesselRadarData, bool>("externalLockCapabilityDirty");
        static readonly AccessTools.FieldRef<VesselRadarData, bool> NoData = AccessTools.FieldRefAccess<VesselRadarData, bool>("noData");
        static readonly System.Action<VesselRadarData> UpdateLocks = AccessTools.MethodDelegate<System.Action<VesselRadarData>>(AccessTools.Method(typeof(VesselRadarData), "UpdateLockedTargets"));

        static readonly HashSet<VesselRadarData> receivers = new(); // on the network now
        static readonly List<VesselRadarData> drop = new();

        public static bool Receives(VesselRadarData vrd) => receivers.Contains(vrd);
        /// <summary>How many teammates' radars this craft is getting.</summary>
        public static int Links(VesselRadarData vrd) => vrd != null ? ExternalRadars(vrd)?.Count ?? 0 : 0;

        public static void Clear() => receivers.Clear();

        /// <summary>Called with every network update, once it's known who is connected.</summary>
        public static void Update(TeamNetwork net)
        {
            foreach (var n in net.nodes)
            {
                bool on = C4ISRSettings.AutoLink && n.connected;
                if (n.vrd == null)
                {
                    if (!on || (n.readyMissiles == 0 && n.vessel != FlightGlobals.ActiveVessel)) continue;
                    n.vrd = n.vessel.gameObject.GetComponent<VesselRadarData>() ?? n.vessel.gameObject.AddComponent<VesselRadarData>();
                    n.vrd.weaponManager = n.wm;
                    continue; // its Start runs before the next update
                }
                if (ExternalVRDs(n.vrd) == null || ExternalRadars(n.vrd) == null) continue; // not started yet
                if (n.wm.vesselRadarData == null) n.wm.vesselRadarData = n.vrd;
                if (on) { if (receivers.Add(n.vrd)) n.vrd.linkCapabilityDirty = true; }
                else if (receivers.Remove(n.vrd))
                {
                    drop.Clear(); drop.AddRange(ExternalVRDs(n.vrd));
                    foreach (var o in drop) if (o != null) n.vrd.UnlinkExternalVRD(o);
                    if (!n.hasRadar) n.wm._radarsEnabled = false;
                    n.vrd.linkCapabilityDirty = true;
                    Debug.Log($"[ELE.DataLink]: {n.Name} lost its link ({(n.jammed ? "jammed" : "no CommNet connection")})");
                }
            }
            receivers.RemoveWhere(v => v == null);
            if (!C4ISRSettings.AutoLink) return;

            foreach (var n in net.nodes)
            {
                if (n.vrd == null || !receivers.Contains(n.vrd) || !n.vrd.canReceiveRadarData) continue;
                foreach (var m in net.nodes)
                {
                    if (m == n || m.vrd == null) continue;
                    var linked = ExternalVRDs(n.vrd);
                    if (!m.connected) { if (linked.Contains(m.vrd)) n.vrd.UnlinkExternalVRD(m.vrd); continue; }
                    if (!m.radarOn) continue;
                    var radars = Radars(m.vrd);
                    if (radars == null) continue;
                    bool added = false;
                    for (int i = 0; i < radars.Count; i++)
                    {
                        var r = radars[i];
                        // Only the teammate's own radars. (BDArmory's LinkVRD passes on what that craft gets from others too, our own radar included.)
                        if (r == null || r.vessel != m.vessel || !r.radarEnabled || ExternalRadars(n.vrd).Contains(r)) continue;
                        n.vrd.LinkToRadar(r);
                        added = true;
                    }
                    if (!added) continue;
                    if (!linked.Contains(m.vrd)) linked.Add(m.vrd);
                    LocksDirty(n.vrd) = true;
                    UpdateLocks(n.vrd);
                    Debug.Log($"[ELE.DataLink]: {n.Name} now gets {m.Name}'s radar ({n.path}, {(n.vessel.CoM - m.vessel.CoM).magnitude / 1000f:F1} km away)");
                }
                // The guard asks "is a radar on?" before firing; for a launcher without its own, a linked one counts.
                if (!n.hasRadar) n.wm._radarsEnabled = ExternalRadars(n.vrd).Count > 0;
            }
        }

        /// <summary>BDArmory only lets craft with a radar of their own receive. On the network, everybody does.</summary>
        [HarmonyPatch(typeof(VesselRadarData), "UpdateDataLinkCapability")]
        static class ReceiveWithoutRadar
        {
            static bool Prefix(VesselRadarData __instance)
            {
                if (!receivers.Contains(__instance)) return true;
                __instance.canReceiveRadarData = true;
                bool none = true;
                foreach (var r in Radars(__instance)) if (r != null && r.canScan) { none = false; break; }
                NoData(__instance) = none;
                return false;
            }
        }
    }
}
