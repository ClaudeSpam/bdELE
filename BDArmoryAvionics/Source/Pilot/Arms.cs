using BDArmory.Control;

namespace BDArmory.Avionics
{
    /// <summary>
    /// BDArmory keeps "out of ammo" for good once a check has failed, also when that check came before the missiles were counted (the first second after a craft
    /// appears) or before a truck rearmed it. Ask afresh each time.
    /// </summary>
    public static class Arms
    {
        public static bool Ready(this MissileFire wm) { if (wm == null) return false; wm.hasWeapons = true; wm.outOfAmmo = false; if (wm.HasWeaponsAndAmmo()) return true;
            // BDArmory counts the missiles only when somebody looks at the weapon list. On a plane nobody has looked at, the count is still nought.
            foreach (var m in wm.vessel.FindPartModulesImplementing<BDArmory.Weapons.Missiles.MissileBase>()) if (!m.HasFired) m.GetMissileCount();
            wm.hasWeapons = true; wm.outOfAmmo = false; return wm.HasWeaponsAndAmmo();
        }
    }
}
