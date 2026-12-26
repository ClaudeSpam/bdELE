cd /d/KSP_Dev/blender/jets; "/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b -t 3 --factory-startup --python-exit-code 1 -P cabview.py -- $1 $2 2>&1 | grep -E "rror|line " | grep -v HIP
python -c "
from PIL import Image
o=Image.new('RGB',(1800,1152))
for i in range(4): o.paste(Image.open('../$1/c_%d.png'%(i+1)).convert('RGB').resize((900,576)),((i%2)*900,(i//2)*576))
o.save('../$1/sheet_c.png')"
