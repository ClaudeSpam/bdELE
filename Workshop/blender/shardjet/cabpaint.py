import sys,os,json,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from paintkit import *
PAL=dict(tub=((104,112,116),.12,.35),floor=((52,54,57),.15,.5),frame=((34,35,38),.12,.25),dash=((44,46,49),.10,.35),deck=((24,24,26),.04,.05),panel=((66,70,73),.15,.45),seat=((62,68,52),.06,.10),shell=((78,82,84),.25,.5),belt=((150,140,104),.08,.2),hazard=((222,176,44),.18,.4),metal=((158,161,165),.55,.4),metal2=((88,92,96),.4,.45),steel=((150,153,158),.5,.35),orange=((214,98,36),.2,.35),red=((176,40,30),.2,.3),black=((26,27,29),.2,.3),key=((56,60,64),.2,.4),cream=((220,214,196),.1,.1),rubber=((32,33,35),.1,.15),button=((52,55,59),.25,.35),dial=((12,14,16),.8,0),dark=((30,31,33),.2,.1),lamp=((252,246,226),.4,0),lampA=((232,150,30),.4,0),lampG=((70,190,90),.4,0),cut=((40,40,42),.1,0))
P=Paint(H+'/cockpit_maps.npz',PAL); J=json.load(open(H+'/cockpit.json')); x,y,z=P.x,P.y,P.z; I=(230,226,208); bt=P.is_('button'); st=P.is_('seat'); P.c[st]*=(1+P.noise(70,4)*.4)[st][:,None]
fl=P.is_('floor'); P.line=np.maximum(P.line,(fl&(((x+y)*11%1<.12)^((x-y)*11%1<.12))).astype(np.float32)*.5); hz=P.is_('hazard'); P.fill(hz&(((x+y+z)*22%1)<.5),(30,30,32))
N=dict(engine='ENGINE',gear='GEAR',brake='BRAKE',light='LIGHT',sas='SAS',auto='PILOT',guard='GUARD',radar='RADAR',bays='BAYS',fuel='REFUEL',canopy='CANOPY',exit='EXIT')
pn=P.is_('panel'); N['exit']='CLIMB OUT'; N['guard']='MASTER ARM'
for k,(c,u,v) in J['lab'].items(): P.text(N[k],c,u,v,min(.0125,.080/len(N[k])),I,pn,glow=.7)
tb=P.is_('tub'); [P.seam(1,q,tb,.003) for q in(1.9,2.3,2.7,3.1,3.5)]; P.seam(2,.70,tb,.003)
for q in(1,-1): P.text('CANOPY JETTISON' if q<0 else 'OXYGEN',(q*.575,2.25,.735),(0,-q,0),(0,0,1),.026,(214,176,60),tb&(x*q>.4))
P.text('MASTER ARM LIVE ONLY OVER RANGE',(0,1.553,1.06),(-1,0,0),(0,0,1),.024,(210,204,186),tb)
pn=P.is_('panel')
for q,L in((1,('RADIO','ECM','OXYGEN')),(-1,('FUEL','ENGINE START'))):
    for t,yk in zip(L,(1.86,2.00,2.14)): P.text(t,(q*.42,yk-.040,.513),(1,0,0),(0,1,0),.013,I,pn&(P.n[...,2]>.7),glow=.45)
P.text('POWER',(-.42,2.18,.513),(1,0,0),(0,1,0),.013,I,pn&(P.n[...,2]>.7),glow=.45)
d=P.is_('dial'); n=np.array(J['n'])
for q in(1,-1):
    for zc in((.80,.715) if q>0 else (.80,)):
        c=np.array((q*.405,2.715+.06*(zc-.585)/.31,zc)); r=np.linalg.norm(P.p-c,axis=2); a=np.arctan2(z-zc,x-q*.405); near=d&(r<.04); P.fill(near&(r>.022)&(np.abs(((a/(np.pi/6))%1)-.5)>.38),(230,230,220)); P.fill(near&(r<.022)&(np.abs(np.sin(a-1.0))*r<.0022)&(np.cos(a-1.0)>0),(240,140,40))
P.glow[P.is_('lamp')]=(1,.95,.82); P.glow[P.is_('lampA')]=(.5,.28,.03); P.glow[P.is_('lampG')]=(.08,.42,.14); P.glow=np.maximum(P.glow,P.c*.17*np.clip(P.ao,0,1)[...,None]); P.done(H+'/ShardCab',ao=.7,brush=.02); print('CABPAINT ok')
