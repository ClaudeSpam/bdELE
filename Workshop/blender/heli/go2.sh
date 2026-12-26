cd /d/KSP_Dev/blender/heli; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
("$B" -b --factory-startup --python-exit-code 1 -P rotor.py 2>&1 | grep -E 'Error|line '; python paint.py rotor Black) & bash go.sh; wait; echo ALLDONE
