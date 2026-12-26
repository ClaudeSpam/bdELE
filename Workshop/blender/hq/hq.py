# Kerbin military headquarters: grey shapes for the space centre's buildings. +y is towards the launch pad and the runway. Metres.
import sys,os; exec(open(os.path.dirname(os.path.abspath(__file__))+'/base.py').read())
COL.update(body=(.47,.48,.47),inner=(.36,.37,.37),mark=(.45,.10,.08),glass=(.05,.08,.12)); Q=(0,0)
def at(o): o.location.x+=Q[0]; o.location.y+=Q[1]; return o
def B(x,y,z,w,l,h,id='body',b=.35): return at(box((x,y,z+h/2),(w,l,h),id,b))
def C(x,y,z,r,h,id='body',n=32,r2=None): return at(cyl((x,y,z),(x,y,z+h),r,id,n,r2,.15))
def P(pts,ax,a,b,id='body',bev=.3): return at(prism(pts,ax,a,b,id=id,bev=bev))
def windows(x,y,z,w,l,h,floors,pitch=3.4,sides='xXyY',ww=1.5,wh=1.9):
    """rows of deep windows with piers between them on a block standing at z"""
    bm=bmesh.new()
    def q(c,s):
        r=bmesh.ops.create_cube(bm,size=1); [setattr(v,'co',V((c[0]+v.co.x*s[0],c[1]+v.co.y*s[1],c[2]+v.co.z*s[2]))) for v in r['verts']]
    for f in range(floors):
        zz=z+h*(f+.55)/floors
        for s,k in((1,'X'),(-1,'x')):
            if k in sides: n=int((l-3)/pitch); [q((x+s*w/2,y+(i-(n-1)/2)*pitch,zz),(.12,ww,wh)) for i in range(n)]
        for s,k in((1,'Y'),(-1,'y')):
            if k in sides: n=int((w-3)/pitch); [q((x+(i-(n-1)/2)*pitch,y+s*l/2,zz),(ww,.12,wh)) for i in range(n)]
    return at(obj(bm,'win','glass',0))
def block(x,y,z,w,l,h,floors,**k):
    B(x,y,z,w,l,h); B(x,y,z+h,w+1.4,l+1.4,.9,'inner',.2); B(x,y,z+h+.9,w-.6,l-.6,.8); B(x,y,z,w+1.2,l+1.2,1.6,'inner',.2); windows(x,y,z,w,l,h,floors,**k)
def mast(x,y,z,h):
    C(x,y,z,.35,h,'metal',10,.12); [B(x,y,z+h*k,3.2*(1-k*.6),.15,.15,'metal',.02) for k in(.35,.55,.75)]
def dish(x,y,z,r,yaw=0,tilt=50):
    C(x,y,z,r*.22,r*.9,'inner'); bm=bmesh.new(); prof=[(r*i/8,(i/8)**2*r*.32) for i in range(9)]; n=36; rings=[[bm.verts.new((a*math.cos(2*math.pi*k/n),a*math.sin(2*math.pi*k/n),b)) for k in range(n)] for a,b in prof[1:]]; c=bm.verts.new((0,0,0)); [bm.faces.new((c,rings[0][k],rings[0][(k+1)%n])) for k in range(n)]; [bm.faces.new((p[k],q[k],q[(k+1)%n],p[(k+1)%n])) for p,q in zip(rings,rings[1:]) for k in range(n)]
    o=obj(bm,'dish','light',40); m=o.modifiers.new('s','SOLIDIFY'); m.thickness=r*.04; o.rotation_euler=(math.radians(-tilt),0,math.radians(yaw)); o.location=(x,y,z+r*1.0); at(o)
def flag(x,y,z,h): C(x,y,z,.22,h,'metal',10,.1); B(x+2.6,y,z+h-3.4,5,.08,3,'mark',.01)
def helipad(x,y,z,r=9): C(x,y,z,r,.5,'inner',40); at(cyl((x,y,z+.5),(x,y,z+.56),r*.86,'light',40)); at(cyl((x,y,z+.5),(x,y,z+.6),r*.78,'inner',40)); [B(x+s*2.2,y,z+.58,.8,6,.06,'light',.01) for s in(1,-1)]; B(x,y,z+.58,4,.8,.06,'light',.01)

def headquarters():      # replaces the VAB: a citadel with the assembly halls inside
    B(0,0,0,150,128,3,'inner',.4)
    [B(0,64+i*1.1,0,54-i*0,1.2,2.7-i*.45,'light',.05) for i in range(6)]
    for s in(1,-1):
        block(s*56,0,3,34,112,26,6)                                     # wings
        for yy in(-56,56): B(s*56,yy,3,40,18,32); B(s*56,yy,35,42,20,1.2,'inner'); windows(s*56,yy,6,40,18,27,6)     # corner towers
        helipad(s*56,22,30.7); [B(s*56+q*8,-22,30.7,6,9,3.4,'inner') for q in(1,-1)]
    block(0,-44,3,80,26,30,7)                                           # north range
    # the assembly hall: still 'the VAB' - its door faces the pad
    B(0,-2,3,76,64,52); B(0,-2,55,79,67,1.6,'inner'); [B(s*(38.4),yy,3,1.8,3.2,52,'inner',.2) for s in(1,-1) for yy in np_range(-26,24,10)]
    B(0,30.4,3,30,1.0,46,'dark',.05); [B(q*3.75-13.1+0,31.0,3,3.4,.5,45.4,'metal',.05) for q in range(8)]; B(0,31.6,49,34,3,3,'mark'); [B(s*17,31,3,4,4,49,'inner') for s in(1,-1)]
    # portico wings beside the door
    for s in(1,-1):
        B(s*28,34,3,20,8,24); B(s*28,38.5,25,22,5,2.4,'inner'); [C(s*28+q*3.6,39.6,3,.9,22,'light',20,.8) for q in(-2,-1,0,1,2)]; windows(s*28,34,3,20,8,23,5,sides='Y')
    # command tower, stepped, on the hall
    for w,z,h in((50,56.6,14),(38,71.5,16),(26,88.4,18)): B(0,-8,z,w,w*.8,h); B(0,-8,z+h,w+1.6,w*.8+1.6,.9,'inner',.2); windows(0,-8,z,w,w*.8,h,int(h/4.2)); [B(sx*(w/2-.6),-8+sy*(w*.4-.6),z,2.4,2.4,h+2.4,'inner',.2) for sx in(1,-1) for sy in(1,-1)]
    B(0,-8,107.3,20,16,5,'dark'); at(box((0,-8,110),(20.3,16.3,2.2),'glass',.1)); B(0,-8,112.3,22,18,1.2); dish(-5,-8,113.5,4,150); mast(5,-10,113.5,20); C(5,-3,113.5,2.4,1,'inner'); at(box((5,-3,116.2),(7,1.2,3),'metal',.2))
    emblem(0,6.0,97); [flag(s*22,58,3,24) for s in(1,-1)]; flag(0,-1,112,14)
    for s in(1,-1): B(s*36,70,0,9,9,4.5,'inner'); B(s*36,70,4.5,7,7,1); tank(s*36,70,5.5)
def np_range(a,b,s):
    o=[]; 
    while a<=b: o.append(a); a+=s
    return o
def emblem(x,y,z): at(cyl((x,y-1,z),(x,y,z),6.2,'mark',48,None,.15)); at(cyl((x,y,z),(x,y+.4,z),4.9,'light',48)); at(prism([(x+math.sin(math.pi*k/5)*(4.4 if k%2==0 else 1.8),z+math.cos(math.pi*k/5)*(4.4 if k%2==0 else 1.8)) for k in range(10)],'y',y+.3,y+.9,id='mark',bev=.05))
def tank(x,y,z): B(x,y,z,4,6.4,1.3,'dark',.2); B(x,y,z+1.3,3.4,5.6,.7,'inner',.2); C(x,y-.3,z+2,1.3,.9,'inner',20,1.05); at(cyl((x,y+.6,z+2.5),(x,y+5.4,z+3.1),.14,'metal',14))
def airwing():           # replaces the SPH: four arched bays, control room between
    for i in range(3):
        x=(i-1)*42; n=20; arc=[(x+19.5*math.cos(math.pi*k/n),21*math.sin(math.pi*k/n)**.8) for k in range(n+1)]; P([(x+19.5,0)]+arc[1:-1]+[(x-19.5,0)],'y',-38,30,bev=.15); [P([(x+20.3*math.cos(math.pi*k/n),21.8*math.sin(math.pi*k/n)**.8) for k in range(n+1)],'y',yy,yy+1.6,'inner',.1) for yy in(-38.5,-22,-5,12,29)]
        P([(x+16*math.cos(math.pi*k/n),17*math.sin(math.pi*k/n)**.8) for k in range(n+1)],'y',30,30.8,'dark',.05); [B(x+q*4.4,31,0,4.1,.5,11.5,'metal',.05) for q in(-3,-2,-1,0,1,2,3)]
    B(0,-44,0,110,12,16); windows(0,-44,0,110,12,16,4); C(63,24,0,4.5,30,'body',24,3.8); C(63,24,30,7,1,'inner'); at(cyl((63,24,31),(63,24,35.5),5.6,'glass',12,6.6)); C(63,24,35.5,7.2,1,'body',24); mast(63,24,36.5,12)
def operations():        # mission control -> operations centre: low, sloped, bunker-like, antennas
    P([(-24,0),(-18,13),(18,13),(24,0)],'x',-30,30); P([(-16,13),(-12,20),(12,20),(16,13)],'x',-20,20); at(box((0,14.4,16.6),(36,.4,2.4),'glass',.05,(30,0,0))); [B(s*30.3,0,0,2,8,6,'dark') for s in(1,-1)]; B(0,24,0,14,6,7,'inner'); B(0,27.1,0,6,.4,5,'dark'); dish(-13,0,20,4.6,160,40); mast(13,-4,20,22); mast(9,5,20,14); [B(q*6,-8,20,3,4,2.4,'inner') for q in(-1,0,1)]
def radar():             # tracking station -> early warning: one phased array block, two dishes
    b=P([(-17,0),(-13,34),(6,34),(17,0)],'x',-17,17,bev=.5); f=at(cyl((0,-1.2+8.6,17-1),(0,-1.2+9.2+.9,17-.7),0.1,'dark',8)); o=cyl((0,0,0),(0,0,.8),11,'inner',8); o.rotation_euler=(math.radians(-72),0,math.radians(0)); o.location=(0,11.7,17); at(o); o=cyl((0,0,0),(0,0,1.1),9.6,'dark',48); o.rotation_euler=(math.radians(-72),0,0); o.location=(0,11.8,17); at(o)
    dish(-42,0,0,14,140,45); dish(42,-6,0,14,200,45); B(0,-24,0,26,14,8); windows(0,-24,0,26,14,8,2); mast(16,-24,8,18)
def academy():           # astronaut complex -> pilots' quarters and academy, round a parade ground
    for s in(1,-1): block(s*26,0,0,14,56,14,4)
    block(0,-22,0,38,12,18,5); B(0,6,0,36,42,.25,'inner',.05); [B(0,-6+i*9,.25,32,.3,.05,'light',0) for i in range(4)]; flag(0,24,0,18); B(0,-15.4,0,12,2,9,'light'); [C(q*2.2,-13.6,0,.45,8,'light',16) for q in(-2,-1,0,1,2)]
def arsenal():           # research centre -> weapons laboratory
    block(-16,0,0,26,40,14,3); P([(-14,0),(-14,12),(-7,16),(0,12),(7,16),(14,12),(14,0)],'y',-22,22); 
    for s in(-7,7): B(14+0,s*1.6,0,.1,.1,.1)
    B(24,0,0,16,34,10); [C(24+q*4,18,0,2.6,16,'metal',24) for q in(-1,1)]; at(cyl((24,-20,3),(24,-44,3),2.4,'inner',28)); at(cyl((24,-44,3),(24,-50,3),2.4,'metal',28,4)); mast(-24,-16,15.7,12)
def ministry():          # administration -> ministry of defence
    block(0,0,0,52,24,20,5); B(0,13.5,0,22,5,22,'body'); P([(-12,22),(0,28),(12,22)],'y',11,17,'light'); [C(q*4.2,16.6,1.2,1.1,18.6,'light',24,.95) for q in(-2,-1,0,1,2)]; [B(0,18+i*.9,0,26,1,1.2-i*.3,'light',.05) for i in range(4)]; emblem(0,17.2,25); C(0,0,21.5,7,5,'inner',32); bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=32,v_segments=16,radius=6.8); o=obj(bm,'dome','inner'); o.location=(0,0,26.5); at(o); flag(0,0,33,9)
SITES=((headquarters,(0,0)),(airwing,(190,-6)),(operations,(-150,40)),(radar,(-190,-90)),(academy,(105,-105)),(arsenal,(-90,-125)),(ministry,(20,-125)))
for f,p in SITES: Q=p; f(); print(f.__name__,'ok')
Q=(0,0); B(0,150,0,24,170,.15,'inner',.01); B(0,95,.02,330,16,.15,'inner',.01); [B(s*150,95,0,.6,.6,9,'metal',.05) for s in(1,-1)]
[kerbal(q*3,72) for q in(-1,0,1)]; print(len(bpy.data.objects),sum(len(o.data.polygons) for o in bpy.data.objects))
sun=None; shoot('hq',[((150,210,95),(0,0,42),36),((-46,150,9),(0,10,50),24),((-330,330,210),(0,-30,10),34),((190,150,40),(190,-10,12),34),((-150,150,30),(-150,40,9),34),((-190,40,38),(-190,-90,16),30),((105,-15,36),(105,-110,5),32),((20,-45,24),(20,-125,13),32),((-10,-60,45),(-85,-125,6),34)])
