import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']
from kit import *; from shape import *
start(); PV='pv' in sys.argv
R=lambda a,r,z,t=0:(r*math.cos(math.radians(a))-t*math.sin(math.radians(a)),r*math.sin(math.radians(a))+t*math.cos(math.radians(a)),z)
def pol(g,a,r,z,s,id,bevel=0,taper=None): return box(g,R(a,r,z),s,id,bevel,('Z',a),taper)       # s = radial, tangential, up
def vz(g,p,id,n=48,flip=False,sharp=35): lathe(g,p,id,n,'Z',(0,0,0),sharp,flip)
def hullp(g,pts,id,sharp=30):
    bm=bmesh.new(); [bm.verts.new(p) for p in pts]; bmesh.ops.convex_hull(bm,input=bm.verts); bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS'); bmesh.ops.dissolve_limit(bm,angle_limit=.02,verts=bm.verts,edges=bm.edges); return add(g,bm,id,sharp)
def arc(g,a0,a1,r0,r1,z0,z1,id,n):
    """Solid piece of a ring."""
    A=[a0+(a1-a0)*i/n for i in range(n+1)]; loft(g,[[R(a,r0,z0),R(a,r1,z0),R(a,r1,z1),R(a,r0,z1)] for a in A],id,cap0=True,cap1=True,sharp=30)
# ---- shaft wall: steel liner inside, concrete outside
S='Shaft'
def tube(p,id,n=48,out=True,sharp=35):
    bm=bmesh.new(); rr=[[bm.verts.new(R(360*i/n,r,z)) for i in range(n)] for z,r in p]
    for a,b in zip(rr,rr[1:]):
        for i in range(n): f=[a[i],a[(i+1)%n],b[(i+1)%n],b[i]]; bm.faces.new(f if out else f[::-1])
    return add(S,bm,id,sharp)
def disc(r,z,id,up=True,n=48): bm=bmesh.new(); f=bm.faces.new([bm.verts.new(R(360*i/n,r,z)) for i in range(n)]); f.normal_update(); (f.normal.z>0)!=up and f.normal_flip(); add(S,bm,id)
tube([(0,RO),(G-2.4,RO)],'conc_out'); disc(RO,0,'conc_out',False); disc(RI,.25,'floor')
tube([(.25,RI),(1.6,RI),(1.6,RI-.05),(1.75,RI-.05),(1.75,RI),(G-1.2,RI),(G-1.2,RI-.06),(G+.5,RI-.06),(G+.62,RI+.06)],'liner',out=False)
for z in(3.4,5.8,10.6,15.3,19.9): tube([(z,RI),(z,RI-.12),(z+.16,RI-.12),(z+.16,RI)],'rib',out=False,sharp=25)
for i in range(16):
    a=360*i/16+11.25; pol(S,a,RI-.05,(G+.4)/2,(.10,.14,G-2.2),'rib',.02)
# ---- apron on the ground: eight sided concrete with a sunk skirt
def ring8(r,z): return [R(22.5+45*i,r/math.cos(math.pi/8),z) for i in range(8)]
loft(S,[ring8(APR+.5,G-2.4),ring8(APR+.5,G-.05),ring8(APR,G+.22),ring8(6.2,G+.22)],'apron',sharp=20)
loft(S,[ring8(6.2,G+.22),ring8(6.0,TOP-.08),ring8(5.9,TOP)],'curb',sharp=20)
bm=bmesh.new(); o8=[bm.verts.new(p) for p in ring8(5.9,TOP)]; inn=[bm.verts.new(R(7.5*i,RI+.06,TOP)) for i in range(48)]
for i in range(8):
    k=[3+6*i+j for j in range(7)]; bm.faces.new([o8[i]]+[o8[(i+1)%8]]+[inn[q%48] for q in k[::-1]])
bm.normal_update(); [f.normal_flip() for f in bm.faces if f.normal.z<0]; add(S,bm,'curb',20)
bm=bmesh.new(); u8=[bm.verts.new(p) for p in ring8(APR+.5,G-2.4)]; inn=[bm.verts.new(R(7.5*i,RO,G-2.4)) for i in range(48)]
for i in range(8): bm.faces.new([o for o in(u8[i],u8[(i+1)%8])]+[inn[(3+6*i+j)%48] for j in range(7)][::-1])
bm.normal_update(); [f.normal_flip() for f in bm.faces if f.normal.z>0]; add(S,bm,'conc_out')
arc(S,0,359.99,RI+.12,RI+.34,TOP-.02,TOP+.05,'seal',48)
for i in range(24): a=15*i+7.5; cyl(S,R(a,4.55,TOP),R(a,4.55,TOP+.05),.07,'metal',6) if abs(math.cos(math.radians(a)))<.8 else None
# exhaust vents either side (y), grated
for s in(1,-1):
    c=(0,s*6.95,G+.22); box(S,(c[0],c[1],c[2]+.20),(3.6,1.35,.40),'vent',.04); box(S,(c[0],c[1],c[2]+.41),(3.2,1.0,.02),'black')
    for k in range(9): box(S,(-1.44+.36*k,c[1],c[2]+.44),(.10,1.04,.09),'metal',.015,('Y',25))
    [box(S,(0,c[1]+q*.52,c[2]+.45),(3.36,.10,.10),'vent',.015) for q in(1,-1)]
# equipment: hatch, control box, power box, lamps, bollards
a=(5.05,-5.05); cyl(S,(*a,G+.2),(*a,G+.62),.62,'curb',16); cyl(S,(*a,G+.62),(*a,G+.76),.54,'steel',16,.48); cyl(S,(a[0]-.16,a[1],G+.82),(a[0]+.16,a[1],G+.82),.03,'metal',8); [cyl(S,(a[0]+q,a[1],G+.72),(a[0]+q,a[1],G+.82),.03,'metal',8) for q in(-.16,.16)]
b=(-5.0,-5.0); box(S,(*b,G+.86),(1.5,1.0,1.28),'cream',.06); box(S,(*b,G+1.55),(1.62,1.12,.12),'steel',.03); box(S,(b[0],b[1]-.51,G+.90),(.62,.03,.92),'steel',.01); box(S,(b[0]+.52,b[1]-.51,G+1.1),(.24,.04,.30),'black',.01); [box(S,(b[0]-.52,b[1]-.515,G+.55+.10*k),(.28,.03,.05),'dark') for k in range(5)]
cyl(S,(b[0]-.55,b[1]+.3,G+1.6),(b[0]-.55,b[1]+.3,G+3.6),.035,'metal',8,.02); cyl(S,(b[0]+.45,b[1]+.2,G+1.6),(b[0]+.45,b[1]+.2,G+1.78),.14,'white',14)
c=(-5.0,5.0); box(S,(*c,G+.72),(1.7,1.1,1.0),'olive',.05); [box(S,(c[0]-.5+.25*k,c[1]-.56,G+.72),(.12,.04,.7),'dark') for k in range(5)]; cyl(S,(c[0]+.5,c[1],G+1.2),(c[0]+.5,c[1],G+1.55),.09,'dark',12); [cyl(S,(c[0]+.3,c[1]-.3+.2*k,G+.45),(-3.95,3.85-.0+.12*k,G+.45),.04,'black',8) for k in range(3)]
d=(5.0,5.0); box(S,(*d,G+.42),(1.2,1.2,.42),'curb',.04); cyl(S,(*d,G+.6),(*d,G+3.4),.07,'steel',10); box(S,(d[0]-.12,d[1]-.12,G+3.5),(.7,.7,.20),'steel',.03,('Z',45))
for i in range(8):
    p=R(22.5+45*i,APR+.12,G); cyl(S,(*p[:2],G+.1),(*p[:2],G+.95),.11,'yellow',12); cyl(S,(*p[:2],G+.95),(*p[:2],G+1.0),.11,'yellow',12,.07)
# door hinge blocks and ram feet
for s in(1,-1):
    [cyl(S,(s*5.6,y-.2,TOP+.10),(s*5.6,y+.2,TOP+.10),.09,'metal',10) or box(S,(s*5.6,y,TOP+.02),(.5,.5,.06),'steel',.01) for y in(-1.4,1.4)]
    for y in(-2.1,-.7,.7,2.1): hullp(S,[(s*x,y+q,z) for q in(-.12,.12) for x,z in((HX-.17,TOP-.02),(HX+.85,TOP-.02),(HX-.17,TOP+.42),(HX-.05,TOP+.52),(HX+.12,TOP+.52),(HX+.85,TOP+.10))],'steel')
# ---- launch table with flame deflector
T='Mount'
arc(T,0,359.99,1.06,1.50,TBL-.34,TBL-.02,'orange',32); arc(T,0,359.99,1.50,1.60,TBL-.26,TBL-.10,'dark',32)
for i in range(4):
    a=45+90*i; hullp(T,[R(a,r,z,t) for z,r0,r1,w in((.25,2.1,2.8,.34),(.42,2.1,2.8,.34),(TBL-.3,1.15,1.52,.22)) for r in(r0,r1) for t in(-w,w)],'steel'); pol(T,a,2.45,.30,(1.1,1.0,.12),'dark',.02)
    cyl(T,R(a+14,2.75,.3),R(a+14,1.75,2.4),.07,'metal',8); cyl(T,R(a-14,2.75,.3),R(a-14,1.75,2.4),.07,'metal',8)
    pol(T,a,1.27,TBL-.0,(.26,.34,.10),'metal',.02)
vz(T,[(2.35,.02),(1.7,.22),(1.0,.72),(.55,1.35),(.27,2.0)],'defl',32,sharp=20)
# guide rails with roller shoes, walkways
RA=(0,90,180,270)
for a in RA:
    for t in(-.26,.26): cyl(T,R(a,1.62,TBL+.6,t),R(a,1.62,G-.9,t),.065,'orange',10)
    n=11; z0=TBL+.6; dz=(G-.9-z0)/n
    for k in range(n):
        s=1 if k%2 else -1; cyl(T,R(a,1.62,z0+k*dz,s*.26),R(a,1.62,z0+(k+1)*dz,-s*.26),.035,'orange',8)
    for z in(5.2,)+RINGS+(20.4,):
        pol(T,a,2.62,z-.05,(1.95,.18,.20),'orange',.02); cyl(T,R(a,3.5,z-1.1),R(a,2.0,z-.12),.05,'metal',8)
        pol(T,a,1.60,z,(.16,.80,.34),'steel',.025)
        for t in(-.24,.24): pol(T,a,1.42,z,(.30,.07,.22),'steel',.01,); 
        for t in(-.2,.2): q0,q1=R(a,SHOE+.13,z,t-.09),R(a,SHOE+.13,z,t+.09); cyl(T,q0,q1,.13,'black',14); cyl(T,R(a,SHOE+.13,z,t-.12),R(a,SHOE+.13,z,t+.12),.05,'metal',8)
W='Walk'
for z in RINGS:
    for a in RA:
        [arc(W,a+p,a+q,2.42,3.56,z-.05,z,'grate',k) for p,q,k in(((6,36,3),(54,84,3)) if a==0 else((6,84,8),))]; arc(W,a+5.4,a+84.6,2.36,2.42,z-.12,z+.10,'yellow',8)
        for k in range(5): p=a+9+18*k; cyl(W,R(p,2.42,z),R(p,2.42,z+1.0),.022,'yellow',6)
        for h in(.55,1.0):
            for k in range(4): cyl(W,R(a+9+18*k,2.42,z+h),R(a+27+18*k,2.42,z+h),.022,'yellow',6)
        for p in(a+20,a+70): cyl(W,R(p,2.55,z-.08),R(p,3.55,z-.75),.035,'steel',6)
# ladder down the wall at 45 degrees (hole in each deck is the open wedge between rail and ladder is drawn in front of it)
for t in(-.22,.22): cyl(W,R(45,3.30,.3,t),R(45,3.30,G+.5,t),.03,'white',8)
for k in range(72): z=.5+.3*k; cyl(W,R(45,3.30,z,-.22),R(45,3.30,z,.22),.018,'white',6) if z<G+.45 else None
# pipes, cable trunks and wall lamps
P='Pipes'
for a,r,id in((14,.09,'white'),(18,.09,'white'),(22,.06,'red'),(106,.13,'metal'),(112,.07,'yellow'),(196,.10,'white'),(201,.07,'metal'),(286,.13,'metal'),(292,.07,'red')):
    cyl(P,R(a,3.36,.3),R(a,3.36,G-1.5),r,id,10)
    for z in(2.4,7.0,11.8,16.4,20.4): pol(P,a,3.45,z,(.22,.26,.07),'steel',.01)
for a in(150,240,330): pol(P,a,3.42,(G-1.0)/2,(.20,.36,G-2.4),'dark',.02); [pol(P,a,3.32,z,(.10,.46,.5),'cream',.02) for z in(6.6,11.4,16.0)]
for i,z in enumerate((2.6,6.9,11.7,16.3,20.8)):
    for a in(60,160,255,345): pol('Lamps' if 1 else P,a+(i%2)*8,3.44,z,(.10,.16,.62),'lamp',.02); pol(P,a+(i%2)*8,3.49,z,(.10,.24,.72),'dark',.02)
box('Lamps',(d[0]-.36,d[1]-.36,G+3.5),(.05,.5,.12),'lamp',0,('Z',45)); cyl('Lamps',(b[0]+.45,b[1]-.25,G+1.6),(b[0]+.45,b[1]-.25,G+1.76),.09,'beacon',12)
# ---- two blast doors, modelled closed. Hinge line at x=+-HX, z=TOP+.36
for s,g in((1,'DoorR'),(-1,'DoorL')):
    Rr=4.02; ang=[-90+180*i/24 for i in range(25)]; q=lambda r,z,x0=.012:[(s*max(x0,r*math.cos(math.radians(a))),r*math.sin(math.radians(a)),z) for a in ang]
    z0=TOP+.07; loft(g,[q(Rr-.03,z0,.03),q(Rr,z0+.03),q(Rr,z0+DT-.14),q(Rr-.14,z0+DT)],'door',cap0=True,cap1=True,sharp=28)
    hullp(g,[(s*(max(.42,rr*math.cos(math.radians(a)))+(.04 if k and rr*math.cos(math.radians(a))<.42 else 0)),rr*math.sin(math.radians(a)),z0+DT+(.07 if k else -.01)) for k,rr in((0,3.1),(1,3.06)) for a in ang],'plate',28)
    cyl(g,(s*HX,-2.75,TOP+.36),(s*HX,2.75,TOP+.36),.09,'metal',12)
    for y in(-1.72,-.32,1.08,2.48): hullp(g,[(s*x,y+t,z) for t in(-.11,.11) for x,z in((2.3,z0+DT),(2.3,z0+DT+.10),(3.9,z0+DT+.16),(4.38,z0+DT-.10),(4.38,TOP+.2),(3.9,z0+.14))],'steel')
    # frame on the underside
    for y in(-2.4,-1.2,0,1.2,2.4): L=math.sqrt(3.2**2-y*y)-.35; box(g,(s*(.35+L/2),y,z0-.13),(L,.14,.26),'rib',.02)
    box(g,(s*.42,0,z0-.13),(.16,6.0,.26),'rib',.02); [box(g,(s*1.9,y,z0-.10),(.14,1.0,.18),'rib',.02) for y in(-1.8,-.6,.6,1.8)]
    [cyl(g,(s*.8,y,z0+DT+.06),(s*.8,y,z0+DT+.14),.10,'metal',8) for y in(-1.8,1.8)]
    for yy in(-1.4,1.4): cyl('ram'+g[-1],(s*0,yy,0),(s*0,yy,1.15),.13,'steel',14) if 0 else None
# rams: barrel and rod modelled along +z from their own origin, posed by the plugin
cyl('RamBody',(0,0,-.12),(0,0,1.55),.14,'steel',16); cyl('RamBody',(0,0,1.45),(0,0,1.62),.17,'dark',16); cyl('RamBody',(-.13,0,0),(.13,0,0),.17,'dark',12)
cyl('RamRod',(0,0,-1.45),(0,0,.0),.085,'chrome',14); cyl('RamRod',(-.12,0,0),(.12,0,0),.13,'dark',12)
finish('silo',1024 if PV else 4096,H,8 if PV else 20,.8,.02,{'RamBody':1.2,'RamRod':1.2},.0012,{'RamBody':(14,0,1),'RamRod':(15,0,2)},2)
