import json,numpy as np
from PIL import Image,ImageDraw
from scipy.ndimage import gaussian_filter as G, zoom
W,HH=4096,2048; SS=2; H=2.55
ref=json.load(open('ref.json')); sc=json.load(open('scoop.json')); rng=np.random.default_rng(7)
R=ref['ref'];V=ref['v'];n=len(R); half=n//2
def bx(y): return (.004+.992*(H-y)/5.1)*W*SS
def bv(v): return (1-(.255+.74*v))*HH*SS
def side(z,s):
    """v on the body's side at height z, starboard (s=1) or port (-1)."""
    zs=[p[1] for p in R[:half+1]]; v=float(np.interp(z,zs,V[:half+1])); return v if s>0 else 1-v
def topv(x): 
    xs=[p[0] for p in R[half-3:half+1]][::-1]; vs=V[half-3:half+1][::-1]; v=float(np.interp(abs(x),xs,vs)); return v if x>=0 else 1-v
PX=W*SS*.992/5.1                      # pixels per metre
col=Image.new('RGB',(W*SS,HH*SS),(105,108,116)); d=ImageDraw.Draw(col)
line=Image.new('L',col.size,0); dl=ImageDraw.Draw(line)   # grooves
dot=Image.new('L',col.size,0); dd=ImageDraw.Draw(dot)     # fasteners
Y=(226,186,28);K=(24,24,26);WH=(214,214,206);RED=(178,40,36)
BT,BB=bv(1),bv(0)
def ringline(y,w=3): dl.line([(bx(y),BT),(bx(y),BB)],fill=255,width=w)
def bolts(y,k,r=5):
    for i in range(k):
        cy=BT+(i+.5)/k*(BB-BT); dd.ellipse([bx(y)-r,cy-r,bx(y)+r,cy+r],fill=255)
# nose tip slightly darker, sections, band
for y,w in((2.05,3),(1.29,4),(-1.42,4),(-2.28,3),(.62,2)): ringline(y,w)
bolts(1.33,34); bolts(-1.46,34); bolts(-1.38,34)
d.rectangle([bx(1.262),BT,bx(1.215),BB],fill=Y)
for s in(1,-1):
    v=lambda z: bv(side(z,s))
    # pale strips along the nose, side and top corner
    for z in(-.075,.17):
        d.line([(bx(2.03),v(z)),(bx(1.36),v(z))],fill=WH,width=17); dl.line([(bx(2.03),v(z)),(bx(1.36),v(z))],fill=60,width=21)
        dd.ellipse([bx(1.345)-8,v(z)-8,bx(1.345)+8,v(z)+8],fill=255)
    # access panels
    def panel(y0,y1,z0,z1):
        q=[bx(y0),min(v(z0),v(z1)),bx(y1),max(v(z0),v(z1))]; dl.rounded_rectangle(q,14,outline=230,width=3)
        for px in(q[0]+16,q[2]-16):
            for py in(q[1]+16,q[3]-16): dd.ellipse([px-4,py-4,px+4,py+4],fill=255)
    panel(1.72,1.42,.03,.135); panel(-.62,-.9,.02,.13); panel(.55,.28,-.01,.11); panel(-1.6,-1.95,.0,.1)
    def tri(y,z,r,flip=False):
        x,c=bx(y),v(z); k=-1 if (s>0) else 1       # texture runs upside down on one side
        k=k*(-1 if flip else 1); k=-1 if v(.1)<v(0) else 1; k*=-1 if flip else 1
        def T(q): return [(x-q,c-k*q*.75),(x+q,c-k*q*.75),(x,c+k*q)]
        d.polygon(T(r+5),fill=K); d.polygon(T(r-1),fill=Y)
        d.line([(x,c+k*r*.4),(x,c-k*r*.2)],fill=K,width=5); d.ellipse([x-3,c-k*r*.45-3,x+3,c-k*r*.45+3],fill=K)
    tri(1.10,.135,30); tri(1.0,.0,30); tri(.73,-.1,16,True)
    d.line([(bx(1.15),v(.085)),(bx(1.02),v(.085))],fill=K,width=5); d.polygon([(bx(1.17),v(.085)),(bx(1.14),v(.085)-10),(bx(1.14),v(.085)+10)],fill=K)
    d.line([(bx(1.0),v(-.03)),(bx(1.0),v(-.062))],fill=K,width=5)
    d.rectangle([bx(1.1),v(-.105)-11,bx(.84),v(-.105)+11],fill=WH)
    for y in(.33,.18): d.rectangle([bx(y)-16,v(.14)-8,bx(y)+16,v(.14)+8],fill=WH)
    for y,z,r in((.255,.14,17),(-.2,.045,20),(-1.12,.0,18)):
        d.ellipse([bx(y)-r,v(z)-r,bx(y)+r,v(z)+r],outline=K,width=4); dd.ellipse([bx(y)-5,v(z)-5,bx(y)+5,v(z)+5],fill=255)
    d.ellipse([bx(-1.27)-26,v(.1)-26,bx(-1.27)+26,v(.1)+26],fill=WH); q=11
    d.polygon([(bx(-1.27)-q,v(.1)),(bx(-1.27),v(.1)-q),(bx(-1.27)+q,v(.1)),(bx(-1.27),v(.1)+q)],fill=RED)
    d.ellipse([bx(-1.93)-20,v(-.05)-20,bx(-1.93)+20,v(-.05)+20],fill=(14,14,15))
# top: lugs, wing slots, spine line
for y in(.38,-.38):
    for off in(-9,9): dd.ellipse([bx(y)-9,bv(.5)+off*3-9,bx(y)+9,bv(.5)+off*3+9],fill=255)
    dl.rounded_rectangle([bx(y)-42,bv(.5)-55,bx(y)+42,bv(.5)+55],12,outline=230,width=3)
for s in(1,-1):
    a,b=sorted((bv(topv(s*.03)),bv(topv(s*.155)))); dl.rounded_rectangle([bx(.09),a,bx(-1.55),b],14,outline=255,width=4)
    d.rounded_rectangle([bx(-.24),a+8,bx(-1.5),b-8],12,fill=(62,64,69))
# engine fairing strip
sx=lambda y:(.006+.54*(.1-y)/2.55)*W*SS; sv=lambda v:(1-v)*HH*SS
S=sc['ring'];SV=sc['v'];h=len(S)//2
for s in(1,-1):
    f=lambda z:(lambda v: v if s>0 else SV[0]+SV[-1]-v)(float(np.interp(z,[p[1] for p in S[:h]],SV[:h])))
    for i in range(13): x=sx(-.09-i*.108);y=sv(f(-.082)); dd.ellipse([x-8,y-8,x+8,y+8],fill=255)
    for i in range(5): x=sx(-1.42);y=sv(f(-.08-i*.045)); dd.ellipse([x-5,y-5,x+5,y+5],fill=255)
dl.line([(sx(-1.45),sv(.227)),(sx(-1.45),sv(.012))],fill=255,width=4)
mid=(SV[0]+SV[-1])/2; b=sv(SV[0]);
dl.rounded_rectangle([sx(-.5),sv(SV[0]+.018),sx(-1.0),sv(SV[0]+.003)],8,outline=220,width=3)
# wings and fins
def U(x):return x*W*SS
dl.line([(U(.565),sv(.150)),(U(.825),sv(.150))],fill=200,width=3); dl.line([(U(.565),sv(.043)),(U(.825),sv(.043))],fill=200,width=3)
for x in(.60,.70,.80): dl.line([(U(x),sv(.225)),(U(x),sv(.012))],fill=130,width=2)
for yy in(.098,.04):
    x=U(.965);y=sv(yy); d.polygon([(x-22,y-18),(x+22,y-18),(x,y+22)],fill=WH); d.polygon([(x-12,y-11),(x+12,y-11),(x,y+12)],fill=RED)
d.rectangle([U(.832),sv(.232),U(.98),sv(.136)],fill=(9,9,10))
down=lambda im:np.asarray(im.resize((W,HH),Image.LANCZOS)).astype(np.float32)
c=down(col)/255; ln=down(line)/255; dt=down(dot)/255
ao=np.asarray(Image.open('ao.png').convert('L').resize((W,HH),Image.BICUBIC)).astype(np.float32)/255
def noise(sy,sx): a=G(rng.standard_normal((HH//4,W//4)),(sy,sx)); a/=a.std(); return zoom(a,4,order=1)
grime=noise(2,28)*.5+noise(10,10)*.5; fine=rng.standard_normal((HH,W))
paint=np.ones((HH,W))*1.0+grime*.022+G(fine,.8)*.018
soot=G(np.maximum(ln,dt),(1.2,5)); streak=G(dt,(1.5,16))*2.2
yy,xx=np.mgrid[0:HH,0:W]; body=yy<HH*.745; pos=(xx/W-.004)/.992*5.1
rear=np.where(body,np.clip((pos-4.55)/.55,0,1)**2,0); nose=np.where(body,np.clip((.52-pos)/.02,0,1),0)
out=c*paint[...,None]; out*=(1-.5*np.clip(soot,0,1)-.18*np.clip(streak,0,1))[...,None]
out*=(1-.75*np.clip(ln,0,1)*.8-.7*dt*.8)[...,None]; out*=(1-.55*rear-.16*nose)[...,None]
out*=(.35+.65*np.clip(ao,0,1)**1.1)[...,None]
spec=np.clip(.30+grime*.03-.2*ln+.12*dt-.2*rear-.12*nose,0.03,1); dark=c.mean(2)<.06; spec[dark]=.02
Image.fromarray((np.dstack([np.clip(out,0,1),spec])*255).astype(np.uint8),'RGBA').save('StormShadow.png')
h=-ln*1.0-dt*.8+G(fine,1.2)*.05+grime*.05; h=G(h,.7)
gy,gx=np.gradient(h); N=np.dstack([-gx*1.6,gy*1.6,np.ones_like(h)]); N/=np.linalg.norm(N,axis=2)[...,None]
Image.fromarray(((N*.5+.5)*255).astype(np.uint8)).save('StormShadow_NRM.png')

# ---- DDS with mipmaps for KSP (stored bottom-up; normal map as DXT5nm)
import io,struct
def dds(arr,name):
    im=Image.fromarray(arr[::-1].copy(),'RGBA'); blobs=[];n=0
    while 1:
        w,h=im.size; p=Image.new('RGBA',(max(4,w),max(4,h))); p.paste(im.resize(p.size) if p.size!=im.size else im)
        f=io.BytesIO(); p.save(f,'DDS',pixel_format='DXT5'); b=f.getvalue()
        if n==0: head=bytearray(b[:128])
        blobs.append(b[128:128+p.size[0]*p.size[1]]); n+=1
        if w==1 and h==1: break
        im=im.resize((max(1,w//2),max(1,h//2)),Image.BOX)
    struct.pack_into('<I',head,8,0x1|0x2|0x4|0x1000|0x20000|0x80000); struct.pack_into('<I',head,20,arr.shape[0]*arr.shape[1]); struct.pack_into('<I',head,28,n)
    struct.pack_into('<I',head,108,0x1000|0x400000|0x8)
    assert head[84:88]==b'DXT5',head[84:88]; open(name,'wb').write(bytes(head)+b''.join(blobs))
a=np.asarray(Image.open('StormShadow.png')); dds(a,'StormShadow.dds')
q=np.asarray(Image.open('StormShadow_NRM.png')); dds(np.dstack([np.full(q.shape[:2],255,np.uint8),q[...,1],q[...,1],q[...,0]]),'StormShadow_NRM.dds')
