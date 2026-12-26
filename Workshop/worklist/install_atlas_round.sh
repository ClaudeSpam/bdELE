# 26 Dec: puts the finished jobs into the user's game. Never over a running game. Saved craft and saves are not replaced.
main(){ cd /d/KSP_Dev; G=KSP_Retooled; powershell -NoProfile -c "if(Get-Process KSP_x64 -ea 0 | ? { -not \$_.Path -or \$_.Path -like 'D:\KSP_Dev\KSP_Retooled\*' }){exit 1}" || { echo "your game is open: nothing installed"; exit 3; }
set -e; S=bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics; D=$G/GameData; T=$D/BDArmoryAvionics; B=old_retooled_$(date +%Y%m%d_%H%M%S); mkdir -p $B/Plugins $B/Parts $B/Patches $B/Ships $B/mods
cp $T/Plugins/*.dll $B/Plugins/; cp $T/Patches/* $B/Patches/; cp -r $T/Parts/HeavyLift $T/Parts/Destroyer $B/Parts/; cp "$G/Ships/SPH/ELE Halberd Destroyer.craft" $B/Ships/
for m in ELEStealthDestroyer ELEAmphib; do cp -r $D/$m $B/mods/; done; mkdir -p $B/mods/ELESupercarrier; cp -r $D/ELESupercarrier/Plugins $B/mods/ELESupercarrier/; mkdir $B/mods/ELESupercarrier/Parts; cp $D/ELESupercarrier/Parts/*.cfg $B/mods/ELESupercarrier/Parts/
echo "backup $B"
cp KSP_PlayCheck/GameData/BDArmoryAvionics/Plugins/BDArmoryAvionics.dll KSP_PlayCheck/GameData/BDArmoryAvionics/Plugins/BDArmoryAvionics.zRetooled.dll $T/Plugins/
for n in HeavyLift Destroyer ShipMissiles Space Talon; do mkdir -p $T/Parts/$n; cp -r $S/Parts/$n/. $T/Parts/$n/; done; cp blender/space/Space*.dds $T/Parts/Space/; mkdir -p $T/Spaces/Talon; cp $S/Spaces/Talon/* $T/Spaces/Talon/; cp $S/Patches/ELE_Talon.cfg $T/Patches/
cp -r navy/stealth/mod/ELEStealthDestroyer/. $D/ELEStealthDestroyer/; cp -r navy/amphib/mod/ELEAmphib/. $D/ELEAmphib/; cp -r navy/carrier/mod/GameData/ELESupercarrier/. $D/ELESupercarrier/
C=bdELE/BDArmoryAvionics/Ships; V=$G/saves/eletest/Ships; mkdir -p $V/VAB $G/Ships/VAB
for f in "ELE Talon" "ELE Talon Armed"; do cp "$C/SPH/$f.craft" $G/Ships/SPH/; cp -n "$C/SPH/$f.craft" $V/SPH/; done
cp "$C/SPH/ELE Halberd Destroyer.craft" $G/Ships/SPH/; sed '0,/^ship = .*/s//ship = ELE Halberd Destroyer New Missiles/' "$C/SPH/ELE Halberd Destroyer.craft" > "$V/SPH/ELE Halberd Destroyer New Missiles.craft"
for f in $C/VAB/*.craft; do cp "$f" $G/Ships/VAB/; cp -n "$f" $V/VAB/; done; echo done; }
main; exit
