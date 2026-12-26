# joins each approved missile into one mesh, one shared 1024 sheet, bakes colour, shine and soft shade. Reads quick.blend, writes game.blend + b_*.png
import bpy,math,json
H='D:/KSP_Dev/blender/shipmsl/'; bpy.ops.wm.open_mainfile(filepath=H+'quick.blend'); sc=bpy.context.scene; vl=bpy.context.view_layer
#        sRGB 0-255, shine
PAL={'body':((203,208,212),.30),'dark':((66,72,78),.22),'nose':((234,236,237),.38),'nozzle':((82,78,74),.55),'band':((216,162,38),.28),'window':((16,24,30),.85)}
lin=lambda c:tuple((v/255/12.92 if v<=10 else ((v/255+.055)/1.055)**2.4) for v in c); out=[]; info={}
for name,s in(('Zenith',-1),('Pike',1)):
    L=[o for o in vl.objects if o.type=='MESH' and o not in out and (o.matrix_world@o.data.vertices[0].co).x*s>0]; dg=bpy.context.evaluated_depsgraph_get(); new=[]
    for o in L:
        me=bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(o.matrix_world); q=bpy.data.objects.new('t',me); sc.collection.objects.link(q); new.append(q)
        if o.matrix_world.determinant()<0: me.flip_normals()
    bpy.ops.object.select_all(action='DESELECT'); [q.select_set(True) for q in new]; vl.objects.active=new[0]; bpy.ops.object.join(); o=vl.objects.active; o.name=o.data.name=name+'Mesh'
    b=__import__('bmesh').new(); b.from_mesh(o.data); __import__('bmesh').ops.triangulate(b,faces=[f for f in b.faces if len(f.verts)>4]); b.to_mesh(o.data); b.free()
    k=.98 if name=='Zenith' else 1.
    for v in o.data.vertices: v.co=((v.co.x-s*.55)*k,v.co.y*k,v.co.z)
    o.location.x=s*3; out.append(o); c=[v.co for v in o.data.vertices]; o.data.calc_loop_triangles(); info[name]=dict(tris=len(o.data.loop_triangles),half=max(max(abs(v.x),abs(v.y)) for v in c),lo=min(v.z for v in c),hi=max(v.z for v in c),mats=[m.name for m in o.data.materials])
for o in list(bpy.data.objects):
    if o not in out: bpy.data.objects.remove(o)
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in out]; vl.objects.active=out[0]
for o in out:
    while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
    o.data.uv_layers.new(name='uv')
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(60),island_margin=.004,area_weight=.6); bpy.ops.object.mode_set(mode='OBJECT')
sc.render.engine='CYCLES'; sc.cycles.device='CPU'; sc.render.bake.margin=6; sc.view_settings.view_transform='Standard'
mats={m for o in out for m in o.data.materials}
def bake(tag,kind,val,n):
    im=bpy.data.images.new(tag,1024,1024,float_buffer=False); im.colorspace_settings.name='sRGB' if tag=='col' else 'Non-Color'
    for m in mats:
        nt=m.node_tree; t=nt.nodes.get('BK') or nt.nodes.new('ShaderNodeTexImage'); t.name='BK'; t.image=im; nt.nodes.active=t
        if val: e=nt.nodes.get('EM') or nt.nodes.new('ShaderNodeEmission'); e.name='EM'; e.inputs[0].default_value=(*val(m),1); op=next(q for q in nt.nodes if q.type=='OUTPUT_MATERIAL'); nt.links.new(e.outputs[0],op.inputs[0])
    sc.cycles.samples=n; bpy.ops.object.bake(type=kind); im.filepath_raw=H+f'b_{tag}.png'; im.file_format='PNG'; im.save()
get=lambda m:PAL.get(m.name.split('.')[0],((120,124,128),.35))
bake('col','EMIT',lambda m:lin(get(m)[0]),1); bake('spec','EMIT',lambda m:(get(m)[1],)*3,1); bake('ao','AO',None,48)
bpy.ops.wm.save_as_mainfile(filepath=H+'game.blend'); json.dump(info,open(H+'game.json','w')); print('INFO',info)
