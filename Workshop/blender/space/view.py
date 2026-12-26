"""Preview from the same table as the game. args: -- name t out.png [textured] ; t: one number, or legs,fins,doors for the lifter"""
import sys; sys.path[:0]=['D:/KSP_Dev/blender/space','D:/KSP_Dev/blender']; import bpy,math,os,rig,numpy as np; from rig import *; a=sys.argv[sys.argv.index('--')+1:]; W,ts,out=a[:3]; TX='textured' in a; cam=[float(x) for x in a[3].split(',')] if len(a)>3 and ',' in a[3] else None
bpy.ops.wm.open_mainfile(filepath=f'{H}/{W}.blend'); src={o.name:o for o in bpy.data.objects if o.type=='MESH'}; T=[float(x) for x in ts.split(',')]
if W=='Lifter': fix,mv,eng=rig.lifter(); at=dict(zip(('legs','fins','doors'),T))
else: fix,mv=rig.sat(W); eng=[]; at={'unfold':T[0]}
if W=='Relay' and T[0]<.5: me=src['umbrella'].data; sid=np.empty(len(me.vertices),int); me.attributes['sid'].data.foreach_get('value',sid); me.vertices.foreach_set('co',np.load(H+'/umbrella_shut.npy')[sid].ravel()); me.update()
def pose(K,t):
    i=0
    while i<len(K)-2 and t>K[i+1][0]: i+=1
    A,B=K[i],K[min(i+1,len(K)-1)]; f=max(0,min(1,(t-A[0])/max(1e-6,B[0]-A[0]))); q=A[1].to_quaternion().slerp(B[1].to_quaternion(),f); s=[x+(y-x)*f for x,y in zip(A[2],B[2])]; return Tr(*A[1].translation.lerp(B[1].translation,f))@q.to_matrix().to_4x4()@Matrix.Diagonal((*s,1))
sc=bpy.context.scene; mat=bpy.data.materials.new('v'); mat.use_nodes=True; nt=mat.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value=.45
if TX: im=nt.nodes.new('ShaderNodeTexImage'); im.image=bpy.data.images.load(f'{H}/Space{W}.png'); im.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(im.outputs[0],b.inputs['Base Color']); mp=nt.nodes.new('ShaderNodeMath'); mp.operation='MULTIPLY_ADD'; mp.inputs[1].default_value=-.62; mp.inputs[2].default_value=.78; nt.links.new(im.outputs[1],mp.inputs[0]); nt.links.new(mp.outputs[0],b.inputs['Roughness']); ml=nt.nodes.new('ShaderNodeMath'); ml.operation='MULTIPLY'; ml.inputs[1].default_value=.7; nt.links.new(im.outputs[1],ml.inputs[0]); nt.links.new(ml.outputs[0],b.inputs['Metallic'])
def add(p,m): o=bpy.data.objects.new(p,src[p].data); sc.collection.objects.link(o); o.matrix_world=m; o.data.materials.clear(); o.data.materials.append(mat)
for o in src.values(): o.hide_render=True; o.location=(0,0,0)
for p,m in fix: add(p,m)
for e in eng: add('engine',e)
W0={n:pose(v[2],at[v[0]]) for n,v in mv.items()}
for n,v in mv.items():
    if v[1]: add(v[1],(W0[v[4]] if len(v)>4 else I4)@W0[n]@v[3])
for o in list(bpy.data.objects):
    if o.type in('LIGHT','CAMERA'): bpy.data.objects.remove(o)
H0=13 if W=='Lifter' else 1.7; D=46 if W=='Lifter' else (17 if T[0]>.5 else 9); el,az,tz=(12,-60,H0)
if cam: az,el,D,tz=cam
c=bpy.data.cameras.new('c'); c.lens=50; co=bpy.data.objects.new('c',c); sc.collection.objects.link(co); d=Vector((math.cos(math.radians(az))*math.cos(math.radians(el)),math.sin(math.radians(az))*math.cos(math.radians(el)),math.sin(math.radians(el)))); co.location=Vector((0,0,tz))+d*D; co.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler(); sc.camera=co
l=bpy.data.lights.new('s','SUN'); l.energy=3.6; l.angle=.02; lo=bpy.data.objects.new('s',l); lo.rotation_euler=(math.radians(52),0,math.radians(az+50)); sc.collection.objects.link(lo); w=sc.world or bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; next(n for n in w.node_tree.nodes if n.type=='BACKGROUND').inputs[0].default_value=(.30,.36,.43,1)
sc.render.engine='CYCLES'; sc.cycles.samples=20; sc.cycles.use_denoising=True; sc.render.resolution_x,sc.render.resolution_y=(620,900) if W=='Lifter' else(700,620); sc.render.threads_mode='FIXED'; sc.render.threads=3; sc.view_settings.view_transform='Standard'; sc.render.filepath=out; bpy.ops.render.render(write_still=True)
