import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H+'/..']; from paintkit import *; W=sys.argv[1]
K=(34,35,37); LET=(226,224,214); base=dict(dark=((44,46,49),.12,.25),glass=((14,20,28),1.,0),metal=((150,153,157),.5,.4),tyre=((30,30,31),.06,.1),inner=((120,124,120),.12,.3),mark=((214,160,30),.18,.4),light=((250,246,230),.7,0))
PAL=dict(tug=dict(base,body=((84,92,74),.16,.6)),fire=dict(base,body=((168,26,20),.42,.35),inner=((150,152,152),.25,.3)),helo=dict(base,body=((102,109,111),.12,.4),inner=((112,122,112),.12,.4),mark=((206,150,28),.15,.5)))[W]
P=Paint(f'{H}/{W}_maps.npz',PAL); x,y,z=P.x,P.y,P.z; N=np.abs(P.n); side=N[...,0]>.6; top=P.n[...,2]>.7; B=P.is_('body'); per=lambda v,p:((v/p+.5)%1-.5)*p
def L(d,m,w=.006): P.line=np.maximum(P.line,np.clip(1.3-np.abs(d)/w,0,1)*m*P.valid)
def hazard(m,a,p=.22): P.fill(m,(218,170,34)); P.fill(m&(((a/p)%1)<.5),K)
def flat(ax,v,m,*a):
    'writes on a sloping face as if it stood straight'
    o=P.p[...,ax].copy(); P.p[...,ax]=v; P.text(*a,m); P.p[...,ax]=o
if W=='tug':
    P.fill(B&top&(z>.95)&(z<1.06),(60,64,58)); g=B&top&(z<1.06); P.c[g]*=(1+P.noise(60,3)[g]*.5)[...,None]        # walkway grit
    hazard(B&(y<-2.62)&(z<1.0),x+z); hazard(B&(y>2.72)&(z>.62)&(z<.86),x+z); hazard(B&(np.abs(x)<.66)&(y<-.44)&side&(z>.80)&(z<1.0),y+z)
    for q in(1,-1): P.text('TOW 400 T',(q*1.32,.10,.74),(0,q,0),(0,0,1),.17,LET,B&side); P.text('NO STEP',(q*1.02,-2.22,.995),(1,0,0),(0,1,0),.05,LET,top); L(y-.95,B&side&(np.abs(x)>1.25)); L(y+.62,B&side&(np.abs(x)>1.25)); L(z-.52,B&side&(np.abs(x)>1.25)&(np.abs(y)<1.05))
    P.text('07',(.60,2.25,1.02),(-1,0,0),(0,-1,0),.34,LET,top); P.rect((0,1),(.12,-.02),(1.08,1.28),B&top&(z>1.1)); P.rivet([(a,b,1.02) for a in(-1.2,1.2) for b in np.arange(-.6,1,.3)],.013)
    P.glow[P.is_('light')]=(1,.96,.85); P.glow[P.is_('mark')&(y<-2.8)]=(1,.1,.06); P.glow[P.is_('mark')&(z>1.5)]=(1,.55,.08); P.fill(P.is_('mark')&(y<-2.8),(150,22,16)); low=np.clip((.75-z)/.7,0,1); P.done(H+'/Tug',ao=.55,dirt=low**1.4*.42)
if W=='fire':
    band=B&(z>1.40)&(z<1.60); P.fill(band&(side|(P.n[...,1]<-.6)|(P.n[...,1]>.3)),(228,226,216)); P.fill(B&(z>1.36)&(z<1.40)&(N[...,2]<.7),(216,176,40)); P.fill(B&(z>2.56)&top,(196,198,196)); rf=B&top&(z>2.5); P.c[rf]*=(1+P.noise(50,3)[rf]*.35)[...,None]
    back=B&(P.n[...,1]<-.6)&(z<2.5)&(y<-3.8); v=((np.abs(x)+z)/.36)%1<.5; P.fill(back,(220,196,40)); P.fill(back&v,(168,26,20)); bp=P.is_('dark')&(y>4.1)&(z<.9); hazard(bp,np.abs(x)+z,.3)
    for q in(1,-1):
        flat(0,q*1.2,(x*q>.9)&B,'KSC FIRE & RESCUE',(q*1.2,-1.93,2.44),(0,q,0),(0,0,1),.12,LET); P.text('FIRE',(q*1.22,-1.2,2.42),(0,q,0),(0,0,1),.0001,LET,side); P.text('3',(q*1.20,1.42,1.90),(0,q,0),(0,0,1),.30,LET,side&B)
        L(y-2.62,B&side&(z>.72)&(z<2.55)); L(y-1.64,B&side&(z>.72)&(z<2.55)); L(z-1.32,B&side&(y>1.64)&(y<2.62)); [L(y-a,B&side&(z<2.5)) for a in(-.55,-3.05)]; L(z-1.30,B&side&(y<1.0))
    flat(1,4,(y>3.8)&B,'FIRE',(0,4,1.50),(-1,0,0),(0,0,1),.13,(168,26,20)); P.text('12000 L',(0,-3.96,2.2),(1,0,0),(0,0,1),.13,K,back); P.fill(P.is_('mark')&(z>2.6)&(z<2.8)&(x>0),(170,24,18)); P.fill(P.is_('mark')&(z>2.6)&(z<2.8)&(x<0),(24,60,170)); P.fill(P.is_('mark')&(y<-3.9),(150,22,16)); P.fill(P.is_('mark')&(np.abs(y-.45)<.4),(168,30,24))
    P.fill(B&(z>2.82),(222,220,212)); hazard(P.is_('mark')&(y>2.4)&(z>2.9),y,.12)
    P.glow[P.is_('light')]=(1,.96,.85); m=P.is_('mark')&(z>2.6)&(z<2.8); P.glow[m&(x>0)]=(1,.08,.05); P.glow[m&(x<0)]=(.1,.3,1); P.glow[P.is_('mark')&(y<-3.9)]=(1,.1,.06); low=np.clip((1.2-z)/1.0,0,1); P.done(H+'/FireTruck',ao=.55,dirt=low**1.5*.30)
if W=='helo':
    s=np.clip((z-2.6+P.noise((.25,.18,.2),4,2)*1.6)/.9+.5,0,1); up=np.array((78,85,88))/255; lo=np.array((128,136,138))/255; hull=B&(z<9)&(y>-15.5)&(np.hypot(x,y-1)>-1); m=hull&(z<6.4); P.c[m]=(lo*(1-s[...,None])+up*s[...,None])[m]
    out=(np.abs(x)>1.44)|(y>5.3)|(y<-7.7)|(z>4.1)|(z<.80); sk=B&out&(z<8)
    for a in(8.2,6.95,5.35,3.7,2.1,.4,-.7,-2.4,-3.95,-5.6,-7.4,-9.4,-11.3,-12.6): L(y-a,sk&(N[...,1]<.8),.009)
    for a in(1.15,2.05,3.1,3.9,4.9): L(z-a,sk&side&(y>-9),.008)
    L(x,sk&(N[...,2]>.7),.008); f=(y>-9.4)&(y<8)
    for a in(2.1,.4,-2.4,-3.95,-5.6,5.35):
        for d in(.05,-.05): e=np.abs(y-a-d)<.012; P.riv=np.maximum(P.riv,(e&sk&(np.abs(per(np.arctan2(z-2.6,np.abs(x)+1e-6)*2.2,.11))<.012)).astype(np.float32))
    band=B&(y<-12.15)&(y>-12.6)&(z<6); P.fill(band,(176,34,26)); W1=(52,58,61)
    for q in(1,-1):
        flat(0,q*1.7,sk&(x*q>1.4)&(z>3.3)&(z<4.05),'KERBIN AIR LIFT',(q*1.7,1.25,3.66),(0,q,0),(0,0,1),.27,(34,38,41)); flat(0,q*.6,B&(x*q>.2)&(N[...,2]<.85)&(y<-9)&(y>-11.4),'217',(q*.6,-10.35,4.46),(0,q,0),(0,0,1),.40,(34,38,41)); flat(0,q*.45,B&(x*q>.1)&(N[...,2]<.8)&(y<-10.9)&(y>-12.4),'TAIL ROTOR',(q*.45,-11.65,4.40),(0,q,0),(0,0,1),.12,(196,60,46)); P.text('RESCUE',(q*1.70,3.35,2.30),(0,q,0),(0,0,1),.12,W1,side&(x*q>1.4)); flat(0,q*1.3,sk&(x*q>.5)&(N[...,2]<.85)&(y>5.9)&(y<7.4),'217',(q*1.3,6.25,1.72),(0,q,0),(0,0,1),.30,W1)
    # round badge behind the window
    for q in(1,-1): r=np.hypot(y+2.9,z-3.05); c=sk&side&(x*q>1.3); P.fill(c&(r<.44),W1); P.fill(c&(r<.36),(150,158,158)); a=np.arctan2(y+2.9,z-3.05); star=.30*np.cos(np.pi/5)/np.cos(((a+np.pi/5)%(2*np.pi/5))-np.pi/5)*.62+.02; P.fill(c&(r<np.maximum(.10,.33-.42*np.abs(((a/(2*np.pi/5)+.5)%1)-.5))),W1)
    tip=P.is_('dark')&(z>5.9)&(np.hypot(x,y-1)>9.0); P.fill(tip,(206,150,28)); t2=P.is_('dark')&(y<-13)&(np.sqrt((x+.42)**2+(y+14)**2+(z-7.45)**2)>1.85); P.fill(t2,(206,150,28)); inn=P.is_('inner'); L(per(y,1.1),inn&(N[...,1]<.7)&(z>.9),.012); L(per(z-.85,.8),inn&side&(z>.9),.010); fl=inn&top&(z<1); P.c[fl]*=.62; rp=B&(y<-3.5)&(y>-7.6)&(z<.8)&(np.abs(x)<1.3)&top; P.fill(rp,(74,78,76)); P.c[rp]*=(1+P.noise(45,3)[rp]*.4)[...,None]
    st=inn&(z>.9)&(np.abs(x)>1.40); P.fill(P.is_('dark')&(np.abs(z-2.05)<.01),(80,84,80)); ex=sk&(y<-1.6)&(y>-5)&(z>4.4); dirt=np.clip((1.3-z)/1.2,0,1)*(z<1.4)*.25*B
    P.done(H+'/HeavyLift',ao=.5,dirt=dirt)
print('PAINT ok',W)
