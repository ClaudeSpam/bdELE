import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']
from paintkit import *; from shape import *
TOPC,LOWC,PAN,DEEP,RAM,LET=(70,76,87),(60,65,75),(82,89,101),(42,45,52),(96,103,115),(118,125,137)
PAL=dict(body=(TOPC,.16,.42),under=(LOWC,.16,.42),panel=(PAN,.18,.55),frame=((38,41,47),.25,.6),glass=((214,150,44),1.,.05),lip=(RAM,.18,.4),duct=((30,31,35),.1,.05),black=((17,18,20),.1,.05),nozzle=((118,114,110),.45,.6),burner=((40,38,36),.25,.2),bay=((206,206,196),.12,.05),bayrib=((172,172,162),.15,.1),rail=((52,54,58),.4,.3),orange=((222,112,30),.25,.4),metal=((158,161,165),.6,.5),steel=((150,153,158),.5,.25),chrome=((205,208,212),.95,.05),tyre=((30,30,32),.08,.1),hub=((172,175,178),.4,.2),lamp=((235,232,220),.6,0),strip=((196,214,150),.4,0),sensor=((30,44,56),.9,.1),radome=((52,56,64),.2,.4),dark=((40,42,48),.15,.2),hinge=((44,47,53),.15,.2))
P=Paint(H+'/umbra_maps.npz',PAL); x,y,z=P.x.copy(),P.y.copy(),P.z.copy(); up_=P.n[...,2]
# parts that were moved aside for the bake: bring their place back
wing=(x>10.2); x=np.where(wing,x-6,x); 
for y0,dy in((-20,0),): pass
ax=np.abs(x); SK=P.is_('body','under','panel'); T=P.is_('body')&(up_>.05); B=P.is_('under')&(up_<-.05); home=(ax<14.3)&(y>-9.5)&(np.abs(z)<2.4)
main=home&~((x>4.6)&~wing); W=wing&(y>-8.2)
LE=NOSE-M*ax; TE_=np.interp(ax,[t[0] for t in TE],[t[1] for t in TE])
w=.009; L=lambda d,m,k=1.:setattr(P,'line',np.maximum(P.line,np.clip(1.3-np.abs(d)/(w*k),0,1)*m*P.valid))
c33=np.cos(np.arctan(M)); edge=(LE-y)*c33; S=(T|B)&main
P.fill(S&(edge<.34),RAM); L(edge-.34,S); L(edge-.30,S,.6)                                  # radar-absorbing band along the leading edge
tail=(y-TE_)*c33; P.fill(S&~W&(tail<.26)&(tail>-.02),RAM); L(tail-.26,S&~W)
# sawtooth joints that run parallel to the edges
saw=lambda v,per:np.abs((((ax+per*.5)/per)%1)-.5)*per*M*1.0
for q,per in((3.55,1.3),(1.95,1.3),(-1.2,1.3),(-2.95,1.3)): L(y-(q-saw(ax,per)),S&(ax<4.6))
for q in(1.30,3.72,4.58): L(ax-q,S&(ax<4.6)&(edge>.34))
for e in(1.5,3.0): L(edge-e,S&(ax>4.7))
for q in(6.45,8.2,9.95,11.6): L((ax-q)+.35*np.abs(((y*1.2)%1)-.5)*0,S&W)
# quiet two-tone: slightly darker diamonds over the back, lighter crown
d=(np.abs(ax-2.72)/1.35+np.abs(y+.4)/3.4); P.fill(T&main&(d<1)&(P.id>=0 if hasattr(P,'id') else True),(62,67,77)); L((d-1)*1.2,T&main)
d2=(ax/.95+np.abs(y-.2)/2.6); P.fill(T&main&(d2<1),(78,84,96)); L((d2-1)*.9,T&main)
d3=np.abs(ax-7.0)/2.2+np.abs((edge-2.0))/1.25; P.fill(T&W&(d3<1),(62,67,77)); L((d3-1)*1.2,T&W)
# rivets, stencils
rows=lambda d,al,m,off=.05,per=.10,r=.0055:[setattr(P,'riv',np.maximum(P.riv,np.clip(1.5-np.hypot(d-q,((al/per%1)-.5)*per)/r,0,1)*m*P.valid*.8)) for q in(off,-off)]
rows(edge-.34,ax,S); [rows(ax-q,y,S&(ax<4.6)&(edge>.4)) for q in(1.30,3.72)]; [rows(ax-q,y,S&W) for q in(6.45,8.2,9.95)]; [rows(edge-e,ax,S&(ax>4.7)) for e in(1.5,3.0)]
P.p[...,0]=x; keep=P.p[...,2].copy(); P.p[...,2]=1
P.text('SPIRIT OF KERBIN',(-1.45,2.62,1),(M*.838*1.0,.838,0),(-.838,M*.838,0),.0001,LET,T&False)
pass   # no lettering on the wings: the left one is a mirror and would read backwards
P.text('NO STEP',(4.18,-3.62,1),(.838,-M*.838,0),(M*.838,.838,0),.09,LET,T&main&(ax<4.6)); P.p[...,2]=keep
# hazard edges on the bay door rims, exhaust heat, wear
P.glow[P.is_('lamp')]=(1,.96,.85); P.glow[P.is_('strip')]=(.35,.48,.16)
dirt=np.clip(P.noise((3,.5,3),21)*1.4-.35,0,1)*S*.14+np.where(P.is_('nozzle'),.12,0)
P.done(H+'/Umbra',ao=.6,brush=.02,dirt=dirt); print('PAINT ok')
