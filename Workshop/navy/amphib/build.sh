#!/bin/bash
# builds the DLL for stock 1.12.5 and against Retooled; the stock one goes into the mod
cd "$(dirname "$0")"; N=ELEAmphib; one() { dotnet build src/$N.csproj -c Release -v q -nologo -p:UseSharedCompilation=false "-p:R=$2" "-p:AV=$3" -p:BaseIntermediateOutputPath=D:/KSP_Dev/navy/amphib/obj/$1/ -p:OutputPath=D:/KSP_Dev/navy/amphib/out/$1/ > out/build_$1.txt 2>&1; r=$?; echo "$N $1 exit $r"; grep -E "error|warning CS" out/build_$1.txt | sort -u | cut -c1-220 | head -20; return $r; }
mkdir -p out; sed 's/ModuleELEOneHull/ModuleELEAmphibHull/g' ../stealth/src/OneHull.cs > out/OneHull.gen.cs; one stock 'D:\KSP_Dev\bdELE\_LocalDev\KSPRefs\' 'D:\KSP_Dev\out\stock\' & a=$!; one retooled 'D:\KSP_Dev\refs_retooled\KSP_x64_Data\Managed\' 'D:\KSP_Dev\out\retooled\' & b=$!
wait $a; x=$?; wait $b; y=$?; [ $x = 0 ] && [ $y = 0 ] && cp out/stock/$N.dll mod/$N/Plugins/ && cp out/stock/$N.dll out/$N.dll && echo "both built, in the mod"
