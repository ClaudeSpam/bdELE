import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']
from paintkit import *; from shape import *
TOPC,LOWC,PAN,DEEP,RAM,LET=(70,76,87),(60,65,75),(82,89,101),(42,45,52),(96,103,115),(118,125,137)
PAL=dict(body=(TOPC,.16,.42),under=(LOWC,.16,.42),panel=(PAN,.18,.55),frame=((38,41,47),.25,.6),glass=((214,150,44),1.,.05),lip=(RAM,.18,.4),duct=((30,31,35),.1,.05),black=((17,18,20),.1,.05),nozzle=((118,114,110),.45,.6),burner=((40,38,36),.25,.2),bay=((206,206,196),.12,.05),bayrib=((172,172,162),.15,.1),rail=((52,54,58),.4,.3),orange=((222,112,30),.25,.4),metal=((158,161,165),.6,.5),steel=((150,153,158),.5,.25),chrome=((205,208,212),.95,.05),tyre=((30,30,32),.08,.1),hub=((172,175,178),.4,.2),lamp=((235,232,220),.6,0),strip=((196,214,150),.4,0),sensor=((30,44,56),.9,.1),radome=((52,56,64),.2,.4),dark=((40,42,48),.15,.2),hinge=((44,47,53),.15,.2))
PAL.update(sensor=((22,26,36),.7,.05),lens=((40,96,190),1.,.0),edge=(RAM,.18,.4),wing=(TOPC,.16,.42),fin=(TOPC,.16,.42),dark=((30,31,35),.2,.1))
P=Paint(H+'/remora_maps.npz',PAL); x,y,z=P.x.copy(),P.y.copy(),P.z.copy(); up_=P.n[...,2]; ax=np.abs(x); BLUE=(58,120,168)
B0=P.is_('body')&(ax<.95)&(np.abs(y)<3.7); U0=P.is_('under')&(ax<.95)&(np.abs(y)<3.7); S=B0|U0; W=P.is_('wing'); w=.006; L=lambda d,m,k=1.:setattr(P,'line',np.maximum(P.line,np.clip(1.3-np.abs(d)/(w*k),0,1)*m*P.valid))
for q in(2.72,1.62,.55,-.75,-1.85,-2.65): L(y-q-.22*np.abs(ax-.45),S)
L(ax-.40,B0&(y<.95)&(y>-2.9)); L(ax-.62,S&(y>-2.2)&(y<1.6),.7)
d=np.abs(ax-.62)/.24+np.abs(y+1.55)/.75; P.fill(B0&(d<1),(62,67,77)); L((d-1)*.3,B0)
P.fill(B0&(np.abs(y-2.05-.5*ax)<.045),BLUE)                                           # the wingman's blue band
wx=x-5; wy=y; P.fill(W&(np.abs(wx-2.30-.0)<.05),BLUE)
for q in(1.25,1.75,2.62): L(wx-q-.10*np.abs(((wy*2)%1)-.5),W)
L(wy-(-.55-.33*(wx-.74)),W)
rows=lambda d,al,m,off=.035,per=.07,r=.0042:[setattr(P,'riv',np.maximum(P.riv,np.clip(1.5-np.hypot(d-q,((al/per%1)-.5)*per)/r,0,1)*m*P.valid*.8)) for q in(off,-off)]
[rows(y-q-.22*np.abs(ax-.45),ax,S) for q in(1.62,-.75,-2.65)]; [rows(wx-q,wy,W) for q in(1.25,1.75)]
P.glow[P.is_('lamp')]=(1,.96,.85); P.glow[P.is_('strip')]=(.35,.48,.16); P.glow[P.is_('lens')]=(.05,.16,.34)
dirt=np.clip(P.noise((3,.5,3),21)*1.4-.35,0,1)*(S|W)*.14+np.where(P.is_('nozzle'),.12,0)
P.done(H+'/Remora',ao=.6,brush=.02,dirt=dirt); print('PAINT ok')
