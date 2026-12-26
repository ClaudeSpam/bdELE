cd /d/KSP_Dev/blender/airlifter; bl(){ "/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup --python-exit-code 1 -P "$@" 2>&1 | grep -E 'PV|Error|line '; }
for m in $1; do bl parts.py -- $m pv & done; wait
bl pv.py -- front,low,face,plan,side,top & bl pv.py -- rear,hold,aft open & bl pv.py -- ramp,inside,lane open cargo & wait
python sheet.py pv_sheet.png 2 pv_{front,low,face,side,top,rear,hold,aft,ramp,inside,lane}.png
