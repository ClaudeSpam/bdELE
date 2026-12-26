"""args: -- quick|full [views]"""
import bpy,sys,math; H='D:/KSP_Dev/navy/base'; sys.path.insert(0,H); from mathutils import Matrix,Vector; import layout as L
A=sys.argv[sys.argv.index('--')+1:]; q=A[0]=='quick'; bpy.ops.wm.open_mainfile(filepath=H+('/quick.blend' if q else '/base.blend')); sc=bpy.context.scene
COL=dict(slab=(.36,.35,.32),conc=(.45,.44,.40),conc2=(.27,.26,.245),yellow=(.75,.47,.05),steel=(.2,.21,.22),dark=(.03,.03,.035),lamp=(1,.95,.8),rail=(.12,.11,.10),mesh=(.3,.31,.32),inner=(.6,.6,.55),glass=(.05,.09,.12),screen=(.03,.3,.22),metal=(.42,.43,.45),white=(.72,.72,.69),door=(.10,.16,.20),clad=(.30,.36,.41),roof=(.17,.24,.29),red=(.55,.05,.04),crate=(.28,.19,.09),pile=(.2,.13,.07),earth=(.13,.17,.06),pad=(.10,.10,.105),sand=(.4,.33,.2),tyre=(.02,.02,.02),c0=(.45,.08,.05),c1=(.05,.15,.33),c2=(.55,.33,.05),c3=(.07,.2,.10),c4=(.4,.42,.42))
if q:
    for m in bpy.data.materials:
        m.use_nodes=True; m.use_backface_culling=True; nt=m.node_tree; nt.nodes.clear(); o=nt.nodes.new('ShaderNodeOutputMaterial'); b=nt.nodes.new('ShaderNodeBsdfPrincipled'); nt.links.new(b.outputs[0],o.inputs[0]); n=m.name.split('.')[0]; b.inputs['Base Color'].default_value=(*COL.get(n,(1,0,1)),1); b.inputs['Roughness'].default_value=.75
        if n in('lamp','screen'): b.inputs['Emission Color'].default_value=(*COL[n],1); b.inputs['Emission Strength'].default_value=2
else:
    tx=H+'/Base'; m=bpy.data.materials.new('T'); m.use_nodes=True; m.use_backface_culling=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); i=nt.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(tx+'.png'); i.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(i.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.8
    n=nt.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(tx+'_NRM.png'); n.image.colorspace_settings.name='Non-Color'; k=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0],k.inputs['Color']); nt.links.new(k.outputs[0],b.inputs['Normal'])
src={o.name:o for o in bpy.data.objects if o.type=='MESH'}
if not q:
    for o in src.values(): [setattr(s,'material',m) for s in o.material_slots]
def put(n,x,y,z=0,t=0,s=None): o=bpy.data.objects.new(n,src[n].data); o.location=(x,y,z); o.rotation_euler=(0,0,-math.radians(t)); sc.collection.objects.link(o); (s and setattr(o,'scale',s)); return o
for o in src.values(): sc.collection.objects.unlink(o)
[put('Tile',L.X(c),L.Y(r)) for c,r in L.land]; [put('Edge',x,y,0,t) for x,y,t in L.edges()]; [put(m_,x,y,z,t) for m_,x,y,z,t in L.P]
[put('SlewTop',x,y,16.8,(i*67)%360) for i,(m_,x,y,z,t) in enumerate(p for p in L.P if p[0]=='Slew')]; [put('LightSpin',x,y) for m_,x,y,z,t in L.P if m_=='Light']; put('RadarSpin',-13.5,63,25)
for i,(m_,x,y,t) in enumerate(L.MOVE): d=-(8+18*i); put(m_,x,y,0,t); put('Trolley',x+d,y,25.6,t); put('Spread',x+d,y,9,t); put('Box0',x+d,y,6.3,t); put('Rope',x+d,y,25.2,t,(1,1,16))
for k,(n_,x,y0,y1) in enumerate(L.DOCK): [put('Floor',x,y,0 if k==0 else -11.5) for y in range(y0+10,y1,20)]; put('Gate',x,y1-2,0 if k==0 else -12)
for r in range(-3,0):
    for c in(14,15,16): put('Tile',L.X(c),L.Y(r))
    put('Edge',L.X(16)+10,L.Y(r),0,90); put('Edge',L.X(14)-10,L.Y(r),0,270)
def ship(x,y,z,ln,bm_,h,col):     # grey stand-ins, only to show the size
    m2=bpy.data.materials.new('ship'); m2.use_nodes=True; next(n for n in m2.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(*col,1)
    v=[(-bm_/2,-ln/2),(bm_/2,-ln/2),(bm_/2,ln*.3),(0,ln/2),(-bm_/2,ln*.3)]; me=bpy.data.meshes.new('s'); me.from_pydata([(a,b,-3) for a,b in v]+[(a,b,h) for a,b in v],[],[(4,3,2,1,0),(5,6,7,8,9)]+[(i,(i+1)%5,(i+1)%5+5,i+5) for i in range(5)]); me.materials.append(m2); o=bpy.data.objects.new('s',me); o.location=(x,y,z); sc.collection.objects.link(o)
B={b[0]:b for b in L.BERTH}
if 'ships' in A:
    ship(B['Carrier pier'][2]+6,B['Carrier pier'][3],0,220,44,12,(.2,.21,.22)); ship(*B['Destroyer pier east'][2:4],0,110,15,5,(.25,.26,.27)); ship(*B['Destroyer pier west'][2:4],0,84,12,4,(.25,.26,.27)); ship(B['Dock 1'][2],B['Dock 1'][3],6,160,22,9,(.25,.26,.27)); ship(*B['Container quay'][2:4],0,170,22,6,(.05,.12,.25)); ship(*B['Tanker jetty'][2:4],0,150,20,5,(.35,.05,.04))
sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=12; w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.42,.55,.75,1); bg.inputs[1].default_value=.8; sc.view_settings.view_transform='Standard'
l=bpy.data.lights.new('s','SUN'); l.energy=3.0; l.angle=.01; o=bpy.data.objects.new('s',l); o.rotation_euler=(-.75,.45,.3); sc.collection.objects.link(o)
def plane(sz,at,col,r): bpy.ops.mesh.primitive_plane_add(size=sz,location=at); g=bpy.data.materials.new('g'); g.use_nodes=True; n=next(n for n in g.node_tree.nodes if n.type=='BSDF_PRINCIPLED'); n.inputs['Base Color'].default_value=(*col,1); n.inputs['Roughness'].default_value=r; bpy.context.object.data.materials.append(g)
plane(4000,(0,1950,-2.6),(.02,.10,.14),.3); plane(4000,(0,-2050,-.3),(.14,.20,.08),1)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_end=5000; sc.render.resolution_x,sc.render.resolution_y=1100,620
V=dict(a=((-560,820,420),(0,170,0),32),b=((420,620,170),(170,230,0),30),c=((-60,480,60),(70,250,0),26),d=((-20,120,30),(-190,40,0),24),e=((60,-40,45),(130,60,0),26),f=((0,46,2),(0,75,1.4),20),g=((185,440,30),(215,250,12),26),h=((35,250,5),(48,200,6),20))
for n_,(p,t,f_) in V.items():
    if n_ not in A[1]: continue
    p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=f_; sc.render.filepath=f'{H}/v_{n_}.png'; bpy.ops.render.render(write_still=True)
