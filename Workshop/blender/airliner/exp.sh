cd /d/KSP_Dev/blender/airliner; mkdir -p out_mu; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
for g in "$@"; do ("$B" -b -t 1 --factory-startup -P export.py -- D:/KSP_Dev/blender/airliner/out_mu $g 2>&1 | grep -E "Error|line [0-9]+, in|^MU|assert" ) & done; wait
