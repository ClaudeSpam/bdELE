import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from paintkit import *; from shape import *
W,CW=sys.argv[1:3]; C=dict(Black=((50,53,58),(43,46,51)),Olive=((92,98,72),(80,87,63)),Grey=((128,133,137),(114,119,124)))[CW]
PAL={'paint':(C[0],.2,.5),'paint2':(C[1],.2,.6),'dark2':((44,46,50),.15,.5),'dome':(C[0],.22,.25),'frame':((34,36,40),.25,.6),'glass':((150,112,58),.95,0),'well':((18,18,20),.02,0),'dark':((38,40,43),.14,.5),'metal':((132,136,139),.45,.6),'black':((26,27,29),.2,.4),'light':((242,238,214),.8,0),'red':((188,44,34),.6,0),'green':((40,160,80),.6,0),'orange':((218,120,34),.3,.5),'rubber':((36,37,38),.05,.2),'lens':((24,70,96),.98,0),'lensr':((96,38,26),.98,0),'gun':((58,60,64),.45,.6),'burnt':((86,74,66),.4,.5),'bay':((150,158,148),.12,.3),'brass':((196,150,66),.7,.35),'blade':((44,46,49),.12,.35),'tip':((226,176,40),.2,.3)}
if W=='rotor': PAL['metal']=((66,69,73),.4,.5)
P=Paint(H+f'/{W}_maps.npz',PAL); x,y,z=P.x,P.y,P.z; ink=(150,154,158) if CW=='Black' else (40,42,44)
PAL_=0
if W=='body':
    far=(np.abs(x)>4)|(y>9)|(z<-1); t=P.is_('paint','paint2')&~far; pt=P.is_('paint')&~far
    if CW=='Olive': P.fill(t&(P.noise((1.0,.6,1.2),21,1)>.12),(66,72,52))
    P.fill(t&(z<.98)&(P.n[...,2]<-.35),tuple(int(q*.82) for q in C[1]))
    for q in(-4.6,-3.0,-2.05,.56,2.05,3.52,4.0): P.seam(1,q,pt&(np.abs(x)<1.06))
    for s in(1,-1): P.text('07',(s*.31,-4.02,1.62),(0,s,0),(0,0,1),.20,ink,t); P.text('WRAITH',(s*.56,-2.90,1.46),(0,s,0),(0,0,1),.11,ink,t)
    sm=np.clip(1-np.hypot(np.hypot((np.abs(x)-.6)/.5,(y+2.9)/1.0),(z-2.05)/.35),0,1)*.6*(~far); dirt=np.clip((.95-z)/.6,0,1)*.14*(~far); P.c*=(1-sm*.75)[...,None]
    P.glow[P.is_('light')]=(1,.95,.8); P.glow[P.is_('red')]=(.9,.12,.08); P.glow[P.is_('green')]=(.1,.8,.3); P.glow[P.is_('lens')]=(.05,.22,.34); P.glow[P.is_('lensr')]=(.30,.07,.02)
    P.done(H+'/HeliBody'+('' if CW=='Black' else CW),dirt=dirt)
else:
    P.seam(2,DOME-.04,P.is_('dome'),.008); P.rivet([(-4+.52*np.cos(a),.52*np.sin(a),DOME-.075) for a in np.linspace(0,6.283,28,endpoint=False)],.012,P.is_('dome')); P.glow[P.is_('lens')]=(.05,.22,.34)
    P.done(H+'/HeliRotor'+('' if CW=='Black' else CW))
