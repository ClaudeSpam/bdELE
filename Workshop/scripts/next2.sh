cd /d/KSP_Dev; K=KSP_Stock2
for i in $(seq 200); do grep -q 'rt kc7' $K/eletest_out.txt && break; sleep 2; done; sleep 12
cp $K/eletest_out.txt $K/round_a.txt; cp eletest/out/ELETest.dll $K/GameData/ELETest/; cp -r bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/. $K/GameData/BDArmoryAvionics/; rm -f $K/eletest_out.txt
printf 'ELE Warhaul Air Defence' > $K/eletest_craft.txt; printf 'wait 1\nroll\nnext ELE Warhaul Air Defence\nwait 1\nhill ELE Warhaul Air Defence\nnext ELE Warhaul Air Defence\nwait 1\nguard -2500 40\nnext ELE Warhaul Air Defence\nwait 1\nguard 2500 40\nrt kc7\n' > $K/eletest_cmd.txt
powershell -NoProfile -ExecutionPolicy Bypass -File 'D:\KSP_Dev\hidden_kc.ps1' -Ksp 'D:\KSP_Dev\KSP_Stock2' -Timeout 560
grep -vE 'born|seat|^  at|walk' $K/eletest_out.txt | cut -c1-240
