cd /d/KSP_Dev/blender/airlifter
for m in $1; do "/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup --python-exit-code 1 -P ${2:-parts.py} -- $m > log_$m.txt 2>&1 & done; wait; grep -hE 'KIT|Error|line ' log_*.txt
