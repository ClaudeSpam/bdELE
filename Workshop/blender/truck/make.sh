# rebuilds: args are any of build cabin trailer (geometry), then paints and exports everything into the mod
cd /d/KSP_Dev/blender; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; G=/d/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics
for x in "$@"; do "$B" -b --factory-startup --python-exit-code 1 -P truck/$x.py 2>&1 | grep -E 'KIT|Error|line ' & done; wait
python truck/paint.py & python truck/trailer_paint.py & wait
"$B" -b --factory-startup --python-exit-code 1 -P truck/export.py -- D:/KSP_Dev/blender/truck 2>&1 | grep -E 'MU|Error|line '
mv truck/TruckIVA.mu $G/Spaces/Truck/; mv truck/*.mu $G/Parts/Truck/; cp truck/Cabin*.dds $G/Spaces/Truck/; cp truck/Tr*.dds $G/Parts/Truck/
