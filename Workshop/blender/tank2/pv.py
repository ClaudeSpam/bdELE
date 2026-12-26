import bpy,sys,os,math; from mathutils import Vector,Matrix; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from shape import *; import belt
a=sys.argv[sys.argv.index('--')+1:]; CW=a[0]; bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
def mat(tx):
    m=bpy.data.materials.new(tx); m.use_nodes=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
    def img(p,nc=False):
        n=nt.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(p); n.image.alpha_mode='CHANNEL_PACKED'
        if nc: n.image.colorspace_settings.name='Non-Color'
        return n
    t=img(f'{H}/{tx}.png'); nt.links.new(t.outputs[0],b.inputs['Base Color']); n=img(f'{H}/{tx}_NRM.png',True); nm=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0],nm.inputs['Color']); nt.links.new(nm.outputs[0],b.inputs['Normal'])
    r=nt.nodes.new('ShaderNodeMath'); r.operation='MULTIPLY_ADD'; r.inputs[1].default_value=-.6; r.inputs[2].default_value=.72; nt.links.new(t.outputs[1],r.inputs[0]); nt.links.new(r.outputs[0],b.inputs['Roughness']); m.use_backface_culling=True; return m
ME={}
for f,t in(('hull','HeavyHull'),('turret','HeavyTurret')):
    m=mat(t+('' if CW=='Sand' else CW))
    with bpy.data.libraries.load(f'{H}/{f}.blend') as (s,d): d.objects=[o for o in s.objects]
    for o in d.objects:
        if o and o.type=='MESH': o.data.materials.clear(); o.data.materials.append(m); ME[o.name]=o.data
def put(n,M): o=bpy.data.objects.new(n,ME[n]); o.matrix_world=M; sc.collection.objects.link(o)
T=lambda *p:Matrix.Translation(p); R=lambda d,ax:Matrix.Rotation(math.radians(d),4,ax); yaw,pit=float(a[1]),float(a[2])
[put(n,T(0,0,0)) for n in('Hull','LampR','LampF','wellD')]; put('lidD',T(DX,DY-HR-.03,1.59)@R(0 if yaw==0 else 108,'X'))
z0=HUB
for s in(1,-1):
    fl=R(0 if s>0 else 180,'Z'); [put('road',T(s*TX,y,z0)@fl) for y in WY]; put('sprocket',T(s*TX,SPR[0],SPR[1])@fl); put('idler',T(s*TX,IDL[0],IDL[1])@fl)
    g=.04; ls,L=belt.links([(IDL[0],IDL[1],IDL[2]+g)]+[(y,z0,WR+g) for y in WY]+[(SPR[0],SPR[1],SPR[2]+g)],88)
    for y,z,t in ls: put('link',T(s*TX,y,z)@Matrix.Rotation(t,4,'X')@R(0,'Z')@(R(180,'Y') if 0 else Matrix()))
print('BELT length',round(L,3),'pitch',round(L/76,4),'lowest',round(min(l[1] for l in ls),3))
TT=T(0,TY,TZ)@R(yaw,'Z'); [put(n,TT) for n in('base','body')]; put('wellT',TT); [put('lid',TT@T(s*CX,-HR-.03,ROOF+.04)@R(0 if yaw==0 else 108,'X')) for s in(1,-1)]; put('flap',TT@T(0,-2.11,ROOF-.005)); S=TT@T(0,-.92,ROOF+.16); put('sight',S); put('eye',S@T(0,0,.155)); Gm=TT@T(0,GY,GZ)@R(pit,'X'); put('gun',Gm); put('barrel',Gm); put('rws',TT@T(-.62,-1.62,ROOF+.05)); put('rwsGun',TT@T(-.62,-1.62,ROOF+.35))
sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=24; w=bpy.data.worlds.new('sky'); w.use_nodes=True; sc.world=w; bg=next(x for x in w.node_tree.nodes if x.type=='BACKGROUND'); bg.inputs[0].default_value=(.60,.70,.78,1); bg.inputs[1].default_value=.8
s=bpy.data.lights.new('s','SUN'); s.energy=3.2; s.angle=.05; o=bpy.data.objects.new('s',s); o.rotation_euler=(math.radians(42),math.radians(-8),math.radians(150)); sc.collection.objects.link(o)
g=bpy.data.meshes.new('g'); g.from_pydata([(-40,-40,0),(40,-40,0),(40,40,0),(-40,40,0)],[],[(0,1,2,3)]); o=bpy.data.objects.new('g',g); sc.collection.objects.link(o); gm=bpy.data.materials.new('g'); gm.use_nodes=True; next(n for n in gm.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs[0].default_value=(.42,.38,.30,1); g.materials.append(gm)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; sc.render.resolution_x,sc.render.resolution_y=960,640
for v in a[3:]:
    n,p,t,l=v.split(':'); p,t=[Vector(map(float,q.split(','))) for q in(p,t)]; c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=float(l); sc.render.filepath=f'{H}/v_{n}.png'; bpy.ops.render.render(write_still=True)
