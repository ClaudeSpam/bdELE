import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from paintkit import *
O=(118,126,92)
PAL={'paint':(O,.16,.45),'olive2':((100,108,78),.16,.45),'glass':((34,44,50),.95,0),'black':((52,54,56),.14,.6),'dark':((64,67,66),.10,.5),'metal':((150,153,152),.4,.6),'chrome':((214,217,220),.45,.2),'light':((242,238,214),.8,0),'red':((188,44,34),.6,0),'orange':((218,120,34),.3,.5),'rubber':((46,46,46),.05,.25),'wood':((150,116,76),.1,.3),'tread':((92,96,92),.2,.6),'yellow':((214,170,52),.25,.55),'white':((232,230,222),.25,.4),'beacon':((236,150,40),.8,0),'capwhite':((214,206,178),.2,.35)}
P=Paint(f'{H}/carrier_maps.npz',PAL); x,y,z=P.x,P.y,P.z; pt=P.is_('paint')&(x<3); side=np.abs(P.n[...,0])>.6
cab=pt&(z>1.1)&(y>-.15); box_=pt&(z>1.24)&(y<-.45); cm=pt|(P.is_('olive2')&(x<3))
tube=P.is_('paint')&(y>5)          # camouflage runs over cab, cabinet and tubes; bed pieces stay plain so repeats do not show
n1=P.noise((1.5,1.15,1.7),21,1); n2=P.noise((1.3,1.0,1.5),57,1); m1=P.noise((1.0,.8,1.0),33,1); m2=P.noise((.9,.75,.9),71,1)
P.fill(cm&(n1>.12),(78,90,64)); P.fill(cm&(n2>.17)&(n1<.10),(158,146,108)); lx=x-9; ly=y-8; seg=tube&(np.abs(lx)<1.4); ed=np.minimum(np.clip(ly,0,3),np.clip(3-ly,0,3))
P.fill(seg&(m1>.10)&(ed>.10+.06*np.sin(z*9)),(78,90,64)); P.fill(seg&(m2>.15)&(m1<.08)&(ed>.10+.06*np.sin(z*7)),(158,146,108))
P.rect((1,2),(.68,1.20),(1.72,2.42),cab&side); P.seam(1,.62,cab&side); P.seam(2,1.76,cab); P.seam(2,2.46,cab); P.seam(0,.0,cab&(z>2.5)); P.seam(1,.98,cab&(z>2.85))
for s in(-1,1): P.text('70',(s*1.008,1.20,1.485),(0,s*1.,0),(0,0,1),.17,(226,224,210),cab); P.rivet([(s*1.006,yy,zz) for zz in(1.31,1.66) for yy in np.arange(.80,1.62,.13)],.013,cab); P.text('LAUNCH CONTROL',(s*.998,-.79,2.22),(0,s,0),(0,0,1),.055,(226,224,210),box_)
P.seam(1,8.02+1.4,seg); P.rivet([(9+.571*np.sin(a),8+q,.571*np.cos(a)) for q in(.62,.88,2.12,2.38) for a in np.arange(0,6.28,.2618)],.013,seg)
tl=P.is_('dark')&(y<3)&(x>8)&(x<10); P.fill(P.is_('paint')&(x>8)&(x<10)&(y<3)&((x*2.5%1)<.5),(218,120,34)); P.fill(P.is_('paint')&(x>8)&(x<10)&(y<3)&((x*2.5%1)>=.5),(232,230,222))
pe=P.is_('orange')&(np.abs(x-18)<1.4)&(y>5); a=np.arctan2(x-18,z); P.fill(pe&((a*180/np.pi/7.5%2)<1),(232,230,222)); cp=P.is_('capwhite'); rr=np.hypot(x-18,z); P.line=np.maximum(P.line,(cp&(np.abs(rr-.36)<.006)).astype(np.float32)); P.text('KEEP CLEAR',(18+.25,8.14,.25),(.7071,0,-.7071),(.7071,.0,.7071),.055,(188,44,34),cp)
g=P.is_('glass'); d=(z-1.7)/.7+.35*y*side-.25*x*(~side); k=np.clip(d,0,1)*.30+.14*((d%.9)>.62); P.c[g]+=(np.array((.42,.52,.52))*k[...,None])[g]
t=P.is_('tread'); P.line=np.maximum(P.line,(t&(((x+y)*9%1<.12)^((x-y)*9%1<.12))).astype(np.float32)*.6)
P.glow[P.is_('light')]=(1,.95,.8); P.glow[P.is_('red')]=(.9,.12,.08); P.glow[P.is_('beacon')]=(1,.5,.08)
low=(x<26)&(y<5)&~(x>27); P.done(f"{H}/Carrier",dirt=np.where(low,np.clip((1.15-z)/1.1,0,1)**1.5*.45,0)*(~g))
