cd /d/KSP_Dev/blender/stormshadow; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
[ "$1" = shape ] && "$B" -b --factory-startup --python-exit-code 1 -P build.py 2>&1 | grep -E 'volume|Error|error' 
python paint.py & "$B" -b --factory-startup --python-exit-code 1 -P export.py 2>&1 | grep -E 'MU|Error|line' & wait
"$B" -b --factory-startup --python-exit-code 1 -P render.py -- 2>&1 | grep -E 'Error|line '
python -c "
from PIL import Image
o=Image.new('RGB',(1800,1200))
for i,n in enumerate(('photo','top','intake','tail')): o.paste(Image.open(f'r_{n}.png').convert('RGB').resize((900,600)),((i%2)*900,(i//2)*600))
o.save('sheet.png')"; echo DONE
