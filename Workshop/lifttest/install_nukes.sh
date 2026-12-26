#!/bin/bash
# install_nukes.sh [go]  copies the strategic weapons, their crafts and North Kerbin Dynamics into the user's game; without "go" only lists. Never overwrites a differing craft.
R=/d/KSP_Dev/KSP_Retooled; M=/d/KSP_Dev/bdELE/BDArmoryAvionics; N=/d/KSP_Dev/dl/nkd/x/GameData/NKDR; GO=$1
powershell -NoProfile -c "if(Get-Process KSP_x64 -EA SilentlyContinue | ?{\$_.Path -like '*KSP_Retooled\KSP_x64.exe'}){exit 0}else{exit 1}" && { echo "GAME OPEN, nothing copied"; exit 1; }
put(){ mkdir -p "$(dirname "$2")"; cp "$1" "$2"; }; n=0
P=GameData/BDArmoryAvionics/Parts/Strategic; for f in $M/$P/*; do n=$((n+1)); [ "$GO" = go ] && put "$f" "$R/$P/$(basename "$f")"; done; echo "$n weapon files"
if [ -e $R/GameData/NKDR ]; then echo "NKDR already there, left alone"; else echo "NKDR $(find $N -type f | wc -l) files"; [ "$GO" = go ] && cp -r $N $R/GameData/; fi
for c in "$M/Ships/SPH/ELE Reckoning Launch Site.craft" "$M/Ships/SPH/ELE Stratohaul Bomber.craft" $N/Craft/SPH/*.craft $N/Craft/VAB/*.craft; do k=SPH; case "$c" in */VAB/*) k=VAB;; esac; b=$(basename "$c")
 for d in "$R/Ships/$k" $(ls -d $R/saves/*/Ships/$k 2>/dev/null); do t="$d/$b"; if [ -e "$t" ] && ! cmp -s "$c" "$t"; then echo "EXISTS and differs, left alone: $t"; else [ "$GO" = go ] && put "$c" "$t"; fi; done; echo "craft $b"; done
[ "$GO" = go ] && { diff -rq $M/$P $R/$P && diff -rq $N $R/GameData/NKDR && echo VERIFIED; }
