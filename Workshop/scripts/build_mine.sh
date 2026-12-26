#!/bin/bash
# build_mine.sh <excluded source folders...>: retooled build from a private copy, leaving out other sessions' unfinished folders
P=D:/KSP_Dev/priv/main/BDArmoryAvionics; S=D:/KSP_Dev/bdELE/BDArmoryAvionics; mkdir -p $P/Source; cp $S/*.csproj $P/; X=""; for e in "$@"; do X="$X /XD $S/Source/$e"; done
MSYS_NO_PATHCONV=1 robocopy $S/Source $P/Source /MIR /NFL /NDL /NJH /NJS /NP $(echo $X | tr / '\\' | sed 's/\\XD/\/XD/g') > /dev/null
dotnet build -p:UseSharedCompilation=false $P -c Release -v q -nologo -p:Retooled=true -p:KSPRefs=D:/KSP_Dev/refs_retooled/KSP_x64_Data/Managed -p:BDARefs=D:/KSP_Dev/bdELE/_LocalDev/BDArmoryRef -o D:/KSP_Dev/priv/main/out 2>&1 | grep -E 'error' | sort -u | cut -c1-240 | head -8
ls -la --time-style=+%T D:/KSP_Dev/priv/main/out/BDArmoryAvionics.dll | cut -c20-
