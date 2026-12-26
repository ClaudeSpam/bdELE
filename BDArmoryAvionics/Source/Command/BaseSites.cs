using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>Buildings that do something, also the ones a player puts down with Kerbal Konstructs: fuel depots fill fuel trucks, ammunition bunkers fill loaders, radar towers warn the jets on guard.</summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class BaseSites : MonoBehaviour
    {
        public class Site { public string role; public Transform at; }
        public static readonly List<Site> All = new(); float next, toldAt;
        public static void Add(string role, Transform at) { Remove(at); All.Add(new Site { role = role, at = at }); }
        public static void Remove(Transform at) => All.RemoveAll(s => s.at == null || s.at == at);
        /// <summary>The nearest working radar building within 8 km.</summary>
        public static bool Radar(Vessel v, out Vector3 eye) { eye = default; var s = All.Where(q => q.role == "radar" && q.at != null && q.at.gameObject.activeInHierarchy && ((Vector3)v.CoM - q.at.position).magnitude < 8000).OrderBy(q => ((Vector3)v.CoM - q.at.position).sqrMagnitude).FirstOrDefault(); if (s == null) return false; eye = s.at.position; return true; }
        void Update()
        {
            if (Time.time < next || !FlightGlobals.ready) return; next = Time.time + .5f; foreach (var s in All)
            {
                if (s.role != "fuel" || s.at == null || !s.at.gameObject.activeInHierarchy) continue;
                foreach (var v in FlightGlobals.VesselsLoaded) if (v != null && !v.packed && v.LandedOrSplashed && v.srfSpeed < .3 && ((Vector3)v.CoM - s.at.position).magnitude < 28 && v.FindPartModuleImplementing<ModuleELEFueler>() is ModuleELEFueler f && !f.Busy)
                    { double got = 0; foreach (var p in v.parts) foreach (PartResource r in p.Resources) if (r.resourceName == "LiquidFuel" || r.resourceName == "Oxidizer") { double x = System.Math.Min(r.maxAmount - r.amount, 40); r.amount += x; got += x; } if (got > 1 && Time.time > toldAt) { toldAt = Time.time + 20; ScreenMessages.PostScreenMessage($"{v.vesselName} is filling up at the depot", 4, ScreenMessageStyle.UPPER_CENTER); } }
            }
        }
    }
}
