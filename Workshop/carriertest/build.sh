# the mod, both variants, into my own folders with my own obj folders
cd /d/KSP_Dev/bdELE; B=D:/KSP_Dev/bdELE/_LocalDev/BDArmoryRef; P=D:/KSP_Dev/carriertest/proj
mkdir -p /d/KSP_Dev/carriertest/proj; sed -e 's#<Compile Remove="obj/\*\*;bin/\*\*" />#<Compile Include="D:/KSP_Dev/bdELE/BDArmoryAvionics/**/*.cs" Exclude="D:/KSP_Dev/bdELE/BDArmoryAvionics/obj/**;D:/KSP_Dev/bdELE/BDArmoryAvionics/bin/**" />#' BDArmoryAvionics/BDArmoryAvionics.csproj > $P/a.csproj
for v in stock retooled; do mkdir -p $P/$v; sed "s#</TargetFramework>#</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems>#" $P/a.csproj > $P/$v/BDArmoryAvionics.csproj; done; rm $P/a.csproj
go(){ dotnet build -p:UseSharedCompilation=false $P/$1/BDArmoryAvionics.csproj -c Release -v q -nologo $3 -p:KSPRefs=$2 -p:BDARefs=$B -o D:/KSP_Dev/out/carrier_$1 2>&1 | grep -E 'error|Elapsed' | sort -u | cut -c1-260 | head -25 | sed "s/^/$1: /"; }
go stock D:/KSP_Dev/bdELE/_LocalDev/KSPRefs & go retooled D:/KSP_Dev/refs_retooled/KSP_x64_Data/Managed -p:Retooled=true & wait
python - <<'P'
import sys
for v in ('stock','retooled'):
    b=open(f'D:/KSP_Dev/out/carrier_{v}/BDArmoryAvionics.dll','rb').read(); ok=b'\0More\0' in b; print(v,'90 degree loader inside:',ok)
    if not ok: sys.exit(1)
P
