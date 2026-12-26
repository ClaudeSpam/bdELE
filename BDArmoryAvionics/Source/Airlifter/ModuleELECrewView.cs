using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Tinted glass that can be looked through, and the crew sitting behind it: one figure for every taken seat, one or two seats.
    /// Panes are the model pieces named CanGlass. Also shuts an open radar nose before the aircraft gets going.
    /// </summary>
    public class ModuleELECrewView : PartModule
    {
        // model coordinates: x right, y to the nose, z up. seatB stays zero in a one-seater
        [KSPField] public Vector3 seatA, seatB, tint = new Vector3(.16f, .21f, .24f);
        /// <summary>How solid one sheet of glass is; a pane has two.</summary>
        [KSPField] public float sheet = .20f;
        [KSPField] public string noseClip = "NoseOpen";
        const float Shown = 500f;           // metres: beyond this the crew is not drawn

        class Place { public Vector3 at; public LoaderCrew.Rig rig; public ProtoCrewMember who; public string suit; public Renderer[] look = new Renderer[0]; }
        Place[] places = new Place[0]; ModuleAnimateGeneric nose; float next; Material mat;
        /// <summary>How many crew figures stand in the cockpit now, and how many panes are see-through. For tests.</summary>
        public int Figures => places.Count(p => p.rig != null && p.look.Any(r => r != null && r.enabled));
        public int Panes { get; private set; }

        public override void OnStart(StartState state)
        {
            nose = part.FindModulesImplementing<ModuleAnimateGeneric>().FirstOrDefault(a => a.animationName == noseClip);
            var sh = Shader.Find("KSP/Alpha/Translucent Specular") ?? Shader.Find("KSP/Alpha/Translucent");
            if (sh != null)
            {
                mat = new Material(sh) { mainTexture = Texture2D.whiteTexture, color = new Color(tint.x, tint.y, tint.z, sheet), renderQueue = 3000 };
                if (mat.HasProperty("_SpecColor")) mat.SetColor("_SpecColor", new Color(.9f, .95f, 1f)); if (mat.HasProperty("_Shininess")) mat.SetFloat("_Shininess", .8f);
                foreach (var t in part.FindModelTransforms("CanGlass")) foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { r.sharedMaterial = mat; Panes++; }
            }
            places = (seatB == Vector3.zero ? new[] { seatA } : new[] { seatA, seatB }).Select(s => new Place { at = s }).ToArray();
        }
        void OnDestroy() { foreach (var p in places) Clear(p); if (mat != null) Destroy(mat); }
        static void Clear(Place p) { if (p.rig != null && p.rig.root != null) Destroy(p.rig.root); p.rig = null; p.who = null; p.look = new Renderer[0]; }

        Vector3 W(Vector3 m) => part.transform.TransformPoint(new Vector3(m.x, m.y, -m.z));
        void Dress(Place p, ProtoCrewMember c)
        {
            if (p.who == c && p.suit == c.SuitTexturePath) return; Clear(p); p.who = c; p.suit = c.SuitTexturePath;
            try
            {   // the same clothes as in the Shard: flight suit and helmet, or the crew member's own
                bool crew = c.ComboId != null && c.ComboId.StartsWith("ELE_crew"), ours = c.ComboId != null && c.ComboId.StartsWith("ELE_"); string k = crew ? "Crew" : "Pilot", d = "ELEUniforms/Suits/" + k.ToLower() + "Suit";
                p.rig = new LoaderCrew.Rig(c.gender == ProtoCrewMember.Gender.Female, ours && !string.IsNullOrEmpty(c.SuitTexturePath) ? c.SuitTexturePath : d, k, d + "_NRM", ours && c.ComboId.Contains("Pact") ? "ELEFactions/Gear/" + k.ToLower() + "Gear" : null);
            }
            catch (System.Exception e) { Debug.LogWarning("[BDArmoryAvionics]: no crew figure: " + e.Message); p.rig = null; return; }
            p.rig.root.name = "cockpitCrew"; p.rig.root.transform.SetParent(part.transform, true); p.look = p.rig.root.GetComponentsInChildren<Renderer>(true).Where(r => r.name != "Lens").ToArray();
            var s = p.at; var face = part.transform.rotation * Quaternion.LookRotation(Vector3.up, Vector3.back);     // hands on stick and throttle, feet on the pedals
            p.rig.Body(W(s + new Vector3(0, -.06f, .085f)), face, W(s + new Vector3(-.23f, .14f, .18f)), W(s + new Vector3(.09f, .22f, .21f)), W(s + new Vector3(-.085f, .23f, -.10f)), W(s + new Vector3(.085f, .23f, -.10f)), -8, 4);
        }
        /// <summary>Who sits where: the inside knows; without it the list order counts.</summary>
        ProtoCrewMember In(int i)
        {
            var l = part.protoModuleCrew; foreach (var c in l) if (c != null && c.seatIdx == i) return c;
            return i < l.Count && l[i] != null && l[i].seatIdx < 0 ? l[i] : null;
        }
        void LateUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || part == null || vessel == null || FlightCamera.fetch == null) return;
            bool near = vessel.loaded && (FlightCamera.fetch.transform.position - part.transform.position).sqrMagnitude < Shown * Shown; var cm = CameraManager.Instance;
            bool inside = cm != null && vessel.isActiveVessel && (cm.currentCameraMode == CameraManager.CameraMode.IVA || cm.currentCameraMode == CameraManager.CameraMode.Internal), show = near && !inside;
            for (int i = 0; i < places.Length; i++)
            {
                var p = places[i]; var c = In(i); if (c == null) { if (p.who != null) Clear(p); continue; }
                if (near) Dress(p, c); foreach (var r in p.look) if (r != null && r.enabled != show) r.enabled = show;
            }
        }
        public void FixedUpdate()
        {
            if (nose == null || !HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed || Time.time < next) return; next = Time.time + .5f;
            if (vessel.srfSpeed > 15 && !nose.animSwitch && nose.animTime > .01f) { nose.Toggle(); if (vessel.isActiveVessel) ScreenMessages.PostScreenMessage("Nose closes for take-off", 3f, ScreenMessageStyle.UPPER_CENTER); }
        }
    }
}
