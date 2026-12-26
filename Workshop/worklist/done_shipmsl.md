# Ship missiles Zenith and Pike: built and in every ship, NOT yet run in the game (26 Dec)
**Test:** tag `shipmsl` (four ships side by side: `shipmsl-nocturne`, `-colossus`, `-sirocco`, `-halberd`). It checks parts, paint, place in the cell, launch and reload from stock, and takes pictures. No target is given, so hitting is not tested.
**Copy (all together, the ships name the new parts):**
- shared mod `bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/ShipMissiles` (new) and `Parts/Destroyer/Destroyer.cfg`
- `navy/stealth/mod/ELEStealthDestroyer`, `navy/amphib/mod/ELEAmphib`, `navy/carrier/mod/GameData/ELESupercarrier`
- `bdELE/BDArmoryAvionics/Ships/SPH/ELE Halberd Destroyer.craft` into the game's Ships/SPH. warm.sh does not copy craft files; an old Halberd there fails "no old Kestrel aboard".

**What is aboard:** Nocturne: Zenith forward, Longbow cruise aft. Sirocco and Colossus: Zenith forward, Pike aft. Halberd: 4 Zenith, 8 Pike, 12 Longbow. In the editor, Nocturne and Sirocco can choose Zenith, Pike or Longbow. The submarines only carry the Longbow, unchanged.
**Checked outside the game:** both .mu files read correctly; Zenith 9,676 and Pike 7,954 triangles, one shared 1024 sheet, no soot. Module blocks are identical to the Kestrel's apart from the short name. Craft checks good for Nocturne and Sirocco. DLLs built for stock and Retooled.
**Good to know**
- Both missiles fly exactly like the Kestrel (40 km). The high-altitude role and the 50 km range are NOT there, as the job said to keep the behaviour.
- Zenith is exported 2 % slimmer: her fins were 63 cm across the 62 cm cells.
- Old Kestrel `ELE_ShipSAM` stays loadable: `TechHidden`, no BDArmory category, "(old)" in its title. It can still be picked in the munition crate list. Nocturne and Sirocco magazines saved with it switch to Zenith.
- Halberd is still the 49-part ship. Her cells hold real parts, so there is no reload from stock to test on her.

**Existing files changed:** Destroyer.cfg; stealth and amphib `gen_cfg.py`, `src/Magazine.cs`, ship cfg, DLL (craft files written again by craft.py); carrier `gen_cfg.py` and Supercarrier.cfg (no carrier code); `blender/ship/craft.py`; both Halberd craft files; `warm/tests/Stage.cs` (four lanes). New: `warm/tests/Shipmsl.cs`, `Parts/ShipMissiles/*`, `blender/shipmsl/*_game.py`, `swap.py`. Old copies: `blender/shipmsl/backup`.
