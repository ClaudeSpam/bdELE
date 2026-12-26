import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..')
from paintkit import *
# paint.py [mini] [light|dark]
MINI='mini' in sys.argv; V='dark' if 'dark' in sys.argv else 'light'
T=dict(light=dict(top=(206,208,206),low=(132,138,146),ctl=(150,156,163),panel=(150,160,172),deep=(56,60,66),trim=(208,100,42),let=(44,46,50),pat=(176,181,186)),
       dark=dict(top=(112,121,134),low=(74,80,90),ctl=(92,100,112),panel=(140,149,161),deep=(44,47,53),trim=(208,100,42),let=(206,208,206),pat=(96,104,116)))[V]
PAL=dict(body=(T['top'],.18,.45),radome=(T['deep'],.2,.4),wing=(T['top'],.18,.45),fin=(T['top'],.18,.45),edge=(T['deep'],.2,.5),lip=(T['deep'],.2,.6),duct=((40,42,47),.1,.05),nozzle=((116,114,112),.55,.7),burner=((34,32,31),.2,.1),black=((30,31,34),.15,.1),glass=((34,62,84),1.,.05),rim=(T['deep'],.25,.5),frame=(T['deep'],.25,.6),panel=(T['panel'],.2,.6),dark=(T['deep'],.2,.6),trim=(T['trim'],.2,.45),metal=((158,161,165),.6,.5),bay=((206,206,196),.12,.05),bayrib=((176,176,166),.15,.1),rail=((52,54,58),.4,.3),steel=((150,153,158),.5,.25),chrome=((205,208,212),.95,.05),tyre=((30,30,32),.08,.1),hub=((172,175,178),.4,.2),lamp=((235,232,220),.6,0),sensor=((34,62,84),.9,.1))
P=Paint(H+('/fighter_p_maps.npz' if MINI else '/fighter_maps.npz'),PAL); s=.78; x,y,z=P.x/s,P.y/s,P.z/s; ax=np.abs(x); up=P.n[...,2]; w=.006*(2 if MINI else 1)
home=(ax<6)&(np.abs(y)<8.5)&(np.abs(z)<3); B=P.is_('body')&home; TP=B&(up>.25); LW=B&(up<-.12); SD=B&(np.abs(up)<.6)
P.fill(LW,T['low']); g=P.p[...,2]
# door skins sit elsewhere in the bake; they face down, so they take the underside colour too
P.fill(P.is_('body')&~home&(up<-.12),T['low'])
W=P.is_('wing')&home; F=P.is_('fin'); P.fill(P.is_('wing')&~home,T['ctl']); P.fill(P.is_('wing')&(up<-.2),T['low']); out=P.is_('wing')&~home&(up<-.2); P.fill(out,tuple(int(c*.86) for c in T['low']))
# big blocks of colour, the way stock spaceplane parts do it
P.fill(TP&(ax<.50)&(y<1.9)&(y>-.02),T['pat']); P.fill(TP&(ax>1.02)&(y<.2)&(y>-2.9),T['pat'])
le=lambda sp:np.interp(sp,[0,.25,3.75],[2.55,2.2,-1.35]); te=lambda sp:np.interp(sp,[0,.25,3.75],[-3.75,-3.72,-2.72]); sp=ax-1.45; f=(le(sp)-y)/(le(sp)-te(sp))
P.fill(W&(up>.2)&(sp>2.72)&(sp<3.60),T['pat']); P.fill(W&(np.abs(sp-2.66)<.055)&(f>.10)&(f<.76),T['trim'])
P.fill(W&(up>.2)&(sp<.85)&(f>.30),T['pat'])
# fins: dark top, trim line below it
fz=(z-.30)/np.cos(np.radians(27)); fh=np.where(np.abs(x)>3,(P.x-6)/s,x)  # stored beside the body in the bake
fzz=(P.z-3)/s if (F&(P.z>2.4)).any() else z; hgt=(fzz-.30)/np.cos(np.radians(27))
P.fill(F&(hgt>1.72),T['deep']); P.fill(F&(np.abs(hgt-1.64)<.07),T['trim'])
# joints and rivets
L=lambda d,m,k=1:setattr(P,'line',np.maximum(P.line,np.clip(1.3-np.abs(d)*s/(w*k),0,1)*m*P.valid))
for q in(5.0,3.55,1.75,-.6,-1.75,-3.1,-4.55): L(y-q,B)
for q in(.36,.98): L(ax-q,(TP|LW)&(y<2.4)&(y>-5.5))
L(z-.03,SD&(y>1.0),1)
for q in(.9,1.8,2.62,2.72,3.6): L(sp-q,W)
for q in(.32,.55): L((f-q)*(le(sp)-te(sp)),W)
for q in(.55,1.1): L(hgt-q,F)
near=np.zeros_like(y,bool)
for q in(5.0,3.55,1.75,-.6,-1.75,-3.1,-4.55): near|=np.abs(y-q+.07)<.018
near&=(np.abs((np.arctan2(x,z+.1)*9)%1-.5)<.17)&B; nw=W&(np.abs((y*6)%1-.5)<.14)&np.logical_or.reduce([np.abs(sp-q-.07)<.016 for q in(.9,1.8,3.6)]); P.riv=np.maximum(P.riv,(near|nw).astype(np.float32)*.7)
rng=np.random.default_rng(5).random((60,16)); j=np.floor((y+9)/.9).astype(int)%60; k=np.floor((x+8)/.8).astype(int)%16; m=(B|W); P.c[m]*=(.94+.11*rng[j,k])[m][:,None]
# lettering: flattened onto its side first, so it survives the curve of the body
def write(t,c,u,v,h,col,where,axis):
    keep=P.p[...,axis].copy(); P.p[...,axis][where]=c[axis]; P.text(t,c,u,v,h,col,where); P.p[...,axis]=keep
for q in(1,-1): write('KESTREL',(q*.75,4.25*s,.16*s),(0,q,0),(0,0,1),.17,T['let'],B&(x*q>0)&(y>3)&(y<5.6)&(np.abs(up)<.93),0)
for q in(1,-1): write('05',(q*1.6*s,2.15*s,.17*s),(0,q,0),(0,0,1),.21,T['let'],B&(x*q>1.15)&(y>1.2)&(y<3.0)&(np.abs(up)<.96),0)
# tailplane: dark tip, trim line, joints
S_=P.is_('wing')&(P.x>8+1.3*s)&(y<-3); a_=(P.x-8)/s-1.48; P.fill(S_&(a_>1.95),T['deep']); P.fill(S_&(np.abs(a_-1.86)<.06),T['trim']); [L(a_-q,S_) for q in(.5,1.2)]
P.glow[P.is_('lamp')]=(1,.96,.85)
P.done(H+('/Prev_'+V if MINI else '/Fighter'),ao=.55,brush=.03,dirt=np.where(P.is_('nozzle'),.12,0)); print('PAINT',V)
