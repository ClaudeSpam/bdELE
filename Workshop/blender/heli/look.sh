cd /d/KSP_Dev/blender/heli; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
v(){ timeout 100 "$B" -b --factory-startup --python-exit-code 1 -P pv.py -- "$@" 2>&1 | grep -E 'Error|line '; }
v Black 0 0 1 front:-5.0,10.0,1.0:0,1.5,1.6:46 side:-17,-.5,1.8:0,-.6,1.7:46 low:2.1,8.2,.9:-.05,3.2,1.45:32 & v ${1:-Black} 0 0 0 rear:7,-11,4.0:0,-1.0,1.6:44 top:5.2,3.6,2.2:0,1.6,1.45:42 & v Black 0 1 0 fold:6.5,8.0,3.2:0,.6,1.5:42 & wait
python -c "
from PIL import Image
o=Image.new('RGB',(1920,1920))
for i,n in enumerate(('front','low','side','rear','top','fold')): o.paste(Image.open(f'v_{n}.png').convert('RGB'),((i%2)*960,(i//2)*640))
o.save('sheet.png')"
