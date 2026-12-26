using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Closes the ends of a cabin while the next one is not drawn. The game only draws the interior you sit in unless a mod shows them
    /// all; without this an open joint looks out into nothing. The walls go away again when the neighbour appears, so FreeIva can walk through.
    /// The freight hold has no interior of its own, the real one shows through, so a joint to it stays open.
    /// </summary>
    public class InternalELEEndDoors : InternalModule
    {
        GameObject fore, aft; Part next, last; float t; readonly List<Renderer> near = new(), far = new(); InternalModel nearOf, farOf;

        public override void OnAwake()
        {
            fore = internalModel?.FindModelTransform("endFore")?.gameObject; aft = internalModel?.FindModelTransform("endAft")?.gameObject;
        }

        void Find()
        {
            if (part == null) return;
            next = part.FindAttachNode("top")?.attachedPart; last = part.FindAttachNode("bottom")?.attachedPart;
        }

        static bool Shown(Part p, List<Renderer> list, ref InternalModel of)
        {
            if (p == null) return false;
            if (p.partInfo != null && (p.partInfo.name.StartsWith("ELE.MerCabinC") || p.partInfo.name.StartsWith("ELE.MerTailC"))) return true;
            var m = p.internalModel; if (m == null || !m.gameObject.activeInHierarchy) { of = null; return false; }
            if (m != of) { of = m; list.Clear(); list.AddRange(m.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Shell" || r.name.StartsWith("fit"))); }
            foreach (var r in list) if (r != null && r.enabled && r.gameObject.activeInHierarchy) return true;
            return false;
        }

        static void Set(GameObject g, bool on) { if (g != null && g.activeSelf != on) g.SetActive(on); }

        void LateUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight) return;
            if ((t -= Time.unscaledDeltaTime) <= 0) { t = 2; Find(); }
            Set(fore, !Shown(next, near, ref nearOf)); Set(aft, !Shown(last, far, ref farOf));
        }
    }
}
