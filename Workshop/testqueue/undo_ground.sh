# undo_ground.sh: the mod and the craft as they were before install_ground. The save's own old copy stays in the backup. Nothing is deleted.
main() { cd /d/KSP_Dev; [ "$(powershell -NoProfile -c "@(Get-Process KSP_x64 -ea 0 | ? { -not \$_.Path -or \$_.Path -like 'D:\KSP_Dev\KSP_Retooled\*' }).Count")" = 0 ] || { echo "your game is open"; exit 3; }
B=$(cat testqueue/last_ground_backup.txt); D=KSP_Retooled/GameData; [ -d "$B/GameData/BDArmoryAvionics" ] || { echo "no backup"; exit 4; }; O=$B/taken_out_$(date +%H%M%S); mkdir -p $O; mv $D/BDArmoryAvionics $O/; cp -r $B/GameData/BDArmoryAvionics $D/; cp -r KSP_Retooled/Ships/SPH $O/; cp $B/Ships_SPH/* KSP_Retooled/Ships/SPH/ 2>/dev/null; rm -f $D/ModuleManager.ConfigCache $D/ModuleManager.ConfigSHA; echo "back to $B"; }
main "$@"; exit
