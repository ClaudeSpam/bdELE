# rangetest.sh [old] : parked craft coming into range, in KSP_Retooled2 at the user's 100 km range
cd /d/KSP_Dev; powershell -NoProfile -Command "Get-Process KSP_x64 -EA SilentlyContinue | select -exp Path" | grep -F 'KSP_Retooled2\' && exit 1
P=KSP_Retooled2/GameData/PhysicsRangeExtender/settings.cfg; sed -i 's/GlobalRange = .*/GlobalRange = 100/' $P
mkdir -p KSP_Retooled2/GameData/ELERangeFix; cp rangefix/out/ELERangeFix.dll KSP_Retooled2/GameData/ELERangeFix/; cp eletest/out/ELETest.dll KSP_Retooled2/GameData/ELETest/
printf "wait 4\nclear\nrange T Launcher No Radar|ELE Warhaul Radar${1:+|old}\nquit\n" > range_cmd.txt
G=KSP_Retooled2 CRAFT="BDA - Test Plane - AG" bash ele/run_ui_any.sh rangetest 540 < range_cmd.txt > range_out.txt 2>&1
sed -i 's/GlobalRange = .*/GlobalRange = 250/' $P
grep -E "ELETest\] range|RangeFix|EXC" KSP_Retooled2/KSP.log | cut -c1-420; grep -cE "^\[EXC" KSP_Retooled2/KSP.log; grep -E "^\[EXC|crashed through|Exploded" KSP_Retooled2/KSP.log | cut -c15-140 | sort | uniq -c | sort -rn | head -12
