import sys,os,json,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from paintkit import *; from shape import *
PAL={'cream':((198,198,188),.12,.25),'panel':((104,110,116),.15,.4),'dash':((56,60,66),.14,.5),'black':((36,38,42),.2,.4),'rubber':((34,35,38),.08,.2),'carpet':((54,58,64),.02,0),'tread':((74,78,84),.2,.5),'orange':((206,98,40),.18,.3),'seat':((50,54,60),.08,.15),'bunk':((92,56,46),.04,.1),'blanket':((128,58,44),.03,0),'metal':((160,163,166),.6,.4),'shutter':((176,176,166),.15,.2),'lamp':((250,246,232),.4,0),'button':((66,70,76),.25,.3)}
P=Paint(H+'/cockpit_maps.npz',PAL); J=json.load(open(H+'/cockpit.json')); x,y,z=P.x,P.y,P.z; WH=(236,232,214); BK=(66,68,70)
c=P.is_('cream'); [P.seam(1,q,c,.006) for q in(1.0,2.0,3.0,4.0)]; P.seam(2,1.5,c&(z>.8),.006); P.seam(2,-.95,c&(z<0),.006)
fl=P.is_('carpet'); P.c[fl]*=(1+P.noise(38,2)*.5)[fl][:,None]; q=((np.floor(x*5)+np.floor(y*5))%2==0); P.c[fl&q]*=.90; t=P.is_('tread'); q=((np.floor(x*14)+np.floor(y*14))%2==0); P.c[t&q]*=.90
for i in('seat','bunk','blanket'): m=P.is_(i); P.c[m]*=(1+P.noise(60,4)*.35)[m][:,None]
P.fill(P.is_('blanket')&(((y*6)%1)<.12),(214,196,160)); sh=P.is_('shutter')&(z>1.4)&(x<-2.1); P.line=np.maximum(P.line,(sh&((z*50%1)<.18)).astype(np.float32)*.7)
bt=P.is_('button')
for k,s in dict(gear='GEAR',flaps='FLAPS',brake='BRAKE',light='LIGHT',engine='ENGINE',reverse='REVERSE',sas='SAS',ramp='RAMP',ramp2='RAMP',latch='TIE DOWN',release='RELEASE',drop='AIRDROP',hold='LIGHTS',auto='AUTO TIE',bell='BELL',exit='EXIT').items():
    P.text(s,J['place']['btn_'+k][0],*J['uv'][k],.0145 if len(s)<6 else .0118 if len(s)<7 else .0098,WH,bt,glow=.9)
dr=np.linalg.norm(P.p-np.array(J['place']['btn_drop'][0],np.float32),axis=2)<.058; P.fill(bt&dr&(P.n[...,2]<.8),(180,40,30))
S_=P.is_('shutter','cream','panel'); P.text('CARGO HOLD',(0,Y0:=J['Y0'],-.13),(-1,0,0),(0,0,1),.09,BK,c&(z<0)); P.text('EMERGENCY EXIT',(-3.05,2.38,-.62),(0,1,0),(0,0,1),.055,BK,P.is_('shutter')&(z<0)&(x<-2.5)&(y>1.9)&(y<2.85))
P.text('LOADMASTER',(-2.18,3.05,1.62),(0,1,0),(0,0,1),.06,BK,P.is_('shutter')&(z>1)&(x<-2.1)&(y>2.2)); P.text('LOADING PLAN',(-1.5,.12,-.80),(-1,0,0),(0,0,1),.045,BK,c&(z<0))
pl=c&(z<-.7)&(z>-1.3)&(x<-1.0)&(x>-2.0)&(y<.2)
for a,b in((-1.86,-1.50),(-1.46,-1.10)): 
    for zc,h,k in((-1.0,.12,(206,98,40)),(-1.16,.12,(90,110,80))): P.fill(pl&(x>a)&(x<b)&(np.abs(z-zc)<h/2),k,.5)
d=P.is_('dash'); P.seam(0,0,d&(y>5.7),.005); [P.seam(0,s*q,d&(y>5.7),.005) for s in(1,-1) for q in(.40,1.27,1.72)]; P.text('STRATOHAUL',(0,5.865,.875),(1,0,0),(0,-.1,1),.03,(214,120,40),P.is_('black')&(y>5.7),glow=.5)
P.glow[P.is_('lamp')]=(1,.95,.84); P.glow=np.maximum(P.glow,P.c*.17*np.clip(P.ao,0,1)[...,None])
P.done(H+'/LiftDeck',ao=.6,brush=.02)
print('PAINT deck')
