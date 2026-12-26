# G=copy crate.sh <fork|yard|stock|stockc|hold> <secs>
cd /d/KSP_Dev; G=${G:-KSP_LoadTest}
if powershell -NoProfile -c "if(Get-Process KSP_x64 -ea 0 | ? Path -like '*$G*'){exit 1}"; then :; else echo "BUSY: $G"; exit 3; fi
D=$G/GameData/BDArmoryAvionics; cp out/stock/BDArmoryAvionics.dll $D/Plugins/; cp out/retooled/BDArmoryAvionics.dll $D/Plugins/BDArmoryAvionics.zRetooled.dll; mkdir -p $G/GameData/ELELoadTest $D/Parts/Loaders $D/Parts/Airlifter
cp bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Loaders/* $D/Parts/Loaders/; cp -r bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Airlifter/. $D/Parts/Airlifter/ && cp "KSP_Retooled/Ships/SPH/ELE Stratohaul.craft" $G/Ships/SPH/
for x in Strategic LRSam StormShadow; do [ -d $D/Parts/$x ] || cp -r bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/$x $D/Parts/; done; cp "KSP_Retooled/Ships/SPH/ELE Reckoning Launch Site.craft" "KSP_Retooled/Ships/SPH/ELE Warhaul SAM Launcher.craft" "loadtest/test scud.craft" $G/Ships/SPH/
cp loadtest/out/ELELoadTest.dll $G/GameData/ELELoadTest/; cp blender/loaders/crafts/*.craft $G/Ships/SPH/; m=$1; rm -f $G/loadtest.txt; printf $m > $G/cratetest.txt
case ${1%%,*} in stack) C="ELE Heavy Forklift";; stackyard) C="ELE Yard Crane";; fork|list|pallet) C="ELE Forklift";; yard|yardb) C="ELE Yard Crane";; stock) C="ELE Munitions Loader";; stockc) C="ELE Warhaul Reload Crane";; hold) C="ELE Stratohaul";; scud|edit) C="ELE Heavy Missile Loader empty";; tubes) C="ELE Heavy Missile Loader";; icbm) C="ELE Heavy Missile Loader ICBM";; esac
echo | G=$G CRAFT="$C" bash ele/run_ui_any.sh crate $2 | grep -vE "born|^\s*$"; cp $G/eletest_out.txt loadtest/crate_${1%%,*}.txt
