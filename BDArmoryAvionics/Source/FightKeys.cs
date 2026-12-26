using System.Linq;
using UnityEngine;

using BDArmory.Control;
using BDArmory.UI;

namespace BDArmory.Avionics
{
    /// <summary>Four keys beside each other for a quick fight: radar, next target, next weapon, fire. They can be changed in Avionics.cfg.</summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class FightKeys : MonoBehaviour
    {
        bool guns;
        static MissileFire WM => BDArmorySetup.Instance != null ? BDArmorySetup.Instance.ActiveWeaponManager : null;
        static void Say(string s) => ScreenMessages.PostScreenMessage(s, 2f, ScreenMessageStyle.UPPER_CENTER);

        void Update()
        {
            if (guns && !Input.GetKey(AvionicsSettings.KeyFightFire)) Release();
            if (GUIUtility.keyboardControl != 0 || FlightDriver.Pause || MapView.MapIsEnabled || Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) return;
            var f = UnityEngine.EventSystems.EventSystem.current; var box = f != null ? f.currentSelectedGameObject : null; if (box != null && box.GetComponents<MonoBehaviour>().Any(m => m != null && m.GetType().Name.Contains("InputField"))) return;
            if (Input.GetKeyDown(AvionicsSettings.KeyFightRadar)) Press(0);
            if (Input.GetKeyDown(AvionicsSettings.KeyFightTarget)) Press(1);
            if (Input.GetKeyDown(AvionicsSettings.KeyFightWeapon)) Press(2);
            if (Input.GetKeyDown(AvionicsSettings.KeyFightFire)) Press(3);
        }
        void OnDestroy() => Release();
        public void Release() { if (guns) { guns = false; MfdPages.Guns(false); } }

        /// <summary>0 radar, 1 next target, 2 next weapon, 3 fire.</summary>
        public void Press(int k)
        {
            var wm = WM; if (wm == null) { Say("This craft has no weapon manager"); return; }
            if (k == 0)
            {
                if (wm.radars.Count == 0) { Say("No radar on this craft"); return; }
                bool on = wm.radars.Any(r => r != null && r.radarEnabled); foreach (var r in wm.radars.ToList()) if (r != null) { if (on) r.DisableRadar(); else r.EnableRadar(); }
                Say(on ? "Radar off" : "Radar on");
            }
            else if (k == 1)
            {
                AvionicsContacts.Refresh(); var was = AvionicsContacts.SelectedKey; AvionicsContacts.Cycle(1); var c = AvionicsContacts.Selected; if (c == null || c.IsGPS || c.iff == IFF.Friendly) { Say("No targets found"); return; }
                AvionicsContacts.Lock(c); if (wm.vesselRadarData != null && c.vessel != null) wm.vesselRadarData.SlaveTurrets(); Say($"Target: {c.name}, {c.range / 1000:0.0} km");
            }
            else if (k == 2)
            {
                if (wm.weaponArray == null || wm.weaponArray.Length < 2) { Say("No weapons left"); return; }
                MfdPages.Pick(wm, wm.weaponIndex + 1 < wm.weaponArray.Length ? wm.weaponIndex + 1 : 1); Say("Weapon: " + wm.selectedWeaponString);
            }
            else
            {
                if (wm.guardMode) { Say("Guard mode is on and fires by itself"); return; }
                if (wm.selectedWeapon == null || wm.weaponIndex <= 0) { Say($"Pick a weapon first ({AvionicsSettings.KeyFightWeapon})"); return; }
                if (MfdPages.Shoots(wm.selectedWeapon)) { MfdPages.Guns(true); guns = true; } else wm.AGFire(new KSPActionParam(KSPActionGroup.None, KSPActionType.Activate));
            }
        }
    }
}
