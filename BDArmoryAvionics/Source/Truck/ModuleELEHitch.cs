using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// The standard ELE trailer hitch. A ModuleDockingNode with nodeType "ELEHitch" does the catching, saving and releasing;
    /// this lets the joint between a fifth wheel and a kingpin swing. Put both modules on any part to make it a trailer.
    /// If only one side has this module the joint stays rigid, which is what truck-mounted bodies want.
    /// </summary>
    public class ModuleELEHitch : PartModule, IJointLockState
    {
        [KSPField] public string nodeTransformName = "hitchNode";
        [KSPField] public float pitchLimit = 15f;
        [KSPField] public float rollLimit = 6f;
        [KSPField] public float yawDamping = 4f;
        [KSPField(guiActive = true, guiName = "Hitch")] public string status = "Empty";

        ModuleDockingNode dock;
        Transform node;
        ConfigurableJoint joint;
        PartJoint done;
        Part hung;          // the part whose joint swings (mine or the other side's)
        float next;

        public bool Swinging => joint != null;
        /// <summary>The part coupled to this hitch, if any.</summary>
        public Part Coupled { get; private set; }
        /// <summary>Angle between truck and trailer, degrees.</summary>
        public float Bend => Coupled == null ? 0f : Vector3.Angle(Vector3.ProjectOnPlane(part.transform.up, node.forward), Vector3.ProjectOnPlane(Coupled.transform.up, node.forward));

        public override void OnStart(StartState state)
        {
            dock = part.FindModuleImplementing<ModuleDockingNode>();
            // a craft file without saved module data leaves the docking node holding a stale copy of its attach node, and then it can't let go
            if (dock != null && dock.referenceAttachNode != "") dock.referenceNode = part.FindAttachNode(dock.referenceAttachNode);
            // the same goes for the list of types it couples with: empty, it matches nothing
            if (dock != null && dock.nodeTypes != null && dock.nodeTypes.Count == 0) foreach (var t in dock.nodeType.Split(',')) dock.nodeTypes.Add(t.Trim());
            node = part.FindModelTransform(nodeTransformName);
            GameEvents.onVesselGoOnRails.Add(OnRails);
            GameEvents.onPartUnpack.Add(OnUnpack);
            if (node == null) { Debug.LogWarning("[BDArmoryAvionics]: hitch without a " + nodeTransformName + " on " + part.partInfo.name); enabled = false; }
        }

        void OnDestroy() { GameEvents.onVesselGoOnRails.Remove(OnRails); GameEvents.onPartUnpack.Remove(OnUnpack); }
        // KSP stiffens every joint again when time warp ends, which would snap the trailer straight
        void OnUnpack(Part p) { if (p == part && joint != null && done == part.attachJoint) Loosen(); }
        void OnRails(Vessel v) { if (v == vessel && joint != null) KeepPlace(part); }

        Part FindCoupled()
        {
            if (dock == null || vessel == null) return null;
            if (dock.otherNode != null && dock.otherNode.vessel == vessel && dock.state.Contains("Docked")) return dock.otherNode.part;
            var n = part.FindAttachNode(dock.referenceAttachNode);     // coupled in the editor
            return n != null && n.attachedPart != null && n.attachedPart.vessel == vessel ? n.attachedPart : null;
        }

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || node == null || vessel == null || vessel.packed) return;
            if (Time.time >= next)
            {
                next = Time.time + 0.25f;
                var other = FindCoupled();
                var hitch = other != null ? other.FindModuleImplementing<ModuleELEHitch>() : null;
                Coupled = other;
                hung = hitch == null ? null : other.parent == part ? other : part.parent == other ? part : null;
                status = other == null ? "Empty" : hung == null ? "Body fixed" : "Trailer coupled";
                if (hung == null) { joint = null; done = null; }
            }
            // the side that hangs from the other one owns the joint
            if (hung != part || part.attachJoint == null) return;
            if (part.attachJoint != done) Free(part.attachJoint);
            if (joint != null && Time.frameCount % 10 == 0) KeepPlace(part);
        }

        void Free(PartJoint pj)
        {
            if (pj.joints == null || pj.joints.Count == 0 || pj.joints[0] == null || pj.joints[0].connectedBody == null) return;
            done = pj;
            joint = pj.joints[0];
            for (int i = pj.joints.Count - 1; i > 0; i--) { if (pj.joints[i] != null) Destroy(pj.joints[i]); pj.joints.RemoveAt(i); }
            var host = joint.transform; var body = joint.connectedBody.transform; var pivot = node.position;
            joint.autoConfigureConnectedAnchor = false;
            joint.anchor = host.InverseTransformPoint(pivot);
            joint.connectedAnchor = body.InverseTransformPoint(pivot);
            joint.axis = host.InverseTransformDirection(node.forward);            // yaw
            joint.secondaryAxis = host.InverseTransformDirection(node.right);     // pitch
            Loosen();
            Debug.Log($"[BDArmoryAvionics]: hitch swinging between {part.partInfo.name} and {part.parent.partInfo.name}");
        }

        void Loosen()
        {
            joint.xMotion = joint.yMotion = joint.zMotion = ConfigurableJointMotion.Locked;
            joint.angularXMotion = ConfigurableJointMotion.Free;
            joint.angularYMotion = joint.angularZMotion = ConfigurableJointMotion.Limited;
            joint.angularYLimit = new SoftJointLimit { limit = pitchLimit };
            joint.angularZLimit = new SoftJointLimit { limit = rollLimit };
            joint.rotationDriveMode = RotationDriveMode.XYAndZ;
            joint.angularXDrive = new JointDrive { positionSpring = 0, positionDamper = yawDamping, maximumForce = float.MaxValue };
            joint.angularYZDrive = new JointDrive { positionSpring = 0, positionDamper = yawDamping, maximumForce = float.MaxValue };
            joint.breakForce = joint.breakTorque = float.PositiveInfinity;
        }

        /// <summary>KSP puts parts back where they were built when it saves or time-warps, so tell it where the trailer is now.</summary>
        void KeepPlace(Part p)
        {
            p.UpdateOrgPosAndRot(vessel.rootPart);
            for (int i = 0; i < p.children.Count; i++) KeepPlace(p.children[i]);
        }

        public bool IsJointUnlocked() => HighLogic.LoadedSceneIsFlight && (joint != null || hung != null);

        /// <summary>Lets go of whatever is on the hitch.</summary>
        [KSPEvent(guiActive = true, guiName = "Release hitch", guiActiveUnfocused = true, unfocusedRange = 6f, externalToEVAOnly = true)]
        public void Release()
        {
            if (dock == null || Coupled == null) return;
            var other = Coupled.FindModuleImplementing<ModuleDockingNode>();
            if (dock.state.Contains("Docked")) dock.Undock();
            else
            {
                dock.Decouple();
                // KSP only tells the side that was asked; without this the trailer still thinks it is coupled and can never be hitched again
                if (other != null && other.fsm != null && other.fsm.Started && other.state.Contains("PreAttached")) other.fsm.RunEvent(other.on_undock);
            }
            joint = null; done = null; hung = null; next = 0;
        }

        [KSPAction("Release hitch")] public void ReleaseAction(KSPActionParam p) => Release();
    }
}
