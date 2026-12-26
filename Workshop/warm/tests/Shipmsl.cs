using System; using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine; using BDArmory.Avionics; using BDArmory.Control; using BDArmory.Weapons.Missiles;
/// Zenith and Pike in the ships' launch cells: right part, right paint, inside the cell, leaves the ship, and the magazine puts the next one in its place. No target is given; this tests launch and reload only.
public class ShipmslTest {
  public Vessel v; public string tag; public Action<string> say; public Action<Vector3, Vector3, string> pic; static WaitForSeconds W(float s) => new WaitForSeconds(s); void L(string s) => say($"[{tag}] {s}"); void Ok(string n, bool b) => L($"CHECK {n}: {(b ? "PASS" : "FAIL")}");
  static readonly string[] New = { "ELE.ShipZenith", "ELE.ShipPike" };
  static float F(PartModule m, string f) => Convert.ToSingle(m.Fields[f].GetValue(m)); static string S(PartModule m, string f) => (string)m.Fields[f].GetValue(m);
  List<MissileLauncher> Held() => v.FindPartModulesImplementing<MissileLauncher>().Where(m => m != null && m.part != null && !m.HasFired && New.Contains(m.part.partInfo.name)).ToList();
  static string Cell(Part p) => p.parent == null ? null : p.parent.FindAttachNodeByPart(p)?.id;
  public IEnumerator Run() {
    foreach (var n in New) { var i = PartLoader.getPartInfoByName(n); Ok(n + " is loaded", i != null); if (i == null) yield break; }
    var old = PartLoader.getPartInfoByName("ELE.ShipSAM"); Ok("old Kestrel still loads", old != null); Ok("old Kestrel is hidden", old != null && old.TechHidden && !old.partConfig.HasValue("bdacategory"));
    yield return W(8); if (v == null || v.rootPart == null) { Ok("ship is there", false); yield break; }
    Ok("no old Kestrel aboard", !v.parts.Any(p => p.partInfo.name == "ELE.ShipSAM")); var wm = v.FindPartModuleImplementing<MissileFire>(); if (wm != null && !wm.guardMode) wm.ToggleGuardMode();
    var mags = v.parts.SelectMany(p => p.Modules.Cast<PartModule>()).Where(m => m.moduleName.EndsWith("Magazine") && New.Contains(S(m, "missile"))).ToList(); L("magazines: " + string.Join(", ", mags.Select(m => $"{S(m, "label")} {S(m, "missile")} x{F(m, "rounds"):0}")));
    float t0 = Time.time; while (v != null && Time.time - t0 < 45 && Held().Select(m => m.part.partInfo.name).Distinct().Count() < Math.Max(1, mags.Select(m => S(m, "missile")).Distinct().Count())) yield return W(1);
    var start = Held(); L($"ready: {string.Join(", ", start.Select(m => m.part.partInfo.name + " " + Cell(m.part)))}"); Ok("missiles stand ready", start.Count > 0); if (start.Count == 0) yield break;
    foreach (var name in start.Select(m => m.part.partInfo.name).Distinct().ToList()) {
      var ml = Held().FirstOrDefault(m => m.part.partInfo.name == name); if (ml == null) continue; var p = ml.part; var ship = p.parent; string cell = Cell(p); var node = ship.FindAttachNodeByPart(p); var up = v.upAxis; string s = name.Substring(8);
      var r = p.FindModelComponents<MeshRenderer>().Where(q => q.enabled).ToList(); Ok($"{s} is painted", r.Count > 0 && r.All(q => q.sharedMaterial != null && q.sharedMaterial.mainTexture != null && q.sharedMaterial.mainTexture.name.Contains("ShipMissiles")));
      Ok($"{s} points up", Vector3.Angle(ml.GetForwardTransform(), up) < 12); float off = node == null ? 99 : Vector3.ProjectOnPlane(p.transform.position - ship.transform.TransformPoint(node.position), ml.GetForwardTransform()).magnitude; L($"{s} in {cell}: {off:0.000} m beside the middle of the cell"); Ok($"{s} stands in the middle of its cell", off < .03f);
      var at = p.transform.position; pic(at + up * 2, at + up * 7 + ship.transform.right * 6, $"{tag}_{s}_cell"); yield return null;
      var mag = mags.FirstOrDefault(m => m.part == ship && S(m, "missile") == name); float had = mag == null ? -1 : F(mag, "rounds"); int before = Held().Count(m => m.part.partInfo.name == name && m.part.parent == ship); int id = p.GetInstanceID();
      ml.FireMissile(); t0 = Time.time; while (p != null && p.vessel == v && Time.time - t0 < 8) yield return new WaitForFixedUpdate(); Ok($"{s} leaves the ship", p != null && p.vessel != v);
      float top = 0; int shot = 0; t0 = Time.time; while (Time.time - t0 < 4 && p != null && v != null) { top = Mathf.Max(top, Vector3.Dot(p.transform.position - at, up)); if (shot == 0 && Time.time - t0 > .5f || shot == 1 && Time.time - t0 > 1.5f) { pic(p.transform.position, p.transform.position + ship.transform.right * 11 + up * 2, $"{tag}_{s}_fly{shot++}"); } yield return null; }
      L($"{s} climbed {top:0} m"); Ok($"{s} flies up", top > 60); if (p != null && p.vessel != null && p.vessel != v) p.vessel.Die(); if (v == null || v.rootPart == null) { Ok("ship survives her own launch", false); yield break; }
      if (mag == null) { L($"{s}: launcher holds real parts, no magazine here"); continue; }
      t0 = Time.time; List<MissileLauncher> now; do { yield return W(.5f); now = Held().Where(m => m.part.partInfo.name == name && m.part.parent == ship).ToList(); } while (Time.time - t0 < 25 && (now.Count < before || F(mag, "rounds") > had - .5f));
      L($"{s}: stock {had:0} to {F(mag, "rounds"):0}, ready {before} to {now.Count} in {string.Join(" ", now.Select(m => Cell(m.part)))}, {S(mag, "status")}, after {Time.time - t0:0.0} s"); Ok($"{s} reloads from stock", now.Count >= before && Mathf.Abs(F(mag, "rounds") - (had - 1)) < .1f && now.All(m => m.part.GetInstanceID() != id)); }
    if (wm != null && wm.guardMode) wm.ToggleGuardMode(); Ok("ship survives her own launch", v != null && v.rootPart != null && v.rootPart.State != PartStates.DEAD); }
}
