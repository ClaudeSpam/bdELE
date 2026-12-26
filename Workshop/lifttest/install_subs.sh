#!/bin/bash
# install_subs.sh [go] : puts the submarines, plane, destroyer and the current build into the user's game. Without "go" it only lists. Never runs while that game is open.
R=/d/KSP_Dev/KSP_Retooled; T=$R/GameData/BDArmoryAvionics; B=/d/KSP_Dev/bdELE/BDArmoryAvionics; S=$B/GameData/BDArmoryAvionics; K=/d/KSP_Dev/old_retooled_subs_$(date +%Y%m%d_%H%M)
powershell -NoProfile -c "if(Get-Process KSP_x64 -EA SilentlyContinue | ?{\$_.Path -like '*\KSP_Retooled\*'}){exit 0}else{exit 1}" && { echo "GAME OPEN, nothing changed"; exit 1; }

cd $S; L=$(find Parts/Submarine Spaces/Submarine Parts/Airlifter Spaces/Airlifter Parts/Destroyer Spaces/Destroyer Patches/ELE_Submarine.cfg Patches/ELE_Destroyer.cfg Sounds -type f)
n=0; for f in $L; do cmp -s "$f" "$T/$f" && continue; n=$((n+1)); if [ "$1" = go ]; then [ -f "$T/$f" ] && { mkdir -p "$K/$(dirname $f)"; cp -p "$T/$f" "$K/$f"; }; mkdir -p "$T/$(dirname $f)"; cp "$f" "$T/$f" || echo "FAILED $f"; else echo "would copy $f"; fi; done
for d in "$R/Ships/SPH" "$R"/saves/*/Ships/SPH; do [ -d "$d" ] || continue; for c in "$B/Ships/SPH/"*Sub.craft "$B/Ships/SPH/ELE Halberd Destroyer.craft" /d/KSP_Dev/blender/airlifter/"ELE Stratohaul.craft"; do b=$(basename "$c"); cmp -s "$c" "$d/$b" && continue; [ -f "$d/$b" ] && { echo "EXISTS and differs, left alone: $d/$b"; continue; }; if [ "$1" = go ]; then cp "$c" "$d/$b"; else echo "would add $d/$b"; fi; done; done
echo "$n mod files; backup in $K"; [ "$1" = go ] && for f in $L; do cmp -s "$f" "$T/$f" || echo "NOT SAME $f"; done
