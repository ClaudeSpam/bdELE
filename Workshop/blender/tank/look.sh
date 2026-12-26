cd /d/KSP_Dev/blender/tank; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
v(){ "$B" -b --factory-startup --python-exit-code 1 -P pv.py -- "$@" 2>&1 | grep -E 'BELT|Error|line '; }
v Sand 0 0 front:-5.4,6.4,2.7:0,.4,.9:42 side:-11,.2,1.5:0,.2,1.2:48 & v ${1:-Grey} 28 8 rear:5.2,-6.6,3.4:0,-.4,1.2:42 top:-3.8,4.6,4.0:0,.3,1.1:33 & wait
python -c "
from PIL import Image
o=Image.new('RGB',(1920,1280))
for i,n in enumerate(('front','rear','side','top')): o.paste(Image.open(f'v_{n}.png').convert('RGB'),((i%2)*960,(i//2)*640))
o.save('sheet.png')"
