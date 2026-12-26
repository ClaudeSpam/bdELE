# after the bakes: paint, textures, models, check, pictures
cd /d/KSP_Dev/navy/cargo; P=mod/GameData/ELECargoShips/Parts; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
python cfg.py; python craft.py
python paint.py hull > p_hull.txt 2>&1 & python paint.py kit > p_kit.txt 2>&1 & wait; tail -qn 1 p_hull.txt p_kit.txt
cp CargoHull.dds CargoHull_NRM.dds CargoKit.dds CargoKit_NRM.dds CargoKit_GLOW.dds $P/
"$B" -b -t 2 --factory-startup --python-exit-code 1 -P export.py -- D:/KSP_Dev/navy/cargo/$P > x.txt 2>&1 &
"$B" -b -t 3 --factory-startup --python-exit-code 1 -P view.py -- full ${@:-all cont tank bulk gas coast stern house bridge mess} > v.txt 2>&1 & wait
grep -hE "EXPORT|Error|line [0-9]+" x.txt v.txt; python check.py; python sheet.py sheet2.jpg ${@:-all cont tank bulk gas coast stern house bridge mess}
