"""Textured look at the painted plane. args: view livery ..."""
import bpy,sys,os; from mathutils import Vector; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from shape import *
bpy.ops.wm.open_mainfile(filepath=H+'/body.blend')
with bpy.data.libraries.load(H+'/bits.blend') as(a,b): b.objects=list(a.objects)
for o in b.objects: bpy.context.collection.objects.link(o)
def mt(t):
    m=bpy.data.materials.new(t); m.use_nodes=True; n=m.node_tree; i=n.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(f'{H}/tex/{t}.png'); i.image.alpha_mode='CHANNEL_PACKED'; b=next(q for q in n.nodes if q.type=='BSDF_PRINCIPLED'); n.links.new(i.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.4; return m
A=sys.argv[sys.argv.index('--')+1:]; sc=bpy.context.scene; sc.render.engine='BLENDER_EEVEE'; sc.render.resolution_x,sc.render.resolution_y=1500,700; w=bpy.data.worlds.new('w'); w.use_nodes=True; sc.world=w; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.55,.68,.85,1); bg.inputs[1].default_value=.8
l=bpy.data.lights.new('s','SUN'); l.energy=3; o=bpy.data.objects.new('s',l); o.rotation_euler=(.7,-.5,0); sc.collection.objects.link(o); c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; sc.view_settings.view_transform='Standard'
D=bpy.data.objects; BITS=[o.name for o in b.objects]; HIDE=['MidC','CargoDoor','TankerBits','SentryBits','DomeStrut','Dome','Boom','BoomTube','BoomFins','MWell','NWell','Port','PortDoor','PetalR','PetalL']
for n in('Engine','Fan'): D[n].location=(ENG[0],ENG[2],ENG[1])
for n in('Boom','BoomTube','BoomFins'): D[n].location=(0,BP[0],O(BP[0],180)[2]); D[n].rotation_euler=(.6,0,0)
from mathutils import Matrix
for n in BITS:
    if n in('Dome','Boom','BoomTube','BoomFins','NLeg','NAxle','NTyre','NDoor','NWell','LampG'): continue
    e=D[n].copy(); e.data=D[n].data.copy(); e.data.transform(Matrix.Scale(-1,4,(1,0,0))@D[n].matrix_basis); e.matrix_basis=Matrix(); e.name=n+'_l'; sc.collection.objects.link(e); e.hide_render=n in HIDE
VW=dict(side=((-46,2,3),(0,-1,.6),42),q=((26,34,7),(0,0,0),45),rear=((-24,-36,9),(0,-3,1),45),name=((-13,6,2),(0,3,.6),30),fin=((-20,-16,5),(0,-16,4),38),nose=((9,27,2),(0,15,0),40))
for k in range(0,len(A),2):
    v,L=A[k:k+2]; mb=mt('MerBody'+L); mi=mt('MerBits'+('Civ' if L in('Air','Cargo') else 'Mil'))
    for o in D:
        if o.type!='MESH': continue
        n=o.name.split('_l')[0]; o.data.materials.clear(); o.data.materials.append(mi if n in BITS else mb); [setattr(p,'material_index',0) for p in o.data.polygons]; h=n in HIDE
        if L=='Cargo': h=h and n not in('MidC','CargoDoor') or n in('MidA','WinC','WinT')
        if L in('Tanker','Sentry'): h=h and n not in(('TankerBits','Boom','BoomTube','BoomFins') if L=='Tanker' else('SentryBits','Dome','DomeStrut')) or n in('WinC','WinT')
        o.hide_render=h
    p,t,f=VW[v]; c.location=p; c.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler(); c.data.lens=f; sc.render.filepath=f'{H}/q_{v}{L}.png'; bpy.ops.render.render(write_still=True)
