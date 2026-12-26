using HarmonyLib;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// The game pulls loose pieces down as part of the active craft's own physics. When that craft has just been destroyed (or is frozen) nobody does it, and every piece hangs in the air.
    /// This does the same sum whenever the game has not done it.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class LooseGravity : MonoBehaviour
    {
        static float done;
        public static bool Stepping { get; private set; }

        [HarmonyPatch(typeof(FlightIntegrator), "IntegratePhysicalObjects")]
        static class Patch_Done { static void Postfix() { done = Time.fixedTime; } }

        void Start() { done = Time.fixedTime; Stepping = false; }
        void FixedUpdate()
        {
            var l = FlightGlobals.physicalObjects; Stepping = false; if (l == null || l.Count == 0 || !FlightGlobals.ready || Time.fixedTime - done < Time.fixedDeltaTime * 2.5f) return;
            var b = FlightGlobals.currentMainBody; if (b == null) return; Stepping = true; Vector3d frame = Krakensbane.GetFrameVelocity();
            for (int i = l.Count - 1; i >= 0; i--)
            {
                var o = l[i]; if (o == null || o.rb == null || o.rb.isKinematic) continue; Vector3d p = o.rb.worldCenterOfMass, v = (Vector3d)(Vector3)o.rb.velocity + frame;
                o.rb.AddForce((Vector3)((FlightGlobals.getGeeForceAtPosition(p, b) + FlightGlobals.getCoriolisAcc(v, b) + FlightGlobals.getCentrifugalAcc(p, b)) * PhysicsGlobals.GraviticForceMultiplier), ForceMode.Acceleration);
                if (o.origDrag > 0) { double air = FlightGlobals.getAtmDensity(FlightGlobals.getStaticPressure(p, b), 288, b); o.rb.AddForce((Vector3)(-v * System.Math.Min(.0005 * air * o.origDrag * v.magnitude * PhysicsGlobals.DragMultiplier, 5)), ForceMode.Acceleration); }
            }
        }
    }
}
