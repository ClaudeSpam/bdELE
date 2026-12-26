# 16 little window pictures on one 1024 sheet, with a glow map for the night
import numpy as np,sys,os; from PIL import Image,ImageDraw; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H+'/..']; import paintkit as K
S=256; rng=np.random.default_rng(5); im=Image.new('RGB',(1024,1024)); gl=Image.new('RGB',(1024,1024)); FR=(94,92,86)
for k in range(16):
    a=Image.new('RGB',(S,S),FR); g=Image.new('RGB',(S,S)); d=ImageDraw.Draw(a); e=ImageDraw.Draw(g); lit=k<8; warm=(255,214,140) if k%3 else (225,236,255)
    for p,(x0,x1) in enumerate(((20,122),(134,236))):
        for y0,y1 in((16,66),(78,240)):
            for y in range(y0,y1): t=(y-y0)/(y1-y0); c=(int(46-18*t),int(60-20*t),int(74-22*t)); d.line((x0,y,x1,y),fill=c)
            d.polygon([(x0,y1),(x0,y0+(y1-y0)//2),(x1,y0),(x1,y0+(y1-y0)//3)],fill=(62,78,92))
            if lit: e.rectangle((x0,y0,x1,y1),fill=tuple(int(q*(.62+.1*(k%4))) for q in warm))
        if k%4==1:
            h=78+int(rng.integers(40,130)); [d.line((x0,y,x1,y),fill=(176,172,158),width=4) for y in range(18,h,7)]; [e.line((x0,y,x1,y),fill=(60,48,30) if lit else (0,0,0),width=4) for y in range(18,h,7)]
        if k%4==2: w=26; xs=(x0,x0+w) if p==0 else (x1-w,x1); d.rectangle((xs[0],16,xs[1],240),fill=(132,60,44)); e.rectangle((xs[0],16,xs[1],240),fill=(110,40,22) if lit else (0,0,0))
        if k%4==3: d.rectangle((x0+20,196,x0+58,240),fill=(26,28,30)); e.rectangle((x0+20,196,x0+58,240),fill=(18,14,8) if lit else (0,0,0))
    d.rectangle((0,244,S,S),fill=(150,144,130)); d.rectangle((16,66,240,70),fill=(60,59,55)); d.rectangle((0,0,S-1,5),fill=(60,59,55))
    at=((k%4)*S,(3-k//4)*S); im.paste(a,at); gl.paste(g,at)
d=ImageDraw.Draw(im); d.rectangle((0,1014,10,1023),fill=(120,116,104)); ImageDraw.Draw(gl).rectangle((0,1008,14,1023),fill=(0,0,0))
c=np.asarray(im); sp=np.where((c[...,2].astype(int)>c[...,0]+8),225,40).astype(np.uint8); o=np.dstack([c,sp]); h=c.astype(float).mean(2); h=(np.abs(c.astype(int)-np.array(FR)).max(2)<6).astype(float); gy,gx=np.gradient(h); nx,ny=-gx*1.2,gy*1.2; q=np.sqrt(nx**2+ny**2+1)
Image.fromarray(o,'RGBA').save(H+'/HQWindow.png'); Image.fromarray(((np.dstack([nx/q,ny/q,1/q])*.5+.5)*255).astype(np.uint8)).save(H+'/HQWindow_NRM.png'); K.dds(H+'/HQWindow'); Image.merge('RGBA',(*gl.split(),Image.new('L',gl.size,255))).save(H+'/HQWindow_GLOW.png'); K.save_dds(H+'/HQWindow_GLOW.png',H+'/HQWindow_GLOW.dds'); print('WINDOWS ok')
