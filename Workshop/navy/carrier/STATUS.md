# ELE Colossus supercarrier: status (25 Dec 2026). RUNS IN THE GAME (26 Dec): items 1 to 5 below pass, plus speed 15.9 m/s and turning. DECK GEAR added after that run: not yet tried in the game (test tag `carrier`).
Built: 220 m, 25,750 t, ONE part (`ELE_CarShip`) with hull, deck, island, 3 own Warden CIWS, 16 missile cells, radar, weapon manager and ship AI inside. A lost bow or stern becomes `ELE_CarWreck`.
Rebuild: `bake.sh hull|deck|island|arms`, `gear.py` + `paint.py gear` (via lock.sh), then `finish.sh`; `simcheck.py` runs lift, catapult and crew rules offline. The 31-part scripts are kept in `out/*_31parts.*`.
Checked by script: plugin compiles; weight equals displaced water at 6.5 m, level, no list, righting height 3.4 m; sections add up; config fields and model nodes match the plugin; .mu files read to the end.
**Install (parent):** delete any older `GameData/ELESupercarrier`, copy `mod/GameData/ELESupercarrier` into GameData and `mod/Craft/*.craft` into Ships/SPH. Needs BDArmory + BDArmoryAvionics. FreeIva optional.
**Use:** launch from the SPH; she moves herself to deep water. Throttle, A/D, B = astern. Right-click the ship: lifts, catapults, wires, crew, chains, missiles. Doors: Custom06/07. Before saving or leaving: "Chain down all craft".
**Deck gear (26 Dec):** `src/DeckGear.cs`, places in `plan.py`. Tractor tows a parked jet to a catapult or lift, crash crane drops wrecks over the stern, fire truck hoses the ship's own fires, trolley and starting cart come to a jet being serviced; walkways, nets and rafts on the deck edge. `routecheck.py` checks every route.
**Missiles:** shapes in the cells, no parts. With weapons armed or guard mode on, one missile per launcher is made real in its cell (BDArmory can only aim a real one); the next follows after each shot. 20 s after standing down it turns back into stock.
## Needs a game test, most risky first
1. The one-part ship loads, spawns, reaches the water and floats level at 6.5 m.
2. Making a missile real in a cell on a moving ship, launch through the lid, no hit on the deck; stock count after save and load.
3. Parked craft stay put under way, in turns and on lifts; no shaking or explosions from the joints. Time warp, save and load with chains on.
4. Catapults: hold, tension, launch, no nose-over. Wires stop a jet inside 50 m.
5. Deck crew: seen only in pictures so far; signals, walking to craft, jersey colours, frame rate.
6. CIWS: turning, barrel spin, shooting down missiles, not hitting own deck. Muzzle fire added, not seen in the game yet.
7. Kerbals walk, climb and jump while she moves (patch on KerbalEVA). Refuel and rearm. Interior, seats, hatches (FreeIva), lamps, doors.
8. Damage: flooding per section, systems out of action, breaking up, patch on the shared ShipDamage.
9. Speed (planned 16 m/s), steering, ship AI, radar.
## Known limits
Crew and deck machines walk and drive round parked craft, but have no colliders, so a taxiing jet can pass through them. Craft on deck count as "flying" for KSP. The nuclear drive uses no fuel. About 265 MB of textures.
26 Dec: plugin builds with `build.sh`. m.light needs a colour of FOUR numbers; three makes the game nest every later node inside the lamp.
