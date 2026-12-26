# install_radar.sh : radar, data link, crash camera, ejection, kerbal speed into the play copy. Backs up first; refuses while the game is open.
cd /d/KSP_Dev; powershell -NoProfile -Command "Get-Process KSP_x64 -EA SilentlyContinue | select -exp Path" | grep -E 'KSP_Retooled\\' && { echo "GAME OPEN - not installed"; exit 1; }
G=KSP_Retooled; T=$G/GameData/BDArmoryAvionics; O=old_retooled_$(date +%Y%m%d_%H%M)_radar; mkdir -p "$O/Plugins"; set -e
cp $T/Plugins/*.dll $O/Plugins/; cp $T/Parts/Truck/RadarTrailer.cfg $G/GameData/FreeIva/settings.cfg $O/; cp "$G/Ships/SPH/ELE Warhaul Radar.craft" $O/; cp "$G/saves/eletest/Ships/SPH/ELE Warhaul Radar.craft" "$O/ELE Warhaul Radar (save).craft"
cp pack/tested/BDArmoryAvionics.dll pack/tested/BDArmoryAvionics.zRetooled.dll $T/Plugins/
cp bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Truck/RadarTrailer.cfg $T/Parts/Truck/; cp pack/freeiva/settings.cfg $G/GameData/FreeIva/settings.cfg
for q in $G/Ships/SPH $G/saves/eletest/Ships/SPH; do cp "pack/radarcraft/ELE Radar Station.craft" "$q/"; cmp -s "$q/ELE Warhaul Radar.craft" "$O/ELE Warhaul Radar.craft" && cp "pack/radarcraft/ELE Warhaul Radar.craft" "$q/" || echo "kept $q/ELE Warhaul Radar.craft (changed by the user)"; done
cmp pack/tested/BDArmoryAvionics.zRetooled.dll $T/Plugins/BDArmoryAvionics.zRetooled.dll && echo "installed, backup in $O"
