using System.Linq;
using System; using UnityEngine; using BDArmory.Avionics;
public class Spec { public float rm = 1; public string name; public float m, twrT, slope, cd0, k = 1.6f, bp, by, br, stab = 3f, wb = 5f, track = 2f, len = 14f, miss = 1f, slew = 3f, spool = 1.5f, tail = 12f, vmax = 400, zero = 0; }
public class SimPlane {
  static float C(float x, float a, float b) => Mathf.Clamp(x, a, b);
  public Spec z; public Vector3 pos, vel, nose = Vector3.forward, top = Vector3.up, acc; public float pr, yr, rr, thr, t, alt0; float[] d = new float[3]; public PilotSense s = new PilotSense(); public PilotOut o = new PilotOut(); public Airframe a; public FlightCore c = new FlightCore(); public float gmax, fuel = 1; public Vector3 push; System.Random rnd;
  public Vector3 right => Vector3.Cross(top, nose);
  public SimPlane(Spec z, int seed = 1) { this.z = z; rnd = new System.Random(seed); a = new Airframe { scanMass = z.m, twr = z.twrT / z.m / 9.81f, liftSlope = z.slope * z.miss, wheelbase = z.wb, length = z.len, tailStrike = z.tail, gearHeight = 1.8f }; for (int i = 0; i < 3; i++) { a.perKPa[i] = new[] { z.bp, z.by, z.br }[i] * (i == 1 ? 1 / z.miss : z.miss); a.fixedPower[i] = .02f; a.slew[i] = z.slew; } for (int i = 0; i < 3; i++) a.perKPa[i] *= z.rm; }
  public static float Rho(float h) => 1.225f * Mathf.Exp(-h / 5600f);
  public void Air(Vector3 p, Vector3 v) { pos = p; vel = v; nose = v.normalized; top = FlightCore.Off(Vector3.up, nose).normalized; Sense(.02f); c.Reset(); }
  public void Sense(float dt) { s.pos = pos; s.vel = vel; s.acc = acc; s.nose = nose; s.top = top; s.right = right; s.up = Vector3.up; s.dt = dt; s.V = vel.magnitude; s.rho = Rho(pos.y + alt0); s.q = .0005f * s.rho * s.V * s.V; s.mass = z.m; s.alt = pos.y; s.agl = pos.y; s.pr = pr; s.yr = yr; s.rr = rr; s.thrust = thr; s.maxThrust = Tmax; s.mach = s.V / 330f; }
  float Tmax => z.twrT * Mathf.Pow(s.rho / 1.225f, .7f) * (1 - .3f * Mathf.Clamp01(s.V / z.vmax));
  public void Step(float dt) {
    t += dt; float V = Mathf.Max(vel.magnitude, .1f), rho = Rho(pos.y + alt0), q = .0005f * rho * V * V; Vector3 v = vel / V, r = right; float al = Mathf.Atan2(-Vector3.Dot(vel, top), Vector3.Dot(vel, nose)), be = Mathf.Atan2(Vector3.Dot(vel, r), Mathf.Max(.1f, Vector3.Dot(vel, nose)));
    float[] u = { o.pitch, o.yaw, o.roll }; for (int i = 0; i < 3; i++) d[i] = Mathf.MoveTowards(d[i], C(u[i], -1, 1), z.slew * dt); thr = Mathf.MoveTowards(thr, C(o.throttle, 0, 1) * Tmax, z.twrT / z.spool * dt);
    float cl = Mathf.Abs(al) < .5f ? al - .55f * al * al * al * 2f : .35f * Mathf.Sin(2 * al); Vector3 lup = FlightCore.Off(top, v).normalized;
    Vector3 A = lup * q * (z.slope * cl + z.zero) - v * q * (z.cd0 + z.slope * z.k * al * al * .5f + (o.airbrake ? z.cd0 * 2 : 0) + (gear ? z.cd0 * .5f : 0)) - r * q * z.slope * .25f * be + nose * thr / z.m - Vector3.up * 9.81f + push;
    float pa = q * (z.bp * d[0] - z.stab * z.bp * al * .6f) - pr * q * z.bp * 14f / V * 3f, ya = q * (z.by * d[1] + z.stab * z.by * be) - yr * q * z.by * 40f / V, ra = q * z.br * d[2] - rr * q * z.br * 60f / V; pa += .02f * d[0];
    onGround = false; float[] gx = { z.wb * .85f, -z.wb * .15f, -z.wb * .15f, -z.len * .45f }, gy = { 0, z.track, -z.track, 0 }; float h0 = 1.8f, tl = h0 - Mathf.Tan(z.tail * .01745f) * (z.len * .45f - z.wb * .15f); float Ix = z.len * z.len * .08f, Ir = z.track * z.track * 1.5f + 1;
    Vector3 w = nose * 0;
    for (int i = 0; i < 4; i++) { if (i < 3 && !gear) continue; Vector3 rel = nose * gx[i] + r * gy[i] - top * (i == 3 ? tl : h0); float dep = -(pos + rel).y; if (dep <= 0) continue; if (i == 3) { tailhits++; } else onGround = true;
      Vector3 pv = vel + (top * pr + r * yr) * gx[i] - top * (rr * gy[i]) + r * 0; float N = Mathf.Max(0, z.m * (dep * 60f - pv.y * 9f)); N = Mathf.Min(N, z.m * 40); if (i < 3) sink = Mathf.Max(sink, -pv.y);
      Vector3 roll = FlightCore.Off(nose, Vector3.up).normalized; if (i == 0) roll = FlightCore.Turn(roll, Vector3.up, C(o.steer, -1, 1) * 30f / Mathf.Max(1, V / 12f)); Vector3 side = Vector3.Cross(Vector3.up, roll); float sv = Vector3.Dot(pv, side), fv = Vector3.Dot(pv, roll); Vector3 F = Vector3.up * N - side * C(sv * z.m * 4, -.7f * N, .7f * N) - roll * C(fv * z.m, -1, 1) * ((o.brake && i > 0 ? .4f * o.brakeForce : .015f) * N);
      A += F / z.m; pa += Vector3.Dot(F, top) * gx[i] / z.m / Ix; ya += Vector3.Dot(F, r) * gx[i] / z.m / Ix; ra -= Vector3.Dot(F, top) * gy[i] / z.m / Ir; }
    acc = A; vel += A * dt; pos += vel * dt; pr += pa * dt; yr += ya * dt; rr += ra * dt; Vector3 n2 = nose + (top * pr + r * yr) * dt, t2 = top + (-nose * pr + r * rr) * dt; nose = n2.normalized; top = FlightCore.Off(t2, nose).normalized;
    float ld = Vector3.Dot(A + Vector3.up * 9.81f, top) / 9.81f; gmax = Mathf.Max(gmax, ld); alphaDeg = al * 57.3f; Sense(dt); s.ground = onGround; if (pos.y < .2f) crashed = true; }
  public bool gear = false, onGround, crashed; public int tailhits; public float sink, alphaDeg;
  // the game's own figures for our planes, with the real strength at a fraction f of what the scan predicts
  static Spec Game(string n, float f, float m, float tw, float sl, float bp, float by, float br, float slew, float vmax, float wb, float len) => new Spec { name = $"{n} x{f}", m = m, twrT = tw, slope = sl, cd0 = sl * .01f, bp = bp * f, by = by * f, br = br * f, rm = 1 / f, slew = slew, vmax = vmax, wb = wb, len = len, tail = 13 };
  public static Spec[] Games => new[] { 1f, .4f, .2f, .1f }.SelectMany(f => new[] { Game("g.Kestrel", f, 13.4f, 156, 22, 2.63f, .36f, 9.5f, 4, 700, 3.8f, 10), Game("g.Meridian", f, 61.4f, 540, 30, .91f, .38f, .66f, 1f, 300, 17, 37), Game("g.Stratohaul", f, 90, 1050, 50, .61f, .18f, .54f, 1f, 220, 19, 41) }).ToArray();
  public static Spec[] All = {
    new Spec { name = "Kestrel", m = 13, twrT = 150, slope = 21, cd0 = .22f, bp = .16f, by = .06f, br = .5f, vmax = 700, wb = 5, len = 15 },
    new Spec { name = "Stratohaul", m = 150, twrT = 620, slope = 13, cd0 = .1f, bp = .02f, by = .008f, br = .03f, stab = 2, slew = 1.2f, spool = 4, wb = 16, track = 3, len = 45, vmax = 260, tail = 11 },
    new Spec { name = "Meridian", m = 85, twrT = 400, slope = 12, cd0 = .085f, bp = .018f, by = .007f, br = .025f, stab = 2, slew = 1.5f, spool = 5, wb = 20, track = 4, len = 50, vmax = 300, tail = 10 },
    new Spec { name = "Prop trainer", m = 2, twrT = 12, slope = 60, cd0 = .5f, bp = .5f, by = .2f, br = 1.2f, vmax = 160, wb = 2, track = 1.2f, len = 8, tail = 13 },
    new Spec { name = "Badly predicted jet", m = 20, twrT = 180, slope = 18, cd0 = .2f, bp = .1f, by = .04f, br = .3f, miss = 1.8f, vmax = 600, zero = .4f },
    new Spec { name = "Under-predicted jet", m = 9, twrT = 70, slope = 25, cd0 = .2f, bp = .3f, by = .1f, br = .9f, miss = .55f, stab = .4f, vmax = 500 },
  };
}
