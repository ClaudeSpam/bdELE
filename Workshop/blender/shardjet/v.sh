# v.sh quick|full <views> : renders in three processes
cd /d/KSP_Dev/blender/shardjet; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; s=$2; n=${#s}; k=$(( (n+2)/3 )); for ((i=0;i<n;i+=k)); do "$B" -b -t 3 --factory-startup --python-exit-code 1 -P view.py -- $1 ${s:$i:$k} 2>&1 | grep -E "rror|line " | head -5 & done; wait; python sheet.py $s
