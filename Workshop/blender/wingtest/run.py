import bpy,sys,math,bmesh; H='D:/KSP_Dev/blender/wingtest'; sys.path.insert(0,H); from mathutils import Vector,Matrix
A=sys.argv[sys.argv.index('--')+1:]; which,mode=A[0],A[1]; GREY=(.20,.205,.21)
if which=='stormold':
    bpy.ops.wm.open_mainfile(filepath='D:/KSP_Dev/blender/hammer/hammer.blend')
    for o in list(bpy.data.objects):
        if o.name not in('Wing','Flap','Body'): bpy.data.objects.remove(o)
        else: o.location=(0,0,0)
    o=bpy.data.objects['Body']; bm=bmesh.new(); bm.from_mesh(o.data)
    for co,no in(((.95,0,0),(1,0,0)),((0,2.9,0),(0,-1,0)),((0,-2.9,0),(0,1,0))): bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=co,plane_no=no,clear_inner=True)
    bm.to_mesh(o.data); bm.free()
else: bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
def mat(name,col,rough=.5,metal=0,tex=None,box=None,pic=None):
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value=(*col,1); b.inputs['Roughness'].default_value=rough; b.inputs['Metallic'].default_value=metal; L=nt.links.new
    def img(f,data): i=nt.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(f); i.extension='EXTEND'; i.image.colorspace_settings.name='Non-Color' if data else 'sRGB'; return i
    if tex:
        g=nt.nodes.new('ShaderNodeNewGeometry'); mp=nt.nodes.new('ShaderNodeMapping'); mp.vector_type='POINT'; w=box[2]; mp.inputs['Location'].default_value=(-box[0]/w,-box[1]/w,0); mp.inputs['Scale'].default_value=(1/w,1/w,1); L(g.outputs['Position'],mp.inputs[0]); c,h,r=(img(f'{H}/{tex}_{k}.png',k!='c') for k in 'chr'); [L(mp.outputs[0],i.inputs[0]) for i in(c,h,r)]; L(c.outputs[0],b.inputs['Base Color']); L(r.outputs[0],b.inputs['Roughness']); q=nt.nodes.new('ShaderNodeBump'); q.inputs['Strength'].default_value=.55; q.inputs['Distance'].default_value=.012; L(h.outputs[0],q.inputs['Height']); L(q.outputs[0],b.inputs['Normal'])
    if pic:
        i=img(pic+'.png',False); i.image.alpha_mode='CHANNEL_PACKED'; L(i.outputs[0],b.inputs['Base Color']); n=img(pic+'_NRM.png',True); k=nt.nodes.new('ShaderNodeNormalMap'); L(n.outputs[0],k.inputs['Color']); L(k.outputs[0],b.inputs['Normal'])
    return m
g=mode=='grey'; gm=mat('grey',GREY,.42)
if which=='stormold':
    m=gm if g else mat('p',GREY,.45,pic='D:/KSP_Dev/blender/hammer/Hammer')
    for o in bpy.data.objects: [setattr(s,'material',m) for s in o.material_slots]
elif which=='facetold':
    import old; old.start(); old.faceted_old(); m=mat('grey2',GREY,.42) if g else mat('p',GREY,tex='facetold',box=(-1.5,-5,10.3)); sc=bpy.context.scene
    for o in bpy.data.objects:
        if o.type=='MESH': [setattr(s,'material',m) for s in o.material_slots]
else:
    import new
    if which=='stormnew': box=(.9,-3.4,7.); M=dict(skin=gm,lead=gm,panel=gm,metal=gm) if g else dict(skin=mat('p',GREY,tex='storm',box=box),lead=mat('l',(.20,.225,.255),.38),panel=mat('pn',(.055,.068,.085),.45),metal=mat('mt',(.5,.5,.52),.3,1)); new.storm(M)
    else: new.faceted(dict(skin=gm if g else mat('p',GREY,tex='facet',box=(-1.5,-5,10.3))))
storm='storm' in which
print('TRIS',which,sum(len(p.vertices)-2 for o in bpy.data.objects if o.type=='MESH' for p in o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh().polygons))
sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=48; w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; nt=w.node_tree; bg=next(n for n in nt.nodes if n.type=='BACKGROUND'); co=nt.nodes.new('ShaderNodeTexCoord'); se=nt.nodes.new('ShaderNodeSeparateXYZ'); ra=nt.nodes.new('ShaderNodeValToRGB'); nt.links.new(co.outputs['Generated'],se.inputs[0]); nt.links.new(se.outputs[2],ra.inputs[0]); nt.links.new(ra.outputs[0],bg.inputs[0]); e=ra.color_ramp.elements; e[0].color=(.13,.15,.17,1); e[0].position=0; e[1].color=(.36,.42,.52,1); e[1].position=.9; x=e.new(.06); x.color=(.74,.76,.80,1); bg.inputs[1].default_value=.6; sc.view_settings.view_transform='AgX'; sc.view_settings.look='AgX - Medium High Contrast'
l=bpy.data.lights.new('s','SUN'); l.energy=4.2; l.angle=.09; o=bpy.data.objects.new('s',l); o.rotation_euler=(-.98,-.42,0) if 0 else Vector((-.72,.42,.62)).to_track_quat('Z','Y').to_euler(); sc.collection.objects.link(o)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; sc.render.resolution_x,sc.render.resolution_y=960,600
p,t,L=((8.4,6.0,5.2),(3.75,-1.15,.2),42) if storm else ((8.6,7.0,6.4),(1.35,-1.25,.2),40)
if len(A)>2 and A[2]=='low': p,t,L=((8.2,3.4,1.15),(3.3,-.7,.2),40) if storm else ((7.6,5.2,1.5),(1.2,-.5,.1),38)
p,t,L=(p,t,L) if len(A)<3 else (((7.6,-7.0,4.6),(3.65,-.75,.15),42) if storm else ((7.6,-9.0,6.0),(1.5,-1.5,.1),36)); p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=L; sc.render.filepath=f'{H}/r_{which}_{mode}{"_back" if len(A)>2 else ""}.png'; bpy.ops.render.render(write_still=True)
