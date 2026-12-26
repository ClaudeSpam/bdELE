import bpy,sys; from mathutils import Vector; H='D:/KSP_Dev/blender/fighter'; bpy.ops.wm.open_mainfile(filepath=H+'/cockpit.blend'); sc=bpy.context.scene; import json
J=json.load(open(H+'/cockpit.json'))
for n,(c,q) in J['place'].items(): o=bpy.data.objects[n]; o.location=(0,0,0)
im=bpy.data.images.load(H+'/FtrCab.png'); mt=bpy.data.materials.new('t'); mt.use_nodes=True; N=mt.node_tree; b=next(n for n in N.nodes if n.type=='BSDF_PRINCIPLED'); t=N.nodes.new('ShaderNodeTexImage'); t.image=im; N.links.new(t.outputs[0],b.inputs['Base Color'])
for o in bpy.data.objects:
    if o.type=='MESH':
        for i in range(max(1,len(o.data.materials))):
            if len(o.data.materials): o.data.materials[i]=mt
            else: o.data.materials.append(mt)
        print(o.name,tuple(round(v,2) for v in o.bound_box[0]),tuple(round(v,2) for v in o.bound_box[6]))
sc.render.engine='BLENDER_EEVEE'; w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; next(n for n in w.node_tree.nodes if n.type=='BACKGROUND').inputs[0].default_value=(1,1,1,1)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_start=.02; sc.render.resolution_x,sc.render.resolution_y=1000,700
for n,p,t,L in(('a',(0,2.70,.62),(0,3.4,.30),16),('b',(0,1.2,1.7),(0,2.9,.1),35)):
    p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=L; sc.render.filepath=f'{H}/c_{n}.png'; bpy.ops.render.render(write_still=True)
