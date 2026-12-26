"""Naval base pieces, one group each. z=0 is the quay deck (2.6 m above the sea), y is out to sea / front. args: -- quick | full"""
import sys,os,random; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/../../blender']; from kit import *
start(); W=sys.argv[-1]; pi=math.pi; xs=lambda a,b,n:[a+(b-a)*i/n for i in range(n+1)]; SEA=-2.6
def lamp(g,x,y,z,s=(.6,.16,.16),d=1): box(g,(x,y,z),(s[0]+.12,s[1],s[2]+.12),'dark',.02); box(g,(x,y+.06*d,z),s,'lamp',.02)
def wall(g,x0,x1,y0,y1,z0,z1,id): box(g,((x0+x1)/2,(y0+y1)/2,(z0+z1)/2),(abs(x1-x0),abs(y1-y0),abs(z1-z0)),id,.03)
def front(g,x0,x1,y,z1,holes,id,t=.35):
    "wall along x at y with door holes [(centre,width,height)]"
    a=x0
    for c,w,h in sorted(holes): wall(g,a,c-w/2,y-t/2,y+t/2,0,z1,id); wall(g,c-w/2,c+w/2,y-t/2,y+t/2,h,z1,id) if h<z1 else 0; a=c+w/2
    wall(g,a,x1,y-t/2,y+t/2,0,z1,id)
def side(g,x,y0,y1,z1,id,t=.35): wall(g,x-t/2,x+t/2,y0,y1,0,z1,id)
def gable(g,hw,y0,y1,z,rise,id='roof'):
    for s in(1,-1): loft(g,[[(0,y,z+rise),(s*(hw+.5),y,z-.15),(s*(hw+.5),y,z-.4),(0,y,z+rise-.25)] for y in(y0-.5,y1+.5)],id,cap0=True,cap1=True)
    for y in(y0,y1): loft(g,[[(-hw,yy,z-.05),(hw,yy,z-.05),(0,yy,z+rise-.1)] for yy in(y-.15,y+.15)],'clad',cap0=True,cap1=True)
# ---- ground
G='Tile'; bm=bmesh.new(); bmesh.ops.create_grid(bm,x_segments=1,y_segments=1,size=10); add(G,bm,'slab')
G='Edge'; wall(G,-10,10,-.9,0,-13,-.02,'conc2'); box(G,(0,-.25,.13),(20,.4,.3),'yellow',.03)
for x in(-6,4): box(G,(x,.12,-2.1),(.9,.3,3.6),'steel',.03); [lathe(G,[(-.5,.18),(-.5,.62),(.5,.62),(.5,.18)],'tyre',12,axis='X',at=(x,.62,z),flip=True) for z in(-1.1,-2.6)]
cyl(G,(-1,-1.5,0),(-1,-1.5,.55),.26,'yellow',10); cyl(G,(-1,-1.5,.5),(-1,-1.5,.72),.42,'dark',10); [cyl(G,(8.4+q,.18,-4),(8.4+q,.18,.1),.04,'yellow',5,caps=False) for q in(-.25,.25)]; [box(G,(8.4,.18,-3.8+.45*i),(.5,.05,.05),'yellow') for i in range(9)]
G='Line'; box(G,(0,0,.012),(20,.28,.03),'yellow')
G='Rail'; box(G,(0,0,.03),(20,.14,.1),'rail'); box(G,(0,0,.008),(20,.9,.02),'conc2')
G='Fence'; [cyl(G,(x,0,0),(x,0,2.6),.05,'steel',6) for x in xs(-10,6,4)]; [cyl(G,(-10,0,z),(10,0,z),.03,'steel',5) for z in(.15,1.3,2.5)]; box(G,(0,0,1.32),(20,.015,2.35),'mesh')
G='Lamp'; box(G,(0,0,.3),(.9,.9,.6),'conc2',.05); cyl(G,(0,0,.5),(0,0,14),.17,'steel',8,r2=.1); box(G,(0,0,14),(3.4,.14,.14),'steel'); [(box(G,(x,q*.35,13.9),(.7,.5,.2),'dark',.03),box(G,(x,q*.35,13.78),(.55,.36,.06),'lamp')) for x in(-1.4,1.4) for q in(1,-1)]
# ---- headquarters with operations room and harbour control tower
G='HQ'; box(G,(0,0,.1),(38,22,.3),'conc2',.04); hw,y0,y1=17,-9,8
front(G,-hw,hw,y1,4,[(0,3.2,2.8)],'conc'); front(G,-hw,hw,y0,4,[],'conc'); [side(G,s*hw,y0,y1,4,'conc') for s in(1,-1)]; box(G,(0,-.5,4.15),(34.6,17.6,.3),'conc2',.03); wall(G,-6,-5.7,y0,y1-3,0,4,'inner'); wall(G,5.7,6,y0,y1-3,0,4,'inner')
box(G,(-3,-1,7.3),(27,14,6),'conc',.06); box(G,(-3,-1,10.4),(27.8,14.8,.35),'conc2',.04); [box(G,(x,6.03,z),(2.2,.1,1.4),'glass',.02) for x in xs(-14,8,6) for z in(5.9,8.8)]; [box(G,(x,8.2,2.2),(2.4,.08,1.5),'glass',.02) for x in(-14,-10.5,-7,7,10.5,14)]
box(G,(0,9.6,3.1),(5,3.2,.25),'conc2',.03); [cyl(G,(s*2.2,10.8,0),(s*2.2,10.8,3),.12,'steel',8) for s in(1,-1)]; lamp(G,0,8.3,3.6)
box(G,(13.5,-3,10),(6,6,16),'conc',.08); loft(G,[rrect(3.2+k,-6.2-k,.2+k,.8,.8,z,2) for z,k in((18,0),(18.6,1.3),(19,1.3))],'conc2',cap0=True,cap1=True); OBJ[G][-1].location=(13.5,0,0)
loft(G,[rrect(4.2+k,-7.2-k,1.2+k,.9,.9,z,2) for z,k in((19,0),(22,.55))],'glass'); OBJ[G][-1].location=(13.5,0,0); loft(G,[rrect(5,-8,2,.9,.9,z,2) for z in(22,22.5)],'conc2',cap0=True,cap1=True); OBJ[G][-1].location=(13.5,0,0); cyl(G,(13.5,-3,22.4),(13.5,-3,24.2),.3,'steel',8); [cyl(G,(x,-6.5,22.4),(x,-6.5,28),.04,'white',5) for x in(11,16)]
for x in(-12,-3,6): box(G,(x,-3,10.9),(2.4,1.8,1),'metal',.05)
# operations room
box(G,(0,-2,.75),(6,3,.12),'dark',.03); box(G,(0,-2,.83),(5.6,2.6,.05),'screen'); [box(G,(s*2.4,-2+t,.4),(.2,.2,.7),'steel') for s in(1,-1) for t in(1,-1)]; box(G,(0,-8.72,2.1),(7,.1,2.2),'dark',.02); box(G,(0,-8.65,2.1),(6.6,.06,1.9),'screen')
for x in(-4,-1.4,1.4,4): box(G,(x,-6.6,.55),(1.8,.8,.7),'metal',.04); box(G,(x,-6.8,1.15),(1.2,.08,.6),'dark'); box(G,(x,-6.75,1.15),(1.05,.04,.5),'screen'); box(G,(x,-5.6,.45),(.5,.5,.12),'dark',.03); box(G,(x,-5.36,.8),(.5,.08,.6),'dark',.03)
[box(G,(x,-2,3.95),(1.6,.3,.08),'lamp') for x in(-3.5,0,3.5,-11,11)]; [box(G,(s*11,y,.45),(5,1,.75),'metal',.04) for s in(1,-1) for y in(-6,-2,2)]
G='RadarSpin'; loft(G,[[(x,.5-.02*x*x,z) for z in(-.7,0,.8)]+[(x,.3-.02*x*x,z) for z in(.8,0,-.7)] for x in xs(-3.6,3.6,8)],'white',cap0=True,cap1=True,sharp=25); box(G,(0,0,-.5),(.8,.8,.9),'metal',.05)
# ---- barracks, the half-round huts of the picture
G='Barrack'; box(G,(0,0,.1),(12,26,.25),'conc2',.03); A=[(5*math.cos(a),5*math.sin(a)*.95) for a in xs(0,pi,14)]; loft(G,[[(x,y,z+.15) for x,z in A] for y in(-12,12)],'white',cap0=True,cap1=True,sharp=40)
[loft(G,[[(x*1.012,y+d,z*1.012+.15) for x,z in A] for d in(-.12,.12)],'conc2',cap0=True,cap1=True) for y in(-8,-4,0,4,8)]
for s in(1,-1): box(G,(0,s*12.05,1.3),(1.5,.14,2.4),'door',.03); lamp(G,0,s*12.1,3.1,d=s); [box(G,(q*2.7,s*12.02,1.8),(1.3,.1,1),'glass',.02) for q in(1,-1)]; [box(G,(s*4.72,y,2),(.7,1.4,1.1),'white',.05) for y in(-6,-2,2,6)]; [box(G,(s*5.05,y,2),(.08,1.1,.8),'glass') for y in(-6,-2,2,6)]
# ---- warehouse 40 x 24, open doors, shelves inside
G='Store'; hw=20; box(G,(0,0,.06),(41,27,.2),'conc2',.03); front(G,-hw,hw,12,7,[(-12,6,5),(0,6,5),(12,6,5)],'clad'); front(G,-hw,hw,-12,7,[(0,6,5)],'clad'); [side(G,s*hw,-12,12,7,'clad') for s in(1,-1)]
for s in(1,-1): loft(G,[[(x,0,10),(x,s*12.8,6.8),(x,s*12.8,6.55),(x,0,9.75)] for x in(-20.5,20.5)],'roof',cap0=True,cap1=True); loft(G,[[(s*20+d,-12,6.95),(s*20+d,12,6.95),(s*20+d,0,9.85)] for d in(-.15,.15)],'clad',cap0=True,cap1=True)
[box(G,(x+3.1+2.9,12.3,2.6),(5.6,.12,5),'door',.03) for x in(-12,0)]; [lamp(G,x,12.25,5.7) for x in(-12,0,12)]; [box(G,(x,0,6.7),(1.8,.4,.1),'lamp') for x in(-13,-4.5,4.5,13)]; [box(G,(x,0,6.85),(.3,24,.3),'steel') for x in(-9,9)]
random.seed(7)
for x in(-16,-7.5,7.5,16):
    [cyl(G,(x+a,y,0),(x+a,y,4.6),.05,'yellow',5) for a in(-1.2,1.2) for y in(-9,-3,3,8)]
    for z in(.15,1.7,3.2): box(G,(x,-.5,z),(2.6,17.4,.1),'steel'); [box(G,(x,y,z+.6),(1.8,1.5,1.1),random.choice(['c0','c1','crate','crate','c3']),.03) for y in xs(-8,6.5,6) if random.random()<.72]
# ---- shipwrights' hall 56 x 34, 18 m high, one big door open
G='Hall'; hw=28; box(G,(0,0,.06),(58,36,.2),'conc2',.03); front(G,-hw,hw,17,15,[(-12.5,20,13)],'clad',.5); front(G,-hw,hw,-17,15,[(0,6,5)],'clad',.5); [side(G,s*hw,-17,17,15,'clad',.5) for s in(1,-1)]
for s in(1,-1): loft(G,[[(x,0,19),(x,s*17.8,14.9),(x,s*17.8,14.6),(x,0,18.6)] for x in(-28.6,28.6)],'roof',cap0=True,cap1=True); loft(G,[[(s*28+d,-17,14.95),(s*28+d,17,14.95),(s*28+d,0,18.7)] for d in(-.2,.2)],'clad',cap0=True,cap1=True)
box(G,(9,17.5,6.6),(20,.3,13),'door',.05); [box(G,(9,17.7,1+1.5*i),(19.6,.1,.18),'steel') for i in range(9)]; box(G,(-1.5,17.5,13.3),(43,.6,.4),'steel'); [lamp(G,x,17.35,14.2,(1.4,.16,.3)) for x in(-20,-5,20)]
[box(G,(s*27.4,0,11.4),(.6,33,.7),'yellow') for s in(1,-1)]; box(G,(0,4,12),(55,1.2,1.2),'yellow',.05); box(G,(-8,4,11.2),(2.4,2,1.1),'dark',.05); cyl(G,(-8,4,11),(-8,4,6),.05,'steel',5); box(G,(-8,4,5.8),(.6,.5,.8),'red',.05); [box(G,(x,y,14.4),(3,.6,.12),'lamp') for x in(-18,0,18) for y in(-8,8)]
[(box(G,(x,-14,.5),(5,1.6,.9),'metal',.05),box(G,(x,-14.4,1.3),(1.2,.7,.7),'c1',.05)) for x in(-20,-11,11,20)]; cyl(G,(18,-4,1.6),(18,6,1.6),.55,'metal',14); cyl(G,(18,6,1.6),(18,6.8,1.6),1,'rail',14); [box(G,(18,y,.6),(2,.6,1),'yellow',.05) for y in(-3,5)]
[box(G,(22,2,.4+.32*i),(3.4,9-.5*i,.28),'rail',.01) for i in range(4)]
# ---- fuel
G='Tank'; cyl(G,(0,0,0),(0,0,.35),9,'conc2',28); lathe(G,[(.3,7.6),(9.6,7.6),(9.7,7.75),(9.9,7.75),(10.6,4),(10.9,0)],'white',28,axis='Z',flip=True); lathe(G,[(3.4,7.62),(3.4,7.66),(4.2,7.66),(4.2,7.62)],'red',28,axis='Z',flip=True)
for i in range(20): a=i*.075-.2; box(G,(8.05*math.cos(a),8.05*math.sin(a),.5+.48*i),(.9,.5,.06),'steel',rot=('Z',math.degrees(a)))
cyl(G,(0,-7.6,1),(0,-10,1),.25,'metal',8); cyl(G,(0,-10,1),(0,-10,0),.25,'metal',8); box(G,(0,-9,1),(.8,.3,.8),'red',.05)
G='Ball'; bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=24,v_segments=14,radius=6.5); add(G,bm,'white',xf=Matrix.Translation((0,0,8.3))); cyl(G,(0,0,0),(0,0,.3),8.5,'conc2',24); [cyl(G,(6.4*math.cos(a),6.4*math.sin(a),.2),(6.4*math.cos(a),6.4*math.sin(a),8),.28,'steel',8) for a in[2*pi*i/8 for i in range(8)]]; lathe(G,[(8,6.5),(8,6.75),(8.4,6.75),(8.4,6.5)],'steel',24,axis='Z',flip=True)
G='Arms'
for y in(-6,-2,2,6): cyl(G,(-1,y,0),(-1,y,6),.28,'c1',10); cyl(G,(-1,y,6),(4.5,y,9.5),.2,'white',8); cyl(G,(4.5,y,9.5),(6.5,y,3.2),.17,'white',8); cyl(G,(-1,y,6),(-3.4,y,4.6),.22,'c1',8); box(G,(-3.6,y,4.4),(1,.8,1.2),'red',.06); cyl(G,(6.5,y,3.2),(6.5,y,2.6),.3,'red',10)
for q in(0,1,2): cyl(G,(-4-q*.6,-9.99,.5),(-4-q*.6,9.99,.5),.2,('red','yellow','white')[q],8)
G='Pipes'; [(cyl(G,(-10,q*.6-.6,.5),(10,q*.6-.6,.5),.2,('red','yellow','white')[q],8)) for q in range(3)]; [box(G,(x,0,.15),(.25,2.2,.3),'conc2') for x in(-7.5,-2.5,2.5,7.5)]
# ---- container crane: legs stand on two rails 16 m apart, boom over the water (+y)
G='Crane'
for s in(1,-1):
    for y in(-16,0): box(G,(s*8,y,8.5),(1,1.1,15.4),'c1',.06); box(G,(s*8,y,.55),(2.8,.9,.9),'dark',.05); [cyl(G,(s*8+q,y-.2,.38),(s*8+q,y+.2,.38),.36,'metal',10) for q in(-.9,.9)]
    box(G,(s*8,-8,16),(1,17,1.2),'c1',.06); box(G,(s*8,0,23),(1,1.1,14),'c1',.06); box(G,(s*8,-16,20),(1,1.1,8),'c1',.06); cyl(G,(s*8,-16,2),(s*8,0,14),.25,'c1',8); cyl(G,(s*8,-16,24),(s*3,0,36),.22,'c1',8)
    box(G,(s*2.4,7,24.4),(.7,62,1.5),'c1',.05); cyl(G,(s*3,0,36),(s*2.4,30,25),.13,'steel',6); cyl(G,(s*3,0,36),(s*2.4,14,25),.13,'steel',6); box(G,(s*5.5,0,33),(.9,1,7),'c1',.05,rot=('Y',s*-38))
for y in(-16,0): box(G,(0,y,16),(16,.9,1.1),'c1',.05); box(G,(0,y,23.4),(16,.9,1),'c1',.05)
[box(G,(0,y,24.4),(4.8,.4,.8),'c1') for y in(-23.6,-12,12,24,37.6)]; box(G,(0,0,36),(6.6,1,1),'c1',.05); box(G,(0,-18,27.2),(5.4,8,3.6),'white',.1); lamp(G,0,1,16.6,(1.6,.2,.3)); lamp(G,0,37.9,24.6,(1.6,.2,.3)); [box(G,(-8.7,-15+.8*i,.8+.77*i),(.8,.5,.06),'yellow') for i in range(20)]
G='Trolley'; box(G,(0,0,0),(5.4,3.4,.7),'yellow',.05); [cyl(G,(s*2.45,t*1.3-.1,.55),(s*2.45,t*1.3+.1,.55),.3,'metal',8) for s in(1,-1) for t in(1,-1)]; box(G,(1.9,2.6,-1.4),(1.5,1.7,1.9),'white',.06); box(G,(1.9,3.47,-1.3),(1.3,.05,1.1),'glass'); box(G,(1.9,2.6,-2.37),(1.2,1.3,.05),'glass')
G='Spread'; box(G,(0,0,0),(6.1,2,.35),'yellow',.04); box(G,(0,0,.4),(2,1.4,.5),'dark',.04)
G='Rope'; [cyl(G,(s*.8,t*.5,0),(s*.8,t*.5,-1),.03,'dark',4,caps=False) for s in(1,-1) for t in(1,-1)]
for i in range(5): G=f'Box{i}'; box(G,(0,0,1.25),(6,2.4,2.45),f'c{i}',.03)
# ---- slewing dock crane
G='Slew'; [cyl(G,(s*3.6,t*3.6,.6),(s*1.5,t*1.5,16),.34,'yellow',8) for s in(1,-1) for t in(1,-1)]; [box(G,(s*3.6,0,.5),(1,9.2,.8),'dark',.06) for s in(1,-1)]; [box(G,(0,s*2.7,7.2),(5.6,.35,.35),'yellow') for s in(1,-1)]; [box(G,(s*2.7,0,7.2),(.35,5.6,.35),'yellow') for s in(1,-1)]; cyl(G,(0,0,15.6),(0,0,16.8),2.2,'dark',20)
G='SlewTop'; box(G,(0,-1.4,1.7),(3.6,6.4,3.2),'yellow',.1); box(G,(0,-5.6,1.4),(3.8,2.2,2.6),'conc2',.08); box(G,(1.2,2.4,1.7),(1.2,1.6,2),'white',.06); box(G,(1.2,3.23,1.9),(1,.05,1.2),'glass')
for s in(1,-1): cyl(G,(s*1.3,1.4,2.6),(s*.35,27,13),.17,'yellow',8); cyl(G,(s*1.1,-2.6,3.2),(0,-1.4,10),.16,'yellow',8)
[cyl(G,(-1.3*(1-t)-.35*t,1.4+25.6*t,2.6+10.4*t),(1.3*(1-t)+.35*t,1.4+25.6*(t+.06),2.6+10.4*(t+.06)),.07,'yellow',5) for t in xs(.05,.93,11)]; cyl(G,(0,-1.4,10),(0,27,13),.06,'steel',5); cyl(G,(0,27,13),(0,27,2),.05,'steel',5); box(G,(0,27,1.6),(.7,.6,1),'red',.06)
# ---- dry dock floor, 40 x 20, lifts ships out of the water; and its sea gate
G='Floor'; box(G,(0,0,-.5),(39.6,20,1),'conc2',.0); [box(G,(0,y,.45),(2,1.4,.9),'pile',.05) for y in(-7.5,-2.5,2.5,7.5)]; [box(G,(s*19.4,0,.02),(.5,20,.06),'yellow') for s in(1,-1)]; [box(G,(s*6,y,.25),(3,.7,.5),'pile',.04) for s in(1,-1) for y in(-5,5)]
G='Gate'; box(G,(0,0,-5.4),(39.4,3,12),'c3',.1); [box(G,(x,1.6,-5.4),(.4,.4,11.6),'steel') for x in xs(-18,18,9)]; box(G,(0,0,.7),(39.4,3.2,.2),'steel',.03); [cyl(G,(-19.5,s*1.45,z),(19.5,s*1.45,z),.035,'yellow',5) for s in(1,-1) for z in(1.3,1.8)]; [cyl(G,(x,s*1.45,.7),(x,s*1.45,1.8),.035,'yellow',5) for x in xs(-19.5,19.5,10) for s in(1,-1)]
# ---- helipad, berm, gatehouse, light
G='Pad'; lathe(G,[(-.02,13),(.10,13),(.10,0)],'pad',40,axis='Z',flip=True); [box(G,(12.6*math.cos(a),12.6*math.sin(a),.16),(.3,.3,.14),'lamp',.02) for a in[2*pi*i/12 for i in range(12)]]; cyl(G,(15.5,0,0),(15.5,0,6),.08,'white',6); loft(G,[[(15.5+l,r*math.cos(a),5.7+r*math.sin(a)-.12*l) for a in[2*pi*i/8 for i in range(8)]] for l,r in((.1,.45),(1,.38),(2,.3),(3,.22))],'red')
G='Berm'
U=[(-15,-15,1,0),(15,-15,-1,0)]; prof=[(0,-.05),(1.2,1.2),(4.2,4.2),(5.4,4.2),(6,0)]  # distance inwards from the outer foot, height
path=[(-16,14),(-16,-16),(16,-16),(16,14)]
def off(d):
    a=16-d; return [(-a,14-min(d,5.4)*.35),(-a,-a),(a,-a),(a,14-min(d,5.4)*.35)]
R=[[(x,y,z) for x,y in off(d)] for d,z in prof]; loft(G,R[:4],'earth',closed=False,sharp=50); loft(G,R[3:],'conc',closed=False,sharp=50)
for s in(1,-1): k=[(s*(16-d),14-min(d,5.4)*.35,z) for d,z in prof]; bm=bmesh.new(); f=bm.faces.new([bm.verts.new(p) for p in(k if s>0 else k[::-1])]); bm.normal_update(); (f.normal.y<0 and f.normal_flip()); add(G,bm,'earth')
box(G,(0,2,.02),(19.6,24,.06),'conc2'); [box(G,(s*8.7,-8.2,1),(1.4,1.4,1.9),'crate',.05) for s in(1,-1)]; [box(G,(x,-9.5,.35),(1.1,.6,.55),'sand',.12) for x in(-3,-1.8,-.6,.6,1.8,3)]
G='Guard'; box(G,(0,0,1.5),(3,3.4,3),'conc',.05); box(G,(0,0,3.1),(3.8,4.2,.25),'conc2',.03); [box(G,(s*1.52,0,1.9),(.06,2.4,1.1),'glass') for s in(1,-1)]; box(G,(0,1.72,1.9),(2.2,.06,1.1),'glass'); lamp(G,0,2.0,2.8); box(G,(4.6,1.2,1.05),(6,.12,.16),'red',.01); box(G,(1.9,1.2,.6),(.4,.4,1.2),'yellow',.03)
G='Light'; box(G,(0,0,.2),(8,8,.6),'conc2',.08)
for a,(z0,z1,r0,r1) in enumerate(((.3,5,2.2,1.98),(5,9.7,1.98,1.76),(9.7,14.4,1.76,1.54),(14.4,18.6,1.54,1.36))): lathe(G,[(z0,r0),(z1,r1)],'red' if a%2 else 'white',22,axis='Z',flip=True)
lathe(G,[(18.5,1.36),(18.6,2.1),(18.85,2.1),(18.85,1)],'dark',22,axis='Z',flip=True); [cyl(G,(2*math.cos(a),2*math.sin(a),18.8),(2*math.cos(a),2*math.sin(a),19.9),.03,'white',5) for a in[2*pi*i/12 for i in range(12)]]; [cyl(G,(1.05*math.cos(a),1.05*math.sin(a),18.8),(1.05*math.cos(a),1.05*math.sin(a),21),.05,'dark',6) for a in[2*pi*i/8 for i in range(8)]]; lathe(G,[(21,1.25),(21.1,1.25),(21.9,.35),(22.4,0)],'red',22,axis='Z',flip=True); box(G,(0,2.1,1.6),(1,.3,2.2),'door',.04)
G='LightSpin'; box(G,(0,0,20),(.9,.5,1.1),'metal',.06); [cyl(G,(0,s*.26,20),(0,s*.34,20),.44,'lamp',16) for s in(1,-1)]
names=list(OBJ); AW={g:(80*(i%8),80*(i//8),0) for i,g in enumerate(names)}
import json; json.dump(AW,open(H+'/away.json','w'))
if W=='quick':
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]
        if len(l)>1: bpy.ops.object.join()
        l[0].name=g; bpy.ops.object.transform_apply(location=True,rotation=False,scale=False)
    print('KITQ',{o.name:sum(len(p.vertices)-2 for p in o.data.polygons) for o in bpy.data.objects}); bpy.ops.wm.save_as_mainfile(filepath=H+'/quick.blend')
else:
    for l in OBJ.values():
        for o in l:
            if o.location.length>0: o.data.transform(Matrix.Translation(o.location)); o.location=(0,0,0)
    finish('base',4096,H,samples=8,ao=2.5,soft=2,bevel=.05,away=AW,island=.0015)
