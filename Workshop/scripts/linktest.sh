# flies the mountain radar test in KSP_Retooled2 with the current build
cd /d/KSP_Dev; powershell -NoProfile -Command "Get-Process KSP_x64 -EA SilentlyContinue | select -exp Path" | grep -F 'KSP_Retooled2\' && exit 1
S=bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics; T=KSP_Retooled2/GameData/BDArmoryAvionics
bash inst_to.sh KSP_Retooled2; cp $S/Patches/ELE_DataLink.cfg $T/Patches/; cp $S/Parts/Truck/{RadarTrailer.cfg,TrailerRadar.mu,Radar.dds,Radar_NRM.dds,Radar_GLOW.dds} $T/Parts/Truck/; cp eletest/out/ELETest.dll KSP_Retooled2/GameData/ELETest/; rm -f KSP_Retooled2/GameData/ModuleManager.ConfigCache KSP_Retooled2/GameData/ModuleManager.ConfigSHA
python -c "
import sys; sys.path.insert(0,'blender/truck'); import rigs; open('KSP_Retooled2/Ships/SPH/ELE Warhaul Radar.craft','w',newline='\n').write(rigs.radar())"
printf 'wait 4\nclear\nlink BDA - Test Plane - AA|T Launcher No Radar\nquit\n' > link_cmd.txt
G=KSP_Retooled2 CRAFT="ELE Warhaul Radar" bash ele/run_ui_any.sh linktest 540 < link_cmd.txt > link_out.txt 2>&1
grep -E "ELETest\] link |ELE.DataLink\]" KSP_Retooled2/KSP.log | cut -c1-620; grep -A2 -E "^\[EXC" KSP_Retooled2/KSP.log | grep -vE "Invalid path|^--" | cut -c1-200 | sort | uniq -c | sort -rn | head -8; grep "TrailerRadar" KSP_Retooled2/KSP.log | cut -c1-220 | head -5
