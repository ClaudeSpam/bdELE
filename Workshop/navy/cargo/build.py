"""Shapes of the cargo fleet. args: -- hull|kit quick|full. hull: the three hull forms, in ship frames. kit: every reusable piece once; assemble.py puts them together."""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); BL='D:/KSP_Dev/blender'; sys.path[:0]=[BL+'/ship',BL]
from build import *; H='D:/KSP_Dev/navy/cargo'
sys.path.insert(0,H); import plan as P_
W,MODE=sys.argv[sys.argv.index('--')+1:][:2]; pi=math.pi; _lathe=lathe
def lathe(*a,**k): k['flip']=not k.get('flip',False); return _lathe(*a,**k)
def tube(g,x0,x1,y,z,r,id,n=8): cyl(g,(x0,y,z),(x1,y,z),r,id,n)
AW={}
if W=='hull':
    for q,F in enumerate(P_.FORMS.values()):
        hd,tk=F.hw,F.tank; big=F.k!='S'
        for i,n in enumerate(F.names):
            y1,y0=F.cuts[i],F.cuts[i+1]; bow,stern=i==0,i==len(F.names)-1; hold=n in P_.HOLD
            ys=lin(y1,y0,26 if bow else 14 if stern else 5); 
            if bow: ys[0]=y1-.02
            R=[[(-x,y,z) for x,z in F.half(y)[::-1]]+[(x,y,z) for x,z in F.half(y)[1:]] for y in ys]; grid(n,R,'hull',sharp=40)
            for k,f in((0,False),(-1,True)):
                if bow and k==0: continue
                h=F.half(ys[k]); grid(n,[[(-x,ys[k],z) for x,z in h],[(x,ys[k],z) for x,z in h]],'hull' if stern and k else 'bulk',flip=f)
            if not hold: grid(n,[[(x*F.w(y),y,F.deck(y)) for x in lin(-1,1,5)] for y in ys],'deck',flip=True)
            else:
                e=.5; a,b=y1-e,y0+e; D=F.D
                for s in(1,-1): grid(n,[[(s*x,y,D) for x in(hd,F.w(y))] for y in ys],'deck',flip=s>0); grid(n,[[(s*hd,y,z) for y in(a,b)] for z in(tk,D)],'hold',flip=s<0)
                for u,v,f in((y1,a,1),(b,y0,1)): grid(n,[[(x,y,D) for x in(-hd,hd)] for y in(u,v)],'deck',flip=True)
                grid(n,[[(x,y,tk) for x in(-hd,hd)] for y in(a,b)],'hold',flip=True); [grid(n,[[(x,y,z) for x in(-hd,hd)] for z in(tk,D)],'hold',flip=f) for y,f in((a,False),(b,True))]
            if bow:                                                                 # bulb under the stem
                r=F.T*.30; c=(F.L/2)*.955; loft(n,[[(r*.62*k*math.cos(t),c+d,-F.T*.60+r*k*math.sin(t)) for t in lin(0,2*pi,17)[:-1]] for d,k in((-7*r/1.8,.75),(-3*r/1.8,1),(0,1),(1.6*r/1.8,.85),(2.6*r/1.8,.5),(2.95*r/1.8,.02))],'hull',cap0=True,cap1=True,sharp=50)
            if stern:                                                               # skeg in front of the propeller
                y_=-F.L/2; zt=-F.T*.15; loft(n,[[(.02,y_+k*F.L,-F.T*b),(w_,y_+k*F.L,zt),(-w_,y_+k*F.L,zt),(-.02,y_+k*F.L,-F.T*b)] for k,b,w_ in((.20,.995,F.B*.10),(.115,.97,F.B*.07),(.072,.80,F.B*.045))],'hull',cap0=True,cap1=True)
                cyl(n,(0,y_+.075*F.L,-F.T*.60),(0,y_+.062*F.L,-F.T*.60),F.T*.055,'hull',12)
            AW[n]=(q*60,0,0)
if W=='kit':
    # ---- container 6 x 2.4 x 2.45 (scaled to the real one), hatch panel, coaming, plates
    for i in range(5): box(f'Box{i}',(0,0,1.225),(2.4,6,2.45),f'c{i}')
    G='Panel'; box(G,(0,3.72,.21),(18,7.4,.38),'hatch',.03); [box(G,(s*9.02,y,.12),(.12,.5,.24),'dark',.02) for s in(1,-1) for y in(1,3.7,6.4)]; [box(G,(x,.04,.06),(.7,.16,.12),'dark',.02) for x in(-6,0,6)]
    G='Coam'; box(G,(0,0,.6),(8,.16,1.2),'coam',.02); box(G,(0,.13,1.12),(8,.34,.12),'coam',.02); [loft(G,[[(x+d,.08,0),(x+d,.42,0),(x+d,.28,1.06),(x+d,.08,1.06)] for d in(-.03,.03)],'coam',cap0=True,cap1=True) for x in(-3,-1,1,3)]
    G='Plate'; box(G,(0,0,-.05),(8,8,.1),'red'); G='Strip'; box(G,(0,0,.6),(8,1,1.2),'coam',.03)
    G='Post'; box(G,(0,0,.82),(.3,.3,1.64),'coam',.02); box(G,(0,0,1.6),(.7,.5,.1),'dark',.02)
    G='Guide'; box(G,(0,0,-1.9),(.12,.12,4.5),'dark')
    # ---- tank deck pieces
    G='Pipes'; [(cyl(G,(x,-5,.75),(x,5,.75),r,c,8,caps=False)) for x,r,c in((-1.5,.22,'pipe'),(-.95,.22,'pipe'),(-.4,.16,'white'),(.05,.16,'yellow'),(.55,.22,'pipe'),(1.1,.22,'pipe'),(1.55,.1,'metal'))]; [box(G,(0,y,.28),(3.7,.16,.5),'red',.02) for y in(-4,-1.33,1.33,4)]
    G='Walk'; box(G,(0,0,2.3),(1.3,10,.08),'grate',.01); [cyl(G,(s*.62,-5,z),(s*.62,5,z),.03,'yellow',5,caps=False) for s in(1,-1) for z in(2.7,3.15)]; [cyl(G,(s*.62,y,2.3),(s*.62,y,3.15),.03,'yellow',5) for s in(1,-1) for y in(-5,-2.5,0,2.5)]; [box(G,(s*.55,y,1.15),(.14,.14,2.3),'red',.01) for s in(1,-1) for y in(-3,3)]
    G='Manifold'
    for y,c in((-2.4,'pipe'),(-1.2,'pipe'),(0,'white'),(1.2,'pipe'),(2.4,'pipe')): tube(G,-9.3,9.3,y,1.3,.26,c,10); [(cyl(G,(s*9.3,y,1.3),(s*9.5,y,1.3),.42,'metal',12),box(G,(s*7.8,y,1.3),(.5,.7,.7),'yellow',.05),cyl(G,(s*7.8,y,1.6),(s*7.8,y,2.05),.04,'metal',6),lathe(G,[(2.05,.02),(2.05,.32),(2.11,.32),(2.11,.02)],'red2',12,'Z',(s*7.8,y,0))) for s in(1,-1)]
    [box(G,(s*8.6,0,.2),(2.6,7,.4),'coam',.03) for s in(1,-1)]; [box(G,(x,0,.6),(.25,6,1.1),'red',.02) for x in(-5.5,5.5)]
    G='Hose'; cyl(G,(0,0,0),(0,0,5),.38,'white',12); box(G,(0,.4,5.2),(1,1.6,.8),'white',.05); cyl(G,(0,.6,5.4),(0,8.6,8.2),.18,'white',8); cyl(G,(0,.8,3.6),(0,3.6,6.3),.11,'metal',6); cyl(G,(0,8.6,8.2),(0,8.6,6.6),.03,'dark',4); box(G,(0,8.6,6.5),(.3,.3,.4),'yellow',.03)
    G='Vent'; cyl(G,(0,0,0),(0,0,2.2),.12,'white',8); lathe(G,[(2.1,.1),(2.15,.28),(2.4,.28),(2.5,.02)],'red2',10,'Z'); lathe(G,[(0,.62),(.5,.62),(.56,.70),(.66,.70),(.7,.02)],'grey',14,'Z',(0,1.6,0)); cyl(G,(.5,1.6,.66),(.7,1.6,.9),.05,'metal',5)
    G='Dome'; A=lin(0,pi/2,9); lathe(G,[(0,9.55),(3.0,9.55),(3.0,9.0)]+[(3.0+7.6*math.sin(a),9.0*math.cos(a)+.001) for a in A],'dome',36,'Z',sharp=30); lathe(G,[(2.9,9.5),(2.9,9.75),(3.15,9.75),(3.15,9.4)],'coam',36,'Z'); cyl(G,(0,0,10.4),(0,0,11.4),1.1,'white',14); cyl(G,(0,0,11.4),(0,0,11.55),1.3,'coam',14); [box(G,(0,9.2*math.cos(a)+.5,3.2+7.6*math.sin(a)),(.9,.7,.08),'grate') for a in lin(.05,1.30,16)]
    G='Ore'; n=16; grid(G,[[(x*6.2,y*12.4,1.5*math.exp(-((abs(y)-.5)*3.4)**2-(x*1.9)**2)+.10*math.sin(x*17+y*9)+.07*math.sin(y*41-x*7)) for x in lin(-1,1,n)] for y in lin(1,-1,2*n)],'ore',flip=True,sharp=180)
    # ---- fittings
    G='Rail'; cyl(G,(0,0,0),(0,0,1.05),.028,'white',5); [cyl(G,(0,0,z),(0,2,z),.018,'white',4,caps=False) for z in(.4,.72,1.04)]
    G='Winch'; box(G,(0,0,.12),(2.6,1.3,.24),'coam',.03); lathe(G,[(-.9,.12),(-.9,.6),(-.82,.6),(-.82,.32),(.2,.32),(.2,.6),(.28,.6),(.28,.12)],'green',14,'X',(0,0,.75)); lathe(G,[(-.8,.40),(.18,.40)],'rope',14,'X',(0,0,.75)); box(G,(.8,0,.65),(.8,.7,.8),'green',.05); cyl(G,(1.2,0,.75),(1.7,0,.75),.26,'green',12)
    G='Boll'; box(G,(0,0,.05),(.7,1.7,.1),'dark',.02); [(cyl(G,(0,y,0),(0,y,.62),.2,'dark',12),cyl(G,(0,y,.62),(0,y,.74),.27,'white',12)) for y in(-.5,.5)]
    G='ForeMast'; cyl(G,(0,0,0),(0,0,9),.26,'white',10,r2=.13); box(G,(0,.1,7.4),(1.5,.5,.1),'white',.02); box(G,(0,0,4),(.8,.8,.1),'white',.02); [cyl(G,(s*.2,-.32,0),(s*.2,-.32,7.3),.02,'white',4) for s in(1,-1)]; [cyl(G,(-.2,-.32,z),(.2,-.32,z),.015,'white',4) for z in lin(.4,7,18)]
    G='Anchor'; box(G,(0,0,-.9),(.26,.3,1.9),'dark',.05); [loft(G,[[(s*x0,-.17,z0),(s*x0,.17,z0),(s*x1,.12,z1),(s*x1,-.12,z1)] for x0,z0,x1,z1 in((.0,-2.0,.0,-1.7),(.55,-1.85,.5,-1.6),(.95,-1.1,.72,-1.15),(1.0,-.6,.95,-.62))],'dark',cap0=True,cap1=True) for s in(1,-1)]; lathe(G,[(-.05,.14),(.05,.14),(.05,.22),(-.05,.22),(-.05,.14)],'dark',10,'Y',(0,0,.2))
    G='Hawse'; lathe(G,[(-.1,.75),(.12,.75),(.16,.55),(-.1,.4)],'dark',16,'X')
    G='Boat'; R=[]
    for y,w_,b,t in((-3.4,.7,.3,1.7),(-3,1.15,0,2.2),(-1,1.3,-.1,2.6),(1.6,1.2,0,2.4),(2.9,.7,.3,1.8),(3.5,.12,.8,1.2)): R.append([(-w_,y,(b+t)/2),(-w_*.6,y,b),(w_*.6,y,b),(w_,y,(b+t)/2),(w_*.7,y,t),(-w_*.7,y,t)])
    loft(G,R,'orange',cap0=True,cap1=True,sharp=30); box(G,(0,-2.2,2.75),(1.2,1.1,.55),'orange',.08); box(G,(0,-1.63,2.8),(.9,.04,.3),'black')
    G='Ramp'; [box(G,(s*1.0,0,-.12),(.2,9,.24),'white',.02) for s in(1,-1)]; [box(G,(0,y,-.12),(2,.18,.18),'white') for y in(-4,-1.5,1,3.5)]
    G='Prop'
    for k in range(5):
        a0=k*2*pi/5; Rr=[]
        for r,c,p in((.16,.22,62),(.45,.42,40),(.75,.44,28),(.95,.24,22),(1.0,.06,20)):
            b=math.radians(p); f=[(c*u*math.cos(b),c*u*math.sin(b)+t,r) for u,t in((-1,0),(0,.035*(1.2-r)),(1,0),(0,-.035*(1.2-r)))]; Rr.append([(x*math.cos(a0)-z*math.sin(a0),y,x*math.sin(a0)+z*math.cos(a0)) for x,y,z in f])
        loft(G,Rr,'bronze',cap0=True,cap1=True,sharp=60)
    lathe(G,[(-.28,.01),(-.24,.12),(.1,.18),(.25,.16),(.25,.01)],'bronze',12,'Y')
    G='Rudder'; loft(G,[[(0,.25,z),(.11,.1,z),(.02,-.75,z),(-.02,-.75,z),(-.11,.1,z)] for z in(-1,0)],'redhull',cap0=True,cap1=True,sharp=50); cyl(G,(0,0,-.05),(0,0,.35),.07,'redhull',8)
    for c in'RGW': G='Lamp'+c; box(G,(0,0,0),(.4,.4,.4),'lamp'+c,.05); 
    G='LampBox'; box(G,(0,0,0),(.5,.9,.7),'black',.02)
    G='Flood'; box(G,(0,0,0),(.6,.3,.3),'dark',.02); box(G,(0,.16,-.02),(.5,.04,.22),'lamp')
    # ---- crane: base, slewing house, jib 15 m, hook, rope
    G='CraneBase'; cyl(G,(0,0,0),(0,0,3.8),.82,'yellow',18); cyl(G,(0,0,3.7),(0,0,4),1.1,'dark',18); [box(G,(.84*math.cos(a),.84*math.sin(a),.25),(.3,.3,.5),'yellow',.02,rot=('Z',math.degrees(a))) for a in lin(0,2*pi,7)[:-1]]; [cyl(G,(-.2+.4*k,-1.0,0),(-.2+.4*k,-1.0,3.8),.025,'white',5) for k in(0,1)]; [cyl(G,(-.2,-1,z),(.2,-1,z),.02,'white',5) for z in lin(.3,3.6,11)]
    G='CraneTop'; box(G,(0,-.5,1.1),(1.7,2.8,2.0),'yellow',.08); box(G,(0,-2.1,.9),(1.9,.8,1.5),'dark',.06); box(G,(1.3,.5,1.0),(.95,1.3,1.7),'white',.06); box(G,(1.3,1.17,1.15),(.8,.04,1.1),'black'); box(G,(1.79,.6,1.25),(.04,.9,.8),'black'); [box(G,(s*.55,1.0,.8),(.14,.7,1.0),'yellow',.03) for s in(1,-1)]; [cyl(G,(s*.6,-.9,2),(s*.25,-.7,4.6),.1,'yellow',8) for s in(1,-1)]; cyl(G,(-.4,-.7,4.6),(.4,-.7,4.6),.16,'dark',10)
    G='Jib'; [cyl(G,(s*.5,0,0),(s*.16,15,0),.085,'yellow',7) for s in(1,-1)]; cyl(G,(0,0,.1),(0,7,.9),.08,'yellow',6); cyl(G,(0,7,.9),(0,15,.05),.08,'yellow',6); z_=lambda y:.1+.8*y/7 if y<7 else .9-.85*(y-7)/8
    for y in lin(1,14,12): k=.5-.34*y/15; [cyl(G,(s*k,y,0),(0,y+.4,z_(y+.4)),.035,'yellow',5) for s in(1,-1)]; cyl(G,(-k,y,0),(k,y+.5,0),.035,'yellow',5)
    lathe(G,[(-.12,.02),(-.12,.3),(.12,.3),(.12,.02)],'dark',14,'X',(0,15,0)); cyl(G,(-.55,0,0),(.55,0,0),.13,'dark',10); box(G,(0,14.2,-.2),(.4,.2,.14),'lamp')
    G='Hook'; box(G,(0,0,.25),(.42,.3,.7),'yellow',.05); cyl(G,(-.24,0,.35),(.24,0,.35),.24,'dark',12); H_=[(.0+.2*math.cos(a),-.33+.2*math.sin(a)) for a in lin(math.radians(90),math.radians(-170),9)]; [cyl(G,(a[0],0,a[1]),(b[0],0,b[1]),.05,'red2',6) for a,b in zip(H_,H_[1:])]
    G='Rope'; [cyl(G,(x,0,0),(x,0,-1),.022,'dark',4,caps=False) for x in(-.1,.1)]
    G='Spread'; box(G,(0,0,.12),(1.9,5.3,.16),'yellow',.03); box(G,(0,0,.3),(.6,1.4,.3),'dark',.03)
    # ---- accommodation of the big ships. Local z=0 is the main deck; roof at 10.4 carries the wheelhouse.
    G='House'; TW=[(8.5,-5.5),(8.5,5.5),(-8.5,5.5),(-8.5,-5.5)]; box(G,(0,0,5.2),(17,11,10.4),'white',.06,open_=('-z',)); box(G,(0,0,10.38),(17.3,11.3,.12),'coam',.02)
    for f in range(4):
        z=1.55+2.55*f; [box(G,(x,s*5.52,z),(.75,.1,.85),'win',.02) for x in lin(-7.2,7.2,8) for s in(1,-1) if not(s<0 and abs(x)<4)]; [box(G,(s*8.52,y,z),(.1,.75,.85),'win',.02) for y in(-4,-1.3,1.3,4) for s in(1,-1)]; f and box(G,(0,0,2.6*f),(17.24,11.24,.1),'coam',.02)
    [(box(G,(s*8.55,-2.7,1.05),(.1,.95,1.8),'door',.02),box(G,(s*8.6,-2.7,2.3),(.2,.4,.16),'lamp',.02)) for s in(1,-1)]
    box(G,(0,-8.2,4.2),(8.4,5.6,8.4),'white',.06,open_=('-z',)); [box(G,(s*4.22,-8.2,z),(.08,3.2,1.2),'dark',.02) for s in(1,-1) for z in(3,6)]; loft(G,[[(s*a,y,z) for s,y in((1,-10.6),(1,-6.3+k),(-1,-6.3+k),(-1,-10.6))] for z,a,k in((8.3,2.3,0),(13.2,2.0,-.8))],'funnel',cap1=True,sharp=30); loft(G,[[(s*a,y,z) for s,y in((1,-10.63),(1,-7.05),(-1,-7.05),(-1,-10.63))] for z,a in((13.2,2.06),(13.7,2.06))],'black',cap0=True,cap1=True); [cyl(G,(x,y,13.6),(x,y,14.6),r,'dark',10) for x,y,r in((-.9,-9.4,.4),(.5,-9.6,.5),(0,-8,.3))]
    for s in(1,-1): box(G,(s*8.65,2.5,12.72),(5.5,3.0,.14),'coam',.02); box(G,(s*8.65,4.0,13.25),(5.5,.08,1.0),'white',.02); box(G,(s*11.4,2.5,13.25),(.08,3.0,1.0),'white',.02); [cyl(G,(s*x,1.05,12.7),(s*x,1.05,13.75),.03,'white',5) for x in(6.0,8.2,10.4,11.3)]; [cyl(G,(s*5.95,1.05,z),(s*11.4,1.05,z),.02,'white',4) for z in(13.1,13.75)]; cyl(G,(s*8.3,2.5,10.2),(s*10.9,2.5,12.65),.14,'white',8); box(G,(s*8.2,2.5,11.5),(.25,2.4,2.4),'white',.02)
    [cyl(G,(-3.2+.4*k,-5.68,0),(-3.2+.4*k,-5.68,11.3),.025,'white',5) for k in(0,1)] if 0 else None; X_=6.6; [cyl(G,(X_-.2+.4*k,-5.70,0),(X_-.2+.4*k,-5.70,11.2),.025,'yellow',5) for k in(0,1)]; [cyl(G,(X_-.2,-5.7,z),(X_+.2,-5.7,z),.018,'yellow',4) for z in lin(.3,11,28)]
    # ---- wheelhouse: two walkable floors, 9 x 8.4. Lower: mess, galley, bunks. Upper: bridge.
    G='Wheel'; F1,D1,D2=.12,2.55,5.0; LO=[(4.5,-4.2),(4.5,4.2),(-4.5,4.2),(-4.5,-4.2)]; UPR=[(4.5,-2.6),(4.5,4.2),(-4.5,4.2),(-4.5,-2.6)]; STH=(-4.3,-3.0,-2.35,.10)
    po=lambda u:(u-.35,u+.35,1.05,1.7,'win'); H1={0:[po(1.6),po(4.2),po(6.8)],1:[po(1.8),po(4.5),po(7.2)],2:[po(1.6),po(6.8)],3:[(5.6,6.65,F1,F1+1.75,'door')]}      # rear door at x=+1.1..2.15
    walls(G,LO,0,D1-.15,0,.16,H1,'white','panel'); slab(G,inset(LO,.05),F1,.12,top='lino',bot=None); slab(G,LO,D1,.15,STH,'coam','ceil'); walls(G,LO,D1-.15,D1,0,.14,{},'white',None)
    n=6; fw=[(.25+(8.5+.15)/n*i,.25+(8.5+.15)/n*(i+1)-.15,.85,1.85,'win') for i in range(n)]; H2={0:[(3.6,4.65,0,1.8,'door'),(1.2,2.7,.95,1.8,'win'),(5.1,6.5,.85,1.85,'win')],1:fw,2:[(2.15,3.2,0,1.8,'door'),(4.1,5.6,.95,1.8,'win'),(.3,1.7,.85,1.85,'win')],3:[(1.0,2.6,.95,1.8,'win'),(6.4,8.0,.95,1.8,'win')]}
    walls(G,UPR,D1,D2-.15,0,.14,H2,'white','panel'); slab(G,UPR,D2,.15,None,'coam','ceil'); walls(G,UPR,D2-.15,D2,0,.14,{},'white',None); box(G,(0,4.35,D2-.02),(9.3,.5,.1),'coam',.02)
    for s in(1,-1):                                                                 # short wings with rails fore and aft
        box(G,(s*5.2,1.5,D1-.07),(1.4,3.0,.14),'coam',.02); bxc(G,'deck',s*4.4,s*5.9,0,3.0,D1-.14,D1); [rail(G,[(s*4.52,y,D1),(s*5.9,y,D1)],1.0,.7) for y in(.03,2.97)]; box(G,(s*4.62,.65,D1+.9),(.08,.95,1.75),'door',.02)
        rail(G,[(s*4.42,-2.6,D1),(s*4.42,-4.12,D1)],1.0,.8)
    rail(G,[(-4.42,-4.12,D1),(4.42,-4.12,D1)],1.0,1.5); box(G,(2.75,-4.27,F1+.9),(1.0,.08,1.75),'door',.02); col(G,'sill',[(x,y,z) for x in(1.1,2.15) for y,z in((-4.0,F1),(-4.9,0),(-4.0,0))]); grid(G,[[(x,-4.0,F1) for x in(1.1,2.15)],[(x,-4.9,0.005) for x in(1.1,2.15)]],'tread',flip=True)
    stairs(G,-4.25,-3.1,-3.55,F1,.05,D1); rail(G,[(-3.0,.10,D1),(-3.0,-2.35,D1)],1.0,.8); rail(G,[(-4.3,.12,D1),(-3.0,.12,D1)],1.0,.7) if 0 else None
    # lower floor
    box(G,(1.2,1.0,F1+.72),(1.0,2.2,.06),'cream',.01); cyl(G,(1.2,1.0,F1),(1.2,1.0,F1+.7),.07,'metal',8); bxc(G,'table',.7,1.7,-.1,2.1,F1,F1+.75); [(box(G,(1.2+q,1.0,F1+.36),(.34,2.2,.10),'seat',.02),[box(G,(1.2+q,y,F1+.16),(.3,.06,.32),'metal') for y in(.1,1.9)]) for q in(-.85,.85)]
    box(G,(-.6,3.75,F1+.45),(2.6,.55,.9),'cream',.02); box(G,(-.6,3.75,F1+.92),(2.64,.6,.05),'metal',.01); box(G,(-.6,3.85,F1+1.95),(2.6,.34,.5),'cream',.02); bxc(G,'galley',-1.9,.7,3.45,4.04,F1,F1+.95); [cyl(G,(-1.3+k,3.72,F1+.94),(-1.3+k,3.72,F1+.96),.13,'black',12) for k in(0,.35)]
    for y in(-2.3,.0,2.3): [(box(G,(3.86,y,F1+z),(.9,2.0,.14),'bunk',.03),box(G,(3.86,y+.8,F1+z+.11),(.6,.32,.1),'cream',.03)) for z in(.4,1.35)]; bxc(G,'bunk',3.4,4.34,y-1.0,y+1.0,F1,F1+1.5); [box(G,(3.42,y+q,F1+.95),(.05,.05,1.9),'metal') for q in(-1,1)]
    [box(G,(x,y,D1-.18),(.9,.18,.06),'lamp',.01) for x,y in((1.2,1.0),(1.2,-2.4),(-2.0,1.6))]; box(G,(-2.3,1.2,F1+.9),(.7,.6,1.8),'metal',.03); bxc(G,'locker',-2.65,-1.95,.9,1.5,F1,F1+1.8)
    # bridge
    box(G,(0,3.35,D1+.42),(5.6,.6,.84),'panel',.03); box(G,(0,3.28,D1+.87),(5.7,.75,.06),'dark',.01,rot=('X',10)); bxc(G,'helm',-2.85,2.85,2.95,3.7,D1,D1+.92); [box(G,(-2.2+.88*i,3.42,D1+1.02),(.66,.05,.42),'screen',.01,rot=('X',-22)) for i in range(6)]
    for x in(-1.1,1.1): cyl(G,(x,2.2,D1),(x,2.2,D1+.42),.07,'dark',10); box(G,(x,2.2,D1+.46),(.55,.52,.10),'seat',.03); box(G,(x,1.94,D1+.82),(.52,.10,.68),'seat',.03,rot=('X',8)); bxc(G,'chair',x-.27,x+.27,1.92,2.46,D1,D1+.5)
    cyl(G,(0,2.85,D1),(0,2.85,D1+.8),.06,'metal',8); lathe(G,[(2.76,.24),(2.73,.21),(2.70,.24),(2.73,.27),(2.76,.24)],'dark',18,'Y',(0,0,D1+.9)); [cyl(G,(0,2.73,D1+.9),(.24*math.cos(k*2.09+.5),2.73,D1+.9+.24*math.sin(k*2.09+.5)),.014,'metal',6) for k in range(3)]
    box(G,(2.4,-1.5,D1+.46),(1.9,1.1,.92),'cream',.02); box(G,(2.4,-1.5,D1+.935),(1.7,.95,.02),'chart'); bxc(G,'chart',1.45,3.35,-2.05,-.95,D1,D1+.93); box(G,(-.6,-2.2,D1+.8),(1.6,.45,1.6),'panel',.03); [box(G,(-1.0+.8*k,-1.965,D1+1.05),(.6,.03,.5),'screen') for k in(0,1)]; bxc(G,'rack',-1.4,.2,-2.45,-1.97,D1,D1+1.6); [box(G,(x,y,D2-.18),(.9,.16,.05),'lamp',.01) for x in(-1.8,1.8) for y in(-.8,2)]
    # roof: mast with radar, satellite dome, horn
    cyl(G,(0,-.6,D2),(0,-.6,D2+4.6),.2,'white',10,r2=.1); box(G,(0,.1,D2+2.2),(.9,1.6,.1),'white',.02); [cyl(G,(-1.6,-.6,z),(1.6,-.6,z),.045,'white',6) for z in(D2+3.4,)]; [cyl(G,(s*1.5,-.6,D2+3.4),(s*1.5,-.6,D2+4.8),.02,'white',4) for s in(1,-1)]; cyl(G,(0,.5,D2+2.25),(0,.5,D2+2.55),.14,'dark',10); cyl(G,(2.9,-1.2,D2),(2.9,-1.2,D2+.7),.2,'white',10); lathe(G,[(D2+.7+.6-.6*math.cos(k*pi/7),max(.002,.6*math.sin(k*pi/7))) for k in range(8)],'white',16,'Z',(2.9,-1.2,0)); cyl(G,(-.5,.1,D2+1.2),(-.5,.9,D2+1.2),.07,'yellow',10,r2=.22); cyl(G,(-.5,.15,D2),(-.5,.15,D2+1.2),.05,'white',6)
    G='Radar'; box(G,(0,0,.15),(2.4,.24,.26),'white',.04); cyl(G,(0,0,-.05),(0,0,.08),.13,'dark',10)
    G='FunnelS'; loft(G,[[(s*a,y,z) for s,y in((1,-1.1),(1,1.1),(-1,1.1),(-1,-1.1))] for z,a in((0,1.0),(3.6,.9))],'funnel',cap1=True,sharp=30); box(G,(0,0,3.75),(1.9,2.3,.4),'black',.03); [cyl(G,(x,0,3.8),(x,0,4.6),.18,'dark',8) for x in(-.4,.4)]
    json.dump(COL,open(H+'/col_kit.json','w'))
    k=0; 
    for g in OBJ:
        if g=='WheelGlass': AW[g]=AW['Wheel']
        else: AW[g]=(40*(k%8),40*(k//8),0); k+=1
json.dump({k:list(v) for k,v in AW.items()},open(f'{H}/away_{W}.json','w'))
if MODE=='quick':
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]; len(l)>1 and bpy.ops.object.join(); l[0].name=g
    print('KITQ',{o.name:sum(len(p.vertices)-2 for p in o.data.polygons) for o in bpy.data.objects}); bpy.ops.wm.save_as_mainfile(filepath=f'{H}/quick_{W}.blend')
else: finish(W,4096,H,samples=6,ao=1.6 if W=='kit' else 2.5,soft=2,bevel=.025 if W=='kit' else .05,away=AW,island=.001,scale=({n:1.7 for n in('Wheel','Box0','Box1','Box2','Box3','Box4')}|{'House':.8,'Dome':.7,'Ore':.6,'Plate':.7}) if W=='kit' else None)
