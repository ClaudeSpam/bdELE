# radartest.sh : the new plugin in KSP_Retooled2: radar, link, window, kerbals, then the crash test, in one start of the game
cd /d/KSP_Dev; powershell -NoProfile -Command "Get-Process KSP_x64 -EA SilentlyContinue | select -exp Path" | grep -E 'KSP_Retooled2?\\' && exit 1
T=KSP_Retooled2/GameData; cp pack/build/out_stock/BDArmoryAvionics.dll $T/BDArmoryAvionics/Plugins/; cp pack/build/out_retooled/BDArmoryAvionics.dll $T/BDArmoryAvionics/Plugins/BDArmoryAvionics.zRetooled.dll
cp pack/HeavyLoader.cfg $T/BDArmoryAvionics/Parts/Loaders/; cp eletest/out_new/ELETest.dll $T/ELETest/; cp bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Truck/RadarTrailer.cfg $T/BDArmoryAvionics/Parts/Truck/; cp pack/radarcraft/ELE\ Radar\ Station.craft pack/radarcraft/ELE\ Warhaul\ Radar.craft KSP_Retooled2/Ships/SPH/
[ -d $T/FreeIva ] && cp pack/freeiva/settings.cfg $T/FreeIva/settings.cfg
printf "wait 4\nclear\nradar\nclear\ncrash ELE Kestrel\nquit\n" > radar_cmd.txt
G=KSP_Retooled2 CRAFT="ELE Warhaul Radar" bash ele/run_ui_any.sh radar 1000 < radar_cmd.txt > radar_out.txt 2>&1; cp KSP_Retooled2/KSP.log radar_new.log
grep -E "ELETest\] (radar|crash)|ELE.DataLink|camera follow" radar_new.log | cut -c1-330; grep "^\[EXC" radar_new.log | cut -c15-180 | sort | uniq -c
