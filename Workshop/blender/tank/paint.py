import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from paintkit import *; from shape import *
W,CW=sys.argv[1:3]; C=dict(Sand=((196,178,142),(180,161,126),(208,191,156)),Grey=((92,98,104),(80,86,92),(104,110,116)),Olive=((104,112,80),(92,100,72),(116,122,90)))[CW]
PAL={'paint':(C[0],.16,.45),'paint2':(C[1],.16,.45),'skirt':(C[1],.14,.4),'hex':(C[2],.16,.55),'hex2':(C[1],.16,.55),'white':((226,226,218),.2,.2),'stripe':((226,226,218),.2,.2),'green':((40,120,60),.6,.1),'well':((14,14,15),.02,0),'dark':((52,54,57),.10,.5),'metal':((146,149,150),.4,.6),'glass':((34,44,50),.95,0),'black':((40,42,44),.14,.6),'light':((242,238,214),.8,0),'red':((188,44,34),.6,0),'orange':((218,120,34),.3,.5),'rubber':((44,45,46),.05,.25),'wheel':(C[0],.16,.5),'track':((86,84,82),.35,.7),'pad':((40,40,42),.05,.2),'lens':((40,130,190),.95,0),'gun':((66,68,72),.4,.6)}
P=Paint(H+f'/{W}_maps.npz',PAL); x,y,z=P.x,P.y,P.z; far=x>4 if W=='hull' else np.abs(x)>4; body=P.is_('paint','paint2','skirt','hex','hex2')&~far
n1=P.noise((1.2,.8,1.4),21,1)
if CW=='Olive': P.fill(body&(n1>.12),(78,88,60)); P.fill(body&(P.noise((1.1,.8,1.4),57,1)>.18)&(n1<.1),(150,140,104))
ink=(44,46,48) if CW!='Grey' else (206,210,212)
if W=='hull':
    pt=P.is_('paint')&~far; hx=P.is_('hex','hex2')&(np.abs(P.n[...,0])>.8); P.fill(hx&(z<.64)&(((z+y*.0)*9%1)<.30),tuple(int(q*.5+125) for q in C[2]))
    P.seam(0,0,pt&(z>1.2)&(y<-1.4)); P.seam(1,-1.52,pt); P.rivet([(s*1.10,yy,1.28) for s in(1,-1) for yy in np.arange(-2.6,1.6,.22)],.012,pt)
    for s in(1,-1): P.text('51',(s*1.336,-2.20,.76),(0,s*1.,0),(0,0,1),.24,ink,pt)
    P.glow[P.is_('light')]=(1,.95,.8); P.glow[P.is_('red')]=(.9,.12,.08)
    dirt=np.where(far,.22,np.clip((1.05-z)/.8,0,1)**1.4*.5); dirt=dirt*(~P.is_('glass','light'))
else:
    g=P.is_('paint')&(x>5)&(x<7.4); t=P.is_('paint')&~far; P.seam(1,1.10,g); P.seam(1,-1.12,t&(z>.60)); P.seam(0,0,t&(z>.55)&(y>.45)); P.text('WARHAUL',(6.13,1.95,.05),(0,1,0),(0,0,1),.075,ink,g&(P.n[...,0]>.3))
    P.glow[P.is_('lens')]=(.05,.22,.34); dirt=np.clip((.4-z)/.6,0,1)*.15*(~far)
P.done(H+f"/{'TankHull' if W=='hull' else 'TankTurret'}{'' if CW=='Sand' else CW}",dirt=dirt)
