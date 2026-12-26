# puts the current build and configs of the overlay into the hidden stock copy
cd /d/KSP_Dev; S=bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics; T=KSP_Stock2/GameData/BDArmoryAvionics
cp out/stock/BDArmoryAvionics.dll $T/Plugins/; cp out/retooled/BDArmoryAvionics.dll $T/Plugins/BDArmoryAvionics.zRetooled.dll
cp $S/Patches/ELE_RPM*.cfg $T/Patches/; cp $S/Props/ELE_RPM/prop.cfg $T/Props/ELE_RPM/; cp $S/Props/ELE_MFD/prop.cfg $T/Props/ELE_MFD/
(cd eletest && dotnet build -p:UseSharedCompilation=false -c Release -v q -nologo -o out 2>&1 | grep -E "error" | sort -u | head); cp eletest/out/ELETest.dll KSP_Stock2/GameData/ELETest/
