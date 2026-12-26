# Satellite lifter and six satellites

**State: built and compiled (stock and Retooled), file checks run. NOTHING HAS BEEN FLOWN IN THE GAME YET.** Full-size textures are baked, painted and exported; `Parts/Space` (98 MB) is ready to copy.

## What there is
- **ELE Satellite Lifter** (one part, 147 t full). On the part: orbit height, tilt, stand over a longitude, then "Launch and come back". It climbs, opens the bay, pushes the satellite out, shuts, comes home and lands on its legs where it started. Waiting is warped for you (can be switched off). Stay with it until it is down: KSP does not fly a craft you leave.
- Up to 400 km it delivers to the final orbit. Higher, it leaves the satellite on a transfer orbit and the satellite makes the last burn itself, also when nobody is near.
- **Satellites** unfold by themselves about 12 s after release, turn their arrays to the sun and live on what they give.
  - Eye: sees craft and bases by daylight, close to straight down. Radar: day and night, to both sides, not straight below. What they see goes on the map with its age, and into the data link when the craft is loaded. A base looked at completes a recon mission.
  - Watch: warns of big burning missiles over the half of the planet below it. Relay: joins units beyond the horizon to the data link; with CommNet as link model KSP's own relay antenna does that.
  - Nav: four at work open the service. After that a GPS weapon with fewer than four in view aims off by up to 9 / 22 / 40 / 60 m (3 / 2 / 1 / 0 in view). A team that never had four is not affected.
  - Scout: lists craft in orbit within 150 km and holds 40 m beside a target.
- Window "Satellites" (Hub, Command page): state of each, and when it next sees your GPS target or your position. Passes come from the real orbit.

## Checked outside the game
- Lifter brain on the bench: see 'Return flight fix' below (the first 12-flight result was too kind and is replaced).
- `python blender/space/check.py`: models, pose tables, configs, craft files.

## Not tested, look here first
- Everything in the game: engine groups, steering, grid fins, landing, release, unfolding, sun tracking, map drawing, window.
- No test covers: launch warning, relay link, sightings into the data link, recon by satellite, the Scout holding its place, the last burn of a high delivery (loaded or not).
- The `sats` test sets the at-work mark by hand, because the game unloads craft put on orbit. Real power is only looked at in the `lifter` test.
- A satellite that is not loaded keeps its last state; its battery is not worked out while you are away.

## Changed from the approved look
The radar's six face panels are stacked on one side when folded (3 + 3 on two sides in the grey picture), so they can swing out without passing through the body.

## Tests
- `sats`: can run with the others. `lifter`: **run it alone**, it takes the active craft to orbit and back, up to 24 min.
- Put lanes in `warm/tests/Stage.cs`; tests in `warm/tests/Space.cs`; loose satellites in `warm/craft`.

## Files
- New: `Source/Space/*` (LifterBrain, Poses, ModuleELESatLifter, ModuleELESatellite, Constellation, SpaceWindow), `Parts/Space/*`, `Ships/VAB/*` (7 craft), all under `bdELE/BDArmoryAvionics`. Tools in `blender/space`.
- Small edits in existing files: `Source/DataLinkNetwork.cs` (relay, satellite tracks, `bySat`), `Source/C2MapOverlay.cs` (draws satellites), `Source/PvE.cs` (recon), `Source/UI/Hub.cs` (switch), `warm/tests/Stage.cs` (two lanes; copy before: `Stage.cs.before_space`).
- To install: the Avionics dll, `Parts/Space`, and **`Ships/VAB`, a new folder that the install script may not copy yet**.


## First flight in the game, main session 26 Dec (log: worklist/round_lifter1.txt)
PASS: launch, ascent, 100 x 101 km orbit, release, satellite unfolds and makes power. BUG fixed by the main session: the bay doors never shut (Payload was left before `released` cleared), which blocked the warp and left the bay open for re-entry; now `o.shut = true` in Deorbit (LifterBrain.cs, backup worklist/LifterBrain_before_doors.cs.bak). STILL UNTESTED: re-entry and landing. Run tag `lifter` alone again.

## Picture
`blender/space/sheet.jpg`

## Return flight fix (26 Dec, after round_lifter2: 75 km miss)
**What was wrong:** the lifter came down SHORT because its starting guess for its own drag was half the real value (11; the game log gives about 21.5). It only learns drag in the air on the way home, from 51 km down, which is where the forecast jumped from 16 to 62 km. By then nothing could correct it. The forecast's sums, step, time limit and the pad's rotation were not at fault.
**Why the bench missed it:** it let the lifter learn its drag during the climb; the game does not. Fixed. With the old brain the bench now also misses, 58 km short.
**Likely second cause (1.5 to 8 km drift before the air):** the jets sit only at the top, so each half turn also shoves the craft 1-3 m/s. Worked out, not measured in the game; now in the bench.
**Changed (`LifterBrain.cs`, one default in `ModuleELESatLifter.cs`):**
- Drag starts at 21.5.
- In space it aims 25 km past the pad. Between about 46 and 25.5 km up, engines first, it brakes off what is too far in short burns. It never has to turn round.
- If the pad is out of reach it lands softly where it is (before, it hovered until the fuel ran out).
**Bench:** 19 of 19 on the pad at 1.3 m/s, 3.2-12.7 t fuel left: 90 to 2863 km, tilt 0 to 97 degrees, drag 0.6 to 1.6 of the guess (100 km orbit: 0.7 to 1.3), including the 2863 km case that failed before.
**In the game:** not flown yet. In the log expect "20-30 km off" at the start of Fall: that is the aim past the pad. It should shrink during "Braking a little".
Old brain: `blender/space/sim/LifterBrain_before_drag.cs.bak`. Rerun: `blender/space/sim/all.sh`.
