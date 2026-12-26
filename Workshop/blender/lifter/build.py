# Satellite lifter: one stage, 3.75 m wide, 26 m tall, seven engines, comes back whole. z up, ground 0. args: -- land | orbit | fold
import sys; sys.path.insert(0,'D:/KSP_Dev/blender/strato2'); from tools import *
H='D:/KSP_Dev/blender/lifter/'; MODE=sys.argv[sys.argv.index('--')+1] if '--' in sys.argv else 'land'; R0=1.875; ZB=2.3; TOP=25.9; B0,B1=17.2,22.6
G=mat('skin grey',(.42,.435,.45),.45); G2=mat('panel',(.27,.285,.30),.5); W=mat('white',(.62,.63,.64),.4); FL=mat('nozzle',(.22,.20,.19),.32,.85); GO=mat('foil',(.75,.52,.12),.3,.8); SO=mat('cells',(.02,.035,.12),.2); TI=mat('heat tiles',(.06,.063,.07),.75)
if MODE=='orbit': pass
def rot(o,M): o.matrix_world=M@o.matrix_world; return o
def grp(f,M): a=set(bpy.data.objects); f(); bpy.context.view_layer.update(); [rot(o,M) for o in set(bpy.data.objects)-a]
Rz=lambda a:Matrix.Rotation(a,4,'Z'); Tr=lambda *p:Matrix.Translation(p)
# ---- one closed skin: skirt, tanks, bay, nose
nose=[(22.9,R0),(23.5,1.80),(24.1,1.63),(24.7,1.36),(25.2,1.03),(25.6,.62),(25.82,.28),(TOP,0)]
P=[(ZB,0),(ZB,1.98),(ZB+.25,2.02),(3.9,2.02),(4.3,R0),(5.0,R0),(9,R0),(13,R0),(16.6,R0),(17.0,R0)]+nose; k=turn('Skin',P,(0,0,0),'z',G,'Skin',96,30)
[boo(k,q,'UNION') for q in[box('race',R0-.1,R0+.10,-.16,.16,4.4,16.8,G2,'cut',.05,Rz(math.radians(45+180*i))) for i in(0,1)]]
for i in range(7):
    a=i*math.pi/3; x,y=(0,0) if i==6 else (1.22*math.cos(a),1.22*math.sin(a)); boo(k,turn('well',[(ZB-.5,.56),(ZB+1.3,.50)],(x,y,0),'z',I2,'cut',40))
# payload bay with two doors taken from the same skin
bay=lambda g:turn('bay',[(B0+g,0),(B0+g,R0-.12),(B1-g,R0-.12),(B1-g,0)],(0,0,0),'z',I,'cut',72)
def leaf(s,g):
    A=[math.radians(q) for q in(-68+g*28,-45,-22,0,22,45,68-g*28)]; pts=[(0,0)]+[(4*math.cos(a)*s,4*math.sin(a)) for a in A]; n=len(pts); return mesh('c',[(x,y,z) for z in(B0+.15+g,B1-.15-g) for x,y in pts],[tuple(range(n)),tuple(range(n,2*n))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],I2,'cut')
DR=[]
for s in(1,-1):
    d=turn('Bay door '+('R' if s>0 else 'L'),[(B0,R0-.07),(B0,R0),(B1,R0),(B1,R0-.07),(B0,R0-.07)],(0,0,0),'z',G,'Doors',96,30); boo(d,leaf(s,.02),'INTERSECT'); smooth(d,30); check(d); DR.append(d)
boo(k,bay(.0)); [boo(k,leaf(s,.0)) for s in(1,-1)]
# grid fin pockets, leg pockets
for i in range(4): boo(k,box('c',R0-.10,R0+.4,-.62,.62,15.0,16.35,I2,'cut',0,Rz(math.radians(90*i)))); boo(k,box('c',1.62,2.4,-.36,.36,3.1,9.6,I2,'cut',0,Rz(math.radians(45+90*i) if False else math.radians(22.5+90*i))))
smooth(k,30); check(k)
op=MODE=='orbit'
if op:
    for d,s in zip(DR,(1,-1)): h=Vector((s*R0*math.cos(math.radians(68)),-R0*math.sin(math.radians(68)),0)); rot(d,Tr(*h)@Rz(math.radians(-s*112))@Tr(*-h))
# hull rings and joints: weld lands, a tile belt round the engine bay, painted band
for z in(4.45,7.3,10.1,12.9,14.7,17.02,22.78): turn('Weld ring',[(z-.02,R0),(z-.02,R0+.012),(z+.02,R0+.012),(z+.02,R0)],(0,0,0),'z',G2,'Skin',96)
turn('Tile belt',[(ZB+.02,2.024),(ZB+.02,2.04),(3.85,2.04),(3.85,2.024),(ZB+.02,2.024)],(0,0,0),'z',TI,'Skin',96,30); [box('Tile joint',2.036,2.046,-.006,.006,ZB+.03,3.84,D_ if False else G2,'Skin',0,Rz(math.radians(q*7.5))) for q in range(48)]; [turn('Tile row',[(z,2.03),(z,2.045),(z+.012,2.045),(z+.012,2.03),(z,2.03)],(0,0,0),'z',G2,'Skin',96) for z in(2.7,3.08,3.46)]
# ---- engines: seven bells with lines, gimbal struts, heat shield plate
def engine(c):
    turn('Bell',[(1.05,.44),(1.25,.425),(1.6,.36),(1.95,.265),(2.2,.17),(2.36,.12),(2.36,.105),(2.2,.15),(1.95,.245),(1.6,.34),(1.25,.405),(1.05,.425),(1.05,.44)],(0,0,0),'z',FL,'Engines',48); [turn('Bell band',[(z,r),(z,r+.018),(z+.03,r+.016),(z+.03,r)],(0,0,0),'z',S,'Engines',48) for z,r in((1.30,.42),(1.62,.355),(1.92,.27))]
    turn('Chamber',[(2.34,.0),(2.34,.13),(2.5,.17),(2.85,.17),(2.95,.10),(3.3,.10),(3.3,0)],(0,0,0),'z',S,'Engines',32); turn('Pump',[(2.4,0),(2.4,.09),(2.9,.09),(2.9,0)],(.27,0,0),'z',G2,'Engines',24); rod('Turbine line',(.27,0,2.4),(.12,0,2.2),.035,S,'Engines',12); [rod('Gimbal ram',(.18*math.cos(a),.18*math.sin(a),2.35),(.42*math.cos(a),.42*math.sin(a),3.1),.028,BS,'Engines',10) for a in(1.9,3.9)]
grp(lambda:engine(1),Tr(0,0,0)); [grp(lambda:engine(0),Tr(1.22*math.cos(i*math.pi/3),1.22*math.sin(i*math.pi/3),0)) for i in range(6)]
# ---- grid fins: folded flat against the hull or swung out
def gridfin():
    box('Fin root',-.03,.10,-.16,.16,-.16,.16,S,'Fins',.03); L,Wd,T=1.5,1.10,.16
    def plate(): [box('Fin frame',x0,x1,y0,y1,-T/2,T/2,G2,'Fins',.006) for x0,x1,y0,y1 in((.12,.16,-Wd/2,Wd/2),(.12+L-.04,.12+L,-Wd/2,Wd/2),(.12,.12+L,-Wd/2,-Wd/2+.035),(.12,.12+L,Wd/2-.035,Wd/2))]
    plate(); s=math.sqrt(.5); n=9
    for q in(1,-1):
        for i in range(-9,10):
            c=i*.19; P=[]
            for u in(.14,.12+L-.02):
                v=c+q*(u-.12-L/2); P.append((u,v))
            (u0,v0),(u1,v1)=P; w=Wd/2-.02
            def clip(u0,v0,u1,v1):
                t0,t1=0,1; dv=v1-v0
                for lim,sg_ in((w,1),(-w,-1)):
                    a,b=sg_*(v0-lim),sg_*(v1-lim)
                    if a>0 and b>0: return None
                    if a>0: t0=max(t0,a/(a-b))
                    elif b>0: t1=min(t1,a/(a-b))
                return (t0,t1) if t1-t0>.02 else None
            r=clip(u0,v0,u1,v1)
            if r: a=Vector((u0+(u1-u0)*r[0],v0+dv0*r[0] if False else v0+(v1-v0)*r[0],0)); b=Vector((u0+(u1-u0)*r[1],v0+(v1-v0)*r[1],0)); d=(b-a).normalized(); nn=Vector((-d.y,d.x,0))*.007; z=Vector((0,0,T/2-.01)); mesh('Fin web',[a+nn+z,b+nn+z,b-nn+z,a-nn+z,a+nn-z,b+nn-z,b-nn-z,a-nn-z],[(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],G2,'Fins')
for i in range(4): grp(gridfin,Rz(math.radians(90*i))@Tr(R0+.0,0,15.15)@(Matrix.Rotation(math.radians(-90),4,'Y')@Tr(.0,0,0) if MODE=='fold' or op else Matrix.Identity(4)))
# ---- legs: a covered main beam and a telescopic strut; out for landing, up along the hull otherwise
def leg():
    out=not(op or MODE=='fold'); hip=Vector((1.86,0,3.35)); kn=Vector((1.86,0,8.6))
    foot=Vector((5.35,0,.22)) if out else Vector((1.98,0,9.25)); d=(foot-hip).normalized(); side=Vector((0,1,0)); up=d.cross(side); v=[]
    for t,w,h in((0,.34,.20),(.5,.30,.17),(1.0,.16,.11)):
        c=hip+(foot-hip)*t; v+=[c+side*w*a+up*h*b for a,b in((1,-.5),(1,.25),(.55,.8),(-.55,.8),(-1,.25),(-1,-.5))]
    mesh('Leg beam',v,[(0,1,2,3,4,5),(12,13,14,15,16,17)]+[(j*6+i,j*6+(i+1)%6,j*6+6+(i+1)%6,j*6+6+i) for j in(0,1) for i in range(6)],G,'Legs',30)
    rod('Leg hinge',hip-side*.42,hip+side*.42,.09,S,'Legs',20)
    if out:
        m=hip+(foot-hip)*.86+up*.05; r=(m-kn); [rod('Strut '+str(i),kn+r*a,kn+r*b,q,S if i else G2,'Legs',24) for i,(a,b,q) in enumerate(((0,.42,.13),(.40,.72,.10),(.70,1,.07)))]; rod('Strut hinge',kn-side*.2,kn+side*.2,.10,S,'Legs',16)
        turn('Foot pad',[(-.22,0),(-.22,.48),(-.16,.52),(-.08,.46),(.02,.20),(.10,0)],foot,'z',G2,'Legs',36); rod('Foot ball',foot-side*.16,foot+side*.16,.09,S,'Legs',16)
    else: turn('Foot pad',[(-.05,0),(-.05,.30),(.05,.30),(.05,0)],foot-Vector((.05,0,.05)),'x',G2,'Legs',30)
for i in range(4): grp(leg,Rz(math.radians(22.5+90*i)))
# ---- bay: floor, ribs, cradle, lamps, satellite on its spring ring
[turn('Bay rib',[(z,R0-.19),(z,R0-.125),(z+.05,R0-.125),(z+.05,R0-.19),(z,R0-.19)],(0,0,0),'z',G2,'Bay',72) for z in(18.0,19.1,20.2,21.3)] if False else None
turn('Bay floor',[(B0+.0,0),(B0+.0,1.70),(B0+.09,1.70),(B0+.09,0)],(0,0,0),'z',I2,'Bay',64); turn('Spring ring',[(B0+.09,.62),(B0+.09,.74),(B0+.36,.66),(B0+.36,.56),(B0+.09,.62)],(0,0,0),'z',S,'Bay',48); [rod('Push spring',(.68*math.cos(a),.68*math.sin(a),B0+.09),(.68*math.cos(a),.68*math.sin(a),B0+.40),.03,BS,'Bay',10) for a in[i*math.pi/4 for i in range(8)]]
[box('Bay lamp',-.05,.05,s*1.70-.02,s*1.70+.02,19.0+q,19.5+q,LA,'Bay') for s in(1,-1) for q in(0,1.6)]
def sat():
    box('Sat body',-.62,.62,-.62,.62,0,1.75,GO,'Satellite',.03); [box('Sat panel',x*.625-.012,x*.625+.012,-.5,.5,.2,1.5,W,'Satellite') for x in(1,-1)]; turn('Dish',[(0,0),(.05,.25),(.20,.55),(.34,.72),(.32,.73),(.18,.56),(.03,.26),(-.03,0)],(0,0,1.95),'z',W,'Satellite',48,40); rod('Feed',(0,0,1.95),(0,0,2.45),.015,S,'Satellite',8); [rod('Feed leg',(.45*math.cos(a),.45*math.sin(a),2.10),(0,0,2.45),.01,S,'Satellite',6) for a in(0,2.1,4.2)]; turn('Sat motor',[(-.25,.16),(0,.06),(0,0),(-.25,.14),(-.25,.16)],(0,0,0),'z',FL,'Satellite',24)
    for s in(1,-1):
        if op:
            rod('Array boom',(0,s*.62,.9),(0,s*1.1,.9),.025,S,'Satellite',10)
            for i in range(3): box('Array',-.55,.55,*sorted((s*(1.1+i*1.15),s*(1.1+i*1.15+1.10))),.885,.915,SO,'Satellite'); [box('Cell line',-.55,.55,s*(1.1+i*1.15+q*.22)-.004,s*(1.1+i*1.15+q*.22)+.004,.914,.918,S,'Satellite') for q in range(1,5)]
        else: [box('Array',-.55,.55,s*(.66+.035*i)-.012,s*(.66+.035*i)+.012,.25,1.55,SO,'Satellite') for i in range(3)]
grp(sat,Tr(0,0,B0+.62) if not op else Tr(2.6,-5.2,B0+4.6)@Matrix.Rotation(.5,4,'X')@Matrix.Rotation(.35,4,'Y'))
# ---- small systems: cold gas thrusters, aerials, landing radar, fill ports, cameras
for i in range(4):
    def rcs(): box('Thruster block',R0-.02,R0+.10,-.17,.17,23.0-.55 if False else 16.55,16.85,G2,'Details',.03); [rod('Thruster',(R0+.08,q*.10,16.70),(R0+.16,q*.17,16.70),.035,FL,'Details',14,.05) for q in(1,-1)]; rod('Thruster up',(R0+.07,0,16.82),(R0+.08,0,16.92),.03,FL,'Details',14,.045)
    grp(rcs,Rz(math.radians(45+90*i)))
grp(lambda:(turn('Fill port',[(0,.0),(0,.17),(.04,.16),(.04,0)],(R0-.005,0,5.3),'x',S,'Details',28),turn('Fill port',[(0,.0),(0,.13),(.04,.12),(.04,0)],(R0-.005,0,11.6),'x',S,'Details',28),box('Service hatch',R0-.01,R0+.02,-.3,.3,13.4,14.2,G2,'Details',.01)),Rz(math.radians(67)))
grp(lambda:(box('Landing radar',1.98,2.10,-.2,.2,3.2,3.6,D,'Details',.03),box('Camera',R0-.01,R0+.16,-.07,.07,14.3,14.45,G2,'Details',.02),box('Aerial',R0,R0+.015,-.12,.12,23.0-6.8,16.3,W,'Details')),Rz(math.radians(112)))
rod('Air probe',(0,0,TOP-.05),(0,0,TOP+.35),.02,S,'Details',10)
if 'cut' in COL: sc.collection.children.unlink(COL['cut'])
print('faces',sum(len(o.data.polygons) for o in bpy.data.objects if o.type=='MESH')); bpy.ops.wm.save_as_mainfile(filepath=H+f'{MODE}.blend')
