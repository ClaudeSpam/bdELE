import sys
from PIL import Image
n=sys.argv[2].split(','); w,h=1000,572; s=Image.new('RGB',(w*2,h*((len(n)+1)//2)))
for k,i in enumerate(n): s.paste(Image.open(f'q_{i}.png').convert('RGB').resize((w,h)),((k%2)*w,(k//2)*h))
s.save(sys.argv[1])