cd /d/KSP_Dev/navy/carrier; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; rm -f out/bake_done.txt
for w in ${@:-island deck hull}; do "$B" -b -t 3 --factory-startup --python-exit-code 1 -P carrier.py -- $w > out/bake_$w.txt 2>&1 && python paint.py $w >> out/bake_$w.txt 2>&1; echo "$w $? $(date +%T)" | tee -a out/bake_done.txt; done
