using System.Collections.Generic;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// ELE's own cockpit screen. Touch the glass, or use the keys round it: the five below pick the group, the four at the right the page.
    /// What it shows is in MfdPages; the drawing and the mouse are in MfdHost.
    /// </summary>
    public class InternalELEMfd : InternalModule
    {
        [KSPField] public string screenName = "screen";
        [KSPField] public string rootName = "mfdRoot";
        [KSPField] public Vector3 modelRotation = Vector3.zero; // fix-up if a cockpit mounts the prop on its side
        [KSPField] public string startPage = "WPN";             // CAM WPN ENG RDR SYS: the page it opens on

        // where the keys stand, in the model
        const float ScrX0 = -0.105f, ScrX1 = 0.075f, ScrZ0 = -0.07f, ScrZ1 = 0.09f;
        static readonly float[] BottomX = { -0.09f, -0.0525f, -0.015f, 0.0225f, 0.06f };
        static readonly float[] RightZ = { 0.065f, 0.03f, -0.005f, -0.04f, -0.075f };
        static float X(float x) => (x - ScrX0) / (ScrX1 - ScrX0) * MfdScreen.Size;
        static float Y(float z) => (ScrZ1 - z) / (ScrZ1 - ScrZ0) * MfdScreen.Size;

        /// <summary>Page names used in configs, as group and page.</summary>
        public static readonly Dictionary<string, (int g, int t)> Known = new() { ["WPN"] = (0, 0), ["HOME"] = (0, 0), ["KEYS"] = (0, 0), ["C2"] = (0, 3), ["RDR"] = (1, 0), ["CAM"] = (2, 0), ["SYS"] = (3, 0), ["ENG"] = (3, 1), ["AP"] = (3, 2), ["STL"] = (4, 0) };

        MfdScreen screen;

        public override void OnAwake()
        {
            // IVA props must live on the interior's layer, or the flight camera draws them in the world
            int layer = internalProp.internalModel != null ? internalProp.internalModel.gameObject.layer : 16; if (layer == 0) layer = 16;
            foreach (var t in internalProp.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            var root = internalProp.FindModelTransform(rootName); if (root != null && modelRotation != Vector3.zero) root.localRotation = Quaternion.Euler(modelRotation);
            var glass = internalProp.FindModelTransform(screenName); if (glass == null || !HighLogic.LoadedSceneIsFlight) return;
            screen = MfdHost.Add(internalProp, glass); var p = screen.pages;
            if (glass.GetComponent<Renderer>() is Renderer r) r.material = new Material(Shader.Find("KSP/Unlit") ?? Shader.Find("Unlit/Texture")) { mainTexture = screen.rt, color = Color.white };
            p.groupAt = i => { float x = Mathf.Clamp(X(BottomX[i]), 52, MfdScreen.Size - 52); return new Rect(x - 50, MfdScreen.Size - 40, 100, 36); };
            p.tabAt = i => new Rect(MfdScreen.Size - 90, Mathf.Clamp(Y(RightZ[i]) - 20, 4, MfdScreen.Size - 90), 86, 40);
            if (Known.TryGetValue(startPage, out var k)) p.Go(k.g, k.t);
            for (int i = 0; i < 5; i++) { int n = i; Hook("btnPage" + i, () => p.Go(n)); }
            for (int i = 0; i < 4; i++) { int n = i; Hook("btnAct" + i, () => p.Tab(n)); }
        }
        void Hook(string name, System.Action act) { var t = internalProp.FindModelTransform(name); if (t != null) InternalButton.Create(t.gameObject).OnTap(() => act()); }

        public override void OnUpdate() { if (screen != null) screen.shown = Time.unscaledTime; }
    }
}
