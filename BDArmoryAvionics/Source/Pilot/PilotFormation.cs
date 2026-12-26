using System;
using UnityEngine;

namespace BDArmory.Avionics
{
    public enum FormationShape { FingerFour, EchelonRight, EchelonLeft, Vic, LineAbreast, Trail, Diamond, FluidPair, Wall }

    /// <summary>Whoever is being flown on: a leader or a tanker.</summary>
    public struct Lead { public Vector3 pos, vel, acc, up; public float bank; }

    /// <summary>Formation slots, rejoining and slot keeping, and the moves behind a tanker. Flies wanted accelerations, so it holds position through the leader's turns instead of chasing them.</summary>
    public class FormationOps
    {
        public string phase = ""; public float error, steady, t; Vector3 accLp, raLp, creep; bool have;
        void To(string p) { if (phase != p) { phase = p; t = 0; steady = 0; } }
        public void Reset() { phase = ""; have = false; steady = 0; }

        /// <summary>Slot of wingman number (1 = first) as metres right, back and below the leader.</summary>
        public static Vector3 Slot(FormationShape f, int n, float gap, float step)
        {
            int pair = (n + 1) / 2; float side = n % 2 == 1 ? 1f : -1f; Vector3 v;
            switch (f)
            {
                case FormationShape.EchelonRight: v = new Vector3(n * gap, n * gap * 0.8f, n); break;
                case FormationShape.EchelonLeft: v = new Vector3(-n * gap, n * gap * 0.8f, n); break;
                case FormationShape.Vic: v = new Vector3(side * pair * gap, pair * gap * 0.8f, pair); break;
                case FormationShape.LineAbreast: v = new Vector3(side * pair * gap, 0, pair); break;
                case FormationShape.Trail: v = new Vector3(0, n * gap * 1.3f, n); break;
                case FormationShape.Diamond: { int k = (n - 1) % 3, row = (n - 1) / 3; v = k == 2 ? new Vector3(0, (row * 2 + 2) * gap, 2) : new Vector3((k == 0 ? 1 : -1) * gap, (row * 2 + 1) * gap, 1); break; }
                case FormationShape.FluidPair: v = new Vector3(side * pair * gap * 6f, pair * gap * 1.5f, -pair * 4f); break;
                case FormationShape.Wall: v = new Vector3(side * pair * gap * 10f, 0, -pair * 3f); break;
                default: v = n == 1 ? new Vector3(-gap, gap * 0.8f, 1) : n == 2 ? new Vector3(gap, gap * 0.8f, 1) : n == 3 ? new Vector3(2 * gap, 1.6f * gap, 2) : new Vector3(side * (pair + 1) * gap, (pair + 1) * gap * 0.8f, pair + 1); break;
            }
            v.z *= step; return v;
        }

        /// <summary>Fly to and keep a slot (right, back, below, in metres). close = most closing speed when near.</summary>
        public void Keep(PilotSense s, Airframe a, FlightCore c, PilotOut o, Lead L, Vector3 slot, float close = 25f, bool withBank = false, float grip = 1f)
        {
            t += s.dt; float LV = Mathf.Max(5f, L.vel.magnitude); Vector3 F = L.vel / LV; if (!have) { have = true; accLp = L.acc; raLp = creep = Vector3.zero; } accLp += (L.acc - accLp) * Mathf.Min(1f, s.dt / 0.15f);
            Vector3 U = FlightCore.Off(s.up, F).normalized, Rt = Vector3.Cross(U, F); if (withBank) { U = FlightCore.Off(L.up, F).normalized; Rt = Vector3.Cross(U, F); }
            Vector3 flatR = Vector3.Cross(s.up, FlightCore.Off(F, s.up).normalized); float rate = Mathf.Clamp(Vector3.Dot(accLp, flatR) / LV, -0.3f, 0.3f);            // the leader's turn, + = right
            Vector3 at = L.pos + Rt * slot.x - F * slot.y - U * slot.z, vel = L.vel + (-F * slot.x - Rt * slot.y) * rate, acc = FlightCore.Off(accLp, Vector3.zero) + (-Rt * slot.x + F * slot.y) * (rate * rate);
            Vector3 e = at - s.pos, rel = vel - s.vel; error = e.magnitude; float ahead = Vector3.Dot(e, F);
            steady = error < 4f * Mathf.Max(1f, a.span / 20f) && rel.magnitude < 2f ? steady + s.dt : 0; float limB = Mathf.Min(a.MaxBank, a.Agile ? 60f : 35f);
            float aAcc = Mathf.Clamp(0.35f * s.maxThrust / Mathf.Max(0.1f, s.mass), 0.8f, 5f), aDec = 1.6f;
            if (error > 700f || Vector3.Dot(s.vel, F) < 0.3f * s.V)
            {   // rejoin: cut the corner toward where the slot will be, arriving with little speed to lose
                To("rejoin"); float over = Mathf.Min(Mathf.Sqrt(2f * 0.5f * aDec * Mathf.Max(0, error - 300f)), 0.7f * LV + 40f), spd = LV + over; if (a.topSpeed > 60) spd = Mathf.Min(spd, Mathf.Max(a.topSpeed * 0.95f, LV + 10f));
                float tt = Mathf.Min(error / Mathf.Max(20f, over + LV * 0.4f), 25f); Vector3 aimAt = at + vel * tt * 0.7f - s.pos; if (Vector3.Dot(e, F) < -300f) { aimAt = at - F * 100f + vel * 4f - s.pos; spd = LV * 0.85f; }
                Vector3 A = FlightCore.Off(FlightCore.Toward(s, aimAt, a.Agile ? 0.5f : 0.2f), s.up) + s.up * FlightCore.Height(s, Vector3.Dot(e, s.up) + 20f * 0, 25f, 25f); spd = Mathf.Max(spd, a.Approach(s.rho, s.mass, s.g)); c.Fly(s, a, A, FlightCore.Hold(s, spd, 8f), o, limB, false); return;
            }
            To("in formation"); Vector3 cross = FlightCore.Off(e, F), crossV = FlightCore.Off(rel, F), ra = FlightCore.Off(L.acc - s.acc, F); raLp += (ra - raLp) * Mathf.Min(1f, s.dt / 0.1f); float maxX = Mathf.Lerp(3f, 22f, Mathf.Clamp01(cross.magnitude / 150f)); if (close < 5f) maxX = Mathf.Min(maxX, close);
            // hard sideways swings only rock the wings and leave no lift to climb with, so the correction stays gentle and slows down while a roll is still under way
            float rollCost = a.Agile ? 0.004f : 0f, sideMax = a.Agile ? 5f : 4f;
            // sideways goes through the bank, so it is planned one roll ahead; up and down only needs a pull
            Vector3 upF = FlightCore.Off(s.up, F).normalized, sdF = Vector3.Cross(upF, F), Ax = FlightCore.Off(acc, F);
            for (int k = 0; k < 2; k++) { Vector3 ax = k == 0 ? sdF : upF; float lag = k == 0 ? FlightCore.RollLag(s, a) + Mathf.Min(Mathf.Abs(c.phiError), 120f) * rollCost : FlightCore.PullLag(s, a), kd = Mathf.Min(1.4f, 0.62f / lag) * grip, r1 = Vector3.Dot(crossV, ax), r2 = Vector3.Dot(raLp, ax), e1 = Vector3.Dot(cross, ax) + r1 * lag + 0.4f * r2 * lag * lag; r1 += r2 * lag * 0.8f; float want = (Mathf.Clamp(e1 * kd * 0.33f, -maxX, maxX) + r1) * kd; Ax += ax * (k == 0 ? Mathf.Clamp(want, -sideMax, sideMax) : want); }
            if (cross.magnitude < 5f && crossV.magnitude < 1f) creep = Vector3.ClampMagnitude(creep + cross * (0.02f * s.dt), 0.4f); else creep *= 1f - 0.2f * s.dt; Ax += FlightCore.Off(creep, F);
            float ve = Mathf.Sign(ahead) * Mathf.Min(Mathf.Min(0.35f * grip * Mathf.Abs(ahead), Mathf.Sqrt(2f * 0.45f * (ahead > 0 ? aDec : aAcc) * Mathf.Abs(ahead))), ahead > 0 ? close : close * 1.5f), al = Vector3.Dot(acc, F) + (ve + Vector3.Dot(rel, F)) * 0.9f;
            c.Fly(s, a, Ax, Mathf.Clamp(al, -4f, 8f), o, limB, false);
        }

        // ---------------- behind the tanker ----------------
        /// <summary>
        /// Take fuel. mouth = our port (or probe tip) as an offset from us, tip = the boom or basket. behind = how far back the port waits for the boom.
        /// press = push the button now; filling and full come from the refuelling system. True when clear again.
        /// </summary>
        public bool Refuel(PilotSense s, Airframe a, FlightCore c, PilotOut o, Lead L, Vector3 mouth, Vector3 tip, bool basket, bool filling, bool full, out bool press, bool pulling = false)
        {
            press = false; Vector3 F = L.vel.normalized, U = FlightCore.Off(s.up, F).normalized, Rt = Vector3.Cross(U, F), goal = tip - mouth;      // where we must be for the port to meet the tip
            Vector3 rel = goal - L.pos; Vector3 S(Vector3 w) => new Vector3(Vector3.Dot(w, Rt), -Vector3.Dot(w, F), -Vector3.Dot(w, U)); Vector3 box = S(rel); float gap = (tip - (s.pos + mouth)).magnitude;
            Vector3 wait = box + new Vector3(0, basket ? 20f : 28f, basket ? 1.5f : 6f);
            // slot keeping has phases of its own, so ours are put back after each call
            void Hold(Vector3 slot, float close, float grip) { string p = phase; float tt = t, st = steady; Keep(s, a, c, o, L, slot, close, false, grip); phase = p; t = tt; steady = st; }
            switch (phase)
            {
                default: Keep(s, a, c, o, L, wait + new Vector3(0, 25, 6), 30f); if (phase == "in formation" && error < 12f && t > 4f) To("waiting position"); return false;
                case "waiting position": t += s.dt; Hold(wait, 4f, 1.2f); steady = error < 2.2f ? steady + s.dt : 0; if (steady > 2.5f) To("closing"); else if (error > 150f) To(""); return false;
                case "closing":
                    {
                        t += s.dt; if (pulling && !basket)
                        {   // the refuelling mod draws us onto the boom now: go along with it, straight at the tip
                            Hold(box, 1.5f, 0.8f); if (full) To("leaving"); else if (filling) To("taking fuel"); else if (error > 14f || t > 110f) To("waiting position"); return false;
                        }
                        float back = Mathf.Max(0, (basket ? 20f : 28f) - t * 1.3f), low = back * (basket ? 0.075f : 0.21f); Hold(box + new Vector3(0, basket ? back - 0.4f : Mathf.Max(back, 3f), basket ? low : Mathf.Max(low, 1f)), 2.5f, 1.4f);
                        steady = error < 2.2f ? steady + s.dt : 0; if (error > 9f) { To("waiting position"); return false; }
                        press = !basket && gap < 9f && steady > 1.2f; if (full) To("leaving"); else if (filling) To("taking fuel"); else if (t > 60f) To("waiting position"); return false;
                    }
                case "taking fuel": t += s.dt; Hold(box, 1.5f, 1.3f); if (full) To("leaving"); else if (!filling && t > 3f) To("waiting position"); return false;
                case "leaving": t += s.dt; Hold(wait + new Vector3(45, 40, 12), 8f, 1f); return t > 12f;
            }
        }
    }
}
