import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']
from paintkit import *
PAL=dict(slab=((132,129,121),.05,.2),conc2=((120,117,109),.05,.25),yellow=((214,162,34),.18,.45),pile=((104,98,88),.05,.2),weed=((52,70,38),.1,.1),tyre=((28,28,30),.08,.1),rail=((112,108,104),.5,.4),steel=((104,108,112),.35,.4),dark=((36,37,40),.12,.15),lamp=((255,246,220),.4,0),red=((168,42,32),.2,.4),white=((222,219,210),.2,.3),metal=((150,153,156),.45,.4),camo=((82,88,64),.08,.35),glass=((206,146,46),1.,0),clad=((122,136,146),.18,.35),roof=((128,62,48),.12,.35),door=((84,98,86),.18,.45),c0=((166,60,38),.15,.55),c1=((44,84,128),.15,.55),c2=((190,146,44),.15,.55),c3=((56,104,66),.15,.55),c4=((150,152,150),.15,.55))
P=Paint(H+'/port_maps.npz',PAL); x,y,z=P.x.copy(),P.y.copy(),P.z.copy(); cx=np.array([0,40,90,120,145]); which=np.argmin(np.abs(x[...,None]-cx)-np.array([17,21,14,11,5]),axis=2); X=x-cx[which]; n=np.abs(P.n); w=.02
L=lambda d,m,k=1.:setattr(P,'line',np.maximum(P.line,np.clip(1.3-np.abs(d)/(w*k),0,1)*m*P.valid)); per=lambda v,p:((v/p+.5)%1-.5)*p
S=P.is_('slab')&(n[...,2]>.7); L(per(y,5),S); L(per(X,3.2),S); C=P.is_('clad'); L(per(X,.42),C&(n[...,1]>.6),.5); L(per(y,.42),C&(n[...,0]>.6),.5); R=P.is_('roof'); L(per(y,.5),R,.6)
hz=S&(which==0)&(np.abs(np.abs(X)-3.5)<.12)&(y<92); P.fill(hz,(214,166,40)); st=P.is_('yellow')&(which==1)&(z<1.6); P.fill(st&((((z+X*.5)/.6)%1)<.5),(30,30,32))
T=lambda t,at,h,col,m,f=(-1,0,0):P.text(t,at,f,(0,0,1),h,col,m)
T('KERBIN HARBOUR',(90,6.7,5.75),.62,(232,228,214),C&(P.n[...,1]>.5)); T('KERBIN AIR + SEA',(38.2,1.5,14.3),.55,(34,34,36),(which==1)&(P.n[...,1]>.5)&P.is_('yellow')&(z>13)); T('KERBIN AIR + SEA',(38.2,-1.5,14.3),.55,(34,34,36),(which==1)&(P.n[...,1]<-.5)&P.is_('yellow')&(z>13),(1,0,0))
P.glow[P.is_('lamp')]=(1,.95,.82); P.glow[P.is_('glass')&(which==4)]=(.55,.36,.10)
runs=np.clip(P.noise((2,2,.22),12,3)*2.2-.2,0,1)*(n[...,2]<.7); allc=P.is_('c0','c1','c2','c3','c4','yellow','white','red','clad','camo','pile'); rust=P.is_('c0','c1','c2','c3','c4','pile','rail')&(P.noise((1.4,1.4,.7),5,3)>.24); P.c[rust]=P.c[rust]*.45+np.array((112,58,32))/255*.55
g=P.noise((.5,.5,.5),6,3); P.c[S]*=(1+g[S]*.35)[...,None]; P.done(H+'/Port',ao=.65,brush=.05,dirt=np.where(allc,runs*.32,0)+np.where(S,.10,0)); print('PAINT ok')
