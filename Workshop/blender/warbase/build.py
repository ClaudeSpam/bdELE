"""War base buildings, one group each, z=0 is the ground, y is the front. Every building has a deep foundation, so it can stand on a slope."""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from kit import *
start(); C=lambda a,b,t:a+(b-a)*t; W=sys.argv[-1]; xs=lambda a,b,n:[a+(b-a)*i/n for i in range(n+1)]; pi=math.pi
def slab(g,x0,x1,y0,y1,top=.12,id='slab'): box(g,((x0+x1)/2,(y0+y1)/2,top-2.6),(x1-x0,y1-y0,5.2),id,.04)
def lampbox(g,x,y,z,s=(.5,.16,.14)): box(g,(x,y,z),(s[0]+.12,s[1]+.02,s[2]+.12),'dark',.02); box(g,(x,y+.05,z),s,'lamp',.02)
def door(g,x,y,z0,w,h,id='door'): box(g,(x,y,z0+h/2),(w+.3,.18,h+.3),'conc2',.03); box(g,(x,y+.08,z0+h/2),(w,.12,h),id,.03); box(g,(x+w*.36,y+.16,z0+h*.5),(.06,.06,.34),'metal',.01); [box(g,(x,y+.15,z0+h*q),(w*.86,.04,.06),'dark',.01) for q in(.2,.8)]
def face(o,way):
    '''way: a direction, or 1 / -1 for away from / towards the middle line of the arch'''
    t=0
    for p in o.data.polygons: d=Vector(way) if isinstance(way,tuple) else Vector((p.center.x,0,p.center.z-1.5))*way; t+=p.normal.dot(d)*p.area
    if t<0: o.data.flip_normals()
    return o
# ---------------- hardened shelter: 17 m wide, 7.4 m high, 25 m deep inside
G='Shelter'; hw,ht,L=8.5,7.4,25
arch=lambda w,h,n=20:[(w*math.copysign(abs(math.cos(pi*(1-i/n)))**.80,math.cos(pi*(1-i/n))),h*math.sin(pi*i/n)**.78) for i in range(n+1)]
A,B=arch(hw,ht),arch(hw+1.3,ht+1.3)
slab(G,-10.8,10.8,-L-1.6,14)
for k in range(9):                                                                         # shell in ribs
    y0,y1=-L*k/9,-L*(k+1)/9; loft(G,[[(x,y,z) for x,z in B] for y in(y0,y1+.16)],'camo',closed=False,sharp=25,flip=True); R=arch(hw+1.12,ht+1.12); loft(G,[[(x,y,z) for x,z in R] for y in(y1+.17,y1-.01)],'conc2',closed=False,flip=True)
    loft(G,[[(x*1.0,y,z) for x,z in B],[(x,y,z) for x,z in R]] if 0 else [[(x,y1+.16,z) for x,z in B],[(x,y1+.16,z) for x,z in R]],'conc2',closed=False,flip=True); face(loft(G,[[(x,y1,z) for x,z in R],[(x,y1,z) for x,z in B]],'conc2',closed=False),(0,1,0))
loft(G,[[(x,y,z) for x,z in A] for y in xs(0,-L,9)],'inner',closed=False,sharp=25)
for k in range(1,9): y=-L*k/9; a=arch(hw-.01,ht-.01); b=arch(hw-.22,ht-.22); loft(G,[[(x,y+q,z) for x,z in p] for p,q in((a,.14),(b,.10),(b,-.10),(a,-.14))],'rib',closed=False,sharp=25)
F=arch(hw+2.0,ht+2.1)                                                                       # front frame
face(loft(G,[[(x,y,z) for x,z in F] for y in(.9,-.9)],'conc',closed=False,sharp=30),1); face(loft(G,[[(x,y,z) for x,z in A] for y in(.9,0)],'conc2',closed=False,sharp=30),-1)
face(loft(G,[[(x,.9,z) for x,z in A],[(x,.9,z) for x,z in F]],'conc',closed=False),(0,1,0)); face(loft(G,[[(x,-.9,z) for x,z in F],[(x,-.9,z) for x,z in B]],'conc',closed=False),(0,-1,0))
bm=bmesh.new(); bm.faces.new([bm.verts.new((x,-L,z)) for x,z in A]); bm.normal_update(); f_=bm.faces[:][0] if 0 else next(iter(bm.faces)); (f_.normal.y<0) and f_.normal_flip(); add(G,bm,'inner')
bm=bmesh.new(); bm.faces.new([bm.verts.new((x,-L-1.2,z)) for x,z in B]); bm.normal_update(); f_=next(iter(bm.faces)); (f_.normal.y>0) and f_.normal_flip(); add(G,bm,'conc')
loft(G,[[(x,-L+.01,z) for x,z in B],[(x,-L-1.2,z) for x,z in B]],'camo',closed=False,flip=True,sharp=25)
for s in(1,-1):                                                                             # doors, open, on their rails
    box(G,(s*13.4,.35,3.9),(8.4,.8,7.6),'camo',.06); [box(G,(s*13.4,.80,z),(8.0,.12,.34),'steel',.03) for z in(1.0,3.0,5.0,7.0)]; [box(G,(s*13.4+q,.80,4),(.30,.10,7.0),'steel',.03) for q in(-3.6,0,3.6)]; [cyl(G,(s*13.4+q,-.1,.34),(s*13.4+q,.8,.34),.26,'metal',14) for q in(-3,3)]; box(G,(s*13.4,-1.6,1.2),(.5,3.2,2.4),'conc',.05); box(G,(s*13.4,.35,-1.1),(9.4,1.6,2.4),'slab',.03)
    box(G,(s*13.4,.35,.15),(9.2,.2,.08),'metal',.01); lampbox(G,s*6.2,1.0,8.0); box(G,(s*8.0,-L/2,.9),(.8,L-5,.10),'steel',.02); [box(G,(s*7.95,y,1.1+.25*j),(.55,.9,.34),('crateG','crateY','tool')[(i+j)%3],.03) for i,y in enumerate(xs(-4,-L+4,7)) for j in(0,1) if (i+j)%4]
    [box(G,(s*(5.2),y,6.05),(.22,2.4,.10),'lamp',.02) for y in(-4,-9,-14,-19)]
box(G,(0,-L+.25,3.4),(5.4,.4,2.8),'conc2',.05); [box(G,(0,-L+.42,2.3+.38*i),(4.9,.16,.12),'dark',.02,rot=None) for i in range(7)]; box(G,(0,-L-1.5,4.2),(6.4,1.6,3.6),'conc',.06,taper=(.86,.7))
door(G,-6.0,-L-1.25,.1,1.2,2.1); box(G,(-6.2,-L+.18,1.2),(1.3,.2,2.2),'door',.03); [box(G,(x,-12,.13),(.16,38,.02),'yellow') for x in(0,)]; [box(G,(0,y,.13),(3.0,.16,.02),'yellow') for y in(-15,)]
# ---------------- command post
G='Command'; slab(G,-15,15,-12,13)
box(G,(0,-2,1.9),(25,17,3.8),'conc',.12,taper=(.90,.88)); box(G,(0,-2,3.95),(21.6,14.2,.5),'camo',.08); [box(G,(s*12.2,-2,1.0),(3.6,15,2.0),'earth',.3,taper=(.45,.9)) for s in(1,-1)]
box(G,(-3,-2.4,5.4),(11,8.6,2.6),'conc',.10,taper=(.94,.92)); box(G,(-3,-2.4,6.95),(11.8,9.4,.55),'camo',.08)
[box(G,(-3+x,1.92,5.75),(1.5,.30,.62),'glass',.03,rot=None) for x in(-4,-2.2,-.4,1.4,3.2)]; box(G,(-3,1.86,5.75),(9.6,.22,.95),'dark',.04); [box(G,(2.38,y,5.75),(.24,1.5,.62),'glass',.03) for y in(-5,-2.6,-.2)]
door(G,0,6.35,.1,1.9,2.5); box(G,(0,9.2,1.5),(7,.8,3.0),'conc2',.06); [box(G,(s*3.4,7.7,1.5),(.7,3.6,3.0),'conc2',.06) for s in(1,-1)]; box(G,(0,7.6,3.1),(7.4,3.8,.36),'conc2',.05); lampbox(G,0,9.62,2.6); box(G,(0,9.64,1.75),(3.4,.05,.9),'sign',.01)
for x,y,r,a in((6.6,-1,1.5,.5),(8.6,-5.6,1.1,-.4),(5.2,-6,.9,.2)):                            # dishes
    cyl(G,(x,y,4.1),(x,y,5.3),.16,'steel',12); b=bmesh.new(); N=22; rs=[(0,0),(.35,.04),(.7,.17),(1,.36)]; Q=[[b.verts.new((r*u*math.cos(2*pi*i/N),r*u*math.sin(2*pi*i/N),r*h)) for i in range(N)] for u,h in rs[1:]]; c0=b.verts.new((0,0,0)); [b.faces.new((c0,Q[0][i],Q[0][(i+1)%N])) for i in range(N)]; [b.faces.new((p[i],q[i],q[(i+1)%N],p[(i+1)%N])) for p,q in zip(Q,Q[1:]) for i in range(N)]
    d=bmesh.ops.duplicate(b,geom=b.faces[:]+b.verts[:]+b.edges[:]); fs=[e for e in d['geom'] if isinstance(e,bmesh.types.BMFace)]; bmesh.ops.reverse_faces(b,faces=fs); bmesh.ops.translate(b,verts=[e for e in d['geom'] if isinstance(e,bmesh.types.BMVert)],vec=(0,0,-.05)); M_=Matrix.Translation((x,y,5.7))@Matrix.Rotation(a,4,'Z')@Matrix.Rotation(-.9,4,'X'); add(G,b,'white',sharp=40,xf=M_); p=M_@Vector((0,0,0)); q=M_@Vector((0,0,r*.95)); cyl(G,tuple(p),tuple(q),.04,'steel',8); box(G,tuple(q),(.18,.18,.18),'dark',.03)
cyl(G,(-10,-7,3.9),(-10,-7,16),.13,'steel',12); [box(G,(-10,-7,z),(1.7,.08,.08),'steel') for z in(9,11,13)]; [cyl(G,(-10+q,-7,z-.1),(-10+q,-7,z+1.0),.03,'white',8) for z in(9,11,13) for q in(-.8,.8)]; box(G,(-10,-7,16.1),(.2,.2,.22),'red',.03)
[box(G,(x,-7.6,4.75),(1.8,1.4,1.2),'metal',.06) for x in(-9,9.4)]; [cyl(G,(x,-7.6,5.35),(x,-7.6,5.45),.5,'dark',18) for x in(-9,9.4)]
cyl(G,(9.5,10,.1),(9.5,10,10.5),.08,'white',12); cyl(G,(9.5,10,10.5),(9.5,10,10.66),.14,'yellow',12); b=bmesh.new(); V=[[b.verts.new((9.6+3.3*i/12,10+.16*math.sin(i*.9)*min(1,i/3),z)) for z in(8.4,10.3)] for i in range(13)]
for s in(0,1): [b.faces.new((p[0],q[0],q[1],p[1]) if s==0 else tuple(b.verts.new(v.co+Vector((0,.012,0))) for v in(p[1],q[1],q[0],p[0]))) for p,q in zip(V,V[1:])]
add(G,b,'flag',sharp=60); [box(G,(-9.5+1.2*i,11.2,.45),(1.1,.5,.8),'sand',.16) for i in range(6)]; [box(G,(-8.9+1.2*i,11.2,1.05),(1.1,.46,.42),'sand',.14) for i in range(5)]
# ---------------- radar tower; the antenna is its own turning group
G='Radar'; slab(G,-5,5,-5,5); box(G,(0,0,1.4),(6,6,2.7),'conc',.10,taper=(.92,.92)); door(G,0,3.02,.1,1.2,2.1); TZ=14.0
for s in(1,-1):
    for t in(1,-1): cyl(G,(s*2.4,t*2.4,2.6),(s*1.5,t*1.5,TZ),.14,'steel',10)
for z0,z1 in((2.8,6.5),(6.5,10.2),(10.2,13.8)):
    w=lambda z:C(2.4,1.5,(z-2.6)/(TZ-2.6))
    for a in range(4): r=lambda x,y,a=a:(x*math.cos(a*pi/2)-y*math.sin(a*pi/2),x*math.sin(a*pi/2)+y*math.cos(a*pi/2)); p=[(*r(q*w(z),w(z)),z) for q,z in((-1,z0),(1,z1),(1,z0),(-1,z1),(-1,z1),(1,z1))]; [cyl(G,p[i],p[i+1],.055,'steel',8) for i in(0,2,4)]
box(G,(0,0,TZ+.1),(5.2,5.2,.22),'metal',.03); [cyl(G,(a*2.5,b*2.5,TZ+.2),(a*2.5,b*2.5,TZ+1.3),.04,'yellow',8) for a in(-1,0,1) for b in(-1,0,1) if a or b]; [box(G,((s*2.5,0,TZ+z) if k else (0,s*2.5,TZ+z)),((.05,5,.05) if k else (5,.05,.05)),'yellow') for s in(1,-1) for k in(0,1) for z in(.75,1.28)]; [box(G,(2.0,2.15-.0*i,3+.42*i),(.6,.05,.05),'metal') for i in range(27)]; cyl(G,(0,0,TZ+.2),(0,0,TZ+1.7),.75,'dark',24,r2=.55)
G='RadarSpin'; box(G,(0,0,TZ+2.0),(2.2,1.4,.7),'camo',.08); loft(G,[[(x,.55+.10*x*x*.12*(-1)+dy,TZ+z) for z in(2.3,2.9,3.8,4.9,5.6)]+[(x,.30-.012*x*x+dy,TZ+z) for z in(5.6,4.9,3.8,2.9,2.3)] for x,dy in[(q,.0) for q in xs(-5.2,5.2,16)]],lambda f:'grid' if f.normal.y>.5 else 'camo',cap0=True,cap1=True,sharp=25); [box(G,(x,-.05,TZ+3.6),(.16,.6,2.6),'steel',.03) for x in(-3.4,-1.2,1.2,3.4)]; box(G,(0,-1.2,TZ+2.7),(2.6,1.3,1.5),'camo',.10); box(G,(0,.45,TZ+5.95),(9.6,.22,.30),'white',.05)
# ---------------- fuel farm
G='Fuel'; slab(G,-11,11,-8,8); [box(G,(0,s*7.7,.75),(22,.5,1.5),'conc',.05) for s in(1,-1)]; [box(G,(s*10.75,0,.75),(.5,15,1.5),'conc',.05) for s in(1,-1)]
for x in(-6.8,0,6.8):
    lathe(G,[(-6.0,0),(-5.9,.8),(-5.55,1.5),(-5.0,1.95),(5.0,1.95),(5.55,1.5),(5.9,.8),(6.0,0)],lambda f:'fuelband' if abs(f.calc_center_median().y)<99 and f.calc_area()>99 else 'white',28,axis='Y',at=(x,0,2.75),flip=True); [box(G,(x,y,.8),(3.0,.5,1.5),'conc2',.04) for y in(-3.6,3.6)]; [lathe(G,[(-.12,1.955),(-.12,2.0),(.12,2.0),(.12,1.955)],'red',28,axis='Y',at=(x,y,2.75),flip=True) for y in(-2.4,2.4)]; cyl(G,(x,0,4.6),(x,0,5.0),.42,'steel',18); cyl(G,(x,5.4,1.2),(x,6.9,1.2),.13,'yellow',12); cyl(G,(x,5.4,1.2),(x,5.4,2.0),.13,'yellow',12); lathe(G,[(-.03,.0),(-.03,.28),(.03,.28),(.03,0)],'red',16,axis='Z',at=(x,6.2,1.55),flip=True)
cyl(G,(-7.4,6.9,1.2),(9.2,6.9,1.2),.16,'yellow',12); box(G,(9.0,5.6,1.1),(2.2,2.2,2.0),'camo',.08); box(G,(9.0,6.75,1.3),(1.5,.1,.9),'dark',.02)
# ---------------- ammunition bunker under earth
G='Ammo'; slab(G,-7,7,-15,8); E=arch(9.6,5.6,16); I_=arch(3.4,3.9,14)
loft(G,[[(x*k,y,max(-2.4,z*k-(1-k)*2)) for x,z in E] for y,k in((0,1),(-3,1.02),(-11,1.0),(-14,.82),(-16.5,.45))],'earth',closed=False,flip=True,cap1=True,sharp=50)
box(G,(0,.45,2.9),(13,.9,6.2),'conc',.08); box(G,(0,.45,6.1),(13.4,1.2,.4),'conc2',.05)
for s in(1,-1): box(G,(s*8.3,2.2,1.6),(.6,5.0,3.4),'conc',.06,rot=None); box(G,(s*1.62,.98,2.0),(3.1,.22,3.8),'door',.04); [box(G,(s*1.62,1.12,z),(2.8,.10,.22),'steel',.02) for z in(.8,2.0,3.2)]; lampbox(G,s*4.4,1.0,4.4)
box(G,(0,.98,2.0),(6.8,.16,4.2),'dark',.03); box(G,(0,1.0,4.9),(2.2,.05,1.0),'signX',.01); [cyl(G,(0,y,4.6),(0,y,6.6),.22,'metal',14) for y in(-5,-10)]; [cyl(G,(0,y,6.55),(0,y,6.7),.36,'dark',14) for y in(-5,-10)]
# ---------------- blast wall, 12 m
G='Wall'; [(box(G,(x,0,1.55),(1.94,.34,3.4),'conc',.06,taper=(1,.7)),box(G,(x,0,.0),(1.94,1.5,.7),'conc2',.06)) for x in xs(-5,5,5)]; box(G,(0,0,-1.6),(11.9,1.2,3.0),'conc2',.04)
# ---------------- watchtower
G='Tower'; slab(G,-2.6,2.6,-2.6,2.6); [cyl(G,(s*1.7,t*1.7,0),(s*1.35,t*1.35,7.0),.13,'steel',10) for s in(1,-1) for t in(1,-1)]
for a in range(4): r=lambda x,y,a=a:(x*math.cos(a*pi/2)-y*math.sin(a*pi/2),x*math.sin(a*pi/2)+y*math.cos(a*pi/2)); [cyl(G,(*r(-1.62+.0*z0,1.62),z0),(*r(1.45,1.45),z1),.05,'steel',8) for z0,z1 in((.4,3.5),(3.6,6.8))]
box(G,(0,0,7.1),(4.0,4.0,.25),'metal',.03); [box(G,((s*1.85,0,7.75) if k else (0,s*1.85,7.75)),((.22,3.9,1.1) if k else (3.9,.22,1.1)),'camo',.05) for s in(1,-1) for k in(0,1)]; [cyl(G,(s*1.8,t*1.8,8.2),(s*1.8,t*1.8,9.7),.07,'steel',8) for s in(1,-1) for t in(1,-1)]; box(G,(0,0,9.95),(4.7,4.7,.5),'camo',.10,taper=(.6,.6)); cyl(G,(1.2,1.95,8.55),(1.2,2.35,8.45),.30,'dark',18); cyl(G,(1.2,2.35,8.45),(1.2,2.37,8.446),.26,'lamp',18); [box(G,(0,-1.75,.5+.42*i),(.7,.05,.05),'metal') for i in range(16)]; [box(G,(q,-1.75,3.5),(.05,.06,7),'metal') for q in(-.35,.35)]
if W=='quick':
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]
        if len(l)>1: bpy.ops.object.join()
        l[0].name=g
    print('KITQ',{o.name:len(o.data.polygons) for o in bpy.data.objects}); bpy.ops.wm.save_as_mainfile(filepath=H+'/quick.blend')
else:
    AW={'Shelter':(0,0,0),'Command':(45,0,0),'Radar':(75,0,0),'RadarSpin':(75,25,0),'Fuel':(105,0,0),'Ammo':(135,0,0),'Wall':(155,0,0),'Tower':(165,0,0)}
    finish('warbase',4096,H,samples=8,ao=2.5,soft=2,bevel=.05,away=AW,island=.002)
