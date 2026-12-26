using System.Collections.Generic;
using UnityEngine;

using BDArmory.Competition;
using BDArmory.Extensions;
using BDArmory.Radar;
using BDArmory.UI;
using RWR = BDArmory.Radar.RadarWarningReceiver;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Threat ring: what is looking or shooting at you, around the centre of the screen. Up is where your nose points, right is
    /// your right. Radars are thin arcs, locks thick ones, missiles are arrowheads that close in as they arrive. With a missile
    /// inbound it says which way to turn to put it on your beam (radar missiles lose you there; heat seekers need flares too).
    /// Only shows what your warning receiver and missile warning know. Hidden while nothing threatens you.
    ///
    /// Event feed: kills and your air defence's launches at the top right.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class CombatHud : MonoBehaviour
    {
        class Entry { public string text; public Color c; public float t; }
        static readonly List<Entry> feed = new();
        const float FeedLife = 9f;
        const int FeedMax = 6;
        string lastIads;
        readonly Dictionary<uint, string> names = new();
        float nextNames, alpha;

        void Start() { feed.Clear(); CombatLog.OnKill += Killed; }
        void OnDestroy() { CombatLog.OnKill -= Killed; }

        public static void Post(string text, Color c)
        {
            feed.Insert(0, new Entry { text = text, c = c, t = Time.time });
            if (feed.Count > FeedMax) feed.RemoveAt(feed.Count - 1);
        }

        void Killed(uint victim, Vessel killer, string killerName, string how)
        {
            names.TryGetValue(victim, out var name);
            if (string.IsNullOrEmpty(name)) name = FlightGlobals.FindVessel(victim, out var v) && v != null ? v.GetDisplayName() : "A craft";
            string by = string.IsNullOrEmpty(killerName) ? "" : $"  ◄  {killerName}";
            bool mine = killer != null && killer == FlightGlobals.ActiveVessel, me = FlightGlobals.ActiveVessel != null && FlightGlobals.ActiveVessel.persistentId == victim;
            Post(name + by, me ? AvionicsDraw.Missile : mine ? ELETheme.Accent : ELETheme.Text);
        }

        void Update()
        {
            for (int i = feed.Count - 1; i >= 0; i--) if (Time.time - feed[i].t > FeedLife) feed.RemoveAt(i);
            float want = AvionicsSettings.ThreatRing && ThreatWarning.Threats.Count > 0 ? 1f : 0f;
            alpha = Mathf.MoveTowards(alpha, want, Time.unscaledDeltaTime * 4f);
            if (Time.time < nextNames) return;
            nextNames = Time.time + 1f;
            names.Clear();
            foreach (var v in FlightGlobals.VesselsLoaded) if (v != null && v.vesselType != VesselType.Debris) names[v.persistentId] = v.GetDisplayName(); // a dead craft can't tell its name
            var net = DataLinkNetwork.PlayerNetwork; var iads = net != null ? IADSController.For(net.team) : null;
            string top = iads != null && iads.log.Count > 0 ? iads.log[0] : null;
            if (top != null && top != lastIads && lastIads != null) Post(top, AvionicsDraw.Friendly);
            lastIads = top ?? "";
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !BDArmorySetup.GAME_UI_ENABLED || KillCam.Playing) return;
            var v = FlightGlobals.ActiveVessel; if (v == null) return;
            if (AvionicsSettings.EventFeed) DrawFeed();
            if (alpha > 0.01f && !MapView.MapIsEnabled) DrawRing(v);
        }

        void DrawFeed()
        {
            float y = 110;
            foreach (var e in feed)
            {
                float age = Time.time - e.t, a = Mathf.Clamp01((FeedLife - age) / 1.5f), slide = 1f - Mathf.Clamp01(age / 0.18f);
                var size = ELETheme.Body.CalcSize(new GUIContent(e.text));
                float w = Mathf.Min(size.x + 22, 460), x = Screen.width - w - 12 - 42 * GameSettings.UI_SCALE * GameSettings.UI_SCALE_APPS + slide * 60;
                ELETheme.Fill(new Rect(x, y, w, 22), new Color(0.04f, 0.05f, 0.06f, 0.78f * a));
                ELETheme.Fill(new Rect(x + w - 3, y, 3, 22), new Color(e.c.r, e.c.g, e.c.b, a));
                ELETheme.Label(new Rect(x + 10, y, w - 18, 22), e.text, ELETheme.Body, new Color(e.c.r, e.c.g, e.c.b, a));
                y += 25;
            }
        }

        static float Bearing(Vessel v, Vector3 pos)
        {
            Vector3 up = v.up, nose = Vector3.ProjectOnPlane(v.ReferenceTransform.up, up);
            if (nose.sqrMagnitude < 1e-3f) nose = Vector3.ProjectOnPlane(-v.ReferenceTransform.forward, up);
            return Vector3.SignedAngle(nose, Vector3.ProjectOnPlane(pos - (Vector3)v.CoM, up), up);
        }

        static Vector2 At(Vector2 c, float bearing, float r) { float a = bearing * Mathf.Deg2Rad; return c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * r; }

        static void Arc(Vector2 c, float r, float from, float to, float width, Color col)
        {
            int n = Mathf.Max(2, Mathf.CeilToInt((to - from) / 5f)); var p = At(c, from, r);
            for (int i = 1; i <= n; i++) { var q = At(c, Mathf.Lerp(from, to, i / (float)n), r); AvionicsDraw.Line(p, q, width, col); p = q; }
        }

        void DrawRing(Vessel v)
        {
            var c = new Vector2(Screen.width / 2f, Screen.height / 2f); float R = Screen.height * 0.2f;
            Threat msl = null; float mslB = 0;
            if (!AvionicsDraw.Begin()) return;
            for (int b = 0; b < 360; b += 30)
                AvionicsDraw.Line(At(c, b, R), At(c, b, R + (b % 90 == 0 ? 9 : 4)), 1.2f, new Color(1, 1, 1, 0.28f * alpha));
            foreach (var t in ThreatWarning.Threats)
            {
                float b = Bearing(v, t.position); var col = t.Color; col.a = alpha;
                if (t.isMissile)
                {
                    if (msl == null) { msl = t; mslB = b; }
                    // closes from the ring to the centre over the last 15 s
                    float near = t.timeToImpact > 0 && t.timeToImpact < 999 ? Mathf.Clamp01(t.timeToImpact / 15f) : 1f;
                    var tipP = At(c, b, Mathf.Lerp(R * 0.3f, R - 6, near));
                    var l = At(c, b - 5, Mathf.Lerp(R * 0.3f, R - 6, near) + 20); var r = At(c, b + 5, Mathf.Lerp(R * 0.3f, R - 6, near) + 20);
                    AvionicsDraw.Line(tipP, l, 3f, col); AvionicsDraw.Line(tipP, r, 3f, col);
                    if (Mathf.Repeat(Time.time, 0.4f) < 0.25f) Arc(c, R + 3, b - 14, b + 14, 6f, col);
                }
                else
                {
                    bool launch = t.type == RWR.RWRThreatTypes.MissileLaunch, lk = t.type == RWR.RWRThreatTypes.MissileLock;
                    if (!launch && !lk) col.a *= 0.75f;
                    Arc(c, R + 3, b - (lk || launch ? 10 : 5), b + (lk || launch ? 10 : 5), lk || launch ? 5f : 2.5f, col);
                }
            }
            float turn = 0;
            if (msl != null)
            {
                // nearest beam: the turn that puts the missile at 3 or 9 o'clock
                float right = Mathf.DeltaAngle(0, mslB - 90), left = Mathf.DeltaAngle(0, mslB + 90);
                turn = Mathf.Abs(right) < Mathf.Abs(left) ? right : left;
                var goal = At(c, turn, R - 14); var acc = ELETheme.Accent; acc.a = alpha;
                AvionicsDraw.Diamond(goal, 7, 2f, acc);
                if (Mathf.Abs(turn) > 8) Arc(c, R - 14, Mathf.Min(0, turn), Mathf.Max(0, turn), 1.2f, new Color(acc.r, acc.g, acc.b, 0.5f * alpha));
            }
            AvionicsDraw.End();

            foreach (var t in ThreatWarning.Threats)
            {
                var p = At(c, Bearing(v, t.position), R + 26); var col = t.Color; col.a = alpha;
                string s = t.isMissile && t.timeToImpact > 0 && t.timeToImpact < 999 ? $"{t.timeToImpact:F0} s" : t.Kind;
                AvionicsDraw.ShadowLabel(new Rect(p.x - 50, p.y - 7, 100, 14), s, AvionicsDraw.LabelCenter, col);
            }
            if (msl != null)
            {
                string cue = Mathf.Abs(turn) < 12 ? "HOLD THE BEAM" : turn > 0 ? "BREAK RIGHT" : "BREAK LEFT";
                if (msl.heatSeeker) cue += "  -  FLARES";
                ELETheme.Title.alignment = TextAnchor.MiddleCenter;
                AvionicsDraw.ShadowLabel(new Rect(c.x - 150, c.y + R * 0.45f, 300, 20), cue, ELETheme.Title, new Color(1, 1, 1, alpha));
                ELETheme.Title.alignment = TextAnchor.MiddleLeft;
            }
        }
    }
}
