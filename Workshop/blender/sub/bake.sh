#!/bin/bash
# bakes maps, two at a time at most; args like ext:A int:B arms:X
cd /d/KSP_Dev/blender/sub; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
one(){ s=${1%%:*}; k=${1##*:}; nice -n 15 "$B" -b --factory-startup --python-exit-code 1 -P $s.py -- $k > log_${s}_$k.txt 2>&1; echo "$s $k $? $(date +%T)" >> bake_done.txt; }
export -f one; export B; printf '%s\n' "$@" | xargs -P 2 -I{} bash -c 'one {}'
