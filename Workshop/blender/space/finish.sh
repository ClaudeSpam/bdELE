# after bake.sh: paint, export, textures into the mod, checks, pictures
cd /d/KSP_Dev/blender/space; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; P=/d/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Space
for w in Lifter Eye Radar Relay Nav Watch Scout; do grep -q "^KIT" b_$w.txt || echo "BAKE MISSING $w"; python paint.py $w 2>&1 | grep -E "MISSING|PAINTED|Error|line"; done
"$B" -b -t 3 --factory-startup --python-exit-code 1 -P export.py -- Lifter Eye Radar Relay Nav Watch Scout > x_all.txt 2>&1; grep -hE "EXPORT|CLOTH|Error|line [0-9]+" x_all.txt
for w in Lifter Eye Radar Relay Nav Watch Scout; do cp Space$w.dds Space${w}_NRM.dds $P/; done; python config.py; python check.py
v(){ "$B" -b -t 3 --factory-startup --python-exit-code 1 -P view.py -- $1 $2 D:/KSP_Dev/blender/space/t_$1.png $3 textured > v_$1.txt 2>&1 || grep -E "Error|line" v_$1.txt; }
v Lifter 1,1,0.6 -60,12,46,13; v Relay 1 -50,20,15,2; v Eye 1 -50,15,14,2; v Radar 1 -30,18,17,2; v Nav 1 -50,15,14,1.5; v Watch 1 -50,15,14,2; v Scout 1 -50,15,8,1.2; python sheet.py; du -sh $P; ls $P
