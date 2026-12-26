import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']
from paintkit import *; from shape import *
GRN,TAN,DGR,WHT,LET=(66,78,54),(134,112,78),(44,54,46),(212,213,207),(30,32,34); TOPC=LOWC=PAN=GRN; RAM=(150,152,155); DEEP=GRN
PAL=dict(body=(TOPC,.16,.42),under=(LOWC,.16,.42),panel=(PAN,.18,.55),frame=((38,41,47),.25,.6),glass=((214,150,44),1.,.05),lip=(RAM,.18,.4),duct=((30,31,35),.1,.05),black=((17,18,20),.1,.05),nozzle=((118,114,110),.45,.6),burner=((40,38,36),.25,.2),bay=((206,206,196),.12,.05),bayrib=((172,172,162),.15,.1),rail=((52,54,58),.4,.3),orange=((222,112,30),.25,.4),metal=((158,161,165),.6,.5),steel=((150,153,158),.5,.25),chrome=((205,208,212),.95,.05),tyre=((30,30,32),.08,.1),hub=((172,175,178),.4,.2),lamp=((235,232,220),.6,0),strip=((196,214,150),.4,0),sensor=((30,44,56),.9,.1),radome=((52,56,64),.2,.4),dark=((40,42,48),.15,.2),hinge=((44,47,53),.15,.2))
A_,B_,LO,LET=(86,94,104),(56,63,72),(122,130,138),(212,214,210)
for k in('body','under','wing','fin','edge','flap','tank','panel'): PAL[k]=(A_,.16,.5)
PAL['radome']=((44,48,54),.12,.35); PAL['sensor']=((26,34,60),.9,.1); PAL['lip']=((150,154,158),.5,.35); PAL['frame']=((38,41,46),.25,.6)
P=Paint(H+'/hammer_maps.npz',PAL); x,y,z=P.x.copy(),P.y.copy(),P.z.copy(); nx,ny,nz=P.n[...,0],P.n[...,1],P.n[...,2]
# parts were laid apart for the bake: move them back
wing=(x>5)&(z<1.2)&(y>-3.6)&(z>-.6)&P.is_('wing','edge','panel','lamp'); 
flap=(x>5)&(y<-4.4)&(z<1)&(z>0)&(np.abs(z-.22)<.16)&P.is_('wing'); stab=(x>4)&(y<-7)&P.is_('wing','edge','steel'); fin=(z>3)&(np.abs(x)<3); rud=fin&(y<-8)
wing&=~flap&~stab
x=np.where(wing|flap,x-4,np.where(stab,x-3,x)); y=np.where(flap,y+3,np.where(rud,y+4,np.where(stab,y+3,y))); z=np.where(fin,z-3,z); P.p[...,0],P.p[...,1],P.p[...,2]=x,y,z; ax=np.abs(x); aero=wing|flap|stab|fin
SK=P.is_('body','under','wing','fin','edge','flap','tank','panel'); PN=P.is_('panel')
n1=P.noise((.30,.24,.30),5,2)*2; low=(nz<-.35)&~fin; m=SK&(n1>.03); P.c[m]=np.array(B_)/255; m=SK&low; P.c[m]=np.array(LO)/255; m=SK&~aero&(np.abs(nz)<=.6)&(z<-.18+.05*np.sin(y*2.3)); P.c[m]=np.array(LO)/255
P.c[PN]=np.clip(P.c[PN]*.88+.01,0,1)
w=.0055; L=lambda d,m,k=1.:setattr(P,'line',np.maximum(P.line,np.clip(1.3-np.abs(d)/(w*k),0,1)*m*P.valid)); S=SK&~aero&(z<1.0); up_=nz
for q in(5.1,4.3,3.5,2.7,1.9,.9,.1,-.7,-1.5,-2.3,-3.1,-3.9,-4.7,-5.3): L(y-q,S)
L(z-.18,S&(np.abs(nz)<.9)&(y<5.7),.8); L(z+.30,S&(np.abs(nz)<.9)&(y<5.7),.8); L(ax-.58,S&(nz>.5)&(y<.9)); L(ax-1.02,S&(nz>.5)&(y<.6)); L(ax-.35,S&(nz<-.5)); L(ax-.95,S&(nz<-.5)&(y<1.5))
W=(wing|flap)&SK; s_=ax-WA[0]; le=np.interp(s_,[0,4.8],[WP[0][1],WP[1][1]]); te=np.interp(s_,[0,4.8],[WP[0][2],WP[1][2]]); f=(le-y)/(le-te)
for q in(.9,1.8,2.7,3.6,4.4): L(s_-q,W&(f<.73))
for q in(.25,.5): L((f-q)*(le-te),W)
F=fin&SK; fz=z-FA[2]; fl=np.interp(fz,[0,2.15],[FP[0][1],FP[1][1]]); ft=np.interp(fz,[0,2.15],[FP[0][2],FP[1][2]]); ff=(fl-y)/(fl-ft)
for q in(.5,1.0,1.5): L(fz-q,F)
L((ff-.38)*(fl-ft),F); ts=ax-SA_[0]; T=stab&SK
for q in(.6,1.2,1.7): L(ts-q,T)
tl=np.interp(ts,[0,2.05],[SP[0][1],SP[1][1]]); tt=np.interp(ts,[0,2.05],[SP[0][2],SP[1][2]]); L((tl-y)-.4*(tl-tt),T)
rows=lambda d,al,m,off=.030,per=.07,r=.0038:[setattr(P,'riv',np.maximum(P.riv,np.clip(1.5-np.hypot(d-q,((al/per%1)-.5)*per)/r,0,1)*m*P.valid*.8)) for q in(off,-off)]
[rows(y-q,np.where(np.abs(nz)<.7,z,x),S) for q in(5.1,4.3,3.5,2.7,1.9,.9,.1,-.7,-1.5,-2.3,-3.1,-3.9,-4.7)]; [rows(s_-q,y,W&(f<.73)) for q in(.9,1.8,2.7,3.6,4.4)]; [rows(fz-q,y,F) for q in(.5,1.0,1.5)]
# shark mouth on the nose, eyes above it
nose=~aero&(y>4.9)&(y<6.75)&P.is_('body','under','radome','panel'); t=(6.6-y)/1.55; mid=-.13-.10*t; op=.115*np.sqrt(np.clip(t*(1.06-t)*4,0,1))*(.55+.75*t); d=(z-mid)/np.maximum(op,1e-3); M_=nose&(t>.02)&(t<1.03); P.fill(M_&(np.abs(d)<1.22),(18,18,20)); P.fill(M_&(np.abs(d)<1),(150,26,24))
saw=np.abs(((y/.13)%1)-.5)*2; P.fill(M_&(np.abs(d)<1)&(np.abs(d)>1-.72*(1-saw)),(236,234,226)); P.fill(M_&(np.abs(d)<.18),(96,14,14))
e=nose&(nz>-.2); r=np.hypot((y-5.72)/1.5,(z-.10)); P.fill(e&(r<.088),(18,18,20)); P.fill(e&(r<.074),(238,236,226)); P.fill(e&(np.hypot((y-5.76)/1.2,z-.09)<.036),(18,18,20))
for s in(1,-1):
    q=S&(nx*s>.4); P.text('KERBIN AIR FORCE',(s*1.36,-.35,.28),(0,s,0),(0,0,1),.13,LET,q); P.text('RESCUE',(s*.55,3.9,.10),(0,s,0),(0,0,1),.055,(214,170,40),q); P.text('LT. KERMAN',(s*.55,3.55,.30),(0,s,0),(0,0,1),.050,LET,q)
    ff_=F&(nx*s>.2); P.fill(F&(fz>1.78)&(fz<2.12),(196,110,30)); P.fill(F&(fz>1.86)&(fz<2.04),(26,28,32))
a=np.arctan2(y+4.75,fz-1.28); r=np.hypot(y+4.75,fz-1.28); k=np.abs(((a/(2*np.pi/5)+.5)%1)-.5)*2; P.fill(F&(np.abs(nx)>.2)&(r<.27),B_); P.fill(F&(np.abs(nx)>.2)&(r<.25*(1-k)+.105*k),(222,176,72))
P.glow[P.is_('lamp')]=(1,.96,.85); P.glow[P.is_('strip')]=(.35,.48,.16)
dirt=np.clip(P.noise((3,.5,3),21)*1.4-.35,0,1)*SK*.18+np.where(P.is_('nozzle'),.10,0)
P.done(H+'/Hammer',ao=.6,brush=.03,dirt=dirt); print('PAINT ok')
