#!/bin/bash
# full bake, one group after the other, in its turn with the other shipyards
cd "$(dirname "$0")"; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
for w in $1; do nice -n 15 "$B" -b -t 3 --factory-startup --python-exit-code 1 -P ship.py -- $w > log_b_$w.txt 2>&1; echo "$w exit $? $(date +%T)" | tee -a bake_done.txt; done
