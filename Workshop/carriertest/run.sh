# G=copy run.sh <steps> <secs> [first craft]
cd /d/KSP_Dev; G=${G:-KSP_CarrierTest}
if powershell -NoProfile -c "if(Get-Process KSP_x64 -ea 0 | ? Path -like '*$G*'){exit 1}"; then :; else echo "BUSY: $G"; exit 3; fi
D=$G/GameData/BDArmoryAvionics; rm -rf $G/GameData/ELELoadTest; mkdir -p $G/GameData/CarrierTest $D/Parts/Carrier; cp out/carrier_stock/BDArmoryAvionics.dll $D/Plugins/; cp out/carrier_retooled/BDArmoryAvionics.zRetooled.dll $D/Plugins/ 2>/dev/null || cp out/carrier_retooled/BDArmoryAvionics.dll $D/Plugins/BDArmoryAvionics.zRetooled.dll
cp bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Carrier/* $D/Parts/Carrier/; cp carriertest/out/CarrierTest.dll $G/GameData/CarrierTest/; cp blender/carrier/crafts/*.craft $G/Ships/SPH/; cp blender/loaders/crafts/*.craft $G/Ships/SPH/; cp bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Loaders/* $D/Parts/Loaders/; rm -f $G/loadtest.txt $G/cratetest.txt; printf "$1" > $G/carriertest.txt
echo | G=$G CRAFT="${3:-ELE Missile Carrier empty}" bash ele/run_ui_any.sh c $2 | grep -E "carrier|ALLDONE|STATE|Exception|\[ERR|not found" | cut -c1-420
