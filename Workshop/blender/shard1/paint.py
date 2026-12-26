"""Paint of the Shard. Every joint follows a facet edge, a spar or a rib; no even grid."""
import sys,os,json,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']
from paintkit import *; import shape as S_; from shape import *
SK,UN,TAPE,DK,LET=(66,71,81),(56,60,69),(84,90,101),(47,50,58),(128,135,147)
PAL=dict(aplate=((58,64,54),.35,.4),aesa=((186,152,92),.55,.35),cool=((52,104,170),.25,.4),foam=((30,32,44),.02,.02),dark2=((62,66,72),.35,.35),mast=((74,78,84),.3,.45),mastin=((34,36,40),.1,.2),rubber=((26,27,29),.05,.1),body=(SK,.16,.40),under=(UN,.16,.40),fin=(SK,.16,.40),frame=((40,43,49),.2,.5),glass=((216,150,42),1.,.04),lip=(TAPE,.25,.5),duct=((26,27,31),.1,.05),black=((17,18,20),.1,.05),nozzle=((122,117,111),.45,.6),burner=((40,38,36),.25,.2),bay=((206,206,196),.12,.05),bayrib=((172,172,162),.15,.1),rail=((52,54,58),.4,.3),orange=((222,112,30),.25,.4),metal=((158,161,165),.6,.5),steel=((150,153,158),.5,.25),chrome=((205,208,212),.95,.05),tyre=((30,30,32),.08,.1),hub=((186,188,188),.4,.2),lamp=((240,234,214),.6,0),sensor=((28,46,74),1.,.1),dark=((40,42,48),.15,.2),hinge=((44,47,53),.15,.2),joint=((120,124,128),.3,.2),tub=((104,112,116),.12,.25),seat=((62,68,52),.06,.10),shell=((78,82,84),.25,.5),belt=((150,140,104),.08,.2),hazard=((222,176,44),.18,.4),dash=((44,46,49),.10,.35),deck=((24,24,26),.04,.05),panel=((70,75,80),.2,.4),yellow=((226,176,40),.2,.4),gearw=((214,214,206),.35,.25),brake=((74,60,50),.3,.3),portrim=((206,206,196),.15,.4),portin=((58,61,67),.12,.2),portdoor=(SK,.16,.45),cream=((34,35,38),.1,.1),cut=(DK,.1,.1))
P=Paint(H+'/shard1_maps.npz',PAL); x,y,z=P.x.copy(),P.y.copy(),P.z.copy()
bd=P.is_('body'); ud=P.is_('under'); fn=P.is_('fin'); W_=(x>7)&(z<3)&(z>-2); EL_=W_&(y<-4.2)&(y<S_.te(0)-3+0*x+3)   # wing pieces moved by 5; elevons 3 further back
ax=np.where(W_,x-5,np.abs(x)); tey=np.where(ax<1.7,K[1]-(1.7-ax)*TE,K[1]-(ax-1.7)*TE); EL_=W_&(y<tey-.8); yy=np.where(EL_,y+3,y); M=9.6/4.2
home=((np.abs(x)<2.2)&(y>-5)&(z<2.5)&(z>-1.0)|W_)&(bd|ud); T=bd&home; B=ud&home; w=.0075
def L(d,m,k=1.): P.line=np.maximum(P.line,np.clip(1.3-np.abs(d)/(w*k),0,1)*m*P.valid)
def rows(d,al,m,off=.035,per=.085,r=.0048):
    for q in(off,-off): P.riv=np.maximum(P.riv,np.clip(1.5-np.hypot(d-q,((al/per%1)-.5)*per)/r,0,1)*m*P.valid*.8)
# tape along every facet edge
seg={}
for F in(TOP+TOPC+BOT+BOTC,):
    for t in F:
        for a,b in zip(t,t[1:]+t[:1]):
            if a[0]<-1e-6 or b[0]<-1e-6: continue
            k=tuple(sorted((tuple(round(c,3) for c in a),tuple(round(c,3) for c in b)))); seg[k]=seg.get(k,0)+1
G=T|B; g=np.where(G); q=np.stack((ax[g],yy[g],z[g]),1); best=np.full(len(q),9.,np.float32)
for a,b in seg:
    a,b=np.array(a,np.float32),np.array(b,np.float32); v=b-a; n=v@v
    if n<1e-6: continue
    t=np.clip((q-a)@v/n,0,1); best=np.minimum(best,np.linalg.norm(q-a-t[:,None]*v,axis=1))
DC=np.full(x.shape,9.,np.float32); DC[g]=best; P.fill(G&(DC<.045),TAPE); L(DC-.045,G,.8)
edge=(6.2-M*ax-yy)*.401; P.fill(G&(edge<.15)&(ax<4.2),TAPE); L(edge-.15,G&(ax<4.2)); rows(edge-.15,yy,G&(ax<4.2))
back=(yy-tey)*.803; P.fill(G&(back<.10)&~EL_,TAPE); L(back-.10,G&~EL_)
inn=(DC>.05)&(edge>.16)
# wing: two spars parallel to the back edge, ribs square to it
for d in(.95,1.75): L(back-d,G&inn&(ax>1.8)&~EL_); rows(back-d,ax,G&inn&(ax>1.8)&~EL_)
rib=lambda c:(ax-c)-TE*.0*(yy)
for c in(2.72,3.18,3.62): L(rib(c),G&inn&~EL_&(ax>2.2)&(back>.10)); rows(rib(c),yy,G&inn&~EL_&(ax>2.2)&(back>.10))
L(ax-3.0,G&EL_&(ax<3.17),.8)
# body top: saw-tooth joints parallel to the front and back edges
saw=lambda per,k:np.abs((((ax+per*.5)/per)%1)-.5)*per*k
for y0,per,k in((-.35,.8,1.4),(-2.6,.9,.74)): m=T&inn&(ax<1.9)&~W_&(ax>.26); L(yy-(y0-saw(per,k)),m)
m=T&inn&~W_&(ax>.95)&(yy<.9)&(yy>-2.4); L(ax-1.5,m); rows(ax-1.5,yy,m)
# access panels, slightly lighter or darker
def pan(x0,x1,y0,y1,where,col=None,sk=0):
    u=yy-sk*(ax-x0); m=(ax>x0)&(ax<x1)&(u>y0)&(u<y1)&where; col and P.fill(m,col); d=np.maximum(np.maximum(x0-ax,ax-x1),np.maximum(y0-u,u-y1)); L(d,where); [rows(ax-e,yy,where&(u>y0)&(u<y1),.03) for e in(x0,x1)]
pan(.42,.92,-1.9,-1.1,T&~W_&inn,DK,-.3); pan(1.35,1.75,-.9,-.35,T&~W_&inn,TAPE,-.74); pan(2.35,2.62,-1.9,-1.45,T&W_&inn,DK,-.74); pan(3.25,3.52,-2.6,-2.3,T&W_&inn,DK,-.74)
pan(.35,.62,3.15,3.55,B&~W_&inn,DK); pan(.30,.80,-2.3,-1.65,B&~W_&inn,DK,.5); pan(1.75,2.05,-1.9,-1.3,B&~W_&inn,TAPE,-.74); pan(2.5,2.9,-2.0,-1.6,B&W_&inn,DK,-.74)
# fins (moved up by 5): hinge line, tip band
zz=z-5; f_=fn&(z>3); L(zz-1.18,f_&(zz>.7)); P.fill(f_&(zz>1.28),TAPE); L(zz-1.28,f_)
# stencils, only on the body: the wings are mirrored
def plate(t,F,px,py,h,s,col=LET,rot=False):
    a,b,c=[np.array((s*p[0],p[1],p[2]),float) for p in F]; n=np.cross(b-a,c-a); n/=np.linalg.norm(n); n=n if n[2]>0 else -n
    c0=np.array((s*px,py,S_._h_([F],px,py))); u=np.array((0,s,0.)); u-=n*(u@n); u/=np.linalg.norm(u); v=np.cross(n,u); P.text(t,c0,u,v,h,col,T&~W_)
sh=next(f for f in TOP if f[0]==A_ and f[1]==S1); sd=next(f for f in TOP if f[0]==W and f[1]==A_); mid_=next(f for f in TOP if f[0]==S1 and f[1]==A)
for s in(1,-1):
    plate('KAF 117',sh,.98,2.62,.115,s); plate('RESCUE',sd,.62,3.10+.25,.055,s,(226,176,40)); plate('NO STEP',next(f for f in TOP if f[0]==D and f[1]==S1),.78,-.25,.05,s)
    P.text('AIR INTAKE',(s*1.42,1.28,top(1.42,1.28)),(0,s,0),(-s*.8,0,.6),.0001,LET,T&False)
def under(t,px,py,h,sx,col):
    e=.02; gx=(bot(px+e,py)-bot(px-e,py))/(2*e); gy=(bot(px,py+e)-bot(px,py-e))/(2*e); P.text(t,(px,py,bot(px,py)),(sx,0,sx*gx),(0,-sx,-sx*gy),h,col,B&~W_)
under('FUEL',1.21,2.06,.05,1,(226,176,40)); under('STEP',-.62,2.86,.045,1,LET)
hz=P.is_('hazard'); P.fill(hz&(((x+y+z)*22%1)<.5),(30,30,32)); P.glow[P.is_('lamp')]=(1,.95,.82)
ye=P.is_('portdoor'); P.fill(ye&(np.abs(x+7)<.012)&(P.n[...,2]>.5),(226,176,40)); [P.fill(ye&(np.abs(np.abs(x+7)-(.03+(y%.12)*.5))<.008)&(P.n[...,2]>.5),(196,198,196)) for _ in(0,)]
P.done(H+'/ShardJet',ao=.6,brush=.02); print('PAINT ok')
