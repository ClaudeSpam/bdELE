import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from paintkit import *; from shape import *
C=(172,170,162)
PAL={'conc_out':((140,137,129),.04,.1),'floor':((112,112,108),.10,.2),'liner':((196,200,194),.18,.30),'rib':((158,166,160),.2,.45),'apron':(C,.05,.15),'curb':((190,188,180),.06,.2),'seal':((48,48,50),.08,.3),'metal':((150,153,152),.4,.6),'vent':((118,122,120),.2,.6),'black':((34,35,37),.08,.2),'dark':((64,67,66),.10,.5),'steel':((124,130,132),.28,.6),'cream':((226,220,202),.2,.4),'white':((232,230,222),.25,.4),'olive':((112,120,88),.15,.45),'yellow':((222,176,48),.22,.5),'orange':((214,122,44),.25,.5),'defl':((104,100,96),.25,.5),'grate':((92,96,98),.25,.5),'red':((188,44,34),.35,.3),'lamp':((255,244,214),.6,0),'beacon':((236,150,40),.8,0),'door':((132,140,126),.18,.6),'plate':((146,154,138),.18,.55),'chrome':((214,217,220),.6,.1)}
P=Paint(H+'/silo_maps.npz',PAL); x,y,z=P.x,P.y,P.z; r=np.hypot(x,y); a=np.degrees(np.arctan2(y,x))%360; INK=(48,50,52); RED=(188,44,34)
def al(step,where,w=.012):
    d=np.abs((a+step/2)%step-step/2)*np.pi/180*r; P.line=np.maximum(P.line,np.clip(1.3-d/w,0,1)*where*P.valid)
L=P.is_('liner'); al(22.5,L); [P.seam(2,q,L,.012) for q in np.arange(2.4,G,2.4)]
o=P.is_('conc_out'); al(45,o); [P.seam(2,q,o,.02) for q in np.arange(2,G-2.4,3)]
ap=P.is_('apron'); al(45,ap,.02); up=np.abs(P.n[...,2])>.7; P.line=np.maximum(P.line,np.clip(1.3-np.abs(r-7.4)/.015,0,1)*(ap&up)*.7)
for n in('conc_out','apron','curb'): m=P.is_(n); P.c[m]*=(1+P.noise((.8,.8,.8),31,3)[m]*.22+P.noise(14,9,1)[m]*.06)[:,None]
f=P.is_('floor'); P.line=np.maximum(P.line,(f&((np.abs((x*1.6)%1-.5)<.03)|(np.abs((y*1.6)%1-.5)<.03))).astype(np.float32)*.7)
gr=P.is_('grate')&up; P.fill(gr&((np.abs((x*6)%1-.5)<.36)&(np.abs((y*6)%1-.5)<.36)),(26,27,29),.05)
# yellow and black round the mouth and at the door seam
cu=P.is_('curb')&up&(r<6.2)&(r>4.75)&(z>G+.4); h=cu&(r>5.15)&(r<5.55); st=((a/6)%1)<.5; P.fill(h&st,(224,176,44)); P.fill(h&~st,INK)
D=P.is_('door'); pl=P.is_('plate'); hz=(D&(np.abs(x)<.40)&up&(z>TOP+.4)); s2=((x+y)*1.8%1)<.5; P.fill(hz&s2,(224,176,44)); P.fill(hz&~s2,INK)
al(30,D&up&(r>3.1)); P.seam(1,0,pl); P.seam(1,1.55,pl); P.seam(1,-1.55,pl); P.seam(0,1.75,pl); P.seam(0,-1.75,pl)
P.rivet([(q*np.cos(t),q*np.sin(t),TOP+.07+DT-.02) for q in(3.45,) for t in np.arange(0,2*np.pi,np.pi/24)],.03,D|pl)
zt=TOP+.07+DT+.07
for s,t in((1,'01'),(-1,'01')): P.text(t,(s*1.25,0,zt),(0,s*1.,0),(-s*1.,0,0),.95,(236,234,226),pl)
P.text('KEEP CLEAR',(1.97,0,zt),(0,1,0),(-1,0,0),.19,RED,pl); P.text('BLAST DOOR',(-1.97,0,zt),(0,-1,0),(1,0,0),.19,RED,pl)
for ang,t in((90,'LEVEL 3'),(210,'LEVEL 3'),(90,'LEVEL 2'),(210,'LEVEL 2'),(90,'LEVEL 1'),(210,'LEVEL 1')):
    zz={'1':8.2,'2':13.0,'3':17.6}[t[-1]]+1.65
    for i,ch in enumerate(t):
        q=np.radians(ang+39-i*4.2); ch!=' ' and P.text(ch,(RI*np.cos(q),RI*np.sin(q),zz),(np.sin(q),-np.cos(q),0),(0,0,1),.36,RED,L)
for q,b in((2.0,2.25),): P.fill(L&(z>q)&(z<b),(214,122,44))
P.fill(L&(z>G-1.15)&(z<G-.75)&(((a/7.5+z*1.5)%1)<.5),(224,176,44)); P.fill(L&(z>G-1.15)&(z<G-.75)&(((a/7.5+z*1.5)%1)>=.5),INK)
P.text('DANGER',(-5.35,-5.53,G+1.02),(1,0,0),(0,0,1),.12,RED,P.is_('cream'))
P.glow[P.is_('lamp')]=(1,.93,.76); P.glow[P.is_('beacon')]=(1,.5,.08)
P.done(H+'/Silo',ao=.75,dirt=np.clip(P.noise(1.1,77,3)*1.4-.25,0,1)*.35*(ap|cu))
