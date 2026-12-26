"""Shared kit for KSP parts: simple shapes with a paint id per face, one atlas, and position/normal/AO/id maps for painting in numpy.
Blender axes: x right, y forward, z up, metres."""
import bpy,bmesh,math,os,numpy as np
from mathutils import Vector,Matrix
IDS=[]; OBJ={}
def start(): bpy.ops.wm.read_factory_settings(use_empty=True); IDS.clear(); OBJ.clear()
def mat(id):
    if id not in IDS:
        IDS.append(id); m=bpy.data.materials.new(id); m['id']=IDS.index(id)
    return bpy.data.materials[id]
def add(group,bm,id,sharp=35,xf=None):
    """Adds a bmesh to a named group (one KSP mesh). id: paint name, or a function(face)->name."""
    if xf: bm.transform(xf)
    bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); bm.normal_update()
    me=bpy.data.meshes.new('t'); names=[]
    for f in bm.faces:
        n=id(f) if callable(id) else id
        if n not in names: names.append(n)
        f.material_index=names.index(n); f.smooth=True
    bm.to_mesh(me); bm.free(); [me.materials.append(mat(n)) for n in names]; me.set_sharp_from_angle(angle=math.radians(sharp))
    o=bpy.data.objects.new(group,me); bpy.context.collection.objects.link(o); OBJ.setdefault(group,[]).append(o); return o
def box(group,c,s,id,bevel=0,rot=None,taper=None,open_=()):
    """c centre, s full size. taper=(sx,sy) scales the top. open_: sides to leave out, e.g. '-z'."""
    bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1)
    for v in bm.verts:
        if taper and v.co.z>0: v.co.x*=taper[0]; v.co.y*=taper[1]
        v.co=Vector(v.co[i]*s[i] for i in range(3))
    if bevel: bmesh.ops.bevel(bm,geom=bm.edges[:],offset=bevel,segments=1,affect='EDGES',profile=.5)
    bm.normal_update()
    for o in open_:
        ax='xyz'.index(o[1]); sg=1 if o[0]=='+' else -1; bmesh.ops.delete(bm,geom=[f for f in bm.faces if f.normal[ax]*sg>.9],context='FACES')
    return add(group,bm,id,xf=Matrix.Translation(c)@(Matrix.Rotation(math.radians(rot[1]),4,rot[0]) if rot else Matrix()))
def cyl(group,a,b,r,id,n=16,r2=None,caps=True,sharp=35):
    a,b=Vector(a),Vector(b); d=b-a; bm=bmesh.new()
    bmesh.ops.create_cone(bm,cap_ends=caps,segments=n,radius1=r,radius2=r if r2 is None else r2,depth=d.length)
    return add(group,bm,id,sharp,Matrix.Translation((a+b)/2)@d.to_track_quat('Z','Y').to_matrix().to_4x4())
def lathe(group,prof,id,n=32,axis='X',at=(0,0,0),sharp=35,flip=False):
    """prof: [(along,radius)], spun round the axis."""
    bm=bmesh.new(); R=[]
    for u,r in prof:
        R.append([bm.verts.new((u,r*math.cos(2*math.pi*i/n),r*math.sin(2*math.pi*i/n))) for i in range(n)])
    for p,q in zip(R,R[1:]):
        for i in range(n): f=[p[i],p[(i+1)%n],q[(i+1)%n],q[i]]; bm.faces.new(f if flip else f[::-1])
    return add(group,bm,id,sharp,Matrix.Translation(at)@(Matrix() if axis=='X' else Matrix.Rotation(math.pi/2,4,'Z') if axis=='Y' else Matrix.Rotation(-math.pi/2,4,'Y')))
def loft(group,rings,id,closed=True,cap0=False,cap1=False,sharp=35,flip=False,skip=None):
    bm=bmesh.new(); R=[[bm.verts.new(p) for p in r] for r in rings]; n=len(rings[0])
    for i,(p,q) in enumerate(zip(R,R[1:])):
        for j in range(n if closed else n-1):
            if skip and skip(i,j): continue
            f=[p[j],p[(j+1)%n],q[(j+1)%n],q[j]]
            if len({tuple(round(c,5) for c in v.co) for v in f})<3: continue
            bm.faces.new(f[::-1] if flip else f)
    if cap0: bm.faces.new(R[0] if flip else R[0][::-1])
    if cap1: bm.faces.new(R[-1][::-1] if flip else R[-1])
    if cap0 and cap1: bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    return add(group,bm,id,sharp)
def rrect(hw,yb,yf,rf,rb,z,k=5):
    """Rounded rectangle ring, counter-clockwise from above."""
    out=[]
    for cx,cy,r,a0 in((hw-rf,yf-rf,rf,0),(-hw+rf,yf-rf,rf,90),(-hw+rb,yb+rb,rb,180),(hw-rb,yb+rb,rb,270)):
        for i in range(k+1): a=math.radians(a0+90*i/k); out.append((cx+r*math.cos(a),cy+r*math.sin(a),z))
    return out
def finish(name,size=2048,here='.',samples=24,ao=.5,bevel=.012,scale=None,island=.0025,away={},soft=1):
    """Joins each group, unwraps everything into one atlas and bakes the maps. scale: group -> relative texel size."""
    objs=[]
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]
        if len(l)>1: bpy.ops.object.join()
        o=l[0]; o.name=g; objs.append(o); mod=o.modifiers.new('t','TRIANGULATE'); mod.keep_custom_normals=True; bpy.ops.object.modifier_apply(modifier='t')
    bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(50),island_margin=island,scale_to_bounds=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    if scale:
        for o in objs:
            k=scale.get(o.name,1)
            for d in o.data.uv_layers.active.data: d.uv*=k
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(margin=island,rotate=True); bpy.ops.object.mode_set(mode='OBJECT')
    for o in objs: o.location=away.get(o.name,(0,0,0))
    sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.samples=samples; sc.render.bake.margin=6
    w=bpy.data.worlds.new('w'); sc.world=w
    imgs={}
    def prep(kind):
        z=size//soft if kind in('ao','bev') else size; img=bpy.data.images.new(kind,z,z,float_buffer=True,is_data=True); imgs[kind]=img
        for m in bpy.data.materials:
            if 'id' not in m: continue
            m.use_nodes=True; nt=m.node_tree; nt.nodes.clear(); out=nt.nodes.new('ShaderNodeOutputMaterial'); em=nt.nodes.new('ShaderNodeEmission')
            if kind=='pos': g=nt.nodes.new('ShaderNodeNewGeometry'); nt.links.new(g.outputs['Position'],em.inputs[0])
            elif kind=='nrm': g=nt.nodes.new('ShaderNodeNewGeometry'); nt.links.new(g.outputs['Normal'],em.inputs[0])
            elif kind=='id': em.inputs[0].default_value=(m['id']+1,0,0,1)
            elif kind=='ao': g=nt.nodes.new('ShaderNodeAmbientOcclusion'); g.samples=8; g.inputs['Distance'].default_value=ao; nt.links.new(g.outputs['AO'],em.inputs[0])
            if kind=='bev':
                b=nt.nodes.new('ShaderNodeBsdfDiffuse'); v=nt.nodes.new('ShaderNodeBevel'); v.samples=6; v.inputs[0].default_value=bevel; nt.links.new(v.outputs[0],b.inputs['Normal']); nt.links.new(b.outputs[0],out.inputs[0])
            else: nt.links.new(em.outputs[0],out.inputs[0])
            t=nt.nodes.new('ShaderNodeTexImage'); t.image=img; nt.nodes.active=t
    bpy.ops.object.select_all(action='SELECT'); bpy.context.view_layer.objects.active=objs[0]; maps={}
    for kind in('pos','nrm','id','ao','bev'):
        prep(kind); sc.cycles.samples=samples if kind in('ao','bev') else 1
        bpy.ops.object.bake(type='NORMAL' if kind=='bev' else 'EMIT'); z=imgs[kind].size[0]; a=np.empty(z*z*4,np.float32); imgs[kind].pixels.foreach_get(a); a=a.reshape(z,z,4)[::-1,:,:3]; maps[kind]=a.repeat(size//z,0).repeat(size//z,1) if z<size else a; print('BAKED',kind,flush=True)
    np.savez(here+f'/{name}_maps.npz',ids=np.array(IDS),**{k:v.astype(np.float16) for k,v in maps.items()}); bpy.ops.wm.save_as_mainfile(filepath=here+f'/{name}.blend')
    print('KIT',name,{o.name:len(o.data.polygons) for o in objs},'total',sum(len(o.data.polygons) for o in objs))
