using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BDArmory.Control;
using BDArmory.Damage;
using BDArmory.Extensions;
using BDArmory.Weapons;

namespace BDArmory.Avionics
{
    public enum SquadOrder { Hold, Move, Attack, Cover, Load, FallBack }

    /// <summary>
    /// An infantry squad of six. To the game it is one part, so BDArmory's teams, target finding, guard mode and damage work as on any vehicle; the soldiers are bodies without physics.
    /// You give the order. Who runs when, who covers whom, where to lie down, who picks up the machine gun and when to give up is theirs to decide.
    /// </summary>
    public class ModuleELESquad : PartModule
    {
        [KSPField(isPersistant = true)] public string men = "leader,rifle,mg,at,sniper,medic";
        [KSPField(isPersistant = true)] public string order = "Hold";
        [KSPField(guiActive = true, guiName = "Squad")] public string status = "";
        public const int Full = 6; static readonly string[] Names = { "Alpha", "Bravo", "Charlie", "Delta", "Echo", "Foxtrot", "Golf", "Hotel", "India", "Juliett", "Kilo", "Lima" }; static int named;
        [KSPField(isPersistant = true)] public string fire = "Free", stance = "Auto", shape = "Wedge", way0 = "Bound"; [KSPField(isPersistant = true)] public bool quiet;
        public static readonly string[] Fires = { "Free", "Return", "Hold" }, Stances = { "Auto", "Stand", "Kneel", "Prone" }, Shapes = { "Wedge", "Line", "File", "Spread" }, Ways = { "Bound", "Rush", "Flank" };
        public readonly List<Soldier> All = new(); public SquadOrder Order { get; private set; } = SquadOrder.Hold; public MissileFire WM { get; private set; } public Vessel Enemy { get; private set; }
        public int Fit => All.Count(s => s.Ok); public Vessel Sees => seesEnemy ? Enemy : null; public int Alive => All.Count(s => s.alive); public bool UnderFire => Time.time < fireTill; public string Note = "";
        Vector3d goal, lead, was; List<Vector3d> way = new(); int wp; Vessel aim; ModuleELESquadBay ride; Vector3 face; float fireTill, look, lastHp = -1, wound, bound, nextShooter, planned, broke, orderAt; bool first = true, ending, seesEnemy; HitpointTracker hp; int shooter;
        class Arm { public ModuleWeapon w; public Transform foot, yawT, pitchT; public Transform[] fire; public string kind; public double had; }
        readonly List<Arm> arms = new();

        // ---------------- life
        public override void OnStart(StartState state)
        {
            var icon = part.FindModelTransform("icon"); if (icon != null && state != StartState.None) foreach (var r in icon.GetComponentsInChildren<Renderer>()) r.enabled = false; hp = part.FindModuleImplementing<HitpointTracker>(); if (System.Enum.TryParse(order, out SquadOrder o) && o != SquadOrder.Load) Order = o;
            if (state == StartState.Editor) { foreach (var r in men.Split(',')) if (r != "") show.Add(new Soldier(r, show.Count % 3 == 1) { posed = true, act = show.Count % 3 == 2 ? Soldier.Do.Kneel : Soldier.Do.Ready }); return; } foreach (var w in part.FindModulesImplementing<ModuleWeapon>()) { string k = w.fireTransformName.Replace("fire", ""); var t = part.FindModelTransform("yaw" + k); if (t == null) continue; arms.Add(new Arm { w = w, kind = k, yawT = t, foot = t.parent, pitchT = part.FindModelTransform("pitch" + k), fire = part.FindModelTransforms(w.fireTransformName) }); }
        }
        void Muster()
        {
            first = false; WM = part.FindModuleImplementing<MissileFire>(); lead = was = Spot.Of(part.transform.position); goal = lead; face = Head(); var roles = men.Split(',').Where(r => r != "").ToArray(); int i = 0; if (vessel.vesselName.Contains("Infantry Squad")) vessel.vesselName = Names[named++ % Names.Length] + " Squad";
            foreach (var r in roles) { var s = new Soldier(r, (part.flightID + i) % 3 == 1); s.yaw = s.wantYaw = Yaw(face); s.at = s.goal = Spot.Of(Ground(Spot.At(lead) + Slot(i, face, false))); Body(s); All.Add(s); i++; } if (from != null) { var f = from; from = null; f(this); }
        }
        /// <summary>Set before the squad musters, for one that steps out of a carrier.</summary>
        public System.Action<ModuleELESquad> from;
        /// <summary>For when the squad had already mustered by the time it was told.</summary>
        public void Told() { if (first || from == null || All.Count == 0) return; var f = from; from = null; f(this); }
        void Body(Soldier s) { var g = new GameObject("soldier hit") { layer = 0 }; g.transform.SetParent(part.transform, false); s.hit = g.AddComponent<CapsuleCollider>(); s.hit.radius = .13f; s.hit.height = .56f; foreach (var o in All) if (o.hit != null) Physics.IgnoreCollision(o.hit, s.hit); }
        Vector3 Up => FlightGlobals.getUpAxis(part.transform.position); Vector3 Head() => Vector3.ProjectOnPlane(part.transform.up, Up).normalized; float Yaw(Vector3 d) => Vector3.SignedAngle(Soldier.North(Up), Vector3.ProjectOnPlane(d, Up), Up); Vector3 Ground(Vector3 p) => Spot.Floor(p, Up, out var g) ? g : p;
        void OnDestroy() { if (!ending && HighLogic.LoadedSceneIsFlight && FlightGlobals.currentMainBody != null && part != null && part.State == PartStates.DEAD) Fallen.Leave(All.ToList()); else foreach (var s in All) s.Gone(); if (jump != null) foreach (var j in jump) j.Gone(); All.Clear(); foreach (var s in show) s.Gone(); show.Clear(); }
        public override void OnSave(ConfigNode node) { if (All.Count > 0) men = string.Join(",", All.Where(s => s.alive).Select(s => s.role)); order = Order.ToString(); node.SetValue("men", men, true); node.SetValue("order", order, true); }

        // ---------------- orders
        void Give(SquadOrder o, string say) { Order = o; orderAt = Time.time; ride = null; aim = null; way.Clear(); wp = 0; broke = 0; Note = say; foreach (var s in All) s.cover = null; if (o != SquadOrder.FallBack && WM != null && !WM.guardMode) WM.ToggleGuardMode(); }
        public void Hold() { Give(SquadOrder.Hold, "Holding"); lead = goal = Spot.Of(Middle()); }
        public void Move(Vector3 to) { Give(SquadOrder.Move, "Moving"); Path(to); }
        public void Attack(Vessel v) { Give(SquadOrder.Attack, "Attacking " + v.vesselName); aim = v; Path(v.CoM); }
        public void Attack(Vector3 to) { Give(SquadOrder.Attack, "Attacking"); Path(to); }
        /// <summary>Turns the squad to look this way.</summary>
        public void Look(Vector3 d) { d = Vector3.ProjectOnPlane(d, Up); if (d.sqrMagnitude > .01f) face = d.normalized; }
        public void Smoke() => CMDropper();
        /// <summary>May the weapons speak now?</summary>
        public bool MayFire => fire == "Free" || fire == "Return" && (UnderFire || Time.time < angry); float angry;
        public void TakeCover() { Give(SquadOrder.Cover, "Taking cover"); lead = goal = Spot.Of(Middle()); foreach (var s in All) s.coverAt = 0; }
        public void FallBack(Vector3? to = null)
        {
            var me = Middle(); Vector3 away = Enemy != null ? Vector3.ProjectOnPlane(me - Enemy.CoM, Up).normalized : -face; Give(SquadOrder.FallBack, "Falling back"); var home = to == null ? FlightGlobals.VesselsLoaded.Where(v => v != vessel && v.LandedOrSplashed && Friend(v) && v.FindPartModuleImplementing<ModuleELESquad>() == null && Vector3.Dot((v.CoM - me).normalized, away) > .1f).OrderBy(v => (v.CoM - me).sqrMagnitude).FirstOrDefault() : null;
            if (WM != null) CMDropper(); Path(to ?? (home != null && (home.CoM - me).magnitude < 900 ? home.CoM + away * 12 : me + away * 300));
        }
        /// <summary>The carrier they are still climbing out of.</summary>
        public ModuleELESquadBay Leaving;
        public void Spread(Vector3 to) { Give(SquadOrder.Hold, "Out and holding"); lead = goal = Spot.Of(to); face = Vector3.ProjectOnPlane(to - part.transform.position, Up).normalized; }
        List<Jumper> jump; ModuleELESquadBay plane; public bool InTheAir => jump != null; public IReadOnlyList<Jumper> Jumpers => jump;
        /// <summary>Out of an aircraft, one after the other. They gather where the middle of them comes down.</summary>
        public void Jump(ModuleELESquadBay b) { plane = b; jump = new(); int i = 0; foreach (var s in All) { if (!s.Ok) continue; s.inside = true; jump.Add(new Jumper { s = s, wait = .3f + i++ * .32f }); } Give(SquadOrder.Hold, "Jumping"); }
        void Falling(float dt)
        {
            var up = Up; foreach (var j in jump) j.Step(dt, up, plane); foreach (var s in All) if (s.hit != null && s.hit.enabled) s.hit.enabled = false; vessel.IgnoreGForces(10); if (jump.All(j => j.down && j.open <= 0)) { foreach (var j in jump) j.Gone(); jump = null; plane = null; var m = Middle(); face = Head(); Hold(); Note = "Down and gathering"; return; }
            var l = jump.Where(j => j.Out).ToList(); Vector3 at, w; if (l.Count == 0 && plane != null && plane.vessel != null) { at = plane.Hatch; w = plane.vessel.srf_velocity; } else { at = Vector3.zero; w = Vector3.zero; foreach (var j in l) { at += Spot.At(j.s.at); w += j.speed; } at /= Mathf.Max(1, l.Count); w /= Mathf.Max(1, l.Count); } if (jump.Any(j => !j.Out)) at -= up * 25; else at += up * .55f;
            var d = at - part.transform.position; if (d.magnitude > 30) { vessel.SetPosition(at, true); d = Vector3.zero; } part.rb.velocity = w + Vector3.ClampMagnitude(d * 3, 25) - Krakensbane.GetFrameVelocityV3f(); part.rb.angularVelocity = Vector3.zero; part.rb.rotation = Quaternion.LookRotation(-up, face); status = $"{jump.Count(j => j.Out && !j.down)} in the air, {jump.Count(j => j.down)} down";
        }
        bool Exit(Soldier s, float dt)
        {
            if (s.leave <= 0) return false; if (Leaving == null || Leaving.vessel == null) { s.leave = 0; return false; } s.leave -= dt; if (s.leave > 1) return true; if (s.leave <= 0) { s.at = s.goal = Spot.Of(Leaving.Door(.6f)); return false; }
            Vector3 a = Leaving.part.transform.TransformPoint(Leaving.sill), b = Leaving.Door(.6f); s.at = Spot.Of(s.leave > .5f ? Vector3.Lerp(a, a - Leaving.Back * 1.2f, (s.leave - .5f) * 2) : Vector3.Lerp(b, a, s.leave * 2)); s.goal = s.at; s.speed = Soldier.RunSpeed * .7f; s.wantYaw = Yaw(Leaving.Back); return true;
        }
        void CMDropper() { foreach (var c in part.FindModulesImplementing<BDArmory.CounterMeasure.CMDropper>()) c.DropCM(); }
        public bool Load(ModuleELESquadBay b) { if (b == null || !b.CanTake(this)) return false; Give(SquadOrder.Load, "Loading into " + b.vessel.vesselName); ride = b; b.Expect(this); Path(b.Door(3f)); return true; }
        public bool Friend(Vessel v) { var w = v.FindPartModuleImplementing<MissileFire>(); return w != null && WM != null && w.Team == WM.Team; }
        void Path(Vector3 to) { goal = Spot.Of(to); lead = Spot.Of(Middle()); planned = Time.time; way.Clear(); wp = 0; if (Order == SquadOrder.Attack && way0 == "Flank" && (to - Middle()).magnitude > 120) { var d0 = Vector3.ProjectOnPlane(to - Middle(), Up); var s0 = Vector3.Cross(Up, d0.normalized) * ((part.flightID & 1) == 0 ? 1 : -1); way.Add(Spot.Of(Ground(Middle() + d0 * .45f + s0 * d0.magnitude * .45f))); way.Add(Spot.Of(Ground(Middle() + d0 * .85f + s0 * d0.magnitude * .35f))); way.Add(goal); return; } if ((to - Middle()).magnitude > 60) { var r = TaxiRoute.Find(vessel, to, 3f); if (r != null) foreach (var g in r) way.Add(Spot.Of(vessel.mainBody.GetWorldSurfacePosition(g.x, g.y, g.z))); } way.Add(goal); }
        public Vector3 Middle() { var l = All.Where(s => s.Ok && !s.inside).ToList(); if (l.Count == 0) l = All.Where(s => s.alive).ToList(); if (l.Count == 0) return part.transform.position; Vector3 m = Vector3.zero; foreach (var s in l) m += Spot.At(s.at); return m / l.Count; }

        // ---------------- thinking
        Vector3 Slot(int i, Vector3 f, bool ring) { if (!ring && shape != "Wedge") { var r0 = Vector3.Cross(FlightGlobals.getUpAxis(), f); return shape == "Line" ? r0 * ((i + 1) / 2 * (i % 2 == 0 ? 1 : -1) * 2.8f) : shape == "File" ? -f * (i * 2.4f) : r0 * ((i % 3 - 1) * 7f) - f * (i / 3 * 7f); } var up = FlightGlobals.getUpAxis(); var r = Vector3.Cross(up, f); if (ring) return Quaternion.AngleAxis(i * 60, up) * f * 3.6f; Vector2[] w = { new(0, 0), new(-2.6f, -2.2f), new(2.6f, -2.2f), new(-5.2f, -4.4f), new(5.2f, -4.4f), new(0, -5) }; var q = w[i % 6]; return r * q.x + f * q.y; }
        void Look()
        {
            if (Time.time < look) return; look = Time.time + .7f; var me = Middle() + Up * .6f; Vessel best = WM.currentTarget?.Vessel; if (best == null || !best.LandedOrSplashed || (best.CoM - me).magnitude > 1500) { float d = 1200; foreach (var v in FlightGlobals.VesselsLoaded) { if (v == vessel || !v.LandedOrSplashed) continue; float q = (v.CoM - me).magnitude; if (q > d) continue; var w = v.FindPartModuleImplementing<MissileFire>(); if (w == null || w.Team == WM.Team || w.Team.Neutral || w.Team.IsFriendly(WM.Team)) continue; d = q; best = v; } }
            Enemy = best; seesEnemy = best != null && !Physics.Linecast(me, best.CoM + Up * .5f, 1 << 15, QueryTriggerInteraction.Ignore); foreach (var b in CrewSenses.Look()) if (b.kind == CrewSenses.Kind.Blast && (b.at - me).magnitude < b.radius + 10) fireTill = Mathf.Max(fireTill, Time.time + 6); if (WM.underFire || WM.underAttack) fireTill = Mathf.Max(fireTill, Time.time + 5);
        }
        void Losses()
        {
            if (hp == null) return; float h = hp.Hitpoints, each = hp.GetMaxHitpoints() / Full; if (lastHp < 0) { lastHp = h; return; } if (h < lastHp - .01f) { wound += lastHp - h; fireTill = Time.time + 8; } lastHp = h;
            while (wound >= each) { wound -= each; var v = All.Where(s => s.Ok && !s.inside).OrderBy(s => (s.act == Soldier.Do.Prone ? 1.6f : 1) * (s.cover != null && s.there ? 1.8f : 1) * Random.value).FirstOrDefault(); if (v == null) break; v.hurt = true; v.hurtAt = Time.time; v.helped = 0; v.act = Soldier.Do.Down; v.speed = 0; Note = $"{v.role} is hit"; }
            foreach (var s in All) if (s.alive && s.hurt && Time.time - s.hurtAt > 45 * s.nerve) { s.alive = false; Note = $"{s.role} is lost"; }
            // the big weapons are not left lying about
            foreach (var need in new[] { "mg", "at" }) if (All.Any(s => s.role == need && !s.Ok) && !All.Any(s => s.role == need && s.Ok)) { var from = All.First(s => s.role == need && !s.Ok); var to = All.Where(s => s.Ok && s.role is "rifle" or "medic" && s.Ok).OrderBy(s => s.role == "rifle" ? 0 : 1).FirstOrDefault(); if (to != null && Time.time - from.hurtAt > 6) { Swap(to, from); Note = $"{to.role} gun taken over"; } }
        }
        static void Swap(Soldier a, Soldier b) { (a.role, b.role) = (b.role, a.role); if (a.gun == null || b.gun == null) return; (a.gun, b.gun) = (b.gun, a.gun); a.gun.SetParent(a.Root.transform, false); b.gun.SetParent(b.Root.transform, false); }
        void Medic()
        {
            var m = All.FirstOrDefault(s => s.role == "medic" && s.Ok) ?? (UnderFire ? null : All.FirstOrDefault(s => s.Ok && s.role is "rifle" or "leader" && s.Ok)); var h = All.Where(s => s.alive && s.hurt).OrderBy(s => s.hurtAt).FirstOrDefault(); if (m == null || h == null) return;
            var p = Spot.At(h.at); m.goal = Spot.Of(p + Vector3.ProjectOnPlane(Spot.At(m.at) - p, Up).normalized * .45f); m.pace = Soldier.RunSpeed; if ((Spot.At(m.at) - p).magnitude > .9f) return; m.act = Soldier.Do.Kneel; m.pitch = -30; m.wantYaw = Yaw(p - Spot.At(m.at)); h.hurtAt += Time.fixedDeltaTime; h.helped += Time.fixedDeltaTime;
            if (h.helped < 9) return; h.hurt = false; h.act = Soldier.Do.Kneel; float each = hp.GetMaxHitpoints() / Full; hp.Hitpoints = Mathf.Min(hp.GetMaxHitpoints(), hp.Hitpoints + each * .7f); lastHp = hp.Hitpoints; Note = $"{h.role} is back up";
        }
        /// <summary>Something solid between him and the enemy, not far off and not already taken.</summary>
        Vector3d? Shelter(Soldier s, Vector3 from, float reach)
        {
            var me = Spot.At(s.at); float best = 1e9f; Vector3d? got = null; for (float r = 1.5f; r <= reach; r += 2.5f) { for (int i = 0; i < 10; i++)
            {
                var q = me + Quaternion.AngleAxis(i * 36 + r * 11, Up) * face * r; if (!Spot.Floor(q, Up, out q)) continue; var eye = q + Up * .28f; if (Physics.CheckSphere(q + Up * .45f, .2f, 1 << 0, QueryTriggerInteraction.Ignore)) continue; if (All.Any(o => o != s && o.cover != null && (Spot.At(o.cover.Value) - q).magnitude < 1.1f)) continue;
                if (!Physics.Linecast(eye, from, out var h, (1 << 0) | (1 << 15), QueryTriggerInteraction.Ignore) || h.distance > 4.5f || h.collider.GetComponentInParent<ModuleELESquad>() != null) continue; var v = h.collider.GetComponentInParent<Part>(); if (v != null && v.vessel.srfSpeed > 1) continue; float c = r + h.distance; if (c < best) { best = c; got = Spot.Of(q); }
            } if (got != null) break; } return got;
        }
        public string Doing => Alive == 0 ? "lost" : $"{Order}, {Fit} of {Full} fit{(UnderFire ? ", under fire" : "")}{(Enemy != null ? $", enemy at {(Enemy.CoM - part.transform.position).magnitude:0} m" : "")}";

        void Brain(float dt)
        {
            Look(); Losses(); if (Fit == 0) { ending = false; Fallen.Leave(All.ToList()); All.Clear(); Hardpoints.Quiet = true; vessel.Die(); Hardpoints.Quiet = false; return; }
            // two thirds gone: nobody has to tell them
            if (Fit <= 2 && All.Count > 3 && UnderFire && Order is SquadOrder.Hold or SquadOrder.Attack or SquadOrder.Move && Fit <= 2 && UnderFire && Time.time - orderAt > 5) { FallBack(); Note = "Too many hit, pulling out"; }
            bool fight = Enemy != null && seesEnemy && (Enemy.CoM - Middle()).magnitude < 900; Vector3 to = Vector3.ProjectOnPlane((Enemy != null ? Enemy.CoM : Spot.At(goal)) - Middle(), Up), mid = Middle(); float far = to.magnitude;
            // the point they gather on walks along the way, and waits for the slowest
            bool going = Order is SquadOrder.Move or SquadOrder.Attack or SquadOrder.FallBack or SquadOrder.Load && wp < way.Count; if (UnderFire) angry = Time.time + 20; if (Order == SquadOrder.Attack && fight && far < (way0 == "Rush" ? 40 : 260) && !(way0 == "Flank" && wp < way.Count - 1)) going = false;
            if (Order == SquadOrder.Attack && aim != null && Time.time - planned > 20 && (Spot.At(goal) - aim.CoM).magnitude > 60) Path(aim.CoM); if (Order == SquadOrder.Attack && aim != null && (aim.state == Vessel.State.DEAD || aim.parts.Count == 0)) { Hold(); Note = "Target destroyed, holding"; }
            float pace = Order is SquadOrder.FallBack or SquadOrder.Load || UnderFire || fight ? Soldier.RunSpeed : (Spot.At(goal) - mid).magnitude > 80 ? Soldier.RunSpeed * .8f : 1.3f; if (quiet && !UnderFire) pace = Mathf.Min(pace, .9f);
            if (going) { Vector3 l = Spot.At(lead), n = Spot.At(way[wp]), d = Vector3.ProjectOnPlane(n - l, Up); if (d.magnitude < 1.5f) wp++; else { face = Vector3.RotateTowards(face, d.normalized, dt * 1.5f, 0).normalized; if ((mid - l).magnitude < 6 + pace * 1.5f) lead = Spot.Of(l + d.normalized * Mathf.Min(d.magnitude, pace * dt)); } }
            else if (Order is SquadOrder.Move or SquadOrder.FallBack && wp >= way.Count && way.Count > 0 && All.All(s => !s.Ok || s.there)) { bool fb = Order == SquadOrder.FallBack; Give(SquadOrder.Hold, fb ? "Regrouped, holding" : "In place, holding"); }
            if (fight) face = Vector3.RotateTowards(face, to.normalized, dt * 1.2f, 0).normalized; if (Time.time > bound + 5) bound = Time.time; bool even = Mathf.FloorToInt(Time.time / 4.5f) % 2 == 0;
            for (int i = 0; i < All.Count; i++)
            {
                var s = All[i]; if (!s.Ok || s.inside) continue; Vector3 at = Spot.At(lead); s.pace = pace * Mathf.Lerp(.95f, 1.06f, s.nerve - .5f); s.pitch = 0;
                if (Order == SquadOrder.Load && ride != null) { Board(s, i); continue; }
                bool myTurn = !fight || Order == SquadOrder.FallBack || way0 == "Rush" || (i % 2 == 0) == even;                                             // half runs while the other half shoots
                if (going) { s.cover = null; if (myTurn) s.goal = Spot.Of(at + Slot(i, face, false)); else s.goal = s.at; }
                else if (fight || UnderFire || Order == SquadOrder.Cover) { if (s.cover == null && Time.time > s.coverAt) { s.coverAt = Time.time + Random.Range(5f, 9f); s.cover = Shelter(s, Enemy != null ? Enemy.CoM + Up : at + face * 200 + Up * 20, Order == SquadOrder.Cover ? 22 : 9); } var line = at + Vector3.Cross(Up, face) * ((i - 2.5f) * 3.2f) - face * (i % 2 * 1.2f); s.goal = s.cover ?? Spot.Of(line); }
                else { s.cover = null; s.goal = Spot.Of(at + Slot(i, face, true)); }
                if (s.speed > .3f) { s.act = Soldier.Do.Ready; continue; }
                if (fight) { var a = Enemy.CoM - Spot.At(s.at) - Up * .35f; s.wantYaw = Yaw(a); s.pitch = 90 - Vector3.Angle(a, Up); bool low = UnderFire || Order == SquadOrder.Cover; s.act = s.role == "at" ? Soldier.Do.Rocket : s.role is "mg" or "sniper" || low && s.cover == null ? Soldier.Do.Prone : s.cover != null || far < 350 ? Soldier.Do.Kneel : Soldier.Do.Aim; if (Order == SquadOrder.Cover && s.role != "leader" && s.cover != null) s.act = Soldier.Do.Prone; if (s.act == Soldier.Do.Prone && Mathf.Abs(s.pitch) > 14) s.act = Soldier.Do.Kneel; }
                else if (Order == SquadOrder.Cover || UnderFire) { s.act = Soldier.Do.Prone; s.wantYaw = Yaw(face); }
                else { bool rest = !going && s.there; s.act = !rest ? Soldier.Do.Ready : s.role == "leader" && Time.time - orderAt < 4 ? Soldier.Do.Point : i % 2 == 0 ? Soldier.Do.Ready : Soldier.Do.Kneel; if (rest) s.wantYaw = Yaw(Quaternion.AngleAxis(i * 60, Up) * face); }
            }
            if (stance != "Auto") foreach (var s in All) if (s.Ok && !s.inside && s.speed <= .3f && s.act != Soldier.Do.Rocket) s.act = stance == "Prone" ? Soldier.Do.Prone : stance == "Kneel" ? Soldier.Do.Kneel : fight ? Soldier.Do.Aim : Soldier.Do.Ready;
            Medic(); bool still = false; foreach (var s in All) if (Exit(s, dt)) still = true; else s.Step(dt, Up, false); if (!still) Leaving = null; if (Order == SquadOrder.Load && ride != null && All.All(s => !s.Ok || s.inside)) { ending = true; ride.Take(this); }
        }
        void Board(Soldier s, int i)
        {
            if (ride == null || ride.vessel == null || ride.vessel.srfSpeed > 2) { if (Time.time - orderAt > 90 || ride?.vessel == null) { Hold(); Note = "Carrier left without us"; } s.goal = s.at; return; }
            Vector3 door = ride.Door(1.6f), p = Spot.At(s.at); bool open = ride.Open; s.pace = Soldier.RunSpeed; if (wp < way.Count - 1 && (door - p).magnitude > 40) { s.goal = Spot.Of(Spot.At(lead) + Slot(i, face, false)); return; } wp = way.Count;
            if (!open) { s.goal = Spot.Of(ride.Door(3.2f) + Vector3.Cross(Up, ride.Back) * ((i - 2.5f) * .8f)); if (s.there) { s.act = Soldier.Do.Kneel; s.wantYaw = Yaw(Quaternion.AngleAxis((i - 2.5f) * 40, Up) * ride.Back); } return; }
            if (!s.climbing && (door - p).magnitude > .8f) { if (Time.time - orderAt > 2 + i * .5f) s.goal = Spot.Of(door); return; } s.climbing = true; ride.Climb(s, Time.fixedDeltaTime);
        }

        // ---------------- body and weapons
        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || part.State == PartStates.DEAD) return; if (vessel.packed || part.rb == null) { if (All.Count > 0) was = Spot.Of(part.transform.position); return; } if (first) Muster(); if (jump != null) { Falling(Time.fixedDeltaTime); return; } if (WM == null || All.Count == 0) return; Brain(Time.fixedDeltaTime); if (ending || All.Count == 0 || part == null || part.State == PartStates.DEAD) return;
            // the part itself glides along in the middle of them, just off the ground
            var up = Up; var want = Ground(Middle()) + up * .55f; var d = want - part.transform.position; if (d.magnitude > 40) { vessel.SetPosition(want, true); d = Vector3.zero; } part.rb.velocity = Vector3.ClampMagnitude(d / Time.fixedDeltaTime * .2f, 12) - Krakensbane.GetFrameVelocityV3f(); part.rb.angularVelocity = Vector3.zero; part.rb.rotation = Quaternion.LookRotation(-up, face); vessel.IgnoreGForces(2);
            if (!part.GroundContact) { part.GroundContact = true; if (!vessel.GroundContacts.Contains(part)) vessel.GroundContacts.Add(part); } if (!vessel.Landed) vessel.checkLanded();
            foreach (var s in All) { if (s.hit == null) continue; bool on = s.alive && !s.inside && !s.climbing && s.leave <= 0 && Leaving == null && Order != SquadOrder.Load; if (s.hit.enabled != on) s.hit.enabled = on; bool low = s.act is Soldier.Do.Prone or Soldier.Do.Down; var t = s.hit.transform; t.position = Spot.At(s.at) + up * (low ? .22f : .42f); t.rotation = Quaternion.FromToRotation(Vector3.up, low ? Quaternion.AngleAxis(s.yaw, up) * Soldier.North(up) : up); }
            Weapons(up); status = Doing;
        }
        float settled, idle;
        /// <summary>No shot for this long, by the weapon's own reload clock.</summary>
        static void Wait(ModuleWeapon w, float s) => w.timeFired = Mathf.Max(w.timeFired, Time.time - 60f / Mathf.Max(1f, w.roundsPerMinute) + s);
        void Weapons(Vector3 up)
        {
            // an enemy in reach, leave to fire, and still no weapon in hand: ask again
            if (WM.guardMode && MayFire && Enemy != null && WM.selectedWeapon == null && Order is not SquadOrder.FallBack and not SquadOrder.Load && (Enemy.CoM - Middle()).magnitude < 900) { idle += Time.fixedDeltaTime; if (idle > 8) { idle = 0; WM.ToggleGuardMode(); WM.ToggleGuardMode(); } } else idle = 0;
            if (Time.time > nextShooter) { nextShooter = Time.time + Random.Range(.8f, 1.8f); shooter++; }
            foreach (var a in arms)
            {
                // who carries this weapon, and who of them stands still enough to use it. The weapon stays on offer while they walk: BDArmory picks a weapon once and does not ask again
                bool Mine(Soldier q) => q.Ok && !q.inside && (a.kind == "M" ? q.role == "mg" : a.kind == "A" ? q.role == "at" : q.role is not "mg" and not "at");
                a.w.engageGround = Order != SquadOrder.FallBack && MayFire && All.Any(Mine); var can = All.Where(q => Mine(q) && q.speed < .4f).ToList(); var who = can.Count == 0 ? null : can[shooter % can.Count]; if (who == null) Wait(a.w, .3f);
                if (a.kind == "A")
                {   // a rocket let go while he is still turning or walking is a rocket lost: hold it back on the weapon's own reload clock until he has settled
                    bool faces = who != null && Enemy != null && Mathf.Abs(Mathf.DeltaAngle(who.yaw, Yaw(Enemy.CoM - Spot.At(who.at)))) < 12 && who.speed < .1f; settled = faces ? settled + Time.fixedDeltaTime : 0;
                    if (settled < 1.2f) Wait(a.w, .5f);
                }
                if (who == null || a.foot == null) continue;
                bool low = who.act == Soldier.Do.Prone; a.foot.position = Spot.At(who.at) + up * (low ? .13f : who.act == Soldier.Do.Aim ? .38f : .33f); foreach (var f in a.fire) f.localPosition = new Vector3(0, 0, Soldier.Muzzle(who.role) + (low ? .25f : .12f));
                var res = part.Resources[a.w.ammoName]; if (res != null) { if (res.amount < a.had - .01) { who.kick = 1; } a.had = res.amount; } if (a.w == WM.selectedWeapon as ModuleWeapon && a.pitchT != null && Enemy != null && a.w.weaponState == ModuleWeapon.WeaponStates.Enabled) { who.wantYaw = Yaw(a.pitchT.forward); who.pitch = 90 - Vector3.Angle(a.pitchT.forward, up); }
            }
        }
        readonly List<Soldier> show = new();
        void LateUpdate()
        {
            for (int i = 0; i < show.Count; i++) { var hi = -part.transform.forward; show[i].seat = part.transform.position - hi * .55f + part.transform.right * ((i % 3 - 1) * 1.1f) + part.transform.up * ((i / 3) * -1.2f + .6f); show[i].seatTurn = Quaternion.LookRotation(part.transform.up, hi); show[i].Draw(Time.deltaTime, hi); }
            if (!HighLogic.LoadedSceneIsFlight || All.Count == 0 || FlightCamera.fetch == null) return; bool near = (FlightCamera.fetch.mainCamera.transform.position - part.transform.position).sqrMagnitude < 1500 * 1500 && !MapView.MapIsEnabled; var up = Up; if (jump != null) foreach (var j in jump) j.Draw(up); foreach (var s in All) { bool on = near && !s.inside; s.Show(on); if (on) s.Draw(Time.deltaTime, up); }
        }
        [KSPEvent(guiActive = true, guiName = "Squad orders")] public void Panel() => GroundPanel.Open(vessel);
        [KSPAction("Hold")] public void HoldAction(KSPActionParam p) => Hold(); [KSPAction("Take cover")] public void CoverAction(KSPActionParam p) => TakeCover(); [KSPAction("Fall back")] public void BackAction(KSPActionParam p) => FallBack();
    }
}
