# Stratolifter 2 - report (READY FOR THE WARM TEST, nothing has run in the game yet)
State on 26 Dec: code written and compiling (stock and Retooled), model exports, config and craft written, warm test compiles. Painted, exported and packed into the mod source; checked in renders only.

## Written, untested in game
- One part: gear (96 wheels), 4 lift fans, 8 engines, AI pilot, weapon manager, 4 turrets, radar and ramp built in.
- Vertical take-off, hover and landing; landing on three fans. Offline sums only: with either tested fan lost (one front, one rear) it levels again up to 600 t; at 640 t it falls when the rear fan is lost.
- Cranes that stack pallets, vehicle winch, single and mass drops, side doors, kneeling, missile warning with jammer, flares, chaff and towed decoys, fuel hoses both ways, workshop, 4 Remora drones.

## Limits
- Fans are damaged by blasts only, not by bullets. The part has one pool of hit points, so cockpit armour is overall hull strength.
- Fuel hoses transfer by distance (60 m), no physical contact. The workshop mends and refills ammunition and fuel, it does not re-hang missiles.
- As drawn, the lift centre is 6.8 m ahead of the weight, which would be unstable; the config sets it 4 m behind.
- 16 seats inside, no working instruments.

## Files
New: blender/strato2/*, BDArmoryAvionics Source/Strato/*, Parts/Strato, Spaces/Strato, Patches/ELE_Strato.cfg, Ships/SPH/ELE Stratolifter 2.craft, warm/tests/Strato.cs.
Changed, not mine: warm/tests/Stage.cs (four lanes and one helper line; copy of the old one in blender/strato2/Stage.cs.bak).

## Test tags
strato (load, take-off, fast flight, drops, landing), strato-fan, strato-rough, strato-air.

## To copy
BDArmoryAvionics as built (both DLL variants) with Parts/Strato, Spaces/Strato, Patches/ELE_Strato.cfg, and Ships/SPH/ELE Stratolifter 2.craft. The strato lane also spawns ELE Bomb Pallet and ELE Warhaul Battle Tank.

## Size
About 140,000 triangles as drawn (more than half of them are the wheels), 56 simple convex colliders (32 triangles at most), textures about 84 MB. NOT DONE: separate detail levels, which the job asked for. Only the inside and cranes are hidden beyond 320 m.

## Left
Warm test by the main session, then fixes from what it shows. If the frame rate suffers, simpler far-away wheels are the first thing to add. Everything under 'Written' is unproven until then.

## First round in the game (main session, 26 Dec, log worklist/round_strato1.txt)
PASS: hover, holds after losing fan 1 or 4, kneel, cranes stack every pallet, tank winched in and tied, workshop mends the tank, level with load, blast hurts one fan only. FIXED: landing hung on one wheel for ever (now settles after 1.2 s of contact; untested). TEST FAULT: loaded take-off froze at 466 m because the craft was not active (test now makes it active). "Stands level" fails at lean 2.0 on grass. strato-rough and strato-air did not come alive: run them alone.
11:00 main: BreakUp.cs now up to 500 m (backup worklist/BreakUp_before_large.cs.bak), lanes break-strato2/strato1/meridian/halberd/nocturne/sirocco/colossus. New Strato/ModuleELEStratoTrip.cs = delivery computer (StartTrip(lat,lon,name), trip, tripStatus, TripLog); needs test lane strato-trip. Neither tested yet.
10:50 Built (out/retooled 10:48): BreakUp large + delivery computer. Talon/lifter repair installed in KSP_Retooled (undo old_retooled_20261226_104915); that DLL has NEITHER of these two. Test lane strato-trip ready. NEXT rounds after the lifter: (1) twin45,swept (2) strato-trip alone (3) break-strato2,break-strato1,break-meridian,break-halberd,break-nocturne,break-sirocco,break-colossus (4) strato,strato-fan (5) carrier-shard. Then install DLLs + Strato + Cutlass when their game is closed.
11:00 reload-loaders installed out/retooled (10:55ish build: lifter fix + UNTESTED BreakUp large + delivery computer) into KSP_Retooled, undo old_retooled_20261226_105838. No Strato2/Cutlass parts there. Break lanes moved to 1.1 km; run them WITHOUT flying jets.
