# run.sh <plane|sam> <secs>
# wrapped in one block: bash then reads all of it at once, so editing this file cannot break a running test
main() {
cd /d/KSP_Dev; G=${G:-KSP_LoadTest}
if powershell -NoProfile -c "if(Get-Process KSP_x64 -ea 0 | ? Path -like '*$G*'){exit 1}"; then :; else echo "BUSY: another test is running in $G"; exit 3; fi
cp out/stock/BDArmoryAvionics.dll $G/GameData/BDArmoryAvionics/Plugins/; cp out/retooled/BDArmoryAvionics.dll $G/GameData/BDArmoryAvionics/Plugins/BDArmoryAvionics.zRetooled.dll
[ -n "$PLAY" ] && { cp play_build/out/stock/BDArmoryAvionics.dll $G/GameData/BDArmoryAvionics/Plugins/; cp play_build/out/retooled/BDArmoryAvionics.dll $G/GameData/BDArmoryAvionics/Plugins/BDArmoryAvionics.zRetooled.dll; }
mkdir -p $G/GameData/BDArmoryAvionics/Parts/Loaders $G/GameData/ELELoadTest shots/load; cp bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Loaders/* $G/GameData/BDArmoryAvionics/Parts/Loaders/; cp loadtest/out/ELELoadTest.dll $G/GameData/ELELoadTest/; cp blender/loaders/crafts/*.craft $G/Ships/SPH/
printf $1 > $G/loadtest.txt; rm -f shots/load/$1_*; [ $1 != sam ] && C="ELE Munitions Loader" || C="ELE Warhaul Reload Crane"
cp -r factions/ELEFactions $G/GameData/; mkdir -p $G/GameData/BDArmoryAvionics/{WarBase,Harbour}; cp -r bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Harbour/* $G/GameData/BDArmoryAvionics/Harbour/; cp bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/WarBase/* $G/GameData/BDArmoryAvionics/WarBase/
[ $1 = strike ] && C="ELE Warhaul Storm Shadow Launcher"
[ $1 = fuel -o $1 = danger ] && C="ELE Fuel Tanker"
[ $1 = tank ] && C="ELE Bulwark Heavy Tank" && cp -r bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/{HeavyTank,Tank} $G/GameData/BDArmoryAvionics/Parts/ && cp bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Patches/ELE_*Tank.cfg $G/GameData/BDArmoryAvionics/Patches/ && cp "bdELE/BDArmoryAvionics/Ships/SPH/ELE Bulwark Heavy Tank.craft" $G/Ships/SPH/
echo | G=$G CRAFT="$C" bash ele/run_ui_any.sh load $2 | grep -vE "born|^\s*$"; cp $G/eletest_out.txt loadtest/$1.txt
}
main "$@"; exit
