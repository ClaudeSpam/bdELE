# packin.sh <game>: adds the plane family, refueling mod, missile carrier and heavy loader; overwrites nothing but the plugin
cd /d/KSP_Dev; S=bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics; G=$1; T=$G/GameData/BDArmoryAvionics
for d in Parts/Airliner Spaces/Airliner Parts/Carrier Parts/Loaders; do mkdir -p $T/$d; cp -n $S/$d/* $T/$d/; done; cp -n $S/Patches/ELE_Airliner.cfg $T/Patches/
[ -d $G/GameData/AARS ] || cp -r KSP_Tanker/GameData/AARS $G/GameData/AARS
cp pack/dll/*.dll $T/Plugins/; cp pack/HeavyLoader.cfg $T/Parts/Loaders/   # the carrier build needs its own loader settings
for q in $G/Ships/SPH "$G"/saves/eletest/Ships/SPH; do [ -d "$q" ] || continue
 for c in Airliner Freighter Tanker Sentry; do cp -n "KSP_Tanker/Ships/SPH/ELE Meridian $c.craft" "$q/"; done
 for c in "ELE Missile Carrier empty" "ELE Missile Carrier Tomahawk" "ELE Missile Carrier Scud" "ELE Missile Carrier Nightfall" "ELE Missile Carrier ICBM" "ELE Missile Carrier Firebrand" "ELE Heavy Missile Loader" "ELE Heavy Missile Loader empty" "ELE Heavy Missile Loader ICBM"; do cp -n "KSP_CarrierTest/Ships/SPH/$c.craft" "$q/"; done; done
