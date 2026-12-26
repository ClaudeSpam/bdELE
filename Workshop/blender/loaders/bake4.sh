cd /d/KSP_Dev/blender/loaders; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
one(){ "$B" -b -t $4 --factory-startup --python-exit-code 1 -P $1.py > $1.log 2>&1; grep -E "Error|line " $1.log; python paint4.py $1 2>&1 | tail -3; "$B" -b -t $4 --factory-startup --python-exit-code 1 -P quick4.py -- $1 $2 $3 2>&1 | grep -E "Error|line "; }
one pallets Pallets p1:-2,-7.5,1.7:.2,-3,.2:40 1 & one flat Flat f2:-4,-15,2.6:0,-9,1:45 2 & wait; echo BAKED
