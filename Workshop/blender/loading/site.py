import bpy,sys,math,random; from mathutils import Vector,noise
R='D:/KSP_Dev/blender/'; A=sys.argv[sys.argv.index('--')+1:]; W=int(A[0]); S=int(A[1]); which=A[2] if len(A)>2 else 'ab'
bpy.ops.wm.open_mainfile(filepath=R+'warbase/warbase.blend'); sc=bpy.context.scene
def tex(name,rough=.75,glow=0):
    m=bpy.data.materials.new('T'); m.use_nodes=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); i=nt.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(name+'.png'); i.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(i.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=rough
    n=nt.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(name+'_NRM.png'); n.image.colorspace_settings.name='Non-Color'; k=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0],k.inputs['Color']); nt.links.new(k.outputs[0],b.inputs['Normal'])
    if glow: g=nt.nodes.new('ShaderNodeTexImage'); g.image=bpy.data.images.load(name+'_GLOW.png'); nt.links.new(g.outputs[0],b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value=glow
    return m
base=tex(R+'warbase/WarBase',glow=5); keep={o.name:o for o in bpy.data.objects if o.type=='MESH'}
for o in keep.values(): [setattr(s,'material',base) for s in o.material_slots]
keep['Radar'].location=keep['RadarSpin'].location=(0,0,0); keep['RadarSpin'].rotation_euler=(0,0,math.radians(152)); keep['Command'].location=(34,-20,0); keep['Tower'].location=(-27,-14,0); keep['Shelter'].location=(75,-52,0); keep['Fuel'].location=(-58,-40,0); keep['Ammo'].location=(-90,-60,0); keep['Wall'].location=(14,13,0)
for i,x in enumerate((-14,-28)): w=keep['Wall'].copy(); w.location=(x,14+i,0); sc.collection.objects.link(w)
def h(x,y):
    d=math.hypot(x,y+10); f=max(0,min(1,(d-95)/420)); f=f*f*(3-2*f); far=max(0,min(1,(d-420)/900)); far=far*far*(3-2*far)
    hill=22+26*noise.fractal(Vector((x/360+3,y/360,2)),1,2.1,5); ridge=noise.ridged_multi_fractal(Vector((x/780+1.3,y/780+7,5)),.95,2.1,7,1,2)
    return f*hill+far*(150*ridge-20)+.25*noise.noise(Vector((x/9,y/9,0)))*min(1,max(0,(d-28)/20))
n=420; L=3600; v=[]; 
def sp(t): return math.copysign(abs(t)**2.1,t)*L
for j in range(n+1):
    for i in range(n+1): x,y=sp(i/n*2-1),sp(j/n*2-1); v.append((x,y,h(x,y)-.03))
f=[(j*(n+1)+i,j*(n+1)+i+1,(j+1)*(n+1)+i+1,(j+1)*(n+1)+i) for j in range(n) for i in range(n)]; me=bpy.data.meshes.new('land'); me.from_pydata(v,[],f); [setattr(p,'use_smooth',True) for p in me.polygons]; la=bpy.data.objects.new('land',me); sc.collection.objects.link(la)
gm=bpy.data.materials.new('g'); gm.use_nodes=True; nt=gm.node_tree; b=next(q for q in nt.nodes if q.type=='BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value=.95; co=nt.nodes.new('ShaderNodeTexCoord'); no=nt.nodes.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value=.09; no.inputs['Detail'].default_value=12; no.inputs['Roughness'].default_value=.68; ra=nt.nodes.new('ShaderNodeValToRGB'); ra.color_ramp.elements[0].position=.36; ra.color_ramp.elements[0].color=(.055,.075,.028,1); ra.color_ramp.elements[1].position=.68; ra.color_ramp.elements[1].color=(.19,.165,.085,1); nt.links.new(co.outputs['Object'],no.inputs['Vector']); nt.links.new(no.outputs[0],ra.inputs[0]); nt.links.new(ra.outputs[0],b.inputs['Base Color']); bu=nt.nodes.new('ShaderNodeBump'); n2=nt.nodes.new('ShaderNodeTexNoise'); n2.inputs['Scale'].default_value=2.2; n2.inputs['Detail'].default_value=8; nt.links.new(co.outputs['Object'],n2.inputs['Vector']); nt.links.new(n2.outputs[0],bu.inputs['Height']); bu.inputs['Distance'].default_value=.25; nt.links.new(bu.outputs[0],b.inputs['Normal']); me.materials.append(gm)
def bring(f,names,mat,at,turn):
    with bpy.data.libraries.load(R+f) as (s,d): d.objects=[q for q in s.objects if q in names]
    e=bpy.data.objects.new('p',None); sc.collection.objects.link(e); e.location=at; e.rotation_euler=(0,0,turn)
    for o in d.objects:
        if o is None: continue
        sc.collection.objects.link(o); o.parent=e; o.matrix_parent_inverse.identity(); [setattr(s,'material',mat) for s in o.material_slots]
    return e
bring('truck/radar.blend',('Trailer','legs'),tex(R+'truck/Radar',.6,3),(7.5,25,0),math.radians(215)); bring('truck/launch_sam.blend',('Trailer','erector','legs'),tex(R+'truck/LaunchSam',.6,3),(-17,24,0),math.radians(135)); bring('truck/launch_sam.blend',('Trailer','erector','legs'),tex(R+'truck/LaunchSam',.6,3),(-27,21,0),math.radians(135))
# evening sky
w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; nt=w.node_tree; bg=next(q for q in nt.nodes if q.type=='BACKGROUND'); co=nt.nodes.new('ShaderNodeTexCoord'); se=nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(co.outputs['Generated'],se.inputs[0]); ra=nt.nodes.new('ShaderNodeValToRGB'); E=ra.color_ramp; E.elements[0].position=0; E.elements[0].color=(1.0,.36,.10,1); E.elements[1].position=1; E.elements[1].color=(.012,.03,.09,1)
for p,c in((.05,(.86,.36,.17,1)),(.13,(.42,.27,.30,1)),(.30,(.10,.14,.29,1))): e=E.elements.new(p); e.color=c
cl=nt.nodes.new('ShaderNodeTexNoise'); mp=nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value=(2.2,2.2,13); nt.links.new(co.outputs['Generated'],mp.inputs[0]); nt.links.new(mp.outputs[0],cl.inputs['Vector']); cl.inputs['Detail'].default_value=10; cr=nt.nodes.new('ShaderNodeValToRGB'); cr.color_ramp.elements[0].position=.52; cr.color_ramp.elements[1].position=.78; cr.color_ramp.elements[1].color=(.7,.7,.7,1); nt.links.new(cl.outputs[0],cr.inputs[0]); mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; nt.links.new(cr.outputs[0],mx.inputs[0]); nt.links.new(se.outputs[2],ra.inputs[0]); nt.links.new(ra.outputs[0],mx.inputs[6]); mx.inputs[7].default_value=(.55,.22,.16,1); nt.links.new(mx.outputs[2],bg.inputs[0]); bg.inputs[1].default_value=.75
l=bpy.data.lights.new('s','SUN'); l.energy=5.5; l.angle=.012; l.color=(1,.55,.28); o=bpy.data.objects.new('s',l); o.rotation_euler=(math.radians(77),0,math.radians(152)); sc.collection.objects.link(o)
def lamp(p,e,c=(1,.82,.55),r=.2): q=bpy.data.lights.new('l','POINT'); q.energy=e; q.color=c; q.shadow_soft_size=r; k=bpy.data.objects.new('l',q); k.location=p; sc.collection.objects.link(k)
lamp((6,8,4),500); lamp((29,-5,5),700); lamp((-24,-7,6),400); lamp((12,22,2.2),90,(1,.7,.4)); lamp((0,0,21.6),160,(1,.05,.03))
sc.render.engine='CYCLES'; sc.cycles.samples=S; sc.cycles.use_denoising=True; sc.cycles.max_bounces=4
try:
    pr=bpy.context.preferences.addons['cycles'].preferences
    for k in('OPTIX','CUDA','HIP'):
        try: pr.compute_device_type=k; pr.get_devices(); [setattr(d,'use',d.type==k) for d in pr.devices]; sc.cycles.device='GPU'; break
        except Exception: pass
except Exception: pass
sc.view_settings.view_transform='AgX'; sc.view_settings.look='AgX - Medium High Contrast'; sc.view_settings.exposure=1.05; vl=sc.view_layers[0]
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_end=9000; sc.render.resolution_x=W; sc.render.resolution_y=W*9//16; sc.render.image_settings.file_format='PNG'
for nme,p,t,L in(('a',(-4,47,1.8),(-7,0,10.6),27),('b',(30,36,4.5),(-3,2,9.5),27)):
    if nme not in which: continue
    p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=L; sc.render.filepath=f'{R}loading/{nme}.png'; bpy.ops.render.render(write_still=True)
print('DONE')
