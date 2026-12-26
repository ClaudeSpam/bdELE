using System; using System.Collections; using System.Linq; using UnityEngine; using BDArmory.Avionics; using BDArmory.Control; using BDArmory.Weapons; using BDArmory.Weapons.Missiles; using BDArmory.Extensions;
/// <summary>The two one-part fighters: everything built in and moving, every station holding, then a whole flight from take-off to landing.</summary>
public class FighterTest {
  public string tag = ""; public Vessel v; public MonoBehaviour host; public int stations; public Action<Vector3, Vector3, string> pic; void L(string s) => WarmHost.Say($"[{tag}] {s}"); void Ok(string n, bool b) => L($"CHECK {n}: {(b ? "PASS" : "FAIL")}");
  public IEnumerator Run() {
    yield return new WaitForSeconds(5); if (v == null) { Ok("craft stays whole on the ground", false); yield break; }
    var p = v.rootPart; var points = Hardpoints.On(v); Ok($"{stations} weapon stations", points.Count() == stations); L($"stations holding {points.Count(h => h.held != null)}: {string.Join(", ", points.Where(h => h.held != null).Select(h => h.asBuilt))}");
    var guns = p.FindModulesImplementing<ModuleWeapon>(); Ok("gun built in", guns.Count == 1); Ok("gun has rounds", p.Resources.Contains("20x102Ammo") && p.Resources["20x102Ammo"].amount > 100);
    Ok("ground fuel cap", p.FindModelTransform("GroundFuelPort") != null); Ok("tanker port", p.FindModuleImplementing<ModuleELEReceiver>() != null && p.FindModelTransform("ProbeTransform") != null); if (v.GetCrewCount() < p.CrewCapacity) { p.AddCrewmember(HighLogic.CurrentGame.CrewRoster.GetNewKerbal(ProtoCrewMember.KerbalType.Crew)); v.SpawnCrew(); yield return new WaitForSeconds(1); }
    Ok("crew aboard", v.GetCrewCount() == p.CrewCapacity);
    var view = p.FindModuleImplementing<ModuleELECrewView>(); Ok("see-through glass", view != null && view.Panes >= 3); yield return new WaitForSeconds(1); Ok($"crew seen behind the glass ({(view == null ? 0 : view.Figures)} of {v.GetCrewCount()})", view != null && view.Figures == v.GetCrewCount());
    { var T = p.transform; Vector3 Q(float x, float y, float z) => T.TransformPoint(new Vector3(x, y, -z)); pic?.Invoke(Q(0, 2.9f, .6f), Q(-3f, 5f, 2f), tag + "_glass"); }
    var nose = p.FindModulesImplementing<ModuleAnimateGeneric>().FirstOrDefault(a => a.animationName == "NoseOpen"); if (tag == "twin45") Ok("nose opens", nose != null);
    if (nose != null) { var t = p.FindModelTransform("Nose"); var q = t.localRotation; nose.Toggle(); yield return new WaitForSeconds(5); pic?.Invoke(p.transform.TransformPoint(new Vector3(0, 5.4f, .1f)), p.transform.TransformPoint(new Vector3(-1.6f, 8.6f, -.6f)), tag + "_radar"); Ok($"nose swings aside ({Quaternion.Angle(q, t.localRotation):0} degrees), radar behind it", Quaternion.Angle(q, t.localRotation) > 90 && p.FindModelTransform("Radar") != null); nose.Toggle(); yield return new WaitForSeconds(5); Ok("nose shuts again", Quaternion.Angle(q, t.localRotation) < 1); }
    foreach (var n in new[] { "thrustTransform", "camTransform", "eyeHolderTransform", "fireTransform", "cmTransform", "Intake", "SeatP" }) if (n != "SeatP" && p.FindModelTransform(n) == null) Ok("model has " + n, false);
    yield return new OneTest { tag = tag }.Plane(v); if (v == null) { Ok("survived the ground checks", false); yield break; }
    yield return new PilTest { tag = tag, v = v, host = host }.Run("trip");
    if (v == null) { Ok("came home", false); yield break; } Ok("came home", v.LandedOrSplashed); var e = v.rootPart.Resources["LiquidFuel"]; L($"fuel left {e.amount:0} of {e.maxAmount:0}, parts {v.parts.Count}");
  }
}
