using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>What each side looks like: its name, flag and uniforms. The Kerbin Republic is the player's side, the Iron Pact is the enemy, anyone else flies the flag of the Free Isles.</summary>
    public static class Nations
    {
        public const string Republic = "Kerbin Republic", Pact = "Iron Pact", Isles = "Free Isles";
        public static string Flag(Faction f) => "ELEFactions/Flags/" + (f == null || f.name == Republic || f.name != Pact && f.IsPlayer ? "KerbinRepublic" : f.name == Pact || f.team == "B" ? "IronPact" : "FreeIsles");
        static bool IsPact(Faction f) => f != null && (f.name == Pact || !f.IsPlayer && f.team == "B");
        /// <summary>Games made before the sides had names: the old names are swapped everywhere in the saved campaign.</summary>
        public static void Rename(ConfigNode n)
        {
            for (int i = 0; i < n.values.Count; i++) { var v = n.values[i]; if (v.value == "Blue Force") v.value = Republic; else if (v.value == "Red Force") v.value = Pact; }
            foreach (ConfigNode c in n.nodes) Rename(c);
        }
        /// <summary>Puts the side's flag on a craft and its uniforms on the crew.</summary>
        public static void Dress(Vessel v, Faction f)
        {
            if (v == null || f == null) return; string flag = Flag(f);
            if (GameDatabase.Instance.ExistsTexture(flag)) foreach (var p in v.parts) { p.flagURL = flag; foreach (var d in p.FindModulesImplementing<FlagDecal>()) d.UpdateFlagTexture(); }
            var all = Resources.FindObjectsOfTypeAll<SuitCombos>().FirstOrDefault(); if (all == null) return; int i = 0;
            foreach (var c in v.GetVesselCrew()) { var q = all.GetCombo($"ELE_{(i++ == 0 && v.FindPartModuleImplementing<ModuleLiftingSurface>() != null ? "pilot" : "crew")}{(IsPact(f) ? "Pact" : "")}_{c.gender}"); if (q == null) continue; c.suit = ProtoCrewMember.KerbalSuit.Slim; c.ComboId = q.name; c.SuitTexturePath = q.suitTexture; c.NormalTexturePath = q.normalTexture; c.SpritePath = q.sprite; }
        }
    }
}
