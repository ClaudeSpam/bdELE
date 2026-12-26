#!/bin/bash
# Builds both plugins (stock KSP 1.12.5 and KSP Retooled) at the same time, each with its own obj folder.
cd D:/KSP_Dev/procmissile/Source; O=%USERPROFILE%/AppData/Local/Temp/mfbuild
one() { dotnet build MissileFoundry.csproj -p:UseSharedCompilation=false -c Release -v q -nologo -p:BaseIntermediateOutputPath=$O/$1obj/ -p:IntermediateOutputPath=$O/$1obj/r/ -o $O/$1 "${@:2}" 2>&1 | grep -E 'error|warning CS|Elapsed' | sort -u | cut -c1-240 | head -30 | sed "s/^/$1: /"; }
one stock & one retooled -p:Retooled=true -p:KSPRefs=D:/KSP_Dev/refs_retooled/KSP_x64_Data/Managed & wait; ls -la ../GameData/MissileFoundry/Plugins
