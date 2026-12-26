#!/bin/bash
# whenfree.sh <craft> <tag> : waits until no KSP runs and 8 GB is free, then runs the test
for i in $(seq 1 700); do r=$(powershell -NoProfile -c "\$n=@(Get-Process KSP_x64 -EA SilentlyContinue).Count; \$f=(Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB; if(\$n -eq 0 -and \$f -gt 8){'go'}else{'busy'}" | tr -d '\r'); [ "$r" = go ] && break; sleep 5; done
[ "$r" = go ] || { echo "never free"; exit; }
bash /d/KSP_Dev/lifttest/chain.sh "$1" $2; [ "$3" = keep ] || bash /d/KSP_Dev/lifttest/stop.sh
