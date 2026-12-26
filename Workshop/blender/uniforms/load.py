import bpy,json,os,sys,math,numpy as np; from mathutils import Vector,Matrix
H='D:/KSP_Dev/blender/uniforms'
def load(name,skip=('canopy','cargo','jetpack','Parachute','flag','flare','backpack','storage','Storage'),only=None):
    """kerbal body as Blender objects; forward is +y, up is z, like the kit"""
    d=json.load(open(f'{H}/dump/{name}.json')); o={}
    for m in d['meshes']:
        if any(s in m['p'] for s in skip) or (only and not any(s in m['p'] for s in only)): continue
        M=np.array(m['m']).reshape(4,4)
        if 'bind' in m:   # posed by its bones: root <- bone <- bind
            N={}
            for x in d['nodes']: N.setdefault(x['p'].split('/')[-1],np.array(x['m']).reshape(4,4))
            B=[ (N[b]@np.array(k).reshape(4,4)) if b in N else np.eye(4) for b,k in zip(m['bones'],m['bind'])]
            v=np.c_[np.array(m['v']),np.ones(len(m['v']))]; w=np.array(m['w']); out=np.zeros((len(v),4))
            BB=np.array(B)
            for k in range(4): out+=np.einsum('ijk,ik->ij',BB[w[:,2*k].astype(int)],v)*w[:,2*k+1:2*k+2]
            P=out[:,:3]
        else: P=(np.c_[np.array(m['v']),np.ones(len(m['v']))]@M.T)[:,:3]
        P=np.c_[P[:,0],P[:,2],P[:,1]]; t=np.array(m['t']).reshape(-1,3)[:,::-1]
        me=bpy.data.meshes.new(m['p'].split('/')[-1]); me.from_pydata(P.tolist(),[],t.tolist()); uv=me.uv_layers.new()
        if m['uv']:
            for l in me.loops: uv.data[l.index].uv=m['uv'][l.vertex_index]
        me.polygons.foreach_set('use_smooth',[True]*len(me.polygons)); ob=bpy.data.objects.new(me.name,me); ob['path']=m['p']; ob['tex']=m['tex']; ob['on']=m['on']; bpy.context.scene.collection.objects.link(ob); o[m['p']]=ob
    return d,o
def texmat(path,rough=.8):
    m=bpy.data.materials.new(os.path.basename(path)); m.use_nodes=True; n=m.node_tree; b=next(x for x in n.nodes if x.type=='BSDF_PRINCIPLED'); i=n.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(path); i.image.alpha_mode='NONE'; n.links.new(i.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=rough; return m
def flat(c,rough=.6,a=1): 
    m=bpy.data.materials.new('f'); m.use_nodes=True; b=next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=rough; b.inputs['Alpha'].default_value=a; return m
def scene(w=1500,h=900):
    sc=bpy.context.scene; sc.render.engine='BLENDER_EEVEE'; sc.render.resolution_x=w; sc.render.resolution_y=h; sc.view_settings.view_transform='Standard'
    wd=bpy.data.worlds.new('w'); sc.world=wd; wd.use_nodes=True; wd.node_tree.nodes['Background'].inputs[0].default_value=(.42,.5,.6,1); wd.node_tree.nodes['Background'].inputs[1].default_value=.7
    s=bpy.data.objects.new('sun',bpy.data.lights.new('sun','SUN')); s.data.energy=3; s.rotation_euler=(math.radians(50),0,math.radians(-35)); sc.collection.objects.link(s)
    c=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); sc.collection.objects.link(c); sc.camera=c; return sc,c
def aim(c,p,t,lens=60): c.location=p; c.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler(); c.data.lens=lens
