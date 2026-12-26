using HarmonyLib;
using System.Reflection;
using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// A servo starts out at a twentieth of its top speed and a seventh of its strength, which is what the sliders are for when it is moved by hand.
    /// When BDArmory aims, the motor may use all it has. The sliders themselves are left alone, so moving by hand stays as the player set it.
    /// </summary>
    [HarmonyPatch(typeof(IRServo), nameof(IRServo.MoveTo))]
    static class ServoMotor
    {
        static readonly System.Type servo = AccessTools.TypeByName("InfernalRobotics_v3.Module.ModuleIRServo_v3");
        static FieldInfo F(string n) => servo == null ? null : AccessTools.Field(servo, n);
        static readonly FieldInfo limit = F("speedLimit"), top = F("maxSpeed"), gear = F("factorSpeed"), path = F("ip"), joint = F("Joint"), force = F("maxForce"), lever = F("factorForce"), fast = path == null ? null : AccessTools.Field(path.FieldType, "maxSpeed");
        static bool Prepare() => limit != null && top != null && gear != null && fast != null && joint != null && force != null && lever != null;

        static void Prefix(PartModule s, out float __state)
        {
            __state = (float)limit.GetValue(s); float t = (float)top.GetValue(s); limit.SetValue(s, t); fast.SetValue(path.GetValue(s), t * (float)gear.GetValue(s));
            if (joint.GetValue(s) is ConfigurableJoint j && j != null && IRServo.Rotational(s) && !IRServo.Locked(s)) { var d = j.angularXDrive; float f = (float)force.GetValue(s) * (float)lever.GetValue(s); if (d.maximumForce < f) { d.maximumForce = f; j.angularXDrive = d; } }
        }
        static void Finalizer(PartModule s, float __state) => limit.SetValue(s, __state);
    }
}
