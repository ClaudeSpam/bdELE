cd /d/KSP_Dev/blender/strato2; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
[ "$1" = raw ] && for w in ext int; do "$B" -b -t 2 --factory-startup --python-exit-code 1 -P raw.py -- $w > raw/$w.log 2>&1; echo $w $?; done
STRATO_SRC=$(pwd -W)/raw "$B" -b -t 2 --factory-startup --python-exit-code 1 -P export.py -- $(pwd -W)/raw 2>&1 | grep -E "rror|line |ok|MU" | cut -c1-300 | head -20
