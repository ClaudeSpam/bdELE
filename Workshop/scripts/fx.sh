cd /d/KSP_Dev/blender/fighter; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; G=/d/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics
"$B" -b -t 2 -P export.py -- out ext 2>&1 | grep -E "Error|line "; python gen_cfg.py && python craft.py && cp out/Ftr*.mu $G/Parts/Fighter/ && rm -f $G/Parts/Fighter/FtrIVA.mu; ls $G/Parts/Fighter
bash /d/KSP_Dev/flytest3.sh
