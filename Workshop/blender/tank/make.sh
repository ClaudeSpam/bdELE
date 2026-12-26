# exports every tank model into the mod
cd /d/KSP_Dev/blender/tank; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; G=/d/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics; mkdir -p $G/Parts/Tank $G/Spaces/Tank
for w in "$@"; do timeout 100 "$B" -b --factory-startup --python-exit-code 1 -P export.py -- D:/KSP_Dev/blender/tank $w 2>&1 | grep -E 'MU|Error|line ' & done; wait
mv Tank*IVA.mu $G/Spaces/Tank/ 2>/dev/null; mv Tank*.mu $G/Parts/Tank/ 2>/dev/null; cp TankDriver*.dds TankBasket*.dds $G/Spaces/Tank/ 2>/dev/null; cp TankHull*.dds TankTurret*.dds $G/Parts/Tank/; true
