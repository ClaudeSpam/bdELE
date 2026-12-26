"""All sizes and weights of the four cargo hulls. Ship frame: x right, y forward, z up, z=0 loaded waterline, y=0 amidships."""
import math,functools,numpy as np
#  station (share of half length), deck height over D, deck half, water half, keel (share of draught), bilge squareness
TAB=[(1,2.0,.04,0,-.85,1.2),(.975,1.9,.27,.0,-.20,1.2),(.955,1.75,.42,.02,.28,1.25),(.92,1.5,.62,.22,.80,1.35),(.86,1.0,.83,.52,1,1.7),(.80,.45,.94,.74,1,2.1),(.74,0,.985,.88,1,2.8),(.60,0,1,.985,1,4.2),(.48,0,1,1,1,5),(-.52,0,1,1,1,5),(-.66,0,1,.97,.99,4),(-.80,0,1,.88,.84,2.8),(-.91,0,.98,.78,.46,2.3),(-1,0,.95,.70,.10,2.2)]
class Form:
    def __init__(s,k,L,B,T,D,hw,tank,cuts,names): s.k,s.L,s.B,s.T,s.D,s.hw,s.tank,s.cuts,s.names=k,L,B,T,D,hw,tank,cuts,names; t=sorted(TAB); s.Y=np.array([q[0] for q in t]); s.t=t; s.org={n:(a+b)/2 for n,a,b in zip(names,cuts,cuts[1:])}
    def m(s,i,y):
        Y=s.Y; v=np.array([q[i] for q in s.t]); h=np.diff(Y); d=np.diff(v)/h; m=np.zeros(len(v)); m[0],m[-1]=d[0],d[-1]
        for j in range(1,len(v)-1): m[j]=0 if d[j-1]*d[j]<=0 else 2*d[j-1]*d[j]/(d[j-1]+d[j])
        k=int(np.clip(np.searchsorted(Y,y,side='right')-1,0,len(h)-1)); u=(y-Y[k])/h[k]; return float((1+2*u)*(1-u)**2*v[k]+u*(1-u)**2*h[k]*m[k]+u*u*(3-2*u)*v[k+1]+u*u*(u-1)*h[k]*m[k+1])
    @functools.lru_cache(None)
    def st(s,y): u=y/(s.L/2); k=s.B/11; return s.D+s.m(1,u)*k,s.m(2,u)*s.B,s.m(3,u)*s.B,-s.m(4,u)*s.T,s.m(5,u)
    def deck(s,y): return s.st(y)[0]
    def w(s,y): return s.st(y)[1]
    def half(s,y,nb=10,nt=4):
        "right half of the section, keel to deck edge"
        zd,bd,bw,zk,p=s.st(y)
        if zk>=-.02: return [(bd*((i/(nb+nt))**.8),zk+(zd-zk)*(i/(nb+nt))) for i in range(nb+nt+1)]
        P=[]; 
        for i in range(nb+1): a=math.pi/2*i/nb; e=2/p; P.append((bw*math.sin(a)**e,zk*max(0,math.cos(a))**e))
        return P+[(bw+(bd-bw)*((i/nt)**.85),zd*i/nt) for i in range(1,nt+1)]
    def side(s,y,z): H=s.half(y); return float(np.interp(z,[q[1] for q in H],[q[0] for q in H]))
    def vol(s,y0,y1,t=0.,n=24):
        "water pushed aside between two stations with the water at z=t: volume, centre y, centre z, second moment"
        ys=np.linspace(y0,y1,n); R=[]
        for y in ys:
            H=s.half(y,20,8); a=mz=0; x_=0
            for (x0,z0),(x1,z1) in zip(H,H[1:]):
                if z0>=t: break
                zb=min(z1,t); xb=x0+(x1-x0)*((zb-z0)/(z1-z0) if z1>z0 else 0); d=(x0+xb)*(zb-z0); a+=d; mz+=d*(z0+zb)/2; x_=xb
            R.append((a,a*y,mz,2/3*x_**3,2*x_,2*x_*y))
        R=np.array(R); v=((R[:-1]+R[1:])/2*np.diff(ys)[:,None]).sum(0); return v      # V, V*y, V*z, I, waterplane, waterplane*y
C=Form('C',170,12,6,4.6,8.9,.35,[85,51,19,-13,-45,-85],['CB','CF','CM','CA','CS'])
T=Form('T',150,11,6,3.6,8.0,.35,[75,45,15,-15,-45,-75],['TB','TF','TM','TA','TS'])
S=Form('S',70,6,3.5,2.2,3.9,.35,[35,13,-11,-35],['SB','SM','SS'])
FORMS={'C':C,'T':T,'S':S}; HOLD={'CF','CM','CA','TF','TM','TA','SM'}                    # open-topped sections
FULL=dict(CB='Container Hull Bow',CF='Container Hull Fore Body',CM='Container Hull Midship',CA='Container Hull After Body',CS='Container Hull Stern',TB='Tanker Hull Bow',TF='Tanker Hull Fore Body',TM='Tanker Hull Midship',TA='Tanker Hull After Body',TS='Tanker Hull Stern',SB='Coaster Hull Bow',SM='Coaster Hull Midship',SS='Coaster Hull Stern')
# things that stand on the hull: empty weight, centre height over their own base, cargo tonnes, cargo centre height when full
DRY=dict(Bay=(240,-1.0,2700,None),ShortBay=(35,.3,330,5.2),TankDeck=(170,-.5,2400,-4.2),GasTank=(260,2.,1000,1.),BulkHatch=(170,.2,2400,-1.6),HatchS=(55,.3,450,-1.),House=(430,4.2,0,0),Wheelhouse=(45,2.2,0,0),Crane=(26,3.,0,0),Container=(2.2,1.,0,0))
BAY=dict(hold=2,deck=4,share=.60,zhold=-1.8,zdeck=6.55)                                  # weight of a full bay: 70 % of it below deck
DRY['Bay']=(240,-1.0,2700,BAY['share']*BAY['zhold']+(1-BAY['share'])*BAY['zdeck'])
HY=-53.                                                                                  # where the big ships' houses stand
FUEL={'CS':60.,'TS':60.,'SS':15.}                                                        # tonnes
BOX=(5.4,1.95,2.05)                                                                      # the real container
def on(ship):
    "(key, part, section it stands on, node there, x, y, z of its base)"
    F=FORMS[ship[0]]; o=[]; big=ship[0]!='S'; k=dict(C='Bay',T='TankDeck',TB='BulkHatch',TG='GasTank',S='HatchS')[ship]
    for n in F.names:
        if n in HOLD: o.append((k+n,k,n,'deck',0,F.org[n],F.D))
    a,z=F.names[-1],F.names[0]
    if big: o+=[('House','House',a,'house',0,HY,F.D),('Wheel','Wheelhouse','House','top',0,HY+1,F.D+10.4)]
    else: o+=[('Wheel','Wheelhouse',a,'house',0,-19.,F.D),('Crane','Crane','SM','crane',-4.95,1.,F.D)]+[(f'Box{i}','Container','HatchSSM','box%d'%(i+1),0,1+6.6*(1-i),F.D+1.32) for i in range(3)]
    if ship=='C': o+=[('ShortF','ShortBay',z,'deck',0,58.5,F.D),('ShortA','ShortBay',a,'deck',0,-71.5,F.D)]
    return o
def hulls():
    "own weight of every hull section: what is left of the water it pushes aside when fully loaded"
    H={}
    for sh in('C','T','S'):
        F=FORMS[sh]; W={n:FUEL.get(n,0) for n in F.names}; sec={}
        for key,p,at,*_ in on(sh): sec[key]=at if at in F.names else sec[at]; W[sec[key]]+=DRY[p][0]+DRY[p][2]
        for n,a,b in zip(F.names,F.cuts,F.cuts[1:]): v=F.vol(b,a); H[n]=dict(mass=round(float(v[0])-W[n],1),com=float(v[1]/v[0])-F.org[n],vol=float(v[0]),load=W[n])
    return H
HULL=hulls(); HZ=dict(C=-1.4,T=-1.5,S=-1.0)
def weigh(ship,load=1.):
    "list of (tonnes,y,z)"
    F=FORMS[ship[0]]; Q=[(HULL[n]['mass']+FUEL.get(n,0),F.org[n]+HULL[n]['com'],HZ[F.k]) for n in F.names]
    for key,p,at,nd,x,y,z in on(ship): m,c,cm,cz=DRY[p]; Q.append((m,y,z+c)); cm and Q.append((cm*load,y,z+(cz if not(p=='Bay' and load<BAY['share']) else BAY['zhold'])))
    return Q
def float_(ship,load=1.):
    "draught, trim and stability: solves for the water level and the trim"
    F=FORMS[ship[0]]; Q=weigh(ship,load); M=sum(q[0] for q in Q); y=sum(q[0]*q[1] for q in Q)/M; z=sum(q[0]*q[2] for q in Q)/M; a,b=-F.T+.2,F.D
    for _ in range(40): t=(a+b)/2; v=F.vol(-F.L/2,F.L/2,t,120); a,b=(t,b) if v[0]<M else (a,t)
    lcf=v[5]/v[4]; ys=np.linspace(-F.L/2,F.L/2,120); IL=sum(2*F.side(q,t)*(q-lcf)**2 for q in ys)*(ys[1]-ys[0]); trim=math.degrees(math.atan((y-v[1]/v[0])*v[0]/IL)); return dict(mass=M,water=float(v[0]),draught=t+F.T,level=t,trim=trim,GM=float((v[2]+v[3])/v[0]-z),kg=z)
SHIPS=dict(C='ELE Container Ship',T='ELE Oil Tanker',TB='ELE Bulk Carrier',TG='ELE Gas Carrier',S='ELE Coaster')
if __name__=='__main__':
    for n,h in HULL.items(): print(n,{k:round(v,1) for k,v in h.items()})
    for s in SHIPS:
        for l in(1,.5,0): print(s,l,{k:round(v,2) for k,v in float_(s,l).items()})
