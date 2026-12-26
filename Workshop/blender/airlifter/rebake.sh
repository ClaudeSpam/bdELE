cd /d/KSP_Dev/blender/airlifter; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
(for w in tail wing hold nose; do nice -n 15 "$B" -b --factory-startup --python-exit-code 1 -P parts.py -- $w > log_$w.txt 2>&1; echo "$w $? $(date +%T)" >> bake_done.txt; done) &
(nice -n 15 "$B" -b --factory-startup --python-exit-code 1 -P cockpit.py -- bake > log_cockpit.txt 2>&1; echo "cockpit $? $(date +%T)" >> bake_done.txt) & wait
