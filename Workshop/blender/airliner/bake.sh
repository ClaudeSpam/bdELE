cd /d/KSP_Dev/blender/airliner; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
for m in "$@"; do if [ $m = inter ]; then S=interior.py; else S=parts.py; fi; "$B" -b -t 2 --factory-startup --python-exit-code 1 -P $S -- $m > log_$m.txt 2>&1; grep -E "Error|line [0-9]+, in|BAKE done" log_$m.txt; done; date
