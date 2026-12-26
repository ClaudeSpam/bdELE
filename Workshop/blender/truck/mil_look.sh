cd /d/KSP_Dev/blender; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
v(){ "$B" -b --factory-startup --python-exit-code 1 -P look.py -- D:/KSP_Dev/blender/truck mil Mil "$@" 2>&1 | grep -E 'Error|line '; }
v front:-5,6,2.6:0,.0,1.35:40 rear:4.6,-6.4,3.4:0,-.5,1.1:42 & v side:-9,-.2,1.6:0,-.4,1.5:48 top:4.2,5.2,2.0:0,.5,1.4:40 & wait
python -c "
from PIL import Image
o=Image.new('RGB',(1920,1280))
for i,n in enumerate(('front','rear','side','top')): o.paste(Image.open(f'truck/v_{n}.png').convert('RGB'),((i%2)*960,(i//2)*640))
o.save('truck/mil_sheet.png')"
