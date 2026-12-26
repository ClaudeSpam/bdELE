import sys,json,os; from PIL import Image,ImageDraw,ImageFont; import numpy as np
H=os.path.dirname(os.path.abspath(__file__)); F=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',24)
for j in sys.argv[1:]:
    J=json.load(open(j)); t=J['tag']; n=list(J['views']); c=np.load(f'{H}/fit_{t}.npy'); W=960; ims=[(k,Image.open(f'{H}/fit_{t}_{k}.png').convert('RGB')) for k in n]; k=min(900/c.shape[1],560/c.shape[0]); m=Image.new('RGB',(960,640),(24,26,30)); a=Image.fromarray(c).resize((int(c.shape[1]*k),int(c.shape[0]*k)),0); m.paste(a,((960-a.width)//2,60)); ims.append(('floor map, front at top: green = room for an oversized kerbal, yellow = real one, orange = no helmet',m))
    o=Image.new('RGB',(1920,640*((len(ims)+1)//2)))
    for i,(k,im) in enumerate(ims): ImageDraw.Draw(im).text((14,12),J.get('names',{}).get(k,k),font=F if len(k)<40 else F.font_variant(size=19),fill=(255,255,255),stroke_width=3,stroke_fill=(0,0,0)); o.paste(im,((i%2)*960,(i//2)*640))
    o.save(f'{H}/fit_{t}_sheet.png')
