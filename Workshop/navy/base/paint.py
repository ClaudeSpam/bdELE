import sys,os,json,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/../../blender']
from paintkit import *
g_=lambda *a:a
PAL=dict(slab=((150,147,138),.05,.0),conc=((158,154,143),.05,.25),conc2=((118,115,107),.05,.22),yellow=((214,162,34),.18,.45),steel=((104,108,112),.35,.4),dark=((36,37,40),.12,.15),lamp=((255,246,220),.4,0),rail=((104,98,92),.5,.4),mesh=((128,131,133),.2,0),inner=((176,176,164),.05,.15),glass=((46,60,70),1.,0),screen=((18,40,36),.6,0),metal=((150,153,156),.45,.4),white=((214,213,205),.15,.3),door=((78,96,108),.18,.45),clad=((126,140,150),.18,.3),roof=((92,110,122),.15,.3),red=((168,42,32),.2,.4),crate=((128,104,66),.05,.35),pile=((112,88,60),.05,.3),earth=((92,106,58),.03,.0),pad=((84,85,87),.05,.0),sand=((164,146,108),.03,.1),tyre=((28,28,30),.08,.1),c0=((166,54,36),.15,.5),c1=((44,86,136),.15,.5),c2=((196,146,44),.15,.5),c3=((54,106,66),.15,.5),c4=((152,154,152),.15,.5))
P=Paint(H+'/base_maps.npz',PAL); AW=json.load(open(H+'/away.json')); names=list(AW); C=np.array([AW[n][:2] for n in names],np.float32); col=np.clip(np.rint(P.x/80),0,7).astype(int); row=np.clip(np.rint(P.y/80),0,(len(names)-1)//8).astype(int); which=np.clip(row*8+col,0,len(names)-1); X=P.x-C[which][...,0]; Y=P.y-C[which][...,1]; Z=P.z; n=np.abs(P.n); on=lambda *a:np.isin(which,[names.index(q) for q in a])&P.valid
per=lambda v,p:((v/p+.5)%1-.5)*p
def L(d,m,k=1.,w=.05): P.line=np.maximum(P.line,np.clip(1.3-np.abs(d)/w,0,1)*m*k)
S=P.is_('slab'); L(per(X,5),S,.7); L(per(Y,5),S,.7)
Q=P.is_('conc2')&(n[...,2]<.5)&on('Edge'); L(per(X,5),Q,.6); L(per(Z,2.5),Q,.6); wet=Q&(Z<-2.0); P.c[wet]=P.c[wet]*np.array((.52,.60,.46))
K=P.is_('clad','door'); L(per(X,.6),K&(n[...,1]>.6),.35,.07); L(per(Y,.6),K&(n[...,0]>.6),.35,.07); R=P.is_('roof'); L(per(X,.8),R,.5,.07)
W=P.is_('conc')&on('HQ'); L(per(Z-4.3,3),W&(n[...,2]<.5),.6); L(per(X,4),W&(n[...,1]>.5),.4)
B=P.is_('c0','c1','c2','c3','c4')&on(*[f'Box{i}' for i in range(5)]); s_=np.sin(X*2*np.pi/.30)*(n[...,1]>.6); P.c[B]*=(1+.13*s_[B])[:,None]; L(X,B&(n[...,0]>.6)*(False),1); L(Y,B&(n[...,0]>.6),1,.04); [L(Y-q,B&(n[...,0]>.6),.7,.03) for q in(-.7,-.3,.3,.7)]
E_=P.is_('earth'); q=P.noise((.6,.6,.6),9,3); P.c[E_]*=(1+q[E_]*.7)[:,None]
# helipad: ring and H
D=on('Pad')&P.is_('pad')&(P.n[...,2]>.5); r=np.hypot(X,Y); P.fill(D&(np.abs(r-11.4)<.25),(226,224,214)); P.fill(D&(np.abs(r-6.2)<.22),(214,166,40)); P.fill(D&((np.abs(np.abs(X)-1.7)<.42)&(np.abs(Y)<3)|(np.abs(Y)<.42)&(np.abs(X)<1.7)),(226,224,214))
yb=on('Slew','Crane')&P.is_('dark')&(Z<1.2); P.fill(yb&((((Z+X*.5+Y*.5)/.6)%1)<.5),(206,156,34))
gt=on('Gate')&P.is_('c3'); L(per(X,2.25),gt,.5); P.fill(gt&(Z>.2)&((((Z+X)/.9)%1)<.5)&(n[...,1]>.6),(206,156,34)); lo=gt&(Z<-3); P.c[lo]*=np.array((.72,.6,.5))
fl=on('Floor')&P.is_('conc2')&(P.n[...,2]>.5); L(per(X,3.3),fl,.7); L(per(Y,5),fl,.7)
def T(g,t,at,h,c,f=(-1,0,0),up=(0,0,1),ids=None): o=AW[g]; P.text(t,(at[0]+o[0],at[1]+o[1],at[2]),f,up,h,c,on(g)&(P.is_(*ids) if ids else True))
T('HQ','KERBIN NAVAL BASE',(-3,6.0,7.35),1.0,(48,62,80)); T('Hall','NAVY YARD',(9,17.65,8.2),2.2,(226,224,214)); T('Store','NAVAL STORES',(0,12.17,6.1),.8,(226,224,214)); T('Tank','FUEL',(0,7.6,6.8),1.4,(48,62,80))
for s in(1,-1): T('Crane','KERBIN SEA CARGO',(s*8.5,-8,16),.8,(232,230,222),(0,s,0))
for i in range(5):
    for s in(1,-1): T(f'Box{i}',('KERBLINE','JEB CARGO','KSC FREIGHT','GREEN SEA','MUN LINES')[i],(0,s*1.2,1.5),.75,(236,234,226),(-s,0,0))
T('SlewTop','NAVY YARD',(1.8,-1.5,1.8),.8,(36,36,40),(0,1,0)); T('SlewTop','NAVY YARD',(-1.8,-1.5,1.8),.8,(36,36,40),(0,-1,0))
m=P.is_('lamp'); P.glow[m]=(1,.95,.82)
# operations room screens: coast, range rings, contacts
sc=P.is_('screen')&P.valid; u=np.where(n[...,2]>.5,Y+2,Z-2.1); r=np.hypot(X,u); ring=np.clip(1.3-np.abs(per(r,.45))/.02,0,1); sweep=np.clip(1-((np.arctan2(u,X)/(2*np.pi))%1)*4,0,1)*.35; blob=(P.noise((3,3,3),4,1)>.36)*1.; g=np.clip(.10+.35*ring+sweep+blob*.8,0,1); P.glow[sc]=(g[...,None]*np.array((.25,1,.7)))[sc]; P.c[sc]*=.6
win=P.is_('glass')&on('HQ','Barrack','Guard')&(P.noise((.45,.45,.45),21,1)>-.02); P.glow[win]=(.55,.42,.18)
runs=np.clip(P.noise((1.6,1.6,.18),12,3)*2.2-.25,0,1)*(n[...,2]<.7); allc=P.is_('c0','c1','c2','c3','c4','yellow','white','red','clad','conc','door'); rust=P.is_('c0','c1','c2','c3','c4','rail','pile')&(P.noise((1.1,1.1,.6),5,3)>.27); P.c[rust]=P.c[rust]*.5+np.array((112,58,32))/255*.5
g=P.noise((.35,.35,.35),6,3); f=P.is_('slab','conc2','pad')&(n[...,2]>.7); P.c[f]*=(1+g[f]*.30)[:,None]; P.done(H+'/Base',ao=.6,brush=.05,dirt=np.where(allc,runs*.26,0)); print('PAINT ok')
