"""hoops.py -- <plane>: the canopy hoops come out of the grey build as solid plates; with see-through glass they must be open frames. Works on the baked file, keeps its layout."""
import bpy,bmesh,sys; pl=sys.argv[sys.argv.index('--')+1]; F=f'D:/KSP_Dev/blender/{pl}/{pl}.blend'; bpy.ops.wm.open_mainfile(filepath=F); sc=bpy.context.scene
if sc.get('hoops'): print('HOOPS already open'); sys.exit()
for g in('Canopy','Windscreen'):
    o=bpy.data.objects[g]; me=o.data; k=[i for i,q in enumerate(me.materials) if q and q.name.split('.')[0]=='panel']; bpy.ops.object.select_all(action='DESELECT')
    band=o.copy(); band.data=me.copy(); sc.collection.objects.link(band); n=[]
    for ob,keep in((o,False),(band,True)):
        b=bmesh.new(); b.from_mesh(ob.data); bmesh.ops.delete(b,geom=[f for f in b.faces if (f.material_index in k)!=keep],context='FACES')
        if keep: bmesh.ops.remove_doubles(b,verts=b.verts[:],dist=1e-5); b.normal_update(); bmesh.ops.delete(b,geom=[f for f in b.faces if abs(f.normal.y)>.93 or f.normal.z<-.4],context='FACES')
        n.append(len(b.faces)); b.to_mesh(ob.data); b.free()
    bpy.context.view_layer.objects.active=band; m=band.modifiers.new('s','SOLIDIFY'); m.thickness=.024; m.offset=-1; m.use_even_offset=True; m.use_rim=True; bpy.ops.object.modifier_apply(modifier='s'); t=band.modifiers.new('t','TRIANGULATE'); bpy.ops.object.modifier_apply(modifier='t'); n.append(len(band.data.polygons))
    [setattr(p,'use_smooth',True) for p in band.data.polygons]; band.data.set_sharp_from_angle(angle=.7); band.select_set(True); o.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.join(); o.name=g; print('HOOPS',g,'glass and hinges',n[0],'band',n[1],'frame',n[2])
sc['hoops']=1; bpy.ops.wm.save_as_mainfile(filepath=F)
