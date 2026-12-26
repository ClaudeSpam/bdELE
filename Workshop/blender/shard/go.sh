cd /d/KSP_Dev/blender/shard; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
for m in ortho hero; do "$B" -b -t 3 --factory-startup --python-exit-code 1 -P draw.py -- $m 2>&1 | grep -E "rror|body open|tail open|line " | head -6 & done; wait
python -c "
from PIL import Image
a=Image.new('RGB',(1500,2360),(24,42,66)); a.paste(Image.open('h_front.png').convert('RGB'),(0,0)); a.paste(Image.open('h_rear.png').convert('RGB'),(0,800))
for n,w,y in(('top',520,1620),('side',900,1620),('front',900,1960)):
    i=Image.open(f'o_{n}.png'); i=i.resize((w,w*i.height//i.width)); a.paste(i,(20 if n=='top' else 570,y),i)
a.save('q.png')"
