import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); from paintkit import *
K=sys.argv[1]; SAM=K=='sam'
G=(118,126,92)
PAL={'tread':((92,96,92),.2,.6),'olive':(G,.18,.45),'tube':((128,136,100),.18,.4),'rib':((104,112,80),.2,.5),'inner':((58,60,60),.1,.5),'panel':((206,207,198),.22,.5) if not SAM else ((108,116,84),.2,.45),'black':((52,54,58),.16,.7),'dark':((66,68,72),.12,.5),'metal':((156,159,162),.42,.6),'chrome':((214,217,220),.6,.2),'red':((188,44,34),.6,0),'orange':((218,120,34),.3,.6)}
P=Paint(f'{H}/launch_{K}_maps.npz',PAL); x,y,z=P.x,P.y,P.z
d=P.is_('tread'); P.line=np.maximum(P.line,(d&(((x+y)*9%1<.12)^((x-y)*9%1<.12))).astype(np.float32)*.6)
if SAM:
    t=P.is_('tube'); P.fill(t&(np.abs(y-.35)<.10),(232,230,222)); P.fill(t&(np.abs(y-.22)<.03),(218,120,34)); P.line=np.maximum(P.line,(t&(np.abs(y+3.15)<.006)).astype(np.float32))
    dm=np.abs(y+.55)+np.minimum(np.abs(z-1.95),np.abs(z-2.74)); s=t&(np.abs(x)>.55); P.fill(s&(dm<.17),(218,120,34)); P.fill(s&(dm<.12),(232,230,222)); P.fill(s&(dm<.07),(218,120,34))
o=P.is_('olive')&(np.abs(x)>.95)&(z>1); P.fill(o&((y*2.5%1)<.5)&((y<-4.3)|(y>.1)),(218,120,34)); P.fill(o&((y*2.5%1)>=.5)&((y<-4.3)|(y>.1)),(232,230,222))
P.glow[P.is_('red')]=(.9,.12,.08)
P.done(f"{H}/Launch{'Sam' if SAM else 'Rail'}",dirt=np.clip((1-z)/.95,0,1)**2*.4)
