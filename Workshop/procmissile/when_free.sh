#!/bin/bash
# when_free.sh <Stock|Retooled> <seconds> [fly] : waits until no KSP is open, then does one run.sh
for try in 1 2 3 4 5 6; do until ! tasklist | grep -qi ksp_x64; do sleep 10; done; sleep 4; echo "=== $* $(date +%T)"; O=$(bash /d/KSP_Dev/procmissile/run.sh "$@" 2>&1); [[ "$O" == *"a KSP is open"* ]] || break; done; echo "$O"; echo "end $(date +%T)"
