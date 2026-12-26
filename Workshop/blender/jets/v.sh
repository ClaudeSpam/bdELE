# v.sh <plane> <quick|full> <views>
cd /d/KSP_Dev/blender/jets; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; s=$3; n=${#s}; k=$(( (n+1)/2 )); for ((i=0;i<n;i+=k)); do "$B" -b -t 3 --factory-startup --python-exit-code 1 -P view.py -- $1 $2 ${s:$i:$k} 2>&1 | grep -E "rror|line " | grep -v HIP | head -5 & done; wait
python -c "
from PIL import Image
L='$s'; o=Image.new('RGB',(1700,510*((len(L)+1)//2)))
for i,n in enumerate(L): o.paste(Image.open('../$1/f_'+n+'.png').convert('RGB').resize((850,510)),((i%2)*850,(i//2)*510))
o.save('../$1/sheet_f.png')"
