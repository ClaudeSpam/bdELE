import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); from paintkit import *
PAL=dict(body=((170,174,176),.3,.30),collar=((150,154,158),.35,.4),cone=((186,189,190),.3,.35),white=((212,214,212),.28,.25),tip=((92,95,100),.35,.2),ports=((120,124,129),.35,.35),joint=((118,122,127),.45,.5),dark=((72,75,80),.3,.45),black=((30,31,34),.15,.1),metal=((160,163,166),.5,.6),nozzle=((84,80,78),.55,.6),race=((132,136,141),.3,.45),fin=((96,100,106),.35,.6))
P=Paint(H+'/lrsam_maps.npz',PAL); x,y,z=P.x,P.y,P.z; a=np.arctan2(z,x); near=np.abs(x)<1; R=np.hypot(x,z)
OR=(218,120,34); WH=(226,226,220); K=(44,46,50); B=P.is_('body')&near; T=P.is_('white')&near
P.fill(B&(np.abs(y-2.42)<.055),OR); P.fill(T&(np.abs(y-3.60)<.030),OR); P.fill(B&(y<.72),(112,116,121))
for q in(.72,1.06,2.02,2.36,2.48): P.seam(1,q,B)
for q in(3.53,3.67,4.26): P.seam(1,q,T,.005)
P.seam(1,4.86,T,.005); P.seam(1,2.72,near&(R>.2))
ang=lambda k,n,o=0:[2*np.pi*(i+o)/n for i in range(n)]
def ring(y0,r,n,s=.010,w=True,o=0): P.rivet([(r*np.cos(q),y0,r*np.sin(q)) for q in ang(0,n,o)],s,w&near)
for q in(.68,1.10,1.48,1.655,1.98,2.555): ring(q,.262,20)
ring(2.78,.258,20); ring(3.34,.1665,14,.007)
for q in(3.49,4.22,4.43,4.545): ring(q,.157,14,.007)
# small thrusters that shove the last stage sideways where the air is too thin to steer
for j,q in enumerate((3.795,3.86,3.925,3.99)):
    for i in range(16):
        b=2*np.pi*(i+.5*(j%2))/16; d=np.sqrt((y-q)**2+(.161*np.angle(np.exp(1j*(a-b))))**2); m=P.is_('ports')&near; P.line=np.maximum(P.line,np.clip(1.3-np.abs(d-.019)/.005,0,1)*m); P.fill(m&(d<.017),(26,27,30),.1)
# hatches on the booster, away from the cable covers
arc=lambda b,r=.262:r*np.angle(np.exp(1j*(a-b)))
for b in(np.pi/2,-np.pi/2):
    for q in(1.25,2.18):
        d=np.maximum(np.abs(y-q)-.09,np.abs(arc(b))-.075); P.line=np.maximum(P.line,np.clip(1.3-np.abs(d)/.006,0,1)*B); P.fill(B&(d<0),(188,191,192))
    for s in(1,): P.text('ELE  LR-240',(0,1.86,np.sign(b)*.262),(0,-1,0),(np.sign(b),0,0),.044,K,B&(z*np.sign(b)>0))
f=P.is_('fin'); P.fill(f&(z>.165),OR)
P.wear*=.8
P.done(H+'/LRSam',dirt=np.where(P.is_('nozzle'),.0,np.clip((.35-y)/.6,0,1)*.35*near))
