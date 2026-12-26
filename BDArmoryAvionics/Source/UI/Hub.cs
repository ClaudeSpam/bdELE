using System;
using System.Collections.Generic;
using KSP.UI.Screens;
using UnityEngine;

using BDArmory.Control;
using BDArmory.Extensions;
using BDArmory.UI;

namespace BDArmory.Avionics
{
    /// <summary>
    /// The ELE hub: pages on the left, switches on the right, a live overview, and a search box that finds any setting on any
    /// page. Hover a row to read what it does.
    /// </summary>
    public static class Hub
    {
        public const float Width = 580, Height = 440;
        static readonly string[] Pages = { "Overview", "BDArmory", "Combat", "Sensors", "Command", "Air ops", "Effects", "View", "Mods", "System" };
        static int page;
        static string search = "";
        static string tip = "";
        static Vector2 scroll;
        static float contentH = 100;

        const string SearchName = "ELEHubSearch";
        public static bool TextFocused;
        public static ApplicationLauncherButton OwnButton;

        // layout cursor inside the scroll view
        static float x0, y, w; static int col;
        const float RowH = 26;
        static bool Searching => search.Length > 0;

        public static void Draw(float width, float height, Action onClose)
        {
            if (GUI.Button(new Rect(width - 20, 2, 18, 18), "×", ELETheme.Close)) { TextFocused = false; onClose(); return; }

            // ---- navigation ----
            const float navW = 128;
            ELETheme.Fill(new Rect(1, 22, navW, height - 23), new Color(0, 0, 0, 0.22f));
            GUI.SetNextControlName(SearchName);
            search = GUI.TextField(new Rect(8, 30, navW - 14, 22), search, 24, ELETheme.Field);
            TextFocused = GUI.GetNameOfFocusedControl() == SearchName;
            if (search.Length == 0 && !TextFocused) GUI.Label(new Rect(16, 30, navW - 20, 22), "Search settings", ELETheme.Small);
            float ny = 60;
            for (int i = 0; i < Pages.Length; i++)
            {
                bool on = !Searching && page == i;
                if (GUI.Button(new Rect(1, ny, navW, 27), Pages[i], on ? ELETheme.NavOn : ELETheme.Nav)) { page = i; search = ""; scroll = Vector2.zero; GUI.FocusControl(null); }
                ny += 28;
            }
            int open = OpenWindows(false);
            GUI.enabled = open > 0;
            if (GUI.Button(new Rect(8, height - 32, navW - 14, 23), open > 0 ? $"Close windows ({open})" : "No windows open", ELETheme.Button)) OpenWindows(true);
            GUI.enabled = true;

            // ---- page ----
            float px = navW + 12, pw = width - px - 8, top = 28, bottom = height - 30;
            GUI.Label(new Rect(px, top, pw, 22), Searching ? $"Search: {search}" : Pages[page], ELETheme.Title);
            var view = new Rect(px, top + 26, pw, bottom - top - 28);
            if (Event.current.type == EventType.Repaint) tip = "";
            scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, pw - 14, contentH), false, false);
            x0 = 0; y = 0; w = pw - 14; col = 0;
            if (Searching) { BDArmoryPage(); Combat(); Sensors(); Command(); AirOpsPage(); Effects(); View(); SystemPage(); EndRow(); if (y < 1) Note("Nothing matches."); }
            else switch (page)
                {
                    case 0: Overview(); break;
                    case 1: BDArmoryPage(); break;
                    case 2: Combat(); break;
                    case 3: Sensors(); break;
                    case 4: Command(); break;
                    case 5: AirOpsPage(); break;
                    case 6: Effects(); break;
                    case 7: View(); break;
                    case 8: Mods(); break;
                    default: SystemPage(); break;
                }
            EndRow();
            if (Event.current.type == EventType.Repaint) contentH = y + 4;
            GUI.EndScrollView();

            ELETheme.Fill(new Rect(navW + 1, height - 28, width - navW - 2, 1), new Color(1, 1, 1, 0.07f));
            GUI.Label(new Rect(px, height - 26, pw, 20), tip.Length > 0 ? tip : Status(), ELETheme.Small);
            BDArmory.Utils.GUIUtils.DragWindow();
        }

        // ---------------- building blocks ----------------

        static bool Hidden(string label, string help) => Searching && label.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0 && (help == null || help.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0);

        static Rect Next(bool wide)
        {
            float cw = (w - 8) / 2;
            if (wide) { EndRow(); var r = new Rect(x0, y, w, RowH - 2); y += RowH; return r; }
            var c = new Rect(x0 + col * (cw + 8), y, cw, RowH - 2);
            if (++col == 2) { col = 0; y += RowH; }
            return c;
        }
        static void EndRow() { if (col != 0) { col = 0; y += RowH; } }

        static void Tip(Rect r, string help) { if (help != null && Event.current.type == EventType.Repaint && r.Contains(Event.current.mousePosition)) tip = help; }

        static void Switch(ref bool on, string label, string help = null, bool wide = false)
        {
            if (Hidden(label, help)) return;
            var r = Next(wide);
            if (GUI.Button(r, label, ELETheme.Row)) on = !on;
            ELETheme.Pill(r, on);
            Tip(r, help);
        }

        /// <summary>A setting with a few values; click for the next one.</summary>
        static bool Choice(string label, string value, string help = null, bool wide = false)
        {
            if (Hidden(label, help)) return false;
            var r = Next(wide);
            bool click = GUI.Button(r, label, ELETheme.Row);
            GUI.Label(new Rect(r.x, r.y, r.width - 8, r.height), value, ELETheme.Value);
            Tip(r, help);
            return click;
        }

        static void Slider(ref float v, string label, float min, float max, string format, string help = null)
        {
            if (Hidden(label, help)) return;
            var r = Next(true);
            GUI.Label(new Rect(r.x + 6, r.y, 170, r.height), label, ELETheme.Body);
            v = GUI.HorizontalSlider(new Rect(r.x + 180, r.y + 8, r.width - 250, 10), v, min, max, ELETheme.Skin.horizontalSlider, ELETheme.Skin.horizontalSliderThumb);
            GUI.Label(new Rect(r.xMax - 64, r.y, 56, r.height), v.ToString(format), ELETheme.Value);
            Tip(r, help);
        }

        static bool Push(string label, string help = null, bool lit = false, bool wide = false)
        {
            if (Hidden(label, help)) return false;
            var r = Next(wide);
            Tip(r, help);
            return GUI.Button(r, label, lit ? ELETheme.Selected : ELETheme.Button);
        }

        static void Section(string text)
        {
            if (Searching) return;
            EndRow(); if (y > 0) y += 8;
            ELETheme.Label(new Rect(x0 + 6, y, w, 18), text, ELETheme.Small, ELETheme.Accent);
            ELETheme.Fill(new Rect(x0 + 6, y + 19, w - 6, 1), new Color(1, 1, 1, 0.07f));
            y += 23;
        }

        static void Note(string text) { if (Searching && text != "Nothing matches.") return; EndRow(); GUI.Label(new Rect(x0 + 6, y, w - 6, 18), text, ELETheme.Small); y += 19; }

        // ---------------- pages ----------------

        static void Tile(int i, int n, string label, string value, Color c, float meter = -1)
        {
            float tw = (w - (n - 1) * 6) / n; var r = new Rect(x0 + i * (tw + 6), y, tw, 48);
            GUI.Box(r, "", ELETheme.Card);
            GUI.Label(new Rect(r.x + 8, r.y + 4, tw - 12, 15), label, ELETheme.Small);
            ELETheme.Label(new Rect(r.x + 8, r.y + 19, tw - 12, 18), value, ELETheme.Title, c);
            if (meter >= 0) ELETheme.Meter(new Rect(r.x + 8, r.y + 40, tw - 16, 3), meter, c);
        }

        static void Overview()
        {
            var v = FlightGlobals.ActiveVessel; if (v == null) return;
            var wm = v.ActiveController().WM;
            var tgt = AvionicsContacts.Selected;
            var guard = wm != null && wm.currentTarget != null ? wm.currentTarget.Vessel : null;
            var top = ThreatWarning.Top;
            Tile(0, 4, "Target", tgt != null ? tgt.name : guard != null ? guard.GetDisplayName() : "None", tgt != null || guard != null ? AvionicsDraw.Hostile : ELETheme.Muted);
            Tile(1, 4, "Threats", top == null ? "Clear" : $"{ThreatWarning.Threats.Count}: {top.Kind}", top == null ? AvionicsDraw.Friendly : top.Color);
            Tile(2, 4, "Fuel", HudStrip.Fuel < 0 ? "-" : $"{HudStrip.Fuel * 100:F0}%", HudStrip.FuelColor, HudStrip.Fuel);
            Tile(3, 4, "G", $"{CockpitLife.Gz:F1}", Mathf.Abs(CockpitLife.Gz) > 7 ? AvionicsDraw.Hostile : ELETheme.Text, Mathf.Abs(CockpitLife.Gz) / 10f);
            y += 54;

            var net = DataLinkNetwork.PlayerNetwork;
            Section("Your forces");
            if (net == null) Note("No weapon manager on this craft: put one on it to join a team.");
            else
            {
                int shown = 0;
                foreach (var n in net.nodes)
                {
                    if (n.vessel == null || n.vessel == v) continue;
                    if (++shown > 8) { Note($"and {net.nodes.Count - 9} more (see C2 Console)"); break; }
                    var r = new Rect(x0, y, w, 20); y += 21;
                    string doing = n.role == NodeRole.SAM && IADSController.For(net.team)?.SiteFor(n.vessel) is IADSController.Site s ? s.State : Doing(n.vessel);
                    if (GUI.Button(r, "", ELETheme.Row) && n.vessel.loaded) FlightGlobals.SetActiveVessel(n.vessel);
                    GUI.Label(new Rect(6, r.y, w * 0.4f, 20), n.vessel.GetDisplayName(), ELETheme.Body);
                    ELETheme.Label(new Rect(w * 0.42f, r.y, w * 0.4f, 20), doing, ELETheme.Small, ELETheme.Text);
                    ELETheme.Label(new Rect(w - 90, r.y, 84, 20), AvionicsDraw.FormatRange((n.vessel.CoM - v.CoM).magnitude), ELETheme.Value, n.connected ? ELETheme.Muted : AvionicsDraw.Hostile);
                    Tip(r, "Click to switch to this craft.");
                }
                if (shown == 0) Note("Nobody else on your team in range.");
            }

            var iads = net != null ? IADSController.For(net.team) : null;
            if (iads != null && iads.log.Count > 0)
            {
                Section("Air defence log");
                for (int i = 0; i < Mathf.Min(4, iads.log.Count); i++) Note(iads.log[i]);
            }
        }

        /// <summary>What an AI aircraft is doing: the tactician's decision if it made one, else its order.</summary>
        public static string Doing(Vessel v)
        {
            if (Tactician.Pilots.TryGetValue(v, out var p) && p.tactic != Tactic.Free) return p.note.Length > 0 ? $"{p.tactic}: {p.note}" : p.tactic.ToString();
            return C2Tasking.TaskString(v);
        }

        /// <summary>Set when the menu was opened from the weapon manager: it then opens beside it, not on top of it.</summary>
        public static bool Aside;
        public static void OpenBDArmory() { Aside = true; page = 1; search = ""; scroll = Vector2.zero; if (OwnButton != null) OwnButton.SetTrue(true); }

        static string openSection = "GAMEPLAY";
        static bool unsaved;

        /// <summary>BDArmory's own settings, all searchable.</summary>
        static void BDArmoryPage()
        {
            if (!Searching) Note("Type in the search box to find any BDArmory setting by name.");
            Switch(ref AvionicsSettings.WeaponBar, "Bar under the weapon manager", "Buttons for every BDArmory window, and what the chosen weapon still needs.", true);
            foreach (var (key, name) in BDASettings.Sections)
            {
                bool open = openSection == key;
                if (!Searching) { var r = Next(true); if (GUI.Button(r, (open ? "–  " : "+  ") + name, open ? ELETheme.Selected : ELETheme.Button)) openSection = open ? "" : key; if (!open) continue; }
                foreach (var i in BDASettings.All)
                {
                    if (i.section != key || Hidden(i.label, i.field.Name)) continue;
                    if (!i.plain) { if (Choice(i.label, i.isSwitch ? ((bool)i.field.GetValue(null) ? "On  >" : "Off  >") : $"{BDASettings.Get(i):0.###}  >", "Opens BDArmory's settings at " + name + ", where this one is changed.", true)) BDASettings.Open(key); }
                    else if (i.isSwitch) { bool on = (bool)i.field.GetValue(null), was = on; Switch(ref on, i.label, name, true); if (on != was) { i.field.SetValue(null, on); unsaved = true; } }
                    else { float v = BDASettings.Get(i), was = v; Slider(ref v, i.label, i.min, i.max, "0.###", name); if (v != was) { BDASettings.Set(i, v); unsaved = true; } }
                }
            }
            if (unsaved && !Input.GetMouseButton(0) && Event.current.type == EventType.Repaint) { unsaved = false; BDArmorySetup.SaveConfig(); }
        }

        static void Combat()
        {
            Section("Head-up display");
            Switch(ref AvionicsSettings.ThreatRing, "Threat ring", "Radars, locks and missiles around the screen centre: up is ahead. Shows which way to break.");
            Switch(ref AvionicsSettings.ThreatBanner, "Warning banner", "Missile and lock warnings in words at the top of the screen.");
            Switch(ref AvionicsSettings.HudStrip, "Combat strip", "Target, weapon, radars, fuel, G and wingmen along the bottom.");
            Switch(ref AvionicsSettings.EventFeed, "Kill feed", "Kills and air-defence launches at the top right.");
            Section("AI");
            Switch(ref AvionicsSettings.Tactics, "Tactics", "AI aircraft drop their orders to defend, share out targets, crank, bracket and withdraw.");
            if (Choice("Enemy skill", PvE.Levels[AvionicsSettings.Difficulty], "Theatre flights, SEAD packages and how much of the tactics AI teams use.")) AvionicsSettings.Difficulty = (AvionicsSettings.Difficulty + 1) % PvE.Levels.Length;
            Switch(ref AvionicsSettings.CombatOperators, "Crew skill", "Crew skill affects guard mode, weapons and the AI. Train crews in the Astronaut Complex.");
            Section("Air defence");
            Switch(ref C4ISRSettings.SmartSalvo, "Smart salvo", "Fewer missiles at easy targets, up to your salvo size at hard ones.");
            Switch(ref C4ISRSettings.ARMDefence, "Radar shutdown", "Sites switch their radar off when an anti-radiation missile comes for them.");
            Section("After the fight");
            Switch(ref AfterActionWindow.Show, CombatLog.Live != null ? "Report (live)" : "After-action report");
            Switch(ref AvionicsSettings.AARPopup, "Open it at battle end");
            if (Choice("Kill cam", new[] { "Off", "My fights", "All nearby" }[AvionicsSettings.KillCamMode], "Alt+R replays the last moments, Space ends a replay.")) AvionicsSettings.KillCamMode = (AvionicsSettings.KillCamMode + 1) % 3;
        }

        static void Sensors()
        {
            Section("Windows");
            Switch(ref AvionicsSettings.ShowRadar3D, "3D radar");
            Switch(ref AvionicsSettings.ShowTargetList, "Target list");
            Switch(ref AvionicsSettings.ShowGPSManager, "GPS manager");
            Switch(ref AvionicsSettings.ShowFeeds, "Camera feeds", Ocisly.Available ? "Munition and rescue cameras (OCISLY)." : "Needs the OCISLY mod, which isn't loaded.");
            Switch(ref LiveStealth.Show, "Live stealth", "How far each enemy radar can see and lock you right now.");
            Switch(ref AvionicsSettings.ShowEW, "Electronic warfare");
            Section("Behaviour");
            Switch(ref AvionicsSettings.StealthHud, "Marks on enemy radars");
            Switch(ref AvionicsSettings.WorldContactMarkers, "Contact markers", "Markers on sensor contacts in the flight view.");
            Switch(ref AvionicsSettings.RadarTerrainMask, "Terrain masking", "Radars can't see through hills at any range.");
            if (Choice("Stealth model", StealthRCS.ModeNames[AvionicsSettings.StealthModel], "How much shaping reduces radar returns.")) AvionicsSettings.StealthModel = (AvionicsSettings.StealthModel + 1) % 4;
            Note("Thermal view and the pod display: bottom of the Target Camera window.");
        }

        static void Command()
        {
            Section("Windows");
            Switch(ref C4ISRSettings.ShowConsole, "C2 console");
            Switch(ref C4ISRSettings.ShowMapOverlay, "Map overlay", "Units, tracks and links on KSP's map.");
            Switch(ref C4ISRSettings.ShowIADS, "Air defence (IADS)");
            Switch(ref C4ISRSettings.ShowLink, "Data link");
            Switch(ref Orbital.SpaceWindow.Show, "Satellites", "Your satellites, and when each can next see a place.");
            Switch(ref TheatreWindow.Show, "Theatre", "Factions, bases and the air war between them.");
            Switch(ref AvionicsSettings.ShowLM, "Loitering munitions");
            Switch(ref C4ISRSettings.ShowSettings, "All C4ISR settings");
            Section("Behaviour");
            Switch(ref C4ISRSettings.GlobalC2, "Global C2", "The whole team is linked, with no range limit.");
            Slider(ref AvionicsSettings.TheatreSpawnKm, "Theatre spawn range", 20, 200, "F0 km", "AI flights become real aircraft inside this distance.");
        }

        static void AirOpsPage()
        {
            Section("Windows");
            Switch(ref AirfieldsWindow.Show, "Airfields");
            Switch(ref ATCWindow.Show, "ATC"); Switch(ref StrikeWindow.Show, "Strike plan", "One attack from silos, submarines, launchers and bombers that all lands at the same moment."); Switch(ref PilotWindow.Show, "Pilot", "Fly, land, taxi, refuel and formation orders for any aircraft (Alt+J).");
            Section("AI pilots");
            Switch(ref AvionicsSettings.TakeoffAssist, "Takeoff assist");
            Switch(ref AvionicsSettings.FormationAssist, "Formation assist");
            Switch(ref AvionicsSettings.AltitudeFromSeaLevel, "Altitude from sea level", "Off: AI altitudes are measured from the ground, as in BDArmory.");
            Switch(ref AvionicsSettings.FCSAll, "Flight control for all", "ELE flight control on every AI aircraft, not only craft with the part toggle.");
            Switch(ref AvionicsSettings.AirOpsTelemetry, "Telemetry log", "Writes AI state to KSP.log every 2 seconds.");
            if (Push(Wingman.BarOpen ? "Close wingman orders" : "Wingman orders ( ` )", "Give your wingmen orders with the number keys.", Wingman.BarOpen)) Wingman.ToggleBar();
            Section("Cockpit");
            Switch(ref AvionicsSettings.GEffects, "G effects", "Grey-out, red-out and G-LOC for crewed craft.");
            Switch(ref AvionicsSettings.Callouts, "Voice-style callouts", "Pull up, stall, bingo. Alt+N silences them.");
            Switch(ref AvionicsSettings.CamShake, "Camera shake");
            Slider(ref AvionicsSettings.KerbalSpeed, "Kerbal speed on foot", 1, 4, "0.0 x", "Walking, running, climbing and swimming. Counts for the next kerbal to go outside.");
        }

        static void Effects()
        {
            Section("Explosions");
            Switch(ref AvionicsSettings.UseVEFX, "Volumetric Explosion FX", "Off: ELE's classic explosions.");
            Switch(ref AvionicsSettings.Volumetric, "Volumetric haze", VolumetricShaders.Loaded ? "Ray-marched fireballs, haze and shock waves." : "The shader file didn't load.");
            if (Choice("Extra blast layers", ExplosionDirector.QualityNames[AvionicsSettings.ExplosionQuality])) AvionicsSettings.ExplosionQuality = (AvionicsSettings.ExplosionQuality + 1) % 4;
            Switch(ref AvionicsSettings.ExplosionScale, "Size by warhead");
            Switch(ref AvionicsSettings.Shrapnel, "Shrapnel");
            if (Choice("Shrapnel pattern", Shrapnel.Patterns[AvionicsSettings.ShrapnelPattern])) AvionicsSettings.ShrapnelPattern = (AvionicsSettings.ShrapnelPattern + 1) % Shrapnel.Patterns.Length;
            Section("Aircraft");
            Switch(ref AvionicsSettings.BattleFX, "Battle damage trails", "Hit aircraft trail smoke, then burn.");
            Switch(ref AvionicsSettings.MotorLights, "Rocket motor glow", "Missiles light up the ground and nearby craft while they burn.");
            Switch(ref AvionicsSettings.DynamicDamage, "Dents and bends");
            Switch(ref AvionicsSettings.Wrecks, "Sections stay as wrecks", "A destroyed section burns out but still holds the craft together.");
            Switch(ref AvionicsSettings.SolidPlanes, "One-piece planes", "A plane's structure is one physics body. Hit parts still break off.");
            Switch(ref AvionicsSettings.CrowdStep, "Lighter physics in crowds", "With 20 or more merged craft about, physics runs 25 steps a second instead of 50.");
            Switch(ref AvionicsSettings.RigidJoints, "Rigid joints", "No wobble. Takes effect on the next launch or load.");
            Switch(ref AvionicsSettings.VaporCones, "Vapour cones");
            Switch(ref AvionicsSettings.EngineSmoke, "Engine smoke");
            Slider(ref AvionicsSettings.EngineSmokeAmount, "Smoke amount", 0.25f, 2f, "0.0x");
            Slider(ref AvionicsSettings.DamageIntensity, "Damage marks", 0.5f, 2f, "0.0x");
            Section("Tools");
            Switch(ref ExplosionTestWindow.Show, "Explosion test panel");
        }

        static void View()
        {
            Section("Look");
            if (Choice("Accent colour", ELETheme.AccentNames[AvionicsSettings.Accent])) AvionicsSettings.Accent = (AvionicsSettings.Accent + 1) % ELETheme.AccentNames.Length;
            Switch(ref UIDock.Clean, "Clean mode", "Hides every ELE window but keeps the warnings. Alt+H.");
            Section("Window layouts (Alt+L)");
            for (int i = 0; i < UIDock.LayoutNames.Length; i++) if (Push(UIDock.LayoutNames[i], "Opens this set of windows where you saved them.", UIDock.Layout == i)) UIDock.Apply(i);
            if (UIDock.Layout >= 0 && Push($"Save as {UIDock.LayoutNames[UIDock.Layout]}", "Saves the open windows and their places over this layout.")) UIDock.SaveCurrent(UIDock.Layout);
            Note("Windows snap to the screen edges and to each other. – collapses one to its title.");
        }

        static void Mods()
        {
            bool fold = AvionicsSettings.FoldToolbar;
            Switch(ref fold, "Move other mods' toolbar buttons here", null, true);
            if (fold != AvionicsSettings.FoldToolbar) { AvionicsSettings.FoldToolbar = fold; UIDock.FoldToolbar(fold, OwnButton); }
            var list = UIDock.ModButtons(OwnButton);
            Note(list.Count == 0 ? "No other mod buttons in this scene." : "Click an icon to open or close that mod.");
            const float icon = 42f; int per = Mathf.Max(1, (int)((w + 6) / (icon + 6)));
            for (int i = 0; i < list.Count; i++)
            {
                var r = new Rect((i % per) * (icon + 6), y + (i / per) * (icon + 6), icon, icon); var b = list[i];
                bool on = b.toggleButton != null && b.toggleButton.CurrentState == KSP.UI.UIRadioButton.State.True;
                if (GUI.Button(r, "", on ? ELETheme.Selected : ELETheme.Button)) UIDock.Toggle(b);
                var tex = UIDock.Icon(b); if (tex != null) GUI.DrawTexture(new Rect(r.x + 4, r.y + 4, icon - 8, icon - 8), tex, ScaleMode.ScaleToFit);
            }
            y += Mathf.Ceil(list.Count / (float)per) * (icon + 6);
        }

        static void SystemPage()
        {
            Section("Time");
            if (Choice("Slow motion", SlowMo.Names[SlowMo.Index], "Alt+, slower, Alt+. faster.")) SlowMo.Set((SlowMo.Index + 1) % SlowMo.Speeds.Length);
            if (Push(SlowMo.Frozen ? "Unfreeze" : "Freeze", "Alt+/ freezes, Alt+; steps one frame.", SlowMo.Frozen)) SlowMo.ToggleFreeze();
            Section("Tools");
            Switch(ref AvionicsSettings.Profiler, "Profiler");
            if (Push(ELEBridge.Running ? $"Bridge on (port {ELEBridge.Port})" : "Bridge off", "Lets scripts on this computer read and fly the craft. Alt+B.", ELEBridge.Running)) ELEBridge.Toggle();
            Section("Keys");
            Note($"Targets: {AvionicsSettings.KeyPrevTarget} / {AvionicsSettings.KeyNextTarget}, lock {AvionicsSettings.KeyLockTarget}, slew camera {AvionicsSettings.KeySlewCamera}");
            Note("Camera reset: Ctrl+Shift+C");
            Note("Change keys in BDArmoryAvionics/PluginData/Avionics.cfg");
        }

        static string Status()
        {
            var net = DataLinkNetwork.PlayerNetwork;
            if (net == null) return "Network: no weapon manager on this craft";
            var iads = IADSController.For(net.team); int engaged = 0;
            if (iads != null) foreach (var s in iads.sites.Values) if (s.assigned != null) engaged++;
            return $"Network: {net.ConnectedCount}/{net.nodes.Count} linked, {net.tracks.Count} tracks" + (iads != null && iads.sites.Count > 0 ? $"   Air defence: {iads.sites.Count} sites, {engaged} engaging" : "");
        }

        /// <summary>Every ELE flight window, for the open count and "close all".</summary>
        static int OpenWindows(bool close)
        {
            int n = 0;
            void C(ref bool b) { if (b) { n++; if (close) b = false; } }
            C(ref AvionicsSettings.ShowRadar3D); C(ref AvionicsSettings.ShowTargetList); C(ref AvionicsSettings.ShowGPSManager);
            C(ref AvionicsSettings.ShowEW); C(ref AvionicsSettings.ShowLM); C(ref AvionicsSettings.ShowFeeds);
            C(ref C4ISRSettings.ShowConsole); C(ref C4ISRSettings.ShowIADS); C(ref C4ISRSettings.ShowLink); C(ref C4ISRSettings.ShowSettings);
            C(ref TheatreWindow.Show); C(ref AirfieldsWindow.Show); C(ref ATCWindow.Show); C(ref AfterActionWindow.Show);
            C(ref ExplosionTestWindow.Show); C(ref LiveStealth.Show); C(ref Orbital.SpaceWindow.Show); C(ref AvionicsSettings.Profiler);
            return n;
        }
    }
}
