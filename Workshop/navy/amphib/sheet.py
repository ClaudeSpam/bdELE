"""sheet.py out.png columns view view ... : joins look_*.png"""
import sys; from PIL import Image
o,n,v=sys.argv[1],int(sys.argv[2]),sys.argv[3:]; I=[Image.open(f'look_{q}.png').convert('RGB') for q in v]; I=[i.resize((800,int(800*i.size[1]/i.size[0]))) for i in I]; R=[I[k:k+n] for k in range(0,len(I),n)]; h=[max(i.size[1] for i in r) for r in R]; S=Image.new('RGB',(800*n,sum(h)),(220,224,228)); y=0
for r,q in zip(R,h): [S.paste(i,(800*k,y)) for k,i in enumerate(r)]; y+=q
S.save(o)
