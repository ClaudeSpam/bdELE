# b.sh <plane> : quick finished build, short report
cd /d/KSP_Dev/blender/$1; "/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b -t 4 --factory-startup --python-exit-code 1 -P final.py -- quick > flog.txt 2>&1; grep -E "rror|line |OPEN|LOST|FOLD|folds|finished|open edges [1-9]" flog.txt | grep -vE "HIP|LOST c INTER" | cut -c1-300
