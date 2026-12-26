# Stratolifter 2, crude block model. 1 unit = 1 m. x: nose 0 to tail 104, y: span, z: up, ground at 0.
import bpy,math,bmesh; from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; sc.unit_settings.system='METRIC'
def mat(n,c,r=.7,a=1):
    m=bpy.data.materials.new(n); m.use_nodes=True; b=next(q for q in m.node_tree.nodes if q.type=='BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=r; m.diffuse_color=(*c,1); return m
G=mat('hull grey',(.42,.44,.46)); D=mat('dark',(.05,.055,.06)); I=mat('inside',(.62,.63,.6)); O=mat('crane and guns',(.85,.36,.05)); C=mat('cargo',(.2,.25,.13)); K=mat('kerbal, for scale',(.25,.65,.1)); F=mat('floor',(.24,.25,.26)); W=mat('window',(.03,.08,.14),.15); LINE=mat('dimensions',(.02,.05,.12)); GR=mat('ground',(.68,.69,.68),.95)
cols={}
def coll(n): cols[n]=cols.get(n) or bpy.data.collections.new(n); (n in sc.collection.children) or sc.collection.children.link(cols[n]); return cols[n]
def put(me,n,m,c,smooth=False):
    o=bpy.data.objects.new(n,me); coll(c).objects.link(o); me.materials.append(m)
    if smooth: [setattr(p,'use_smooth',True) for p in me.polygons]
    return o
def mesh(n,v,f,m,c,smooth=False):
    me=bpy.data.meshes.new(n); me.from_pydata(v,[],f); bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); bm.free(); return put(me,n,m,c,smooth)
def box(n,x0,x1,y0,y1,z0,z1,m,c): v=[(x,y,z) for x in(x0,x1) for y in(y0,y1) for z in(z0,z1)]; return mesh(n,v,[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)],m,c)
def cyl(n,p,r,h,ax,m,c,s=40,r2=None):
    bm=bmesh.new(); bmesh.ops.create_cone(bm,cap_ends=True,segments=s,radius1=r,radius2=r if r2 is None else r2,depth=h); me=bpy.data.meshes.new(n); bm.to_mesh(me); bm.free(); o=put(me,n,m,c); o.location=p; o.rotation_euler={'x':(0,math.pi/2,0),'y':(math.pi/2,0,0),'z':(0,0,0)}[ax]; return o
def lerp(T,x):
    for (a,p),(b,q) in zip(T,T[1:]):
        if x<=b: t=max(0,(x-a)/(b-a)); return p+(q-p)*t
    return T[-1][1]
top=[(0,5.6),(2,7.2),(6,9.2),(12,10.9),(20,12),(35,13),(50,13.4),(70,13.1),(84,12.5),(104,10.6)]; bot=[(0,5.4),(2,4.4),(6,3.3),(12,2.6),(18,2.2),(86,2.2),(98,8.4),(104,10.2)]; wid=[(0,.2),(2,1.9),(6,4),(12,6.4),(20,8.6),(26,9),(84,9.4),(96,8),(104,5)]
xs=[0,.6,1.3,2,3.5,5,7,9,12,15,18,22,26,32,40,50,60,70,78,84,86,89,92,95,98,101,104]; n=48; v=[]
for x in xs:
    t,b,w=lerp(top,x),lerp(bot,x),lerp(wid,x)
    for i in range(n): a=i*2*math.pi/n; e=.62; s=lambda q:math.copysign(abs(q)**e,q); v.append((x,w*s(math.cos(a)),(t+b)/2+(t-b)/2*s(math.sin(a))))
f=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in range(len(xs)-1) for i in range(n)]+[tuple(range(n))[::-1],tuple((len(xs)-1)*n+i for i in range(n))]
hull=mesh('Hull',v,f,G,'Hull',True)
LE=[(0,26),(9,26),(15,46),(50,82)]; TE=[(0,97),(12,96),(22,84),(50,90)]; TH=[(0,5.6),(9,5.4),(20,4.4),(34,2.6),(50,.7)]; ys=[0,5,9,12,15,18,22,27,33,40,46,50]; m=22; v=[];f=[]
st=[-y for y in ys[:0:-1]]+ys
for y in st:
    q=abs(y); a,b,h=lerp(LE,q),lerp(TE,q),lerp(TH,q); z=8.4+q*.02
    for i in range(m): t=(1-math.cos(math.pi*i/m))/2; v.append((a+(b-a)*t,y,z+h*.5*min(1,1.9*math.sin(math.pi*t**.75)**.8)*1))
    for i in range(m): t=1-(1-math.cos(math.pi*i/m))/2; v.append((a+(b-a)*t,y,z-h*.5*min(1,1.9*math.sin(math.pi*t**.75)**.8)*1))
k=2*m; f=[(j*k+i,j*k+(i+1)%k,(j+1)*k+(i+1)%k,(j+1)*k+i) for j in range(len(st)-1) for i in range(k)]+[tuple(range(k)),tuple((len(st)-1)*k+i for i in range(k))]
wing=mesh('Wing, 100 m span',v,f,G,'Hull')
def cut(o,t): b=o.modifiers.new('cut '+t.name,'BOOLEAN'); b.operation='DIFFERENCE'; b.object=t; b.solver='EXACT'; t.hide_render=True; t.display_type='WIRE'
hold=box('Hold 64 x 14 x 6.5 m',20,84.6,-7,7,3,9.5,D,'Cutters'); door=box('Ramp opening',84.4,99,-7,7,1.5,9.3,D,'Cutters')
def half(x,z,gap=.35):
    t,b,w=lerp(top,x)-gap,lerp(bot,x)+gap,lerp(wid,x)-gap; q=(z-(t+b)/2)/((t-b)/2)
    return 0 if abs(q)>=1 or w<=0 else w*(1-abs(q)**(2/.62))**(.62/2)
fx=[3.2,4.5,6,8,10,12,14,16,18,19.6]; fz=[4.6,5.4,6.2,7,7.8,8.6,9.4,10.2,11]; v=[];f=[]
for x in fx:
    hi=min(11,lerp(top,x)-.4); zs=[4.6+(hi-4.6)*i/8 for i in range(9)]
    v+=[(x,-max(half(x,z),.05),z) for z in zs]+[(x,max(half(x,z),.05),z) for z in zs[::-1]]
f=[(j*18+i,j*18+(i+1)%18,(j+1)*18+(i+1)%18,(j+1)*18+i) for j in range(len(fx)-1) for i in range(18)]+[tuple(range(18)),tuple((len(fx)-1)*18+i for i in range(18))]
front=mesh('Front room',v,f,D,'Cutters')
for o in(hull,wing): cut(o,hold); cut(o,door)
cut(hull,front)
fans=[(53,12.8),(70,27)]
for x,y in fans:
    for s in(-1,1):
        t=cyl('Fan duct',(x,s*y,8.5),5.5,14,'z',D,'Cutters',64); cut(wing,t); cut(hull,t); z=8.6
        bm=bmesh.new(); bmesh.ops.create_cone(bm,cap_ends=False,segments=64,radius1=5.5,radius2=5.5,depth=lerp(TH,y)*.86); me=bpy.data.meshes.new('ring'); bm.to_mesh(me); bm.free(); o=put(me,'Fan duct wall 11 m',D,'Lift fans'); o.location=(x,s*y,z)
        cyl('Fan hub',(x,s*y,z),1.1,2,'z',O,'Lift fans')
        for i in range(12): b=box('Blade',.8,5.35,-.42,.42,-.09,.09,I,'Lift fans'); b.location=(x,s*y,z); b.rotation_euler=(.45,0,i*math.pi/6)
for s in(-1,1):
    for i,y in enumerate((12.7,16.3)):
        for j,z in enumerate((6.7,10.2)): cyl(f'Engine {1+i+2*j+(4 if s>0 else 0)}, 1.65 MN',(88,s*y,z),1.7,26,'x',G,'Engines'); cyl('Intake',(74.95,s*y,z),1.45,.2,'x',D,'Engines'); cyl('Nozzle',(102,s*y,z),1.5,2.4,'x',D,'Engines',40,1.15)
    box('Engine mount',77,97,min(s*8.5,s*17),max(s*8.5,s*17),7.9,9.0,G,'Engines')
    q=[(84,s*7.5,11),(100,s*7.5,10.6),(103,s*11.5,21.5),(95.5,s*11.5,21.5)]; o=mesh('Fin',q+[(x,y+.55,z) for x,y,z in q],[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)],G,'Hull')
# 96 wheels: 4 rows of 20 main, 16 nose
for r,y in enumerate((-7.6,-6.2,6.2,7.6)):
    for i in range(20): cyl('Main wheel',(40+i*1.75,y,.72),.72,.62,'y',D,'96 wheels',20)
for y in(-3.4,-2.2,2.2,3.4):
    for i in range(4): cyl('Nose wheel',(12+i*1.75,y,.72),.72,.62,'y',D,'96 wheels',20)
for y in(-6.9,6.9): box('Main gear beam',39.5,74,y-.35,y+.35,.7,2.6,G,'96 wheels')
for y in(-2.8,2.8): box('Nose gear beam',11.5,17.8,y-.35,y+.35,.7,3,G,'96 wheels')
r=box('Rear ramp',0,13.6,-6.9,6.9,-.25,0,F,'Hold'); r.location=(84.5,0,3); r.rotation_euler=(0,math.atan2(2.85,13.3),0)
box('Hold floor',20,84.6,-7,7,2.9,3.02,F,'Hold')
for y in(-6.6,6.6): box('Crane rail',20.5,97,y-.15,y+.15,9.1,9.4,O,'Roof cranes')
for i,x in enumerate((62,79)): box(f'Crane bridge {i+1}, 40 t',x-1,x+1,-6.7,6.7,8.5,9.1,O,'Roof cranes'); box('Hoist',x-.6,x+.6,-.7,.7,8.0,8.5,O,'Roof cranes'); box('Cable',x-.05,x+.05,-.05,.05,5.6 if i==0 else 5.4,8.0,O,'Roof cranes'); box('Pallet on the hook',x-1.8,x+1.8,-1.3,1.3,3.9 if i==0 else 3.7,5.6 if i==0 else 5.4,C,'Cargo')
for nme,z,x0 in(('Deck 1 cockpit and command',4.6,4.2),('Deck 2 passengers and lounge',6.8,7.4),('Deck 3 crew, cranes and guns',9.0,14)):
    X=[x0+(19.7-x0)*i/10 for i in range(11)]; e=[(x,half(x,z+.06,.3)) for x in X]; ring=[(x,-w) for x,w in e]+[(x,w) for x,w in e[::-1]]; m_=len(ring)
    mesh(nme,[(x,y,z) for x,y in ring]+[(x,y,z+.12) for x,y in ring],[tuple(range(m_)),tuple(range(m_,2*m_))]+[(i,(i+1)%m_,m_+(i+1)%m_,m_+i) for i in range(m_)],F,'Three decks')
box('Front wall of hold',19.7,19.95,-6.9,6.9,3,10.6,I,'Three decks'); box('Cockpit and command wall',10.4,10.55,-3.6,3.6,4.7,6.8,I,'Three decks')
box('Command table',12.4,16,-1,1,4.72,5.2,O,'Three decks'); [box('Command console',11,18.5,y-.35,y+.35,4.72,5.5,D,'Three decks') for y in(-3.4,3.4)]
for i in range(9):
    for y in(-3.4,-2.7,-2,-.9,.9,2,2.7,3.4): box('Seat',8.4+i*.75,8.8+i*.75,y-.22,y+.22,6.92,7.5,D,'Three decks')
for y in(-3.6,0,3.6): cyl('Lounge table',(17,y,7.2),.7,.55,'z',O,'Three decks')
for i in range(3): [box('Bunk',14.6+i*1.4,15.7+i*1.4,y-.4,y+.4,9.12,9.6,O,'Three decks') for y in(-4,4)]
def kerbal(x,y,z): cyl('Kerbal 0.75 m',(x,y,z+.25),.17,.5,'z',K,'Kerbals for scale',14); cyl('Kerbal head',(x,y,z+.6),.2,.3,'z',K,'Kerbals for scale',14)
for p in((5.4,-.7,4.72),(5.4,.7,4.72),(11.8,-1.6,4.72),(14,-1.7,4.72),(16.6,0,4.72),(16,-2.6,6.92),(18.2,-1.2,6.92),(18.6,-1.5,9.12),(24,-4.5,3.02),(43,-4.8,3.02),(60,-4.6,3.02),(100,-9,0),(101,-8.4,0),(-3,-2,0)): kerbal(*p)
def tank(x,y): box('Tank hull 8.5 x 4 m',x,x+7.2,y-1.9,y+1.9,3.25,4.4,C,'Cargo'); box('Turret',x+2.2,x+5.2,y-1.2,y+1.2,4.4,5.3,C,'Cargo'); cyl('Barrel',(x+.2,y,4.85),.13,4,'x',C,'Cargo',12)
for x in(22,31.5,41): tank(x,-2.6); tank(x,2.6)
for i in range(3):
    for y in(-3.6,0,3.6):
        box('Pallet stack',50.8+i*3.7,54+i*3.7,y-1.5,y+1.5,3.1,5,C,'Cargo'); i<2 and box('Pallet stack, upper',50.8+i*3.7,54+i*3.7,y-1.5,y+1.5,5.05,6.9,C,'Cargo')
for x,z,s in((30,13,1),(80,13,1),(28,1.9,-1),(80,1.9,-1)): cyl('Gun turret',(x,0,z+.3*s),1,1,'z',O,'Defence'); cyl('Gun',(x-1.6,0,z+.5*s),.11,2.6,'x',D,'Defence',12)
for y in(-4,4): box('Interceptor bay',30,35,y-1,y+1,2.05,2.25,O,'Defence')
v=[(1.9,-1.5,6.65),(1.9,1.5,6.65),(4.2,2.7,8.1),(4.2,-2.7,8.1)]; mesh('Cockpit window',[(x-.12,y,z+.12) for x,y,z in v]+[(x+.4,y,z-.5) for x,y,z in v],[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)],W,'Hull')
def label(s,p,size,rot): c=bpy.data.curves.new('dim '+s,'FONT'); c.body=s; c.size=size; c.align_x='CENTER'; o=bpy.data.objects.new('dim '+s,c); c.materials.append(LINE); coll('Dimensions').objects.link(o); o.location=p; o.rotation_euler=rot
def bar(a,b): 
    a,b=Vector(a),Vector(b); o=cyl('dim line',(a+b)/2,.12,(b-a).length,'z',LINE,'Dimensions',8); o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler()
bar((0,-56,.1),(104,-56,.1)); label('104 m',(52,-61,.1),5,(0,0,0)); bar((112,-50,.1),(112,50,.1)); label('100 m',(114,0,.1),5,(0,0,math.pi/2))
[bar((x,-58,.1),(x,-54,.1)) for x in(0,104)]; [bar((110,y,.1),(114,y,.1)) for y in(-50,50)]
g=box('Ground',-400,500,-450,450,-.3,-.02,GR,'Ground')
bpy.ops.wm.save_as_mainfile(filepath='D:/KSP_Dev/blender/strato2/Stratolifter 2 block model.blend')
g.hide_viewport=False
# pictures
sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=24; w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; b=next(q for q in w.node_tree.nodes if q.type=='BACKGROUND'); b.inputs[0].default_value=(.72,.78,.86,1); b.inputs[1].default_value=.5; sc.view_settings.view_transform='Standard'
l=bpy.data.lights.new('sun','SUN'); l.energy=1.9; l.angle=.03; o=bpy.data.objects.new('sun',l); o.rotation_euler=(.75,-.45,.2); sc.collection.objects.link(o)
c=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_end=3000; sc.render.resolution_x,sc.render.resolution_y=1400,788
def shot(n,p,t,L,ortho=None):
    p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=L; c.data.type='ORTHO' if ortho else 'PERSP'; c.data.ortho_scale=ortho or 1; sc.render.filepath=f'D:/KSP_Dev/blender/strato2/{n}.png'; bpy.ops.render.render(write_still=True)
shot('1_front',(-52,-68,36),(50,0,3),37); shot('2_rear',(142,-46,17),(80,0,7),34)
c.rotation_euler=(0,0,0); shot('3_top',(54,-4,300),(54,-4,0),50,205)
halfc=box('Half cut',-5,110,-60,-.01,-1,30,D,'Cutters')
for o in(hull,wing): cut(o,halfc)
for n_ in('Engines','Lift fans','Dimensions','Defence'):
    for o in cols[n_].objects:
        if o.matrix_world.translation.y<0 or n_=='Dimensions': o.hide_render=True
for o in cols['96 wheels'].objects:
    if o.matrix_world.translation.y<0: o.hide_render=True
for o in bpy.data.objects:
    if o.name.startswith('Fin') and min(v.co.y for v in o.data.vertices)<0: o.hide_render=True
    if o.name in('Main gear beam','Nose gear beam'): o.hide_render=True
    if o.name in('Engine mount','Crane rail') and min(v.co.y for v in o.data.vertices)<0: o.hide_render=True
shot('4_cutaway',(51,-130,17),(52,0,8),42); shot('5_decks',(10.5,-34,12),(11.5,0,7.2),46)
print('DONE')
