#!/bin/bash
# builds both variants one after the other (they share the project's obj folder for restore)
cd D:/KSP_Dev/bdELE; B=D:/KSP_Dev/bdELE/_LocalDev/BDArmoryRef
dotnet build -p:UseSharedCompilation=false BDArmoryAvionics -c Release -v q -nologo -p:KSPRefs=D:/KSP_Dev/bdELE/_LocalDev/KSPRefs -p:BDARefs=$B -o D:/KSP_Dev/out/stock 2>&1 | grep -E 'error|warning CS|Elapsed' | sort -u | cut -c1-260 | head -${1:-30}
echo ==RETOOLED
dotnet build -p:UseSharedCompilation=false BDArmoryAvionics -c Release -v q -nologo -p:Retooled=true -p:KSPRefs=D:/KSP_Dev/refs_retooled/KSP_x64_Data/Managed -p:BDARefs=$B -o D:/KSP_Dev/out/retooled 2>&1 | grep -E 'error|warning CS|Elapsed' | sort -u | cut -c1-260 | head -${1:-30}
