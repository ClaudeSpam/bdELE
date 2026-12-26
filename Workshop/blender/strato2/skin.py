from tools import *
def hull():
    X=[0,.04,.1,.15,.3,.6,.9,1.4,2,2.8,3.7,4.8,6,7.5,9]+[9+i*1.5 for i in range(1,63)]; X=[x for x in X if x<=103]+[104]; return rings('Skin',[[skinpt(x,i*2*math.pi/80) for i in range(80)] for x in X],G,'Skin',28)
def wing():
    ys=[0,4,8,10,12,14,16,18.5,21,24,27,30,33.5,37,40.5,44,47,49,49.8,50]; st=[-y for y in ys[:0:-1]]+ys; m=30; R_=[]
    for y in st:
        q=abs(y); a,b,h=le(q),te(q),th(q); z=wz(q); tip=max(0,(q-48.6)/1.4); h*=1-.65*tip**2; a+=2.2*tip**2
        T=[(1-math.cos(math.pi*i/m))/2 for i in range(m+1)]; R_.append([Vector((a+(b-a)*t,y,z+h*.55*foil(t)+.02)) for t in T]+[Vector((a+(b-a)*t,y,z-h*.45*foil(t)-.02)) for t in T[::-1]])
    return rings('Wing',R_,G,'Skin',28)
def fin(s,grow=0):
    R_=[]
    for k in range(9):
        t=k/8; z=10.4+12.2*t; a=82.5+11.5*t; b=99.5+4.3*t; w=.62*(1-t*.62); y=s*(7.0+4.1*t); m=16; T=[(1-math.cos(math.pi*i/m))/2 for i in range(m+1)]; R_.append([Vector((a+(b-a)*u,y+w*foil(u)+.015,z)) for u in T]+[Vector((a+(b-a)*u,y-w*foil(u)-.015,z)) for u in T[::-1]])
    return rings('Fin',R_,G,'Skin',30)
def sponson(s):
    R_=[]
    for i in range(41):
        t=i/40; x=29.5+53*t; e=min(1,math.sin(math.pi*t)**.55*1.35) if 0<t<1 else .04; cy,cz,hw,hh=s*8.6,3.75,2.5*e,2.15*e; R_.append([Vector((x,cy+hw*sg(math.cos(q*2*math.pi/32),.55),cz+hh*sg(math.sin(q*2*math.pi/32),.55))) for q in range(32)])
    return rings('Sponson',R_,G,'Skin',30)
def frontroom():
    X=[1.5,2,2.6,3.2,4,5,6.5,8,10,12,14,16,18,19.5]; R_=[]
    for x in X: hi=min(11.35,top(x)-(.3 if x<5 else .45)); lo=4.6; zs=[lo+(hi-lo)*i/9 for i in range(10)]; R_.append([Vector((x,-max(half(x,z,.4),.05),z)) for z in zs]+[Vector((x,max(half(x,z,.4),.05),z)) for z in zs[::-1]])
    return rings('front',R_,I,'cut',0)
def build():
    k=hull(); [boo(k,q,'UNION') for q in(wing(),fin(1),fin(-1),sponson(1),sponson(-1))]; check(k)
    C=lambda *a:box('c',*a[:6],a[6],'cut'); boo(k,C(20,84.6,-7,7,3,9.6,I)); boo(k,C(84.4,99.5,-6.9,6.9,1.2,9.6,I)); boo(k,frontroom()); boo(k,C(19.99,23.6,-3.7,3.7,9.4,10.75,I)); boo(k,C(19.2,20.1,-3.4,3.4,9.32,10.5,I)); boo(k,C(19.2,20.1,2.35,3.25,4.72,6.45,I))
    for x,y in FANS:
        for s in(-1,1): boo(k,turn('duct',[(-6,FR+.02),(6,FR+.02)],(x,s*y,wz(y)),'z',I2,'cut',96))
    for s in(-1,1): boo(k,C(38.0,75.6,*sorted((s*7.3,s*10.3)),1,4.9,I2))
    boo(k,C(11.0,18.8,-2.9,2.9,1,4.25,I2))
    P=[]
    # moving surfaces: the skin's own trailing edge, with a gap round them
    def mover(n,y0,y1,c0,c1,s):
        def cutr(g): a=[(te(y0)-c0-g,y0-g),(te(y0)+3,y0-g),(te(y1)+3,y1+g),(te(y1)-c1-g,y1+g)]; v=[(x,s*y,z) for z in(3,14) for x,y in a]; return mesh('c',v,[(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],I2,'cut')
        f=dup(k,'Moving'); f.name=n; boo(f,cutr(-.05),'INTERSECT'); boo(k,cutr(.05)); smooth(f); check(f); P.append(f)
    for s in(-1,1):
        t='R' if s>0 else 'L'; mover('Flap inner '+t,20.4,28.5,5.2,4.6,s); mover('Flap outer '+t,28.9,37.4,4.6,3.8,s); mover('Aileron '+t,37.8,47.6,3.8,2.2,s)
        def cutr(g): v=[(x,s*y,z) for y in(4,14) for x,z in((94.7-g,12.6-g),(108,12.6-g),(108,21.6+g),(99.4-g,21.6+g))]; return mesh('c',v,[(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],I2,'cut')
        f=dup(k,'Moving'); f.name='Rudder '+t; boo(f,cutr(-.05),'INTERSECT'); boo(k,cutr(.05)); smooth(f); check(f)
    # windows: cockpit band, cabin row, doors
    edge=lambda x:6.14+(x-1.95)/1.2*.55
    for s in(-1,1):
        boo(k,pane('c',1.95,3.15,edge,s,.5,-.8,I2,'cut')); pane('Windscreen',1.93,3.17,edge,s,-.05,-.10,GL,'Glass')
        for x0,x1,z0,z1,sl in((1.95,3.15,5.62,6.14,(.22,.55)),(3.3,4.6,5.88,6.78,(.16,.62)),(4.75,6.0,6.08,7.42,(.14,-.66))): boo(k,patch('c',x0,x1,z0,z1,s,.6,-1.1,I2,'cut',slope=sl)); patch('Cockpit glass',x0-.02,x1+.02,z0-.02,z1+.02,s,-.06,-.12,GL,'Glass',slope=sl)
        for i in range(9): x=9.2+i*1.12; boo(k,patch('c',x,x+.42,7.55,8.15,s,.5,-1.1,I2,'cut')); patch('Cabin window',x-.02,x+.44,7.53,8.17,s,-.07,-.11,GL,'Glass')
        for nme,x0,x1,z0,z1 in(('Crew door',8.3,9.35,4.75,6.6),('Jump door',81.4,83.2,3.05,5.7)):
            boo(k,patch('c',x0,x1,z0,z1,s,.5,-2.6 if nme=='Jump door' else -1.3,I2,'cut')); patch(nme,x0+.04,x1-.04,z0+.04,z1-.04,s,0,-.14,G2,'Moving')
    smooth(k); check(k); return k
