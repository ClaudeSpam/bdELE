# shots.sh <mu> <outdir abs> <tex 0|1>
cd /d/KSP_Dev/blender/strato2; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
"$B" -b -t 3 --factory-startup --python-exit-code 1 -P muview.py -- $1 $2/park $3 park front rear hold 2>&1 | grep -E "rror|line|Saved" | cut -c1-120; "$B" -b -t 3 --factory-startup -P muview.py -- $1 $2/fly $3 fly under 2>&1 | grep -E "rror|line " | head -4
python - $2 <<'P'
import sys; from PIL import Image; d=sys.argv[1]; a=[Image.open(f'{d}/{n}.png').convert('RGB') for n in('park_front','park_rear','park_hold','fly_under')]; s=Image.new('RGB',(2000,1240)); [s.paste(q,((i%2)*1000,i//2*620)) for i,q in enumerate(a)]; s.save(d+'/sheet.png')
P
