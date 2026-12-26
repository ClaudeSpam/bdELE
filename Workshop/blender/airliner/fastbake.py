"""Same maps as kit.finish, but each map is baked once on a joined copy instead of once per piece."""
import bpy,math,numpy as np,kit
from mathutils import Matrix
def finish(name,size,here,samples=10,ao=.5,bevel=.012,scale=None,island=.0025,away={},soft=2):
    objs=[]
    for g,l in kit.OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]; len(l)>1 and bpy.ops.object.join(); o=l[0]; o.name=g; objs.append(o); m=o.modifiers.new('t','TRIANGULATE'); m.keep_custom_normals=True; bpy.ops.object.modifier_apply(modifier='t')
    bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(50),island_margin=island,scale_to_bounds=False); bpy.ops.object.mode_set(mode='OBJECT')
    for o in objs:
        k=(scale or {}).get(o.name,1); uv=o.data.uv_layers.active.data; a=np.empty(len(uv)*2,np.float32); uv.foreach_get('uv',a); uv.foreach_set('uv',a*k)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(margin=island,rotate=True); bpy.ops.object.mode_set(mode='OBJECT'); bpy.ops.wm.save_as_mainfile(filepath=here+f'/{name}.blend'); print('UV done',flush=True)
    def joined(off):
        c=[]
        for o in objs:
            n=o.copy(); n.data=o.data.copy(); n.data.transform(Matrix.Translation(away.get(o.name,(0,0,0)) if off else (0,0,0))); bpy.context.collection.objects.link(n); c.append(n)
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in c]; bpy.context.view_layer.objects.active=c[0]; bpy.ops.object.join(); return c[0]
    J=[joined(0),joined(1)]; [setattr(o,'hide_render',True) for o in objs]; sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.render.bake.margin=6; sc.world=bpy.data.worlds.new('w'); maps={}
    for kind in('pos','nrm','id','ao','bev'):
        hi=kind in('ao','bev'); z=size//soft if hi else size; img=bpy.data.images.new(kind,z,z,float_buffer=True,is_data=True); me,ot=(J[1],J[0]) if hi else (J[0],J[1])
        for m in bpy.data.materials:
            if 'id' not in m: continue
            m.use_nodes=True; nt=m.node_tree; nt.nodes.clear(); out=nt.nodes.new('ShaderNodeOutputMaterial'); em=nt.nodes.new('ShaderNodeEmission')
            if kind in('pos','nrm'): g=nt.nodes.new('ShaderNodeNewGeometry'); nt.links.new(g.outputs['Position' if kind=='pos' else 'Normal'],em.inputs[0])
            elif kind=='id': em.inputs[0].default_value=(m['id']+1,0,0,1)
            elif kind=='ao': g=nt.nodes.new('ShaderNodeAmbientOcclusion'); g.samples=8; g.inputs['Distance'].default_value=ao; nt.links.new(g.outputs['AO'],em.inputs[0])
            if kind=='bev': b=nt.nodes.new('ShaderNodeBsdfDiffuse'); v=nt.nodes.new('ShaderNodeBevel'); v.samples=6; v.inputs[0].default_value=bevel; nt.links.new(v.outputs[0],b.inputs['Normal']); nt.links.new(b.outputs[0],out.inputs[0])
            else: nt.links.new(em.outputs[0],out.inputs[0])
            t=nt.nodes.new('ShaderNodeTexImage'); t.image=img; nt.nodes.active=t
        ot.hide_render=True; me.hide_render=False; bpy.ops.object.select_all(action='DESELECT'); me.select_set(True); bpy.context.view_layer.objects.active=me; sc.cycles.samples=samples if hi else 1
        bpy.ops.object.bake(type='NORMAL' if kind=='bev' else 'EMIT'); a=np.empty(z*z*4,np.float32); img.pixels.foreach_get(a); a=a.reshape(z,z,4)[::-1,:,:3]; k=size//z; maps[kind]=a.repeat(k,0).repeat(k,1) if k>1 else a; print('BAKED',kind,flush=True)
    np.savez(here+f'/{name}_maps.npz',ids=np.array(kit.IDS),**{k:v.astype(np.float32 if k=='pos' else np.float16) for k,v in maps.items()}); print('BAKE done',name,flush=True)
