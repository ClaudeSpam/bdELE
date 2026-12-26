import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..')
from paintkit import *
PAL=dict(body=((116,122,130),.3,.18),radome=((98,104,112),.25,.12),wing=((116,122,130),.3,.18),fin=((116,122,130),.3,.18),edge=((92,98,106),.25,.15),lip=((92,98,106),.25,.2),duct=((44,47,52),.1,.05),nozzle=((78,76,74),.5,.5),burner=((34,32,31),.2,.1),black=((30,31,34),.15,.1),glass=((150,112,46),.95,0),rim=((70,75,82),.3,.2),bay=((206,206,196),.12,.05),bayrib=((176,176,166),.15,.1),rail=((52,54,58),.4,.3),steel=((150,153,158),.5,.25),chrome=((205,208,212),.95,.05),tyre=((30,30,32),.08,.1),hub=((172,175,178),.4,.2),lamp=((235,232,220),.6,0),sensor=((34,42,54),.9,.1))
P=Paint(H+'/fighter_maps.npz',PAL); s=.78; x,y,z=P.x/s,P.y/s,P.z/s; ax=np.abs(x)
home=(ax<6)&(np.abs(y)<8.5)&(np.abs(z)<3); B=(P.is_('body')|P.is_('radome'))&home; T=B&(P.n[...,2]>.25); D=B&(P.n[...,2]<-.25)
dk=(96,102,110)
P.fill((P.is_('body')|P.is_('wing'))&(P.noise(.35,4)>.13),(104,110,118))
def zig(y0,amp,per,where):
    "saw-tooth panel joint across the body"
    q=y0+amp*(np.abs(((x/per)%1)-.5)*2); P.line=np.maximum(P.line,np.clip(1.3-np.abs(y-q)*s/.007,0,1)*where*P.valid)
for q in(6.5,1.75,-.6,-2.8,-4.6): zig(q-.1,.2,.7,B)
for q in(.72,): 
    for m in(T&(y<1.6)&(y>-5.4),): P.line=np.maximum(P.line,np.clip(1.3-np.abs(ax-q)*s/.006,0,1)*m)
# refuel door on the spine, two engine hatches
d=np.maximum(np.abs(y+.1)-.45,ax-.16)*s; P.line=np.maximum(P.line,np.clip(1.3-np.abs(d)/.006,0,1)*T)
# wing panels, kept inside each surface
W=P.is_('wing')&home
for q in(2.35,3.45,4.35): P.seam(0,q*s,W,.006)
WH=(168,173,178)
P.text('ELE 05',(1.05*s,3.0*s,0),(0,-1,0),(0,0,1),.16,WH,False)
P.glow[P.is_('lamp')]=(1,.96,.85)
P.wear*=.6; P.done(H+'/Fighter',dirt=np.where(P.is_('nozzle'),.12,0))
