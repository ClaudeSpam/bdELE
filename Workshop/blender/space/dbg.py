import bpy,numpy as np
bpy.ops.wm.open_mainfile(filepath='D:/KSP_Dev/blender/space/Eye.blend')
for o in bpy.data.objects:
    if o.type!='MESH': continue
    u=np.empty(len(o.data.loops)*2,np.float32); l=o.data.uv_layers.active; l.data.foreach_get('uv',u); print(o.name,'hide',o.hide_render,o.hide_get(),[c.name for c in o.users_collection],[(x.name,x.active,x.active_render) for x in o.data.uv_layers],u.min(),u.max(),[(m.name,m.get('id')) for m in o.data.materials][:4])
print([(c.name,c.hide_render) for c in bpy.data.collections],[(i.name,i.size[:],i.has_data) for i in bpy.data.images]); print([ (n.type,n.outputs[0].default_value if n.type=='EMISSION' else '') for n in bpy.data.materials['steel'].node_tree.nodes])
