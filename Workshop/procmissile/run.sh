#!/bin/bash
# run.sh <Stock|Retooled> <seconds> : fresh plugin + test into my own copy, then one hidden, silent test game. Refuses while any KSP is open.
cd /d/KSP_Dev; G=KSP_Foundry$1
# The user allowed running beside other test games (24 Dec 2026), never beside their own copy, and only with memory to spare.
W=$(powershell -NoProfile -Command "\$o = @(Get-Process KSP_x64 -ErrorAction SilentlyContinue | % { Split-Path (Split-Path \$_.Path) -Leaf }); if (\$o -contains 'KSP_Retooled' -or \$o -contains 'KSP_Stock' -or \$o -contains '$G') { 'own' }; if ((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB -lt 9) { 'memory' }")
if [ -n "$W" ]; then echo "a KSP is open that must not be disturbed, or memory is low ($W), not starting"; exit 1; fi
# third argument "fly": only the launches
if [ "$3" = fly ]; then touch $G/flyonly.txt; else rm -f $G/flyonly.txt; fi
# fourth: which launches, comma separated
rm -f $G/plan.txt; [ -n "$4" ] && printf "%s" "$4" > $G/plan.txt
mkdir -p $G/GameData/FoundryTest; cp -r procmissile/GameData/MissileFoundry $G/GameData/; cp %USERPROFILE%/AppData/Local/Temp/mfbuild/test/FoundryTest.dll $G/GameData/FoundryTest/; rm -f $G/eletest_out.txt
powershell -NoProfile -File window_e.ps1 -Ksp "D:\\KSP_Dev\\$G" -Timeout $2; cut -c1-420 $G/eletest_out.txt
