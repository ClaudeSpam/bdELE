"""Textured check of a cabin with seated kerbals. args: driver|basket"""
import bpy,sys,os,math; from mathutils import Vector,Matrix; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from shape import *; import json
WH=sys.argv[-1]; J=json.load(open(f'{H}/{WH}.json')); bpy.ops.wm.open_mainfile(filepath=f'{H}/{WH}.blend'); sc=bpy.context.scene; O=bpy.data.objects; src=open(H+'/../truck/mock.py').read(); F=0; exec(src[src.index('def mat('):src.index('M,b=mat')]); T=lambda *p:Matrix.Translation(p); cab=[o for o in O if o.type=='MESH']
M,b=mat('cab',(1,1,1),.6); nt=M.node_tree; t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(f"{H}/{'TankDriver' if WH=='driver' else 'TankBasket'}.png"); t.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(t.outputs[0],b.inputs['Base Color']); M.use_backface_culling=True
for o in cab: o.data.materials.clear(); o.data.materials.append(M)
exec(src[src.index("G=mat('skin'"):src.index('people=')]); R=lambda d,ax:Matrix.Rotation(math.radians(d),4,ax); L=[]
if WH=='driver':
    O['lidD'].matrix_world=T(DX,DY-HR-.03,1.29); x,y,z=J['P']; kerbal(x,y,0,z); L=[((DX,1.1,1.18),5),((DX+.15,1.9,1.1),3)]; V=dict(a=((DX+.30,.98,1.17),(DX-.05,1.85,.80),15),b=((DX-.05,DY+.10,1.06),(DX,DY+.60,.82),16))
else:
    for s in(1,-1): q=O['lidin'] if s>0 else O['lidin'].copy(); s<0 and sc.collection.objects.link(q); q.matrix_world=T(s*CX,-HR-.03,.645)
    B=T(0,0,GZ); O['breech'].matrix_world=B; O['block'].matrix_world=B@T(0,0,-.17); O['shield'].matrix_world=B; O['door'].matrix_world=T(.21,-.735,.40); O['ram'].matrix_world=T(0,-.82,.36); O['round'].matrix_world=T(0,-.50,.36); O['stub'].matrix_world=T(0,0,-5)
    path=[(-.42+.14*k,.36) for k in range(7)]+[(.50,.435)]+[(.42-.14*k,.51) for k in range(7)]+[(-.50,.435)]
    for k,(x,z) in enumerate(path):
        if k!=3: q=O['round'].copy(); sc.collection.objects.link(q); q.matrix_world=T(x,-1.15,z)
    for p in(J['PC'],J['PG']): kerbal(p[0],p[1],0,p[2])
    L=[((-.47,-.3,.55),4),((.47,-.3,.55),4),((0,.2,-.2),4),((0,-1.1,.60),4)]; V=dict(f=((-.47,.20,.40),(-.47,.62,.10),14),g=((.47,.20,.40),(.47,.62,.10),14),h=((-.47,.14,.42),(.05,-.75,.36),13))
sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=24; w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; bg=next(x for x in w.node_tree.nodes if x.type=='BACKGROUND'); bg.inputs[0].default_value=(.8,.84,.9,1); bg.inputs[1].default_value=.7
for p,e in L: l=bpy.data.lights.new('l','POINT'); l.energy=e; l.shadow_soft_size=.1; o=O.new('l',l); o.location=p; sc.collection.objects.link(o)
c=O.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_start=.02; sc.render.resolution_x,sc.render.resolution_y=960,640
for n,(p,t,l) in V.items(): p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=l; sc.render.filepath=f'{H}/c_{n}.png'; bpy.ops.render.render(write_still=True)
