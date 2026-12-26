# install_night.sh: the night of 26 Dec into the user's play copy, with a backup first. Refuses while their game runs. Undo: undo_night.sh
main() { cd /d/KSP_Dev; [ "$(powershell -NoProfile -c "@(Get-Process KSP_x64 -ea 0 | ? { -not \$_.Path -or \$_.Path -like 'D:\KSP_Dev\KSP_Retooled\*' }).Count")" = 0 ] || { echo "your game is open: nothing installed"; exit 3; }
S=bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics; G=KSP_Retooled; D=$G/GameData; T=$D/BDArmoryAvionics; B=old_retooled_$(date +%Y%m%d_%H%M%S); mkdir -p $B/GameData
cp -r $D/BDArmoryAvionics $B/GameData/ && { [ ! -d $D/ELEAmphib ] || cp -r $D/ELEAmphib $B/GameData/; } && cp -r $G/Ships/SPH $B/Ships_SPH && cp -r $G/saves/eletest $B/save_eletest || { echo "backup failed"; exit 5; }; echo $B > testqueue/last_night_backup.txt; echo "backup $B $(du -sh $B | cut -f1)"
for d in Parts Patches Spaces; do cp -ru $S/$d $T/; done; mkdir -p $T/PluginData/Traffic; cp $S/PluginData/loading.jpg $T/PluginData/; [ -f $T/PluginData/Traffic/Kerbin.png ] || cp $S/PluginData/Traffic/Kerbin.png $T/PluginData/Traffic/
cp -r $S/Parts/Ground $T/Parts/; cp out/stock/BDArmoryAvionics.dll $T/Plugins/; cp out/retooled/BDArmoryAvionics.dll $T/Plugins/BDArmoryAvionics.zRetooled.dll; [ ! -d $D/ELEAmphib ] || cp -r navy/amphib/mod/ELEAmphib/. $D/ELEAmphib/
rm -f $D/ModuleManager.ConfigCache $D/ModuleManager.ConfigSHA; echo installed; diff -rq $S $T | grep -v "PluginData\|Plugins\|thumbs"; }
main "$@"; exit
