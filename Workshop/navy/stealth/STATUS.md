# ELE Nocturne stealth destroyer: ONE part, 3378 t, 110 m
**Never flown in the game.** Everything here was checked by script or in Blender only. The one-part damage model is new code and the biggest risk.

Install: copy `mod/ELEStealthDestroyer` to GameData, `mod/Craft/*.craft` to Ships/SPH. Needs BDArmory + BDArmoryAvionics. FreeIva optional.

What she is: `ELE.StlShip` holds hull, bridge, mast radar, bow sonar, two 127 mm guns, two launchers (16 cells), hangar, boat bay, weapon manager and ship pilot.
Two more parts exist only when needed: `ELE.StlBoat` (made when the boat is launched, gone when recovered) and `ELE.StlWreck` (the lost half when she breaks). Missiles become real parts when made ready in a cell, two per launcher.

Damage (`src/OneHull.cs`): 12 compartments with holes, water, strength and fire; 11 systems (2 engine rooms, generators, steering, operations room, radar, sonar, 2 magazines, 2 guns). A system fails under 30 %. The crew pumps, plugs, fights fire, patches to 60 %. Magazines can blow up. A weak, flooded compartment breaks her: the half with the middle stays the ship. Right-click, "Damage board" shows it. `ShipDamage` leaves her alone (module name `ModuleELEOneHull`, public `Flooded`).

Checked: DLL compiles; models exist and lie at their sections; weight 3378 t against 3381 t of water; righting height 3.0 m; damage numbers with `dmg.py` (level ship, no trim or list).

Needs a game test, in this order:
1. loads as one part, floats level, drives, steers; both guns turn, unmask and fire on their own; doors and gate play the right clip
2. missiles from both magazines leave cells 1-16 through the right lid; weapon manager and pilot work from inside the ship part; radar and sonar
3. boat: made, slides out, comes back, crew moves over
4. damage: holes, list, sinking, fire, systems out, save and load while damaged
5. breaking: wreck part appears in place, no kick, both halves float or sink by themselves, wreck survives save and load
6. walking inside (FreeIva), hangar, KSP Retooled

BDArmory hitpoints of the one part follow hull strength and are refilled on every hit and twice a second while damaged (never under 40 %); one single hit above about 1 million points could still kill her at once. To test.

`src/OneHull.cs` is also compiled into ELEAmphib. KSP uses whichever loads first: install both mods from the same build (`build.sh` in each, stock and Retooled).

Known limits: she breaks only between the six sections; dents and torn plates come from the shared DynamicDamage; a broken-off gun or launcher stays in the lists of the weapon manager but cannot fire.
