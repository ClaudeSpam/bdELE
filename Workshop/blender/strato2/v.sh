cd /d/KSP_Dev/blender/strato2; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; [ "$2" = view ] || timeout 80 "$B" -b --factory-startup -P quick.py > log.txt 2>&1; grep -E "Error|line |took|open edges [1-9]" log.txt | head -8; timeout 80 "$B" -b --factory-startup -P view.py -- $1 20 > vlog.txt 2>&1; grep -E "Error|line " vlog.txt | head -4
python -c "
from PIL import Image
L='$1'; w=2 if len(L)>1 else 1; o=Image.new('RGB',(w*900,506*((len(L)+w-1)//w)))
for i,n in enumerate(L): o.paste(Image.open('v_'+n+'.png').convert('RGB').resize((900,506)),((i%w)*900,(i//w)*506))
o.save('sheet_v.png')"
