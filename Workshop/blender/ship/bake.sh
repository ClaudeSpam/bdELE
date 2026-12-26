#!/bin/bash
# bakes the ship's maps one after another, once the plane's section bakes are through
cd /d/KSP_Dev/blender/ship; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; rm -f bake_done.txt
if [ -z "$1" ]; then until grep -q '^nose' ../airlifter/bake_done.txt; do sleep 5; done; fi
for w in ${@:-arms top hangar house hull}; do s=ship.py; [ $w = arms ] && s=arms.py; nice -n 15 "$B" -b --factory-startup --python-exit-code 1 -P $s -- $w > log_$w.txt 2>&1; echo "$w $? $(date +%T)" >> bake_done.txt; done
