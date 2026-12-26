# Two fighters: ELE Talon (twin45) and ELE Cutlass (swept)

State: built, painted, exported, configured. The mod and the tests compile. NOTHING here has been run in the game yet.

## What is there
- ELE Talon (`ELE_Talon`): two-seat twin-engine 4.5 generation fighter, 9.6 t + 4.5 t fuel, 130/220 kN per engine, 11 stations. 51 954 triangles.
- ELE Cutlass (`ELE_Cutlass`): one-seat, one-engine swept-wing fighter, 6.4 t + 3.2 t fuel, 79/129 kN, 7 stations. 36 884 triangles.
- Both are one part with gear, flaps, slats, tailplanes, rudders, swivelling nozzles, tanker port, ground fuel cap, AI pilot, weapon manager, radar, IRST, targeting camera, gun, jammer, flares and chaff. Radar, IRST and gun are copied from BDArmory's own parts by patch; no new weapons.
- Craft: `ELE Talon`, `ELE Talon Armed` (2 AIM-9, 4 AIM-120), `ELE Cutlass`, `ELE Cutlass Armed` (4 AIM-9, 2 AIM-120).
- Action groups: 1 canopy, 2 afterburner, 3 nose (Talon only), 4 flaps and slats.

## Asked for by the user on 26 Dec
- Noses 0.65 m shorter and pointed, on both.
- Canopies see-through from outside, with the seated crew visible, on both. New module `ModuleELECrewView`: tints the panes and shows one figure per taken seat (same figure as the Shard).
- Talon is now a two-seater: longer canopy, second seat, second panel with three screens, tanker port moved 0.34 m aft.
- Talon nose swings aside (112 degrees) and shows a flat AESA array. It shuts by itself above 15 m/s.

## Copy into the game (from bdELE/BDArmoryAvionics)
- `GameData/BDArmoryAvionics/Parts/Talon`, `Parts/Cutlass`, `Spaces/Talon`, `Spaces/Cutlass`
- `GameData/BDArmoryAvionics/Patches/ELE_Talon.cfg`, `ELE_Cutlass.cfg`
- the four craft files in `Ships/SPH`
- the rebuilt `BDArmoryAvionics.dll` (needed for the glass and the crew)

## Test tags
`twin45` and `swept` (swept starts 240 s later). They check stations, gun, fuel cap, port, crew, glass, crew figures, nose opening, then take-off, climb, cruise, landing and taxi. Pictures: `warm/run/<tag>_glass.png` and `twin45_radar.png`.

## Shared files changed
- `warm/tests/Stage.cs`: two lanes added (backup `worklist/Stage_before_fighters.cs.bak`).
- New: `warm/tests/Fighters.cs`, `Source/Airlifter/ModuleELECrewView.cs`. No other shared mod file was changed.

## Not known until the test
- Flight, landing, gear behaviour, missile fit on the stations, fuel and loader trucks at the new caps and stations.
- How the crew sits (hands, helmet against the glass), above all in the back seat, and how strong the tint looks.
- Whether the screens in the back seat work beside the front ones.

## Known limits
- No ladder climb and no ejection seat like the Shard's; the crew leaves by the normal KSP exit.
- The back seat's switches are for looks; the working ones are in front.
- In cockpit view the head-up display is only a frame (KSP's shader cannot show glass there).
- Cutlass main wheels are smaller than in the grey shape (0.29 instead of 0.33 m) so that they fit inside.

Sources: `blender/twin45`, `blender/swept`, shared tools `blender/jets`. The one-seat Talon's scripts are kept in `blender/twin45/single_seat`.
