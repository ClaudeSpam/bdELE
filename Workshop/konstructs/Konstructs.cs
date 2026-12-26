// Our buildings as Kerbal Konstructs statics: place them anywhere from its editor. The silo is also a launch site.
using System.Linq; using UnityEngine; using KerbalKonstructs.Core; using ELESilo; using BDArmory.Avionics;
[assembly: KSPAssembly("ELEKonstructs", 1, 0)] [assembly: KSPAssemblyDependency("KerbalKonstructs", 1, 0)]
namespace ELEKonstructs {
  /// <summary>Makes a model solid, turns its radar dish, lights it, and tells the war mod what the building is for.</summary>
  public class Building : StaticModule {
    public string role = "", spin = ""; public float light = 0; Transform dish;
    void Start() { foreach (var f in GetComponentsInChildren<MeshFilter>(true)) if (f.name != spin && f.sharedMesh != null && f.GetComponent<Collider>() == null) { f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; f.gameObject.layer = 15; }
      if (spin.Length > 0) dish = GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == spin);
      if (light > 0) foreach (float z in new[] { -7f, -18f }) { var l = new GameObject("light").AddComponent<Light>(); l.transform.SetParent(transform, false); l.transform.localPosition = new Vector3(0, light, z); l.type = LightType.Point; l.range = 15; l.intensity = 1.1f; l.color = new Color(1, .94f, .82f); }
      if (role.Length > 0) BaseSites.Add(role, dish != null ? dish : transform); }
    void Update() { if (dish != null) dish.Rotate(0, 36 * Time.deltaTime, 0, Space.Self); }
    void OnDestroy() { BaseSites.Remove(dish != null ? dish : transform); } }

  /// <summary>The missile silo as part of the ground. Pick it as launch site and the missile stands on the table in the shaft. The doors open for a craft inside and close when it is gone; a click works them too.</summary>
  public class SiloSite : StaticModule {
    public float depth = 22, radius = 8.2f, angle = 98, time = 5; Transform dl, dr; Transform[] body, rod, end; Light[] lights; float now, shut, next; bool hand, inside; Hole hole; Material lamp;
    void Start() {
      transform.localPosition = new Vector3(0, .02f - depth, 0); Transform F(string n) => GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == n); dl = F("DoorL"); dr = F("DoorR"); var ids = new[] { "R0", "R1", "L0", "L1" }; body = ids.Select(i => F("RamBody" + i)).ToArray(); rod = ids.Select(i => F("RamRod" + i)).ToArray(); end = ids.Select(i => F("rodEnd" + i)).ToArray(); lights = GetComponentsInChildren<Light>(true); lamp = F("Lamps")?.GetComponent<Renderer>()?.material;
      foreach (var d in new[] { dl, dr }) if (d != null) foreach (var c in d.GetComponentsInChildren<Collider>(true)) c.gameObject.AddComponent<Click>().site = this; Pose(); }
    class Click : MonoBehaviour { public SiloSite site; void OnMouseDown() { if (HighLogic.LoadedSceneIsFlight) site.hand = !site.hand; } }
    void Update() {
      if (dl == null) return; if (Time.time > next && HighLogic.LoadedSceneIsFlight && FlightGlobals.ready && staticInstance != null) { next = Time.time + .4f; var b = staticInstance.CelestialBody;
          if (hole == null || !Burrow.Holes.Contains(hole)) { b.GetLatLonAlt(transform.TransformPoint(new Vector3(0, depth, 0)), out double la, out double lo, out double alt); hole = Burrow.Add(b, la, lo, radius, depth, alt); }
          inside = false; foreach (var v in FlightGlobals.VesselsLoaded) { if (v == null || v.isEVA) continue; var p = transform.InverseTransformPoint(v.CoM); if (new Vector2(p.x, p.z).magnitude < 4 && p.y > -1 && p.y < depth + 12) { inside = true; break; } } if (inside) shut = Time.time + 8; }
      float goal = hand || HighLogic.LoadedSceneIsFlight && Time.time < shut ? 1 : 0; if (now != goal) { now = Mathf.MoveTowards(now, goal, Time.deltaTime / time); Pose(); } }
    void Pose() { if (dl == null || dr == null) return; float e = now * now * (3 - 2 * now) * angle; dr.localRotation = Quaternion.Euler(0, 0, -e); dl.localRotation = Quaternion.Euler(0, 0, e);
      for (int i = 0; i < 4; i++) { if (body[i] == null || end[i] == null || rod[i] == null) continue; var q = Quaternion.LookRotation(end[i].position - body[i].position, transform.forward); body[i].rotation = q; rod[i].rotation = q; rod[i].position = end[i].position; }
      foreach (var l in lights) if (l != null) l.enabled = now > .01f; if (lamp != null) lamp.SetColor("_EmissiveColor", Color.white); } }
}
