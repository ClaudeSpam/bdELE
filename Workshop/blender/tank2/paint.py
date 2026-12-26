import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from paintkit import *; from shape import *
W,CW=sys.argv[1:3]; C=dict(Sand=((196,178,142),(180,161,126),(208,191,156)),Grey=((92,98,104),(80,86,92),(104,110,116)),Olive=((104,112,80),(92,100,72),(116,122,90)))[CW]
PAL={'paint':(C[0],.16,.45),'paint2':(C[1],.16,.45),'skirt':(C[1],.14,.4),'hex':(C[2],.16,.55),'hex2':(C[1],.16,.55),'white':((226,226,218),.2,.2),'stripe':((226,226,218),.2,.2),'green':((40,120,60),.6,.1),'well':((14,14,15),.02,0),'dark':((52,54,57),.10,.5),'metal':((146,149,150),.4,.6),'glass':((34,44,50),.95,0),'black':((40,42,44),.14,.6),'light':((242,238,214),.8,0),'red':((188,44,34),.6,0),'orange':((218,120,34),.3,.5),'rubber':((44,45,46),.05,.25),'wheel':(C[0],.16,.5),'track':((86,84,82),.35,.7),'tread':((92,96,92),.2,.6),'wood':((146,114,76),.1,.3),'wood2':((150,126,88),.08,.3),'olive2':((92,98,74),.1,.35),'pad':((40,40,42),.05,.2),'lens':((40,130,190),.95,0),'gun':((66,68,72),.4,.6)}
P=Paint(H+f'/{W}_maps.npz',PAL); x,y,z=P.x,P.y,P.z; far=x>4 if W=='hull' else np.abs(x)>4; body=P.is_('paint','paint2','skirt','hex','hex2')&~far
n1=P.noise((1.2,.8,1.4),21,1)
if CW=='Olive': P.fill(body&(n1>.12),(78,88,60)); P.fill(body&(P.noise((1.1,.8,1.4),57,1)>.18)&(n1<.1),(150,140,104))
ink=(44,46,48) if CW!='Grey' else (206,210,212)
if W=='hull':
    pt=P.is_('paint')&~far; P.seam(0,0,pt&(z>1.4)&(y<-1.4)); P.seam(1,-2.42,pt); P.seam(1,-1.62,pt); P.rivet([(s*1.42,yy,1.55) for s in(1,-1) for yy in np.arange(-3.6,1.9,.24)],.014,pt)
    sk=P.is_('skirt','paint2')&~far
    for s in(1,-1): P.text('07',(s*1.85,-3.12,.63),(0,s*1.,0),(0,0,1),.12,ink,sk)
    fr=P.is_('paint2')&(y>3.7)&~far; P.fill(fr&((x*4%1)<.5),(218,120,34)); P.fill(fr&((x*4%1)>=.5),(232,230,222))
    P.glow[P.is_('light')]=(1,.95,.8); P.glow[P.is_('red')]=(.9,.12,.08)
    dirt=np.where(far,.22,np.clip((1.25-z)/.9,0,1)**1.4*.5); dirt=dirt*(~P.is_('glass','light'))
else:
    g=P.is_('paint')&(x>5)&(x<7.4); t=P.is_('paint','paint2')&~far; P.seam(1,1.45,g); P.seam(1,-1.36,t&(z>.60)); P.seam(0,0,t&(z>.55)&(y>.45)); P.seam(1,-2.10,t&(z>.60))
    for s in(1,-1):
        for q in np.arange(1.60,1.88,.05): P.text('07',(s*q,-2.03,.41),(0,s*1.,0),(0,0,1),.20,ink,(P.is_('hex','paint','paint2')&~far))
    P.glow[P.is_('lens')]=(.05,.22,.34); dirt=np.clip((.4-z)/.6,0,1)*.15*(~far)
P.done(H+f"/{'HeavyHull' if W=='hull' else 'HeavyTurret'}{'' if CW=='Sand' else CW}",dirt=dirt)
