import bpy,sys,os,json,math; from mathutils import Vector,Matrix,Quaternion; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from shape import *
bpy.ops.wm.open_mainfile(filepath=H+'/interior_pv.blend'); J=json.load(open(H+'/interior.json')); sc=bpy.context.scene; D={o.name:o for o in bpy.data.objects}; [setattr(o,'hide_render',True) for o in D.values()]
C=dict(cream=(.62,.61,.57),ceil=(.70,.70,.68),panel=(.14,.16,.18),carpet=(.035,.05,.09),trim=(.55,.56,.57),dash=(.05,.055,.065),black=(.012,.012,.014),seat=(.03,.07,.17),seatb=(.17,.09,.045),seatc=(.04,.045,.055),wood=(.22,.11,.05),orange=(.62,.13,.02),metal=(.4,.41,.42),shutter=(.45,.45,.42),bunk=(.12,.045,.03),blanket=(.24,.05,.03),tank=(.42,.45,.35),button=(.06,.07,.08),keys=(.03,.03,.035),door=(.55,.56,.55),glassin=(.3,.5,.7),gauge=(.8,.8,.75))
E=dict(lamp=(1,.96,.88),exit=(.1,.8,.3),led=(.1,.9,.3),ledo=(1,.4,.05),scrM=(.03,.12,.25),scrR=(.02,.25,.1),scrT=(.03,.12,.25),scrB=(.03,.12,.25),scrN=(.02,.25,.1))
for m in bpy.data.materials:
    m.use_nodes=True; nt=m.node_tree; nt.nodes.clear(); o=nt.nodes.new('ShaderNodeOutputMaterial'); b=nt.nodes.new('ShaderNodeBsdfPrincipled'); nt.links.new(b.outputs[0],o.inputs[0]); b.inputs['Base Color'].default_value=(*C.get(m.name,(1,0,1) if m.name not in E else E[m.name]),1); b.inputs['Roughness'].default_value=.5; m.use_backface_culling=True
    if m.name in E: b.inputs['Emission Color'].default_value=(*E[m.name],1); b.inputs['Emission Strength'].default_value=1.3
shown=[]
def put(g,M_): o=D[g].copy(); sc.collection.objects.link(o); o.hide_render=False; o.matrix_world=M_; shown.append(o)
def show(layouts):
    for o in shown: bpy.data.objects.remove(o)
    shown.clear(); put('Shell',Matrix()); put('Trim',Matrix())
    for g,(c,q) in J['place'].items():
        if not g.endswith('2'): put(g,Matrix.Translation(c)@Quaternion(q).to_matrix().to_4x4())
    for n in layouts:
        for g,x,y,z,yaw in J['lay'][n]: put(g,Matrix.Translation((x,y,z))@Matrix.Rotation(math.radians(yaw),4,'Z'))
sc.render.engine='BLENDER_EEVEE'; w=bpy.data.worlds.new('w'); w.use_nodes=True; sc.world=w; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.45,.65,.9,1); bg.inputs[1].default_value=.6
for y in(17,14,10,6,2,-2,-6,-10,-12.8): l=bpy.data.lights.new('l','POINT'); l.energy=22; l.shadow_soft_size=.5; o=bpy.data.objects.new('l',l); o.location=(0,y,1.1 if y>15 else 1.6); sc.collection.objects.link(o)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_start=.02; sc.render.resolution_x,sc.render.resolution_y=1400,800; sc.view_settings.view_transform='Standard'
V=dict(eye=([], (-.52,16.18,.80),(-.15,17.6,.55),15),desk=([],(0,15.6,1.05),(0,17,.35),17),back=([],(0,16.9,1.0),(0,14,.1),15),entry=(['AirCabin'],(0,11.9,.45),(0,14,.0),16),air=(['AirCabin','AirTail'],(.69,6.3,.45),(.2,-6,-.1),17),biz=(['AirCabin'],(0,7.2,.6),(0,12,-.2),15),tank=(['TankCabin','TankTail'],(0,7,.5),(0,-4,-.1),16),boom=(['TankCabin','TankTail'],(0,-11.6,.5),(0,-13.5,.1),16),watch=(['WatchCabin','WatchTail'],(0,6.9,.5),(0,-3,-.2),16),cons=(['WatchCabin'],(.6,3.0,.5),(1.3,4.6,-.1),18),wt=(['WatchTail'],(0,-8.2,.5),(0,-13,-.1),16),rest=(['TankCabin'],(0,7.3,.5),(0,12,-.2),16))
for n in sys.argv[sys.argv.index('--')+1].split(','):
    lay,p,t,L=V[n]; show(lay); p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=L; sc.render.filepath=f'{H}/q_{n}.png'; bpy.ops.render.render(write_still=True)
