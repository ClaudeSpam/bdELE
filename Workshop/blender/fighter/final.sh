cd /d/KSP_Dev/blender/fighter; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; G=/d/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics
bash look.sh
"$B" -b -t 2 -P export.py -- out ext 2>&1 | grep -E "Error|line [0-9]"; python gen_cfg.py && python craft.py
for q in "" _NRM _GLOW; do cp Final_light$q.dds $G/Parts/Fighter/Fighter$q.dds; done
cp out/Ftr{Nose,Body,Tail,Engine,Wing,Fin,Stab,GearR,GearL,GearN}.mu $G/Parts/Fighter/; ls -la --time-style=+%H:%M $G/Parts/Fighter
powershell -NoProfile -Command "Get-Process KSP_x64 -EA SilentlyContinue | select -exp Path; exit 0" | grep -F 'KSP_Retooled\' && { echo "USER GAME RUNNING, no test"; exit 0; }
cp $G/Parts/Fighter/* /d/KSP_Dev/KSP_Retooled2/GameData/BDArmoryAvionics/Parts/Fighter/
bash /d/KSP_Dev/flytest.sh "ELE Kestrel" 560 "quick land" > /d/KSP_Dev/fly8.txt 2>&1; cd /d/KSP_Dev; grep -E "touchdown|stopped|lost|EVENT|done|xception" fly_out.txt | cut -c1-260 | head -40
