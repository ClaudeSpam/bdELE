"""Painted views. args: -- blend texture out x,y,z>tx,ty,tz>lens ..."""
import bpy,sys,os,math; from mathutils import Vector as V,Matrix; H=os.path.dirname(os.path.abspath(__file__)); a=sys.argv[sys.argv.index('--')+1:]; W,TX,D=a[:3]; bpy.ops.wm.open_mainfile(filepath=f'{D}/{W}.blend'); W='helo'; sc=bpy.context.scene
def pm(tx,win=False):
    m=bpy.data.materials.new('M'); m.use_nodes=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
    def img(p,nc=False):
        n=nt.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(p); n.image.alpha_mode='CHANNEL_PACKED'
        if nc: n.image.colorspace_settings.name='Non-Color'
        return n
    t=img(f'{D}/{tx}.png'); nt.links.new(t.outputs[0],b.inputs['Base Color']); r=nt.nodes.new('ShaderNodeMath'); r.operation='MULTIPLY_ADD'; r.inputs[1].default_value=-.6; r.inputs[2].default_value=.72; nt.links.new(t.outputs[1],r.inputs[0]); nt.links.new(r.outputs[0],b.inputs['Roughness'])
    if os.path.exists(f'{D}/{tx}_NRM.png'): n=img(f'{D}/{tx}_NRM.png',True); nm=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0],nm.inputs['Color']); nt.links.new(nm.outputs[0],b.inputs['Normal'])
    return m
M=pm(TX); O={o.name:o for o in bpy.data.objects if o.type=='MESH'}
for o in O.values(): o.location=(0,0,0); o.data.materials.clear(); o.data.materials.append(M)
def cp(o,m): q=o.copy(); sc.collection.objects.link(q); q.matrix_world=m; return q
gz=0; ty=bpy.data.materials.new('t'); ty.use_nodes=True; next(n for n in ty.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.02,.02,.02,1)
def wh(x,y,z,r=.5,w=.36):
    for rr,ww,c in((r,w,None),(.27,w+.03,M)): bpy.ops.mesh.primitive_cylinder_add(vertices=40,radius=rr,depth=ww,location=(x,y,z),rotation=(0,math.pi/2,0)); q=bpy.context.object; q.data.materials.append(ty if c is None else gm)
gm=bpy.data.materials.new('h'); gm.use_nodes=True; next(n for n in gm.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.07,.08,.06,1)
if W=='tug': gz=-.06; [wh(s*1.16,y,.44) for s in(1,-1) for y in(1.72,-1.62)]
if W=='fire': gz=.10; [wh(s*1.02,y,.60) for s in(1,-1) for y in(2.15,-1.24,-2.64)]
if W=='helo':
    T=Matrix.Translation; R=Matrix.Rotation; b=O['blade']; c=T((0,1,0)); [cp(b,c@R(2*math.pi*k/7+.24,4,'Z')@c.inverted()) for k in range(7)]; b.hide_render=True
    for n in('wheelR','legR'): cp(O[n],T((-4.4,0,0)))
    for p,yw in(((1.62,-1.5,2.62),-90),((-1.62,-1.5,2.62),90),((1.22,-3.35,1.5),180)): [cp(O[n],T(p)@R(math.radians(yw),4,'Z')) for n in('gunYaw','gunPitch')]
    [setattr(O[n],'hide_render',True) for n in('gunYaw','gunPitch')]
G=bpy.data.materials.new('G'); G.use_nodes=True; b=next(n for n in G.node_tree.nodes if n.type=='BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value=(.02,.035,.05,1); b.inputs['Alpha'].default_value=.4; b.inputs['Roughness'].default_value=.08; O['Glass'].data.materials.clear(); O['Glass'].data.materials.append(G)
nt=M.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); e=nt.nodes.new('ShaderNodeTexImage'); e.image=bpy.data.images.load(D+'/HeavyLift_GLOW.png'); nt.links.new(e.outputs[0],b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value=1
if W in('hq','base'):
    wm=pm('HQWindow'); 
    for me in bpy.data.meshes:
        if me.name.startswith('win_'): o=bpy.data.objects.new('w',me); sc.collection.objects.link(o); me.materials.clear(); me.materials.append(wm)
    if W=='base': bpy.context.view_layer.update()
sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=20; sc.view_settings.view_transform='Standard'; w=bpy.data.worlds.new('w'); w.use_nodes=True; sc.world=w; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.60,.70,.82,1); bg.inputs[1].default_value=.75
bpy.ops.mesh.primitive_plane_add(size=1200,location=(0,0,gz)); g=bpy.data.materials.new('g'); g.use_nodes=True; next(n for n in g.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.11,.16,.07,1) if W in('hq','base') else (.24,.24,.23,1); bpy.context.object.data.materials.append(g)
for d,e in((V((-.55,.75,.95)),3.4),(V((.8,.2,.6)),.7)): l=bpy.data.lights.new('s','SUN'); l.energy=e; l.angle=.03; o=bpy.data.objects.new('s',l); o.rotation_euler=d.to_track_quat('Z','Y').to_euler(); sc.collection.objects.link(o)
c=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',c); sc.collection.objects.link(co); sc.camera=co; c.clip_end=2000; sc.render.resolution_x,sc.render.resolution_y=1000,620
for i,v in enumerate(a[3:]):
    p,t,L=v.split('>'); p=V(map(float,p.split(','))); t=V(map(float,t.split(','))); co.location=p; co.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.lens=float(L); sc.render.filepath=f'{D}/p_{W}{i}.png'; bpy.ops.render.render(write_still=True)
