# 4.5 generation twin engine multirole, grey shape. 1 unit = 1 m, x nose 0 to tail 12.4, y span, z up, ground 0. One closed skin, everything else cut from it.
import sys; sys.path.insert(0,'D:/KSP_Dev/blender/strato2'); from tools import *
H='D:/KSP_Dev/blender/twin45/'; G=mat('skin grey',(.25,.265,.28),.5,lines=(1.18,.86))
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
top_=curve(ogive([(0,2.0),(.06,2.06),(.3,2.16),(.9,2.33),(1.7,2.50),(2.6,2.63),(4.2,2.76),(5.6,2.80),(7.6,2.70),(9.4,2.52),(10.6,2.34),(11.7,2.2)],1.94,2.0250,1)); bot_=curve(ogive([(0,1.97),(.06,1.91),(.3,1.80),(.9,1.62),(1.7,1.48),(2.6,1.42),(4.2,1.45),(6,1.5),(9.4,1.62),(11.7,1.95)],1.94,2.0250,-1)); wid_=curve(ogive([(0,.015),(.06,.08),(.3,.20),(.9,.37),(1.7,.50),(2.6,.58),(4.2,.62),(6,.70),(9.4,.55),(11.7,.10)],0,0,0))
def body():
    X=[NT,NT+.03,NT+.08,NT+.16,.1,.3,.55,.8,1.1,1.45,1.8]+[2.2+i*.4 for i in range(24)]+[11.7]; R_=[]
    for x in X: t,b,w=top_(x),bot_(x),wid_(x); e=1-.18*min(1,max(0,x)/3); R_.append([Vector((NX(x),w*sg(math.cos(a),e),(t+b)/2+(t-b)/2*sg(math.sin(a),e))) for a in[i*2*math.pi/56 for i in range(56)]])
    return rings('Skin',R_,G,'Skin',30)
NY=.80   # engine line
def nacelle(s):
    # square raked intake that turns into a round engine tube
    P=[(3.85,.86,.42,.50,1.72,.16),(4.4,.86,.44,.52,1.74,.2),(5.4,.85,.47,.55,1.78,.32),(6.8,.82,.50,.57,1.86,.5),(8.4,.80,.52,.55,1.95,.75),(9.8,.80,.50,.51,2.02,.95),(10.9,.80,.455,.455,2.05,1),(11.45,.80,.42,.42,2.06,1)]
    f=[curve([(p[0],p[i]) for p in P]) for i in range(1,6)]; R_=[]
    for i in range(33):
        x=3.85+7.6*i/32; y,w,h,z,e=[q(x) for q in f]; r=[]
        for k in range(48): a=k*2*math.pi/48; dz=h*sg(math.sin(a),e); r.append(Vector((x+(.42*(-dz/h)*max(0,1-(x-3.85)/1.6) if x<5.45 else 0)+.0,s*(y+w*sg(math.cos(a),e)),z+dz)))
        R_.append(r)
    return rings('Nacelle',R_,G,'Skin',32)
def plate(n,S,ax='z',m=G,k=18):
    """wing-like solid from stations (y,z,le,te,half thickness)"""
    T=[(1-math.cos(math.pi*i/k))/2 for i in range(k+1)]; R_=[]
    for y,z,a,b,h in S:
        U=[(a+(b-a)*t,h*foil(t)*.5+.006) for t in T]
        R_.append([Vector((x,y,z+q)) if ax=='z' else Vector((x,y+q,z)) for x,q in U]+[Vector((x,y,z-q)) if ax=='z' else Vector((x,y-q,z)) for x,q in U[::-1]])
    return rings(n,R_,m,'Skin',30)
wle=curve([(0,2.3),(.55,3.0),(.95,4.1),(1.3,5.05),(1.62,5.62),(2.2,6.12),(4.3,7.75),(4.42,7.95)]); wte=curve([(0,9.6),(1.3,9.5),(1.62,9.38),(4.3,9.02),(4.42,8.95)])
wth=curve([(0,.17),(1.3,.17),(1.62,.155),(4.3,.05),(4.42,.02)]); wzz=lambda y:2.27-abs(y)*.022
def wing():
    ys=[0,.3,.55,.75,.95,1.12,1.3,1.46,1.62,1.9,2.2,2.6,3,3.4,3.8,4.1,4.3,4.38,4.42]; return plate('Wing',[(y,wzz(y),wle(abs(y)),wte(abs(y)),wth(abs(y))) for y in[-q for q in ys[:0:-1]]+ys],k=26)
def fin(s,g=0): return plate('Fin',[(s*(1.02+.30*t),2.25+2.15*t,8.55+1.55*t+(.12 if t==1 else 0),10.85+.42*t,.085*(1-.6*t)) for t in(0,.25,.5,.75,.94,1)],'y')
def tail(s): return [(s*y,1.98-.02*y,a,b,h) for y,a,b,h in((1.18,10.02,11.75,.07),(1.6,10.35,11.88,.06),(2.62,11.2,12.22,.028),(2.70,11.36,12.22,.012))]
def cutter(P,z0,z1): n=len(P); return mesh('c',[(x,y,z) for z in(z0,z1) for x,y in P],[tuple(range(n)),tuple(range(n,2*n))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],I2,'cut')
def build():
    k=body(); [boo(k,q,'UNION') for q in(nacelle(1),nacelle(-1),wing(),fin(1),fin(-1))]
    # beams beside the engines that carry the tailplanes
    for s in(-1,1): boo(k,box('beam',8.6,11.35,*sorted((s*1.08,s*1.27)),1.88,2.14,G,'cut',.05),'UNION')
    boo(k,turn('irst',[(-.09,.0),(-.085,.05),(-.05,.085),(0,.095),(.05,.085),(.085,.05),(.09,0)],(1.60,.0,top_(1.6)+.035),'z',GL,'cut',24),'UNION'); check(k)
    for s in(-1,1):   # intake ducts and engine tubes
        boo(k,rings('duct',[[Vector((x+(.42*(-sg(math.sin(a),e)))*q,s*(y+w*sg(math.cos(a),e)),z+h*sg(math.sin(a),e))) for a in[i*2*math.pi/40 for i in range(40)]] for x,y,w,h,z,e,q in((3.6,.86,.375,.455,1.72,.16,1),(3.95,.86,.375,.455,1.72,.16,1),(4.7,.86,.37,.44,1.75,.25,.5),(5.8,.84,.36,.40,1.82,.6,0),(6.6,.82,.36,.37,1.9,1,0))],I2,'cut')); boo(k,turn('pipe',[(-1.6,.36),(.6,.385)],(11.0,s*.80,2.06),'x',D,'cut',48))
    # gap between body and intake so the slow air along the body stays out
    for s in(-1,1): boo(k,cutter([(3.2,s*.60),(4.75,s*.66),(4.75,s*.70),(3.2,s*.70)],1.1,2.17))
    parts=[]
    def mover(n,P,Q,s,z0=1.9,z1=2.6):
        f=dup(k,'Moving'); f.name=n; boo(f,cutter([(x,s*y) for x,y in P],z0,z1),'INTERSECT'); boo(k,cutter([(x,s*y) for x,y in Q],z0,z1)); smooth(f,30); check(f); parts.append(f)
    for s in(-1,1):
        t='R' if s>0 else 'L'; g=.018
        def strip(n,y0,y1,c0,c1,ff):
            a,b=ff(y0),ff(y1); d=1 if c0>0 else -1; mover(n+' '+t,[(a-c0,y0),(b-c1,y1),(b+2*d,y1),(a+2*d,y0)],[(a-c0-g*d,y0-g),(b-c1-g*d,y1+g),(b+2*d,y1+g),(a+2*d,y0-g)],s)
        strip('Flap',1.42,2.72,.62,.52,wte); strip('Aileron',2.78,4.05,.50,.36,wte); strip('Slat',1.95,4.15,-.26,-.17,wle)
        f=dup(k,'Moving'); f.name='Rudder '+t; bx=lambda g:mesh('c',[(x,s*y,z) for y in(.9,1.6) for x,z in((10.32-g,2.62-g),(12,2.62-g),(12,3.98+g),(10.82-g,3.98+g))],[(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],I2,'cut'); boo(f,bx(0),'INTERSECT'); boo(k,bx(.018)); smooth(f,30); check(f)
        plate('Tailplane '+t,tail(s))
    # cockpit pocket, then the canopy as a bubble of its own
    boo(k,rings('tub',[[Vector((x,w*sg(math.cos(a),.8),z)) for a in[i*2*math.pi/32 for i in range(32)] for x in[3.35+1.32*0+1.36*sg(math.sin(a),.9)]] for z,w in((1.95,.36),(3.2,.40))],I2,'cut'))
    c0,c1=1.92,5.0; ct=curve([(0,0),(.06,.13),(.18,.29),(.36,.43),(.55,.44),(.8,.26),(1,0)]); cw=curve([(0,.06),(.08,.24),(.25,.37),(.5,.42),(.75,.36),(1,.10)]); R_=[]
    for i in range(37): t=i/36; x=c0+(c1-c0)*t; zb=top_(x)-.16; h=ct(t)+.165; w=cw(t); R_.append([Vector((x,w*math.cos(a),zb+h*max(0,math.sin(a))**.9)) for a in[math.pi*j/24 for j in range(25)]])
    can=rings('Canopy',R_,GL,'Cockpit',60)
    def hoop(t,w_=.035,n='Canopy frame'):
        r=[]
        for dx in(-w_,w_):
            x=c0+(c1-c0)*t+dx; q=(x-c0)/(c1-c0); zb=top_(x)-.16; h=ct(q)+.177; w=cw(q)+.012; r.append([Vector((x,w*math.cos(a),zb+h*max(0,math.sin(a))**.9)) for a in[math.pi*j/24 for j in range(25)]])
        rings(n,r,G2,'Cockpit',40)
    hoop(.235); hoop(.60,.022); hoop(.93,.05)
    # engines: nozzle petals, flame holder
    for s in(-1,1):
        y=s*.80
        for i in range(18):
            a=i*2*math.pi/18; w=2*math.pi/18*.47; r0,r1=.425,.33; P=[(11.42,r0),(11.8,.41),(12.15,r1)]; v=[]
            for th in(0,.022): v+=[(x,y+(r-th)*math.cos(a+d),2.06+(r-th)*math.sin(a+d)) for x,r in P for d in(-w,w)]
            mesh('Nozzle petal',v,[(0,1,3,2),(2,3,5,4),(6,8,9,7),(8,10,11,9),(0,2,8,6),(2,4,10,8),(1,7,9,3),(3,9,11,5),(4,5,11,10),(0,6,7,1)],FL,'Engines')
        turn('Nozzle inner',[(11.2,.385),(11.75,.375),(12.0,.30),(12.0,.29),(11.7,.36),(11.2,.37)],(0,y,2.06),'x',D,'Engines',36); turn('Flame holder',[(10.2,.0),(10.2,.30),(10.24,.30),(10.24,0)],(0,y,2.06),'x',S,'Engines',32); turn('Fan',[(6.45,0),(6.45,.36),(6.5,.36),(6.5,0)],(0,y,1.88),'x',S,'Engines',32)
    # hard points: 2 on each wing plus tip rail, 2 under each engine, one centre
    def pylon(x,y,z,L=1.25,h=.2):
        n=mesh('Pylon',[(x+a*L,y+w,z-q) for w in(-.035,.035) for a,q in((0,-.04),(1,-.04),(.92,h),(.14,h))],[(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],G2,'Pylons'); box('Rail',x+.1*L,x+.98*L,y-.028,y+.028,z-h-.05,z-h,S,'Pylons',.01)
    for s in(-1,1): pylon(6.75,s*2.15,2.13); pylon(7.2,s*3.1,2.15,1.1,.17); box('Tip rail',7.55,9.35,*sorted((s*4.41,s*4.48)),2.14,2.21,S,'Pylons',.015)
    [box('Belly rail',x,x+.9,s*1.24-.03,s*1.24+.03,1.42,1.50,S,'Pylons',.01) for s in(-1,1) for x in(5.3,7.6)]; pylon(5.8,0,1.53,1.5,.12)
    # gear
    def wheel(x,y,r,w): z=r+DN; turn('Tyre',[(-w,r*.62),(-w,r*.88),(-w*.7,r),(w*.7,r),(w,r*.88),(w,r*.62)],(x,y,z),'y',R,'Gear',40); turn('Rim',[(-w*.8,0),(-w*.8,r*.6),(-w*.3,r*.64),(w*.3,r*.64),(w*.8,r*.6),(w*.8,0)],(x,y,z),'y',S,'Gear',32)
    for s in(-1,1): boo(k,box('c',6.95,8.15,*sorted((s*1.0,s*1.42)),1.2,1.86,I2,'cut')); rod('Main leg',(7.55,s*1.2,1.8),(7.72,s*1.52,0.980),.062,S,'Gear'); rod('Main piston',(7.72,s*1.52,0.980),(7.75,s*1.56,0.690),.04,BS,'Gear'); rod('Side stay',(7.1,s*1.1,1.7),(7.7,s*1.5,1.110),.028,S,'Gear'); rod('Axle',(7.75,s*1.5,0.690),(7.75,s*1.74,0.690),.035,BS,'Gear'); wheel(7.75,s*1.70,.33,.10); mesh('Gear door',[(x,s*(y+q),z) for q in(0,.025) for x,y,z in((6.97,1.43,1.45),(8.13,1.43,1.5),(8.05,1.62,1.02),(7.05,1.62,1.0))],[(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],G2,'Gear')
    boo(k,box('c',2.35,3.6,-.17,.17,1.2,1.78,I2,'cut')); rod('Nose leg',(2.75,0,1.7),(2.6,0,0.980),.055,S,'Gear'); rod('Nose piston',(2.6,0,0.980),(2.57,0,0.600),.036,BS,'Gear'); rod('Nose stay',(3.45,0,1.65),(2.64,0,1.210),.028,S,'Gear'); [wheel(2.57,s*.11,.24,.06) for s in(-1,1)]; rod('Nose axle',(2.57,-.12,0.600),(2.57,.12,0.600),.03,BS,'Gear'); [box('Nose door',2.37,3.58,*sorted((s*.18,s*.20)),1.1,1.47,G2,'Gear',.006) for s in(-1,1)]; box('Landing lamp',2.60,2.66,-.09,.09,1.16,1.28,LA,'Gear',.015)
    # small things that make it real
    rod('Air data probe',(NT-.38,0,1.94),(NT+.06,0,1.94),.012,S,'Details',10); [box('Blade aerial',x,x+.22,-.008,.008,z,z+.16,G2,'Details') for x,z in((5.6,2.78),(6.6,2.74))]; box('Belly aerial',4.6,4.8,-.008,.008,1.3,1.5,G2,'Details'); mesh('Gun port',[(3.05,-.615,2.28),(3.75,-.66,2.28),(3.75,-.66,2.36),(3.05,-.615,2.36)],[(0,1,2,3)],D,'Details')
    for s in(-1,1): box('Tail warner',11.05,11.4,s*1.32-.035,s*1.32+.035,4.36,4.44,G2,'Details',.02); [box('Dispenser',9.5+i*.24,9.7+i*.24,*sorted((s*1.262,s*1.276)),1.94,2.08,D,'Details') for i in range(3)]; box('Nav light',7.62,7.8,*sorted((s*4.47,s*4.50)),2.15,2.2,RED if s<0 else GRN,'Details')
    smooth(k,30); check(k)
build()
if 'cut' in COL: sc.collection.children.unlink(COL['cut'])
print('faces',sum(len(o.data.polygons) for o in bpy.data.objects if o.type=='MESH')); bpy.ops.wm.save_as_mainfile(filepath=H+'quick.blend')
