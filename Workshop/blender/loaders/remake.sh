# remake.sh <model...>: bake the named models at once, then paint, export and write configs
cd /d/KSP_Dev/blender/loaders; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; P=/d/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Loaders
for n in $BAKE; do "$B" -b -t $((3/$(echo $BAKE|wc -w))) --factory-startup --python-exit-code 1 -P $n.py > $n.log 2>&1 || echo "BAKE FAIL $n" & done; wait
for n in $PAINT; do python paint2.py $n 2>&1 | tail -2 & done; wait
"$B" -b -t 1 --factory-startup --python-exit-code 1 -P export2.py -- $(cygpath -m $P) > ex2.log 2>&1 || tail -5 ex2.log
cp Crates.dds Crates_NRM.dds Fork.dds Fork_NRM.dds Fork_GLOW.dds Yard.dds Yard_NRM.dds Yard_GLOW.dds $P/; python craft2.py $(cygpath -m $P) $(cygpath -m $PWD)/crafts; echo remade
