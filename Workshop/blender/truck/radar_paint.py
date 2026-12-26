import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); from paintkit import *
G=(118,126,92)
PAL={'tread':((92,96,92),.2,.6),'olive':(G,.18,.45),'roof':((126,133,100),.16,.4),'panel':((104,112,80),.2,.45),'face':((196,196,182),.14,.25),'face2':((78,82,84),.2,.3),'black':((52,54,58),.16,.7),'dark':((66,68,72),.12,.5),'metal':((156,159,162),.42,.6),'chrome':((214,217,220),.6,.2),'red':((188,44,34),.6,0),'orange':((218,120,34),.3,.6)}
P=Paint(f'{H}/radar_maps.npz',PAL); x,y,z=P.x,P.y,P.z
d=P.is_('tread'); P.line=np.maximum(P.line,(d&(((x+y)*9%1<.12)^((x-y)*9%1<.12))).astype(np.float32)*.6)
f=P.is_('face'); arr=f&(y<-1.9); srch=f&(y>-1.9)
# tracking face: big modules, with the thin grid of elements inside each
gl=lambda u,p,w:(np.abs(((u/p+.5)%1)-.5)*p<w)
P.line=np.maximum(P.line,(arr&(gl(x,.31,.007)|gl(y+3.29,.31,.007))).astype(np.float32)); P.line=np.maximum(P.line,(arr&(gl(x,.0775,.003)|gl(y+3.29,.0775,.003))).astype(np.float32)*.35)
P.line=np.maximum(P.line,(srch&(gl(z-3.27,.11,.006)|gl(x,.14,.004))).astype(np.float32)*.8)
o=P.is_('olive')&(np.abs(x)>.95)&(z>1)&(z<1.3); s=(o&((y<-4.3)|(y>.1))); P.fill(s&((y*2.5%1)<.5),(218,120,34)); P.fill(s&((y*2.5%1)>=.5),(232,230,222))
c=P.is_('olive')&(z>1.25)&(z<2.6)&(np.abs(x)>.90)&(np.abs(x)<2)&(y>-1.5)&(y<.55); P.fill(c&(np.abs(z-2.46)<.045),(232,230,222)); P.fill(c&(np.abs(z-2.395)<.018),(218,120,34))
P.glow[P.is_('red')]=(.9,.12,.08)
P.done(f"{H}/Radar",dirt=np.clip((1-z)/.95,0,1)**2*.4)
