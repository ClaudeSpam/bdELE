# playcheck.sh : loads an exact, separate copy of the user's play copy, muted and unseen, up to the main menu. The play copy itself is only read.
# KSP_PlayCheck: game folders are junctions into KSP_Retooled (never delete it recursively); GameData, settings and saves are real copies.
cd /d/KSP_Dev; S=KSP_Retooled; C=KSP_PlayCheck; mkdir -p $C
for f in $S/*; do n=${f##*/}; case $n in GameData|saves|Logs|Screenshots|thumbs|@thumbs|KSP.log|PluginData) continue;; esac
 if [ -d "$f" ]; then [ -e "$C/$n" ] || powershell -NoProfile -c "New-Item -ItemType Junction -Path 'D:\\KSP_Dev\\$C\\$n' -Target 'D:\\KSP_Dev\\$S\\$n' | Out-Null"; else cp -p "$f" $C/; fi; done
mkdir -p $C/saves $C/Logs $C/PluginData; MSYS_NO_PATHCONV=1 robocopy "D:\\KSP_Dev\\$S\\GameData" "D:\\KSP_Dev\\$C\\GameData" /MIR /MT:4 /NFL /NDL /NJH /NP | grep -E "Files|Bytes"
rm -f $C/KSP.log $C/eletest_out.txt; bash airtest/wait.sh
( for i in $(seq 1 110); do sleep 5; if grep -q "Scene Change : From LOADING to MAINMENU\|LOADING.* to MAINMENU" $C/KSP.log 2>/dev/null; then sleep 15; echo ALLDONE > $C/eletest_out.txt; break; fi; done ) &
powershell -NoProfile -File window_e.ps1 -Ksp "D:\\KSP_Dev\\$C" -Timeout 560; wait
L=$C/KSP.log; grep -E "MAINMENU|[0-9]+ (error|warning)s? (found )?related|patches applied|Compiled [0-9]+ parts|Fatal" $L | cut -c1-200 | tail -n 12; echo "== errors"; grep -E "^\[(ERR|EXC)" $L | sed -E 's/^\[(ERR|EXC) [^]]*\]/\1/' | cut -c1-190 | sort | uniq -c | sort -rn | head -25
