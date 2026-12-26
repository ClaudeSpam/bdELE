import sys,os,json,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from paintkit import *
s=open(H+'/../heli/cabpaint.py').read(); PAL=eval(s[s.index('PAL=')+4:s.index("\nP=Paint")])
P=Paint(H+'/cockpit_maps.npz',PAL); J=json.load(open(H+'/cockpit.json')); x,y,z=P.x,P.y,P.z; I=(226,222,206); bt=P.is_('button')
P.c[P.is_('cream')]=np.array((88,94,100))/255; st=P.is_('seat'); P.c[st]*=(1+P.noise(60,4)*.35)[st][:,None]
for n,(c,q) in J['place'].items():
    if n.startswith('btn_'): t=dict(engine='ENGINE',gear='GEAR',flaps='FLAPS',bays='BAYS',sas='SAS',brake='BRAKE',light='LIGHT',exit='EXIT')[n[4:]]; P.text(t,c,J['u'],J['v'],.0145,I,bt,glow=.9)
P.glow[P.is_('lamp')]=(1,.95,.82); P.glow=np.maximum(P.glow,P.c*.16*np.clip(P.ao,0,1)[...,None]); P.done(H+'/FtrCab',ao=.7,brush=.02)
