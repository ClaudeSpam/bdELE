"""Textured pictures of the finished ship, same views as look.py. args: prefix views [open]; run from the ship's folder script copy"""
import bpy,sys,os,re; H=os.path.dirname(os.path.abspath(__file__)); A=sys.argv[sys.argv.index('--')+1:]; PRE=A[0]
s=open(H+'/look.py').read(); s=s[:s.index("C=dict(")].replace("/pv_{f}.blend","/{f}.blend").replace("D[o.name.split('.')[0]]=o","D[o.name.split('.')[0]]=o; o['grp']=f"); v=open(H+'/look.py').read(); V_=v[v.index("V=dict("):v.index("for v in sys.argv")]
__file__=H+'/look.py'; exec(s); exec(V_); sc=bpy.context.scene
for f in('hull','house','arms'):
    t=PRE+f.title(); m=bpy.data.materials.new(t); m.use_nodes=True; m.use_backface_culling=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value=.6
    def img(q,cs=None):
        i=nt.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(f'{H}/{t}{q}.png'); i.image.alpha_mode='CHANNEL_PACKED'
        if cs: i.image.colorspace_settings.name=cs
        return i.outputs[0]
    nt.links.new(img(''),b.inputs['Base Color']); nm=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(img('_NRM','Non-Color'),nm.inputs['Color']); nt.links.new(nm.outputs[0],b.inputs['Normal']); nt.links.new(img('_GLOW'),b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value=1
    for o in sc.objects:
        if o.get('grp')==f:
            for sl in o.material_slots: sl.link='OBJECT'; sl.material=m
sc.render.engine='BLENDER_EEVEE'; w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.50,.62,.78,1); bg.inputs[1].default_value=.8; sc.view_settings.view_transform='Standard'
l=bpy.data.lights.new('s','SUN'); l.energy=3; o=bpy.data.objects.new('s',l); o.rotation_euler=(.9,.25,-.35); sc.collection.objects.link(o)
bpy.ops.mesh.primitive_plane_add(size=1500); g=bpy.data.materials.new('g'); g.use_nodes=True; q=next(n for n in g.node_tree.nodes if n.type=='BSDF_PRINCIPLED'); q.inputs['Base Color'].default_value=(.03,.09,.13,1); bpy.context.object.data.materials.append(g)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_end=2000; c.data.clip_start=.03; sc.render.resolution_x,sc.render.resolution_y=1000,620
for v in A[1].split(','): p,t,L=V[v]; c.location=p; c.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler(); c.data.type='PERSP' if L else 'ORTHO'; c.data.ortho_scale=168; c.data.lens=L or 35; sc.render.filepath=f'{H}/look_t_{v}.png'; bpy.ops.render.render(write_still=True)
