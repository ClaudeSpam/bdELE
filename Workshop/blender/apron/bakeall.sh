cd /d/KSP_Dev/blender/apron; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
for w in tug fire; do "$B" -b -t 2 --factory-startup --python-exit-code 1 -P bake.py -- $w > bake_$w.log 2>&1 & done; wait
"$B" -b -t 4 --factory-startup --python-exit-code 1 -P bake.py -- helo > bake_helo.log 2>&1; echo helo $?
