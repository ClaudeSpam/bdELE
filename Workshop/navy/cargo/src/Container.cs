using UnityEngine;

namespace ELECargoShips
{
    /// <summary>The real container: choose what is in it in the editor, cast it loose from ship or truck.</summary>
    public class ModuleELEContainer : PartModule
    {
        [KSPField] public float tonnes = 15f;
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Contents"), UI_ChooseOption(options = new[] { "Empty", "LiquidFuel", "Fuel and oxidizer", "MonoPropellant", "Ore" }, scene = UI_Scene.Editor)] public string contents = "Empty";
        static readonly string[] all = { "LiquidFuel", "Oxidizer", "MonoPropellant", "Ore" };
        public override void OnStart(StartState state) { if (HighLogic.LoadedSceneIsEditor) Fields["contents"].uiControlEditor.onFieldChanged = (f, o) => { Pack(); GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship); }; }
        void Pack()
        {
            foreach (var n in all) if (part.Resources.Contains(n)) part.Resources.Remove(n);
            if (contents == "Fuel and oxidizer") { Put("LiquidFuel", .45f); Put("Oxidizer", .55f); } else if (contents != "Empty") Put(contents, 1f);
        }
        void Put(string n, float s)
        {
            double a = System.Math.Round(tonnes * s / PartResourceLibrary.Instance.GetDefinition(n).density); var c = new ConfigNode("RESOURCE"); c.AddValue("name", n); c.AddValue("amount", a); c.AddValue("maxAmount", a); part.Resources.Add(c);
        }
        [KSPEvent(guiActive = true, guiName = "Cast off container", guiActiveUnfocused = true, unfocusedRange = 8f, externalToEVAOnly = false)]
        public void Unlash()
        {
            if (part.parent == null) { ScreenMessages.PostScreenMessage("It is not lashed to anything", 4f, ScreenMessageStyle.UPPER_CENTER); return; }
            foreach (var t in BDArmory.Avionics.ModuleELETiedown.On(vessel)) foreach (var l in t.loads) if (l.root == part.flightID) { t.Free(l); return; }
            part.decouple(); if (part.vessel != null) { part.vessel.vesselName = "ELE Container"; part.vessel.vesselType = VesselType.Base; }
        }
    }
}
