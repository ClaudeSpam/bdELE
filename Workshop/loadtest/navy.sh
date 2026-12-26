# navy.sh <secs> <line>... : one hidden test game with the naval base and the ship mods; every line is a craft|step|step
main() { cd /d/KSP_Dev; G=${G:-KSP_LoadTest}; s=$1; shift; room() { powershell -NoProfile -c "if(@(Get-Process KSP_x64 -ea 0).Count -eq 0 -and (Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB -ge 8){exit 0}; exit 1"; }
for i in $(seq 300); do room && sleep 5 && room && break; sleep 12; done; room || { echo "NO ROOM"; exit 4; }
D=$G/GameData; cp -ru bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/{Harbour,Parts,Patches,Spaces,WarBase,Sounds,Props} $D/BDArmoryAvionics/; cp out/stock/BDArmoryAvionics.dll $D/BDArmoryAvionics/Plugins/; cp out/retooled/BDArmoryAvionics.dll $D/BDArmoryAvionics/Plugins/BDArmoryAvionics.zRetooled.dll; cp loadtest/out/ELELoadTest.dll $D/ELELoadTest/
cp -ru navy/carrier/mod/GameData/ELESupercarrier navy/stealth/mod/ELEStealthDestroyer navy/amphib/mod/ELEAmphib navy/cargo/mod/GameData/ELECargoShips $D/; [ -n "$FLEET" ] && cp -ru navy/fleet/mod/ELEFleet $D/ || rm -rf $D/ELEFleet; cp navy/*/mod/Craft/*.craft blender/loaders/crafts/*.craft $G/Ships/SPH/
mkdir -p shots/navy; rm -f $G/loadtest.txt $G/cratetest.txt; printf '%s\n' "$@" > $G/navytest.txt; echo | G=$G CRAFT="ELE Forklift" bash ele/run_ui_any.sh navy $s | grep -vE " born |^\s*$"; cp $G/KSP.log loadtest/navy_ksp.log; }
main "$@"; exit
