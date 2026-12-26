import sys,os,json,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from paintkit import *; from shape import *
W='cockpit'; PAL={'cream':((198,196,186),.12,.25),'panel':((112,118,120),.15,.4),'dash':((58,60,64),.14,.5),'black':((38,39,42),.2,.4),'rubber':((34,35,37),.08,.2),'carpet':((64,66,68),.2,.5),'orange':((206,92,40),.18,.3),'seat':((50,51,55),.08,.15),'metal':((150,153,157),.5,.4),'shutter':((180,174,160),.15,.2),'lamp':((250,244,226),.4,0),'button':((66,68,72),.25,.3),'bay':((172,178,178),.12,.35),'hazard':((222,170,40),.15,.3),'dark':((62,64,68),.12,.5),'olive':((96,106,78),.15,.5),'steel':((190,194,198),.6,.3),'brass':((196,150,66),.7,.35),'glass':((90,140,160),.95,0)}
P=Paint(H+f'/{W}_maps.npz',PAL); J=json.load(open(H+f'/{W}.json')); x,y,z=P.x,P.y,P.z; I=(226,222,206); bt=P.is_('button')
hz=P.is_('hazard'); P.fill(hz&(((x+y+z)*11%1)<.5),(40,40,42)); fl=P.is_('carpet'); P.line=np.maximum(P.line,(fl&(((x+y)*9%1<.12)^((x-y)*9%1<.12))).astype(np.float32)*.5); st=P.is_('seat'); P.c[st]*=(1+P.noise(60,4)*.35)[st][:,None]
N=dict(rotor='ENGINE',gear='GEAR',light='LIGHT',bays='BAYS',sas='CRUISE',flares='FLARES',auto='AUTO',hatchP='CANOPY',hatchG='CANOPY',radar='RADAR',lock='LOCK',eye='SIGHT',guns='GUN',missile='MISSILE',fire='FIRE',guard2='GUARD')
for g,(c,q) in J['place'].items():
    if g.startswith('btn_'): t=N[g[4:]]; P.text(t,c,J['u'],J['v'],.0155 if len(t)<6 else .0118,I,bt,glow=.9)
P.fill(bt&(np.linalg.norm(P.p-np.array(J['place']['btn_fire'][0],np.float32),axis=2)<.044)&(P.n[...,2]<.9),(180,40,30))
P.glow[P.is_('lamp')]=(1,.95,.82); P.glow=np.maximum(P.glow,P.c*.16*np.clip(P.ao,0,1)[...,None]); P.glow=np.maximum(P.glow,(P.is_('glass')[...,None])*np.array((.10,.22,.28),np.float32)); P.done(H+'/HeliCab',ao=.7,brush=.02)
