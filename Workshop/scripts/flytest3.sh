# flytest3.sh : one handling flight and two landings in a row
cd /d/KSP_Dev; sed -i 's/^printf .*$/&/' flytest.sh; powershell -NoProfile -Command "Get-Process KSP_x64 -EA SilentlyContinue | select Path" | grep Retooled2 && exit 1
S=bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics; T=KSP_Retooled2/GameData/BDArmoryAvionics; cp $S/Parts/Fighter/* $T/Parts/Fighter/; bash inst_to.sh KSP_Retooled2; cp eletest/out/ELETest.dll KSP_Retooled2/GameData/ELETest/
printf "wait 4\nclear\nfly quick land\nlaunch ELE Kestrel\nwait 4\nclear\nfly quick\nlaunch ELE Kestrel Armed\nwait 4\nclear\nfly quick land\nquit\n" | G=KSP_Retooled2 CRAFT="ELE Kestrel" bash ele/run_ui_any.sh kestrel 540 > fly_out.txt 2>&1
grep -E "touchdown|stopped|lost|EVENT|pull|off the|hands|roll:|before|steep|done" fly_out.txt | cut -c1-230 | head -70; grep -A30 touchdown fly_out.txt | grep trace | cut -c1-110
