using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Keeps a left or right part the right way up. The hangar resets the mirroring of every loaded part and does not always put it back,
    /// which turns a left wing upside down. The rule is the game's own: the part's mirror axis has to agree with the aircraft's top.
    /// </summary>
    public class ModuleELEHanded : PartModule
    {
        [KSPField] public string body = "ELE.LiftNose,ELE.LiftHold,ELE.LiftTail";     // parts whose top is the aircraft's top
        float next;

        public override void OnStart(StartState state) { Check(); Aim(); }
        void Update() { if (HighLogic.LoadedSceneIsEditor && Time.unscaledTime > next) { next = Time.unscaledTime + 0.25f; Check(); Aim(); } }

        /// <summary>A mirrored part turns the direction of its engines around as well: point them the way they were built, mirrored.</summary>
        void Aim()
        {
            var made = part.partInfo?.partPrefab; if (made == null || made == part) return;
            foreach (var name in new[] { "thrustTransform", "smokePoint" })
            {
                var from = made.FindModelTransforms(name); var to = part.FindModelTransforms(name);
                for (int i = 0; i < to.Length && i < from.Length; i++)
                {
                    var d = part.transform.rotation * Vector3.Scale(Quaternion.Inverse(made.transform.rotation) * from[i].forward, part.mirrorVector);
                    if (Vector3.Dot(to[i].forward, d) < 0.999f) { to[i].rotation = Quaternion.LookRotation(d, to[i].up); Debug.Log($"[BDArmoryAvionics]: {part.partInfo.name} {name} {i} points the right way"); }
                }
            }
        }

        Vector3 Top()
        {
            for (var p = part; p != null; p = p.parent)
                if (p.partInfo != null && body.Split(',').Contains(p.partInfo.name)) return p.transform.rotation * part.mirrorRefAxis;
            return Vector3.zero;                                                      // not on an aircraft yet: leave it to the game
        }
        public void Check()
        {
            if (part.mirrorRefAxis == Vector3.zero) return;
            var top = Top();
            if (top == Vector3.zero) return;
            if (Vector3.Dot(part.transform.rotation * Vector3.Scale(part.mirrorRefAxis, part.mirrorVector), top) >= -0.05f) return;
            var a = part.mirrorRefAxis;
            part.SetMirror(Vector3.Scale(part.mirrorVector, new Vector3(a.x != 0f ? -1f : 1f, a.y != 0f ? -1f : 1f, a.z != 0f ? -1f : 1f)));
            Debug.Log($"[BDArmoryAvionics]: {part.partInfo.name} turned the right way up");
        }
    }
}
