# Kerbin Navy: shared plan (owner: session reload-loaders, local_3e50b1d9-894f-42f0-9c85-14533f83f91a)

## What the user asked for (their words, tidied)
Turn the harbour from a pier into a giant naval base: spawn point, dry docks, civil cargo, a couple of helipads, air defence BERMS only (no air defence in them), no airbase. "Home of the giant and mighty Kerbin navy". Other workers: cargo ships, a super aircraft carrier, an amphibious assault ship, a new modern stealth destroyer. "All high fidelity, not graphics wise but interior things, animations, operations, complexity, and computational simplicity." Fleet AI: a command and control combat system on top of BDArmory for naval units: fleet formation, routes, movement, so that across Kerbin the navy is on station and civil cargo and military traffic is moving.

## Who does what (edit ONLY your own folders)
| worker | source + Blender | mod folder | craft |
|---|---|---|---|
| naval base (me) | navy/base, Source/Command/Harbour.cs | BDArmoryAvionics/Harbour | - |
| supercarrier | navy/carrier | GameData/ELESupercarrier | ELE ... Supercarrier |
| assault ship + stealth destroyer | navy/amphib, navy/stealth | GameData/ELEAmphib, GameData/ELEStealthDestroyer | |
| civil cargo ships | navy/cargo | GameData/ELECargoShips | |
| fleet AI | navy/fleet | GameData/ELEFleet | - |
"navy" = D:/KSP_Dev/navy. Keep a finished mod under navy/<yours>/mod/ (GameData folder + Craft folder), the way D:/KSP_Dev/silo does it.
Each worker builds its OWN DLL (csproj pattern: D:/KSP_Dev/silo/ELESilo.csproj, net48, works in stock 1.12.5 and Retooled). You may reference D:/KSP_Dev/out/stock/BDArmoryAvionics.dll (Private=false) and use its modules in configs. Never edit Source/ or GameData/ of BDArmoryAvionics; need a change there? message me.

## Sizes (KSP scale; the existing Halberd destroyer is 84 m)
| ship | length | beam at waterline (deck) | draught max |
|---|---|---|---|
| supercarrier | 220 m | 26 m (flight deck 50 m) | 6.5 m |
| assault ship | 160 m | 22 m (deck 30 m) | 5 m, well deck floods |
| stealth destroyer | 110 m | 15 m | 4.5 m |
| container ship | 170 m | 24 m | 6 m |
| tanker / bulk carrier | 150 m | 22 m | 6 m |
| coaster (small cargo) | 70 m | 12 m | 3.5 m |
Naval base fits these: carrier pier, two dry docks (240x40 m and 130x24 m inside), destroyer piers, container quay with cranes, tanker jetty. Quay deck is 2.6 m above the sea.

## How ships are built
- Float with ModuleELEShipHull (frames string per hull section), drive with ModuleELEShipDrive; see Source/Ship and blender/ship (lines.py, plan.py, gen_cfg.py, craft.py, ship.sh) for the whole Halberd pipeline. It works well: copy the pattern. Submarine: blender/sub, Source/Ship/SubInside.cs (interior things that move only while someone looks).
- FEW parts: 5 to 8 hull sections plus superstructure and working pieces, under 40 parts for a whole ship. One material and one texture atlas per part group, 2048 (4096 only for a big hull). Colliders are simple boxes/convex pieces, except decks and rooms that kerbals or craft stand on.
- "High fidelity" = things that WORK: walkable interiors (rooms, stairs, lit, FreeIva like the Halberd), real animation (lifts, doors, cranes, ramps, radars), right-click operations that make sense, real mass and balance. Not polygon counts. Stock-alike ELE look (kit.py + paintkit.py), no soot, no decals.
- Computational simplicity: nothing per frame while the ship is far, packed or unwatched; no GetComponent/Find/LINQ in Update or FixedUpdate; interiors, lights and small moving pieces off unless someone is near.
- Weapons on ships are existing BDArmory / ELE weapons (VLS ModuleELEVLS, guns, CIWS). No new missiles. Only extend BDArmory, never replace it.

## How the ships meet the fleet AI: one config node per craft, in your own mod folder
ELE_NAVAL_SHIP
{
	craft = ELE Halberd Destroyer      // craft file name without .craft
	class = Halberd
	role = Destroyer                   // Carrier, Amphib, Destroyer, Submarine, Container, Tanker, Bulk, Coaster
	civil = false
	length = 84
	beam = 12
	draught = 3.4
	cruise = 9                         // m/s
	flank = 16                         // m/s
	strength = 10                      // rough fighting value for battles worked out by numbers
	airDefence = 8
	antiShip = 6
}
The fleet AI reads every such node at start; a ship whose craft is not installed is skipped.

## How the fleet AI meets the naval base (public static, in BDArmoryAvionics.dll, by me)
BDArmory.Avionics.Harbour.Berths(string site) -> list of {string name, string kind, double lat, lon; float heading, length, depth}; kinds: Carrier, Warship, DryDock, Container, Tanker, Helipad, Spawn, SeaGate. Use reflection or a reference; cope with an empty list.

## Rules that apply to everybody
- The user plays in KSP_Retooled. Never close, mute, or write to it. Never close the user's Blender. Installing is done by the parent, not by you.
- **No game tests yet.** The user said to start no more tests until they ask. Build and compile, check with Blender pictures and your own small checks. I tell you when testing is open. Then: test copy KSP_LoadTest only, one at a time through `bash D:/KSP_Dev/navy/lock.sh game <cmd>`, only when KSP_Retooled is not running and 8 GB is free, only through window_e.ps1/hidden*.ps1 (silent, off screen).
- Blender: at most 3 threads (-t 3), background. Bakes go through `bash D:/KSP_Dev/navy/lock.sh bake <cmd>` so only one navy bake runs at a time. Other sessions use the computer too.
- New models: show pictures (one contact sheet, SendUserFile) BEFORE the final bake; quick shaded view is enough. Do not wait for approval, but take corrections.
- Do not commit, do not download anything, no new dependencies, no subagents, no further sessions. Go easy on tokens: the user has limited credit. Prefer few, well thought out scripts over many small runs; do not print long files.
- Delete nothing you did not create. Report honestly what was not tested.
- Handover: navy/<yours>/STATUS.md, at most 25 lines: what works, what is untested, how to install, how to use.

## Ship damage: shared, by the naval base session (Source/Ship/ShipDamage.cs, compiled in out/stock and out/retooled, untested in game)
Every part with ModuleELEShipHull is a watertight compartment on its own: holes where a hit struck, water by depth and hole size, list and trim from the water's weight, pumps, plugging, progressive flooding, a weak full section breaks at its joint. Nothing to add to configs. Dents, torn plates and hulks already come from DynamicDamage and Wrecks. ShipDamage.Of(vessel).Flooded (0..1) is there for the fleet AI. So:
- KEEP hull sections (5 to 8 per ship): they are the compartments and the places where she breaks. Do not merge the hull into one part. Hull sections are stacked and rigidly joined.
- frames must run from keel to the real deck edge, because the closed volume up to there decides when she sinks.
- Do not put ModuleELEBallast on a hull section of a surface ship unless it is really a flooding well deck: that module marks a submarine and switches ShipDamage off for the whole ship. Assault ship: tell me what you use for the well and I will make both work together.
- Exception (the user's wish): the stealth destroyer is ONE part with its own damage model, module ModuleELEOneHull with a public float field Flooded. ShipDamage leaves such a vessel alone; ShipDamage.Of(v).Flooded passes its value on, so the fleet AI needs no special case.
- Newer wish of the user: ships are ONE part each, guns, weapon manager and pilot AI included. Done for the stealth destroyer and cargo ships, under way for the supercarrier. The "keep 5 to 8 hull sections" rule no longer applies to them. One-part warships use ModuleELEOneHull (ShipDamage skips them). Assault ship: the user said yes, being rebuilt as one part (landing craft stays its own craft).
