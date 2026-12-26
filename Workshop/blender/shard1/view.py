import bpy,sys,os,math; H='D:/KSP_Dev/blender/shard1'; sys.path.insert(0,H); from shape import *; from mathutils import Matrix,Vector
A=sys.argv[sys.argv.index('--')+1:]; q=A[0]=='quick'; bpy.ops.wm.open_mainfile(filepath=H+('/quick.blend' if q else '/shard1.blend')); sc=bpy.context.scene
COL=dict(aplate=(.05,.06,.05),aesa=(.42,.30,.14),cool=(.06,.20,.45),foam=(.03,.03,.05),dark2=(.07,.08,.09),body=(.10,.105,.115),under=(.085,.09,.10),fin=(.10,.105,.115),frame=(.05,.052,.058),glass=(.45,.27,.05),lip=(.20,.21,.22),duct=(.02,.02,.02),black=(.01,.01,.01),nozzle=(.16,.15,.14),burner=(.05,.045,.04),bay=(.72,.72,.68),bayrib=(.55,.55,.50),rail=(.06,.06,.07),orange=(.8,.28,.04),metal=(.5,.5,.5),steel=(.42,.43,.45),chrome=(.75,.75,.75),tyre=(.02,.02,.02),hub=(.6,.6,.58),lamp=(.95,.95,.8),sensor=(.03,.06,.14),tub=(.16,.18,.19),seat=(.05,.055,.05),shell=(.16,.17,.18),belt=(.35,.33,.22),hazard=(.8,.55,.05),dash=(.05,.05,.055),yellow=(.8,.55,.05),panel=(.2,.22,.24),gearw=(.75,.75,.72),brake=(.10,.08,.07),portrim=(.75,.75,.72),portin=(.12,.12,.13),portdoor=(.10,.105,.115),dark=(.04,.04,.05),cream=(.06,.06,.065),mast=(.09,.10,.115),mastin=(.03,.03,.035),rubber=(.02,.02,.02),deck=(.03,.03,.032),hinge=(.05,.05,.06),joint=(.2,.2,.2))
if q:
    for m in bpy.data.materials:
        m.use_nodes=True; m.use_backface_culling=True; m.node_tree.nodes.clear(); o=m.node_tree.nodes.new('ShaderNodeOutputMaterial'); b=m.node_tree.nodes.new('ShaderNodeBsdfPrincipled'); m.node_tree.links.new(b.outputs[0],o.inputs[0]); b.inputs['Base Color'].default_value=(*COL.get(m.name.split('.')[0],(1,0,1)),1); b.inputs['Roughness'].default_value=.12 if m.name[:5]=='glass' else .5
else:
    tx=H+'/ShardJet'; m=bpy.data.materials.new('T'); m.use_nodes=True; m.use_backface_culling=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); i=nt.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(tx+'.png'); i.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(i.outputs[0],b.inputs['Base Color']); r=nt.nodes.new('ShaderNodeMath'); r.operation='MULTIPLY_ADD'; r.inputs[1].default_value=-.6; r.inputs[2].default_value=.72; nt.links.new(i.outputs[1],r.inputs[0]); nt.links.new(r.outputs[0],b.inputs['Roughness'])
    n=nt.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(tx+'_NRM.png'); n.image.colorspace_settings.name='Non-Color'; k=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0],k.inputs['Color']); nt.links.new(k.outputs[0],b.inputs['Normal'])
O=bpy.data.objects
for o in list(O):
    if o.type!='MESH': continue
    o.location=(0,0,0)
    if not q: [setattr(s,'material',m) for s in o.material_slots]
FLIP=Matrix.Diagonal((-1,1,1,1))
for g in('Wing','Elevon','Aileron','Fin','Blade'): c=O[g].copy(); c.name=g+'_m'; sc.collection.objects.link(c); c.matrix_world=FLIP
for i_,(rx_,ry_) in enumerate(RAILS[1:]):
    for g in('RailBeam','RailLug','RailPost'): c=O[g].copy(); c.name=f'{g}_{i_+1}'; sc.collection.objects.link(c)
def turn(g,p,ax,a): p=Vector(p); O[g].matrix_world=Matrix.Translation(p)@Matrix.Rotation(math.radians(a),4,ax)@Matrix.Translation(-p)
def ROT(g,k): a,b,d=HINGE[g]; a,b=Vector(a),Vector(b); return Matrix.Translation(a)@Matrix.Rotation(math.radians(d*k),4,(b-a).normalized())@Matrix.Translation(-a)
def pose(gear=1,bay=0,can=0,step=0,fuel=0,port=0,ctl=0,lid=0,rail=0):
    for i_,(rx_,ry_) in enumerate(RAILS):
        for g in('RailBeam','RailLug','RailPost'): O[g+(f'_{i_}' if i_ else '')].matrix_world=Matrix.Translation((rx_-RAILS[0][0],0,-RDROP*.8*rail))
    for q_,s in((1,'R'),(-1,'L')):
        for g in('Leg','Axle','Tyre'): turn(f'M{s}{g}',(0,*MP[1:]),'X',MF*(1-gear))
    for g in('NLeg','NAxle','NTyre','LampF'): turn(g,(0,*NP[1:]),'X',NF*(1-gear))
    u=lambda g:max(0,min(1,(step-LWHEN[g][0])/(LWHEN[g][1]-LWHEN[g][0])))
    for g in list(SLIDE)+[g for g in HINGE]:
        if g in SLIDE: O[g].matrix_world=(O[PAR[g]].matrix_world if PAR[g] in SLIDE else ROT('Mast1',u('Mast1')))@Matrix.Translation((0,SLIDE[g]*u(g),0)); continue
        a,b,d=HINGE[g]
        if g in LWHEN: O[g].matrix_world=(O[PAR[g]].matrix_world if g in PAR and PAR[g] in SLIDE else ROT('Mast1',u('Mast1')) if g in PAR else Matrix())@ROT(g,u(g)); continue
        k=lid if g=='NoseLid' else gear if g[0] in 'MN' else bay if g[:4]=='door' else dict(Canopy=can,CanGlass=can,FuelDoor=fuel,PortDoor=port,PortLid=port,NoseLid=lid)[g]; a,b=Vector(a),Vector(b); O[g].matrix_world=Matrix.Translation(a)@Matrix.Rotation(math.radians(d*k),4,(b-a).normalized())@Matrix.Translation(-a)
sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=16; w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.50,.60,.75,1); bg.inputs[1].default_value=.75; sc.view_settings.view_transform='Standard'
l=bpy.data.lights.new('s','SUN'); l.energy=3.6; l.angle=.02; o=O.new('s',l); sc.collection.objects.link(o)
bpy.ops.mesh.primitive_plane_add(size=300,location=(0,0,GND)); gm=bpy.data.materials.new('g'); gm.use_nodes=True; next(n for n in gm.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.16,.16,.16,1); pl=bpy.context.object; pl.data.materials.append(gm)
c=O.new('c',bpy.data.cameras.new('c')); c.data.clip_start=.02; sc.collection.objects.link(c); sc.camera=c; sc.render.resolution_x,sc.render.resolution_y=1000,600
V=dict(q=((-1.5,6.6,1.75),(0,4.5,.25),44,dict(lid=1),(-.5,.8,.8)),r=((.75,5.55,1.05),(0,4.5,.22),40,dict(lid=1),(.5,.8,.8)),s=((1.3,6.9,-.75),(0,5.4,-.08),44,{},(.5,.9,-.3)),t=((.35,5.6,-1.25),(0,.7,.0),40,dict(bay=1,rail=1),(.6,.6,-.5)),u=((-4.6,8.6,2.6),(0,2.6,.2),38,dict(lid=1,can=1,step=1),(-.5,.7,.7)),n=((-3.2,5.4,-.1),(-1.1,3.3,0),30,dict(can=1,step=1),(-.7,.4,.5)),o=((-1.9,3.0,1.6),(-1.15,3.2,0),40,dict(can=0,step=1),(-.7,.1,.5)),p=((-2.4,2.0,.1),(-1.1,3.2,0),36,dict(can=0,step=.5),(-.7,-.1,.4)),j=((-3.4,4.9,.5),(-1.1,2.9,-.25),36,dict(can=1,step=1),(-.7,.4,.5)),k=((-3.4,4.9,.5),(-1.1,2.9,-.25),36,dict(can=1,step=.55),(-.7,.4,.5)),l=((-3.4,4.9,.5),(-1.1,2.9,-.25),36,{},(-.7,.4,.5)),m=((-2.6,1.6,.9),(-1.1,2.9,-.2),36,dict(can=1,step=1),(-.7,-.1,.5)),a=((8.6,12.4,3.6),(0,.6,-.1),40,{},(.8,-.2,.5)),b=((8.6,-12,5.4),(0,-.2,-.1),40,{},(.8,.4,.5)),c=((-6.6,6.6,1.5),(-.3,1.6,0),36,dict(can=1,step=1),(-.7,.3,.5)),d=((5,7.5,-6.5),(0,.4,-.3),36,dict(bay=1,fuel=1),(.5,.6,-.6)),e=((-2.6,4.3,3.0),(0,2.6,.62),36,dict(can=1,step=1),(-.4,.5,.8)),f=((4.5,-6,-7),(0,.2,-.2),36,dict(gear=0),(.5,-.4,-.7)),g=((1.5,-2.5,2.4),(0,-.8,.9),44,dict(port=1),(.5,-.3,.8)),h=((3.4,4.1,-1.0),(1.0,1.6,-.3),34,dict(fuel=1,bay=1),(.7,.6,.1)),i=((2.7,2.2,-.75),(1.3,.2,-.6),40,{},(.8,.4,.3)))
for n_,(p,t,L_,k,sun) in V.items():
    if len(A)>1 and n_ not in A[1]: continue
    pl.hide_render=n_ in 'dfst'; pose(**k); o.rotation_euler=Vector(sun).to_track_quat('Z','Y').to_euler(); p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=L_; sc.render.filepath=f'{H}/v_{n_}.png'; bpy.ops.render.render(write_still=True)
