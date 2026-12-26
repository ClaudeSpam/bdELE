"""Quick shaded pictures. args: -- quick|full views..."""
import bpy,sys,math; H='D:/KSP_Dev/navy/cargo'; sys.path.insert(0,H); from mathutils import Matrix,Vector,Euler; from assemble import *
A=sys.argv[sys.argv.index('--')+1:]; q=A[0]=='quick'; bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
for w in('hull','kit'):
    with bpy.data.libraries.load(f"{H}/{'quick_' if q else ''}{w}.blend") as (a,b): b.objects=a.objects
c_=lambda *t:tuple((v/255)**2.2 for v in t)
COL=dict(c0=c_(172,58,40),c1=c_(38,84,140),c2=c_(206,150,48),c3=c_(52,112,72),c4=c_(168,170,168),hatch=c_(136,76,58),coam=c_(150,152,148),red=c_(140,58,46),dark=c_(44,46,50),pipe=c_(172,176,176),white=c_(226,226,220),yellow=c_(222,166,36),metal=c_(150,153,156),grate=c_(110,114,118),red2=c_(190,44,34),grey=c_(134,138,142),dome=c_(222,222,214),ore=c_(92,68,52),green=c_(58,104,84),rope=c_(176,160,120),orange=c_(232,106,30),black=c_(24,25,28),bronze=c_(178,136,72),redhull=c_(140,52,42),lampR=c_(255,40,30),lampG=c_(40,255,90),lampW=c_(255,250,230),lamp=c_(255,246,220),win=c_(36,48,58),door=c_(80,98,110),funnel=c_(34,74,130),lino=c_(84,96,102),ceil=c_(212,212,204),panel=c_(186,190,184),glass=(.05,.09,.12),tread=c_(80,84,88),cream=c_(204,202,188),seat=c_(48,60,76),bunk=c_(60,84,116),screen=c_(24,90,96),chart=c_(214,206,176),hold=c_(120,96,80),bulk=c_(120,122,122),deck=c_(136,62,50),hull=c_(60,60,60))
for m in bpy.data.materials:
    if q:
        m.use_nodes=True; m.use_backface_culling=True; nt=m.node_tree; nt.nodes.clear(); o=nt.nodes.new('ShaderNodeOutputMaterial'); b=nt.nodes.new('ShaderNodeBsdfPrincipled'); nt.links.new(b.outputs[0],o.inputs[0]); n=m.name.split('.')[0]; b.inputs['Base Color'].default_value=(*COL.get(n,(1,0,1)),1); b.inputs['Roughness'].default_value=.6
def tex(nm):
    m=bpy.data.materials.new(nm); m.use_nodes=True; m.use_backface_culling=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); i=nt.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(f'{H}/{nm}.png'); i.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(i.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.6; n=nt.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(f'{H}/{nm}_NRM.png'); n.image.colorspace_settings.name='Non-Color'; k=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0],k.inputs['Color']); nt.links.new(k.outputs[0],b.inputs['Normal']); return m
hulls_={n for F in FORMS.values() for n in F.names}
if not q:
    mh,mk=tex('CargoHull'),tex('CargoKit')
    for o in bpy.data.objects:
        if o.type=='MESH' and o.name!='WheelGlass': [setattr(s,'material',mh if o.name in hulls_ else mk) for s in o.material_slots]
def paint(o,F):                                                                      # preview only: hull colours by height
    if not q: return
    me=o.data; T_=c_(30,72,134) if F.k=='C' else c_(38,42,50) if F.k=='T' else c_(46,108,82); mats=[]
    for nm,cc in(('top'+F.k,T_),('bot',c_(140,52,42)),('dk'+F.k,c_(96,110,104) if F.k!='T' else c_(140,58,46))):
        m=bpy.data.materials.get(nm)
        if not m: m=bpy.data.materials.new(nm); m.use_nodes=True; m.use_backface_culling=True; next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(*cc,1)
        me.materials.append(m); mats.append(len(me.materials)-1)
    for p in me.polygons:
        n=me.materials[p.material_index].name.split('.')[0]
        if n=='hull': p.material_index=mats[0] if p.center.z>.15 else mats[1]
        elif n=='deck': p.material_index=mats[2]
src={o.name:o for o in bpy.data.objects if o.type=='MESH'}
for F in FORMS.values(): [paint(src[n],F) for n in F.names]
TS=lambda p,r,s:Matrix.Translation(p)@Euler([math.radians(a) for a in r],'XYZ').to_matrix().to_4x4()@Matrix.Diagonal((*s,1))
def place(n,M,pose={},hide=()):
    if n.name in hide: return
    M=M@Matrix.Translation(n.pos)@Euler([math.radians(a) for a in pose.get(n.name,(0,0,0))],'XYZ').to_matrix().to_4x4()
    for g,p,r,s,mat in n.inst+([(n.glass,(0,0,0),(0,0,0),(1,1,1),0)] if hasattr(n,'glass') else []): o=bpy.data.objects.new(g,src[g].data); o.matrix_world=M@TS(p,r,s); sc.collection.objects.link(o)
    for k in n.kids: place(k,M,pose,hide)
OPEN={'foldF':(-88,0,0),'foldF2':(176,0,0),'foldA':(88,0,0),'foldA2':(-176,0,0)}
def ship(sh,X,Y,pose={},hide={}):
    F=FORMS[sh[0]]; Z=float_(sh)['level']; Z=-Z; c=Matrix.Translation((X,Y,Z)); [place(PARTS[n],c@Matrix.Translation((0,F.org[n],0)),{},('rope',)) for n in F.names]
    for key,p,at,nd,x,y,z in on(sh): place(PARTS[p],c@Matrix.Translation((x,y,z)),pose.get(key,{}),hide.get(key,()))
import ships
def whole(sh,X,Y):
    o=ships.one(sh); Z=0
    for g,R,t,*_ in o['fix']+o['glass']+[(a,b,c+p,d) for p,l in o['mov'].values() for a,b,c,d in l]:
        q=bpy.data.objects.new(g,src[g].data); M=Matrix([[*R[i],t[i]] for i in range(3)]+[[0,0,0,1]]); q.matrix_world=Matrix.Translation((X,Y,Z))@M; sc.collection.objects.link(q)
for i_,x_ in dict(C=0,T=75,TB=140,TG=205,S=-50).items(): whole(i_,x_,0)
sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=12; w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.45,.58,.75,1); bg.inputs[1].default_value=.75; sc.view_settings.view_transform='Standard'
l=bpy.data.lights.new('s','SUN'); l.energy=3.2; l.angle=.01; o=bpy.data.objects.new('s',l); o.rotation_euler=(.75,.5,.3); sc.collection.objects.link(o)
bpy.ops.mesh.primitive_plane_add(size=4000,location=(0,0,0)); g=bpy.data.materials.new('g'); g.use_nodes=True; next(n for n in g.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.02,.09,.13,1); bpy.context.object.data.materials.append(g); sea=bpy.context.object
for x,y,z in((1.2,0,2.0),(-2.2,-.5,2.0),(0,1.4,4.4)): l=bpy.data.lights.new('p','POINT'); l.energy=30; o=bpy.data.objects.new('p',l); o.location=(75+x,HY+1+y,3.6+10.4+z); sc.collection.objects.link(o)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_end=5000; c.data.clip_start=.05; sc.render.resolution_x,sc.render.resolution_y=960,540; WZ=3.6+10.4
V=dict(cbow=((-72,42,6),(-50,29,2),40),ccr=((-68,6,9),(-55,.5,6),40),box=((-62,2,6),(-50,1,4),35),front=((75,-20,16),(75,HY,12),30),all=((-150,230,120),(70,0,0),30),cont=((-115,75,38),(0,-2,8),30),tank=((150-40,95,32),(72,0,6),26),bulk=((190,70,40),(140,5,4),30),gas=((262,80,30),(205,0,8),30),coast=((-88,34,16),(-50,-3,4),32),stern=((40,-125,-0+14),(2,-70,4),30),bridge=((75-1.2,HY+1-2.3,WZ+2.55+1.75),(75+.6,HY+1+4,WZ+2.55+1.0),17),mess=((75-3.0,HY+1-3.4,WZ+1.85),(75+1.6,HY+1+1.4,WZ+.8),17),house=((75+30,HY-28,30),(75,HY,12),30),deck=((60,30,14),(75,5,4),26),under=((30,-125,-9),(0,-74,-2),30))
for n in A[1:]:
    p,t,f=V[n]; p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=f; sea.hide_render=n=='under'; sc.render.filepath=f'{H}/v_{n}.png'; bpy.ops.render.render(write_still=True)
