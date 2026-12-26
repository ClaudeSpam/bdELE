# Carrier with deck gear: built, NOT yet run in the game (26 Dec)
**Copy:** delete `GameData/ELESupercarrier`, then copy `navy/carrier/mod/GameData/ELESupercarrier` into GameData. The craft file `navy/carrier/mod/Craft/*.craft` keeps its name (still one part).
**Test:** ask for tag `carrier`. It runs two ships side by side: `carrier-kestrel` and `carrier-shard`. Expect several minutes; every step has its own time limit.
Each checks: 5 machines and edge gear present, lift refuses a jet that is too big (also reads the message), lift down and up, carts come to the jet, tractor tows it to catapult 1, launch, wire landing. Shard ship then lets the crane drop a crate over the stern; Kestrel ship lights a fire for the fire truck. Pictures: `carrier-*_park, _crane, _edge, _lift, _carts, _tow, _away, _wire, _hoist, _hose`.
"Too big" is proved by making the lift's opening 1 m narrower than the jet for a moment, then the real opening is used. The lift code is unchanged.
## Works by script only
Plugin builds for stock and Retooled, test compiles, configs match the plugin, all models read to the end, every drive and tow route on an empty deck exists, weight and balance unchanged.
## New
- Deck gear painted from the approved shapes (one texture, `CarGear`): tractor, crash crane, fire truck, weapons trolley, starting cart, 14 deck edge pieces. No weight, no colliders.
- Menu "Deck gear" on the ship: choose craft, choose place, tow, let go, clear wrecks. Fire truck and carts work by themselves.
- Crew walks round parked craft. CIWS have muzzle fire (reads BDArmory's guns, changes nothing in them).
## Not finished or not known
- Never run in the game: all of the above. Most risky: towing (turning on the spot against the tyres) and the crane holding a wreck on a moving ship.
- The machines have no colliders. A jet that taxis itself can drive through them.
- The crane takes wrecks up to 40 t. The fire truck fights the ship's own fires, not burning jets.
- Still open from STATUS.md: 6 CIWS shooting down missiles, 7 kerbals on deck, interior, seats, hatches, doors, 8 damage and breaking up, 9 ship AI and radar.
## Files changed
In `navy/carrier`: new `src/DeckGear.cs`, `gear.py`, `gear.json`, `col_gear.json`, `routecheck.py`; edited `src/Machinery.cs` (lift gives its middle, catapult shows its deflector, crew waits up to 25 s for its carts when watched), `src/CarrierHull.cs` (fire can be read and hosed), `src/DeckHands.cs`, csproj, `plan.py`, `paint.py`, `export.py`, `gen_cfg.py`, `check_cfg.py`, `finish.sh`, `look.py`, `sheet.py`. Backup: `out/before_gear`.
In `warm/tests`: new `Carrier.cs`. **Existing file touched:** `Stage.cs` (two lanes added; `Make` now sets "ELE Shard Armed" down the same way as the Kestrel). Backup in `navy/carrier/out/before_gear/Stage.cs`.
Repainting the gear needs a new bake (`gear.py`, about 11 minutes): I deleted its 500 MB map file.
Nothing in the shared BDArmoryAvionics mod was changed.

## Joint test by the main session, 26 Dec 09:00 (full log: worklist/round_carrier.txt)
Kestrel ship: everything PASS (gear, lift, carts, tow, catapult, wire, fire truck, level). To fix:
1. Shard ship: the tractor says 'Fetching ELE Shard Armed' at 420 s and had not brought it to the catapult by 686 s.
2. "Too big" check fails on both ships: the jet correctly stays up, but the test sees no message ("stayed True, said so False").
