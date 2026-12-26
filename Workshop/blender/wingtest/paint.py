"""Paint seen from above: colour + height + shine, in plan view of each wing."""
from PIL import Image,ImageDraw,ImageFont,ImageFilter
import numpy as np,random,math,sys; sys.path.insert(0,'.')
S=2400; O='D:/KSP_Dev/blender/wingtest/'; FT='C:/Windows/Fonts/bahnschrift.ttf'
def sheet(box): x0,y0,w=box; return lambda x,y:((x-x0)/w*S,(1-(y-y0)/w)*S)
def save(n,col,hgt,rgh): Image.fromarray(np.uint8(np.clip(col,0,255))).save(O+n+'_c.png'); hgt.filter(ImageFilter.GaussianBlur(.8)).save(O+n+'_h.png'); Image.fromarray(np.uint8(np.clip(rgh,0,255))).save(O+n+'_r.png')
def noise(seed,k):
    r=np.random.default_rng(seed); a=np.zeros((S,S))
    for q,w in((k,1),(k*3,.5),(k*9,.25)): a+=w*np.asarray(Image.fromarray(np.float32(r.random((q,q)))).resize((S,S),Image.BICUBIC))
    return (a-a.mean())/a.std()
C=lambda a,b,t:a+(b-a)*t
def lines(px,ll,w=3,d=70,riv=True):
    h=Image.new('L',(S,S),128); g=ImageDraw.Draw(h); m=Image.new('L',(S,S),0); k=ImageDraw.Draw(m)
    for a,b in ll:
        p,q=px(*a),px(*b); g.line([p,q],fill=128-d,width=w); k.line([p,q],fill=255,width=w); L=math.dist(p,q)
        if riv and L>60:
            u=((q[0]-p[0])/L,(q[1]-p[1])/L)
            for i in range(1,int(L/17)):
                for s in(-9,9): x,y=p[0]+u[0]*i*17-u[1]*s,p[1]+u[1]*i*17+u[0]*s; g.ellipse((x-1.6,y-1.6,x+1.6,y+1.6),fill=165); k.ellipse((x-1.6,y-1.6,x+1.6,y+1.6),fill=70)
    return h,np.asarray(m)/255.
def text(px,x,y,s,size,rot,col,img): f=ImageFont.truetype(FT,size); t=Image.new('L',(int(f.getlength(s))+20,size+20),0); ImageDraw.Draw(t).text((10,5),s,font=f,fill=255); t=t.rotate(rot,expand=True,resample=Image.BICUBIC); p=px(x,y); img.paste(Image.new('RGB',t.size,col),(int(p[0]-t.width/2),int(p[1]-t.height/2)),t)
# ---- Stormhammer
SPAN=4.95; X0=1.45
def edge(s): return C(.62,-1.45,s/4.6),C(-1.95,-2.62,s/4.6)
def at(s,f): a,b=edge(s); return X0+s,a-(a-b)*f
px=sheet((.9,-3.4,7.0)); L=[]
for f,s0,s1 in((.17,.2,4.45),(.40,.2,4.7),(.69,.62,4.02),(.55,1.0,3.6)): L.append((at(s0,f),at(s1,f)))
for s,f0,f1 in((.62,.12,.735),(1.25,.17,.40),(1.72,.0,.55),(2.32,.17,.69),(2.87,.0,.40),(3.30,.40,.69),(3.6,.17,.55),(4.02,.0,.735),(4.42,.05,.95)): L.append((at(s,f0),at(s,f1)))
for s0,s1 in((1.0,1.95),(2.0,2.8),(2.85,3.6)): L+=[(at(s0,.55),at(s0,.69)),(at(s1,.55),at(s1,.69))]                       # spoilers
GL=[(1.35,2.3),(1.62,1.2),(1.62,-1.5),(1.30,-2.7)]; L+=[(GL[0],GL[1]),(GL[1],GL[2]),(GL[2],GL[3]),((1.0,1.2),(1.95,.72)),((1.0,-1.5),(1.9,-1.6)),((1.0,.2),(1.62,.2))]
h,m=lines(px,L); base=np.ones((S,S,3))*np.array((104,109,115.)); yy,xx=np.mgrid[0:S,0:S]; X=.9+xx/S*7; Y=-3.4+(1-yy/S)*7
wave=Y+.55*np.sin(X*1.15)+.10*noise(3,5); base[(wave<-.95)&(wave>-9)]=(76,81,88); n=noise(1,9)[...,None]; base+=n*1.6
im=Image.fromarray(np.uint8(np.clip(base,0,255))); d=ImageDraw.Draw(im)
for a,b in(((.75,.42),(1.9,.42)),((.75,.53),(1.9,.53))): d.line([px(*at(*a)),px(*at(*b))],fill=(52,60,70),width=5)
for s in(1.2,2.1,3.2): text(px,*at(s,.63),'NO STEP',24,-14,(150,160,170),im)
q=px(*at(3.35,.30)); r=95; d.ellipse((q[0]-r,q[1]-r,q[0]+r,q[1]+r),outline=(118,130,144),width=9); d.regular_polygon((*q,62),5,fill=(118,130,144))
for f,s in((.27,1.0),(.27,2.05),(.27,2.7),(.47,1.4),(.47,2.6)): x,y=px(*at(s,f)); d.ellipse((x-17,y-17,x+17,y+17),outline=(56,64,75),width=3); ImageDraw.Draw(h).ellipse((x-17,y-17,x+17,y+17),outline=80,width=3)
c=np.asarray(im).astype(float); c*=1-.45*m[...,None]; wear=np.asarray(Image.fromarray(np.uint8(m*255)).filter(ImageFilter.GaussianBlur(9)))/255.; c+=(wear*np.clip(noise(8,40),0,2)*22)[...,None]; save('storm',c,h,118+noise(4,12)*9+m*60)
# ---- faceted wing: few seams, saw-tooth ends
px=sheet((-1.5,-5.0,10.3)); L=[]
def zig(a,b,n,w):
    a,b=np.array(a,float),np.array(b,float); u=(b-a)/n; v=np.array((-u[1],u[0]))/np.hypot(*u)*w; P=[a]
    for i in range(n): P+=[a+u*(i+.5)+v,a+u*(i+1)]
    return [(tuple(p),tuple(q)) for p,q in zip(P,P[1:])]
f=lambda t,s:(4.0*t,C(C(3.0,-3.05,t),C(-2.05,-4.7,t),s))
L+=zig(f(.30,.32),f(.30,.80),7,.09)+zig(f(.62,.30),f(.62,.80),5,.09)+zig((-1.1,2.6),(-.2,1.5),4,.08)+zig((-1.1,-.9),(-.1,-1.2),4,.08)+[(f(.05,.80),f(.30,.80)),(f(.30,.80),f(.62,.80))]
h,m=lines(px,L,3,60,False); base=np.ones((S,S,3))*np.array((41,43,47.))+noise(2,8)[...,None]*1.1; im=Image.fromarray(np.uint8(base)); d=ImageDraw.Draw(im); text(px,1.75,-1.3,'07',120,124,(74,77,83),im); text(px,.9,-1.95,'NO STEP',26,147,(92,95,100),im)
for t in(.15,.40,.72): q=px(*f(t,.16)); d.polygon([(q[0],q[1]-13),(q[0]+11,q[1]+8),(q[0]-11,q[1]+8)],outline=(95,60,55))
c=np.asarray(im).astype(float)*(1-.4*m[...,None]); save('facet',c,h,165+noise(5,14)*7)
# ---- old-style paint for the old faceted wing: one colour and an even grid, as the old painter does
L=[((x,-5),(x,5.2)) for x in np.arange(-1.2,4.2,.7)]+[((-1.5,y),(4.3,y)) for y in np.arange(-4.6,5.2,.8)]; h,m=lines(px,L,3,60,False); c=np.ones((S,S,3))*np.array((41,43,47.))*(1-.4*m[...,None]); save('facetold',c,h,np.ones((S,S))*150)
