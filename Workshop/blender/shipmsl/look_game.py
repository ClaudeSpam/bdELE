# one picture of the finished paint, straight from the game sheet, with the old cell opening drawn round each tail
import bpy,math; from mathutils import Vector; H='D:/KSP_Dev/blender/shipmsl/'; bpy.ops.wm.open_mainfile(filepath=H+'game.blend'); sc=bpy.context.scene; im=bpy.data.images.load(H+'ShipMissiles.png'); im.alpha_mode='CHANNEL_PACKED'
m=bpy.data.materials.new('g'); m.use_nodes=True; n=m.node_tree; b=next(q for q in n.nodes if q.type=='BSDF_PRINCIPLED'); t=n.nodes.new('ShaderNodeTexImage'); t.image=im; n.links.new(t.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.45
for nm,x in(('ZenithMesh',-.5),('PikeMesh',.5)):
    o=bpy.data.objects[nm]; o.location=(x,0,0); o.data.materials.clear(); o.data.materials.append(m)
[bpy.data.objects.remove(o) for o in list(bpy.data.objects) if o.type in('LIGHT','CAMERA')]
def sun(r,e): L=bpy.data.lights.new('s','SUN'); L.energy=e; o=bpy.data.objects.new('s',L); o.rotation_euler=r; sc.collection.objects.link(o)
sun((.9,.1,.6),3.2); sun((1.2,0,-1.2),1); w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.35,.45,.55,1); w.node_tree.nodes['Background'].inputs[1].default_value=.8
c=bpy.data.cameras.new('c'); c.lens=50; o=bpy.data.objects.new('c',c); sc.collection.objects.link(o); sc.camera=o; o.location=(3.4,-7.6,3.2); o.rotation_euler=(Vector((0,0,2.0))-o.location).to_track_quat('-Z','Y').to_euler()
sc.render.engine='CYCLES'; sc.cycles.samples=32; sc.cycles.use_denoising=True; sc.render.resolution_x=900; sc.render.resolution_y=1100; sc.view_settings.view_transform='Standard'; sc.render.filepath=H+'game_look.png'; bpy.ops.render.render(write_still=True)
