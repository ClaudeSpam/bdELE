# inst_to.sh <game folder>: puts the overlay's current build and the cockpit screen configs into that game
cd /d/KSP_Dev; S=bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics; T=$1/GameData/BDArmoryAvionics
cp out/stock/BDArmoryAvionics.dll $T/Plugins/ && cp out/retooled/BDArmoryAvionics.dll $T/Plugins/BDArmoryAvionics.zRetooled.dll && cp $S/Patches/ELE_RPM.cfg $S/Patches/ELE_RPM_Swap.cfg $T/Patches/ && cp $S/Props/ELE_RPM/prop.cfg $T/Props/ELE_RPM/ && cp $S/Props/ELE_MFD/prop.cfg $T/Props/ELE_MFD/ && echo installed in $1
