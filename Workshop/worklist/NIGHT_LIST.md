# Night list, 26 Dec 2026 (the user's own order; status after each line)

Rules: realism of behaviour, economical, short plain notes, no soot, no story. Do not remake BDArmory. LR-240 guidance and flight path stay alone.
Models: closed skin, cut parts out of it, one part, all built in, grey first. The user must say yes to grey shapes before paint: overnight models stop at grey with pictures ready.
Tests: `warm/warm.sh` (new build) or `warm/go.sh` (tests only), everything side by side, muted, hidden. Never close the user's game or install while it runs. Install only tested work, backup first.

## A. Reported from play
- [~] A1 (cause found, fix built, being tested) Wreck pieces hang in the air: gravity must work on them (also after leaving the wreck / switching craft / no weapon manager left)
- [ ] A2 Vessel Mover said "need to be landed" after own craft died (check: active craft is a wreck piece)
- [ ] A3 Troop command makes no sense: guiding six men needs a close, direct RTS control, not a planet-wide C2 window

## B. The list
- [~] B1 New loading screen: a radar site or similar, not the Mun // game takes the new picture (log line seen); not installed yet
- [~] B2 Infantry controls like an RTS: more options, modes of fighting // all field view checks PASS; not installed yet
- [~] B3 Paratroops: jump out of a plane. Cargo from planes: air drop option, parachute comes with it by itself, opens around 300 ft radar altitude, about .04 pressure, or simpler // PASS: 24 paratroops land alive and gather in 41 s, pallet lands whole, tank drops from 420 m at 6 m/s; not installed yet
- [~] B4 Shard and Kestrel landing gear // FIXED: both jets stand on 3 wheels, fold, drop and roll straight; last check on braking; not installed yet
- [~] B5 Navy's "Kestrel" missiles replaced by two better ones: one for hypersonics and high altitude, one mid range (50 km) for planes // two grey shapes made for the same launch cells: Zenith (two stage, high altitude) and Pike (slim, 50 km, planes); blender/shipmsl; WAITS for a yes, then they fly with the existing BDArmory missile behaviour
- [~] B6 Detailed Atlas helicopter // detailed grey built on the flying Atlas, same sizes and hinges (blender/atlas2); WAITS for a yes before paint and export
- [~] B7 Detailed swept wing fighter // grey shape done (blender/swept), picture sent; WAITS for a yes before cockpit, paint and export
- [~] B8 Carrier fleshed out: model, animations, systems; the crown of the navy // works in the game: lifts with a jet aboard, catapult, wires, crew, full-speed turn with a jet parked, missile cells. Deck gear in grey (blender/deckgear) WAITS for a yes; deck lines smoothed
- [~] B9 Ground AI: taxi and ATC for the new bases // aircraft side PASS: four jets ordered off at once queue, hold short and leave one by one (59, 106, 157, 207 s), never two rolling, 17 m apart at the closest; waiting jets no longer creep. Bases beyond the space centre still to do
- [!] B10 Get and use the Kerbal civilization project (mod) // looked at KCP 1.1.1 (KerbalMissile, Apache-2.0, 99 KB): it draws real Earth cities from street maps for the Sol system; Kerbin is only a planned feature. NOT installed. Needs a choice: wait for it, or our own towns on Kerbin with Kerbal Konstructs, which is already installed
- [ ] B11 New airbases and airports placed to fit that mod
- [~] B12 States, factions, borders and territories of Kerbin // works in the game: 12 countries, borders on the traffic map and planet, note when crossing, border moves with a captured base; picture sent; neutral names are placeholders; not installed yet
- [~] B13 (cause found, fix built, being tested) Rocket truck (MLRS) animation shooting under // FIXED: rounds fly whole and hit: 49 m off at 5 km, 12 m at 11 km, 20 m at 16 km (was 200 to 500 m); not installed yet
- [~] B14 Fire computer for the artillery // PASS: howitzer 8 m off at 2 km, rockets under 1% of range; not installed yet
- [~] B15 Radars: launches over the network, active missiles that behave as active, not all like semi-active // launching over the network PASS: a launcher with its radar off gets the picture of a teammate and never transmits, loses it when the teammate switches off. The active missile part is left for the user
- [~] B16 4.5 generation twin engine multirole aircraft, the conventional backbone // grey shape done (blender/twin45), picture sent; WAITS for a yes before cockpit, paint and export

## C. Ideas for brainstorming (none built without the user's yes)
War that runs itself
- [ ] C1 Supply: bases hold fuel, ammo and spares; convoys, ships and cargo planes refill them; cut the road and the base runs dry
- [ ] C2 Capture: troops take a base or town, its flag and the border change, its hangar becomes yours
- [ ] C3 Campaign: factions plan their own raids, patrols and landings; you join wherever you like
- [ ] C4 Wear and losses: planes lost stay lost, factories replace them slowly
Fog of war
- [ ] C5 You only see what a radar, drone, satellite or soldier sees; scouts and recon planes matter
- [ ] C6 Jammers and decoys, radar crews that switch off when hunted
- [ ] C7 Recon satellites: real KSP orbits decide when you can look at a place
Missing units
- [ ] C8 Radar plane (AWACS) that feeds the network, joins B15
- [ ] C9 Recon drone and drone operator in the squad
- [ ] C10 Mortar team, portable air defence team, sniper pair
- [ ] C11 Landing craft and a landing ship, so the navy can put troops ashore
- [ ] C12 Combat rescue: ejected pilots must be fetched, by friend or enemy
Feel
- [ ] C13 Radio chatter from pilots, tower and squads
- [ ] C14 Night fighting: flares, night vision, lit bases
- [ ] C15 After-battle replay map
- [ ] C16 Weather that grounds planes and blinds sensors

Space, electronic and cyber (user asked for these to be thought through, 26 Dec; not yet a yes to build)
- [ ] D1 Satellites with jobs: picture, radar, missile warning, navigation, relay; real orbits, real gaps between passes
- [ ] D2 Navigation satellites feed GPS weapons; lose them and those weapons get less accurate
- [ ] D3 Hunting satellites: ground launched and orbital interceptors, inspectors that sneak up, debris that stays and threatens your own
- [ ] D4 Launch sites, tracking stations and dishes are war targets
- [ ] E1 Jamming with a price: noise hides you but shows where you are; burn-through when close
- [ ] E2 Electronic attack plane or pod, and a jammer truck
- [ ] E3 Listening: passive receivers find radars and radios by bearing, two of them give a position
- [ ] E4 Radar crews that blink, move and use decoy emitters
- [ ] E5 Link jamming: units cut off fight on their own and keep the last picture
- [ ] F1 Cyber as a slow game of access: agents or operators work into an enemy network over days, then use it once
- [ ] F2 Effects: false tracks, late warnings, blind radar for a minute, wrong supply orders, leaked patrol plans
- [ ] F3 Defence: separate networks, watch officers, resets that cost time
- [ ] X1 One network underneath: every sensor, link and launcher is a node with a real path (radio, cable, satellite); all three kinds of war attack that same network

## G. Added by the user 26 Dec, paper design first (yes to build)
- [~] G1 Common satellite lifter: puts satellites into orbit, comes back and lands itself on the pad // grey shape done (blender/lifter), picture sent; WAITS for a yes; landing computer comes after
- [~] G2 Several satellite types, modelled and working (joins D1 to D3) // six grey shapes done (blender/sats): Eye, Radar, Relay, Nav, Watch, Scout; open and folded, all fit the lifter bay; WAITS for a yes, making them work comes after
- [ ] G3 Stratolifter 2: (three front decks: 1 cockpit with command and control room behind, 2 passenger seats and lounge, 3 suggested: crew rest, galley, medical, crane and gun operators over the hold) 2 to 4 times Stratolaunch size, internal roof crane that fetches pallets and stacks them anywhere in the hold, Mach 1 to 2, vertical take-off, rough runways, own defence systems, carries lots of combat kerbals, a tank company or an air defence battery. Reference pictures: four-fan gunship, blended body with podded engines, big delta shuttle
- [~] **G3a Complete, well detailed Stratolifter 2** (asked 26 Dec): from blender/strato2 block model, same dimensions, inside and out: hull panels, fans with doors, engines, gear, ramp, hold with cranes, three front decks. Stop at detailed grey with pictures, paint only after a yes // grey model done inside and out, sent as pictures and .blend; WAITS for a yes on the shape before paint and export
- [ ] G3b Stratolifter 2 options, user may strike any: kneeling gear, side doors and mass drops, refuelling both ways, forward repair and rearm bay, Remora drone bay, automatic missile warning, jammer and towed decoys, armour at cockpit and fans, landing after a fan loss
- [x] G4 Paper design in HTML of both, waiting for the user's yes on the shapes: worklist/design/lift-systems.html

## Log
- 01:35 Stratolifter 2 detailed grey done: one closed skin, 4 lift fans with shutters, 8 engines, 96 wheels, ramp, 4 turrets, cockpit, command room, 72 seats and lounge, crew deck with gallery window, hold with 2 cranes. Source blender/strato2 (v.sh builds and renders)
- 02:00 Wheels of one-piece jets. Unity only senses ground when the wheel's upright runs along its rigidbody's own Y axis; the jet's body lies along another. Each wheel now has a hidden hub with its own small body (ManyWheels.cs, WheelHub).
- 02:00 Rockets: nose lag of the real rocket added to the sums; straight ahead needs 11.5 degrees to clear the cab, to the side 4.
- 02:10 Rockets: BDArmory gives every rocket up to 1.5 degrees random push from a launcher setting that no config can reach; set in code. Nose rate fitted to a clean flight (0.0037).
- 02:30 Rockets: my sum burned the motor one game step too long (6.6 m/s); corrected, end speed now equals the recorded flight. Under test with the radar sharing check.
- 02:45 Long rocket errors: burn of 1.90 s is exactly 95 game steps, BDArmory sometimes made it 94; 1.91 s is always 95. Barrel now settles before firing.
- 02:50 Found: carrier, assault ship and stealth destroyer shared two module names, so KSP ran the wrong code for lifts and hull damage. Assault ship modules renamed.
- 03:10 Carrier: all three lifts work, a jet stands on deck without drifting, the catapult hooks up. Vessel Mover style moves keep one-piece wheels in place (Kestrel, Outrider). Squad suppressing fire and the airfield queue PASS.
- 03:15 Carrier PASS in full: lifts, jet stands, catapult (66 m/s over the bow), flies away, wire stops it. Wide round PASS: rockets, howitzer at 9 km, radar sharing, airdrops, both assault ship and stealth destroyer afloat and under way, wheels on all jets.
- 03:15 INSTALLED in the play copy (testqueue/install_night.sh). Backup old_retooled_20261226_031332, undo: testqueue/undo_night.sh. Play copy itself not started yet since the install.
- Open, low: a jet's engine logs an error when switched on in the instant it appears (old, flies fine). One flat howitzer shell scatters up to ~80 m at 2 km (gun spread 0.06 degrees), so the old 25 m limit was wrong; limit is now 4% for flat shots, not re-run.
- Not seen by eye yet: borders on the map window and on the globe.
- NEXT for the loop: G2 satellite types in grey, then look at the borders. Waiting on the user: B10/B11 towns, yes or no on the grey shapes.
- 03:35 Six satellites in grey, on the Desktop. Borders seen by eye: good in the traffic window and on the globe. Fixed overlapping Air/Sea and Civil/Military switches and the sideways scroll; installed.
- NEXT for the loop: B8 carrier detail. Everything else waits on the user.
- 04:00 Carrier: the radar aerial floated 40 m above the tower and the tower hatches and lamps were out of place (lamp colours written with 3 numbers instead of 4 in navy/carrier/export.py); fixed. Lifts now slide an off-centre craft clear of the edges and refuse one that is too big. Aerial narrowed so it clears the mast. Tested and installed.
- 04:00 Deck gear in grey on the Desktop: tractor, fire truck, crash crane, weapons trolley, starting cart, deck edge.
- NEXT for the loop: sharpen the carrier's deck markings (needs a repaint of approved paint, no new look). Everything else waits on the user.
- 04:15 Deck paint was never blurry: the test photo camera is not counted by texture streaming, so it saw a texture 8 times smaller. Use the game's own camera for close looks (lane look-car, real1/real2). Slanted deck lines had stair-stepped edges; repainted smooth, same look, installed.
- NEXT for the loop, open faults that need no choice: squad anti-tank gunner misses too often; jets do not refuel and rearm by themselves after a patrol; Freighters drift out of formation. The rest waits on the user.
- 04:35 Jets between patrols: the loader truck drove into the wing and shoved the jet, so both trucks thought it had left and turned back empty. Trucks now only use a place with a clear lane, back out the way they came, and ignore a short wobble. A jet on a repeating patrol no longer leaves without fuel or weapons; it says what it waits for and stops after 15 minutes. Tested: Shard ready in 165 s and Kestrel in 58 s (12 % fuel to full, missiles hung again), both leave by themselves, trucks never touch them. Installed; old DLLs in worklist/avionics_before_cycle.
- NEXT for the loop: squad anti-tank gunner misses too often; Freighters drift out of formation. The rest waits on the user.
- 05:20 Freighter formation: it was collisions, not drift. The Spacing setting (2 m in the user's game) put 38 m wide aircraft inside each other. Spacing now never goes below what the wings need; fighters keep the chosen distance. Slider shows "auto" at 0. Three Freighters fly level, turn, climb and descend without touching, 1 to 8 m off in level flight and turns; they lag 100 to 170 m when the leader speeds up by 50 m/s (heavy, normal). Installed; old DLLs in worklist/avionics_before_gap. Test tags form-lead, form-one, form-two.
- NEXT for the loop: squad anti-tank gunner misses too often. Then everything waits on the user.
- Squad anti-tank gunner: BDArmory picks a weapon once; if he was walking at that moment our code said "not usable" and the squad stayed silent for the whole fight. The weapon now stays on offer and he only holds the shot while moving. He settles and faces the target first (the first rocket used to blow up at the muzzle), and opens fire within 350 m instead of 500 (half missed at 450 m). Tested at 200 and 300 m, 3 squads: 18 fired, 15 ended within 9 m of the tank's centre, 2 still flying at the end. Installed; old files in worklist/avionics_before_at. Test tags at-200, at-300, at-301 (never together with other squads, they shoot each other).
- NEXT for the loop: NOTHING OPEN. Everything left waits on the user (grey shapes yes/no, own towns or wait for the civilization mod). Do no filler work.

## 26 Dec morning, the user's answer: YES TO EVERYTHING
- All grey shapes approved: paint, export, put in the game, test, install. Stratolifter 2, twin-engine multirole, swept-wing fighter, Atlas helicopter, satellite lifter, six satellites, Zenith and Pike, carrier deck gear.
- Stratolifter 2: ALL G3b options too (kneeling gear, side doors and mass drops, refuelling both ways, repair and rearm bay, drone bay, missile warning with jammer and decoys, armour, landing after a fan loss).
- Towns: our own, on Kerbin, persistent, grown from a seed so no building is made by hand. They must be part of the terrain (static scenery, never vessels or parts) and light on memory and frame rate.
- New airbases near the towns.
- ORDER: towns, Stratolifter 2, fighters, Atlas, space, navy, airbases, one big test, install (never over a running game).
