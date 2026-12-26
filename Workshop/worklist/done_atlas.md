# Atlas heavy-lift helicopter (26 Dec)
**State: painted, exported, in the mod source, both DLLs build. NOTHING of this has run in the game.** Picture: worklist/atlas_painted.png

## Install
- `bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/HeavyLift` (whole folder; HeavyLift_GLOW.dds is new) and the current BDArmoryAvionics.dll. Model and DLL belong together with the config.
- The craft file is unchanged: `Ships/SPH/ELE Atlas Heavy-Lift Helicopter.craft`. Same part name, so saved craft keep working.

## Test: tag `atlas` (warm/tests/Atlas.cs, compiles)
Nodes and materials, take-off, hover, landing by itself from a hover and out of forward flight (must touch once, below 0.8 m/s, level, and stay down ten seconds with the engines running), pallet on the hook, flight, setting it down, AI pilot sent to a place where it lands.
Run the old tag `heli` too: it covers the hold, the ramp and the door guns with the new model.

## New
- Approved detailed shape, 50,746 triangles with all blades and wheels (first version 35,520). See-through cockpit windows, lit screens, landing and position lamps on the Lamps switch.
- Soft touchdown (`softLanding = true`, only this part): sinks at 0.32 m/s + 0.4 x height, keeps flying at the first contact, lets its weight down over about 1.4 s, follows the ground, does not go back to hovering after a bounce. The old code cut all lift at the first wheel and then held height.
- New module `ModuleELEAutoLand`: buttons "Land here" and "Set the load down", both also as action groups; option "Pilot sent to a place: hovers / lands there" (default hovers).
- Load swing is damped (it reached 39 degrees before).

## Files changed that already existed (backups in worklist/atlas_before)
Source/Gunship/ModuleELEGunship.cs, Source/Gunship/ModuleELEGunshipAI.cs (Land task), Source/Loading/CargoHold.cs (three read-only values on the sling), Parts/HeavyLift/HeavyLift.*, warm/tests/Stage.cs (one lane).
New: Source/Gunship/ModuleELEAutoLand.cs, warm/tests/Atlas.cs, blender/atlas2/{bake,paint,export,pview}.py.
Do not run blender/apron/cfg.py again for this part: it would overwrite the config.

## Not done, or to watch
- Seats and inside view (IVA) are still the shared ELE_LiftDeckIVA, not this new cockpit.
- The Wraith uses the same flight module but not the soft landing; its behaviour should be unchanged, not tested.
- Colliders are the old ones: small new details (hoist, filters, exhausts) are not solid.
- One aerial that stood in the ramp opening, in the way of pallets, was left out.

## 26 Dec 09:39: installed into KSP_Retooled (the user asked this session directly)
By worklist/install_atlas_round.sh, backup old_retooled_20261226_093931. In: the DLL pair from KSP_PlayCheck (atlas test ALL PASS with it), HeavyLift, Destroyer.cfg, ShipMissiles, Space (with the small draft textures, 7 VAB craft), Talon (never run in a game), towns (in the DLL), carrier with deck gear, Nocturne, Sirocco.
Left out: Stratolifter 2 and Cutlass (no models yet). The saved Halberd was not replaced; the new one is "ELE Halberd Destroyer New Missiles".
10:40: MISTAKE in that install: the DLL (09:29) was older than Talon.cfg (09:37), ModuleELECrewView did not load, every wheel index on the Talon was one off (gear errors in the user's log). Repair ready: `bash worklist/fix_talon.sh` (DLL pair of 09:51, full satellite paint, newer Talon). Refuses while the user's game is open. NOT applied yet.
11:00: repair applied by the user, then installed again by reload-loaders with the DLL pair of 10:57 (lifter landing fix) and the Talon of the twin45 test. In KSP_Retooled now. Still no Strato, no Cutlass.
