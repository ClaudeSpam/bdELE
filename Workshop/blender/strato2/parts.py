from tools import *
sc_=math.sin; cc=math.cos
def blades(n,at,ax,r0,r1,num,c0,c1,p0,p1,m,c,th_=.05,seg=7):
    """twisted blades, one mesh; p: pitch in degrees at root and tip, c: chord"""
    bm=bmesh.new(); q={'x':Matrix(((0,0,1),(1,0,0),(0,1,0))),'z':Matrix.Identity(3)}[ax]; at=Vector(at)
    for b in range(num):
        ro=Matrix.Rotation(b*2*math.pi/num,3,'Z'); prev=None
        for i in range(seg+1):
            t=i/seg; r=r0+(r1-r0)*t; ch=c0+(c1-c0)*t; p=math.radians(p0+(p1-p0)*t); w=th_*(1-.6*t); sweep=.22*ch*t*t; u=Vector((0,cc(p),sc_(p))); nrm=Vector((0,-sc_(p),cc(p))); base=Vector((r,-sweep,0))
            ring=[bm.verts.new(at+q@(ro@(base+u*(ch*a)+nrm*(w*h)))) for a,h in((-.5,0),(-.2,1),(.15,.8),(.5,0),(.15,-.5),(-.2,-.6))]
            if prev: [bm.faces.new((prev[k],prev[(k+1)%6],ring[(k+1)%6],ring[k])) for k in range(6)]
            else: bm.faces.new(ring[::-1])
            prev=ring
        bm.faces.new(prev)
    return done(bm,n,m,c,35)
def fans():
    for x,y in FANS:
        for s in(-1,1):
            z=wz(y); h=th(y); zt=z+h*.40; zb=z-h*.42; at=(x,s*y,0); C='Lift fans'
            turn('Duct',[(zb-.12,FR+.38),(zb+.12,FR+.02),(zb+.5,FR-.1),(z,FR-.12),(zt-.5,FR-.1),(zt-.05,FR+.12),(zt+.13,FR+.40),(zt+.08,FR+.72),(zt-.22,FR+1.35),(zt-.75,FR+2.1),(zt-1.1,FR+2.1),(zt-1.1,FR+.4),(zb+.2,FR+.35),(zb-.12,FR+.38)],at,'z',G2,C,96)
            turn('Hub',[(z-1.05,.05),(z-1.0,.7),(z-.6,1.15),(z+.35,1.15),(z+.75,.85),(z+1.0,.35),(z+1.05,.03)],at,'z',S,C,48)
            blades('Fan rotor',(x,s*y,z+.15),'z',1.1,FR-.2,20,.95,1.25,48,20,BS,C,.07); blades('Fan stator',(x,s*y,z-.62),'z',1.05,FR-.05,11,.62,.5,88,88,G2,C,.06)
            for i in range(11):   # shutters over the fan, standing open
                yy=-FR+.5+i*(2*FR-1)/10; L=math.sqrt(max(.1,(FR-.1)**2-yy*yy)); tf=Matrix.Translation((x,s*y+yy,zt-.12))@Matrix.Rotation(math.radians(76*s),4,'X'); box('Shutter',-L,L,-.47,.47,-.025,.025,G2,'Moving',.012,tf)
            for yy in(-2.4,2.4): L=math.sqrt(FR**2-yy*yy); box('Shutter beam',x-L,x+L,s*y+yy-.07,s*y+yy+.07,zt-.75,zt-.6,S,C)
            for i in range(9):    # vanes below steer the jet
                xx=-FR+.8+i*(2*FR-1.6)/8; L=math.sqrt((FR-.15)**2-xx*xx); tf=Matrix.Translation((x+xx,s*y,zb+.1))@Matrix.Rotation(math.radians(82),4,'Y'); box('Vane',-.4,.4,-L,L,-.03,.03,S,'Moving',.012,tf)
def engines():
    C='Engines'
    for s in(-1,1):
        for y in(12.6,16.6):
            for z in(6.35,11.05):
                a=(0,s*y,z); X0=74.6 if y<14 else 76.0; X1=X0+21.5
                turn('Nacelle',[(X0,1.56),(X0-.18,1.70),(X0-.05,1.83),(X0+.8,1.98),(X0+4,2.10),(X0+10,2.08),(X0+16,1.90),(X0+19.6,1.66),(X0+19.65,1.52),(X0+17,1.55),(X0+15,1.2),(X0+2.6,1.5),(X0+1,1.50),(X0,1.56)],a,'x',G,C,56,40)
                turn('Fan face',[(X0+1.75,.02),(X0+1.95,.16),(X0+2.5,.44),(X0+2.9,.5),(X0+2.95,.05)],a,'x',W,C,32); blades('Engine fan',(X0+2.75,s*y,z),'x',.45,1.47,22,.36,.5,60,32,BS,C,.03,5); turn('Back plate',[(X0+3.3,1.5),(X0+3.35,1.5)],a,'x',D,C,32)
                turn('Core',[(X0+15,1.35),(X0+17.6,1.2),(X0+18.6,.95),(X0+20.2,.12),(X0+20.25,.02)],a,'x',D,C,32)
                for i in range(18):   # nozzle leaves
                    q=i*math.pi/9; w=.27; v=[]
                    for xx,r,ww in((X0+19.3,1.60,w),(X0+21.6,1.27,w*.80)):
                        for rr in(r,r-.07):
                            for d in(-ww,ww): v.append(Vector((xx,s*y+rr*cc(q)-d*sc_(q),z+rr*sc_(q)+d*cc(q))))
                    mesh('Nozzle leaf',v,[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)],D if i%2 else S,'Moving')
                turn('Nozzle ring',[(X0+19.2,1.62),(X0+19.2,1.72),(X0+19.75,1.70),(X0+19.75,1.60),(X0+19.2,1.62)],a,'x',S,C,56)
            X0=74.6 if y<14 else 76
            for z0,z1 in((7.6,9.9),):  # one pylon through the wing carries the pair
                R_=[[Vector((X0+a0+(b0-a0)*(t if k==0 else 1-t),s*y+(1 if k==0 else -1)*.42*foil(t),z)) for k in(0,1) for t in [(1-cc(math.pi*i/10))/2 for i in range(11)]] for z,a0,b0 in((8.2,2.2,18.5),(9.4,2.2,18.5))]; rings('Pylon',R_,G,C,30)
def wheel(x,y,r,w,c='Gear'):
    turn('Tyre',[(-w/2,r*.60),(-w/2-.01,r*.80),(-w/2+.05,r*.95),(-w/2+.14,r),(-.09,r),(-.07,r*.975),(-.03,r*.975),(-.01,r),(.01,r),(.03,r*.975),(.07,r*.975),(.09,r),(w/2-.14,r),(w/2-.05,r*.95),(w/2+.01,r*.80),(w/2,r*.60),(-w/2,r*.60)],(x,y,r),'y',R,c,36)
    turn('Rim',[(-w/2+.02,r*.61),(-w/2+.10,r*.52),(-w/2+.16,r*.24),(-w/2+.02,r*.2),(-w/2+.02,.02),(w/2-.02,.02),(w/2-.02,r*.2),(w/2-.16,r*.24),(w/2-.10,r*.52),(w/2-.02,r*.61)],(x,y,r),'y',S,c,24)
def gear():
    C='Gear'; r=.72
    for s in(-1,1):
        for b in range(5):
            xs=[40.6+b*7.1+i*1.62 for i in range(4)]; xm=sum(xs)/4; yc=s*8.8
            for x in xs:
                [wheel(x,yc+d,r,.60) for d in(-.72,.72)]; rod('Axle',(x,yc-1.0,r),(x,yc+1.0,r),.12,S,C); turn('Brake',[(-.32,.36),(.32,.36)],(x,yc,r),'y',D,C,20)
            box('Bogie beam',xs[0]-.35,xs[-1]+.35,yc-.2,yc+.2,.55,1.0,G2,C,.06); rod('Strut outer',(xm,yc,2.2),(xm,yc,4.8),.36,G2,C,24); rod('Strut piston',(xm,yc,.9),(xm,yc,2.4),.25,BS,C,24); rod('Collar',(xm,yc,2.12),(xm,yc,2.34),.42,S,C,24)
            for d in(-1,1): rod('Drag brace',(xm+d*2.0,yc,4.6),(xm+d*.25,yc,2.6),.11,S,C); rod('Bogie trim jack',(xm+d*1.7,yc,1.0),(xm+d*.3,yc,2.25),.08,BS,C)
            for zz in(1.45,): [rod('Torque link',(xm+.32,yc+d,1.02),(xm+.62,yc+d*.4,1.6),.05,S,C) for d in(-.2,.2)]; [rod('Torque link',(xm+.62,yc+d*.4,1.6),(xm+.32,yc+d,2.2),.05,S,C) for d in(-.2,.2)]
            [rod('Brake pipe',(xm-.3,yc+d,2.2),(xs[0],yc+d*2,1.1),.025,R,C,8) for d in(-.12,.12)]
            for d in(-1,1): X0,X1=xm-3.45,xm+3.45; box('Gear door',X0,X1,-.04,.04,-1.15,0,G2,'Moving',.02,Matrix.Translation((0,yc+d*1.62,1.72))@Matrix.Rotation(math.radians(14*d),4,'X')); [rod('Door link',(xm+q,yc+d*1.7,1.35),(xm+q,yc+d*.9,2.4),.04,S,C,8) for q in(-2.4,2.4)]
    for s in(-1,1):
        yc=s*1.6; xs=[12.2+i*1.62 for i in range(4)]; xm=sum(xs)/4+.3
        for x in xs: [wheel(x,yc+d,r,.56) for d in(-.6,.6)]; rod('Axle',(x,yc-.85,r),(x,yc+.85,r),.11,S,C)
        box('Bogie beam',xs[0]-.3,xs[-1]+.3,yc-.17,yc+.17,.56,.96,G2,C,.05); rod('Strut outer',(xm,yc,2.0),(xm,yc,4.2),.32,G2,C,24); rod('Strut piston',(xm,yc,.9),(xm,yc,2.2),.22,BS,C,24); rod('Drag brace',(xm+2.2,yc,4.1),(xm+.2,yc,2.3),.1,S,C); rod('Steering jack',(xm-.3,yc-.35*s,1.9),(xm-.3,yc+.35*s,1.9),.09,BS,C)
        box('Gear door',11.1,18.7,-.04,.04,-1.25,0,G2,'Moving',.02,Matrix.Translation((0,s*2.95,2.45))@Matrix.Rotation(math.radians(10*s),4,'X')); [rod('Taxi light',(12.0,yc+d,1.75),(11.86,yc+d,1.73),.13,LA,C) for d in(-.22,.22)]
def ramp():
    C='Ramp'; a=math.atan2(2.92,13.6); T=Matrix.Translation((84.7,0,2.98))@Matrix.Rotation(a,4,'Y')
    box('Ramp',0,11.2,-6.75,6.75,-.42,0,F,'Moving',.03,T); box('Ramp toe',11.25,13.9,-6.75,6.75,-.24,0,F,'Moving',.03,T)
    for i in range(24): box('Tread',.4+i*.56,.5+i*.56,-6.3,6.3,0,.035,S,'Moving',0,T)
    for y in(-6.68,6.68): box('Ramp kerb',0,13.8,y-.07,y+.07,0,.22,O,'Moving',0,T)
    for y in(-6.2,-3,0,3,6.2): box('Ramp rib',.2,11,y-.08,y+.08,-.62,-.42,G2,'Moving',0,T)
    for s in(-1,1): p=T@Vector((6.4,s*6.55,.1)); rod('Ramp jack',(85.6,s*6.72,8.6),((85.6+p.x)/2,s*6.66,(8.6+p.z)/2),.16,G2,C,20); rod('Ramp jack rod',((85.6+p.x)/2,s*6.66,(8.6+p.z)/2),p,.10,BS,C,20); rod('Ramp hinge',(84.6,s*.4,2.72),(84.6,s*6.7,2.72),.17,S,C,20)
    # upper door, swung up into the tail
    U=Matrix.Translation((85.2,0,9.35))@Matrix.Rotation(math.radians(-1.5),4,'Y'); box('Upper door',0,12.2,-6.5,6.5,-.16,0,G2,'Moving',.03,U); [box('Upper door rib',.4+i*1.9,.52+i*1.9,-6.4,6.4,-.34,-.16,I,'Moving',0,U) for i in range(7)]
    for s in(-1,1): [rod('Ramp lamp',(85.2+i*3,s*6.86,8.3),(85.2+i*3,s*6.76,8.3),.13,LA,C,16) for i in range(3)]
def turret(x,z,up):
    C='Defence'; at=(x,0,0); q=1 if up else -1; Z=lambda h:z+q*h
    turn('Turret ring',sorted([(Z(-.25),1.35),(Z(.10),1.35),(Z(.16),1.25)]),at,'z',S,C,40); P=[(Z(.16),1.12),(Z(.62),1.08),(Z(.88),.82),(Z(.98),.45),(Z(1.0),.02)]; turn('Turret dome',P if up else P[::-1],at,'z',G2,'Moving',40)
    for y in(-.34,.34): rod('Gun barrel',(x-.7,y,Z(.55)),(x-3.1,y,Z(.72)),.075,D,'Moving',14); rod('Gun sleeve',(x-.7,y,Z(.55)),(x-1.75,y,Z(.625)),.13,S,'Moving',16); rod('Muzzle',(x-3.0,y,Z(.713)),(x-3.3,y,Z(.734)),.11,D,'Moving',14)
    box('Sight',x-1.15,x-.6,-.16,.16,*sorted((Z(.62),Z(.90))),D,'Moving',.03)
def outside():
    C='Fittings'
    turret(29,top(29)-.06,True); turret(79,top(79)-.06,True); turret(25,bot(25)+.02,False); turret(81.5,bot(81.5)+.02,False)
    for s in(-1,1):
        for x in(24,27.2): box('Interceptor cell block',x,x+2.7,s*4.6-1.1,s*4.6+1.1,top(x)-1.3,top(x)-.55,G2,C); [box('Interceptor hatch',x+.12+i*.86,x+.86+i*.86,s*4.6-1.0+j*1.02,s*4.6-.06+j*1.02,-.03,.03,G2,'Moving',.02,Matrix.Translation((0,0,skinpt(x+1.3,math.acos(min(1,(4.6/wid(x))**(1/EX)))).z+.03))) for i in range(3) for j in range(2)]
        rod('Nav lamp',(83.6,s*49.6,wz(50)),(84.6,s*49.75,wz(50)),.14,GRN if s>0 else RED,C); turn('Decoy tube',[(0,.24),(1.6,.24),(1.6,.17),(.1,.17),(0,.24)],(102.6,s*3.6,10.45),'x',S,C,24); box('Jammer blister',99.5,102.4,s*4.3-.35,s*4.3+.35,10.9,11.5,G2,C,.2)
        for y,L in((24.7,1),(33.2,.85),(42.5,.6)): x=te(y); z=wz(y)-th(y)*.12; turn('Flap track fairing',[(-4.6*L,.03),(-3.6*L,.3*L),(-1.6*L,.42*L),(.4*L,.33*L),(1.8*L,.03)],(x,s*y,z-.32*L),'x',G,C,20)
        for x in(5.0,5.35): rod('Air data probe',(x,s*(half(x,5.0,0)),5.0),(x-.35,s*(half(x,5.0,0)+.22),5.0),.03,S,C,8)
        for i in range(5): box('Boarding step',8.35,9.3,s*(half(8.8,4.7,0)+.15+i*.42)-.2,s*(half(8.8,4.7,0)+.15+i*.42)+.2,4.55-i*.95,4.63-i*.95,S,C)
        for x in(8.3,9.35): rod('Stair rail',(x,s*half(8.8,4.7,0),4.6),(x,s*(half(8.8,4.7,0)+1.95),.5),.045,S,C,8)
    turn('Sensor ball',[(-.55,.02),(-.5,.26),(-.3,.48),(0,.56),(.25,.52),(.42,.38)],(7.3,0,bot(7.3)-.05),'z',G2,'Moving',32); rod('Sensor window',(7.0,0,bot(7.3)-.22),(6.72,0,bot(7.3)-.27),.24,GL,'Moving',24)
    box('Refuelling port',21.4,23.0,-.5,.5,top(22)-.12,top(22)+.05,G2,C,.04); turn('Refuelling throat',[(top(22)+.0,.30),(top(22)+.09,.30),(top(22)+.09,.2),(top(22)-.02,.2)],(22.1,0,0),'z',S,C,28)
    for x,h in((14,1.1),(46,1.4),(62,1.0)): v=[(x,y,top(x)-.06+z) for x,y,z in((x,.06,0),(x+1.1,.04,0),(x+1.2,.02,h),(x+.65,.02,h),(x,-.06,0),(x+1.1,-.04,0),(x+1.2,-.02,h),(x+.65,-.02,h))]; mesh('Blade aerial',v,[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)],G2,C)
    turn('Satellite dome',[(top(38)-.2,1.9),(top(38)+.35,1.75),(top(38)+.75,1.2),(top(38)+.95,.5),(top(38)+.98,.02)],(38,0,0),'z',W,C,40); rod('Beacon',(55,0,top(55)-.05),(55,0,top(55)+.28),.16,RED,C); rod('Beacon',(20.6,0,bot(20.6)+.05),(20.6,0,bot(20.6)-.22),.16,RED,C)
def build(): fans(); engines(); gear(); ramp(); outside()
