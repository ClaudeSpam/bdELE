cd /d/KSP_Dev/blender/loaders; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; P=/d/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Loaders
bash /d/KSP_Dev/navy/lock.sh bake "$B" -b -t 3 --factory-startup --python-exit-code 1 -P bigfork.py > bigfork.log 2>&1; grep -E "Error|line |KIT" bigfork.log; python paint6.py 2>&1 | tail -3
"$B" -b -t 1 --factory-startup --python-exit-code 1 -P export6.py -- $(cygpath -m $P) > ex6.log 2>&1 || tail -5 ex6.log
cp BigFork.dds BigFork_NRM.dds BigFork_GLOW.dds $P/; python craft6.py $(cygpath -m $P) $(cygpath -m $PWD)/crafts && ls -la $P/HeavyF* $P/BigF* crafts/*"Heavy Fork"*
"$B" -b -t 2 --factory-startup --python-exit-code 1 -P quick6.py -- bigfork BigFork b1:5,6.5,3:0,-.2,1.4:40 b2:-5,-6.5,3.2:0,-.3,1.4:40 2>&1 | grep -E "Error|line "
