using System; using System.Collections; using System.Linq; using UnityEngine; using BDArmory.Avionics;
/// does the body of a craft go along when something moves it, as Vessel Mover does?
public class MoveTest {
  public Vessel v; public string tag; public Action<string> say; void L(string s) => say($"[{tag}] {s}"); void Ok(string n, bool b) => L($"CHECK {n}: {(b ? "PASS" : "FAIL")}");
  IEnumerator Try(string name, float far, bool pristine, bool turn, bool free) {
    var rb = v.rootPart.rb; var b = v.mainBody; var up = (Vector3)v.upAxis; var side = Vector3.ProjectOnPlane(v.ReferenceTransform.right, up).normalized; b.GetLatLonAlt(v.transform.position + up * 40 + side * far, out double la, out double lo, out double al); float worst = 0; string rep = "";
    for (int i = 0; i < 60; i++) { Vector3 goal = b.GetWorldSurfacePosition(la, lo, al); v.IgnoreGForces(60); if (free) v.Landed = false; if (turn) v.SetRotation(v.transform.rotation); if (pristine) v.SetPosition(goal, true); else v.SetPosition(goal); v.SetWorldVelocity(Vector3d.zero); yield return new WaitForFixedUpdate(); if (v == null || v.rootPart == null) { Ok(name + ": still there", false); yield break; } float e = (rb.position - (Vector3)b.GetWorldSurfacePosition(la, lo, al)).magnitude; if (i > 5) worst = Mathf.Max(worst, e); if (i == 0 || i == 1 || i == 5 || i == 59) rep += $" {i}:{e:0.0}/{(v.transform.position - rb.position).magnitude:0.0}"; }
    L($"{name}: body off its place{rep}, worst {worst:0.0} m"); Ok(name, worst < 1); yield return new WaitForSeconds(1);
  }
  public IEnumerator Run() {
    yield return new WaitForSeconds(5); var hubs = v.GetComponentsInChildren<WheelHub>(); L($"{hubs.Length} hubs, body interpolation {v.rootPart.rb.interpolation}, kinematic {v.rootPart.rb.isKinematic}"); yield return Try("near, as Vessel Mover", 60, false, true, true); yield return Try("near, pristine", -60, true, true, true); yield return Try("800 m, as Vessel Mover", 800, false, true, true); yield return Try("9 km, as Vessel Mover", 9000, false, true, true); yield return Try("9 km back, pristine", -9000, true, true, true); L("done");
  }
}
