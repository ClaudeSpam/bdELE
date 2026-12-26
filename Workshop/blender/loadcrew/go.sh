cd /d/KSP_Dev/blender/loadcrew; BL="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; rm -f loadcrew.blend
time "$BL" -b --factory-startup -P anim.py 2>&1 | grep -E "Error|error|line|SAVED|Trace"; [ -f loadcrew.blend ] || exit 1
time "$BL" -b loadcrew.blend -P rend.py -- pick ${1:-40,62,72,90,118,140,165,200,225,250,285,325,350,372,392} 2>&1 | grep -E "Error|line"
python -c "
import glob;from PIL import Image
f=[f't/{int(x):04d}.jpg' for x in '${1:-40,62,72,90,118,140,165,200,225,250,285,325,350,372,392}'.split(',')];s=Image.new('RGB',(1920,360*((len(f)+2)//3)))
for i,p in enumerate(f): s.paste(Image.open(p).resize((640,360)),(640*(i%3),360*(i//3)))
s.save('sheet.jpg')"
