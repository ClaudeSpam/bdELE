cd /d/KSP_Dev/blender/strato2; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
for w in ${@:-ext int}; do "$B" -b -t 6 --factory-startup --python-exit-code 1 -P game.py -- $w > bake_$w.log 2>&1; echo $w $?; grep -E "GROUPS|rror|KIT" bake_$w.log | cut -c1-300; done
