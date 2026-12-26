import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H+'/..']; from paintkit import *; W=sys.argv[1]
ST,GR,MB=(172,164,146),(104,101,96),(208,202,188)
PAL=dict(body=(ST,.06,.2),dark=((44,47,50),.12,.2),glass=((26,38,50),1.,0),metal=((92,100,88),.25,.35),tyre=((30,30,30),.1,0),inner=(GR,.08,.2),mark=((158,28,22),.2,.2),light=(MB,.12,.15))
P=Paint(f'{H}/{W}_maps.npz',PAL); cx=np.zeros((1,2)) if W=='hq' else np.array([(0,0),(150,0),(300,0),(0,150),(150,150),(300,150)]); px,py=P.x.copy(),P.y.copy()
q=np.argmin(np.stack([(px-a)**2+(py-b)**2 for a,b in cx]),axis=0); X=px-cx[q,0]; Y=py-cx[q,1]; z=P.z; N=np.abs(P.n); wall=N[...,2]<.6; top=P.n[...,2]>.7; per=lambda v,p:((v/p+.5)%1-.5)*p
def L(d,m,w=.05,k=1.): P.line=np.maximum(P.line,np.clip(1.3-np.abs(d)/w,0,1)*m*P.valid*k)
B=P.is_('body'); I=P.is_('inner'); D=P.is_('metal')
# stone courses with staggered joints; every block a shade of its own
u=np.where(N[...,0]>N[...,1],Y,X); row=np.floor(z/1.2); st=(B|I|P.is_('light'))&wall; L(per(z-.6,1.2),st&(B|I),.035,.55); L(per(u+(row%2)*1.2,2.4),st&(B|I),.035,.45)
cell=np.floor((u+(row%2)*1.2)/2.4+.5)*37.7+row*91.3; tone=((np.sin(cell)*43758.5453)%1-.5)*.13; P.c[st]*=(1+tone[st])[...,None]
flat=top&(B|I)&(z>1); P.fill(flat&B,(126,122,112)); P.c[flat]*=(1+P.noise(.9,4,3)[flat]*.5)[...,None]; L(per(X,6),flat,.05,.5); L(per(Y,6),flat,.05,.5)
pv=top&(z<=3.3)&(B|I); P.fill(pv,(136,132,122)); L(per(X,3),pv,.05,.7); L(per(Y,3),pv,.05,.7); P.c[P.valid]*=(1+P.noise(.12,8,3)[P.valid]*.22)[...,None]
def T(s,at,h,col,v=(0,0,1),face=1,m=True): P.text(s,at,(-face,0,0),v,h,col,(P.n[...,1]*face>.5)&m)
def wide(fy,tol,*a,**k):
    'letters deeper than the kit allows: everything within tol of the plane counts'
    o=P.p[...,1].copy(); P.p[...,1]=np.where(np.abs(o-fy)<tol,fy,o); T(*a,**k); P.p[...,1]=o
if W=='hq':
    wide(33.1,.5,'KERBAL MILITARY HEADQUARTERS',(0,33.1,50.5),1.3,(236,200,96)); wide(31.3,.45,'1',(-9,31.3,30),5,(214,206,180),m=D); [wide(43.3,.6,t,(s*28,43.3,26.2),1.25,(70,66,58)) if 0 else wide(41.0,.6,t,(s*28,41.0,26.2),1.25,(66,62,54)) for s,t in((1,'GENERAL STAFF'),(-1,'AIR COMMAND'))]
    dr=D&(z<49)&(P.n[...,1]>.5)&(Y>30)&(Y<33); L(per(z-3,4.6),dr,.08); hz=dr&(z<5.6); P.fill(hz,(206,158,36)); P.fill(hz&((((X+z)/2.2)%1)<.5),(34,35,36))
    wide(6.0,1.2,'',(0,6,97),1,(0,0,0)) if 0 else None
if W=='base':
    wide(30.8,.6,'1st KERBIN AIR WING',(42,30.8,18.6),.9,(40,42,38)) if 0 else None
    for i,t in enumerate(('1','2','3')): wide(31.2,.3,t,((1-i)*42,31.2,6.5),4.2,(222,216,196),m=D&(q==0))
    rr=(q==0)&I&(z<23)&(N[...,1]<.7); arch=(q==0)&B&(N[...,1]<.7)&(Y<30)&(Y>-38)&(np.abs(X)<62); P.fill(arch,(98,106,88)); L(per(Y,1.4),arch,.06,.6)
    ph=(q==2)&P.is_('dark')&(z>4); L(per(X,1),ph,.05); L(per(z,1),ph,.05); P.fill((q==2)&P.is_('light'),(206,206,200)); P.fill((q==1)&B&wall,(134,138,120)); P.fill((q==1)&B&top,(112,116,100))
    fy=17.0; wide(17.0,1.0,'MINISTRY OF DEFENCE',(300,17,20.9),.9,(60,56,48))
fl=P.is_('mark')&(N[...,1]>.8); P.sp[P.is_('mark')]*=.8
run=np.clip(P.noise((.55,.55,.06),12,3)*2.2-.2,0,1)*wall; low=np.clip(1-(z-0)/4,0,1)*wall
P.done(f"{H}/{'HQMain' if W=='hq' else 'HQBase'}",brush=.03,ao=.7,dirt=np.where(st,run*.30+low*.16,np.where(D,run*.14,0))); print('PAINT ok',W)
