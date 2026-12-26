#!/bin/bash
# puts the real BDArmory back into the play copy, with the avionics mod on top. Only when that game is closed.
cd /d/KSP_Dev || exit 1; K=KSP_Retooled; O=old_retooled_20261223_1657
powershell -NoProfile -c "if (Get-Process KSP_x64 -EA SilentlyContinue | ? { \$_.Path -like '*KSP_Retooled*' }) { exit 1 }" || { echo "game is running, nothing changed"; exit 1; }
set -e; B=old_ele_$(date +%Y%m%d_%H%M); mkdir -p $B/Plugins; cp -r $K/saves $B/saves; mv $K/GameData/BDArmoryAvionics/Plugins/ELE.* $B/Plugins/
cp $O/BDArmory/BDArmory.dll $K/GameData/BDArmory/Plugins/
cp out/stock/BDArmoryAvionics.dll $K/GameData/BDArmoryAvionics/Plugins/BDArmoryAvionics.dll; cp out/retooled/BDArmoryAvionics.dll $K/GameData/BDArmoryAvionics/Plugins/BDArmoryAvionics.zRetooled.dll
python teams_back.py $K/saves; ls -la $K/GameData/BDArmory/Plugins $K/GameData/BDArmoryAvionics/Plugins; echo "backup of save and ELE: $B"
