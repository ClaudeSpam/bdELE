# run_all.sh [air|ground]: every queued check, silent and off screen, in two of my own game copies at the same time. Never while the user's game runs.
main() {
export PLAY=1
cd /d/KSP_Dev; powershell -NoProfile -c "if(Get-Process KSP_x64 -ea 0 | ? { -not \$_.Path -or \$_.Path -like 'D:\KSP_Dev\KSP_Retooled\*' }){exit 1}" || { echo "your game is open: no tests started"; exit 3; }
S=bdELE/BDArmoryAvionics; P="ShardJet Kestrel Shard Tank HeavyTank Gunship Apron HeavyLift Loaders Airlifter"; mkdir -p testqueue/out testqueue/crafts; cp "$S/Ships/SPH/"ELE\ {Shard,Kestrel,Bulwark,Warhaul\ Battle,Wraith}*.craft testqueue/crafts/ 2>/dev/null; cp $S/Ships/SPH/ELE\ {Aircraft\ Tug,Airport*,Atlas*,Stratohaul}.craft blender/loaders/crafts/ELE\ {Missile,Bomb}\ Pallet.craft testqueue/crafts/
air() {
 bash airtest/fly.sh q0 1500 "heli|ELE Atlas Heavy-Lift Helicopter;tug|ELE Aircraft Tug;firetruck|ELE Airport Fire Truck;traffic|ELE Shard" "$P" testqueue/crafts > testqueue/out/air0.txt 2>&1
 bash airtest/fly.sh q1 900 "one|ELE Shard;one|ELE Shard Armed;one|ELE Kestrel;one|ELE Kestrel Armed;sight|ELE Bulwark Heavy Tank;sight|ELE Warhaul Battle Tank;sight|ELE Wraith Attack Helicopter" "$P" testqueue/crafts > testqueue/out/air1.txt 2>&1
 bash airtest/fly.sh q2 1500 "trip|ELE Shard;trip|ELE Kestrel;ai|ELE Shard;ai|ELE Kestrel" "$P" testqueue/crafts > testqueue/out/air2.txt 2>&1
 bash airtest/fly.sh q4 1700 "plancap|ELE Shard;planroute|ELE Kestrel;planhold|ELE Shard" "$P" testqueue/crafts > testqueue/out/air4.txt 2>&1
 bash airtest/fly.sh q3 900 "bay|ELE Shard Armed;bay|ELE Kestrel Armed;eject|ELE Shard;eject|ELE Kestrel" "$P" testqueue/crafts > testqueue/out/air3.txt 2>&1; }
ground() { G=KSP_LoadStock; T=$G/GameData/BDArmoryAvionics
 for d in Parts Spaces; do for n in ShardJet Kestrel; do [ -d $S/GameData/BDArmoryAvionics/$d/$n ] && mkdir -p $T/$d/$n && cp -u $S/GameData/BDArmoryAvionics/$d/$n/* $T/$d/$n/; done; done; cp $S/GameData/BDArmoryAvionics/Patches/ELE_{ShardJet,Kestrel}.cfg $T/Patches/; cp testqueue/crafts/*.craft $G/Ships/SPH/
 for c in "ELE Shard" "ELE Kestrel"; do printf "$c" > $G/fueltarget.txt; G=$G bash loadtest/run.sh fuel 420 > "testqueue/out/fuel_$c.txt" 2>&1; done
 printf "ELE Kestrel" > $G/fueltarget.txt; G=$G bash loadtest/run.sh danger 480 > testqueue/out/danger.txt 2>&1; for c in "ELE Shard Armed" "ELE Kestrel Armed"; do printf "$c" > $G/fueltarget.txt; G=$G bash loadtest/run.sh crew 420 > "testqueue/out/crew_$c.txt" 2>&1; done; }
[ "$1" != ground ] && bash testqueue/room.sh 1 8 && air & [ "$1" != air ] && { sleep 60; bash testqueue/room.sh 2 9 && ground; } & wait
echo "== failed"; grep -hE "CHECK .*FAIL|xception|EXCEPTION" testqueue/out/*.txt | sort | uniq -c | cut -c1-200; echo "== passed: $(cat testqueue/out/*.txt | grep -c 'CHECK .*PASS')"
}
main "$@"; exit
