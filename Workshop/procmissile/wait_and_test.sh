#!/bin/bash
# Waits until the user's own KSP is closed, then runs the full test in both of my copies, one after the other.
L="${1:-Pike,own,root,Halberd,Obelisk,Splinter,Wasp,Longbow,Lancer,Shade,Heron,Brick,Anvil Drop,Flash}"
for k in Retooled Stock; do
  until [ "$(powershell -NoProfile -Command "@(Get-Process KSP_x64 -EA 0 | ? { \$_.Path -match 'KSP_Retooled\\\\|KSP_Stock\\\\' }).Count")" = 0 ]; do sleep 20; done
  sleep 15; echo "######## $k $(date +%H:%M)"; bash /d/KSP_Dev/procmissile/run.sh $k 2700 all "$L" > /d/KSP_Dev/procmissile/shots/run_$k.txt 2>&1; grep -E 'PASS|FAIL|STATE|not starting' /d/KSP_Dev/procmissile/shots/run_$k.txt
done
