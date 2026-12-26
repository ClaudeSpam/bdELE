using System.Collections.Generic;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// A crew hatch. Opening it swings the lid, raises the seat so the kerbal rides head out, and lets a kerbal outside climb in.
    /// While any hatch is open the real cabin is drawn in place, so you can look down and see the crew.
    /// </summary>
    public class ModuleELEHatch : PartModule
    {
        [KSPField] public string id = "D";              // lidX, inlidX, seatX, airlockX
        [KSPField] public string label = "Driver";
        [KSPField] public int seatIndex = 0;
        [KSPField] public float swing = 108f, raise = 0.36f;
        [KSPField] public Vector3 hinge = Vector3.right;     // axis the lid turns round, in its own frame
        [KSPField] public bool glass;                   // a canopy: the cabin is seen through it even when shut
        [KSPField] public float gunClear = -1f;         // for a hatch the gun passes over: bearing of the hatch from the turret, or -1
        [KSPField(isPersistant = true)] public bool open;
        [KSPField(isPersistant = true)] public float pos;

        Transform lid, inlid, seat; Quaternion lidRest, inRest; Vector3 seatRest; Collider door; Transform well; InternalModel had; float up;
        static readonly HashSet<Part> showing = new();
        const int Inside = (1 << 16) | (1 << 20);

        public override void OnStart(StartState state)
        {
            lid = part.FindModelTransform("lid" + id); if (lid != null) lidRest = lid.localRotation;
            var a = part.FindModelTransform("airlock" + id); if (a != null) door = a.GetComponent<Collider>();
            well = part.FindModelTransform("wellC") ?? part.FindModelTransform("wellD") ?? part.FindModelTransform("wellT");
            Events["Toggle"].guiName = label + ": open hatch"; Actions["ToggleAction"].guiName = "Toggle " + label.ToLower() + " hatch"; up = pos; Pose(); Label();
            GameEvents.onAttemptEva.Add(Leaving); GameEvents.OnCameraChange.Add(CameraChanged);
        }
        void OnDestroy() { GameEvents.onAttemptEva.Remove(Leaving); GameEvents.OnCameraChange.Remove(CameraChanged); if (showing.Remove(part)) Mask(); }

        [KSPEvent(guiActive = true, guiActiveEditor = true, guiActiveUnfocused = true, externalToEVAOnly = true, unfocusedRange = 5f, guiName = "Open hatch")]
        public void Toggle() { open = !open; Label(); }
        [KSPAction("Toggle hatch")] public void ToggleAction(KSPActionParam p) => Toggle();
        void Label() { Events["Toggle"].guiName = label + (open ? ": close hatch" : ": open hatch"); if (door != null) door.enabled = open || !HighLogic.LoadedSceneIsFlight; }

        void Leaving(ProtoCrewMember k, Part p, Transform t) { if (p == part && k != null && k.seatIdx == seatIndex && !open) Toggle(); }

        /// <summary>For the gun: true while the driver's head has to stay down.</summary>
        bool Blocked()
        {
            if (gunClear < 0f) return false;
            foreach (var c in part.children) { var g = c.FindModuleImplementing<ModuleELETank>(); if (g != null && Mathf.Abs(Mathf.DeltaAngle(g.Yaw, -gunClear)) < 11f) return true; }
            return false;
        }

        void LateUpdate()
        {
            pos = Mathf.MoveTowards(pos, open ? 1f : 0f, Time.deltaTime / .9f);
            up = Mathf.MoveTowards(up, pos > .95f && !Blocked() ? 1f : 0f, Time.deltaTime / .7f); Pose();
            if (HighLogic.LoadedSceneIsFlight) Show();
        }

        void Pose()
        {
            float s = Mathf.SmoothStep(0f, 1f, pos);
            if (lid != null) lid.localRotation = lidRest * Quaternion.AngleAxis(-swing * s, hinge);
            var im = part.internalModel;
            if (im != had)
            {
                had = im; inlid = seat = null;
                if (im != null)
                {
                    inlid = im.FindModelTransform("inlid" + id); seat = im.FindModelTransform("seat" + id);
                    if (inlid != null) inRest = inlid.localRotation; if (seat != null) seatRest = seat.localPosition;
                }
            }
            if (inlid != null) inlid.localRotation = inRest * Quaternion.AngleAxis(-swing * s, Vector3.right);
            if (seat != null) seat.localPosition = seatRest + Vector3.up * (raise * Mathf.SmoothStep(0f, 1f, up));
        }

        // ---- cabin seen from outside ----
        bool First() { foreach (var m in part.Modules) if (m is ModuleELEHatch h) return h == this; return true; }
        bool AnyOpen() { if (glass && FlightCamera.fetch != null && (FlightCamera.fetch.mainCamera.transform.position - part.transform.position).sqrMagnitude < 60f * 60f) return true; foreach (var m in part.Modules) if (m is ModuleELEHatch h && h.pos > .02f) return true; return false; }

        void Show()
        {
            if (!First()) return;
            var im = part.internalModel; bool outside = CameraManager.Instance != null && CameraManager.Instance.currentCameraMode == CameraManager.CameraMode.Flight;
            bool want = im != null && outside && AnyOpen();
            if (well != null) well.gameObject.SetActive(!want);
            if (want)
            {
                if (showing.Add(part)) { im.SetVisible(true); Mask(); }
                im.transform.SetPositionAndRotation(part.transform.position, part.transform.rotation * Quaternion.Euler(90f, 180f, 0f));
            }
            else if (showing.Remove(part)) { Home(im); Mask(); }
        }
        void Home(InternalModel im)
        {
            if (im == null || vessel == null || FlightGlobals.ActiveVessel == null) return;
            im.transform.position = InternalSpace.WorldToInternal(part.transform.position); im.transform.rotation = InternalSpace.WorldToInternal(part.transform.rotation) * Quaternion.Euler(90f, 180f, 0f);
        }
        void CameraChanged(CameraManager.CameraMode mode) { if (mode != CameraManager.CameraMode.Flight && showing.Remove(part)) { Home(part.internalModel); Mask(); } }
        static void Mask()
        {
            if (FlightCamera.fetch == null) return;
            foreach (var c in FlightCamera.fetch.cameras) if (c != null && c.name == "Camera 00") c.cullingMask = showing.Count > 0 ? c.cullingMask | Inside : c.cullingMask & ~Inside;
        }
    }
}
