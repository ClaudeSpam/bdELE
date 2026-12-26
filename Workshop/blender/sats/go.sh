cd /d/KSP_Dev/blender/sats; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
for s in open shut; do timeout 50 "$B" -b --factory-startup -P build.py -- $s > log_$s.txt 2>&1 & done; wait; cat log_*.txt | grep -E "SAT|Error|line [0-9]" | grep -v "open 0$"
for s in open shut; do timeout 65 "$B" -b --factory-startup -P view.py -- $s > vlog_$s.txt 2>&1; grep -E "Error|line [0-9]" vlog_$s.txt; done
python sheet.py
