cd /d/KSP_Dev/blender/ground; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; rm -f bake_done.txt
sleep 12; for set in "ifv arty" "scout engineer" "rockets squadgear"; do for n in $set; do "$B" -b -t 3 --factory-startup -P bake.py -- $n bake > bake_$n.log 2>&1 & done; wait; done; echo done > bake_done.txt
