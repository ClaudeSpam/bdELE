#!/bin/bash
# quick models (in parallel) and pictures: pv.sh "views" [open]
cd "$(dirname "$0")"; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
for w in ${3:-hull house arms}; do "$B" -b -t 1 --factory-startup --python-exit-code 1 -P ship.py -- $w pv > log_$w.txt 2>&1 & done; wait
for w in ${3:-hull house arms}; do grep -E "^SHIP|Error|line [0-9]+, in" log_$w.txt; done
"$B" -b -t 3 --factory-startup --python-exit-code 1 -P look.py -- $1 $2 > log_look.txt 2>&1 || grep -E "Error|line " log_look.txt
