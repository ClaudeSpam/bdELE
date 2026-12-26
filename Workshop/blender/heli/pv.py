import bpy,sys,os,math; from mathutils import Vector,Matrix; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from shape import *; HX,HZ=__import__('json').load(open(H+'/hinge.json'))
a=sys.argv[sys.argv.index('--')+1:]; CW=a[0]; FOLD=a[1]=='1'; OPEN=a[2]=='1'; src=open(H+'/../tank/pv.py').read(); bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
exec(src[src.index('def mat(tx):'):src.index('ME={}')]); ME={}
gm=bpy.data.materials.new('glass'); gm.use_nodes=True; b=next(n for n in gm.node_tree.nodes if n.type=='BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value=(.05,.035,.015,1); b.inputs['Roughness'].default_value=.06; b.inputs['Alpha'].default_value=.90; gm.surface_render_method='BLENDED'
for f,t in(('body','HeliBody'),('rotor','HeliRotor')):
    m=mat(t+('' if CW=='Black' else CW))
    with bpy.data.libraries.load(f'{H}/{f}.blend') as (s,d): d.objects=[o for o in s.objects]
    for o in d.objects:
        if o and o.type=='MESH': o.data.materials.clear(); o.data.materials.append(gm if o.name.startswith('glass') else m); ME[o.name]=o.data
def put(n,M): o=bpy.data.objects.new(n,ME[n]); o.visible_shadow=not n.startswith('glass'); o.matrix_world=M; sc.collection.objects.link(o)
T=lambda *p:Matrix.Translation(p); R=lambda d,ax:Matrix.Rotation(math.radians(d),4,ax)
UP=a.pop(3)=='1'; hx0,hz0=HX,HZ
[put(n,T(0,0,0)) for n in('Body','LampF','LampR','wellC')]
for g in 'GP': M=T(.70,0,1.70)@R(62 if OPEN else 0,'Y')@T(-.70,0,-1.70); put('can'+g,M); put('glass'+g,M)
DOOR={s:T(s*hx0,0,hz0)@R(-s*(76 if OPEN else 0),'Y') for s in(1,-1)}
for s,n in((1,'R'),(-1,'L')):
    put('bay'+n,DOOR[s])
    if not UP: M=T(s*MG[0],MG[1],MG[2]); q=bpy.data.objects.new('leg',ME['leg']); q.matrix_world=M@Matrix.Diagonal((s,1,1,1)); sc.collection.objects.link(q); put('wheel',T(s*(MW[0]+.14),MW[1],MG[3])@R(0 if s>0 else 180,'Z'))
if not UP: put('legT',T(*TG[:3])); put('wheelT',T(0,TW,TG[3]))
put('fan',T(0,FY,FZ)); put('sight',T(0,SY,SZ)); Y=T(0,GY,GZ)@R(12,'Z'); put('gunyaw',Y); Q=Y@T(0,0,-GP)@R(-3,'X'); put('gunpit',Q); put('barrels',Q@T(0,.36,0))
Z=T(0,RY,RZ); [put(n,Z) for n in('mast','hub','dome')]; put('eye',Z@T(0,.40,DOME-.235))
for k in range(NB):
    az=360/NB*k; M=Z@R(az,'Z')@T(0,HIN,HUBZ)
    if FOLD: d=(180-az+180)%360-180; d+={0:0}.get(k,0); M=M@R(d*.955,'Z')
    put('blade',M)
km=bpy.data.materials.new('msl'); km.use_nodes=True; next(n for n in km.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.03,.03,.03,1); ym=km.copy(); next(n for n in ym.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.8,.5,.05,1)
def tube(c,r,l,m): bpy.ops.mesh.primitive_cylinder_add(vertices=20,radius=r,depth=l,location=c,rotation=(math.pi/2,0,0)); bpy.context.object.data.materials.append(m)
if OPEN:
    for s in(1,-1):
        for k in(.2,.5,.8):
            p=DOOR[s]@Vector((s*(.27*k-.944*.165),-.35,-.77*k-.331*.165)); tube(p,.085,1.55,km); tube((p[0],p[1]+.5,p[2]),.087,.05,ym)
exec(src[src.index("sc.render.engine="):])
