cd /d/KSP_Dev/blender/truck; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
"$B" -b -t 3 --factory-startup --python-exit-code 1 -P radar.py -- $1 2>&1 | grep -E 'Error|line |KIT'; python radar_paint.py | tail -2
v(){ "$B" -b -t 2 --factory-startup --python-exit-code 1 -P radar_look.py -- D:/KSP_Dev/blender/truck radar Radar "$@" 2>&1 | grep -E 'Error|line '; }
v up rda:-5.4,-9.6,3.6:0,-2.1,2.2:42 rdb:6,4.6,3.4:0,-2,2.0:42 & v dn rdc:-5.6,4.2,3.6:0,-2.1,1.6:42 rdd:5,-9,3.2:0,-2.2,1.5:46 & wait
python -c "
from PIL import Image
o=Image.new('RGB',(1920,1280))
for i,n in enumerate(('rda','rdb','rdc','rdd')): o.paste(Image.open(f'v_{n}.png').convert('RGB'),((i%2)*960,(i//2)*640))
o.save('radar_sheet.png')"
