# Stock-style paint for the Storm Shadow: big clean panels, soft bevelled edges, chunky rivets. All painted here from scratch.
import json,numpy as np
from PIL import Image,ImageDraw
from scipy.ndimage import gaussian_filter as G, zoom, shift
src=open('paint_real.py').read(); W,HH,SS=2048,1024,4; H=2.55
ref=json.load(open('ref.json')); sc=json.load(open('scoop.json')); rng=np.random.default_rng(3)
exec(src[src.index("R=ref['ref']"):src.index('PX=')])          # shared helpers: bx, bv, side, topv
LIGHT=(186,188,188);MID=(138,142,146);DARK=(70,73,78);ORANGE=(214,128,36);WH=(222,222,216);K=(30,31,34)
col=Image.new('RGB',(W*SS,HH*SS),LIGHT); d=ImageDraw.Draw(col)
line=Image.new('L',col.size,0); dl=ImageDraw.Draw(line); dot=Image.new('L',col.size,0); dd=ImageDraw.Draw(dot)
BT,BB=bv(1),bv(0); LW=11
def ringline(y,w=LW): dl.line([(bx(y),BT),(bx(y),BB)],fill=255,width=w)
def rivets(y,k,r=11):
    for i in range(k): cy=BT+(i+.5)/k*(BB-BT); dd.ellipse([bx(y)-r,cy-r,bx(y)+r,cy+r],fill=255)
def box(im,y0,y1,a,b,**k): a,b=sorted((bv(a),bv(b))); im.rounded_rectangle([bx(y0),a,bx(y1),b],26,**k)
for s in(1,-1):                                                 # darker belly below the chine
    a,b=sorted((bv(0 if s>0 else 1),bv(side(-.05,s)))); d.rectangle([bx(2.05),a,bx(-2.55),b],fill=MID)
    dl.line([(bx(2.0),bv(side(-.05,s))),(bx(-2.3),bv(side(-.05,s)))],fill=255,width=LW)
d.rectangle([bx(2.55),BT,bx(2.02),BB],fill=DARK)               # nose cap
d.rectangle([bx(-2.2),BT,bx(-2.55),BB],fill=DARK)              # tail ring
d.rectangle([bx(1.29),BT,bx(1.17),BB],fill=ORANGE)
for y in(2.02,1.29,1.17,.52,-.35,-1.42,-2.2): ringline(y)
for y,k in((1.36,18),(1.10,18),(-1.35,18),(-1.49,18)): rivets(y,k)
for s in(1,-1):
    v=lambda z:side(z,s)
    for y0,y1,c in((1.02,.62,None),(.42,-.02,MID),(-.45,-.9,None),(-.98,-1.28,MID),(-1.58,-2.0,None)):
        if c: box(d,y0,y1,v(.015),v(.13),fill=c)
        box(dl,y0,y1,v(.015),v(.13),outline=255,width=LW-1)
        for y in(y0-.045,y1+.045):
            for z in(.04,.105): cy=bv(v(z)); dd.ellipse([bx(y)-9,cy-9,bx(y)+9,cy+9],fill=255)
    box(d,1.85,1.5,v(-.03),v(.1),fill=WH); box(dl,1.85,1.5,v(-.03),v(.1),outline=255,width=LW-1)
    up=-1 if bv(v(.1))<bv(v(0)) else 1; x,c,q=bx(.82),bv(v(.068)),46   # one simple warning triangle
    d.polygon([(x-q-9,c-up*(q*.75+6)),(x+q+9,c-up*(q*.75+6)),(x,c+up*(q+12))],fill=K); d.polygon([(x-q+6,c-up*(q*.75-4)),(x+q-6,c-up*(q*.75-4)),(x,c+up*(q-8))],fill=(232,184,44))
    d.line([(x,c+up*18),(x,c-up*8)],fill=K,width=10); d.ellipse([x-6,c-up*21-6,x+6,c-up*21+6],fill=K)
    a,b=sorted((bv(topv(s*.03)),bv(topv(s*.155)))); d.rounded_rectangle([bx(-.24),a,bx(-1.55),b],22,fill=DARK); dl.rounded_rectangle([bx(.09),a,bx(-1.55),b],22,outline=255,width=LW)
for y in(.38,): dl.rounded_rectangle([bx(y)-90,bv(.5)-90,bx(y)+90,bv(.5)+90],24,outline=255,width=LW)
sx=lambda y:(.006+.54*(.1-y)/2.55)*W*SS; sv=lambda v:(1-v)*HH*SS   # engine fairing
S=sc['ring'];SV=sc['v'];h=len(S)//2
d.rectangle([0,sv(.24),W*SS*.552,sv(0)],fill=MID); d.rectangle([sx(.12),sv(.24),sx(-.12),sv(0)],fill=ORANGE)
for y in(-.12,-.72,-1.42): dl.line([(sx(y),sv(.235)),(sx(y),sv(0))],fill=255,width=LW)
for s in(1,-1):
    f=lambda z:(lambda v:v if s>0 else SV[0]+SV[-1]-v)(float(np.interp(z,[p[1] for p in S[:h]],SV[:h])))
    for i in range(9): x,y=sx(-.2-i*.145),sv(f(-.095)); dd.ellipse([x-11,y-11,x+11,y+11],fill=255)
    a,b=sorted((sv(f(-.13)),sv(f(-.24)))); d.rounded_rectangle([sx(-.82),a,sx(-1.32),b],22,fill=LIGHT); dl.rounded_rectangle([sx(-.82),a,sx(-1.32),b],22,outline=255,width=LW-1)
U=lambda x:x*W*SS                                               # wings and fins
d.rectangle([U(.56),sv(.235),U(.83),sv(.005)],fill=LIGHT); d.rectangle([U(.79),sv(.235),U(.83),sv(.005)],fill=ORANGE)
d.rectangle([U(.83),sv(.13),W*SS,sv(0)],fill=MID); d.rectangle([U(.955),sv(.13),W*SS,sv(0)],fill=ORANGE)
for x in(.62,.705,.79): dl.line([(U(x),sv(.235)),(U(x),sv(.005))],fill=255,width=LW-2)
for y in(.150,.043): dl.line([(U(.565),sv(y)),(U(.825),sv(y))],fill=255,width=LW-2)
dl.line([(U(.955),sv(.13)),(U(.955),sv(0))],fill=255,width=LW-2)
for y in(.085,.032): dl.line([(U(.835),sv(y)),(U(.99),sv(y))],fill=255,width=LW-2)
d.rectangle([U(.832),sv(.232),U(.985),sv(.136)],fill=(15,15,17))
down=lambda im:np.asarray(im.resize((W,HH),Image.LANCZOS)).astype(np.float32)
c=down(col)/255; ln=np.clip(down(line)/255,0,1); dt=np.clip(down(dot)/255,0,1)
ao=np.asarray(Image.open('ao.png').convert('L').resize((W,HH),Image.BICUBIC)).astype(np.float32)/255
def noise(sy,sx): a=G(rng.standard_normal((HH//4,W//4)),(sy,sx)); a/=a.std(); return zoom(a,4,order=1)
black=c.mean(2)<.09
edge=G(ln,3.2)*2; hi=np.clip(shift(G(ln,1.0),(2.2,1.6),order=1)-ln,0,1); rh=np.clip(shift(G(dt,.8),(-1,-1),order=1)-shift(G(dt,.8),(1,1),order=1),-1,1)
brush=noise(3,9)*.5+noise(9,4)*.5
out=c*(1+brush*.022)[...,None]
out*=(1-.26*np.clip(edge,0,1))[...,None]                        # soft dark bevel either side of a joint
out*=(1-.72*ln)[...,None]; out+=(.20*hi*(~black))[...,None]     # the joint itself, with a bright lower lip
out*=(1-.25*np.clip(G(dt,2)*1.6,0,1))[...,None]; out+=(.22*rh)[...,None]
yy,xx=np.mgrid[0:HH,0:W]; body=yy<HH*.745; pos=(xx/W-.004)/.992*5.1
out*=(1-.35*np.where(body,np.clip((pos-4.8)/.3,0,1)**2,0))[...,None]
out*=(.5+.5*np.clip(ao,0,1))[...,None]
spec=np.clip(.22+brush*.02-.15*ln+.1*hi,.02,1); spec[black]=.02
Image.fromarray((np.dstack([np.clip(out,0,1),spec])*255).astype(np.uint8),'RGBA').save('StormShadow.png')
hgt=G(-ln*1.0+dt*.9,1.0); gy,gx=np.gradient(hgt); N=np.dstack([-gx*2.2,gy*2.2,np.ones_like(hgt)]); N/=np.linalg.norm(N,axis=2)[...,None]
Image.fromarray(((N*.5+.5)*255).astype(np.uint8)).save('StormShadow_NRM.png')
exec(src[src.index('# ---- DDS with'):])
