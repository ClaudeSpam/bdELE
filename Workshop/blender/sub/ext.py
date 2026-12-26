"""Outside of a submarine. args: A|B [pv]"""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/../ship']; from build import *; import build; from slines import *
H=os.path.dirname(os.path.abspath(__file__)); _l=lathe
def lathe(*a,**k): k['flip']=not k.get('flip',False); return _l(*a,**k)
K=sys.argv[sys.argv.index('--')+1]; PV='pv' in sys.argv; s=Sub(K); COL.clear(); k=s.R/4.6
def ring(y): h=s.half(y); return [(-x,y,z) for x,z in h[::-1]]+[(x,y,z) for x,z in h[1:]]
for n,(y1,y0) in zip(('Bow','Hull','Stern'),zip(s.cut,s.cut[1:])):
    N=22 if n=='Bow' else round((y1-y0)/1.6); ys=lin(y1,y0,N+1) if n!='Bow' else [y0+(y1-y0)*math.sin(t*math.pi/2) for t in lin(.9999,0,N+1)]; R=[ring(y) for y in ys]
    grid(n,R,'hull',sharp=24); grid(n,[[(x,y,z) for x in(-w,-w/2,0,w/2,w)] for y in ys for w,z in[s.half(y)[-1]]],'deck',flip=True,sharp=24)
    for i,f in((0,False),(-1,True)):
        if n=='Bow' and i==0: continue
        P=R[i]; c=(0,ys[i],0); bm=bmesh.new(); v=[bm.verts.new(p) for p in P]; o=bm.verts.new(c); [bm.faces.new((a,b,o) if f else (b,a,o)) for a,b in zip(v,v[1:]+v[:1])]; add(n,bm,'bulk')
    m=max(2,round((y1-y0)/7)); Yc=lin(y1-(.05 if n=='Bow' else 0),y0,m+1)
    for a,b in zip(Yc,Yc[1:]): col(n,'hull',[(q*x,y,z) for y in(a,(a+b)/2,b) for x,z in s.half(y)[::2]+[s.half(y)[-1]] for q in(1,-1)])
# walkway strips, safety track, cleats that lie flush
for n,(y1,y0) in zip(('Bow','Hull','Stern'),zip(s.cut,s.cut[1:])):
    for y in np.arange(y0+3,y1-3,6.5):
        if s.cas(y)<.97 or s.sail[0]-1<y<s.sail[1]+1 or any(abs(y-c[1])<1.3*k for c in s.cells): continue
        w,z=s.half(y)[-1]; [box(n,(q*(w-.22),y,z+.02),(.20,.62,.04),'dark',.012) for q in(1,-1)]
z=s.ztop(s.dy); cyl('Hull',(0,s.dy,z-.02),(0,s.dy,z+.05),.46,'orange',28); cyl('Hull',(0,s.dy,z+.05),(0,s.dy,z+.09),.38,'white',28); box('Hull',(0,s.dy,z+.10),(.30,.05,.03),'dark',.01); col('Hull','hull',[(.4*math.cos(a),s.dy+.4*math.sin(a),h) for a in lin(0,6.283,9)[:-1] for h in(z-.02,z+.08)])
b=s.cut[0]; T=s.tubes(); tr=.36*k
# torpedo doors follow the curve of the bow
def disc(g,cx,cz,r,off,id,loc=None):
    P=[]
    for rr in(.001,.5,1.0): P.append([(cx+r*rr*math.cos(a),cz+r*rr*math.sin(a)) for a in lin(0,2*math.pi,21)])
    Q=[[(x,s.bowy(math.hypot(x,z))+off,z) for x,z in p] for p in P]
    if loc: Q=[[tuple(p[i]-loc[i] for i in range(3)) for p in q] for q in Q]
    grid(g,Q,id,sharp=50)
TD=[]
for i,(x,z) in enumerate(T): o=(x,s.bowy(math.hypot(x,z+tr)),z+tr); TD.append(o); disc('Bow',x,z,tr*1.16,.015,'dark'); disc('Bow',x,z,tr*.98,.02,'black'); disc(f'tubeDoor{i+1}',x,z,tr,.045,'hull',o)
# missile lids, flush with the walkway
for i,(x,y) in enumerate(s.cells):
    z=s.ztop(y); r=s.cell_r; g=s.cell_part
    cyl(g,(x,y,z-.02),(x,y,z+.012),r*1.12,'dark',28); cyl(g,(x,y,z+.012),(x,y,z+.018),r*.98,'black',28)
cyl('lid',(0,0,0),(0,0,.05),s.cell_r,'lid',28); cyl('lid',(0,0,-.10),(0,0,0),s.cell_r*.9,'white',28)
if K=='A': [box('Bow',(0,(s.cells[0][1]+s.cells[-1][1])/2,s.ztop(26)+.004),(.05,4.6,.02),'dark')]
# bow planes on the sides, a little above the axis
foil=lambda c,t:[(-c*u+c*.30,t*th) for u,th in((0,0),(.10,.62),(.30,1.0),(.65,.62),(1,.03),(.65,-.62),(.30,-1.0),(.10,-.62))]
def fin(g,spans,id='hull'):
    """spans: [(distance out along x, chord, thickness, sweep back)], in the fin's own space."""
    loft(g,[[(x,yy-sw,zz) for yy,zz in foil(c,t)] for x,c,t,sw in spans],id,cap0=True,cap1=True,sharp=30)
fy=s.cut[1]+4.2*k; fz=.55*k; fx=math.sqrt(s.r(fy)**2-fz**2)-.10
fin('planeFR',[(0,1.9*k,.20*k,0),(1.9*k,1.35*k,.12*k,.35*k),(2.15*k,.9*k,.05*k,.6*k)]); fin('planeFL',[(-x,c,t,w) for x,c,t,w in((0,1.9*k,.20*k,0),(1.9*k,1.35*k,.12*k,.35*k),(2.15*k,.9*k,.05*k,.6*k))][::-1])
[cyl('Bow',(q*(fx-.2),fy,fz),(q*(fx+.13),fy,fz),.42*k,'dark',20) for q in(1,-1)]
# X tail: fixed root, moving blade; ducted propeller
e=s.cut[3]; ty=e+7.4*k; rt=s.r(ty)
for a,q in((45,'A'),(135,'B'),(-45,'C'),(-135,'D')):
    M=Matrix.Rotation(-math.radians(a),4,'Y'); g='tmp'
    o=[]
    for z0,c,t,w in((rt-.35,3.0*k,.30*k,-.25*k),(rt+1.05*k,2.7*k,.24*k,.0)): o.append([tuple(M@Vector((z0,ty+yy-w+.35*k,zz))) for yy,zz in foil(c,t)])
    loft('Stern',o,'hull',cap0=True,cap1=True,sharp=30)
x0=rt+1.10*k; fin('blade',[(0,2.6*k,.23*k,0),(2.3*k,1.9*k,.13*k,.45*k),(2.55*k,1.3*k,.05*k,.75*k)])
J=s.jet; re=s.r(e); lathe('Stern',[(e,re),(e-.9*k,re*.72),(e-1.9*k,re*.25),(e-2.2*k,.02)],'dark',24,'Y')
D=[(e+1.9*k,J*.98),(e+1.75*k,J*1.06),(e+1.0*k,J*1.13),(e-.4*k,J*1.05),(e-1.5*k,J*.86),(e-1.52*k,J*.80),(e-.4*k,J*.95),(e+.8*k,J*.99),(e+1.9*k,J*.98)]; lathe('Stern',D,'hull',40,'Y',sharp=30)
for i in range(9):
    a=2*math.pi*i/9; c,q=math.cos(a),math.sin(a); r0,r1=s.r(e+1.0*k)-.1,J*1.02; loft('Stern',[[(rr*c-u*q,e+1.0*k+v,rr*q+u*c) for u,v in((0,.45*k),(.05,.1),(.04,-.4*k),(-.04,-.4*k),(-.05,.1))] for rr in(r0,r1)],'dark',cap0=True,cap1=True)
for i in range(11):
    a=2*math.pi*i/11; bm=bmesh.new(); P=[]
    for rr,c,t in((re*.7,.42*k,.95),(J*.62,.50*k,.75),(J*.90,.55*k,.55)):
        P.append([bm.verts.new((rr*math.cos(a)-q*c*math.cos(t)*math.sin(a),q*c*math.sin(t)+(.03 if q==0 else 0),rr*math.sin(a)+q*c*math.cos(t)*math.cos(a))) for q in(-.6,0,.6)])
    for p,q in zip(P,P[1:]): [bm.faces.new([p[j],p[j+1],q[j+1],q[j]]) for j in(0,1)]
    b2=bm.copy(); bmesh.ops.reverse_faces(b2,faces=b2.faces); add('propR',bm,'bronze'); add('propR',b2,'bronze')
lathe('propR',[(.35*k,re*.80),(-.35*k,re*.66)],'bronze',24,'Y')
# sail: a low wedge that grows out of the casing, with an open bridge on top
g='Sail'; a,b,w,h=s.sail; o=s.org['Sail']; z0=o[2]
def foot(z): # outline at height z above the casing, counter-clockwise from above
    t=z/h; fl=.55*k*(1-sm(z/(.75*k)))**2; lean=.42*k*t; yf,yr=b-1.5*k*t-.0,a+.55*k*t; W=w-lean*.55+fl
    return ([(0,yf+fl*1.6),(W*.62,yf-1.05*k+fl*.4),(W,yf-3.0*k),(W,yr+3.3*k),(W*.45,yr+1.2*k-fl*.4),(0,yr-fl*1.6),(-W*.45,yr+1.2*k-fl*.4),(-W,yr+3.3*k),(-W,yf-3.0*k),(-W*.62,yf-1.05*k+fl*.4)])[::-1]
Z=[0,.12*k,.28*k,.48*k,.75*k,h*.5,h-.14*k,h]; RG=[]
for i,z in enumerate(Z): f=foot(z); f=inset(f,.10*k) if i==len(Z)-1 else f; RG.append([(x,y,z0+z-(.12 if i==0 else 0)) for x,y in f])
loft(g,RG,'skin',sharp=22); tp=[(p[0],p[1]) for p in RG[-1]]; zt=z0+h; hx,hy0,hy1,dp=.55*k,b-1.5*k-4.2*k,b-1.5*k-2.35*k,.80
slab(g,tp,zt,.10,(-hx,hx,hy0,hy1),'deck',None,colid=False)
grid(g,[[(x,y,zt) for x,y in((-hx,hy0),(hx,hy0),(hx,hy1),(-hx,hy1),(-hx,hy0))],[(x,y,zt-dp) for x,y in((-hx,hy0),(hx,hy0),(hx,hy1),(-hx,hy1),(-hx,hy0))]],'dark',flip=False); grid(g,[[(-hx,hy0,zt-dp),(hx,hy0,zt-dp)],[(-hx,hy1,zt-dp),(hx,hy1,zt-dp)]],'tread',flip=False)
cyl(g,(0,hy0+.42*k,zt-dp),(0,hy0+.42*k,zt-dp+.05),.34,'orange',20); cyl(g,(0,hy0+.42*k,zt-dp+.05),(0,hy0+.42*k,zt-dp+.08),.27,'white',20)
fr=[(-hx,hy1),(0,hy1+.55*k),(hx,hy1)]; grid(g+'Glass',[[(x,y,zt) for x,y in fr],[(x*.96,y-.10,zt+.42) for x,y in fr]],'glass',flip=False); grid(g+'Glass',[[(x,y,zt) for x,y in fr],[(x*.96,y-.10,zt+.42) for x,y in fr]],'glass',flip=True)
lo=RG[4]; mid=[p for p in RG[-2]]
for t0,t1,q0,q1 in(((-9),hy0,0,zt),(hy1,99,0,zt),(hy0,hy1,0,zt-dp)):
    P=[p for r in(RG[0],RG[4],RG[-2]) for p in r]; ys=[p[1] for p in P]; A,B=max(t0 if t0!=-9 else min(ys),min(ys)),min(t1,max(ys))
    pts=[]
    for r in(RG[0],RG[4],RG[-2],RG[-1]):
        c=clip(clip([(p[0],p[1]) for p in r],1,A,1),1,B,-1); pts+=[(x,y,min(r[0][2],q1)) for x,y in c]
    col(g,'sail',pts)
for q in(1,-1): col(g,'sail',[(q*x,y,z) for y in(hy0,hy1) for x,z in((hx,zt),(hx,zt-dp),(w-.25*k,zt),(w,zt-dp))])
MY=[hy0-.9*k,hy0-1.9*k,hy0-2.8*k,hy0-3.5*k]; MX=[(0,MY[0]),(-.38*k,MY[1]),(.38*k,MY[1]),(0,MY[2])]
for x,y in MX: cyl(g,(x,y,zt-.02),(x,y,zt+.03),.27*k,'dark',18); cyl(g,(x,y,zt+.03),(x,y,zt+.035),.22*k,'black',18)
up=4.8*k
cyl('mastA',(0,0,-up),(0,0,-.02),.13*k,'metal',16); box('mastA',(0,0,.22*k-.02),(.30*k,.34*k,.44*k),'hull',.05*k); cyl('mastA',(0,.12*k,.22*k),(0,.19*k,.22*k),.11*k,'glass',18)
cyl('mastB',(0,0,-up),(0,0,-.02),.11*k,'metal',14); lathe('mastB',[(-.02,.10*k),(.05,.17*k),(.55*k,.15*k),(.70*k,.02)],'white',18,'Z')
cyl('mastC',(0,0,-up),(0,0,-.02),.15*k,'metal',14); cyl('mastC',(0,0,-.02),(0,0,.5*k),.19*k,'hull',16); box('mastC',(0,-.12*k,.36*k),(.22*k,.24*k,.2*k),'black',.02)
cyl('mastD',(0,0,-up),(0,0,-.02),.12*k,'metal',14); box('mastD',(0,0,.12*k),(.85*k,.16*k,.24*k),'grey',.03)
json.dump(dict(col=COL,tubeDoor=TD,fin=[fx,fy,fz],tail=[x0,ty],prop=[0,e+.15*k,0],mast=[(x,y,zt) for x,y in MX],well=[0,(hy0+hy1)/2,zt-dp],cells=[(x,y,s.ztop(y)) for x,y in s.cells],top=zt),open(f'{H}/ext_{K}.json','w'))
print('SUB',K,{g:sum(len(o.data.polygons) for o in l) for g,l in OBJ.items()})
if PV:
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]; len(l)>1 and bpy.ops.object.join(); l[0].name=g
    bpy.ops.wm.save_as_mainfile(filepath=f'{H}/pv_ext_{K}.blend'); sys.exit()
AW={g:(30+6*i,0,0) for i,g in enumerate(['lid','planeFR','planeFL','blade','propR','mastA','mastB','mastC','mastD','tubeDoor1','tubeDoor2','tubeDoor3','tubeDoor4'])}; AW['Sail']=(0,0,30); AW['SailGlass']=(0,0,30)
finish(('fast_' if 'fast' in sys.argv else '')+f'ext_{K}',64 if 'fast' in sys.argv else 4096,H,soft=1 if "fast" in sys.argv else 2,samples=6,ao=.8,bevel=.03,away=AW)
