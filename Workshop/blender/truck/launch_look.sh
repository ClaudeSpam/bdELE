cd /d/KSP_Dev/blender; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
v(){ "$B" -b --factory-startup --python-exit-code 1 -P look.py -- D:/KSP_Dev/blender/truck $1 $2 "${@:3}" 2>&1 | grep -E 'Error|line '; }
v launch_sam LaunchSam sf:-5,4,3.2:0,-2,1.5:38 sr:4.5,-8.5,3:0,-2.4,1.5:42 & v launch_rail LaunchRail rf:-5,4,3.2:0,-2,1.5:38 rr:4.5,-8.5,3:0,-2.4,1.5:42 & wait
python -c "
from PIL import Image
o=Image.new('RGB',(1920,1280))
for i,n in enumerate(('sf','sr','rf','rr')): o.paste(Image.open(f'truck/v_{n}.png').convert('RGB'),((i%2)*960,(i//2)*640))
o.save('truck/launch_sheet.png')"
