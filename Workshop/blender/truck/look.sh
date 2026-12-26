cd /d/KSP_Dev/blender; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
v(){ "$B" -b --factory-startup --python-exit-code 1 -P look.py -- D:/KSP_Dev/blender/truck truck Truck "$@" 2>&1 | grep -E 'Error|line '; }
v front:-5,6,2.3:0,.1,1.35:42 rear:4.2,-6.2,3.4:0,-.5,1.1:42 & v side:-9,.0,1.5:0,-.2,1.4:52 top:-2.4,-4.2,3.1:0,-1.3,.9:36 & wait
python -c "
from PIL import Image
o=Image.new('RGB',(1920,1280))
for i,n in enumerate(('front','rear','side','top')): o.paste(Image.open(f'truck/v_{n}.png').convert('RGB'),((i%2)*960,(i//2)*640))
o.save('truck/sheet.png')"
