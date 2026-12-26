"""Harbour, one group each. z=0 is the sea, y points out to sea, the quay edge on land is y=0. Deck at DK."""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from kit import *
start(); W=sys.argv[-1]; xs=lambda a,b,n:[a+(b-a)*i/n for i in range(n+1)]; pi=math.pi; DK=2.6
def lampbox(g,x,y,z,s=(.5,.16,.14)): box(g,(x,y,z),(s[0]+.12,s[1]+.02,s[2]+.12),'dark',.02); box(g,(x,y+.05,z),s,'lamp',.02)
# ---- pier, 90 m long with a wide head
G='Pier'; L=90
box(G,(0,L/2-6,DK-.45),(13,L+12,.9),'slab',.06); box(G,(0,L+6,DK-.45),(34,14,.9),'slab',.06); [box(G,(s*6.35,L/2-3.5,DK+.12),(.34,L-7,.26),'yellow',.03) for s in(1,-1)]
[box(G,(s*16.85,L+6,DK+.12),(.3,14,.26),'yellow',.03) for s in(1,-1)]; box(G,(0,L+12.85,DK+.12),(34,.3,.26),'yellow',.03)
for y in xs(4,L-4,10):
    box(G,(0,y,DK-1.15),(12.2,1.1,.7),'conc2',.05)
    for x in(-5.2,0,5.2): cyl(G,(x,y,-16),(x,y,DK-1.2),.52,'pile',14); cyl(G,(x,y,-.6),(x,y,.5),.56,'weed',14)
for x in(-15,-5.5,5.5,15):
    for y in(L+1.5,L+10.5): cyl(G,(x,y,-18),(x,y,DK-.8),.6,'pile',14); cyl(G,(x,y,-.6),(x,y,.5),.64,'weed',14)
for y in xs(8,L-4,7):
    for s in(1,-1): lathe(G,[(-.5,0),(-.5,.42),(.5,.42),(.5,0)],'tyre',16,axis='X',at=(s*6.85,y,DK-1.0),flip=True); cyl(G,(s*5.7,y+4,DK),(s*5.7,y+4,DK+.55),.20,'yellow',14); cyl(G,(s*5.7,y+4,DK+.5),(s*5.7,y+4,DK+.66),.32,'dark',14)
for s in(1,-1): [box(G,(s*2.6,L/2,DK+.03),(.12,L-2,.08),'rail',.01)]; [(cyl(G,(s*5.9,y,DK),(s*5.9,y,DK+6.2),.09,'steel',10),box(G,(s*5.3,y,DK+6.2),(1.3,.12,.10),'steel',.02),box(G,(s*4.75,y,DK+6.12),(.6,.3,.08),'lamp',.02)) for y in xs(12,L-8,3)]
for q,id in((0,'red'),(.42,'yellow'),(.84,'white')): cyl(G,(-6.0+q*.0,2,DK+.30+q),(-6.0,L-2,DK+.30+q),.13,id,10)
[box(G,(-6.0,y,DK+.6),(.12,.2,1.3),'steel',.02) for y in xs(5,L-5,11)]
box(G,(-14.2,L+2.2,DK+1.1),(3.4,2.4,2.2),'camo',.08); box(G,(-14.2,L+3.42,DK+1.2),(2.4,.08,1.2),'dark',.02); lampbox(G,-14.2,L+3.45,DK+2.0)
# ---- gantry crane, rides on the pier rails, jib over the water on the right
G='Crane'
for s in(1,-1):
    for y in(-4,4): cyl(G,(s*2.6,y,.5),(s*2.3,y*.55,11.5),.24,'yellow',14); box(G,(s*2.6,y,.34),(.5,1.5,.5),'dark',.06); [cyl(G,(s*2.6-.18,y+q,.22),(s*2.6+.18,y+q,.22),.24,'metal',14) for q in(.45,-.45)]
    cyl(G,(s*2.45,-3.1,5.2),(s*2.45,3.1,5.2),.14,'yellow',12); cyl(G,(s*2.6,-3.9,.8),(s*2.45,3.0,5.2),.10,'yellow',10); cyl(G,(s*2.6,3.9,.8),(s*2.45,-3.0,5.2),.10,'yellow',10)
box(G,(0,0,11.7),(6.0,5.6,.6),'yellow',.06); cyl(G,(0,0,12),(0,0,12.8),1.6,'dark',26)
box(G,(-1.8,0,14.1),(5.4,3.0,2.5),'yellow',.12); box(G,(-4.9,0,13.6),(1.5,3.2,1.9),'conc2',.08); box(G,(1.6,-2.0,13.9),(1.7,1.3,2.1),'white',.08); box(G,(2.46,-2.0,14.1),(.06,1.1,1.2),'glass',.02); box(G,(1.6,-2.66,14.1),(1.2,.06,1.1),'glass',.02)
J=[Vector((.8,q*.8,14.6)) for q in(1,-1)]; E_=Vector((21,0,19.5)); T0=Vector((-.8,0,20.5)); [cyl(G,(-1.4,q*1.0,15.2),tuple(T0),.13,'yellow',10) for q in(1,-1)]; [cyl(G,tuple(p),tuple(E_+Vector((0,.25*(1 if p.y>0 else -1),0))),.13,'yellow',12) for p in J]; cyl(G,(.8,0,15.9),tuple(E_+Vector((0,0,.4))),.11,'yellow',12)
for i in range(1,13):
    t,u=(i-.5)/13,i/13; P=lambda q,t:J[0 if q>0 else 1].lerp(E_+Vector((0,.25*q,0)),t); R=lambda t:Vector((.8,0,15.9)).lerp(E_+Vector((0,0,.4)),t); [cyl(G,tuple(P(q,t)),tuple(R(u)),.045,'yellow',6) for q in(1,-1)]; [cyl(G,tuple(R(u)),tuple(P(q,u+.5/13)),.045,'yellow',6) for q in(1,-1)]; cyl(G,tuple(P(1,u)),tuple(P(-1,u)),.04,'yellow',6)
[cyl(G,tuple(T0),tuple(J[0].lerp(E_,k)*1.0+Vector((0,-.8*(1-k),.9*(1-k)))),.035,'steel',6) for k in(.6,.97)]; cyl(G,tuple(E_),(21,0,9.4),.04,'steel',6); box(G,(21,0,9.0),(.6,.5,.9),'red',.08); cyl(G,(21,0,8.6),(21,0,8.1),.09,'metal',10); box(G,tuple(E_+Vector((.1,0,.5))),(.2,.2,.24),'red',.03); [box(G,(3.02,y,1.6),(.05,.4,.05),'metal') for y in()]
# ---- warehouse on land, front towards the sea
G='Store'; box(G,(0,0,-1.9),(27,19,4.2),'slab',.05); box(G,(0,-1,3.2),(24,15,6.2),'clad',.06); loft(G,[[(x,y,6.2+2.0*max(0,1-abs(x)/12.4)) for x in(-12.4,-6,0,6,12.4)]+[(12.4,y,6.0),(-12.4,y,6.0)] for y in(6.9,-8.9)],lambda f:'roof' if f.normal.z>.3 else 'clad',cap0=True,cap1=True,flip=True,sharp=20)
for x in(-7.5,0,7.5): box(G,(x,6.52,2.4),(5.2,.14,4.6),'dark',.03); box(G,(x,6.6,2.35),(4.7,.12,4.3),'door',.03); [box(G,(x,6.68,.6+.55*i),(4.6,.05,.07),'steel',.01) for i in range(7)]; lampbox(G,x,6.65,5.3); box(G,(x,7.6,.24),(5.0,1.9,.12),'yellow',.02)
[cyl(G,(x,-1,7.2),(x,-1,8.7),.45,'metal',16) for x in(-4,4)]; [cyl(G,(x,-1,8.6),(x,-1,8.85),.65,'dark',16) for x in(-4,4)]; box(G,(12.2,-3,1.5),(.5,2,3),'conc2',.05)
# ---- container stacks
G='Boxes'; box(G,(0,0,-1.9),(20,14,4.0),'slab',.05); import random; random.seed(4)
for i,x in enumerate((-7.2,-4.4,-1.6,1.2,4.0,6.8)):
    for j,y in enumerate((-3.4,3.4)):
        for k in range((3,2,3,1,2,3)[i]-(j if i%2 else 0)):
            c='c'+str(random.randrange(5)); z=.12+2.45*k; box(G,(x,y,z+1.2),(2.35,6.0,2.35),c,.03); [box(G,(x+s*1.19,y-2.7+.36*q,z+1.2),(.05,.12,2.0),c,0) for s in(1,-1) for q in range(16)]; [box(G,(x+s*.56,y+3.02,z+1.2),(1.0,.05,2.1),c,0) for s in(1,-1)]; [cyl(G,(x+q,y+3.08,z+.25),(x+q,y+3.08,z+2.15),.025,'metal',6) for q in(-.8,-.25,.25,.8)]
# ---- lighthouse; the lamp head turns
G='Light'; box(G,(0,0,-2.2),(8,8,5.0),'conc2',.10)
for a,(z0,z1,r0,r1) in enumerate(((.3,4,2.2,1.98),(4,7.7,1.98,1.76),(7.7,11.4,1.76,1.54),(11.4,14.6,1.54,1.36))): lathe(G,[(z0,r0),(z1,r1)],'red' if a%2 else 'white',30,axis='Z',flip=True)
lathe(G,[(14.5,1.36),(14.6,2.0),(14.85,2.0),(14.85,1.0)],'dark',30,axis='Z',flip=True); [cyl(G,(1.9*math.cos(a),1.9*math.sin(a),14.85),(1.9*math.cos(a),1.9*math.sin(a),15.8),.03,'white',6) for a in[2*pi*i/14 for i in range(14)]]; lathe(G,[(15.75,1.88),(15.75,1.93),(15.8,1.93),(15.8,1.88)],'white',30,axis='Z',flip=True)
[cyl(G,(1.05*math.cos(a),1.05*math.sin(a),14.8),(1.05*math.cos(a),1.05*math.sin(a),17.0),.05,'dark',8) for a in[2*pi*i/8 for i in range(8)]]; lathe(G,[(17.0,1.25),(17.1,1.25),(17.9,.35),(18.1,.2),(18.4,0)],'red',30,axis='Z',flip=True); cyl(G,(0,0,18.3),(0,0,19.4),.03,'metal',6); box(G,(0,2.12,1.3),(1.0,.3,2.0),'door',.04); [box(G,(0,2.02-.105*i,4.2+3.4*i*.55),(.5,.2,.7),'glass',.03) for i in(0,2,4)]
G='LightSpin'; cyl(G,(0,0,14.9),(0,0,15.4),.35,'dark',16); box(G,(0,0,16.0),(.9,.5,1.1),'metal',.08); [cyl(G,(0,s*.26,16.0),(0,s*.34,16.0),.44,'lamp',22) for s in(1,-1)]
AW={'Pier':(0,0,0),'Crane':(40,0,0),'Store':(90,0,0),'Boxes':(120,0,0),'Light':(145,0,0),'LightSpin':(145,20,0)}
if W=='quick':
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]
        if len(l)>1: bpy.ops.object.join()
        l[0].name=g
    print('KITQ',{o.name:len(o.data.polygons) for o in bpy.data.objects}); bpy.ops.wm.save_as_mainfile(filepath=H+'/quick.blend')
else: finish('port',4096,H,samples=8,ao=2.0,soft=2,bevel=.04,away=AW,island=.002)
