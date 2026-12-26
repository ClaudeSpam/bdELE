"""paint.py <plane>: paints the baked maps. Every piece is painted in its place on the aircraft, so lines and patches run across the gaps."""
import sys,os,json; sys.path[:0]=['D:/KSP_Dev/blender/jets','D:/KSP_Dev/blender']; from paintkit import *; pl=sys.argv[1]; H=f'D:/KSP_Dev/blender/{pl}/'; R=json.load(open(H+'rig.json')); AW=json.load(open(H+'away.json')); TW=pl=='twin45'
T=dict(top=(138,146,155),pat=(101,110,122),low=(172,178,183),rad=(121,127,133),lead=(118,125,133),let=(56,62,71),deep=(62,67,75)) if TW else dict(top=(104,122,141),pat=(68,82,99),low=(165,175,183),rad=(63,68,75),lead=(86,97,110),let=(226,226,218),deep=(48,55,64))
S=dict(skin=(T['top'],.20,.35),panel=((112,119,127),.22,.4),glass=((38,46,50),.95,.03) if TW else ((52,46,34),.95,.03),petal=((104,98,92),.5,.5),duct=((205,207,205),.18,.1),dark=((34,35,38),.15,.1),black=((26,27,30),.15,.1),bay=((214,214,206),.12,.08),bayrib=((184,184,174),.15,.12),steel=((150,153,158),.5,.3),chrome=((208,211,215),.95,.05),gearw=((222,223,219),.25,.3),tyre=((31,31,33),.06,.05),hub=((206,207,203),.25,.3),lamp=((252,246,226),.5,0),navred=((196,34,26),.7,0),navgrn=((34,164,70),.7,0),orange=((204,104,40),.2,.1),yellow=((222,178,40),.2,.2),tub=((96,104,108),.12,.2),dash=((40,42,46),.1,.2),seat=((66,72,54),.06,.1),shell=((74,78,82),.22,.4),sensor=((20,24,34),1,0),portin=((196,196,188),.12,.3),portguide=((222,178,40),.15,.4),screen=((16,40,34),.7,0),hazard=((222,176,44),.18,.2),burner=((58,52,48),.3,.2),blade=((132,136,142),.5,.3),metal=((158,161,165),.6,.4),metal2=((88,92,96),.4,.4),hudglass=((90,120,110),.9,0),belt=((150,140,104),.08,.1),brake=((66,62,60),.35,.3),cut=((90,90,90),.1,0),aplate=((58,64,54),.35,.4),aesa=((186,152,92),.5,.3),cool=((52,104,170),.25,.4),radin=((176,160,124),.10,.10),frame=((60,64,70),.2,.3))
class D(dict):
    def __missing__(s,k): print('no colour for',k); return ((150,0,150),.1,0)
P=Paint(H+f'{pl}_maps.npz',D(S)); x,y,z=[P.p[...,i].copy() for i in range(3)]; up=P.n[...,2]; away=x<-15
from PIL import Image,ImageDraw
U=np.load(H+'uv.npz'); sh=x.shape; ix=Image.new('L',(sh[1],sh[0]),0); dr=ImageDraw.Draw(ix)
for w_ in(7,0):         # first a wide rim round every piece, then the pieces themselves
    for i,g in enumerate(U.files):
        for t in U[g]: q=[(float(u*sh[1]),float((1-v)*sh[0])) for u,v in t]; dr.line(q+q[:1],fill=i+1,width=w_) if w_ else dr.polygon(q,fill=i+1)
ix=np.array(ix); iy=ix[::-1]; ix=iy if np.mean(x[iy>0]<-15)>np.mean(x[ix>0]<-15) else ix; print('pieces found',np.mean(x[ix>0]<-15))
for i,g in enumerate(U.files): m=(ix==i+1)&away; a,b,c=AW.get(g,(0,0,0)); x[m]-=a; y[m]-=b; z[m]-=c
P.p=np.stack((x,y,z),2); P.x,P.y,P.z=x,y,z; ax=np.abs(x); sk=P.is_('skin'); W=.0055
def L(d,m,k=1.): P.line=np.maximum(P.line,np.clip(1.3-np.abs(d)/(W*k),0,1)*m*P.valid)
def rows(d,al,m,off=.032,per=.08,r=.0042):
    for q in(off,-off): P.riv=np.maximum(P.riv,np.clip(1.5-np.hypot(d-q,((al/per%1)-.5)*per)/r,0,1)*m*P.valid*.7)
wing=np.array(R['plan']['wing']); le=lambda a:np.interp(a,wing[:,0],wing[:,1]); te=lambda a:np.interp(a,wing[:,0],wing[:,2]); wr=1.33 if TW else .72; tipz=R['plan']['wingz']
fin=np.array(R['plan']['fin']); fz=.62 if TW else .56; F=sk&(z>fz)&(y<-1.6)&((ax>.85)|(not TW)); onw=sk&(ax>wr)&(np.abs(z-tipz)<.24)&~F&(y<le(ax)+.1)&(y>te(ax)-.1); st=np.array(R['plan']['stab']); sr=st[0][0]; stab=sk&(ax>sr-.02)&(y<st[0][1]+.06)&(z<.1)&~onw&(ax<st[-1][0]+.05)&((y<te(ax)-.05)); fus=sk&~onw&~F&~stab
# colours: light below, two tones above with soft-edged patches
nz=P.noise((.42,.30,.42),5,2); _v=nz[sk&(up>.2)]; tone=(nz-np.percentile(_v,58))/_v.std()     # the darker tone covers about two fifths
low=(up<-.12)&~F; P.fill(sk&low,T['low'])
def blend(m,col,k): k=(np.clip(k,0,1)*m*P.valid)[...,None]; P.c=P.c*(1-k)+np.array(col,np.float32)/255*k
blend(sk&~low,T['pat'],tone*(4 if TW else 14)); side=np.clip((-.05-z+.16*P.noise(1.1,9,1))*14,0,1); blend(fus&(up<.55)&~low,T['low'],side)
nose=R['nose']; P.fill(fus&(y>nose-1.05),T['rad'],.3); L(y-(nose-1.05),fus,1.3); L(y-(nose-.42),fus,.6); P.fill(fus&(y>nose-.05),(150,153,158),.6)
# fuselage frames and stringers
for q in((4.35,3.75,1.55,.95,.15,-.62,-2.75,-3.5,-4.3) if TW else (4.3,3.75,1.75,1.0,.2,-.75,-2.2,-3.1,-4.0)): m=fus&~((ax<.45)&(y>1.6)&(z>.4)); L(y-q,m); rows(y-q,np.arctan2(z,ax)*.6+ax*.3,m&(up>-.95))
L(z-.12,fus&(y>(3.0 if TW else 2.9))&(y<nose-1.05)&(np.abs(up)<.75)); L(z+.36,fus&(y<1.4)&(y>-4.2)&(np.abs(up)<.75)); L(ax-.30,fus&(up>.5)&(y<1.4)&(y>-4.6)); rows(ax-.30,y,fus&(up>.5)&(y<1.4)&(y>-4.6))
def pan(x0,x1,y0,y1,w,col=None,sk_=0,riv=1,u=None):
    u=ax if u is None else u; v=y-sk_*(u-x0); d=np.maximum(np.maximum(x0-u,u-x1),np.maximum(y0-v,v-y1)); col is not None and P.fill(w&(d<0),col); L(d,w); riv and [rows(u-e,v,w&(v>y0)&(v<y1),.026,.07) for e in(x0,x1)]
tp=fus&(up>.45); bt=fus&(up<-.45); 
pan(.05,.24,-1.7,-1.1,tp,T['lead']); pan(.36,.58,-.4,.55,tp); pan(.36,.60,-2.3,-1.2,tp,T['lead']); pan(.05,.25,-3.2,-2.4,tp); pan(.10,.34,4.5,4.95,bt); pan(.28,.48,1.35,1.75,bt); pan(.08,.3,-3.7,-3.0,bt)
sidey=fus&(np.abs(up)<.55); [pan(a,b,c,d,sidey,col,0,1,z) for a,b,c,d,col in((-.10,.14,3.15,3.65,T['top']),(-.32,-.02,.35,.85,None),(-.30,-.08,-1.9,-1.45,None),(-.30,.02,-3.3,-2.6,T['lead']))]
# wing: leading edge band, two spars, ribs along the flight line, panels
f=(le(ax)-y); b=(y-te(ax)); ch=f+b; A,B_=(1.6,4.40) if TW else (1.05,3.98)
P.fill(onw&(f<.085),T['lead'],.35); L(f-.085,onw&(ax>A)); [ (L(f-ch*k,onw&(ax>wr+.05)&(b>.42)),rows(f-ch*k,ax,onw&(ax>wr+.05)&(b>.42))) for k in(.30,.56)]
for q in((1.62,2.15,2.75,3.40,4.10) if TW else (1.2,1.8,2.33,3.0,3.68)): L(ax-q,onw&(f>.10)); rows(ax-q,y,onw&(f>.10)&(b>.45))
pan(1.75 if TW else 1.3,2.05 if TW else 1.65,-2.0,-1.62,onw&(up>.3),T['lead']); pan(2.9 if TW else 2.45,3.25 if TW else 2.85,-2.05,-1.75,onw&(up<-.3)); P.fill(onw&(ax>B_),T['lead'])
wl=onw&(up>.3); wk=np.abs(ax-(wr+.17))<.006; P.fill(wl&wk&(f>.25)&(b>.65),T['let'])
# fins: root line, spar, rib lines, coloured tip band
fh=(z-fin[0][0]*0-(.15 if TW else .30)); hh=np.clip(fh/(2.15 if TW else 2.35),0,1); fl=np.interp(hh,(0,.5,1),fin[:,1]); fr=np.interp(hh,(0,.5,1),fin[:,2]); L((fl-y)-.10,F); P.fill(F&(fl-y<.10),T['lead'],.35); L((fl-y)-(fl-fr)*.36,F&(hh<.95)); rows((fl-y)-(fl-fr)*.36,z,F&(hh<.93)); [L(hh*2.2-k,F) for k in(.62,1.15,1.72)]
band=F&(hh>.79)&(hh<.90); P.fill(band,(34,78,140) if TW else (178,42,34)); [L((hh-k)*2.2,F) for k in(.79,.90)]; P.fill(F&(hh>=.955),T['deep'])
sf=np.interp(ax,st[:,0],st[:,1])-y; P.fill(stab&(sf<.07),T['lead'],.35); L(sf-.07,stab); L(sf-.42,stab); rows(sf-.42,ax,stab); L(ax-(sr+st[-1][0])/2,stab)
# intake lips, exhaust heat colour, port and door marks
if TW: ip=y-(2.55-.42*(z+.38)/-.5*-1); P.fill(fus&(ax>.38)&(z<.12)&(y>2.02+.84*(-(z+.38)))&(y>1.6)&(z<.13)&(ax>.62),T['lead'])
pt=P.is_('petal'); P.c[pt]*=(1+.35*P.noise((9,1.2,9),3,2))[pt][:,None]; k=np.clip((R['engend']+.75-y)/.75,0,1); blend(pt,(86,74,66),k*.5)
hz=P.is_('hazard'); P.fill(hz&(((x+y+z)*22%1)<.5),(30,30,32)); px=R['port'][1]; g=sk&(z>.4)&(up>.6)&(ax<.22)&(np.abs(y-px)<.60); d=np.maximum(ax-.185,np.abs(y-(px+.19))-.40); P.fill(g&(np.abs(d)<.010),T['let']); 
# words and numbers, each side its own
def say(t,p,s,h,col=None,where=None,glow=0): P.text(t,(s*p[0],p[1],p[2]),(0,s,0) if s<0 else (0,1,0),(0,0,1),h,col or T['let'],fus&(x*s>0) if where is None else where&(x*s>0))
side=lambda s:(0,-1,0) if s<0 else (0,1,0)
def word(t,p,s,h,col=None,w=None):
    """reads from left to right for someone standing beside the aircraft"""
    q=np.array((s*p[0],p[1],p[2]),np.float32); m=(fus if w is None else w)&(x*s>0)&(np.abs(P.n[...,0])>.35); keep=P.p[...,0].copy(); P.p[...,0]=q[0]; P.text(t,q,(0,s,0),(0,0,1),h,col or T['let'],m); P.p[...,0]=keep
num='07' if TW else '23'
for s in(1,-1):
    word(num,(.5,4.05,.02),s,.30); word('RESCUE',(.5,3.42,.30),s,.045,(214,176,60)); word('DANGER',(.5,2.02 if TW else 2.75,-.12 if TW else -.70),s,.05,(196,52,36)); word('JET INTAKE',(.5,2.02 if TW else 2.75,-.19 if TW else -.77),s,.04,(196,52,36)); P.text('NO STEP',(s*(2.45 if TW else 2.0),-2.25,.2),(1,0,0),(0,1,0),.055,T['let'],onw&(up>.3)&(x*s>0)); word(('KAF 1' if TW else 'KAF 2')+num,(1.0,(-3.30 if TW else -2.76),(.15+.80 if TW else .3+.62)),s,.17,None,F&(P.n[...,0]*s>.35)); word('FUEL',(1.3,R['fuel'][0][1],R['fuel'][0][2]+.14),s,.045,(214,176,60)) if s==R['fuel'][1] else None
P.glow[P.is_('lamp')]=(1,.95,.82); P.glow[P.is_('navred')]=(.9,.08,.05); P.glow[P.is_('navgrn')]=(.05,.8,.2); P.glow[P.is_('screen')]=(.03,.16,.11)
P.done(H+pl,ao=.55,brush=.025); print('PAINT ok')
