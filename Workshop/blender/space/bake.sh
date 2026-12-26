B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; cd /d/KSP_Dev/blender/space
for w in Relay Eye Radar Nav Watch Scout Lifter; do "$B" -b -t 3 --factory-startup --python-exit-code 1 -P pieces.py -- $w > b_$w.txt 2>&1; done
