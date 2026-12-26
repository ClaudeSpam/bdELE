# ELECargoShips: civil cargo traffic. Built, compiles for stock and against the Retooled assemblies, file checks pass, NEVER run in the game.
**Changed by the user** (overrides the brief and PLAN.md): each ship is ONE part, not playable, no flooding model. Dents, damage, blown up, sinks, gone.
**Install** `mod/GameData/ELECargoShips` to GameData, `mod/Craft/*.craft` to Ships/SPH (the fleet AI looks for them there). Needs Harmony, ModuleManager, BDArmory, BDArmoryAvionics.
**Ships** container ship 170 m, oil tanker, bulk carrier and gas carrier 150 m, coaster 70 m. 21,000 to 46,000 triangles, 11 to 16 meshes, 12 to 17 convex colliders each. Two shared atlases, 123 MB in all.
**Also in it** the 15 t container for the flatbed trailer, the only part shown in the editor.
**Sailing** `ModuleELECivilHelm` is a BDModuleSurfaceAI that only stores the fleet's orders; `ModuleELECivilShip` floats, steers and sails. No command module, no buttons. Launched by hand she goes to deep water and sails off, turning away from shoals.
**Damage** BDArmory hitpoints (16,000 to 45,000), Avionics dents, one blast takes a third at most, smoke below 70 %. At zero the vessel is removed at once; a burnt shell with her dents lists, burns and sinks in 66 to 96 s, then deletes itself. The shell is only a picture, so it is never saved and goes with the scene.
**Not used on purpose** ModuleELEShipHull and ModuleELEShipDrive: ShipDamage must not attach here. No change to BDArmoryAvionics or the fleet AI needed.
**Checked without the game** models, textures, modules, config fields, craft files, weight against displacement; the control laws as numbers (steady, 158 s to 10 m/s, quarter turn 107 s, no overshoot).
**Needs a game test**
1. Fleet AI makes her, right waterline and heading, takes orders, lies still at a berth.
2. Real speed and turning; KSP's own water drag on a part this size; loading time and frame rate.
3. Damage: number of hits to sink each ship, dents on the hull, smoke, explosions, sinking, loss counted by the fleet.
4. No debris left after the sinking, after leaving to the space centre and after a reload.
5. Lamps at night, propeller, rudder and radar turning; Retooled.
**Known limits** the sinking shell has no collision. No wake or foam. Hitpoints are a guess until tested. Without orders she avoids shoals but not other ships.
**Rebuild** `finish.sh` (paint, models, check, pictures), `cfg.py`, `craft.py`, `src/`. `old/` holds the earlier multi-part version.
