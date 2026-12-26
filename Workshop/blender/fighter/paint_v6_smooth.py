import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..')
from paintkit import *
# paint.py [mini] [light|dark]
MINI='mini' in sys.argv; V='dark' if 'dark' in sys.argv else 'light'
T=dict(light=dict(top=(96,103,114),low=(76,82,92),ctl=(90,97,108),panel=(106,114,125),deep=(58,62,70),ram=(128,135,145),let=(134,141,151),pat=(87,94,105),noz=(92,92,94)),
       dark=dict(top=(66,71,80),low=(52,56,64),ctl=(62,67,76),panel=(75,81,91),deep=(41,44,50),ram=(96,102,112),let=(106,112,122),pat=(59,64,72),noz=(72,72,74)))[V]
PAL=dict(body=(T['top'],.18,.45),radome=(T['pat'],.2,.4),wing=(T['top'],.18,.45),fin=(T['top'],.18,.45),edge=(T['ram'],.16,.4),lip=(T['ram'],.16,.4),duct=((40,42,47),.1,.05),nozzle=(T['noz'],.45,.6),burner=((34,32,31),.2,.1),black=((30,31,34),.15,.1),glass=((36,50,62),1.,.05),rim=(T['deep'],.25,.5),frame=(T['deep'],.25,.6),panel=(T['panel'],.2,.6),dark=(T['deep'],.2,.6),metal=((158,161,165),.6,.5),bay=((206,206,196),.12,.05),bayrib=((176,176,166),.15,.1),rail=((52,54,58),.4,.3),steel=((150,153,158),.5,.25),chrome=((205,208,212),.95,.05),tyre=((30,30,32),.08,.1),hub=((172,175,178),.4,.2),lamp=((235,232,220),.6,0),sensor=((30,44,56),.9,.1))
P=Paint(H+('/fighter_p_maps.npz' if MINI else '/fighter_maps.npz'),PAL); s=.78; x,y,z=P.x/s,P.y/s,P.z/s; ax=np.abs(x); up=P.n[...,2]; w=.006*(2 if MINI else 1)
home=(ax<6)&(np.abs(y)<8.5)&(np.abs(z)<3); B=P.is_('body')&home; TP=B&(up>.25); LW=B&(up<-.12); SD=B&(np.abs(up)<.6)
P.fill(LW,T['low']); g=P.p[...,2]
# door skins sit elsewhere in the bake; they face down, so they take the underside colour too
P.fill(P.is_('body')&~home&(up<-.12),T['low'])
W=P.is_('wing')&home; F=P.is_('fin'); P.fill(P.is_('wing')&~home,T['ctl']); P.fill(P.is_('wing')&(up<-.2),T['low']); out=P.is_('wing')&~home&(up<-.2); P.fill(out,tuple(int(c*.86) for c in T['low']))
le=lambda sp:np.interp(sp,[0,.25,3.75],[2.55,2.2,-1.35]); te=lambda sp:np.interp(sp,[0,.25,3.75],[-3.75,-3.72,-2.72]); sp=ax-1.45; f=(le(sp)-y)/(le(sp)-te(sp))
L=lambda d,m,k=1:setattr(P,'line',np.maximum(P.line,np.clip(1.3-np.abs(d)*s/(w*k),0,1)*m*P.valid))
tri=lambda v,per:np.abs(((v/per)%1)-.5)*2
hgt=(np.where(P.z>2.4,P.z-3,P.z)/s-.30)/np.cos(np.radians(27)); a_=(P.x-8)/s-1.48; S_=P.is_('wing')&(P.x>8+1.3*s)&(y<-3)
sw=lambda q,amp=.24,per=1.05:q+amp*tri(ax+per*.25,per); TOPB=B&(up>.12); BOT=B&(up<-.35)
def hatch(m,y0,y1,a0,a1,col,U=None,V_=None):
    "flush panel, both ends pointed forward like the wing edges, painted on"
    u=ax if U is None else U; v=y if V_ is None else V_; q=v+.55*np.abs(u-(a0+a1)/2); d=np.maximum(np.maximum(q-y0,y1-q)*.88,np.maximum(a0-u,u-a1)); P.fill(m&(d<0),col); L(d,m)
P.fill(TOPB&(y<sw(1.55))&(y>sw(-2.30)),T['pat']); P.fill(B&(y>sw(6.05)),T['pat']); P.fill(TOPB&(y<sw(-4.85)),T['pat'])
for q in(6.05,3.75,1.55,-2.30,-4.85): L(y-sw(q),B)
L(ax-1.02,(TP|LW)&(y<1.2)&(y>-5.7)); L(z-.03,SD&(y>1.0),1)
hatch(TOPB,1.35,.55,.0,.34,T['panel']); hatch(TOPB,.25,-1.35,.0,.30,T['deep']); hatch(TOPB,-.15,-1.55,.46,.90,T['panel']); hatch(TOPB,-1.75,-3.95,.0,.26,T['deep']); hatch(TOPB,-2.75,-4.15,.42,.92,T['panel']); hatch(TOPB,.95,.10,1.10,1.48,T['panel']); hatch(TOPB,-5.05,-5.75,.36,.84,T['deep'])
hatch(BOT&(y>3.5),5.30,4.70,.10,.34,T['panel']); hatch(BOT,2.10,1.15,.86,1.18,T['panel']); hatch(BOT,-4.60,-5.50,.20,.80,T['panel'])
# lighter radar-absorbing strip along the edges, as on real stealth jets
P.fill(W&(sp>3.62),T['ram']); P.fill(S_&(a_>2.10),T['ram']); P.fill(F&(hgt>2.02),T['ram'])
hatch(W&(up>.2),1.10,-.85,.75,1.45,T['pat'],sp,y+.35*sp); hatch(W&(up>.2),.95,-.35,1.95,2.75,T['pat'],sp,y+.75*sp); hatch(W&(up<-.2),.60,-.60,1.2,2.2,T['ctl'],sp,y+.5*sp)
L(sp-3.62,W); L((f-.17)*(le(sp)-te(sp)),W&(sp>.35)); L((f-.70)*(le(sp)-te(sp)),W)
FY=P.y/s; hatch(F,.55,-.20,.50,1.25,T['pat'],hgt,(FY+3.7)+.55*hgt); L(hgt-2.02,F); L(hgt-1.55,F)
hatch(S_,.70,-.55,.45,1.35,T['pat'],a_,(P.y/s+5.1)+.55*a_); L(a_-2.10,S_)
rng=np.random.default_rng(5).random((60,16)); j=np.floor((y-.24*tri(ax+.26,1.05)+9)/1.9).astype(int)%60; m=B; P.c[m]*=(.97+.06*rng[j,3])[m][:,None]
# faint lettering, flattened onto its side first so it survives the curve of the body
def write(t,c,u,v,h,col,where,axis):
    keep=P.p[...,axis].copy(); P.p[...,axis][where]=c[axis]; P.text(t,c,u,v,h,col,where); P.p[...,axis]=keep
for q in(1,-1):
    write('KESTREL',(q*.75,4.25*s,.13*s),(0,q,0),(0,0,1),.10,T['let'],B&(x*q>0)&(y>3)&(y<5.6)&(np.abs(up)<.93),0)
    write('05',(q*1.6*s,2.15*s,.15*s),(0,q,0),(0,0,1),.15,T['let'],B&(x*q>1.15)&(y>1.2)&(y<3.0)&(np.abs(up)<.96),0)
P.glow[P.is_('lamp')]=(1,.96,.85)
P.done(H+('/Prev_'+V if MINI else '/Final_'+V),ao=.55,brush=.02,dirt=np.where(P.is_('nozzle'),.12,0)); print('PAINT',V)
