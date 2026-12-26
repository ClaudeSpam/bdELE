# single engine swept wing fighter, grey shape. 1 unit = 1 m, x nose 0 to tail 12.4, y span, z up, ground 0. One closed skin, everything else cut from it.
import sys; sys.path.insert(0,'D:/KSP_Dev/blender/strato2'); from tools import *
_b=boo
def boo(o,c,op='DIFFERENCE',keep=False):
    v0=len(o.data.polygons); n=c.name; _b(o,c,op,keep)
    if len(o.data.polygons)<v0*.6: print('LOST',n,op,v0,len(o.data.polygons),flush=True)
H='D:/KSP_Dev/blender/swept/'; G=mat('skin grey',(.25,.265,.28),.5,lines=(1.18,.86))
for q in G.node_tree.nodes:
    if q.type=='MATH' and q.operation=='LESS_THAN': q.inputs[1].default_value*=.22
G2=mat('panel',(.30,.32,.34),.5); GL=mat('canopy',(.10,.13,.15),.06); FL=mat('flame cans',(.16,.15,.15),.35,.8)
# nose: a pointed ogive that runs smoothly into the cockpit section; tip at NT
NT=-.20
def ogive(T,mid,end,sign):
    """replaces the table's points ahead of station 2.6 with a tangent ogive that meets it there"""
    L,R=3.35,.60; rho=(R*R+L*L)/(2*R); r=lambda s:math.sqrt(rho*rho-(L-s)**2)+R-rho; k=r(2.6-NT); E=dict(T)[2.6]; zc=lambda x:mid+(end-mid)*((x-NT)/(2.6-NT)) ; q=lambda x:max(.006,r(x-NT)/k)
    return [(x,(zc(x)+sign*q(x)*abs(E-end)) if sign else q(x)*E) for x in(NT,-.15,-.05,.1,.3,.6,.9,1.3,1.7,2.15)]+[p for p in T if p[0]>=2.6]
NX=lambda x:x
DN=.36   # wheels and lower legs move up by this: the jet sits lower
top_=curve(ogive([(0,2.0),(.06,2.05),(.3,2.14),(.9,2.29),(1.7,2.45),(2.6,2.56),(4.2,2.66),(5.6,2.68),(7.6,2.62),(9.4,2.58),(10.6,2.54),(11.3,2.50)],1.94,2.0400,1)); bot_=curve(ogive([(0,1.97),(.06,1.92),(.3,1.82),(.9,1.67),(1.7,1.56),(2.6,1.52),(4.2,1.50),(6,1.48),(9.4,1.54),(11.3,1.62)],1.94,2.0400,-1)); wid_=curve(ogive([(0,.015),(.06,.07),(.3,.18),(.9,.33),(1.7,.44),(2.6,.50),(4.2,.56),(5.6,.56),(6.8,.52),(8.6,.55),(10.2,.52),(11.3,.44)],0,0,0))
def body():
    X=[NT,NT+.03,NT+.08,NT+.16,.1,.3,.55,.8,1.1,1.45,1.8]+[2.2+i*.35 for i in range(27)]; R_=[]
    for x in X: t,b,w=top_(x),bot_(x),wid_(x); e=1-.18*min(1,max(0,x)/3); R_.append([Vector((NX(x),w*sg(math.cos(a),e),(t+b)/2+(t-b)/2*sg(math.sin(a),e))) for a in[i*2*math.pi/56 for i in range(56)]])
    return rings('Skin',R_,G,'Skin',30)
def chin():
    # intake under the cockpit, lips raked, blended into the belly
    P=[(2.95,.40,.27,1.30,.42),(3.5,.44,.30,1.31,.5),(4.6,.50,.34,1.38,.65),(6.2,.50,.36,1.50,.8),(8.2,.46,.34,1.70,.95),(9.6,.36,.26,1.86,1)]; f=[curve([(p[0],p[i]) for p in P]) for i in range(1,5)]; R_=[]
    for i in range(29):
        x=2.95+6.65*i/28; w,h,z,e=[q(x) for q in f]; q=max(0,1-(x-2.95)/1.2); R_.append([Vector((x+.30*(sg(math.sin(a),e))*-q,w*sg(math.cos(a),e),z+h*sg(math.sin(a),e))) for a in[k*2*math.pi/48 for k in range(48)]])
    return rings('Chin',R_,G,'Skin',32)
def plate(n,S,ax='z',m=G,k=18):
    """wing-like solid from stations (y,z,le,te,half thickness)"""
    T=[(1-math.cos(math.pi*i/k))/2 for i in range(k+1)]; R_=[]
    for y,z,a,b,h in S:
        U=[(a+(b-a)*t,h*foil(t)*.5+.006) for t in T]
        R_.append([Vector((x,y,z+q)) if ax=='z' else Vector((x,y+q,z)) for x,q in U]+[Vector((x,y,z-q)) if ax=='z' else Vector((x,y-q,z)) for x,q in U[::-1]])
    return rings(n,R_,m,'Skin',30)
wle=curve([(0,3.4),(.45,4.0),(.7,4.75),(1.0,5.35),(1.6,6.02),(3.9,8.42),(4.0,8.62)]); wte=curve([(0,9.1),(.9,9.05),(1.5,9.1),(3.9,9.86),(4.0,9.84)])
wth=curve([(0,.16),(.9,.155),(1.6,.12),(3.9,.04),(4.0,.015)]); wzz=lambda y:2.24-abs(y)*.045
def wing():
    ys=[0,.25,.45,.6,.75,.9,1.05,1.2,1.4,1.6,1.9,2.2,2.6,3,3.4,3.7,3.88,3.96,4.0]; return plate('Wing',[(y,wzz(y),wle(abs(y)),wte(abs(y)),wth(abs(y))) for y in[-q for q in ys[:0:-1]]+ys],k=26)
def fin(): return plate('Fin',[(0,2.4+2.35*t,7.9+2.35*t+(.14 if t==1 else 0),10.75+.85*t,.10*(1-.6*t)) for t in(0,.12,.3,.5,.75,.94,1)],'y')
def tail(s): return [(s*y,1.95-.06*y,a,b,h) for y,a,b,h in((.50,9.75,11.35,.07),(1.0,10.2,11.55,.055),(2.05,11.18,12.02,.026),(2.13,11.34,12.02,.012))]
def cutter(P,z0,z1): n=len(P); return mesh('c',[(x,y,z) for z in(z0,z1) for x,y in P],[tuple(range(n)),tuple(range(n,2*n))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],I2,'cut')
def build():
    k=body(); [boo(k,q,'UNION') for q in(chin(),wing(),fin())]
    [boo(k,plate('Ventral',[(s*(.36+.18*t),1.62-.48*t,9.2+.55*t,10.6+.2*t,.045*(1-.4*t)) for t in(0,.5,1)],'y'),'UNION') for s in(-1,1)]
    boo(k,turn('irst',[(-.09,.0),(-.085,.05),(-.05,.085),(0,.095),(.05,.085),(.085,.05),(.09,0)],(1.58,.0,top_(1.58)+.035),'z',GL,'cut',24),'UNION'); check(k)
    boo(k,rings('duct',[[Vector((x-.30*sg(math.sin(a),e)*q,w*sg(math.cos(a),e),z+h*sg(math.sin(a),e))) for a in[i*2*math.pi/40 for i in range(40)]] for x,w,h,z,e,q in((2.7,.355,.225,1.30,.42,1),(3.0,.355,.225,1.30,.42,1),(3.9,.35,.24,1.36,.55,.4),(5.2,.34,.28,1.62,.8,0),(6.4,.36,.36,2.02,1,0))],I2,'cut')); boo(k,turn('pipe',[(-1.6,.40),(.9,.425)],(10.7,0,2.06),'x',D,'cut',48))
    boo(k,mesh('slot',[(x,y,z) for y in(-.7,.7) for x,z in((2.3,1.512),(3.83,1.503),(3.83,1.553),(2.3,1.592))],[(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],I2,'cut'))   # slot that keeps slow air off the intake
    parts=[]
    def mover(n,P,Q,s,z0=1.9,z1=2.6):
        f=dup(k,'Moving'); f.name=n; boo(f,cutter([(x,s*y) for x,y in P],z0,z1),'INTERSECT'); boo(k,cutter([(x,s*y) for x,y in Q],z0,z1)); smooth(f,30); check(f); parts.append(f)
    for s in(-1,1):
        t='R' if s>0 else 'L'; g=.018
        def strip(n,y0,y1,c0,c1,ff):
            a,b=ff(y0),ff(y1); d=1 if c0>0 else -1; mover(n+' '+t,[(a-c0,y0),(b-c1,y1),(b+2*d,y1),(a+2*d,y0)],[(a-c0-g*d,y0-g),(b-c1-g*d,y1+g),(b+2*d,y1+g),(a+2*d,y0-g)],s)
        strip('Flap',.95,2.3,.62,.50,wte); strip('Aileron',2.36,3.7,.48,.32,wte); strip('Slat',1.5,3.75,-.26,-.15,wle)
        plate('Tailplane '+t,tail(s))
    f=dup(k,'Moving'); f.name='Rudder'; bx=lambda g:mesh('c',[(x,y,z) for y in(-.3,.3) for x,z in((10.12-g,2.78-g),(12.4,2.78-g),(12.4,4.35+g),(11.02-g,4.35+g))],[(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],I2,'cut'); boo(f,bx(0),'INTERSECT'); boo(k,bx(.018)); smooth(f,30); check(f)
    # cockpit pocket, then the canopy as a bubble of its own
    boo(k,rings('tub',[[Vector((x,w*sg(math.cos(a),.8),z)) for a in[i*2*math.pi/32 for i in range(32)] for x in[3.1+1.1*sg(math.sin(a),.9)]] for z,w in((1.95,.36),(3.2,.40))],I2,'cut'))
    c0,c1=1.92,4.45; ct=curve([(0,0),(.06,.13),(.18,.29),(.36,.42),(.55,.39),(.8,.26),(1,0)]); cw=curve([(0,.06),(.08,.24),(.25,.37),(.5,.42),(.75,.36),(1,.10)]); R_=[]
    for i in range(37): t=i/36; x=c0+(c1-c0)*t; zb=top_(x)-.16; h=ct(t)+.165; w=cw(t); R_.append([Vector((x,w*math.cos(a),zb+h*max(0,math.sin(a))**.9)) for a in[math.pi*j/24 for j in range(25)]])
    can=rings('Canopy',R_,GL,'Cockpit',60)
    def hoop(t,w_=.035,n='Canopy frame'):
        r=[]
        for dx in(-w_,w_):
            x=c0+(c1-c0)*t+dx; q=(x-c0)/(c1-c0); zb=top_(x)-.16; h=ct(q)+.177; w=cw(q)+.012; r.append([Vector((x,w*math.cos(a),zb+h*max(0,math.sin(a))**.9)) for a in[math.pi*j/24 for j in range(25)]])
        rings(n,r,G2,'Cockpit',40)
    hoop(.235); hoop(.60,.022); hoop(.93,.05)
    # engines: nozzle petals, flame holder
    for y in(0,):
        for i in range(18):
            a=i*2*math.pi/18; w=2*math.pi/18*.47; r0,r1=.455,.35; P=[(11.28,r0),(11.7,.44),(12.05,r1)]; v=[]
            for th in(0,.022): v+=[(x,y+(r-th)*math.cos(a+d),2.06+(r-th)*math.sin(a+d)) for x,r in P for d in(-w,w)]
            mesh('Nozzle petal',v,[(0,1,3,2),(2,3,5,4),(6,8,9,7),(8,10,11,9),(0,2,8,6),(2,4,10,8),(1,7,9,3),(3,9,11,5),(4,5,11,10),(0,6,7,1)],FL,'Engines')
        turn('Nozzle inner',[(11.0,.415),(11.6,.40),(11.9,.32),(11.9,.31),(11.6,.385),(11.0,.40)],(0,y,2.06),'x',D,'Engines',36); turn('Flame holder',[(10.2,.0),(10.2,.30),(10.24,.30),(10.24,0)],(0,y,2.06),'x',S,'Engines',32); turn('Fan',[(6.45,0),(6.45,.36),(6.5,.36),(6.5,0)],(0,y,2.0),'x',S,'Engines',32)
    # hard points: 2 on each wing plus tip rail, 2 under each engine, one centre
    def pylon(x,y,z,L=1.25,h=.2):
        n=mesh('Pylon',[(x+a*L,y+w,z-q) for w in(-.035,.035) for a,q in((0,-.04),(1,-.04),(.92,h),(.14,h))],[(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],G2,'Pylons'); box('Rail',x+.1*L,x+.98*L,y-.028,y+.028,z-h-.05,z-h,S,'Pylons',.01)
    for s in(-1,1): pylon(6.9,s*1.75,2.10,1.2,.18); pylon(7.75,s*2.75,2.08,1.05,.16); box('Tip rail',8.2,9.95,*sorted((s*4.0,s*4.07)),2.02,2.09,S,'Pylons',.015)
    pylon(5.6,0,1.20,1.4,.10)
    # gear
    def wheel(x,y,r,w): z=r+DN; turn('Tyre',[(-w,r*.62),(-w,r*.88),(-w*.7,r),(w*.7,r),(w,r*.88),(w,r*.62)],(x,y,z),'y',R,'Gear',40); turn('Rim',[(-w*.8,0),(-w*.8,r*.6),(-w*.3,r*.64),(w*.3,r*.64),(w*.8,r*.6),(w*.8,0)],(x,y,z),'y',S,'Gear',32)
    for s in(-1,1): boo(k,box('c',6.95,8.05,*sorted((s*.30,s*.62)),1.0,1.72,I2,'cut')); rod('Main leg',(7.5,s*.45,1.7),(7.7,s*1.0,.98),.062,S,'Gear'); rod('Main piston',(7.7,s*1.0,.98),(7.75,s*1.07,.69),.04,BS,'Gear'); rod('Side stay',(7.0,s*.42,1.6),(7.68,s*.95,1.08),.028,S,'Gear'); rod('Axle',(7.75,s*1.03,.69),(7.75,s*1.3,.69),.035,BS,'Gear'); wheel(7.75,s*1.22,.33,.10); mesh('Gear door',[(x,s*(y+q),z) for q in(0,.025) for x,y,z in((6.97,.60,1.42),(8.05,.58,1.5),(8.0,.95,1.12),(7.02,.97,1.08))],[(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],G2,'Gear')
    boo(k,box('c',2.0,2.92,-.15,.15,1.2,1.74,I2,'cut')); rod('Nose leg',(2.35,0,1.68),(2.24,0,.98),.055,S,'Gear'); rod('Nose piston',(2.24,0,1.0),(2.21,0,.88),.036,BS,'Gear'); box('Nose fork',2.17,2.25,-.115,.115,.85,.89,S,'Gear',.01); [rod('Nose fork leg',(2.21,q,.87),(2.2,q,.6),.018,S,'Gear') for q in(-.1,.1)]; rod('Nose stay',(2.85,0,1.66),(2.28,0,1.21),.028,S,'Gear'); wheel(2.2,0,.24,.065); rod('Nose axle',(2.2,-.12,.6),(2.2,.12,.6),.026,BS,'Gear'); [box('Nose door',2.02,2.9,*sorted((s*.155,s*.175)),1.24,1.60,G2,'Gear',.006) for s in(-1,1)]; box('Landing lamp',2.17,2.22,-.08,.08,1.2,1.31,LA,'Gear',.015)
    # small things that make it real
    rod('Air data probe',(NT-.38,0,1.94),(NT+.06,0,1.94),.012,S,'Details',10); [box('Blade aerial',x,x+.22,-.008,.008,z,z+.16,G2,'Details') for x,z in((5.2,2.66),(6.4,2.63))]; box('Belly aerial',8.4,8.6,-.008,.008,1.3,1.5,G2,'Details'); mesh('Gun port',[(3.3,-.545,2.2),(3.95,-.57,2.2),(3.95,-.57,2.27),(3.3,-.545,2.27)],[(0,1,2,3)],D,'Details')
    box('Tail warner',11.2,11.62,-.035,.035,4.70,4.78,G2,'Details',.02)
    for s in(-1,1): box('Nav light',8.27,8.45,*sorted((s*4.06,s*4.09)),2.03,2.08,RED if s<0 else GRN,'Details')
    smooth(k,30); check(k)
build()
if 'cut' in COL: sc.collection.children.unlink(COL['cut'])
print('faces',sum(len(o.data.polygons) for o in bpy.data.objects if o.type=='MESH')); bpy.ops.wm.save_as_mainfile(filepath=H+'quick.blend')
