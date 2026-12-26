from tools import *
import random
B=lambda n,*a,**k:box(n,*a,**k)
def chair(x,y,z,m=SE,c='Rooms',s=1,back=1):
    """back=1: faces the nose"""
    b=back; B('Seat pan',x-.27*s,x+.27*s,y-.26*s,y+.26*s,z+.28*s,z+.40*s,m,c,.04); T=Matrix.Translation((x+b*.27*s,y,z+.36*s))@Matrix.Rotation(math.radians(9*b),4,'Y'); B('Seat back',-.06*s,.06*s,-.25*s,.25*s,0,.62*s,m,c,.04,T); B('Head rest',-.05*s,.05*s,-.15*s,.15*s,.64*s,.82*s,m,c,.04,T); [B('Arm rest',x-.22*s,x+.2*s,y+d*.29*s-.03,y+d*.29*s+.03,z+.5*s,z+.55*s,I2,c,.01) for d in(-1,1)]; B('Seat foot',x-.12*s,x+.12*s,y-.12*s,y+.12*s,z,z+.28*s,S,c)
def screen(c,at,w,h,tilt=0,turn_=0,m=SC):
    T=Matrix.Translation(at)@Matrix.Rotation(turn_,4,'Z')@Matrix.Rotation(tilt,4,'Y'); B('Screen frame',-.03,.03,-w/2-.03,w/2+.03,-h/2-.03,h/2+.03,D,c,.01,T); B('Screen',.03,.036,-w/2,w/2,-h/2,h/2,m,c,0,T)
def deck(n,z,x0,x1,c='Rooms'):
    X=[x0+(x1-x0)*i/14 for i in range(15)]; e=[(x,half(x,z,.42)) for x in X]; r=[(x,-w) for x,w in e]+[(x,w) for x,w in e[::-1]]; m=len(r); return mesh(n,[(x,y,z) for x,y in r]+[(x,y,z-.14) for x,y in r],[tuple(range(m)),tuple(range(m,2*m))]+[(i,(i+1)%m,m+(i+1)%m,m+i) for i in range(m)],F,c)
def cockpit():
    c='Cockpit'; z=4.72; deck('Deck 1',z,2.9,19.5,c)
    B('Flight step',2.0,5.0,-1.9,1.9,z,z+.5,I2,c,.03); B('Step edge',5.0,5.35,-1.9,1.9,z,z+.25,I2,c,.03); z+=.5
    B('Main panel',2.45,2.72,-1.35,1.35,z+.30,z+.90,I2,c,.05); B('Glare shield',2.2,2.92,-1.42,1.42,z+.90,z+.96,D,c,.02)
    for y in(-1.08,-.65,-.215,.215,.65,1.08): screen(c,(2.75,y,z+.63),.36,.32)
    for y in(-.68,.68):
        chair(3.85,y,z,c=c); rod('Yoke post',(2.9,y,z+.10),(3.12,y,z+.52),.03,S,c); B('Yoke',3.09,3.16,y-.17,y+.17,z+.5,z+.56,D,c,.02); [B('Yoke grip',3.09,3.16,y+d-.03,y+d+.03,z+.48,z+.66,D,c,.01) for d in(-.16,.16)]; [B('Pedal',2.80,2.86,y+d-.06,y+d+.06,z+.05,z+.22,S,c,.01) for d in(-.13,.13)]
    B('Centre console',2.75,4.2,-.22,.22,z,z+.40,I2,c,.03); [B('Lift lever',3.15+i*.13,3.19+i*.13,-.15+.10*(i%4),-.12+.10*(i%4),z+.40,z+.54,O if i%2 else W,c,.01) for i in range(8)]; screen(c,(3.0,0,z+.45),.30,.26,math.radians(-75))
    for r in range(3): [B('Switch',2.72,2.745,-1.3+i*.105,-1.275+i*.105,z+.335+r*.03,z+.35+r*.03,(W,O,GRN,RED)[(i+r)%4],c) for i in range(25) if (i*7+r*3)%5<2]
    zz=6.98; B('Overhead panel',3.55,4.6,-.42,.42,zz,zz+.07,I2,c,.03); [B('Overhead switch',3.62+i*.12,3.655+i*.12,-.34+j*.12,-.31+j*.12,zz-.04,zz,(W,O,S,W)[(i*3+j)%4],c) for i in range(8) for j in range(6)]
    z=4.72
    for s in(-1,1): B('Engineer desk',6.0,7.5,s*2.35-.3,s*2.35+.3,z+.45,z+.52,I2,c,.02); [screen(c,(6.3+i*.5,s*2.6,z+.85),.42,.34,0,-s*math.pi/2) for i in range(3)]; chair(6.6,s*1.55,z,c=c)
    B('Bulkhead L',9.9,10.02,-5.2,-.55,z,6.64,I,c); B('Bulkhead R',9.9,10.02,.55,5.2,z,6.64,I,c); B('Door head',9.9,10.02,-.55,.55,6.45,6.64,I,c)
def command():
    c='Command room'; z=4.72
    [chair(x,y,z,c=c,back=b) for x,y,b in((12.3,-.5,-1),(12.3,.5,-1),(16.8,-.5,1),(16.8,.5,1))]; B('Map table',12.9,16.1,-.85,.85,z+.45,z+.58,I2,c,.04); B('Table foot',13.4,15.6,-.4,.4,z,z+.45,I2,c,.03); B('Map',13.0,16.0,-.75,.75,z+.581,z+.587,SC,c)
    rnd=random.Random(4); [B('Map mark',x,x+.10,y,y+.10,z+.588,z+.60,(O,RED,W)[i%3],c) for i in range(22) for x,y in((13.1+rnd.random()*2.7,-.68+rnd.random()*1.3),)]
    for s in(-1,1):
        w=lambda x:half(x,5.5,.42)
        for i in range(5):
            x=11.5+i*1.45; y=s*(min(w(x),6.4)-.55); B('Console',x-.6,x+.6,y-.28,y+.28,z,z+.5,I2,c,.03); [screen(c,(x-.3+q*.6,y+s*.12,z+.82),.5,.38,0,-s*math.pi/2) for q in(0,1)]; B('Keys',x-.3,x+.3,y-s*.24-.09,y-s*.24+.09,z+.5,z+.52,D,c); chair(x,y-s*.85,z,c=c)
    B('Rear wall of room',19.0,19.12,-5.6,2.35,z,6.64,I,c); B('Rear wall of room',19.0,19.12,3.25,5.6,z,6.64,I,c); screen(c,(18.96,0,5.75),2.6,1.3,0,math.pi); [screen(c,(18.96,d*2.2,5.75),1.1,1.3,0,math.pi) for d in(-1,)]
    [B('Ceiling lamp',11+i*2,12.2+i*2,d-.06,d+.06,6.58,6.63,LA,c) for i in range(4) for d in(-2.4,2.4)]
def cabin():
    c='Passenger deck'; z=6.82; boo(deck('Deck 2',z,6.4,19.5,c),box('hatch',10.5,12.12,1.6,2.7,z-1,z+1,F,c)); [rod('Hatch rail',a,b,.025,O,c,8) for a,b in (((12.1,1.55,z+.5),(10.45,1.55,z+.5)),((10.45,1.55,z+.5),(10.45,2.75,z+.5)),((10.45,2.75,z+.5),(12.1,2.75,z+.5)))+tuple(((x,y,z),(x,y,z+.5)) for x in(10.45,11.274999999999999,12.1) for y in(1.55,2.75))]
    for i in range(8):
        x=8.6+i*.92; w=half(x,7.6,.5)
        for y in(-3.9,-3.3,-2.7,-1.25,-.62,.62,1.25,2.7,3.3,3.9):
            if abs(y)+.4<w and not(y==2.7 and 9.9<x<12.7): chair(x,y,z,c=c,s=.86)
    for s in(-1,1): B('Luggage rack',8.3,15.4,*sorted((s*3.1,s*3.9)),z+1.55,z+1.8,I,c,.05)
    B('Partition L',15.75,15.85,-7,-.6,z,8.82,I,c); B('Partition R',15.75,15.85,.6,7,z,8.82,I,c)
    for s in(-1,1):   # lounge
        B('Sofa',16.2,18.9,s*5.7-.35,s*5.7+.35,z+.05,z+.38,BL,c,.08); B('Sofa back',16.2,18.9,s*6.0-.1,s*6.0+.1,z+.38,z+.85,BL,c,.06); turn('Table',[(z,.25),(z+.03,.25),(z+.04,.06),(z+.42,.06),(z+.43,.5),(z+.48,.5)],(17.5,s*4.2,0),'z',O,c,28); [turn('Stool',[(z,.16),(z+.26,.16),(z+.3,.22),(z+.36,.2)],(17.5+.8*math.cos(q),s*4.2+.8*math.sin(q),0),'z',SE,c,18) for q in(.6,2.2,4.0,5.4)]
    B('Drinks counter',18.3,18.9,-1.6,1.6,z,z+.62,I2,c,.03); [turn('Cup',[(z+.62,.03),(z+.74,.04)],(18.45,-1.2+i*.3,0),'z',W,c,10) for i in range(6)]; screen(c,(18.98,0,z+1.35),1.6,.7,0,math.pi)
    [B('Ceiling lamp',8.6+i*1.8,9.8+i*1.8,-.08,.08,8.80,8.86,LA,c) for i in range(6)]
def upper():
    c='Crew deck'; z=9.02; boo(deck('Deck 3',z,10.6,19.5,c),box('hatch',16.5,18.12,-.55,.55,z-1,z+1,F,c)); [rod('Hatch rail',a,b,.025,O,c,8) for a,b in (((18.1,-0.6,z+.5),(16.45,-0.6,z+.5)),((16.45,-0.6,z+.5),(16.45,0.6,z+.5)),((16.45,0.6,z+.5),(18.1,0.6,z+.5)))+tuple(((x,y,z),(x,y,z+.5)) for x in(16.45,17.275,18.1) for y in(-0.6,0.6))]
    for s in(-1,1):
        for i in range(3):
            x=11.3+i*1.55; y=s*(half(x+.6,10.2,.45)-.55)
            if abs(y)<1.6: continue
            for h in(.18,.92): B('Bunk',x,x+1.35,y-.38,y+.38,z+h,z+h+.08,I2,c,.02); B('Mattress',x+.03,x+1.32,y-.35,y+.35,z+h+.08,z+h+.2,W,c,.04); B('Blanket',x+.45,x+1.33,y-.37,y+.37,z+h+.1,z+h+.23,BL,c,.04)
            [rod('Bunk post',(x+q,y-s*.38,z),(x+q,y-s*.38,z+1.45),.025,S,c,8) for q in(0,1.35)]
    B('Galley',16.0,17.7,4.3,4.95,z,z+.62,I2,c,.03); B('Galley wall unit',16.0,17.7,4.75,5.05,z+1.0,z+1.6,I,c,.03); [B('Oven',16.1+i*.55,16.55+i*.55,4.27,4.3,z+.1,z+.5,D,c) for i in range(3)]; turn('Sink',[(z+.60,.2),(z+.625,.2)],(16.5,4.6,0),'z',S,c,20)
    B('Medical bed',16.0,17.7,-4.95,-4.3,z+.35,z+.5,W,c,.05); B('Medical bed frame',16.1,17.6,-4.85,-4.4,z,z+.35,S,c,.02); screen(c,(16.3,-5.0,z+1.05),.4,.3,0,math.pi/2,GRN); rod('Drip stand',(17.6,-4.2,z),(17.6,-4.2,z+1.4),.02,S,c,8); B('Red cross',16.75,17.05,-5.12,-5.08,z+.95,z+1.05,RED,c); B('Red cross',16.85,16.95,-5.12,-5.08,z+.85,z+1.15,RED,c)
    # operators look aft through the gallery window over the hold
    for y,t in((-2.6,'crane'),(-1.1,'crane'),(1.1,'guns'),(2.6,'guns')): B('Operator desk',18.55,18.95,y-.6,y+.6,z+.42,z+.5,I2,c,.03); [screen(c,(18.92,y+d,z+.66),.4,.28,0,math.pi) for d in(-.3,.3)]; [rod('Stick',(18.7,y+d,z+.5),(18.68,y+d,z+.68),.025,O,c,8) for d in(-.45,.45)]; chair(17.85,y,z,c=c,back=-1)
    [B('Ceiling lamp',11.5+i*2.2,12.6+i*2.2,-.08,.08,10.55,10.61,LA,c) for i in range(4)]
    for z0,z1,x in((4.72,6.82,10.6),(6.82,9.02,16.6)):   # stairs between the decks
        for i in range(9): t=i/8; B('Stair',x+t*1.5,x+t*1.5+.24,-.45 if z0>5 else 1.7,.45 if z0>5 else 2.6,z0+(z1-z0)*t-.03,z0+(z1-z0)*t+.02,S,c)
def hold():
    c='Hold'; z=3.0; B('Hold floor',20,84.6,-6.98,6.98,z-.02,z+.02,F,c)
    for i in range(17):   # frames
        x=21.5+i*3.9; [B('Frame',x-.09,x+.09,*sorted((s*6.99,s*6.72)),z,9.58,I,c) for s in(-1,1)]; i and B('Roof frame',x-.09,x+.09,-6.99,6.99,9.3,9.59,I,c)
    for s in(-1,1):
        for h in(4.1,5.6,7.4): B('Stringer',20,84.4,*sorted((s*6.99,s*6.86)),h-.05,h+.05,I,c)
        B('Kick wall',20,84.4,*sorted((s*6.99,s*6.8)),z,z+.35,I2,c); B('Cable tray',20,84.4,*sorted((s*6.99,s*6.6)),8.05,8.25,I2,c); rod('Pipe',(20,s*6.72,8.5),(84.4,s*6.72,8.5),.07,O,c,10); rod('Pipe',(20,s*6.72,8.72),(84.4,s*6.72,8.72),.05,S,c,10)
        for i in range(34):   # troop seats folded along the walls, some let down
            x=22+i*1.75
            if 78<x<84: continue
            for q in(0,.62): B('Wall seat',x+q,x+q+.52,*sorted((s*6.70,s*6.22)),z+.33,z+.40,RED if 0 else SE,c,.02); B('Wall seat back',x+q,x+q+.52,*sorted((s*6.80,s*6.72)),z+.45,z+1.15,SE,c,.02)
        [B('Side lamp',22+i*7.8,23+i*7.8,*sorted((s*6.85,s*6.72)),7.75,7.87,LA,c) for i in range(8)]; [B('Red step lamp',24+i*7.8,24.2+i*7.8,*sorted((s*6.80,s*6.76)),z+.2,z+.27,RED,c) for i in range(8)]
        B('Crane rail',20.4,97.5,*sorted((s*6.62,s*6.32)),8.95,9.25,O,c)
    for y in(-4.4,-2.2,0,2.2,4.4):   # roller lanes
        B('Roller track',20.6,84,y-.42,y-.36,z+.02,z+.07,S,c); B('Roller track',20.6,84,y+.36,y+.42,z+.02,z+.07,S,c)
    bm=bmesh.new()
    for i in range(106):
        for y in(-4.4,-2.2,0,2.2,4.4): bmesh.ops.create_cone(bm,cap_ends=True,segments=8,radius1=.04,radius2=.04,depth=.7,matrix=Matrix.Translation((20.9+i*.6,y,z+.035))@Matrix.Rotation(math.pi/2,4,'X'))
    done(bm,'Rollers',BS,c,40); bm=bmesh.new()
    for i in range(21):
        for y in(-5.6,-3.3,-1.1,1.1,3.3,5.6): bmesh.ops.create_cone(bm,cap_ends=True,segments=14,radius1=.13,radius2=.11,depth=.03,matrix=Matrix.Translation((21.6+i*3.05,y,z+.035)))
    done(bm,'Tie-down rings',O,c,40)
    for i,x in enumerate((38,66)):   # 40 t cranes
        for d in(-.75,.75):
            [B('Crane chord',x+d-.09,x+d+.09,-6.4,6.4,h,h+.14,O,c) for h in(8.35,8.98)]
            for k in range(12): y0=-6.2+k*1.035; rod('Crane web',(x+d,y0,8.45+(.55 if k%2 else 0)),(x+d,y0+1.035,8.45+(0 if k%2 else .55)),.045,O,c,8)
        [B('Crane end truck',x-1.3,x+1.3,*sorted((s*6.25,s*6.6)),8.55,8.95,O,c,.04) for s in(-1,1)]; yh=(-2.2,2.4)[i]; B('Trolley',x-.95,x+.95,yh-.6,yh+.6,8.98,9.28,S,c,.04); rod('Drum',(x-.6,yh,8.72),(x+.6,yh,8.72),.24,D,c,20); [rod('Cable',(x+a,yh+b,8.7),(x+a*.5,yh+b*.5,7.35),.018,D,c,6) for a in(-.4,.4) for b in(-.12,.12)]; B('Hook block',x-.32,x+.32,yh-.16,yh+.16,7.0,7.4,O,c,.05); rod('Hook',(x,yh,6.72),(x,yh,7.0),.06,S,c,12)
    # front wall: gallery window above, door and vehicle-side lockers below
    B('Gallery glass',19.8,19.85,-3.4,3.4,9.32,10.5,GL,'Glass'); [B('Gallery post',19.76,19.9,y-.05,y+.05,9.3,10.52,S,c) for y in(-1.13,1.13)]
    # door from the command room, landing and stairs down to the hold floor
    B('Hold door',19.92,19.99,3.3,4.2,4.72,6.45,G2,c,.02); B('Door sign',19.96,20.02,2.5,3.1,6.55,6.72,GRN,c); B('Landing',20,21.1,2.2,3.4,4.62,4.72,S,c); [B('Stair',21.1+i*.27,21.4+i*.27,2.25,3.35,4.40-i*.2,4.45-i*.2,S,c) for i in range(7)]
    for y in(2.2,3.4): rod('Hand rail',(20.1,y,5.45),(21.1,y,5.45),.03,O,c,8); rod('Hand rail',(21.1,y,5.45),(23.0,y,4.0),.03,O,c,8); [rod('Rail post',(20.1+q,y,4.7),(20.1+q,y,5.45),.025,O,c,8) for q in(.05,.95)]; rod('Stair beam',(21.1,y,4.62),(23.0,y,3.05),.05,S,c,8)
    for y in(-5.6,-4.6,-3.6,-2.6,4.6,5.6): B('Locker',19.95,20.35,y-.45,y+.45,z,z+1.7,I2,c,.03); B('Locker handle',20.35,20.38,y+.25,y+.3,z+.8,z+1.0,S,c)
def build(): cockpit(); command(); cabin(); upper(); hold()
