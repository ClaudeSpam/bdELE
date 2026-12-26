cd /d/KSP_Dev/blender/ship; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
one(){ "$B" -b -t 5 --factory-startup --python-exit-code 1 -P ship.py -- $1 > log_$1.txt 2>&1 && python paint.py $1 > bake2_$1.txt 2>&1; echo "$1 exit $? $(date +%T)"; }
one hangar & one house & one hull & wait
"$B" -b -t 2 -P ship.py -- top pv > /dev/null 2>&1; tail -n 2 bake2_*.txt
