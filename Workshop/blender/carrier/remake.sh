cd /d/KSP_Dev/blender/carrier; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; date +%T
"$B" -b -t 3 --factory-startup --python-exit-code 1 -P model.py 2>&1 | grep -E "Error|line " ; date +%T
python paint.py; "$B" -b -t 2 --factory-startup --python-exit-code 1 -P export.py -- D:/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Carrier 2>&1 | grep -E "MU|Error|line"
python craft.py D:/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Carrier crafts; cp Carrier*.dds ../../bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Carrier/ 2>/dev/null; ls -la --time-sync . 2>/dev/null; ls -la *.dds ../../bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Carrier; date +%T
