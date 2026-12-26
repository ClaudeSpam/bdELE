using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BDArmory.Damage;

namespace BDArmory.Avionics
{
    /// <summary>
    /// The big hold. Pallets are pulled to the ramp, picked up by one of the two roof cranes and set down anywhere, also on top of each other. Vehicles drive in or are winched in, and are chained down
    /// (the chains are the Airlifter's). In the air everything leaves over the ramp, one after the other or all at once, and gets its parachute.
    /// While it stands in the hold a vehicle is mended and its tanks and ammunition are filled from the aircraft's own.
    /// </summary>
    public class ModuleELEStratoHold : ModuleELETiedown
    {
        [KSPField] public float middle = 11.7f, hingeY = -20.7f, hingeHeight = -3.52f, rampLong = 13.9f, craneFront = 42.5f, craneBack = -32f, hookTop = 1.7f, maxLoad = 260f, reach = 45f, pull = 2.2f, bridge = 3f, hoist = 1.2f;
        [KSPField(isPersistant = true, guiActive = true, guiName = "Stack pallets"), UI_FloatRange(minValue = 1, maxValue = 4, stepIncrement = 1, scene = UI_Scene.Flight)] public float high = 2;
        [KSPField(isPersistant = true, guiActive = true, guiName = "Repair and rearm in the hold"), UI_Toggle(disabledText = "Off", enabledText = "On", scene = UI_Scene.Flight)] public bool workshop = true;
        [KSPField(guiActive = true, guiName = "Crane crew")] public string crew = "Waiting"; [KSPField(guiActive = true, guiName = "Workshop")] public string shop = "Nothing to do"; [KSPField(isPersistant = true)] public bool sideOpen;
        ModuleELERamp ramp; ModuleELEStrato plane; public bool Busy { get; private set; } int leaving; float side, nextWork; Collider[] sideWall; readonly Transform[] doors = new Transform[2]; readonly Vector3[] doors0 = new Vector3[2];
        class Crane { public Transform beam, trolley, hook; public Vector3 beam0, trolley0, hook0; public float y, x, h; public LineRenderer rope; } readonly Crane[] cranes = new Crane[2];
        Transform T => part.transform; static Vector3 V(float x, float y, float h) => new(x, y, -h); Vector3 W(float x, float y, float h) => T.TransformPoint(V(x, y, h)); static void Say(string s) => ScreenMessages.PostScreenMessage(s, 4, ScreenMessageStyle.UPPER_CENTER);
        public IEnumerable<ModuleELECrate> Crates => part.children.Select(c => c.FindModuleImplementing<ModuleELECrate>()).Where(c => c != null); public int PalletCount => Crates.Sum(c => c.Tree().Count(p => p.FindModuleImplementing<ModuleELECrate>() != null)); public int LevelsNow => Crates.Any() ? Crates.Max(c => c.Levels) : 0;

        public override bool Over(Vector3 world, float slack = 0) { var p = T.InverseTransformPoint(world); float up = -p.z - floor; return Mathf.Abs(p.x) < halfWidth + slack && Mathf.Abs(p.y - middle) <= halfLength + slack && up > -.3f && up < height + slack; }

        public override void OnStart(StartState state)
        {
            base.OnStart(state); foreach (var n in new[] { nameof(Drop) }) Events[n].active = false; ramp = part.FindModuleImplementing<ModuleELERamp>(); plane = part.FindModuleImplementing<ModuleELEStrato>();
            for (int i = 0; i < 2; i++) { var c = new Crane { beam = part.FindModelTransform("crane" + i), trolley = part.FindModelTransform("trolley" + i), hook = part.FindModelTransform("hook" + i) }; if (c.beam == null || c.trolley == null || c.hook == null) continue; c.beam0 = c.beam.localPosition; c.trolley0 = c.trolley.localPosition; c.hook0 = c.hook.localPosition; c.y = i == 0 ? craneFront : craneFront - 5; c.h = hookTop; cranes[i] = c; if (HighLogic.LoadedSceneIsFlight) c.rope = Rope("crane rope", .05f); }
            for (int i = 0; i < 2; i++) { doors[i] = part.FindModelTransform(i == 0 ? "JumpDoorR" : "JumpDoorL"); if (doors[i] != null) doors0[i] = doors[i].localPosition; } sideWall = new[] { "col_doorR", "col_doorL" }.Select(n => part.FindModelTransform(n)).Where(t => t != null).Select(t => t.GetComponent<Collider>()).ToArray();
        }
        LineRenderer Rope(string n, float w) { var g = new GameObject(n); g.transform.SetParent(T, false); g.layer = part.gameObject.layer; var l = g.AddComponent<LineRenderer>(); l.useWorldSpace = false; l.startWidth = l.endWidth = w; l.material = new Material(Shader.Find("KSP/Diffuse") ?? Shader.Find("Diffuse")) { color = new Color(.12f, .12f, .13f) }; l.positionCount = 2; return l; }

        // ---------------- anything that is moved as one stiff piece
        class Stiff
        {
            public Vessel v; public ModuleELECrate crate; public Part[] parts; Vector3[] p; Quaternion[] q; public Vector3 size; public Vector3 at; public Quaternion rot;
            /// <summary>at: the middle of its underside. rot: forward is +y, up is -z, like the aircraft.</summary>
            public static Stiff Of(Vessel v)
            {
                var l = new Stiff { v = v, parts = v.parts.ToArray(), crate = v.rootPart.FindModuleImplementing<ModuleELECrate>() }; Vector3 up = v.upAxis, f = l.crate != null ? l.crate.part.transform.up : v.ReferenceTransform.up; f = Vector3.ProjectOnPlane(f, up); if (f.sqrMagnitude < .1f) f = Vector3.ProjectOnPlane(-v.ReferenceTransform.forward, up); if (l.crate != null) up = -l.crate.part.transform.forward; l.rot = Quaternion.LookRotation(-up, f.normalized); l.Measure(); return l;
            }
            public void Measure()
            {
                if (crate != null) { at = crate.Bottom; rot = crate.part.transform.rotation; size = new Vector3(crate.outer.x, crate.outer.y, crate.Height); }
                else
                {
                    var inv = Quaternion.Inverse(rot); Vector3 o = v.rootPart.transform.position, lo = Vector3.one * 1e6f, hi = -lo; foreach (var part in parts) foreach (var c in part.GetComponentsInChildren<Collider>()) { if (!c.enabled || c.isTrigger) continue; var t = c.transform; Bounds b; if (c is MeshCollider mc && mc.sharedMesh != null) b = mc.sharedMesh.bounds; else if (c is BoxCollider bc) b = new Bounds(bc.center, bc.size); else if (c is SphereCollider sc) b = new Bounds(sc.center, Vector3.one * sc.radius * 2); else if (c is CapsuleCollider cc) b = new Bounds(cc.center, Vector3.one * Mathf.Max(cc.height, cc.radius * 2)); else continue; for (int i = 0; i < 8; i++) { var w = inv * (t.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))) - o); lo = Vector3.Min(lo, w); hi = Vector3.Max(hi, w); } }
                    // the wheels: what it stands on now is its underside
                    float down = hi.z; if (Physics.Raycast(o + (Vector3)v.upAxis * 1.5f, -(Vector3)v.upAxis, out var g, 12, 1 << 15)) down = Mathf.Clamp(Vector3.Dot(g.point - o, rot * Vector3.forward), hi.z - .5f, hi.z + 1.2f); size = new Vector3(hi.x - lo.x, hi.y - lo.y, down - lo.z); at = o + rot * new Vector3((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, down);
                }
                var i2 = Quaternion.Inverse(rot); p = parts.Select(x => i2 * (x.transform.position - at)).ToArray(); q = parts.Select(x => i2 * x.transform.rotation).ToArray();
            }
            public void Put(Vector3 pos, Quaternion r, Vector3 speed) { at = pos; rot = r; v.IgnoreGForces(5); for (int i = 0; i < parts.Length; i++) { var x = parts[i]; if (x == null) continue; Vector3 w = pos + r * p[i]; var k = r * q[i]; x.transform.SetPositionAndRotation(w, k); if (x.rb != null) { x.rb.position = w; x.rb.rotation = k; x.rb.velocity = speed; x.rb.angularVelocity = Vector3.zero; } } }
            public bool Gone => v == null || v.state == Vessel.State.DEAD || !v.loaded;
        }
        void Hush(Stiff l, bool on) { if (!on) { CollisionPairs.Free(l); return; } var list = new List<(Collider a, Collider b)>(); foreach (var a in l.parts) if (a != null) foreach (var x in a.GetComponentsInChildren<Collider>()) foreach (var b in vessel.parts) foreach (var y in b.GetComponentsInChildren<Collider>()) if (x != y) list.Add((x, y)); CollisionPairs.KeepApart(l, list); }

        // ---------------- the way over the ramp
        float Slope => ramp != null ? Mathf.Clamp(ramp.angle - ramp.levelAngle, 0, 25) : 12; float GroundH => plane != null ? plane.GroundHeight + .03f : -6.45f;
        float FloorAt(float y) => y >= hingeY ? hingeHeight : Mathf.Max(GroundH, hingeHeight - (hingeY - y) * Mathf.Tan(Slope * Mathf.Deg2Rad)); float FootY => hingeY - (hingeHeight - GroundH) / Mathf.Tan(Mathf.Max(3, Slope) * Mathf.Deg2Rad);
        void Along(float x, float y, float len, bool turned, out Vector3 pos, out Quaternion rot) { float h = len * .4f, a = FloorAt(y + h), b = FloorAt(y - h), pitch = Mathf.Atan2(a - b, 2 * h) * Mathf.Rad2Deg; pos = W(x, y, Mathf.Max((a + b) / 2, FloorAt(y)) + .01f); rot = T.rotation * Quaternion.AngleAxis(-pitch, Vector3.right) * (turned ? Quaternion.AngleAxis(180, Vector3.forward) : Quaternion.identity); }
        bool Turned(Stiff l) => Vector3.Dot(l.rot * Vector3.up, T.up) < 0; Vector3 Speed => part.Rigidbody.velocity;

        // ---------------- places
        struct Box { public float x, y, w, l, top; }
        List<Box> Taken()
        {
            var r = new List<Box>(); foreach (var c in Crates) { var p = T.InverseTransformPoint(c.Bottom); r.Add(new Box { x = p.x, y = p.y, w = c.outer.x, l = c.outer.y, top = -p.z + c.Height }); }
            foreach (var l in loads) { Vector3 lo = Vector3.one * 1e6f, hi = -lo; foreach (var p in PartsOf(l)) foreach (var c in p.GetComponentsInChildren<Collider>()) if (c.enabled && !c.isTrigger) { var b = c.bounds; for (int i = 0; i < 8; i++) { var w = T.InverseTransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))); lo = Vector3.Min(lo, w); hi = Vector3.Max(hi, w); } } if (hi.x > lo.x) r.Add(new Box { x = (lo.x + hi.x) / 2, y = (lo.y + hi.y) / 2, w = hi.x - lo.x, l = hi.y - lo.y, top = -lo.z }); } return r;
        }
        /// <summary>The most forward free piece of floor of that size.</summary>
        bool Room(float w, float l, bool centre, List<Box> taken, out float x, out float y)
        {
            float front = middle + halfLength - .6f, back = middle - halfLength + .4f, half = halfWidth - .25f; x = y = 0; var xs = new List<float>(); if (centre) xs.Add(0); for (float q = -half + w / 2; q <= half - w / 2 + .01f; q += Mathf.Max(.5f, w + .3f)) xs.Add(q);
            for (y = front - l / 2; y - l / 2 >= back; y -= .25f) foreach (var q in xs) { x = q; float a = q, b = y; if (!taken.Any(t => Mathf.Abs(t.x - a) < (t.w + w) / 2 + .1f && Mathf.Abs(t.y - b) < (t.l + l) / 2 + .15f)) return true; } return false;
        }
        double Aboard => vessel.totalMass - part.mass - part.GetResourceMass();
        bool Still() { if (Busy || leaving > 0) { Say("The crew is still busy"); return false; } if (!vessel.LandedOrSplashed || vessel.srfSpeed > .5) { Say("Stand still on the ground first"); return false; } return true; }
        float Far(Vector3 p) => (p - W(0, FootY, GroundH)).magnitude;
        IEnumerable<ModuleELECrate> Pallets => ModuleELECrate.All.Where(q => q != null && q.Rooted && q.vessel != vessel && !q.vessel.packed && q.vessel.srfSpeed < .5 && Far(q.Bottom) < reach).OrderBy(q => Far(q.Bottom));

        // ---------------- buttons
        [KSPEvent(guiActive = true, guiActiveUnfocused = true, unfocusedRange = 45, guiName = "Load the nearest pallet")] public void LoadPallet() { if (!Still()) return; var c = Pallets.FirstOrDefault(); if (c == null) { Say($"No pallet within {reach:0} m of the ramp"); return; } StartCoroutine(Fetch(1)); }
        [KSPEvent(guiActive = true, guiActiveUnfocused = true, unfocusedRange = 45, guiName = "Load every pallet nearby")] public void LoadPallets() { if (!Still()) return; if (!Pallets.Any()) { Say($"No pallet within {reach:0} m of the ramp"); return; } StartCoroutine(Fetch(99)); }
        [KSPEvent(guiActive = true, guiActiveUnfocused = true, unfocusedRange = 45, guiName = "Winch in the nearest vehicle")] public void LoadVehicle()
        {
            if (!Still()) return; var v = FlightGlobals.VesselsLoaded.Where(q => q != null && q != vessel && !q.isEVA && !q.packed && q.rootPart != null && q.LandedOrSplashed && q.srfSpeed < .5 && q.GetTotalMass() > .3f && q.rootPart.FindModuleImplementing<ModuleELECrate>() == null && !Over(q.rootPart.transform.position) && Far(q.CoM) < reach).OrderBy(q => Far(q.CoM)).FirstOrDefault(); if (v == null) { Say($"No vehicle within {reach:0} m of the ramp"); return; } StartCoroutine(Winch(v));
        }
        [KSPEvent(guiActive = true, guiActiveUnfocused = true, unfocusedRange = 45, guiName = "Unload the last load")] public void UnloadLast() { if (Still()) StartCoroutine(Out(1)); }
        [KSPEvent(guiActive = true, guiActiveUnfocused = true, unfocusedRange = 45, guiName = "Unload everything")] public void UnloadAll() { if (Still()) StartCoroutine(Out(999)); }
        [KSPEvent(guiActive = true, guiName = "Airdrop the last load")] public void DropOne() => Airdrop(1);
        [KSPEvent(guiActive = true, guiName = "Mass drop: everything and everyone")] public void DropAllNow() { Airdrop(999); var b = vessel.FindPartModulesImplementing<ModuleELESquadBay>().FirstOrDefault(q => q.Aboard > 0 && !q.Busy); if (b != null && vessel.srfSpeed < 180) b.JumpNow(); }
        [KSPEvent(guiActive = true, guiActiveUnfocused = true, unfocusedRange = 30, guiName = "Side doors")] public void SideDoors() { if (!sideOpen && vessel.srfSpeed > 200) { Say("Too fast for the side doors: slow down to 200 m/s"); return; } sideOpen = !sideOpen; }
        [KSPAction("Side doors")] public void SideAction(KSPActionParam p) => SideDoors(); [KSPAction("Mass drop")] public void MassAction(KSPActionParam p) => DropAllNow(); [KSPAction("Load every pallet nearby")] public void PalletAction(KSPActionParam p) => LoadPallets();

        IEnumerator RampTo(int want) { if (ramp == null) yield break; ramp.want = want; float last = -1, t = Time.time, still = Time.time; while (vessel != null && Time.time - t < 20) { if (Mathf.Abs(ramp.angle - last) > .02f) { last = ramp.angle; still = Time.time; } if (Time.time - still > .5f && ramp.angle >= ramp.levelAngle - 1) break; yield return new WaitForFixedUpdate(); } }
        bool Fail => vessel == null || vessel.packed || !vessel.LandedOrSplashed || vessel.srfSpeed > 2;

        // ---------------- pallets, by crane
        IEnumerator Fetch(int most)
        {
            Busy = true; crew = "Ramp coming down"; yield return RampTo(2);
            for (int n = 0; n < most && !Fail; n++)
            {
                var c = Pallets.FirstOrDefault(); if (c == null) break; var l = Stiff.Of(c.vessel); if (Aboard + c.Weight > maxLoad) { Say($"Too heavy: the hold takes {maxLoad:0} t"); break; } if (l.size.x > 2 * halfWidth - .6f || l.size.z > 4.5f) { Say("That stack is too big for the crane"); break; }
                // on another one if that is allowed, otherwise on the floor
                ModuleELECrate low = null; float x = 0, y = 0, set = floor; var taken = Taken(); float clear = hookTop - .5f - l.size.z;
                foreach (var r in Crates.OrderByDescending(q => T.InverseTransformPoint(q.Bottom).y)) { var top = r; while (top.Uppers.Any()) top = top.Uppers.First(); var p = T.InverseTransformPoint(top.Bottom); float h = -p.z + top.StackTop; if (r.Levels + c.Levels > high || Mathf.Abs(top.outer.x - c.outer.x) > .35f || Mathf.Abs(top.outer.y - c.outer.y) > .4f || h > clear - .1f) continue; low = top; x = p.x; y = p.y; set = h; break; }
                if (low == null && !Room(l.size.x, l.size.y, false, taken, out x, out y)) { Say("No room left in the hold"); break; } float py = y; if (taken.Any(t => t.y < py - .5f && t.top > clear)) { Say("Something in the hold is too high to lift the pallet over"); break; }
                yield return Bring(l, x, hingeY - l.size.y / 2 - .8f); if (l.Gone || Fail) { Hush(l, false); break; }
                // hook on, up, along, down
                var k = cranes[y > middle ? 0 : 1] ?? cranes[0]; Vector3 here = T.InverseTransformPoint(l.at); float cy = here.y, cx = here.x, ch = -here.z; Quaternion r0 = Quaternion.Inverse(T.rotation) * l.rot, flat = Quaternion.AngleAxis(Turned(l) ? 180 : 0, Vector3.forward); float up0 = ch, travel = Mathf.Max(set + .35f, taken.Where(t => t.y < py).Select(t => t.top + .3f).DefaultIfEmpty(floor + .5f).Max()); travel = Mathf.Min(travel, clear);
                crew = "Crane coming to the ramp"; if (k != null) while (!Fail && !l.Gone && !Move(k, cx, cy, up0 + l.size.z + .4f)) { l.Put(W(cx, cy, ch), T.rotation * r0, Speed); yield return new WaitForFixedUpdate(); }
                for (int leg = 0; leg < 3; leg++)
                {
                    crew = leg == 0 ? "Lifting" : leg == 1 ? "Carrying it forward" : low != null ? "Stacking it" : "Setting it down"; while (!Fail && !l.Gone)
                    {
                        float dt = Time.fixedDeltaTime; if (leg == 0) ch = Mathf.MoveTowards(ch, travel, hoist * dt); else if (leg == 1) { cy = Mathf.MoveTowards(cy, y, bridge * dt * Mathf.Clamp(Mathf.Abs(y - cy) + .15f, .15f, 1)); cx = Mathf.MoveTowards(cx, x, 1.2f * dt); } else ch = Mathf.MoveTowards(ch, set + .005f, hoist * dt * Mathf.Clamp(Mathf.Abs(ch - set) + .15f, .15f, 1));
                        var rot = Quaternion.Slerp(r0, flat, leg == 0 ? Mathf.InverseLerp(up0, up0 + .6f, ch) : 1); l.Put(W(cx, cy, ch), T.rotation * rot, Speed); if (k != null) { k.y = cy; k.x = cx; k.h = ch + l.size.z + .4f; KeepClear(k); } if (leg == 0 && ch >= travel - .001f || leg == 1 && Mathf.Abs(cy - y) < .01f && Mathf.Abs(cx - x) < .01f || leg == 2 && ch <= set + .006f) break; yield return new WaitForFixedUpdate();
                    }
                }
                if (l.Gone || Fail) { Hush(l, false); break; } bool ok = low != null ? c.StackOn(new ModuleELECrate.Berth { low = low, on = low.part, pos = W(x, y, set), rot = T.rotation * flat }) : c.JoinHold(part, W(x, y, set), T.rotation * flat); Hush(l, false); if (!ok) { Say("Could not tie it down"); break; } Debug.Log($"[ELE Strato] pallet {c.part.partInfo.name} at {x:0.0}, {y:0.0}, height {set - floor:0.0}, {PalletCount} aboard"); yield return new WaitForSeconds(.3f);
            }
            Busy = false; crew = $"{PalletCount} pallets aboard"; Say(crew);
        }
        bool Move(Crane k, float x, float y, float h) { float dt = Time.fixedDeltaTime; if (Mathf.Abs(k.y - y) > .05f) k.h = Mathf.MoveTowards(k.h, hookTop, hoist * 2 * dt); else k.h = Mathf.MoveTowards(k.h, h, hoist * dt); if (k.h > hookTop - .6f || Mathf.Abs(k.y - y) < .05f) k.y = Mathf.MoveTowards(k.y, y, bridge * 2 * dt); k.x = Mathf.MoveTowards(k.x, x, 1.5f * dt); KeepClear(k); return Mathf.Abs(k.y - y) < .05f && Mathf.Abs(k.x - x) < .05f && Mathf.Abs(k.h - h) < .05f; }
        void KeepClear(Crane k) { var o = cranes[0] == k ? cranes[1] : cranes[0]; if (o == null) return; if (cranes[0] == k) o.y = Mathf.Min(o.y, k.y - 5); else o.y = Mathf.Max(o.y, k.y + 5); o.y = Mathf.Clamp(o.y, craneBack - 5, craneFront + 1); if (Mathf.Abs(o.y - k.y) < 6) o.h = Mathf.MoveTowards(o.h, hookTop, hoist * Time.fixedDeltaTime * 2); }

        /// <summary>From where it stands to that spot, by cable: first behind the ramp, then up it.</summary>
        IEnumerator Bring(Stiff l, float x, float to)
        {
            Hush(l, true); bool back = Turned(l); float half = l.size.y / 2, y = Mathf.Min(FootY - half - .5f, hingeY - rampLong - half); Vector3 p0 = l.at; var q0 = l.rot; Along(x, y, l.size.y, back, out var a, out var r); float time = Mathf.Max(1.5f, (a - p0).magnitude / pull), t = 0; crew = "Pulling it to the ramp";
            while (t < time && !Fail && !l.Gone) { t += Time.fixedDeltaTime; float u = Mathf.SmoothStep(0, 1, t / time); Along(x, y, l.size.y, back, out a, out r); l.Put(Vector3.Lerp(p0, a, u), Quaternion.Slerp(q0, r, u), Speed); yield return new WaitForFixedUpdate(); }
            crew = "Pulling it up the ramp"; while (y < to - .01f && !Fail && !l.Gone) { y = Mathf.MoveTowards(y, to, pull * Time.fixedDeltaTime * Mathf.Clamp(to - y + .15f, .15f, 1)); Along(x, y, l.size.y, back, out a, out r); l.Put(a, r, Speed); yield return new WaitForFixedUpdate(); }
        }
        IEnumerator Winch(Vessel v)
        {
            Busy = true; crew = "Ramp coming down"; yield return RampTo(2); var l = Stiff.Of(v); bool good = false; float x = 0, y = 0; if (l.size.x > 2 * halfWidth - .4f || l.size.z > height) Say($"{v.vesselName} does not fit: {l.size.x:0.0} m wide, {l.size.z:0.0} m high"); else if (Aboard + v.GetTotalMass() > maxLoad) Say($"Too heavy: the hold takes {maxLoad:0} t"); else if (!Room(l.size.x, l.size.y, l.size.x > halfWidth, Taken(), out x, out y)) Say("No room left in the hold"); else good = true;
            if (good) { foreach (var wh in v.FindPartModulesImplementing<ModuleELETruck>()) wh.running = false; yield return Bring(l, x, y); if (!l.Gone && !Fail) { Along(x, y, l.size.y, Turned(l), out var a, out var r); l.Put(a, r, Speed); string why = Tie(v); Say(why ?? v.vesselName + " tied down"); } Hush(l, false); }
            Busy = false; crew = "Waiting";
        }

        // ---------------- out again
        /// <summary>What stands furthest back: a stack of pallets or a vehicle.</summary>
        List<(float y, ModuleELECrate c, Cargo l)> Rear() { var r = Crates.Select(c => (T.InverseTransformPoint(c.Bottom).y, c, (Cargo)null)).ToList(); foreach (var l in loads) if (vessel[l.root] is Part p) r.Add((T.InverseTransformPoint(p.transform.position).y, null, l)); return r.OrderBy(q => q.Item1).ToList(); }
        Stiff Loosen(ModuleELECrate c, Cargo l) { Vessel v = c != null ? c.LeaveHold() : Free(l); if (v == null && c != null) v = c.vessel; if (v == null || v == vessel) return null; var f = v.rootPart.FindModuleImplementing<ModuleELECrate>() != null ? Stiff.Of(v) : LoadLike(v); return f; }
        /// <summary>A vehicle that was tied down keeps the aircraft's own level, not the horizon.</summary>
        Stiff LoadLike(Vessel v) { var l = Stiff.Of(v); Vector3 f = Vector3.Dot(v.ReferenceTransform.up, T.up) < 0 ? -T.up : T.up; l.rot = Quaternion.LookRotation(T.forward, f); l.Measure(); var p = T.InverseTransformPoint(l.at); if (Mathf.Abs(-p.z - floor) > .02f) { } return l; }
        IEnumerator Out(int most)
        {
            Busy = true; crew = "Ramp coming down"; yield return RampTo(2); int n = 0; foreach (var (_, c, cl) in Rear()) { if (n >= most || Fail) break; crew = "Rolling it out"; var l = Loosen(c, cl); if (l == null) continue; Hush(l, true); var p = T.InverseTransformPoint(l.at); float x = p.x, y = p.y, end = Mathf.Min(FootY, hingeY - rampLong) - l.size.y / 2 - 1.5f - n * 0f; bool back = Turned(l); while (y > end && !Fail && !l.Gone) { y -= pull * Time.fixedDeltaTime; Along(x, y, l.size.y, back, out var a, out var r); l.Put(a, r, Speed); yield return new WaitForFixedUpdate(); } if (!l.Gone && most > 1) { Vector3 a0 = l.at, a1 = a0 - Vector3.ProjectOnPlane(T.up, vessel.upAxis).normalized * (8 + n / 3 * 9) + T.right * ((n % 3 - 1) * 8); if (Physics.Raycast(a1 + (Vector3)vessel.upAxis * 8, -(Vector3)vessel.upAxis, out var g, 20, 1 << 15)) a1 = g.point + (Vector3)vessel.upAxis * .05f; float t = 0, time = (a1 - a0).magnitude / pull / 1.5f; while (t < time && !l.Gone && !Fail) { t += Time.fixedDeltaTime; l.Put(Vector3.Lerp(a0, a1, t / time), l.rot, Speed); yield return new WaitForFixedUpdate(); } } Hush(l, false); if (!l.Gone) l.v.ActionGroups.SetGroup(KSPActionGroup.Brakes, true); n++; }
            Busy = false; crew = n > 0 ? $"{n} unloaded" : "The hold is empty"; Say(crew);
        }
        public int Dropped { get; private set; }
        public void Airdrop(int most)
        {
            if (Busy || leaving > 0) { Say("The crew is still busy"); return; } if (vessel.LandedOrSplashed) { StartCoroutine(Out(most)); return; } if (!Rear().Any()) { Say("Nothing to drop in the hold"); return; } if (DropChute.Height(vessel.CoM) < 80) { Say("Too low for an airdrop: at least 80 m"); return; } if (vessel.srfSpeed > 230) { Say("Too fast for the ramp: slow down to 230 m/s"); return; } StartCoroutine(Dropping(most));
        }
        IEnumerator Dropping(int most)
        {
            Busy = true; crew = "Ramp opening"; yield return RampTo(1); int n = 0; foreach (var (_, c, cl) in Rear()) { if (n >= most || vessel == null || vessel.LandedOrSplashed) break; var l = Loosen(c, cl); if (l == null) continue; n++; leaving++; StartCoroutine(Away(l)); crew = $"{n} away"; yield return new WaitForSeconds(Mathf.Clamp(l.size.y / 7, .7f, 1.6f)); }
            while (leaving > 0) yield return new WaitForFixedUpdate(); if (ramp != null && Rear().Count == 0) ramp.want = 0; Busy = false; Say($"{n} loads away");
        }
        IEnumerator Away(Stiff l)
        {
            Hush(l, true); l.v.ActionGroups.SetGroup(KSPActionGroup.Brakes, false); var p = T.InverseTransformPoint(l.at); float x = p.x, y = p.y, h = -p.z, v = 0, end = hingeY - rampLong - l.size.y / 2 - 1.5f; var q = Quaternion.Inverse(T.rotation) * l.rot; Say("Load away: " + l.v.vesselName);
            while (y > end && !l.Gone && vessel != null && !vessel.packed) { v = Mathf.Min(14, v + 5 * Time.fixedDeltaTime); y -= v * Time.fixedDeltaTime; float slope = y < hingeY ? Mathf.Min(0, (y - hingeY) * Mathf.Tan((ramp != null ? ramp.angle - ramp.levelAngle : 0) * Mathf.Deg2Rad)) : 0; l.Put(W(x, y, h + slope), T.rotation * q, part.Rigidbody.GetPointVelocity(l.at) - T.up * v); yield return new WaitForFixedUpdate(); }
            leaving--; if (!l.Gone) { DropChute.On(l.v); Dropped++; } yield return new WaitForSeconds(2.5f); Hush(l, false);
        }

        // ---------------- the workshop
        void Work()
        {
            if (Time.time < nextWork) return; nextWork = Time.time + 1; if (!workshop || loads.Count == 0) { shop = workshop ? "Nothing to do" : "Off"; return; } int hurt = 0, filled = 0;
            foreach (var l in loads) foreach (var p in PartsOf(l))
            {
                if (p == null) continue; var hp = p.FindModuleImplementing<HitpointTracker>(); if (hp != null) { float max = hp.GetMaxHitpoints(); if (max > 0 && hp.Hitpoints < max * .995f) { hp.AddHealth(max * .02f); hurt++; } }
                foreach (var r in p.Resources) { if (r.amount >= r.maxAmount * .999) continue; var from = part.Resources[r.resourceName]; if (from == null || from.amount < from.maxAmount * .1) continue; double give = System.Math.Min(System.Math.Min(r.maxAmount * .04, r.maxAmount - r.amount), from.amount); from.amount -= give; r.amount += give; filled++; }
            }
            shop = hurt + filled == 0 ? "Everything is ready" : (hurt > 0 ? $"Mending {hurt} part{(hurt > 1 ? "s" : "")}" : "") + (hurt > 0 && filled > 0 ? ", " : "") + (filled > 0 ? "filling up" : "");
        }

        // ---------------- what one sees
        void LateUpdate()
        {
            if (HighLogic.LoadedSceneIsFlight && vessel == null) return; bool jump = HighLogic.LoadedSceneIsFlight && !vessel.LandedOrSplashed && vessel.FindPartModulesImplementing<ModuleELESquadBay>().Any(b => b.Busy); if (sideOpen && HighLogic.LoadedSceneIsFlight && vessel.srfSpeed > 220) sideOpen = false; float goal = sideOpen || jump ? 1 : 0; if (side != goal || Time.frameCount % 300 == 0) { side = Mathf.MoveTowards(side, goal, Time.deltaTime / 2.5f); float o = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .25f, side)) * .22f, s = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.2f, 1, side)) * 2.05f; for (int i = 0; i < 2; i++) if (doors[i] != null) doors[i].localPosition = doors0[i] + new Vector3(i == 0 ? o : -o, -s, 0); foreach (var c in sideWall) if (c != null) c.enabled = side < .6f; }
            foreach (var k in cranes) { if (k == null) continue; float y = Mathf.Clamp(k.y, craneBack - 5, craneFront + 1); k.beam.localPosition = new Vector3(k.beam0.x, y, k.beam0.z); k.trolley.localPosition = new Vector3(k.x, 0, k.trolley0.z == 0 ? 0 : k.trolley0.z); k.hook.localPosition = new Vector3(k.x, 0, -k.h - k.beam0.z); if (k.rope != null) { k.rope.SetPosition(0, new Vector3(k.x, y, k.beam0.z)); k.rope.SetPosition(1, new Vector3(k.x, y, -k.h)); } }
        }
        public override void OnUpdate() { base.OnUpdate(); if (HighLogic.LoadedSceneIsFlight && vessel != null && !vessel.packed) Work(); Events[nameof(DropOne)].active = Events[nameof(DropAllNow)].active = !vessel.LandedOrSplashed; Events[nameof(UnloadLast)].active = Events[nameof(UnloadAll)].active = Events[nameof(LoadPallet)].active = Events[nameof(LoadPallets)].active = Events[nameof(LoadVehicle)].active = vessel.LandedOrSplashed && !Busy; }
    }
}
