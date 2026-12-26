#!/bin/bash
# wait.sh "<line>" ...  until every line shows up in bake_done.txt
for w in "$@"; do until grep -q "^$w" /d/KSP_Dev/blender/sub/bake_done.txt; do sleep 3; done; done; cat /d/KSP_Dev/blender/sub/bake_done.txt
