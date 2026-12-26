cd /d/KSP_Dev/blender/tank; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
for w in "$@"; do (timeout 390 "$B" -b --factory-startup --python-exit-code 1 -P $w.py 2>&1 | grep -E 'KIT|Error|line '; python cabpaint.py $w; timeout 100 "$B" -b --factory-startup --python-exit-code 1 -P cabpv.py -- $w 2>&1 | grep -E 'Error|line ') & done; wait
python -c "
from PIL import Image
o=Image.new('RGB',(1920,1920))
for i,n in enumerate('abcde'): o.paste(Image.open(f'c_{n}.png').convert('RGB'),((i%2)*960,(i//2)*640))
o.save('cabsheet.png')"
