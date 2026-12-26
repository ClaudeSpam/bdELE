# Night work list (from the user, 25 Dec 2026)

Rules
- User asleep. Goal: wake up and go "whoa". Best things first, finish and test one thing before starting the next.
- Never close the user's KSP (D:/KSP_Dev/KSP_Retooled). While it is open: no hidden KSP tests, no installs; do models, code, builds, Blender pictures.
- Installing into the play copy: ONLY if the user said yes in chat (see "User answers"). Back up first. Never install anything untested.
- Tests silent and off screen, in KSP_Retooled2. No soot, no impact decals. Low part counts. Kerbal-looking detailed exteriors.
- Do not remake BDArmory, only add to it. Leave LR-240 guidance, fuzes and flight path alone.
- No commits, pushes or downloads. No subagents or extra sessions unless the user said so.
- Economical: short messages, short output. If the limit is hit, the next loop run carries on.
- Update "Progress" after every step, so any run can pick up from here.

User answers
- Install OK while asleep: YES ("Yes, add tested work", 25 Dec), incl. silo and uniforms. Only when their KSP is closed; back up first; only tested things.
- May close their KSP: NO, not said. Wait until they close it.

List, in order
1. Parts will not attach to the skin of the new planes (Stratohaul, Kestrel; tanks float above the surface in the SPH). Fix colliders / attach nodes / attach rules, check every new plane.
2. Loader arm: longer reach, smarter about constraints (measure height, room, distance; pick ground / stool / ladder / poles; say what is wrong). Loading several: crew stay out until all are done. Bays: furthest first, doors open first.
3. Missile Foundry: test the new version (stages, first part, point editor), polish.
4. Loading crew in the game, loadmaster animations, more kerbal animations.
5. Ground refuelling.
6. Drone wingmen with smart AI.
7. Strategic bombers: B-52 type and B-2 type.
8. Swing-wing strike jet (F-15E meets Tornado, 2036).
9. Heavy tank, 50-70 t, built to brawl.
10. Command network: linked air defence, one strike plan across submarines, bombers and silos.
11. AI ground units: pathing, tasking, take off to intercept, call for resupply.
12. War bases: hardened shelters, command posts, radar sites; KSC as military HQ.
13. Ports, boats, sea logistics.
14. Factions: uniforms, flags, bases, symbols.
15. Better cockpits and monitors.

Progress
- Silo + uniforms: INSTALLED in the play copy (backup old_retooled_20261225_silo_uniforms).
- Item 1: DONE and tested in the hangar. All Kestrel/Meridian/Stratohaul crafts in the play copy fixed. Flap fix (FlapSides.cs) is in the source; goes in with the next BDArmoryAvionics install (both dlls, out/stock + out/retooled as .zRetooled).
- Items 2+4: Source/Loading/LoaderCrew.cs (in-game crew) + ModuleELELoader.cs (reach 6.4, height/room checks, doors, furthest first). Test: loadtest/run.sh crew 420, pictures shots/load/crew_*. Backup of sources old_src_crew.
- Items 2+4: PASS (arm is 8.8 m now, all 4 Kestrel bay missiles, crew stay out). Ready to install.
- Item 5: PASS. Ready to install.
- Item 9: ELE Bulwark Heavy Tank PASS (loadtest tank). Ready to install. Warhaul tank wheel fix too.
- Item 7: ELE Umbra Bomber (blender/umbra) trip PASS (airtest/fly.sh umb1). Still to test: bay doors + bomb drop, Armed craft. Then B-52 type.
- Item 6: ELE Remora Drone (blender/remora), Source/Pilot/ModuleELEWingman.cs, page Drones in the pilot window. Test: airtest/fly.sh rem1 900 "trip|ELE Remora Drone;wing|ELE Remora Drone|ELE Kestrel Armed" Remora blender/remora/craft
- Item 10: Source/Command/StrikePlan.cs (window Strike plan in the menu, Air ops page). Built, not tested.
- Install with install_night.sh <folders, patches, crafts> (backs up, refuses when their game is open).
- Item 3: Foundry's own tests running (KSP_FoundryRetooled).

- Item 5: ELE Fuel Tanker (blender/loaders/fuel.py, paint5, export5, craft5; Source/Loading/ModuleELEFueler.cs). Test: G=KSP_LoadStock loadtest/run.sh fuel 400, pictures shots/load/fuel_*.

## Progress 02:10 (25 Dec)
- Umbra trip: all 7 PASS. Bay/bomb drop not tested.
- Thunderhead (blender/thunder) baked, painted, exported to Parts/Thunder, crafts in Ships/SPH; NOT flown yet: `fly.sh thu1 900 "trip|ELE Thunderhead Bomber" Thunder blender/thunder/craft`.
- Remora: V-tail now own parts (ELE_RemTail), wing flaps no longer pitch (KSP reverses pitch when the part ORIGIN is ahead of the balance point). Flight rem3 running.
- Trucks (GroundCrewDuty): drive over + load PASS; drive home was stuck on brakes, fixed, retest running (`loadtest duty`).
- Strike plan: far craft were never offered (side is saved as `team`), fixed, retest running (`loadtest strike`).
- War base (blender/warbase, Source/Command/WarBase.cs, GameData/BDArmoryAvionics/WarBase): built, test `loadtest base` running. install_night.sh must also copy the WarBase folder.
- Then: item 8 swing-wing jet, 14 factions, 13 ports, 15 cockpits.

## Progress 02:35
- PASS: Remora trip + joins leader; truck call + drive home; war base stands (moved to the NORTH side of KSC runway, needs one look at base_*.png); Missile Foundry 42/42 on both games.
- Thunderhead spun on the ground: mirrored wing turned its thrust round. Fixed in ModuleELEHanded.Aim. Reflight = thu2.
- Stormhammer painted/exported/crafts made (star on fins). First flight = ham1.
- New: Nations.cs (Kerbin Republic / Iron Pact / Free Isles), factions/ELEFactions (flags, pact suits, Suits.cfg); Harbour.cs + GameData/BDArmoryAvionics/Harbour (test: loadtest `port`).
- run.sh and install_night.sh copy ELEFactions, WarBase and Harbour.
- Strike retest is running behind the base test (LoadStock).
- Left: scramble test, cockpits/monitors, install, morning summary.
- Missile Foundry installed in the play copy (backup old_retooled_20261225_022758_foundry)
- PASS: strike plan end to end. Stormhammer takes off and cruises. New cockpit pages SYS>FLY and ELE>WING (MfdPages.cs), photographed by airtest into shots/mfd_*.png.
- 02:33 in flight (results in task outputs / airtest/*.txt / shots/load): ham1 (Stormhammer trip), thu2 (Thunderhead) then loadtest port, base (north side), loadtest scramble, bay1 (bomb drops of both bombers, job "bay|craft" in PilotTest.cs).
- When they pass: install_night.sh Loaders HeavyTank Tank Umbra Remora Thunder Hammer + patches + crafts, silent load check, morning summary.
- PASS: Stormhammer trip 7/7. Job dash|ELE Stormhammer (wing sweep at speed) queued as ham2.
- 02:35 RULE: one queue per game copy (two queues once hit KSP_LoadStock together). Queue A (LoadStock): base, scramble, port. Queue B (KSP_Tanker, name air1): thunderhead trip, stormhammer dash, bomb bays, drone wing + cockpit photos.
- Harbour looks great in game (shots/load/port_*.png); ship filling not proven yet.

## Progress 02:45
- PASS: Thunderhead trip 7/7 (engine fix works). Base north of the runway looks excellent (checked pictures). FLY and WING screens draw; AOA sign + edge sliver fixed after that picture.
- Still running: queue A scramble, port; queue B (air1) dash, bays, drone wing. Then install.
- 02:55 Drone ignores an intruder (rem tests never got that far): airtest wing job logs 'eyes' now to see why. Scramble uses the base radar tower now; harbour serves within 60 m. Burner allowed for cruise orders >45 m/s faster. Next air run: air2 = wing;dash;bays.
- 02:55 air1 done: drone recall, scout 5 km, go home PASS; goes for intruder FAIL (see eyes lines in air2).
- 02:59 Scramble works: jet took off, engaged, fired out, went home. Drone test was unfair (intruder 2 km away), moved to 16 km: air3.
- 03:03 Scramble test: jet came home but lost 5 parts (stabs, fins, tail) in the flare at 32 m/s: tail strike. Next: airtest kes1 (trip|ELE Kestrel Armed, in KSP_Retooled2 via airtest/fly2.sh, log airtest/logk_kes1.log), then fix PilotAirport flare / tailStrike.
- 03:05 PASS: harbour fills a destroyer to 100%.
- 03:06 Burner now also for unarmed jets on fast cruise orders (SmartPilot.cs:165).
- 03:10 PASS: Umbra drops all 8 cleanly. kes1 did not start in KSP_Retooled2 (other test mods there) -> Kestrel trip runs as air4 in KSP_Tanker after air3. INSTALLING tested work now, then silent load check.
- 03:12 INSTALLED tonight's work into play copy (backup old_retooled_20261225_030808). playcheck.sh = silent load check through KSP_PlayCheck (never delete recursively: junctions).
- 03:12 PASS: Thunderhead drops 15/15 clean, whole, level.
- 03:13 Minor leftover: Thunderhead inside door (FreeIva hatch wants transform airlockCrew, body has 'airlock'); normal crew hatch is fine.
- 03:16 Drone (fair test, 16 km): sees hostile track, never engages = real bug in ModuleELEWingman.
- 03:18 playcheck PASS: play copy files load to main menu, 128 patches ok 0 failed.
- 03:20 FOUND: BDArmory latches outOfAmmo forever if asked before missiles are counted. New Pilot/Arms.cs (wm.Ready()) used in Wingman, SmartPilot, GroundCrewDuty, Tactician. Retest = air5 wing (after air4). Then reinstall the plugin in play copy.
- 03:27 Kestrel landing cause: approach 97 m/s (elevator rule in PilotCore Approach), still flying at touchdown, weave grows in rollout (SteerRunway/Level), nose rears, tail strike. Fixing rollout + approach.
- 03:32 ROOT CAUSE Kestrel: learned alphaCap (nose angle limit) ratcheted down to 8 deg and was SAVED per type -> fast landings, weak turning in fights. Now: per flight only, floor 10, recovers 0.1 deg/s. Rollout: nose pushed down in proportion, softer rudder at speed. air5 = wing (ammo fix), air6 = trip Kestrel Armed + Stormhammer + Remora (regression) + gun fight.
- 03:36 PASS: Stormhammer M 1.12 with burner. air5 (drone fight) started 03:35; next = kesfix (airtest/kesfix.txt).
- 03:43 PASS: drone attacks at 12 km, fires both missiles, hits (19/20 parts), goes home when empty; enemy survived. Next: Pact uniform check (loadtest job suits).
- loadtest builds with: dotnet build -c Release -o out
- 03:53 Pact flag OK on craft; Pact uniform NOT applied by Nations.Dress (combo lookup). Fixing; test = loadtest suits.
- 03:58 PASS: Iron Pact + Republic uniforms/flags (SUITCOMBOS must not have NEEDS; fixed in play copy too). Kestrel now touches at 55 m/s, but in rollout nose rises + rudder dead: suspect airbrakes (o.airbrake) in PilotAirport rollout.
- 04:05 Kestrel: likely ground loop (weight behind main wheels at 10 deg nose up). Added Airframe.tip, flatter touchdown, firm nose lowering. Retest after kesfix run: name kesfix2.
- 04:12 KESTREL ROOT CAUSE: main wheels only 0.28 m behind balance point; fuel burn moves weight over them -> ground loop. Fighter.cfg GearR/GearL MODEL position = 0,0,-0.45 (edited by hand, add to blender/fighter/gen_cfg.py if regenerated). Retest kesfix3; look check = loadtest suits (suits_0_jet/_rear).
- 04:13 Kestrel gear moved: looks right, tip angle 15 -> 27 deg. Pact pilot helmet shows olive/blue in game, must be grey/red: checking texture/suit in Nations.Dress.
- 04:18 Gear-moved Kestrel STILL ground-loops (LOST wing 1.8 s after touch). New lead: after up/down cycle jet sits 0.4 m low at back (h -0.1 before take-off, -0.4..-0.5 after landing, pitch 5-10 parked) -> main legs not fully extended after redeploy? Measuring (GearNote in PilotTest).
- Pact suit dds was upside down (needs a[::-1]); gear (helmet/vest) needs own Pact texture: uniform/Uniforms.cs Worn.
- 04:22 FOUND for real: Kestrel lands with BOTH MAIN LEGS RETRACTED (nose out). Uniforms PASS both sides in game (pictures good); need installing: ELEFactions (Suits, Gear), uniform/out/ELEUniforms.dll.
- 04:27 TRUE CAUSE: ModuleWheelDeployment refuses to deploy when part is ShieldedFromAirstream (folded main legs lie in the weapon bay). shieldedCanDeploy = True in all our gear cfgs + gen_cfg.py; leg move reverted. Retest kesfix5 = Kestrel Armed, Kestrel, fight, Hammer, Remora, Umbra, Thunder.
- 04:33 PASS: Kestrel Armed lands, parks, soft. shieldedCanDeploy is saved per craft -> plugin GearInBays.cs corrects old saves.
- 04:40 PASS Kestrel unarmed all; fight not lost. Next: userkes = trip with user's saved Kestrel (has shieldedCanDeploy False) to prove GearInBays; Armed taxi back stuck (minor). Then install Fighter+Airlifter+Airliner+uniforms+plugin, playcheck.
- 04:46 Removed 'flat touchdown' speed rule (wrong theory; Hammer landed at 89 m/s). kesfix5: Hammer, Remora trips pass with it. userkes running now, then final7 = all trips once more on the final build, then install.
- 04:50 PASS: user's saved Kestrel (old setting) lands and parks. Installing gear cfgs, plugin, uniforms, factions.
- 04:53 INSTALLED fixes in play copy (backup old_retooled_20261225_044925): gear in bays, sticky ammo flag, burner for fast cruise, nose-angle limit per flight, uniforms both sides. playcheck PASS (128 patches, 4 Pact suits valid).
- Running: userkes (drone fight part), then final7 = all trips on final build. After that: morning summary draft; optional polish = taxi edge drop (Kestrel Armed), Thunderhead inside door.
- 04:56 Second drone fight: attacks, intruder left with 15/20 parts, goes home empty. Usage window reset (1%). final7 follows (airtest/final7.txt, live: KSP_Tanker/KSP.log).
- Then still open: Kestrel Armed taxi stop (hit something at 12 m/s, side 79.8 along 1041; see if final7 repeats), Thunderhead inside door, morning summary (picture: shots/uniforms_both_sides.png).
- 05:12 final7: Hammer + Kestrel Armed all PASS incl. taxi. BUT Hammer still lands at 90 m/s with the flat rule removed -> that rule was NOT the cause; investigating.
- 05:16 REAL cause of 90 m/s Hammer landing: learned `trim` froze (needed stick > 0.2; final holds 0.16; high value left from the fast run, saved per type). Now learned only below 2.4x stall, small sticks count. Retest = final8 (all trips). Then reinstall plugin + playcheck. Play copy's plugin still has the old rule.
- 05:19 PASS Hammer lands 44 m/s (was 90). final8 continues with Remora, Kestrel, bombers, Stratohaul.
- 05:28 Remora 60, Kestrel 55 m/s PASS. Thunderhead hatch transform renamed airlock->airlockCrew in the .mu (+export.py); to check: loads without FreeIva error and kerbal can step out. Then install Thunder + plugin.
- 05:38 BUG: GearInBays.Start threw (static handler) -> old saves NOT corrected in the installed plugin. Fixed in source + logs each correction. Must prove with userkes2 (look for 'may come down inside a bay').
- 05:43 PASS Thunderhead hatch (door test) ; final8 landings: Hammer 44, Remora 60, Kestrel 55, Umbra 33, Thunder 50, Stratohaul 57. userkes2 running -> then install Thunder + plugin + playcheck.
- 05:55 INSTALLED Thunder hatch + trim fix + GearInBays fix (backup old_retooled_20261225_055113), playcheck PASS 128 patches. userkes2 PASS with proof log. Open: taxi back drives onto an obstacle (Stratohaul in final8, Kestrel Armed in kesfix5) -> looking at TaxiRoute.
- 06:00 TaxiRoute now feels ground every 2 m under both wheels (max 0.4 m step), old rule only as fallback; logs 'taxi route for X: n points, smooth|rough'. Test taxi1 = Stratohaul + Kestrel Armed trips. If PASS reinstall plugin.
- 06:16 taxi1: smooth route (2 points) but plane still stops dead ~130 m on; not a kerb. taxi3 names the collider ('pil touch', 'pil stuck').
- 06:23 FOUND: planes taxi into the SPH fuel tanks. Route is right; Taxi() dropped the first corner at once when it needed >90 deg turn. Fixed (only within 2.5 radii). Test taxi4.
- 06:32 corner fix not enough: plane PARKS after landing 60 m from the SPH fuel tanks and swings into them turning out. FindPark now wants open ground (TaxiRoute.Open), routes check under wings. Test taxi5.
- 06:36 PASS Stratohaul taxi back (wing clearance check moved the route). Waiting Kestrel/Thunder/Hammer in taxi5, then install plugin + playcheck, then morning summary.
- 06:54 taxi5: Stratohaul, Kestrel Armed, Stormhammer PASS; Thunderhead still hits tanks. Obstacle weight in FindPark x8. Test taxi6 = Thunderhead, Stratohaul, Umbra.
- 07:06 parking OK (open spot). Thunderhead swings wide leaving, cuts to next corner through tanks -> Follow() rechecks strip ahead each second and replans (Recheck/TaxiRoute.Free). Test taxi7.
- 07:24 taxi7 never started: save damaged by killing taxi6 mid-write. fly.sh now restores airtest/clean.sfs each time. Rerun = taxi8.
- 07:28 PASS Thunderhead taxi back with replanning (taxi8). Waiting Stratohaul, Umbra, Kestrel; then install plugin + playcheck + morning summary.
- 07:52 ALL PASS taxi8 (Thunderhead, Stratohaul, Umbra, Kestrel) and INSTALLED in play copy, playcheck run. LEFT: only the morning summary; loop can stop.
- 25 Dec day: WING TEST blender/wingtest (new.py = new method: whole skin as function -> grey check -> cut flaps from it -> panels on spars/ribs; facets = planar plates). Waiting for user's verdict before redoing whole Stormhammer (plain grey shape first, show, then paint). Fix mirrored KS on tail. Nothing installed.
- SHARD master design in blender/shard (shape.py = all points and numbers, draw.py, sheet.py, go.sh). Stealth jet around wing 3b. Waiting for shape approval; not in game.
