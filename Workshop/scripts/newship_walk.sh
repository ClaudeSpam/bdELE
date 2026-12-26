cd /d/KSP_Dev
until powershell -NoProfile -c "if(Get-Process KSP_x64 -ea 0 | ? Path -like '*KSP_Stock3*'){exit 1}"; do sleep 10; done; bash airtest/wait.sh || exit 4
T=KSP_Stock3/GameData/BDArmoryAvionics; S=blender/ship; cp $S/stage/* $T/Parts/Destroyer/; cp $S/stage_iva/*.mu $T/Spaces/Destroyer/; for q in "" _NRM _GLOW; do cp $S/stage/ShipHouse$q.dds $T/Spaces/Destroyer/; done; touch $T/Parts/Destroyer/* $T/Spaces/Destroyer/*
date > shots/newship_start; bash lifttest/shiprun.sh "ELE Halberd Destroyer" 420 lifttest/newship_walk.txt > newship_walk_out.txt 2>&1; bash lifttest/stop.sh; cat newship_walk_out.txt | cut -c1-260 | head -70; find . -maxdepth 4 -name "*nship*" -newer shots/newship_start 2>/dev/null
