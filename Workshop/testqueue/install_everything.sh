# install_everything.sh: the user tests by hand. Every finished piece goes into the play copy, with a full backup first. Undo: undo_everything.sh
main() { cd /d/KSP_Dev; [ "$(powershell -NoProfile -c "@(Get-Process KSP_x64 -ea 0 | ? { -not \$_.Path -or \$_.Path -like 'D:\KSP_Dev\KSP_Retooled\*' }).Count")" = 0 ] || { echo "your game is open: nothing installed"; exit 3; }
S=bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics; G=KSP_Retooled; D=$G/GameData; T=$D/BDArmoryAvionics; B=old_retooled_$(date +%Y%m%d_%H%M%S); mkdir -p $B/GameData
cp -r $D/BDArmoryAvionics $D/ELERangeFix $D/ELEFleet $D/ELESilo $D/MissileFoundry $D/ELEFactions $B/GameData/ && cp -r $G/Ships/SPH $B/Ships_SPH && cp -r $G/saves/eletest $B/save_eletest || { echo "backup failed"; exit 5; }; echo $B > testqueue/last_backup.txt; echo "backup $B $(du -sh $B | cut -f1)"
for d in Harbour Parts Patches Props Shaders Sounds Spaces VEFX WarBase; do [ -d $S/$d ] && cp -ru $S/$d $T/; done; cp $S/Parts/Loaders/*.cfg $T/Parts/Loaders/; cp $S/AirTraffic.cfg $T/
cp out/stock/BDArmoryAvionics.dll $T/Plugins/; cp out/retooled/BDArmoryAvionics.dll $T/Plugins/BDArmoryAvionics.zRetooled.dll; cp -r factions/ELEFactions $D/
cp konstructs/mod/SiloSite.cfg $D/ELESilo/Parts/Silo/; mkdir -p $D/ELEKonstructs/Plugins; cp konstructs/mod/Plugins/ELEKonstructs.dll $D/ELEKonstructs/Plugins/
M=procmissile/GameData/MissileFoundry; cp $M/Parts/*.cfg $D/MissileFoundry/Parts/; cp $M/Plugins/* $D/MissileFoundry/Plugins/; cp $M/README.md $D/MissileFoundry/
cp -r navy/carrier/mod/GameData/ELESupercarrier navy/stealth/mod/ELEStealthDestroyer navy/amphib/mod/ELEAmphib navy/cargo/mod/GameData/ELECargoShips navy/fleet/mod/ELEFleet $D/
for d in $G/Ships/SPH $G/saves/eletest/Ships/SPH; do mkdir -p $d; cp navy/*/mod/Craft/*.craft blender/loaders/crafts/*.craft $d/; cp bdELE/BDArmoryAvionics/Ships/SPH/ELE\ {Shard,Kestrel,Aircraft,Airport,Atlas}*.craft $d/; done
cp rangefix/out/ELERangeFix.dll $D/ELERangeFix/; rm -f $D/ELEFleet/Plugins/*.relinked $D/ELERangeFix/*.relinked; rm -f $D/ModuleManager.ConfigCache $D/ModuleManager.ConfigSHA $T/PluginData/HQ/off.txt; echo "installed"; diff -rq $S $T | grep -v "PluginData\|Plugins\|thumbs"; ls $D | tr '\n' ' '; }
main "$@"; exit
