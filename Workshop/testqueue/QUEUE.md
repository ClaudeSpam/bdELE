# Test queue
Run all: `bash D:/KSP_Dev/testqueue/run_all.sh` with the game closed (about 70 min, two silent copies at once).

| # | What was built | Checked by |
|---|---|---|
| 1 | Shard and Kestrel as one part: weight, three wheels, flaps, roll, pitch, gear, AI, weapon manager, radar, camera | `one` |
| 2 | Bay rails: doors first, slide out, missile rides along, come back | `one` (Armed craft) |
| 3 | Radar lid (Shard), canopy, ladder, tanker port, fuel flap | `one` |
| 4 | Sight fix: heavy tank, battle tank, gunship body and mast | `sight` |
| 5 | Take-off, cruise, landing with the smart pilot and with BDArmory's AI | `trip`, `ai` |
| 6 | Firing from the extended rails, ejecting | `bay`, `eject` |
| 7 | Fuel truck to both one-piece planes | `fuel` |
| 8 | Crew brains: cover, hurt, first aid, taking over, finishing the job | `danger` |
| 9 | Loader truck and its crew empty and refill the bay rails of both planes | `crew` |
| 10 | Missions: patrol area, route, wait here; taxi, hold short, parking, turnaround | `plancap`, `planroute`, `planhold` |

## By hand, or a job still to be written
- Tanker refuelling in the air: hull must not trigger the port by itself.
- Climbing out over the skin (Shard), refuel switch in the cockpit, two planes in formation.
- Crash of 25 Dec 14:02 (SPH to flight after 3 hours): cause unknown. Lead: PhysicsRangeExtender callbacks left behind.
- Navy ships (built by another session, not in the play build).
- Airport to airport (needs two loaded airfields), two planes nose to nose on a taxiway, departure queue.
- Kerbal Konstructs buildings (`WarBase/Konstructs.cfg`, `konstructs/mod`): place each, fuel truck fills at the depot, silo doors, missile spawns on the silo table, second silo.
- Live traffic: map in space centre, tracking station and flight; ship list from ELEFleet; a flight becomes real inside the spawn range, flies on, goes back to numbers with the same course; follow me / land / go on; silent flight; intercept with the own pilot; lost plane in the news; save and load with a real one. Cost per second with 54 flights.
- AirTraffic.cfg goes to GameData/BDArmoryAvionics (add to install_new.sh once passed).
- After the models are baked: hold (load, two stacks, straps, unload, fly with cargo), sling (4-16 t, save and load), tug (Kestrel to Meridian size, push back, bring to stand).
- New vehicles (parts Apron, HeavyLift): do they load without errors in both versions; stand still on their wheels; drive.
- Atlas helicopter: starts, hovers, flies, lands with 0, 16 and 32 t; rotor and fan turn the right way; rotor strike; ramp closes flush; two M stacks load and are tied down; fly with them; unload; sling 16 t; save and load; door guns shoot at a target and do not hit the hull; gunners stand behind their guns; AI goes where it is sent and does not hunt.
- Tug: Kestrel, Meridian and Airlifter nose wheels; push back; bring to stand; let go without a jump.
- Fire truck: set a part on fire, both guns hit it and it goes out; boom goes up before it turns; answer an alarm 500 m away; water filled up again.
