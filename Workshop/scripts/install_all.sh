# install_all.sh : everything built so far into the play copy, finished or not. Backs up first; refuses while the game is open.
cd /d/KSP_Dev; powershell -NoProfile -Command "Get-Process KSP_x64 -EA SilentlyContinue | select -exp Path" | grep -E 'KSP_Retooled\\' && { echo "GAME OPEN - not installed"; exit 1; }
set -e; G=KSP_Retooled; T=$G/GameData/BDArmoryAvionics; S=bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics; O=old_retooled_$(date +%Y%m%d_%H%M)_all
mkdir -p $O; cp -r $T $O/BDArmoryAvionics; cp -r $G/Ships/SPH $O/Ships_SPH; cp -r $G/saves/eletest $O/save_eletest
cp pack/build/out_stock/BDArmoryAvionics.dll $T/Plugins/BDArmoryAvionics.dll
cp pack/build/out_retooled/BDArmoryAvionics.dll $T/Plugins/BDArmoryAvionics.zRetooled.dll
for d in Parts Spaces Patches; do cp -r $S/$d/. $T/$d/; done
[ -d $G/GameData/MagicSmokeIndustries ] || cp -r KSP_Stock3/GameData/MagicSmokeIndustries $G/GameData/
for q in $G/Ships/SPH $G/saves/eletest/Ships/SPH; do
 for c in "Yard Crane" "Munitions Truck" "Missile Pallet" "Missile Crate" "Long Missile Pallet" "Long Missile Crate" "Forklift" "Bomb Pallet" "Bomb Crate" "Ballistic Missile Pallet"; do cp -n "KSP_LoadTest/Ships/SPH/ELE $c.craft" "$q/"; done
 for c in "Joint Turret" "Joint Target"; do cp -n "KSP_Stock3/Ships/SPH/ELE $c.craft" "$q/"; done
 sed 's/^ship = .*/ship = ELE Meridian Tanker new trim/' "KSP_Tanker/Ships/SPH/ELE Meridian Tanker.craft" > "$q/ELE Meridian Tanker new trim.craft"; done
echo "installed, backup in $O"
