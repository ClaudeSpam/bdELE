cd /d/KSP_Dev/blender/atlas2; timeout 100 "/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P build.py > log.txt 2>&1; grep -E "Error|line [0-9]|open edges|faces" log.txt | head
python -c "
from PIL import Image
o=Image.new('RGB',(1800,1518))
for i in range(6): o.paste(Image.open('g_at%d.png'%i).convert('RGB').resize((900,506)),((i%2)*900,(i//2)*506))
o.save('sheet.png')"
