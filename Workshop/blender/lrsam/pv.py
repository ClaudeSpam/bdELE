import bpy,sys,math,json,os; from mathutils import Vector,Matrix
H='D:/KSP_Dev/blender/lrsam'; W=sys.argv[sys.argv.index('--')+1:]; bpy.ops.wm.open_mainfile(filepath=H+'/lrsam.blend'); sc=bpy.context.scene
def tex(png):
    m=bpy.data.materials.new('M'); m.use_nodes=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
    def I(p,nc):
        n=nt.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(p); n.image.alpha_mode='CHANNEL_PACKED'
        if nc: n.image.colorspace_settings.name='Non-Color'
        return n
    t=I(png+'.png',0); nt.links.new(t.outputs[0],b.inputs['Base Color']); nm=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(I(png+'_NRM.png',1).outputs[0],nm.inputs['Color']); nt.links.new(nm.outputs[0],b.inputs['Normal'])
    r=nt.nodes.new('ShaderNodeMath'); r.operation='MULTIPLY_ADD'; r.inputs[1].default_value=-.6; r.inputs[2].default_value=.72; nt.links.new(t.outputs[1],r.inputs[0]); nt.links.new(r.outputs[0],b.inputs['Roughness']); return m
M=tex(H+'/LRSam'); src={o.name:o for o in bpy.data.objects if o.type=='MESH'}
for o in src.values(): o.data.materials.clear(); o.data.materials.append(M); o.hide_render=True
def put(o,X): q=o.copy(); q.location=(0,0,0); q.rotation_euler=(0,0,0); q.matrix_world=X; q.hide_render=False; sc.collection.objects.link(q); made.append(q); return q
made=[]
def missile(X,gap=0,fold=0):
    put(src['Booster'],X); put(src['Terminal'],X@Matrix.Translation((0,gap,0)))
    for i in range(4): put(src['fin'],X@Matrix.Rotation(math.radians(45+90*i),4,'Y')@Matrix.Translation((0,.25,.283))@Matrix.Rotation(math.radians(90*fold),4,'Y'))
def emis(c,e):
    m=bpy.data.materials.new('E'); m.use_nodes=True; nt=m.node_tree; nt.nodes.clear(); o=nt.nodes.new('ShaderNodeOutputMaterial'); n=nt.nodes.new('ShaderNodeEmission'); n.inputs[0].default_value=(*c,1); n.inputs[1].default_value=e; nt.links.new(n.outputs[0],o.inputs[0]); return m
sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=48; sc.view_settings.view_transform='AgX' if 0 else 'Standard'
w=bpy.data.worlds.new('sky'); sc.world=w; w.use_nodes=True; bg=next(x for x in w.node_tree.nodes if x.type=='BACKGROUND'); bg.inputs[1].default_value=.75
def sun(e,rx,ry,rz): s=bpy.data.lights.new('s','SUN'); s.energy=e; s.angle=.06; o=bpy.data.objects.new('s',s); o.rotation_euler=[math.radians(q) for q in(rx,ry,rz)]; sc.collection.objects.link(o)
sun(3.0,42,-12,140); sun(.7,70,0,-60)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_start=.02
def shot(n,p,t,l,res=(1500,900),roll=0):
    c.location=p; c.rotation_euler=((Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_matrix().to_4x4()@Matrix.Rotation(math.radians(roll),4,'Z')).to_euler(); c.data.lens=l; sc.render.resolution_x,sc.render.resolution_y=res; sc.render.filepath=f'{H}/r_{n}.png'; bpy.ops.render.render(write_still=True)
def clear():
    while made: bpy.data.objects.remove(made.pop())
bg.inputs[0].default_value=(.56,.60,.64,1); I=Matrix()
if 'solo' in W:
    missile(I); shot('hero',(-4.6,8.4,2.6),(0,2.95,0),46,(1500,1000)); shot('top',(-2.2,1.9,4.2),(0,1.75,0),50,(1200,800)); shot('side',(-14,2.8,1.2),(0,2.8,0),78,(1800,480)); shot('tail',(-1.7,-1.5,.9),(0,.75,0),42,(1200,900)); clear()
    missile(I,1.15); shot('split',(-7.6,6.6,2.6),(0,3.55,0),38,(1600,800)); clear()
if 'tube' in W:
    bg.inputs[0].default_value=(.50,.63,.78,1); J=json.load(open(H+'/../truck/launch.json')); PV=Vector(J['PV'])
    with bpy.data.libraries.load(H+'/../truck/launch_sam.blend') as (a,b): b.objects=[o for o in a.objects]
    L={o.name.split('.')[0]:o for o in b.objects if o and o.type=='MESH'}; LM=tex(H+'/../truck/LaunchSam')
    for o in L.values(): o.data.materials.clear(); o.data.materials.append(LM)
    A=Matrix.Translation(PV)@Matrix.Rotation(math.radians(62),4,'X')@Matrix.Translation(-PV); put(L['erector'],A); put(L['Trailer'],I); put(L['legs'],I)
    for s in(1,-1):
        p=Vector((s*.26,*J['CB'])); q=A@Vector((s*.26,*J['RP'])); D=(q-p).to_track_quat('Z','Y').to_matrix().to_4x4(); put(L['ram'],Matrix.Translation(p)@D); put(L['rod'],Matrix.Translation(q)@D@Matrix.Rotation(math.pi,4,'X'))
    g=bpy.data.meshes.new('g'); g.from_pydata([(-60,-60,0),(60,-60,0),(60,60,0),(-60,60,0)],[],[(0,1,2,3)]); o=bpy.data.objects.new('g',g); gm=bpy.data.materials.new('g'); gm.use_nodes=True; next(n for n in gm.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.22,.20,.15,1); g.materials.append(gm); sc.collection.objects.link(o)
    for x in(-.4,.4):
        for z in(1.87,2.66): out=3.1 if (x<0 and z>2) else 0; missile(A@Matrix.Translation((x,-4.76+out,z)),0,1)
    top=A@Vector((0,1.1,2.4)); shot('tube',top+Vector((-5.6,4.6,-1.2)),top+Vector((0,.2,.5)),40,(1200,1200)); shot('mouth',top+Vector((-.5,1.7,3.0)),top+Vector((0,-.05,0)),40,(1200,900))
