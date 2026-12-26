"""Stock-like grey for the Stratolifter 2. args: ext|int"""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from paintkit import *; import geo as G; W=sys.argv[1]
g=lambda a,s,w:(a,s,w); PAL={'hull grey':((122,128,131),.20,.45),'panel grey':((98,104,108),.20,.45),'dark':((42,44,47),.14,.25),'steel':((138,141,144),.45,.4),'bright steel':((178,181,184),.6,.25),'inside':((150,155,150),.12,.3),'inside dark':((74,78,80),.12,.3),'rubber':((33,33,34),.06,.15),'floor':((70,73,74),.16,.5),'yellow':((206,146,34),.18,.5),'glass':((16,22,30),1.,0),'screen':((24,60,52),.7,0),'lamp':((250,246,230),.6,0),'lamp red':((170,30,24),.6,0),'lamp green':((34,150,60),.6,0),'seat':((52,62,68),.08,.2),'blanket':((60,84,104),.06,.1),'white':((196,198,196),.2,.3)}
P=Paint(f'{H}/{W}_maps.npz',PAL); x,y,z=P.x,P.y,P.z; X=G.X0-y; n=P.n; N=np.abs(n); per=lambda v,p:((v/p+.5)%1-.5)*p; px=.045 if W=='ext' else .03
def L(d,m,w=px): P.line=np.maximum(P.line,np.clip(1.3-np.abs(d)/w,0,1)*m*P.valid)
def riv(d,along,m,pitch=.55,w=px*.8): P.riv=np.maximum(P.riv,((np.abs(d)<w)&(np.abs(per(along,pitch))<w)&m).astype(np.float32))
if W=='ext':
    HU=P.is_('hull grey'); ax=np.abs(x); body=HU&(ax<9.2); wing=HU&(ax>=9.2)&(N[...,2]>.5); lead=HU&(ax>=9.2)&(N[...,1]>.6)
    # two greys: lighter belly, darker back, with a soft wavy edge
    s=np.clip(n[...,2]*1.6+.35+P.noise((.05,.05,.05),4,2)*.5,0,1)[...,None]; up=np.array((104,110,114))/255; lo=np.array((140,146,148))/255; big=HU&(z>1.2); P.c[big]=(lo*(1-s)+up*s)[big]; t=P.noise(.35,9,2); P.c[big]*=(1+t[big]*.05)[...,None]
    fr=body&(N[...,1]<.7)
    for a in np.arange(3,104,3.55): L(X-a,fr); riv(X-a-.18,np.arctan2(z-6.5,ax+1e-6)*7,fr); riv(X-a+.18,np.arctan2(z-6.5,ax+1e-6)*7,fr)
    for a in(4.6,7.4,10.0): L(z-a,body&(N[...,0]>.55)&(X>2)); riv(z-a-.16,y,body&(N[...,0]>.55)&(X>3))
    for a in(0,2.6,5.2): L(ax-a,body&(N[...,2]>.6)&(X>5))
    # wing: spars follow the edges, ribs run fore and aft
    lev=np.interp(ax,np.linspace(0,50,201),[G.le(q) for q in np.linspace(0,50,201)]); tev=np.interp(ax,np.linspace(0,50,201),[G.te(q) for q in np.linspace(0,50,201)]); u=(X-lev)/np.maximum(tev-lev,1); ch=np.maximum(tev-lev,1)
    for a in(.06,.22,.40,.58,.74): L((u-a)*ch,wing); riv((u-a)*ch-.18,x,wing)
    for a in(12,15.5,19,22.6,26,29.5,33,36.5,40,43.5,47): L(ax-a,wing); riv(ax-a-.18,y,wing)
    P.fill(wing&(u<.018)&(ax>10),(78,82,85)); fan=np.minimum(np.hypot(ax-17.2,X-58),np.hypot(ax-28.8,X-72.5)); top=wing&(n[...,2]>.3)
    m=wing&(np.abs(fan-6.0)<.12); P.fill(m,(206,146,34)); L(fan-5.75,wing); walk=top&(np.abs(ax-10.6)<.45)&(X>40)&(X<92); P.fill(walk,(72,76,78)); P.c[walk]*=(1+P.noise(20,3)[walk]*.35)[...,None]
    # cargo walls of the ramp and door edges, engine lips, warning stripes by the fans' names; no letters on mirrored pieces
    hz=lambda m,a,p=.5:(P.fill(m,(206,146,34)),P.fill(m&(((a/p)%1)<.5),(40,41,43))); hz(P.is_('yellow')&(z<4)&(N[...,2]>.6)&(X>84),x+y)
    fin=HU&(z>12.7)&(ax>6); [L(z-a,fin) for a in(14.5,16.8,19.2,21.4)]; P.fill(fin&(z>21.6),(78,82,85))
    e=P.is_('panel grey'); [L(per(y,2.7),e&(N[...,1]<.6)&(ax>10)) for _ in(0,)]
    flat=lambda ax_,v,m,*a:(P.p[...,ax_].copy(),P.p.__setitem__((...,ax_),v),P.text(*a,m))
    for q in(1,-1):
        o=P.p[...,0].copy(); side=o*q>4; P.p[...,0]=q*7; P.text('STRATOLIFTER 2',(q*7,G.X0-20,9.2),(0,q,0),(0,0,1),1.05,(56,60,63),body&side&(X>9.6)&(X<34)&(z>8.4)&(z<10)); P.text('02',(q*7,G.X0-12.1,6.2),(0,q,0),(0,0,1),.9,(56,60,63),body&side&(X>10)&(X<16)&(z<7.2)); P.p[...,0]=o
    P.glow[P.is_('lamp')]=(1,.96,.86); P.glow[P.is_('lamp red')]=(1,.08,.05); P.glow[P.is_('lamp green')]=(.08,1,.25); P.glow[P.is_('screen')]=(.1,.5,.4); low=np.clip((3.4-z)/3,0,1); P.done(H+'/Strato',ao=.55,dirt=low**1.6*.22)
else:
    I=P.is_('inside'); hold=I&(X>20); fl=P.is_('floor')
    for a in np.arange(21,100,2.7): L(X-a,hold&(N[...,1]<.7)); riv(X-a-.14,z+x,hold&(N[...,1]<.7),.4)
    [L(z-a,hold&(N[...,0]>.6)) for a in(4.4,6.4,8.4)]; L(per(X,1.35),I&(X<20)&(N[...,1]<.7)); [L(z-a,I&(X<20)&(N[...,2]<.5)) for a in(5.6,7.7,9.9)]
    low=hold&(n[...,2]>.7)&(z<3.6); P.fill(low,(92,96,96)); P.c[low]*=(1+P.noise(9,3)[low]*.18)[...,None]; L(per(x,1.75),low); L(per(X,2.7),low); m=low&(np.abs(np.abs(x)-6.55)<.09); P.fill(m,(206,146,34)); w=hold&(N[...,0]>.7)&(z>3)&(z<4.3); P.c[w]*=.78; P.c[fl]*=(1+P.noise(14,5)[fl]*.2)[...,None]
    P.glow[P.is_('lamp')]=(1,.95,.82); P.glow[P.is_('lamp red')]=(1,.08,.05); P.glow[P.is_('lamp green')]=(.08,1,.25); P.glow[P.is_('screen')]=(.12,.62,.46); P.done(H+'/StratoIn',ao=.6,dirt=np.clip((3.3-z)/.5,0,1)*(X>20)*.15)
