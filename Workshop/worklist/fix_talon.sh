# 26 Dec: newer mod build for the user's game: Talon landing gear and the satellite lifter's doors. Refuses while the game is open.
main(){ cd /d/KSP_Dev; powershell -NoProfile -c "if(Get-Process KSP_x64 -ea 0 | ? { -not \$_.Path -or \$_.Path -like 'D:\KSP_Dev\KSP_Retooled\*' }){exit 1}" || { echo "Your game is still open: nothing changed. Close it and run this again."; exit 3; }
set -e; F=worklist/fix_talon; T=KSP_Retooled/GameData/BDArmoryAvionics; B=old_retooled_$(date +%Y%m%d_%H%M%S); mkdir -p $B/Plugins $B/Parts; cp $T/Plugins/*.dll $B/Plugins/; cp -r $T/Parts/Space $T/Parts/Talon $B/Parts/; mkdir -p $B/Spaces; cp -r $T/Spaces/Talon $B/Spaces/
cp $F/Plugins/*.dll $T/Plugins/; cp -r $F/Space/. $T/Parts/Space/; cp $F/TalonPart/* $T/Parts/Talon/; cp $F/TalonSpace/* $T/Spaces/Talon/; echo "Installed. Old files are in $B"; }
main; exit
