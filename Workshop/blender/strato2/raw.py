"""Geometry without the bake, to try the exporter. args: ext|int"""
import sys,os,bpy; H=os.path.dirname(os.path.abspath(__file__)); W=sys.argv[-1]; s=open(H+'/game.py').read(); s=s[:s.index("if 'dry' in A")]; __file__=H+'/game.py'; exec(s)
for g,l in kit.OBJ.items():
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]
    if len(l)>1: bpy.ops.object.join()
    o=bpy.context.view_layer.objects.active; o.name=g; import bmesh; o.data.shade_smooth(); bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm,faces=bm.faces); bm.to_mesh(o.data); bm.free(); o.data.uv_layers.new(name='UVMap') if not o.data.uv_layers else None
bpy.ops.wm.save_as_mainfile(filepath=f'{H}/raw/{W}.blend')
