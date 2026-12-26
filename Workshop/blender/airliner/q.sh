cd /d/KSP_Dev/blender/airliner; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; [ "$2" = nobuild ] || "$B" -t 2 -b --factory-startup --python-exit-code 1 -P parts.py -- quick 2>&1 | grep -E "KIT|Error|line [0-9]+"
"$B" -t 2 -b --factory-startup --python-exit-code 1 -P qv.py -- $1 2>&1 | grep -E "VIEWS|Error|line [0-9]+"
