import sys,os,json,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); from paintkit import *
PAL={'cream':((206,199,184),.12,.25),'panel':((104,106,108),.15,.4),'dash':((58,60,64),.14,.5),'black':((38,39,42),.2,.4),'rubber':((34,35,37),.08,.2),'carpet':((52,53,56),.02,0),'orange':((206,92,40),.18,.3),'seat':((50,51,55),.08,.15),'bunk':((112,62,48),.04,.1),'blanket':((128,48,40),.03,0),'metal':((160,163,166),.6,.4),'shutter':((180,174,160),.15,.2),'lamp':((250,244,226),.4,0),'button':((66,68,72),.25,.3)}
P=Paint(H+'/crew_maps.npz',PAL); J=json.load(open(H+'/crew.json')); x,y,z=P.x,P.y,P.z
sh=P.is_('shutter'); P.line=np.maximum(P.line,(sh&((z*62%1)<.18)).astype(np.float32)*.7); c=P.is_('cream'); P.seam(2,2.22,c&(np.abs(x)>.8)); P.seam(0,0,c&(z>2.55)); P.seam(1,.75,c&(z>2.55)); P.seam(1,.66,c&(np.abs(x)>.8))
fl=P.is_('carpet'); P.c[fl]*=(1+P.noise(38,2)*.5)[fl][:,None]; q=((np.floor(x*9)+np.floor(y*9))%3==0); P.c[fl&q]*=.82
for i in('seat','bunk','blanket'):
    m=P.is_(i); P.c[m]*=(1+P.noise(60,4)*.35)[m][:,None]
st=P.is_('seat'); P.line=np.maximum(P.line,(st&((np.abs(np.abs(x)-.55)*14%1)<.10)).astype(np.float32)*.5); bl=P.is_('blanket')&(z<2.4); P.fill(bl&((x*7%1)<.12),(214,190,150)); d=P.is_('panel'); P.seam(0,0,d&(y>.3)&(y<.45)&(z<1.7)); P.rect((1,2),(.72,1.06),(1.60,1.52),d&(np.abs(x)>.85))
P.rivet([(s*.9,yy,1.50) for s in(-1,1) for yy in(.76,1.0,1.3,1.56)]+[(xx,1.92,1.54) for xx in np.arange(-.8,.9,.2)],.009,d)
bt=P.is_('button'); u,v=(1,0,0),J['face']
for k,t in dict(light='LIGHT',brake='BRAKE',stow2='STOW',jacks='JACKS',horn='HORN',engine='ENGINE',guard2='GUARD',exit='EXIT').items():
    P.text(t,J['place']['btn_'+k][0],u,v,.0125 if len(t)<6 else .0105,(236,232,214),bt,glow=.9)
for k,t in dict(radar='RADAR',lock='LOCK',drop='UNLOCK',guard='GUARD',guns='GUNS',missile='MISSILE',fire='FIRE',stow='STOW').items(): P.text(t,J['place']['btn_'+k][0],*J['desk'],.016 if len(t)<6 else .0125 if len(t)<7 else .0108,(236,232,214),bt,glow=.9)
fb=np.linalg.norm(P.p-np.array(J['place']['btn_fire'][0],np.float32),axis=2)<.055; P.fill(bt&fb&(P.n[...,2]<.9),(180,40,30))
P.text('CREW DOOR',(-.866,-1.46,2.05),(0,1,0),(0,0,1),.05,(70,68,62),sh); P.text('MIND THE TURRET',(-.45,-1.787,1.95),(-1,0,0),(0,0,1),.03,(190,60,40),c)
P.text('RADAR',(.61,-.20,2.38),(0,-1,0),(0,0,1),.05,(70,68,62),sh); P.text('GUNNER',(.61,-1.03,2.38),(0,-1,0),(0,0,1),.05,(70,68,62),sh)
P.text('WARHAUL',(0,1.40,2.27),(1,0,0),(0,0,1),.03,(214,120,40),P.is_('black'),glow=.5); P.text('NO KERBALS ON THE ROOF',(0,1.394,2.40),(1,0,0),(0,0,1),.018,(70,68,62),sh)
P.glow[P.is_('lamp')]=(1,.95,.82); P.glow=np.maximum(P.glow,P.c*.16*np.clip(P.ao,0,1)[...,None])       # a little self-light so the cab is never pitch black
P.done(H+'/Crew',ao=.7,brush=.02)
