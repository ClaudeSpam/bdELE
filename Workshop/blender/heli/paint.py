import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from paintkit import *; from shape import *
W,CW=sys.argv[1:3]; C=dict(Black=((57,59,62),(48,50,53)),Olive=((92,98,72),(80,87,63)),Grey=((128,133,137),(114,119,124)))[CW]
PAL={'paint':(C[0],.26,0),'paint2':(C[1],.2,.6),'dark2':((44,46,50),.15,.5),'dome':(C[0],.26,0),'frame':((30,32,36),.3,0),'glass':((150,112,58),.95,0),'well':((18,18,20),.02,0),'dark':((38,40,43),.14,.5),'metal':((132,136,139),.45,.6),'black':((14,15,17),.5,0),'light':((250,190,96),.8,0),'red':((188,44,34),.6,0),'green':((40,160,80),.6,0),'seat':((70,74,62),.06,.2),'screen':((40,190,110),.6,0),'form':((178,196,150),.4,0),'orange':((218,120,34),.3,.5),'rubber':((36,37,38),.05,.2),'lens':((16,44,60),.98,0),'lensr':((96,38,26),.98,0),'gun':((58,60,64),.45,.6),'burnt':((86,74,66),.4,.5),'bay':((150,158,148),.12,.3),'brass':((196,150,66),.7,.35),'blade':((44,46,49),.12,0),'tip':((84,87,90),.2,.3)}
if W=='rotor': PAL['metal']=((66,69,73),.4,.5)
P=Paint(H+f'/{W}_maps.npz',PAL); x,y,z=P.x,P.y,P.z; ink=(150,154,158) if CW=='Black' else (40,42,44)
PAL_=0
if W=='body':
    far=(np.abs(x)>4)|(y>9)|(z<-1); t=P.is_('paint','paint2')&~far; pt=P.is_('paint')&~far
    if CW=='Olive': P.fill(t&(P.noise((1.0,.6,1.2),21,1)>.12),(66,72,52))
    tri=lambda q:np.abs((q%1)-.5)*4-1; pn=(P.is_('paint')&~far)|(np.abs(np.abs(x)-9)<.6)&P.is_('paint'); hull=pn&(y>-5.3)
    bx=np.where(np.abs(x)>4,np.sign(x)*(np.abs(x)-9+.77),x); bz=np.where(np.abs(x)>4,z+1.84,z)            # the doors are baked out to the side
    cuts=[-4.75,-3.95,-3.1,-2.2,-1.3,.5,1.35,2.05,2.95,3.95,4.62]; fine=[-4.35,-3.52,-2.65,-1.75,-.4,.92,1.70,2.50,3.45,4.28]; j=y-.035*tri(bz/.22); cell=np.searchsorted(np.array(cuts),j)
    band=np.where(bz<1.05,0,np.where(bz<1.82,1,2)); tone=np.random.default_rng(5).uniform(-.10,.10,(16,3))[cell,band]; tone=np.where(hull,tone,0)
    P.c*=(1+tone)[...,None]
    for q in cuts: P.line=np.maximum(P.line,np.clip(1.4-np.abs(j-q)/.0055,0,1)*hull*.5)
    for zz in(1.055,1.83): P.line=np.maximum(P.line,np.clip(1.4-np.abs(bz-zz)/.0045,0,1)*hull*(y<3.4)*(np.abs(P.n[...,1])<.8)*.4)
    for i_,q in enumerate(fine):                                          # half-height joints, staggered between bands
        P.line=np.maximum(P.line,np.clip(1.4-np.abs(y-q)/.0045,0,1)*hull*((band==(i_%3))|(band==((i_+1)%3)))*.30)
    P.line=np.maximum(P.line,np.clip(1.4-np.abs(bz-1.46)/.004,0,1)*hull*(y<-1.35)*(y>-4.75)*.3); P.line=np.maximum(P.line,np.clip(1.4-np.abs(z-.78)/.004,0,1)*hull*(y<3.4)*(y>-2.2)*.3)
    P.line=np.maximum(P.line,np.clip(1.4-np.abs(np.abs(x)-.16)/.0045,0,1)*hull*(P.n[...,2]>.5)*(y<.4)*.3)
    for q in cuts:                                                          # flush fasteners either side of each joint
        for d in(-.045,.045): P.riv=np.maximum(P.riv,np.clip(1.6-np.hypot(j-q-d,((bz/.075)%1-.5)*.075)/.0075,0,1)*hull*.30)
    acc=lambda ax,lo,hi,w=.35:(P.rect(ax,lo,hi,hull,.0055))
    keep=P.line.copy(); P.line[:]=0
    for lo,hi in(((-3.75,1.42),(-3.3,1.66)),((1.42,1.20),(1.9,1.58)),((2.12,1.20),(2.38,1.46)),((-1.95,1.22),(-1.5,1.62)),((.70,.70),(1.2,.92)),((3.05,1.12),(3.4,1.32)),((-2.95,1.0),(-2.4,1.2)),((-4.65,1.45),(-4.45,1.60)),((-1.15,1.90),(-.6,2.02)),((1.45,.62),(1.9,.86))): P.rect((1,2),lo,hi,hull&(np.abs(P.n[...,0])>.4))
    for lo,hi in(((-1.0,-1.6),(1.0,-.6)),): P.rect((0,1),(-.20,4.10),(.20,4.50),hull&(P.n[...,2]>.5)); P.rect((0,1),(-.30,-.9),(.30,.2),hull&(P.n[...,2]<-.5)); P.rect((0,1),(-.28,1.0),(.28,2.4),hull&(P.n[...,2]<-.5))
    for k in range(7): P.rect((1,2),(-1.55-.09*k,2.14),(-1.51-.09*k,2.36),hull&(np.abs(x)>.7)&(z>2),.012)      # engine louvres
    P.line=np.maximum(keep,P.line*.55)
    P.fill(hull&(j>4.62),(40,42,45)); P.fill(P.is_('paint')&(np.abs(x)>.5)&(z>FZ+1.25)&(y<-5),(44,46,49))
    def tag(txt,yy,k,h,col=ink,lo=1,hi=2):
        a1,z1,a2,z2=[float(np.interp(yy,[q[0] for q in ST],[q[i] for q in ST])) for i in(1+2*lo,2+2*lo,1+2*hi,2+2*hi)]
        for s in(1,-1): v=np.array((s*(a2-a1),0,z2-z1)); c=np.array((s*(a1+(a2-a1)*k),yy,z1+(z2-z1)*k)); P.text(txt,tuple(c),(0,s,0),tuple(v),h,col,hull&(x*s>0))
    dim=(118,121,124); amb=red=(96,99,102)
    tag('07',-4.35,.52,.20); tag('KSC',-3.52,.30,.07,dim); tag('RESCUE',1.70,.42,.055,amb); tag('NO STEP',-2.62,.80,.045,dim); tag('MISSILE BAY KEEP CLEAR',.95,.16,.036,amb); tag('JACK POINT',-1.72,.12,.030,dim); tag('DANGER INTAKE',.66,1.18,.035,red,1,2)
    for yy,k in((-3.52,.72),(-1.72,.82)): tag('A-%d'%int(abs(yy)*10),yy,k,.026,dim)
    tag('FUEL JP-K',-2.62,.32,.030,dim); tag('GND',-3.0,.18,.026,dim); tag('STEP',1.32,.55,.03,dim); tag('STEP',2.90,.55,.03,dim)
    P.fill(P.is_('paint')&(np.hypot(y-FY,z-FZ)<FR+.2)&(np.hypot(y-FY,z-FZ)>FR+.02)&(y<-5.2)&(np.abs(x)<.4),(47,49,52))
    edge=P.is_('paint')&(y<-5.3)&(np.hypot(y-FY,z-FZ)>FR+.2); [P.seam(2,zz,edge,.004) for zz in(FZ+.95,FZ+1.22)]; P.line=np.clip(P.line,0,.55)*.62; P.riv*=.75
    grime=P.noise((5,5,5),77,3); P.c*=(1+np.where(pn,grime*.13,0))[...,None]; P.sp=np.clip(P.sp*(1+np.where(pn,grime*.9,0)),.02,1)     # patchy sheen
    st=P.noise((2.2,.5,2.2),31,2); P.c*=(1+np.where(pn,st*.16,0))[...,None]                 # long faint streaks along the airflow
    sm=np.clip(1-np.hypot(np.hypot((np.abs(x)-.6)/.5,(y+2.9)/1.0),(z-2.05)/.35),0,1)*.6*(~far); dirt=np.clip((.95-z)/.6,0,1)*.14*(~far); P.c*=(1-sm*.75)[...,None]
    P.glow[P.is_('light')]=(1,.80,.42); P.glow[P.is_('screen')]=(.15,.75,.42); P.glow[P.is_('form')]=(.42,.55,.26); P.glow[P.is_('red')]=(.9,.12,.08); P.glow[P.is_('green')]=(.1,.8,.3); P.glow[P.is_('lens')]=(.05,.22,.34); P.glow[P.is_('lensr')]=(.30,.07,.02)
    P.done(H+'/HeliBody'+('' if CW=='Black' else CW),dirt=dirt)
else:
    P.glow[P.is_('lens')]=(.05,.22,.34)
    P.done(H+'/HeliRotor'+('' if CW=='Black' else CW))
