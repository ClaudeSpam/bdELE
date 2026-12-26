import sys,glob
from PIL import Image
o,n,s=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); fs=[f for a in sys.argv[4:] for f in sorted(glob.glob(a))]
r=(len(fs)+n-1)//n; W=Image.new('RGB',(n*(s+6),r*(s+6)),(90,0,90))
for i,f in enumerate(fs): W.paste(Image.open(f).convert('RGB').resize((s,s)),(i%n*(s+6),i//n*(s+6)))
W.save(o); print(len(fs),fs)
