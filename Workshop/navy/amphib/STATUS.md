# ELE Sirocco assault ship: ONE part (160 m, 12,928 t with everything) plus her landing craft (24 m, 1 part, 60 t)
**Never flown in the game.** Everything below was checked by script only. Models and textures are the finished baked ones; the look did not change.
The 10-part version is kept in `backup_10part` (mod, craft, source) until this one passes a game test. Same mod and craft names: install one or the other, never both.

Install: copy `mod/ELEAmphib` to GameData, both `mod/Craft/*.craft` to Ships/SPH. Needs BDArmory + BDArmoryAvionics. FreeIva optional. Build with `build.sh` (stock and Retooled; the stock DLL goes into the mod).

`ELE.AmpShip` holds hull, island, two close-in guns with their radars, two launchers (16 cells, missiles inside), weapon manager, ship pilot, two lifts, well deck, stern gate. `ELE.AmpWreck` appears only when she breaks. The landing craft is a craft of its own.
Colliders are still the separate pieces of each model, now inside one part.

Use: launch from the SPH, she moves to deep water. Throttle, A/D steer, B astern. Action groups: 6 flood/drain the well, 7 stern gate, 8 deck doors. Lifts: right-click, "Move forward lift" / "Move after lift". Landing craft: "Cast off" once the well is flooded; bow ramp on action group 1.
Stop on a deck with brakes on: after 2 s a craft is tied down by itself.

Damage: `../stealth/src/OneHull.cs`, compiled into both mods. 12 compartments, 13 systems (2 engine rooms, generators, steering, plot room, radar, 2 magazines, 2 guns, well dock, 2 lifts). Ballast and well water taken on purpose are not damage and not in `Flooded`; they only take up room. **KSP uses the ModuleELEOneHull of whichever mod loads first, so always install both mods from the same build.**

Checked: DLLs compile for stock and Retooled; `craft.py` (links, weight 12,928 t against 12,946 t of water, righting height 5.6 m dry, 4.2 m flooded); `check_one.py` (every transform a module names exists exactly once, cells under their lids, sections, systems); `dmg.py` (level ship: one 300 kg torpedo floods about 4000 t in 15 min, two in the same place break her).

Needs a game test, in this order:
1. loads as one part, floats level, drives; log has no "[ELE Twin]" warning; second gun and second launcher have their textures
2. both close-in guns turn, fire and smoke on their own; missiles from cells 1-16 leave through the right lid
3. standing and driving on flight deck, vehicle deck, ramp, well floor; tie-down on each deck; both lifts with a vehicle on them
4. well: flood, level, gate, landing craft out and back in, drain. Ballast and well water are now forces at their place in the hull, no longer part mass: watch for rocking
5. damage board, holes, list, fire, systems out, save and load while damaged, breaking in two, cargo of the lost half coming loose
6. walking inside (FreeIva): the interior was moved to the island's place, check seats, screens and hatches; KSP Retooled

Known limits: she breaks only between the six sections. KSP looks for textures beside the copied gun and launcher models and logs "texture not found" once each while loading; the module then lends them the originals.
- 26 Dec: modules renamed ModuleELEAmphibLift and ModuleELEAmphibHull: the old names were also used by the carrier and the stealth destroyer, and KSP keeps only one class per name.
