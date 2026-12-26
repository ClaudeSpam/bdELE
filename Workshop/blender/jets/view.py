"""view.py -- <plane> <quick|full> <views>: poses the finished fighter with its own hinge table"""
import bpy,sys,os,math,json; from mathutils import Matrix,Vector; A=sys.argv[sys.argv.index('--')+1:]; pl,mode,want=A; H=f'D:/KSP_Dev/blender/{pl}/'; q=mode=='quick'; bpy.ops.wm.open_mainfile(filepath=H+('final_quick.blend' if q else f'{pl}.blend')); sc=bpy.context.scene; RIG=json.load(open(H+'rig.json')); HI=RIG['hinge']; O=bpy.data.objects; G0=RIG['gnd']
COL=dict(skin=(.25,.265,.28),panel=(.30,.32,.34),glass=(.07,.09,.10),petal=(.14,.13,.13),duct=(.3,.31,.31),dark=(.03,.03,.03),black=(.015,)*3,bay=(.72,.72,.68),bayrib=(.55,.55,.5),steel=(.42,.43,.45),chrome=(.75,)*3,gearw=(.75,.75,.73),tyre=(.02,)*3,hub=(.6,.6,.58),lamp=(1,1,.85),navred=(.8,.05,.03),navgrn=(.05,.7,.15),orange=(.8,.28,.04),yellow=(.8,.6,.08),tub=(.2,.22,.23),dash=(.06,.065,.07),seat=(.1,.12,.08),shell=(.2,.21,.22),sensor=(.04,.05,.08),portin=(.7,.7,.66),screen=(.03,.10,.08),hazard=(.8,.6,.05),burner=(.10,.08,.07),blade=(.35,.36,.38))
if q:
    for m in bpy.data.materials: m.use_nodes=True; b=next((n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None); b and (setattr(b.inputs['Base Color'],'default_value',(*COL.get(m.name.split('.')[0],(.4,.4,.4)),1)),setattr(b.inputs['Roughness'],'default_value',.1 if m.name[:5] in('glass','senso') else .5))
else:
    tx=H+pl; m=bpy.data.materials.new('T'); m.use_nodes=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); i=nt.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(tx+'.png'); i.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(i.outputs[0],b.inputs['Base Color']); r=nt.nodes.new('ShaderNodeMath'); r.operation='MULTIPLY_ADD'; r.inputs[1].default_value=-.6; r.inputs[2].default_value=.72; nt.links.new(i.outputs[1],r.inputs[0]); nt.links.new(r.outputs[0],b.inputs['Roughness']); n=nt.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(tx+'_NRM.png'); n.image.colorspace_settings.name='Non-Color'; k=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0],k.inputs['Color']); nt.links.new(k.outputs[0],b.inputs['Normal'])
    gl=bpy.data.materials.new('see'); gl.use_nodes=True; gb=next(x for x in gl.node_tree.nodes if x.type=='BSDF_PRINCIPLED'); gb.inputs['Base Color'].default_value=(.10,.14,.17,1); gb.inputs['Roughness'].default_value=.05; gb.inputs['Alpha'].default_value=.22; gl.surface_render_method='BLENDED'
    for o in O:
        if o.type=='MESH': o.location=(0,0,0); [setattr(s,'material',gl if o.name in('Canopy','Windscreen') and s.material and s.material.name.startswith('glass') or s.material and s.material.name.startswith('hudglass') else m) for s in o.material_slots]
def rot(n,k): a,b,d=HI[n]; a,b=Vector(a),Vector(b); return Matrix.Translation(a)@Matrix.Rotation(math.radians(d*k),4,(b-a).normalized())@Matrix.Translation(-a)
def pose(gear=1,doors=None,can=0,port=0,ctl=0,nose=0):
    doors=gear if doors is None else doors
    for g,v in RIG['gear'].items():
        for p in('Leg','Axle','Tyre'): O[g+p].matrix_world=rot(g+'Leg',1-gear)
        if g=='N': O['LampF'].matrix_world=rot('NLeg',1-gear)
        for d in v['doors']: O[d].matrix_world=rot(d,doors)
    O['Canopy'].matrix_world=rot('Canopy',can); [setattr(O[n],'matrix_world',rot(n,port)) for n in('PortLeafR','PortLeafL')]
    if 'Nose' in O: O['Nose'].matrix_world=rot('Nose',nose)
    for n in HI:
        if n[:4] in('Flap','Aile','Slat','Rudd','Stab') and n in O: O[n].matrix_world=rot(n,ctl)
w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; b=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); b.inputs[0].default_value=(.55,.66,.80,1); b.inputs[1].default_value=.8
sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=16; sc.view_settings.view_transform='Standard'; l=bpy.data.lights.new('s','SUN'); l.energy=3.2; l.angle=.02; su=O.new('s',l); sc.collection.objects.link(su)
bpy.ops.mesh.primitive_plane_add(size=400,location=(0,0,G0)); gm=bpy.data.materials.new('g'); gm.use_nodes=True; next(n for n in gm.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.2,.2,.2,1); pn=bpy.context.object; pn.data.materials.append(gm)
c=O.new('c',bpy.data.cameras.new('c')); c.data.clip_start=.02; sc.collection.objects.link(c); sc.camera=c; sc.render.resolution_x,sc.render.resolution_y=1000,600
S1=(.5,.7,.8); U=(.5,.5,-.7); V=dict(n=((-3.6,9.2,1.3),(0,5.3,-.05),44,dict(nose=1),(-.4,.9,.7)),m=((-.9,8.0,.5),(.15,5.6,-.1),40,dict(nose=1),(-.2,.9,.6)),p=((-4.2,4.6,1.7),(0,2.8,.55),46,{},(-.5,.5,.8)),a=((-8,12,2.2),(0,.6,-.1),42,{},(-.6,.6,.8)),b=((8,-12,2.6),(0,-.8,0),42,dict(can=1),(.5,-.6,.8)),c=((-5,6.5,-1.2),(-.9,-1,-.6),40,{},(-.7,.5,.3)),d=((-4,3.5,-4.5),(-.4,-.4,-.4),34,{},U),e=((-5,-1.5,-5),(0,.2,-.3),32,dict(gear=0),U),f=((-4,1.5,-4.5),(-.5,-.4,-.4),34,dict(gear=.5,doors=1),U),g=((-2.4,5.4,2.4),(0,3.3,.45),40,dict(can=1),(-.4,.6,.9)),h=((.9,-1.4,2.5),(0,.5,.65),46,dict(port=1),(.4,-.3,.9)),i=((-3.2,3.6,.4),(-.6,1.6,-.2),40,{},(-.8,.3,.4)),j=((0,3.0,.80),(0,4.5,.42),20,dict(can=0),(.3,.5,1)),k=((-9,-9,5),(0,-.8,-.2),44,dict(ctl=1),(-.5,-.3,.9)),t=((0,0,20),(0,-.4,0),44,dict(gear=0),(.4,.4,1)),u=((-2.6,-1.6,-1.5),(-1,-1.5,-.5),34,{},(-.8,.1,-.2)))
for n in want:
    p,t,L,k,s=V[n]; pose(**k); pn.hide_render=n in 'defu'; su.rotation_euler=Vector(s).to_track_quat('Z','Y').to_euler(); c.location=p; c.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler(); c.data.lens=L; O['Canopy'].hide_render=O['Windscreen'].hide_render=n=='j'; sc.render.filepath=f'{H}f_{n}.png'; bpy.ops.render.render(write_still=True)
