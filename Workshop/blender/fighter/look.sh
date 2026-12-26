cd /d/KSP_Dev/blender/fighter; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
[ "$1" = nobake ] || "$B" -b -t 3 -P build.py 2>&1 | grep -E "Error|line [0-9]|total" | cut -c1-100
(python paint.py light & python paint.py dark & wait) 2>&1 | tail -5; ("$B" -b -t 1 -P pv.py -- full light light & "$B" -b -t 1 -P pv.py -- full dark dark & wait) 2>&1 | grep -E "Error|line [0-9]"; python sheet.py; echo looked
