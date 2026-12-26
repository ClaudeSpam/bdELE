# new Kestrel in my hidden test copy: refuel behind the tanker, then a take-off and landing
cd /d/KSP_Dev; G=KSP_Retooled2; T=$G/GameData/BDArmoryAvionics; bash airtest/wait.sh || exit 4
powershell -NoProfile -c "if(Get-Process KSP_x64 -ea 0 | ? Path -like '*$G*'){exit 1}" || { echo BUSY; exit 3; }
cp blender/fighter/stage/*.mu blender/fighter/stage/*.dds $T/Parts/Fighter/; cp "blender/fighter/stage/craft/ELE Kestrel.craft" $G/Ships/SPH/; rm -rf $G/GameData/ELESilo
mkdir -p $G/GameData/AirTest; rm -f $G/GameData/AirTest/*; cp kestreltest/out/KesTest.dll $G/GameData/AirTest/; rm -f $G/mertest.txt $G/pilottest.txt; mkdir -p shots/air
printf "plane ELE Kestrel" > $G/airtest.txt; echo | G=$G CRAFT="ELE Meridian Tanker" bash ele/run_ui_any.sh mer 420 > kestrel_air.txt 2>&1; echo == refuel; grep -E " air |xception|STATE" kestrel_air.txt | grep -v "m off" | cut -c1-300
cp $G/KSP.log kestrel_air.log; rm -f $G/airtest.txt; rm -rf $G/GameData/AirTest; bash airtest/wait.sh || exit 4
printf "wait 4\nclear\nfly quick land\nquit\n" | G=$G CRAFT="ELE Kestrel" bash ele/run_ui_any.sh kestrel 420 > kestrel_fly.txt 2>&1; echo == flight; grep -E "touchdown|stopped|lost|EVENT|done|xception|STATE" kestrel_fly.txt | cut -c1-240 | head -30
