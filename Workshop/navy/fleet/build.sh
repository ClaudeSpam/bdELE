#!/bin/bash
# builds the DLL against stock 1.12.5 and against Retooled, side by side; the stock one goes into the mod (the same way ELESilo does it)
cd "$(dirname "$0")"; one() { dotnet build ELEFleet.csproj -c Release -v q -nologo -p:UseSharedCompilation=false -p:Refs="$2" -p:ELE="$3" -p:BaseIntermediateOutputPath=obj/$1/ -o out/$1 > out/build_$1.txt 2>&1; r=$?; echo "== $1: exit $r"; grep -E "error|warning CS" out/build_$1.txt | sort -u | cut -c1-230 | head -${N:-25}; return $r; }
mkdir -p out; one stock 'D:\KSP_Dev\bdELE\_LocalDev\KSPRefs' 'D:\KSP_Dev\out\stock' & a=$!; one retooled 'D:\KSP_Dev\refs_retooled\KSP_x64_Data\Managed' 'D:\KSP_Dev\out\retooled' & b=$!
wait $a; x=$?; wait $b; y=$?; if [ $x = 0 ] && [ $y = 0 ]; then cp out/stock/ELEFleet.dll mod/ELEFleet/Plugins/; echo "both built, stock DLL copied into the mod"; else exit 1; fi
