"""Inside of the Shard: a closed tub with the same walls as the pocket in the hull, so there is no seam to look through."""
import sys,os,json; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from solid import *; from mathutils import Quaternion
start(); C=lambda a,b,t:a+(b-a)*t; exec(open(H+'/cabparts.py').read()); m2=lambda p:(-p[0],p[1],p[2])
S=.0; w=lambda y:rail_(y)-.050
def tub(y0,y1,zf): return prism([(w(y0),y0),(w(y1),y1),(-w(y1),y1),(-w(y0),y0)],zf,1.6,'tub')
b=tub(1.605,2.70,.175); [boo(b,t,'UNION') for t in(tub(2.6995,2.85,-.265),tub(2.8495,3.695,-.265),tub(3.6945,3.95,.445))]
# trim the block along the sill, then keep only its inside
for y0,y1 in((1.4,2.85),(2.8499,4.2)): boo(b,prism([(1,y0),(1,y1),(-1,y1),(-1,y0)],[sill(y0)-.008,sill(y1)-.008,sill(y1)-.008,sill(y0)-.008],3,'cut'))
bm=bmesh.new(); bm.from_mesh(b.data); names=[m.name for m in b.data.materials]; bmesh.ops.delete(bm,geom=[f for f in bm.faces if names[f.material_index]=='cut'],context='FACES'); bmesh.ops.reverse_faces(bm,faces=bm.faces[:]); bpy.data.objects.remove(b)
add('Shell',bm,lambda f:'floor' if f.normal.z>.7 else 'tub',30)
# sill ledge, rear bulkhead up to the canopy hoop
def strip(P,Q,id,want):
    bm=bmesh.new()
    for a,b_,c,d in zip(P,P[1:],Q[1:],Q):
        f=bm.faces.new([bm.verts.new(p) for p in(a,b_,c,d)]); f.normal_update()
        if f.normal.dot(Vector(want))<0: f.normal_flip()
    add('Shell',bm,id,30)
ys=[1.555,1.605,2.0,2.4,2.85,3.2,3.6,3.95,4.02]
for q in(1,-1): strip([(q*w(min(3.95,max(1.605,y))),min(3.95,max(1.605,y)),sill(min(3.95,max(1.605,y)))-.009) for y in ys],[(q*(rail_(y)+.004),y,sill(y)-.006) for y in ys],'frame',(0,0,1))
strip([(-w(3.95),3.95,sill(3.95)-.009),(w(3.95),3.95,sill(3.95)-.009)],[(-.21,4.03,.594),(.21,4.03,.594)],'frame',(0,0,1)); strip([(-w(1.605),1.605,sill(1.605)-.009),(w(1.605),1.605,sill(1.605)-.009)],[(-.645,1.553,.945),(.645,1.553,.945)],'frame',(0,0,1))
X=[-.64+1.28*i/16 for i in range(17)]; strip([(x,1.553,.94) for x in X],[(x,1.553,top(x,1.553)+.004) for x in X],'tub',(0,1,0))
# canopy frame seen from the seat
def bar(g,a,b,w_,t,id,up):
    a,b=Vector(a),Vector(b); d=(b-a).normalized(); u=Vector(up); u=(u-d*u.dot(d)).normalized(); r=d.cross(u); loft(g,[[tuple(p+r*x*w_+u*z) for x,z in((-1,-.026),(-.6,-.040),(.6,-.040),(1,-.026),(1,.004),(-1,.004))] for p in(a,b)],id,cap0=True,cap1=True,sharp=20)
for a,b_,k in((W,P,.022),(C1,P,.026),(CB,P,.026)): [bar('Frame',f(a),f(b_),k,0,'frame',f((.6,.2,1))) for f in(lambda p:p,m2)]
bar('Frame',P,m2(P),.03,0,'frame',(0,0,1)); HB=[(CB[0],1.60,CB[2]),(.24,1.60,1.258),(-.24,1.60,1.258),(-CB[0],1.60,CB[2])]; [bar('Frame',a,b_,.045,0,'frame',(0,-.1,1)) for a,b_ in zip(HB,HB[1:])]
for a,b_ in((W,C1),(C1,CB)): [bar('Frame',f(a),f(b_),.020,0,'frame',f((.7,0,.7))) for f in(lambda p:p,m2)]
[bar('Frame',(-.20,4.01,.60),(.20,4.01,.60),.02,0,'frame',(0,.4,1))]
# ---- furniture
T='Trim'; place={}; chair('Seat'); dash(T,place); PI=math.pi
n_=Vector((0,-(DZ1-DZ0),.060)).normalized(); v_=Vector((0,.060,DZ1-DZ0)).normalized(); u_=Vector((1,0,0)); M=Matrix((u_,v_,n_)).transposed(); Qd=M.to_quaternion(); on=lambda x,z:Vector((x,face(z),z))
# real switches: each control has its own moving piece btn_*, a small lamp and a label; (kind, x, y or z, where)
CTL=dict(engine=('guard',-.508,2.655,'c'),sas=('toggle',-.420,2.655,'c'),auto=('toggle',-.332,2.655,'c'),light=('toggle',-.508,2.548,'c'),brake=('handle',-.420,2.548,'c'),fuel=('toggle',-.332,2.548,'c'),
 guard=('guard',.332,2.655,'c'),radar=('knob',.420,2.655,'c'),bays=('lever',.508,2.655,'c'),canopy=('handle',.332,2.548,'c'),exit=('push',.420,2.548,'c'),gear=('gear',-.405,.690,'d'))
KEYS=list(CTL); LAB={}; ZT=.514; COLS={}
for q in(1,-1):
    for yk in(2.548,2.655): box('Plate',(q*.42,yk,.506),(.27,.100,.014),'panel',.004)
def moving(g,kind):
    if kind in('toggle','guard'): cyl(g,(0,0,-.004),(0,0,.030),.0045,'metal',10,r2=.0065); cyl(g,(0,0,.028),(0,0,.040),.0075,'red' if kind=='guard' else 'cream',12)
    elif kind=='knob': cyl(g,(0,0,0),(0,0,.022),.019,'black',20,r2=.016); box(g,(0,.004,.025),(.006,.028,.008),'cream',.002)
    elif kind=='push': cyl(g,(0,0,0),(0,0,.014),.016,'orange',20,r2=.014)
    elif kind=='lever': box(g,(0,0,.020),(.007,.012,.048),'metal',.002); box(g,(0,0,.048),(.030,.016,.016),'black',.005)
    elif kind=='handle': [box(g,(d,0,.016),(.006,.008,.034),'metal',.002) for d in(-.018,.018)]; cyl(g,(-.024,0,.036),(.024,0,.036),.008,'hazard',12)
    else: box(g,(0,0,.030),(.010,.012,.064),'metal',.002); cyl(g,(-.011,0,.068),(.011,0,.068),.021,'cream',22); cyl(g,(-.012,0,.068),(.012,0,.068),.009,'black',14)
for k,(kind,x_,v,wh) in CTL.items():
    g='btn_'+k; L='lamp_'+k; moving(g,kind)
    if wh=='c':
        c=(x_,v,ZT); Q0=[1,0,0,0]; place[g]=[c,Q0]; box(L,(0,0,0),(.012,.007,.005),'button',.0015); place[L]=[(x_+.026,v+.034,ZT+.002),Q0]; LAB[k]=[(x_-.006,v-.037,ZT),(1,0,0),(0,1,0)]
        if kind=='guard': [box(T,(x_+d,v+.004,ZT+.012),(.003,.036,.026),'red',.001) for d in(-.013,.013)]
        elif kind in('toggle','lever'): cyl(T,(x_,v,ZT-.002),(x_,v,ZT+.005),.011,'metal2',16)
        elif kind=='push': cyl(T,(x_,v,ZT-.002),(x_,v,ZT+.006),.020,'metal2',20)
    else:
        c=on(x_,v); place[g]=[tuple(c),[*Qd]]; box('Plate',tuple(c),(.05,.012,.105),'panel',.003,rot=('X',-math.degrees(math.atan2(.060,DZ1-DZ0)))); box(L,(0,0,0),(.012,.007,.005),'button',.0015); place[L]=[tuple(c+v_*.044+n_*.007),[*Qd]]; LAB[k]=[tuple(c-v_*.042+n_*.006),tuple(u_),tuple(v_)]
    COLS[g]=dict(gear=(.055,.10,.10),handle=(.062,.045,.055),knob=(.05,.05,.04),lever=(.045,.05,.07)).get(kind,(.045,.045,.055))
SCR=[(x,.766,.80) for x in(-.236,0,.236)]
for x,z,s in SCR: 
    c=on(x,z)
    for dx,dz,sx,sz in((0,.108,.226,.010),(0,-.108,.226,.010),(.112,0,.010,.206),(-.112,0,.010,.206)): box(T,tuple(c+v_*dz+u_*dx-n_*-.004),(sx,.016,sz),'metal2',.003,rot=('X',-math.degrees(math.atan2(.060,DZ1-DZ0))))
# warning strip under the hood, standby dials left and right of the screens
[box(T,tuple(on(-.21+.06*i,.884)+n_*.003),(.052,.008,.014),('lampA','lampG','dark','lampG','lampA','dark','lampG','dark')[i],.002) for i in range(8)]
for q in(1,-1):
    for z in((.80,.715) if q>0 else (.80,)): 
        x=q*.405; 
        if top(x,2.76)-.075<z+.03: continue
        c=on(x,z); cyl(T,tuple(c-n_*.002),tuple(c+n_*.012),.034,'metal2',22); cyl(T,tuple(c+n_*.010),tuple(c+n_*.014),.029,'dial',22)
# side consoles: raised blocks with switches, knobs, guards
for q in(1,-1):
    xc=q*.42
    for k,yk in enumerate((1.86,2.00,2.14) if q>0 else (1.86,2.00)):
        box('Plate',(xc,yk,.506),(.27,.125,.014),'panel',.004)
        for j in range(5):
            xj=xc+.05*(j-2); kind=(k*5+j*3+(q>0))%4
            if kind==0: cyl(T,(xj,yk+.02,.512),(xj,yk+.02,.536),.015,'black',14); box(T,(xj,yk+.028,.538),(.003,.012,.003),'cream')
            elif kind==1: cyl(T,(xj,yk+.02,.512),(xj,yk+.030,.540),.0045,'metal',8); cyl(T,(xj,yk+.02,.511),(xj,yk+.02,.516),.010,'black',10)
            elif kind==2: box(T,(xj,yk+.02,.520),(.028,.036,.014),'key',.003)
            else: box(T,(xj,yk+.02,.521),(.026,.040,.018),'red',.004); 
    box(T,(q*(rail_(2.3)-.062),2.25,.60),(.02,.55,.14),'panel',.006); [cyl(T,(q*(rail_(2.3)-.072),y,.60+dz),(q*(rail_(2.3)-.084),y,.60+dz),.008,('black','cream','orange')[(int(y*50)+int(dz>0))%3],10) for y in(2.03,2.11,2.19,2.27,2.35,2.43) for dz in(.03,-.03)]
    cyl(T,(q*(rail_(2.0)-.03),1.95,.86),(q*(rail_(2.5)-.03),2.50,.80),.013,'hazard' if q<0 else 'metal',10); [cyl(T,(q*(rail_(y)-.03),y,z),(q*(rail_(y)-.03+.03),y,z),.010,'metal',8) for y,z in((1.95,.86),(2.50,.80))]
    # pedals
    box(T,(q*.11,3.30,-.05),(.11,.03,.15),'metal2',.008,rot=('X',-25)); [box(T,(q*.11,3.283,-.05+.035*k),(.09,.02,.008),'rubber',.002,rot=('X',-25)) for k in(-1,0,1)]; cyl(T,(q*.11,3.32,-.05),(q*.11,3.45,-.22),.014,'steel',8)
    cyl(T,(q*(w(3.2)-.02),2.9,.05),(q*(w(3.6)-.02),3.6,.05),.013,('orange' if q>0 else 'steel'),8)
# side stick right, throttle left
c=[.42,2.36,.50]; cyl(T,(c[0],c[1],c[2]-.002),(c[0],c[1],c[2]+.022),.055,'black',20,r2=.040); g='stick'; cyl(g,(0,0,0),(0,0,.06),.013,'metal',10); loft(g,[[(r_*math.cos(a),dy+r2*math.sin(a),z) for a in[2*PI*i/14 for i in range(14)]] for z,r_,r2,dy in((.045,.026,.030,0),(.07,.020,.025,0),(.11,.021,.026,.004),(.145,.018,.023,.010),(.17,.024,.028,.014),(.188,.016,.020,.016))],'rubber',cap0=True,cap1=True,sharp=50); cyl(g,(-.008,.018,.186),(-.008,.020,.196),.007,'red',10); cyl(g,(.012,.008,.184),(.012,.008,.194),.006,'cream',8); box(g,(0,.040,.135),(.012,.014,.03),'orange',.003); place[g]=[c,[1,0,0,0]]
c=[-.42,2.26,.50]; box(T,(c[0],c[1]+.06,c[2]+.006),(.16,.34,.014),'panel',.004); box(T,(c[0],c[1]+.06,c[2]+.014),(.018,.26,.006),'black'); g='throttle'; box(g,(0,0,.055),(.014,.030,.10),'metal',.004); loft(g,[[(x,dy+r_*math.cos(a),.12+r2*math.sin(a)) for a in[2*PI*i/12 for i in range(12)]] for x,r_,r2,dy in((-.055,.020,.018,0),(-.045,.030,.026,0),(.030,.032,.028,.004),(.055,.022,.020,.004))],'rubber',cap0=True,cap1=True,sharp=50); cyl(g,(.02,.020,.142),(.02,.022,.152),.008,'red',10); place[g]=[c,[1,0,0,0]]
# canopy handle, light, oxygen hose, map pocket
[box('Frame',(q*.30,2.42,1.16),(.03,.12,.02),'hazard',.006) for q in(1,)]; [cyl(T,(-.30,1.68,.62-.03*k),(-.30+.0,1.70,.60-.03*k),.022,'rubber',10) for k in range(4)]; [cyl(T,(q*.30,1.64,1.00),(q*.30,1.72,1.02),.022,'metal2',12,r2=.030) for q in(1,-1)]; [cyl(T,(q*.30,1.720,1.02),(q*.30,1.724,1.021),.024,'lamp',12) for q in(1,-1)]
for k in range(3): box(T,(0,1.622,.62+.17*k),(.62,.02,.022),'metal2',.004)
for g,(c,q) in place.items():
    for ob in OBJ[g]: ob.data.transform(Matrix.Translation(c)@Quaternion(q).to_matrix().to_4x4())
json.dump(dict(place=place,u=tuple(u_),v=tuple(v_),n=tuple(n_),scr=[(*(on(x,z)+n_*.004),s) for x,z,s in SCR],keys=KEYS,lab=LAB,col=COLS,kind={k:v[0] for k,v in CTL.items()}),open(H+'/cockpit.json','w'))
finish('cockpit',2048,H,samples=10,ao=.3,bevel=.005,soft=1,scale={**{g:2.0 for g in place},'Shell':1.0,'Frame':.6,'Plate':3.0})
