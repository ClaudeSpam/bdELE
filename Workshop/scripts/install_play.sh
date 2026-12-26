# install_night.sh <Parts/Spaces folders...> : puts the present build and the named new folders into the play copy. Backs up what it replaces. Never over a running game.
main() {
cd /d/KSP_Dev; G=KSP_Retooled; powershell -NoProfile -c "if(Get-Process KSP_x64 -ea 0 | ? { -not \$_.Path -or \$_.Path -like 'D:\KSP_Dev\KSP_Retooled\*' }){exit 1}" || { echo "your game is open: nothing installed"; exit 3; }
S=bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics; T=$G/GameData/BDArmoryAvionics; B=old_retooled_$(date +%Y%m%d_%H%M%S); mkdir -p $B/Plugins $B/Ships $B/Patches
cp $T/Plugins/BDArmoryAvionics*.dll $B/Plugins/; cp $T/Patches/* $B/Patches/
cp play_build/out/stock/BDArmoryAvionics.dll $T/Plugins/BDArmoryAvionics.dll; cp play_build/out/retooled/BDArmoryAvionics.dll $T/Plugins/BDArmoryAvionics.zRetooled.dll
cp -r factions/ELEFactions $G/GameData/; mkdir -p $T/WarBase; cp $S/WarBase/* $T/WarBase/
for n in "$@"; do case $n in *.craft) for d in $G/Ships/SPH $G/saves/eletest/Ships/SPH; do [ -f "$d/$n" ] && cp "$d/$n" $B/Ships/; f="bdELE/BDArmoryAvionics/Ships/SPH/$n"; [ -f "$f" ] || f="blender/loaders/crafts/$n"; cp "$f" "$d/"; done;;
 *.cfg) cp $S/Patches/$n $T/Patches/;;
 *) for k in Parts Spaces; do [ -d $S/$k/$n ] || continue; [ -d $T/$k/$n ] && { mkdir -p $B/$k; cp -r $T/$k/$n $B/$k/; }; mkdir -p $T/$k/$n; cp $S/$k/$n/* $T/$k/$n/; done;; esac; done
echo "installed: $*  (old files in $B)"
}
main "$@"; exit
