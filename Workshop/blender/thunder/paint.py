import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']
from paintkit import *; from shape import *
GRN,TAN,DGR,WHT,LET=(66,78,54),(134,112,78),(44,54,46),(212,213,207),(30,32,34); TOPC=LOWC=PAN=GRN; RAM=(150,152,155); DEEP=GRN
PAL=dict(body=(TOPC,.16,.42),under=(LOWC,.16,.42),panel=(PAN,.18,.55),frame=((38,41,47),.25,.6),glass=((214,150,44),1.,.05),lip=(RAM,.18,.4),duct=((30,31,35),.1,.05),black=((17,18,20),.1,.05),nozzle=((118,114,110),.45,.6),burner=((40,38,36),.25,.2),bay=((206,206,196),.12,.05),bayrib=((172,172,162),.15,.1),rail=((52,54,58),.4,.3),orange=((222,112,30),.25,.4),metal=((158,161,165),.6,.5),steel=((150,153,158),.5,.25),chrome=((205,208,212),.95,.05),tyre=((30,30,32),.08,.1),hub=((172,175,178),.4,.2),lamp=((235,232,220),.6,0),strip=((196,214,150),.4,0),sensor=((30,44,56),.9,.1),radome=((52,56,64),.2,.4),dark=((40,42,48),.15,.2),hinge=((44,47,53),.15,.2))
for k in('body','under','wing','fin','edge','flap','tank'): PAL[k]=(GRN,.14,.5)
PAL['panel']=(GRN,.16,.6); PAL['radome']=((34,35,37),.12,.35); PAL['sensor']=((26,34,60),.9,.1); PAL['lip']=((186,188,192),.7,.35); PAL['frame']=((40,42,44),.25,.6)
P=Paint(H+'/thunder_maps.npz',PAL); x,y,z=P.x.copy(),P.y.copy(),P.z.copy(); up_=P.n[...,2]
wing=(x>8.6)&(z>-3)&(y>-20); ail=wing&(y<-10.45); fin=(np.abs(x)<1.2)&(z>3.0)&(y<-13); rud=fin&(y<-26); stab=(x>3)&(z>2.5)&(y<-17)&~wing; elev=(x>3)&(z<2.5)&(y<-21)
x=np.where(wing,x-8,np.where(stab|elev,x-3,x)); y=np.where(ail,y+4,np.where(rud,y+12,np.where(fin,y+6,np.where(stab,y+7,np.where(elev,y+13,y))))); z=np.where(fin|stab,z-3,z)
P.p[...,0],P.p[...,1],P.p[...,2]=x,y,z; ax=np.abs(x); surf_=wing|fin|stab|elev; main=(ax<2.3)&(z>-1.6)&~surf_&(y>-17.2)&(y<15)
SK=P.is_('body','under','wing','fin','edge','flap','tank','panel'); PN=P.is_('panel')
pod=wing&(z<WA[2]-.022*(ax-1)-.52)&P.is_('body','panel'); TK=P.is_('tank')
# three-colour top, white below with a wavy border
n1=P.noise((.16,.13,.16),3,2)*2; n2=P.noise((.13,.17,.13),17,2)*2; wav=.16*np.sin(y*.9+1.3)+.10*np.sin(y*2.1)
top=np.where(main,z>-.30+wav,np.where(pod|TK,False,np.where(surf_,(up_>-.25)|fin,z>-.3)))
cam=np.where((n1>.10)[...,None],np.array(TAN),np.where((n2>.16)[...,None],np.array(DGR),np.array(GRN)))/255.
m=SK&top; P.c[m]=cam[m]; m=SK&~top; P.c[m]=np.array(WHT)/255; P.sp[m]=.3
P.c[PN]=np.clip(P.c[PN]*.90+.012,0,1)
w=.010; L=lambda d,m,k=1.:setattr(P,'line',np.maximum(P.line,np.clip(1.3-np.abs(d)/(w*k),0,1)*m*P.valid))
S=SK&main
for q in np.arange(-15.5,13.4,1.45): L(y-q,S)
for q in(.78,-.28,-.86): L(z-q,S&(np.abs(up_)<.93),.8)
L(ax-.62,S&(np.abs(up_)>.6)&(y<10.5)&(y>-15))
W=wing&P.is_('wing','flap','edge'); s_=ax-1; le=np.interp(s_,[t[0] for t in WP],[t[1] for t in WP]); te=np.interp(s_,[t[0] for t in WP],[t[2] for t in WP]); f=(le-y)/(le-te)
for q in np.arange(1.5,16,1.6): L(ax-1-q,W&(f<.75))
for q in(.18,.42,.62): L((f-q)*(le-te),W)
fz=(z-FA[2]); fl=np.interp(fz,[0,6],[FP[0][1],FP[1][1]]); ft=np.interp(fz,[0,6],[FP[0][2],FP[1][2]]); ff=(fl-y)/(fl-ft); F=P.is_('fin')&fin
for q in(1.2,2.4,3.6,4.8): L(fz-q,F)
for q in(.25,.48): L((ff-q)*(fl-ft),F)
T=stab|elev; ts=ax-.5; tl=np.interp(ts,[0,5.2],[SP[0][1],SP[1][1]]); tt=np.interp(ts,[0,5.2],[SP[0][2],SP[1][2]]); tf=(tl-y)/(tl-tt)
for q in(1.3,2.6,3.9): L(ts-q,T)
L((tf-.3)*(tl-tt),T)
for q in(.55,1.7,2.3): L((y-(np.where(ax<8.5,wl(PODS[0])[0],wl(PODS[1])[0])+2.7-q)),pod)
rows=lambda d,al,m,off=.05,per=.115,r=.0065:[setattr(P,'riv',np.maximum(P.riv,np.clip(1.5-np.hypot(d-q,((al/per%1)-.5)*per)/r,0,1)*m*P.valid*.8)) for q in(off,-off)]
[rows(y-q,z,S&(np.abs(up_)<.8)) for q in np.arange(-15.5,13.4,1.45)]; [rows(y-q,x,S&(np.abs(up_)>=.8)) for q in np.arange(-15.5,13.4,1.45)]
[rows(ax-1-q,y,W&(f<.75)) for q in np.arange(1.5,16,1.6)]; [rows((f-q)*(le-te),ax,W) for q in(.18,.62)]; [rows(fz-q,y,F) for q in(1.2,2.4,3.6,4.8)]
# markings on the body sides, both readable
for s in(1,-1):
    q=main&(x*s>.5)
    P.text('KERBIN AIR COMMAND',(s*1.18,6.3,.42),(0,s,0),(0,0,1),.34,LET,q); P.text('THUNDERHEAD',(s*1.0,11.0,-.45),(0,s,0),(0,0,1),.17,LET,q); P.text('60-0052',(s*1.1,-9.6,.35),(0,s,0),(0,0,1),.26,LET,q)
    P.text('RESCUE',(s*1.1,9.95,.28),(0,s,0),(0,0,1),.10,(200,160,40),q)
    # a kerbal face, and a row of little bombs for missions flown
    fx,fzz=9.05,-.30; r=np.hypot(y-fx,z-fzz); q2=q&SK; P.fill(q2&(r<.34),LET); P.fill(q2&(r<.31),(118,176,64)); 
    for e in(-.12,.12): d=np.hypot(y-fx-e,(z-fzz-.06)); P.fill(q2&(d<.105),(240,240,236)); P.fill(q2&(d<.040),(16,16,18))
    P.fill(q2&(np.abs(y-fx)<.15)&(np.abs(z-fzz+.15-.5*(y-fx)**2)<.022),(24,30,18))
    for i in range(14):
        cy,cz=8.35-.17*(i%7),-.20-.24*(i//7); P.fill(q2&(np.hypot((y-cy)/.045,(z-cz)/.085)<1),(196,164,44)); P.fill(q2&(np.abs(y-cy)<.05)&(np.abs(z-cz-.085)<.018),(196,164,44))
    ff_=fin&F&(P.n[...,0]*s>.2); P.fill(F&(fz>4.85)&(fz<5.35),(196,164,44)); P.fill(F&(fz>5.0)&(fz<5.2),(26,28,30)); P.text('0052',(0,-14.6,4.55),(0,s,0),(0,0,1),.42,(222,220,205),ff_)
bay=P.is_('under')&(np.abs(ax-BX)<.05)&(y<BY0+.05)&(y>BY1-.05); P.fill(bay,(176,44,36))
P.glow[P.is_('lamp')]=(1,.96,.85); P.glow[P.is_('strip')]=(.35,.48,.16)
dirt=np.clip(P.noise((3,.4,3),21)*1.4-.35,0,1)*SK*.20+np.where(P.is_('nozzle'),.10,0)+np.where(pod,np.clip(P.noise((4,.6,4),8),0,1)*.25,0)
P.done(H+'/Thunder',ao=.6,brush=.03,dirt=dirt); print('PAINT ok')
