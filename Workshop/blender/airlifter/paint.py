import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from paintkit import *; from shape import *
W=sys.argv[1]; NAME=dict(nose='LiftNose',hold='LiftHold',tail='LiftTail',wing='LiftWing',misc='LiftMisc')[W]
PAL={'skin':((204,206,204),.16,.45),'band':((58,61,66),.2,.5),'move':((150,154,158),.18,.4),'lining':((150,158,148),.10,.15),'frame':((126,136,126),.14,.3),'tread':((70,73,78),.22,.5),'dark':((48,50,54),.15,.35),'black':((27,28,31),.25,.2),'orange':((206,98,40),.18,.4),'metal':((150,153,157),.6,.4),'lamp':((250,246,232),.4,0),'net':((128,58,44),.03,.1),'glass':((34,62,84),1.0,.05),'door':((150,154,158),.2,.5),'light':((240,240,226),.7,0),'red':((178,34,28),.4,0),'panel':((116,122,126),.15,.4),'shutter':((176,176,166),.15,.2),'rubber':((33,34,36),.08,.3),'chrome':((196,199,204),.85,.2),'glowy':((255,120,40),.2,0),'cream':((206,202,184),.12,.25)}
P=Paint(f'{H}/{W}_maps.npz',PAL); x,y,z=P.x,P.y,P.z; sk=P.is_('skin','move'); up=P.n[...,2]; WH=(226,228,228); DK=(38,40,44); GR=(132,137,143); CH=(56,59,64); OR=(206,98,40)
def tone(m,k): P.c[m]*=k
if W in('nose','hold','tail'):
    hull=sk&(np.abs(x)<5.2)&(z<4)&(z>-4); P.fill(hull&(z<-1.15),GR); P.fill(hull&(z<-1.15)&(np.abs(z+1.15)<.035),CH)
    P.fill(hull&(np.abs(P.n[...,0])>.35)&(z>-.12)&(z<.92)&((W!='nose')|(y<.9)),CH)                # black band through the windows, as on the Mk3 cabin
    for q in np.arange(-20,9,1.25): P.seam(1,q,hull,.009)
    for q in(-1.35,.15,1.55): P.seam(2,q,hull&(np.abs(P.n[...,0])>.45),.008)
    for q in(0,1.5,3.0): [P.seam(0,s*q,hull&(np.abs(up)>.7),.008) for s in(1,-1)]
    # rivet rows beside the main seams: cheap trick on the grid instead of one call per rivet
    r=np.abs((z*7)%1-.5)*(np.abs(P.n[...,0])>.45)+np.abs((x*7)%1-.5)*(np.abs(up)>.7); near=np.abs(((y+.055)%1.25)-.11)<.012; P.riv=np.maximum(P.riv,(near&(r<.13)&hull).astype(np.float32)*.7)
    pat=np.random.default_rng(3).random((40,12)); j=(np.floor((y+20)/1.25).astype(int)%40); k=(np.floor((z+x*.3+6)/1.5).astype(int)%12); P.c[hull]*=(.93+.13*pat[j,k])[hull][:,None]
if W=='nose':
    b=P.is_('panel')&(y<-5); P.fill(b&(np.abs(((x+z)*2.2)%1-.5)<.25)&(z<-1.55),(196,140,40)); P.text('HOLD',(0,-6.03,.28),(1,0,0),(0,0,1),.20,WH,b)
    P.rect((1,2),(1.80,-1.95),(2.95,-.45),hull&(x<-2),.012); P.text('CREW DOOR',(-3.72,2.38,-.30),(0,-1,0),(0,0,1),.10,DK,hull&(x<0))
    for s in(1,-1): P.text('STRATOHAUL',(s*4.45,1.55,1.30),(0,s*1.0,0),(0,0,1),.34,DK,hull&(x*s>0)&(np.abs(y-1.25)<1.4)); P.text('01',(s*2.55,5.0,-.35),(0,s,0),(0,0,1),.42,DK,hull&(x*s>0))
    P.fill(hull&(y>7.55),CH)                                                  # dark radome
    P.fill(hull&(y>4.2)&(y<6.0)&(np.abs(z+.62)<.05),OR)
if W=='hold':
    fl=P.is_('tread'); P.c[fl]*=(1+P.noise(6,2)*.35)[fl][:,None]; q=((np.floor(x*8)+np.floor(y*8))%2==0); P.c[fl&q]*=.93; li=P.is_('lining'); P.seam(2,-.45,li,.008); P.seam(2,.85,li,.008); [P.seam(1,v,li,.007) for v in(-1.5,-.5,.5,1.5)]
    P.riv=np.maximum(P.riv,(li&(np.abs((y%1)-.42)<.01)&(np.abs(z*8%1-.5)<.12)).astype(np.float32)*.6); P.fill(P.is_('orange')&(np.abs(x)>3.6)&(((y*2)%1)<.12),DK)
    for s in(1,-1): P.text('TIE DOWN BEFORE FLIGHT',(s*3.8,0,.55),(0,-s,0),(0,0,1),.13,(60,64,60),li)
    h=sk&(z>8); [P.seam(1,q,h,.007) for q in(-2,0,2,4.3)]
if W=='tail':
    r=P.p[...,2]<-6; t=r&P.is_('tread'); q=np.abs(((x*1.4+y*1.4))%1-.5)<.12; tone(t&q,.86); P.fill(t&(y<-5.0)&((np.abs(x)*1.2+y*1.2)%1<.45)&(y<-5.1),(206,150,44)); u=r&sk; P.fill(u&(np.abs(x)>2.15),GR); P.fill(u&(np.abs(np.abs(x)-2.15)<.035),CH); P.fill(u&(y<-4.95),CH); [P.seam(0,s*q,u,.009) for s in(1,-1) for q in(1.1,2.95)]; [P.seam(1,q,u,.009) for q in(-1.2,-2.4,-3.6,-4.8)]
    li=P.is_('lining'); [P.seam(1,q,li,.007) for q in(-1,-2,-3,-4)]; [P.text('KEEP CLEAR OF RAMP',(s*3.8,-1.7,1.55),(0,-s,0),(0,0,1),.14,(150,40,30),li) for s in(1,-1)]; P.text('STRATOHAUL',(0,-2.9,-10.6),(1,0,0),(0,.77,-.64),.5,WH,u)
if W=='wing':
    w=sk&(x>3)&(z<6); P.fill(w&(up<-.2),GR); P.fill(P.is_('move')&(up<-.2),(112,117,123)); [P.seam(0,q,w,.009) for q in(6.2,9.2,11.8,17.2,20.4,23)]
    le=lambda X:-5.2-.62*(X-BW)+4.9*np.exp(-np.maximum(X-BW,-.2)/1.5); te=lambda X:-15.4-.255*(X-BW)-2.2*np.exp(-np.maximum(X-BW,-.2)/1.0); f=(le(x)-y)/(le(x)-te(x))
    for q in(.13,.42,.66): P.line=np.maximum(P.line,np.clip(1.3-np.abs(f-q)*(le(x)-te(x))/.010,0,1)*w*(np.abs(up)>.5)*.9)
    P.fill(w&(f<.05)&(x>6),CH); wk=w&(up>.5)&(x>6)&(x<14)&(np.abs(f-.44)<.006); P.fill(wk,DK); P.fill(w&(x>24.4)&(np.abs(up)<.985),CH); P.fill(w&(z>4.0),OR)
    b=(x<-6); [P.seam(1,q,sk&b,.010) for q in(-9,-6.5,-4,-1.5,1,3.5,6)]; P.rect((1,2),(-9.4,30.5),(-8.0,31.4),sk&b)
    fz=(z>31.5)&(z<44); P.fill(fz&sk&(z>36.6),CH); P.fill(fz&sk&(np.abs(z-36.5)<.05),OR)
    P.text('ELE',(-14+BX+.30+2.6*.375,-9.3,30+3.1+2.6*.927),(0,1,0),(.375,0,.927),.75,DK,fz&sk&(P.n[...,0]>0)); 
if W=='misc':
    e=sk&(x<4)&(y>-6)&(y<3); [P.seam(1,q,e,.007) for q in(-.55,.3,1.05)]; P.seam(2,0,e&(np.abs(x)>1),.007); P.fill(e&(y<-.55)&(z<1.6),GR); P.fill(e&(y>1.2)&(z<1.6),CH); P.text('DANGER INTAKE',(1.2,.72,-.2),(0,1,0),(0,0,1),.11,(190,50,36),e)
    s=sk&(x>14); P.fill(s&(z<-1.75),GR); [P.seam(1,q,s,.009) for q in(-4,-2.6,0,2.6,4)]; P.seam(2,-1.75,s,.008)
P.glow[P.is_('light')]=(1,1,.9); P.glow[P.is_('red')]=(1,.12,.08); P.glow[P.is_('lamp')]=(1,.96,.86); P.glow[P.is_('glowy')]=(.9,.35,.08)
if W in('hold','tail','nose'): m=P.is_('lining','frame','tread','net','cream','panel','shutter')|(P.is_('orange')); P.glow=np.maximum(P.glow,(P.c*.10*np.clip(P.ao,0,1)[...,None])*m[...,None])
P.done(f'{H}/{NAME}',ao=.55,brush=.03,dirt=np.clip(-P.noise(1.2,8)*.5-.05,0,.2) if W!='misc' else None)
for q in('.png','_NRM.png','_GLOW.png'): im=Image.open(f'{H}/{NAME}{q}'); im.size[0]>2048 and im.resize((2048,2048)).save(f'{H}/{NAME}{q}')      # small copies for previews; the DDS files keep full size
print('PAINT',W)
