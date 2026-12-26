import bpy,sys,os,math; from mathutils import Vector,Matrix; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from shape import *
a=sys.argv[sys.argv.index('--')+1:]; CW=a[0]; FOLD=a[1]=='1'; OPEN=a[2]=='1'; src=open(H+'/../tank/pv.py').read(); bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
exec(src[src.index('def mat(tx):'):src.index('ME={}')]); ME={}
gm=bpy.data.materials.new('glass'); gm.use_nodes=True; b=next(n for n in gm.node_tree.nodes if n.type=='BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value=(.20,.13,.05,1); b.inputs['Roughness'].default_value=.06; b.inputs['Alpha'].default_value=.62; gm.surface_render_method='BLENDED'
for f,t in(('body','HeliBody'),('rotor','HeliRotor')):
    m=mat(t+('' if CW=='Black' else CW))
    with bpy.data.libraries.load(f'{H}/{f}.blend') as (s,d): d.objects=[o for o in s.objects]
    for o in d.objects:
        if o and o.type=='MESH': o.data.materials.clear(); o.data.materials.append(gm if o.name.startswith('glass') else m); ME[o.name]=o.data
def put(n,M): o=bpy.data.objects.new(n,ME[n]); o.matrix_world=M; sc.collection.objects.link(o)
T=lambda *p:Matrix.Translation(p); R=lambda d,ax:Matrix.Rotation(math.radians(d),4,ax)
[put(n,T(0,0,0)) for n in('Body','LampF','LampR','wellC')]
for g,hy in(('G',2.6),('P',1.0)):
    hx,hz=.68,2.08; M=T(hx,hy,hz)@R(70 if OPEN else 0,'Y')@T(-hx,-hy,-hz); put('can'+g,M); put('glass'+g,M)
for s,n in((1,'R'),(-1,'L')):
    put('bay'+n,T(s*1.262,-.57,.80)@R(s*(105 if OPEN else 0),'Y')); fl=R(0 if s>0 else 180,'Z')
    M=T(s*MG[0],MG[1],MG[2]); q=bpy.data.objects.new('leg',ME['leg']); q.matrix_world=M@Matrix.Diagonal((s,1,1,1)); sc.collection.objects.link(q); put('wheel',T(s*(MW[0]+.16),MW[1],MG[3])@fl)
put('legT',T(*TG[:3])); put('wheelT',T(0,TW,TG[3])); put('fan',T(0,FY,FZ)); put('sight',T(0,SY,SZ)@R(-6,'X')); Y=T(0,GY,GZ)@R(12,'Z'); put('gunyaw',Y); Q=Y@T(0,0,-GP)@R(-7,'X'); put('gunpit',Q); put('barrels',Q@T(0,.36,0))
Z=T(0,RY,RZ); [put(n,Z) for n in('mast','hub','dome')]; put('eye',Z@T(0,.40,DOME-.235))
for k in range(NB):
    az=360/NB*k; M=Z@R(az,'Z')@T(0,HIN,HUBZ)
    if FOLD: d=(180-az+180)%360-180; d+={0:0}.get(k,0); M=M@R(d*.955,'Z')
    put('blade',M)
z=float(1.92+(1.70-1.92)*(P2-.8)/1.28)-.235
km=bpy.data.materials.new('msl'); km.use_nodes=True; next(n for n in km.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.03,.03,.03,1); ym=km.copy(); next(n for n in ym.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.8,.5,.05,1)
def tube(c,r,l,m): bpy.ops.mesh.primitive_cylinder_add(vertices=20,radius=r,depth=l,location=c,rotation=(math.pi/2,0,0)); bpy.context.object.data.materials.append(m)
for s in(1,-1):
    for q in(1,-1):
        for k in range(2): c=(s*P2+q*.155,PYL,z-.062-.265*k-.095); tube(c,.082,1.5,km); tube((c[0],PYL+.45,c[2]),.084,.05,ym)
    tube((s*P1,PYL,1.61-.24),.19,1.4,km)
exec(src[src.index("sc.render.engine="):])
