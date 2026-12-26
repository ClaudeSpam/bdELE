cd /d/KSP_Dev/blender/uniforms; BL="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
for w in pilot crew; do ("$BL" -b -P gear.py -- $w > log_$w.txt 2>&1; python paint.py $w) & done; for w in pilotSuit crewSuit; do python paint.py $w & done; wait
grep -h "Error\|line \|^KIT" log_pilot.txt log_crew.txt
"$BL" -b -P pv.py -- pv2 f 2>&1 | grep "Error\|line " & "$BL" -b -P pv.py -- pv3 b s 2>&1 | grep "Error\|line " & wait; echo done
