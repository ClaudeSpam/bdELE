# copies the working mod folder (both DLLs) into the two development copies, never into the Steam game
for k in KSP_Stock KSP_Retooled; do
 cp -r D:/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics D:/KSP_Dev/$k/GameData/
 mkdir -p D:/KSP_Dev/$k/GameData/ELETest; cp D:/KSP_Dev/eletest/out/ELETest.dll D:/KSP_Dev/$k/GameData/ELETest/
done; ls -la D:/KSP_Dev/KSP_Retooled/GameData/BDArmoryAvionics/Plugins D:/KSP_Dev/KSP_Stock/GameData
