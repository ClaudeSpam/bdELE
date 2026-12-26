cd /d/KSP_Dev/blender/lifter; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
one(){ timeout 50 "$B" -b --factory-startup -P build.py -- $1 > log_$1.txt 2>&1; grep -E "Error|line [0-9]|SOLID Skin" log_$1.txt; timeout 60 "$B" -b --factory-startup -P view.py -- $2 24 $1 > vlog_$1.txt 2>&1; for n in $(echo $2 | grep -o .); do mv -f v_$n.png $1_$n.png; done; }
one land abde; one orbit c; one fold f
python -c "
from PIL import Image
o=Image.new('RGB',(1800,1518))
for i,n in enumerate(['land_a','fold_f','land_b','orbit_c','land_d','land_e']): o.paste(Image.open(n+'.png').convert('RGB').resize((900,506)),((i%2)*900,(i//2)*506))
o.save('sheet.png')"
