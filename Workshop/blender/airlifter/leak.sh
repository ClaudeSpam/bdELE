cd /d/KSP_Dev/blender/airlifter; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; R(){ "$B" -b --factory-startup --python-exit-code 1 -P "$@" 2>&1 | grep -E "LEAK|Error|line "; }
(for w in ${@:-tail}; do R parts.py -- $w pv; done; R leak.py -- out > leak_out.txt) & (R cockpit.py -- pv; R leak.py -- in > leak_in.txt) & wait; cat leak_out.txt leak_in.txt
