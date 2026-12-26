"""Paints the Atlas (stock-style, no soot). Same two greys and markings as the first one, plus the new cockpit and hold."""
import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H+'/..']; from paintkit import *; from PIL import Image
K=(34,35,37); W1=(52,58,61)
PAL=dict(body=((102,109,111),.12,.4),inner=((112,122,112),.12,.4),dark=((44,46,49),.12,.25),glass=((22,32,42),1.,0),metal=((150,153,157),.5,.4),tyre=((30,30,31),.06,.1),mark=((206,150,28),.15,.5),light=((250,246,230),.7,0),seat=((52,62,54),.06,.15),screen=((14,34,30),.8,0),red=((190,30,22),.6,0),green=((24,150,52),.6,0),panel=((84,89,92),.14,.35),steel=((172,175,178),.6,.3),strap=((150,118,40),.06,.1),net=((92,94,76),.04,.1))
P=Paint(f'{H}/atlas_maps.npz',PAL); x,y,z=P.x,P.y,P.z; N=np.abs(P.n); side=N[...,0]>.6; top=P.n[...,2]>.7; B=P.is_('body'); per=lambda v,p:((v/p+.5)%1-.5)*p
def L(d,m,w=.006): P.line=np.maximum(P.line,np.clip(1.3-np.abs(d)/w,0,1)*m*P.valid)
def flat(ax,v,m,*a):
    'writes on a sloping face as if it stood straight'
    o=P.p[...,ax].copy(); P.p[...,ax]=v; P.text(*a,m); P.p[...,ax]=o
s=np.clip((z-2.6+P.noise((.25,.18,.2),4,2)*1.6)/.9+.5,0,1); up=np.array((78,85,88))/255; lo=np.array((128,136,138))/255; hull=B&(y>-15.5)&(y<12); m=hull&(z<6.4); P.c[m]=(lo*(1-s[...,None])+up*s[...,None])[m]; P.fill(B&(z>=6.4)&(z<9),(78,85,88))
out=(np.abs(x)>1.44)|(y>5.3)|(y<-7.7)|(z>4.1)|(z<.80); sk=B&out&(z<8.3)
for a in(8.2,6.95,5.35,3.7,2.1,.4,-.7,-2.4,-3.95,-5.6,-7.4,-9.4,-11.3,-12.6): L(y-a,sk&(N[...,1]<.8),.009)
for a in(1.15,2.05,3.1,3.9,4.9): L(z-a,sk&side&(y>-9),.008)
L(x,sk&(N[...,2]>.7),.008)
for a in(2.1,.4,-2.4,-3.95,-5.6,5.35):
    for d in(.05,-.05): e=np.abs(y-a-d)<.012; P.riv=np.maximum(P.riv,(e&sk&(np.abs(per(np.arctan2(z-2.6,np.abs(x)+1e-6)*2.2,.11))<.012)).astype(np.float32))
P.fill(B&(y<-12.15)&(y>-12.6)&(z<6),(176,34,26))
for q in(1,-1):
    flat(0,q*1.7,sk&(x*q>1.4)&(z>3.3)&(z<4.05),'KERBIN AIR LIFT',(q*1.7,.9,3.66),(0,q,0),(0,0,1),.27,(34,38,41)); flat(0,q*.6,B&(x*q>.2)&(N[...,2]<.85)&(y<-9)&(y>-11.4),'217',(q*.6,-10.35,4.46),(0,q,0),(0,0,1),.40,(34,38,41)); flat(0,q*.45,B&(x*q>.1)&(N[...,2]<.8)&(y<-10.9)&(y>-12.4),'TAIL ROTOR',(q*.45,-11.65,4.40),(0,q,0),(0,0,1),.12,(196,60,46))
    flat(0,q*1.78,B&(x*q>1.74)&(y>2.3)&(y<3.5),'RESCUE',(q*1.78,2.92,2.02),(0,q,0),(0,0,1),.12,W1); flat(0,q*1.3,sk&(x*q>.5)&(N[...,2]<.85)&(y>7.95)&(y<9.0),'217',(q*1.2,8.45,2.05),(0,q,0),(0,0,1),.0001,W1)
    r=np.hypot(y+2.9,z-3.05); c=sk&side&(x*q>1.3); P.fill(c&(r<.44),W1); P.fill(c&(r<.36),(150,158,158)); a=np.arctan2(y+2.9,z-3.05); P.fill(c&(r<np.maximum(.10,.33-.42*np.abs(((a/(2*np.pi/5)+.5)%1)-.5))),W1)
rim=P.is_('panel')&(z>4.2)&(z<5.4)&(np.abs(x)>.6); P.fill(rim,(70,75,78)); P.fill(P.is_('panel')&(y<-5.3)&(np.abs(x)<.2),(70,76,79))      # intakes, exhausts, drive shaft cover
P.fill(P.is_('dark')&(z>5.9)&(np.hypot(x,y-1)>9.0),(206,150,28)); T=np.sqrt((x+.42)**2+(y+14)**2+(z-7.45)**2); P.fill(P.is_('dark')&(y<-12.9)&(T>1.85)&(z>5.3),(206,150,28))
inn=P.is_('inner'); cab=y>5.45; P.fill(inn&cab,(62,72,68)); L(per(y,1.1),inn&~cab&(N[...,1]<.7)&(z>.9),.012); L(per(z-.85,.8),inn&~cab&side&(z>.9),.010); fl=inn&top&(z<1.1); P.c[fl]*=.62
rp=B&(y<-3.5)&(y>-7.6)&(z<.8)&(np.abs(x)<1.3)&top; P.fill(rp,(74,78,76)); P.c[rp]*=(1+P.noise(45,3)[rp]*.4)[...,None]
# the four screens: horizon, map, engines, hook and hold
sc=P.is_('screen')&(z>1.45)&(z<1.95)&(y>7.4); G0=(.10,.75,.45); W0=(.85,.9,.9)
for i,cx in enumerate((-.80,-.36,.36,.80)):
    u,v=(x-cx)/.178,(z-1.70)/.143; m=sc&(np.abs(u)<1.05); d=np.where(v>0,1,0); g=np.zeros((*x.shape,3),np.float32)
    if i in(0,3): g[:]=np.where((v>.0)[...,None],(.10,.32,.62),(.40,.24,.09)); g[np.abs(v)<.03]=W0; g[(np.abs(np.abs(v)-.36)<.02)&(np.abs(u)<.25)]=W0; g[(np.abs(v)<.05)&(np.abs(np.abs(u)-.42)<.16)]=(.95,.8,.1)
    if i==1: g[:]=(.02,.09,.06); r=np.hypot(u,v); g[(np.abs(r-.45)<.025)|(np.abs(r-.88)<.025)]=(.10,.45,.28); g[(np.abs(u)<.02)|(np.abs(v)<.02)]=(.07,.32,.20); g[np.hypot(u-.3,v-.42)<.08]=(.95,.7,.1); g[(np.abs(u)<.09*(1-v*4))&(v>-.12)&(v<.25)]=W0
    if i==2:
        g[:]=(.03,.06,.07)
        for k,h in enumerate((.55,.52,.7,.35,.8)): c0=-.72+.36*k; g[(np.abs(u-c0)<.10)&(v>-.75)&(v<.75)]=(.08,.16,.17); g[(np.abs(u-c0)<.10)&(v>-.75)&(v<-.75+1.5*h)]=G0 if k!=4 else (.95,.7,.1)
    P.c[m]=g[m]*.5; P.glow[m]=g[m]
    P.sp[m]=.8
P.glow[P.is_('screen')&~sc]=(.05,.45,.35)
for n,c in(('red',(1,.08,.05)),('green',(.08,1,.25)),('light',(1,.95,.85))): P.glow[P.is_(n)]=np.array(c)*(1 if n!='light' else .8)
P.glow[P.is_('light')&(z<3)&(y>5.5)&(y<8)]=(.38,.36,.30); P.glow[P.is_('red')&(y>5)&(y<8)]=(.8,.06,.04); P.glow[P.is_('green')&(y>5)&(y<8)]=(.05,.6,.15)
dirt=np.clip((1.3-z)/1.2,0,1)*(z<1.4)*.22*B; O=H+'/HeavyLift'; P.done(O,ao=.55,dirt=dirt)
q=Image.open(O+'_GLOW.png').convert('RGBA'); q=Image.merge('RGBA',[c.resize((2048,2048),Image.BOX) for c in q.split()]); write_dds(np.asarray(q),O+'_GLOW.dds'); print('PAINT ok',P.valid.mean())
