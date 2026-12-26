import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..')
from paintkit import *
# paint.py [mini] [light|dark]
MINI='mini' in sys.argv; V='dark' if 'dark' in sys.argv else 'light'
T=dict(light=dict(top=(138,145,153),low=(150,156,162),ctl=(134,141,149),panel=(122,130,140),deep=(66,71,79),ram=(164,169,174),let=(48,53,61),pat=(88,96,108),noz=(112,108,104)),
       dark=dict(top=(66,71,80),low=(52,56,64),ctl=(62,67,76),panel=(75,81,91),deep=(41,44,50),ram=(96,102,112),let=(106,112,122),pat=(59,64,72),noz=(72,72,74)))[V]
PAL=dict(orange=((196,104,44),.15,.05),portrim=((205,168,44),.18,.3),portin=((44,46,52),.15,.1),yellow=((214,172,40),.2,.2),portdoor=((58,62,70),.2,.3),body=(T['top'],.18,.45),radome=(T['pat'],.2,.4),wing=(T['top'],.18,.45),fin=(T['top'],.18,.45),edge=(T['ram'],.16,.4),lip=(T['ram'],.16,.4),duct=((40,42,47),.1,.05),nozzle=(T['noz'],.45,.6),burner=((34,32,31),.2,.1),black=((30,31,34),.15,.1),glass=((36,50,62),1.,.05),rim=(T['deep'],.25,.5),frame=(T['deep'],.25,.6),panel=(T['panel'],.2,.6),dark=(T['deep'],.2,.6),metal=((158,161,165),.6,.5),bay=((206,206,196),.12,.05),bayrib=((176,176,166),.15,.1),rail=((52,54,58),.4,.3),steel=((150,153,158),.5,.25),chrome=((205,208,212),.95,.05),tyre=((30,30,32),.08,.1),hub=((172,175,178),.4,.2),lamp=((235,232,220),.6,0),strip=((196,214,150),.4,0),sensor=((30,44,56),.9,.1))
P=Paint(H+('/kestrel_p_maps.npz' if MINI else '/kestrel1_maps.npz'),PAL); s=.78; x,y,z=P.x/s,P.y/s,P.z/s; ax=np.abs(x); up=P.n[...,2]; w=.006*(2 if MINI else 1)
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
# two-tone: dark splinter shapes over the inner wing, tail and fin
P.fill(W&(up>.2)&(sp<2.05+.45*tri(y,1.7))&(f>.17)&(f<.70),T['pat']); hatch(W&(up>.2),.95,-.35,2.45,3.10,T['panel'],sp,y+.75*sp); hatch(W&(up>.2),1.10,-.85,.75,1.35,T['panel'],sp,y+.35*sp)
P.fill(F&(hgt<.62+.28*tri(P.y/s,1.3)),T['pat']); P.fill(S_&(up>.2)&(a_<.70+.3*tri(P.y/s,1.2)),T['pat'])
rng=np.random.default_rng(5).random((60,16)); j=np.floor((y-.24*tri(ax+.26,1.05)+9)/1.9).astype(int)%60; m=B; P.c[m]*=(.97+.06*rng[j,3])[m][:,None]
# faint lettering, flattened onto its side first so it survives the curve of the body
def write(t,c,u,v,h,col,where,axis):
    keep=P.p[...,axis].copy(); P.p[...,axis][where]=c[axis]; P.text(t,c,u,v,h,col,where); P.p[...,axis]=keep
for q in(1,-1):
    write('KESTREL',(q*.75,4.85*s,.13*s),(0,q,0),(0,0,1),.10,T['let'],B&(x*q>0)&(y>3)&(y<6.0)&(np.abs(up)<.93),0)
    write('05',(q*1.6*s,2.15*s,.15*s),(0,q,0),(0,0,1),.15,T['let'],B&(x*q>1.15)&(y>1.2)&(y<3.0)&(np.abs(up)<.96),0)
P.glow[P.is_('lamp')]=(1,.96,.85); P.glow[P.is_('strip')]=(.35,.48,.16)
# rivet rows beside the joints, warning marks, wear
def rows(d,along,m,off=.040,per=.075,r=.0036):
    if MINI: return
    for q in(off,-off): e=np.hypot((d-q)*s,(((along/per)%1)-.5)*per*s); P.riv=np.maximum(P.riv,np.clip(1.5-e/r,0,1)*m*P.valid*.8)
for q in(6.05,3.75,1.55,-2.30,-4.85): rows(y-sw(q),ax,TP|LW)
rows(sp-3.62,y,W); rows((f-.17)*(le(sp)-te(sp)),sp,W&(sp>.35)); rows((f-.70)*(le(sp)-te(sp)),sp,W); rows(hgt-2.02,P.y/s,F); rows(hgt-1.55,P.y/s,F); rows(a_-2.10,P.y/s,S_)
for v in(1.62,): L(sp-v,W&(f>.17)&(f<.70),.8); rows(sp-v,y,W&(f>.17)&(f<.70))
for q in(2.75,-3.45): L(y-sw(q),(TP|LW),.7); rows(y-sw(q),ax,TP|LW)
red=(168,52,44); yel=(206,164,52)
stripe=lambda v:((v/.10)%1)<.5
m_=B&(ax>1.12)&(np.abs(y-2.62)<.028)&(y>2.0); P.fill(m_,red)                      # intake warning
m_=P.is_('nozzle')&(y>-5.75); P.fill(m_,T['deep'])
for q in(1,-1):
    pass
fw=lambda t,h,yy,hh: None
soot=np.clip((-5.0-y)/1.2,0,1)*B*.10+np.clip(P.noise((9,1.2,9),21)*1.4-.28,0,1)*(TP|(W&(up>.2)))*.16
P.done(H+('/Prev_'+V if MINI else '/Kestrel'),ao=.6,brush=.02,dirt=np.where(P.is_('nozzle'),.12,0)+soot); print('PAINT',V)
