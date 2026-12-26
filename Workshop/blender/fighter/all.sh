# all.sh : bake, paint, export, configs, then the landing and firing tests in the hidden copy
cd /d/KSP_Dev/blender/fighter; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; G=/d/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics
[ "$1" = nobake ] || "$B" -b -t 4 -P build.py 2>&1 | grep -E "Error|line " 
python paint.py 2>&1 | tail -3 & "$B" -b -t 1 -P export.py -- out ext 2>&1 | grep -E "Error|line " & wait
python gen_cfg.py && python craft.py && cp out/Ftr{Nose,Body,Tail,Engine,Wing,Fin,Stab,GearR,GearL,GearN}.mu Fighter.dds Fighter_NRM.dds Fighter_GLOW.dds $G/Parts/Fighter/
bash /d/KSP_Dev/flytest.sh "ELE Kestrel" 480 "quick land" "ELE Kestrel Armed" quick > /d/KSP_Dev/fly7.txt 2>&1
cd /d/KSP_Dev; grep -E "touchdown|stopped|lost|EVENT|missile |missiles |bay |after |hands|fast|pull|roll:|done|level|overlaps|xception|mfd key" fly_out.txt | cut -c1-260 | head -90
