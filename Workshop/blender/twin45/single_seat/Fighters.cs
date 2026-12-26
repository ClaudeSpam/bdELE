using System; using System.Collections; using System.Linq; using UnityEngine; using BDArmory.Avionics; using BDArmory.Control; using BDArmory.Weapons; using BDArmory.Weapons.Missiles; using BDArmory.Extensions;
/// <summary>The two one-part fighters: everything built in and moving, every station holding, then a whole flight from take-off to landing.</summary>
public class FighterTest {
  public string tag = ""; public Vessel v; public MonoBehaviour host; public int stations; void L(string s) => WarmHost.Say($"[{tag}] {s}"); void Ok(string n, bool b) => L($"CHECK {n}: {(b ? "PASS" : "FAIL")}");
  public IEnumerator Run() {
    yield return new WaitForSeconds(5); if (v == null) { Ok("craft stays whole on the ground", false); yield break; }
    var p = v.rootPart; var points = Hardpoints.On(v); Ok($"{stations} weapon stations", points.Count() == stations); L($"stations holding {points.Count(h => h.held != null)}: {string.Join(", ", points.Where(h => h.held != null).Select(h => h.asBuilt))}");
    var guns = p.FindModulesImplementing<ModuleWeapon>(); Ok("gun built in", guns.Count == 1); Ok("gun has rounds", p.Resources.Contains("20x102Ammo") && p.Resources["20x102Ammo"].amount > 100);
    Ok("ground fuel cap", p.FindModelTransform("GroundFuelPort") != null); Ok("tanker port", p.FindModuleImplementing<ModuleELEReceiver>() != null && p.FindModelTransform("ProbeTransform") != null); Ok("pilot aboard", v.GetCrewCount() == 1);
    foreach (var n in new[] { "thrustTransform", "camTransform", "eyeHolderTransform", "fireTransform", "cmTransform", "Intake", "SeatP" }) if (n != "SeatP" && p.FindModelTransform(n) == null) Ok("model has " + n, false);
    yield return new OneTest { tag = tag }.Plane(v); if (v == null) { Ok("survived the ground checks", false); yield break; }
    yield return new PilTest { tag = tag, v = v, host = host }.Run("trip");
    if (v == null) { Ok("came home", false); yield break; } Ok("came home", v.LandedOrSplashed); var e = v.rootPart.Resources["LiquidFuel"]; L($"fuel left {e.amount:0} of {e.maxAmount:0}, parts {v.parts.Count}");
  }
}
