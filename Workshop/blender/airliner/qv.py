"""Quick pictures of the assembled versions. args after --: list of view names"""
import bpy,math,sys,os; from mathutils import Vector,Matrix; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from shape import *
bpy.ops.wm.open_mainfile(filepath=H+'/quick.blend'); sc=bpy.context.scene; D={o.name:o for o in bpy.data.objects}; [setattr(o,'hide_render',True) for o in D.values()]; sc.render.threads_mode='FIXED'; sc.render.threads=2
LIV=dict(air=((.72,.73,.74),(.02,.09,.20),(.95,.42,.06),(.55,.58,.61)),cargo=((.70,.70,.68),(.10,.11,.13),(.80,.22,.05),(.42,.44,.46)),tank=((.40,.43,.46),(.27,.30,.33),(.85,.55,.08),(.33,.36,.39)),watch=((.55,.58,.61),(.16,.20,.26),(.12,.42,.62),(.42,.45,.48)))
C=dict(mask=(.015,.016,.02),glass=(.02,.035,.05),seam=(.10,.10,.11),door=(.80,.81,.82),black=(.012,.012,.013),duct=(.35,.36,.38),metal=(.62,.63,.65),chrome=(.85,.86,.88),dark=(.06,.06,.065),fan=(.10,.105,.12),steel=(.62,.63,.64),hub=(.75,.75,.74),tyre=(.018,.018,.018),lamp=(1,.97,.85),red=(.75,.03,.02),green=(.05,.6,.1),trim=(.70,.71,.72),panel=(.35,.37,.4),cream=(.7,.7,.66),lampw=(1,1,.9),dome=(.05,.055,.065),slat=(.50,.51,.53),orange=(.88,.32,.04),tread=(.12,.13,.14),boom=(.60,.62,.64))
def mats(v):
    A,B,S_,G=LIV[v]; col=dict(C); col.update(move=tuple(c*.88 for c in A) if v!='tank' else (.36,.39,.42),belly=G,door=tuple(c*.95 for c in A))
    for m in bpy.data.materials:
        m.use_nodes=True; nt=m.node_tree; nt.nodes.clear(); o=nt.nodes.new('ShaderNodeOutputMaterial'); b=nt.nodes.new('ShaderNodeBsdfPrincipled'); nt.links.new(b.outputs[0],o.inputs[0]); b.inputs['Roughness'].default_value=.12 if m.name in('glass','chrome') else .33; b.inputs['Metallic'].default_value=1 if m.name in('chrome','metal','steel') else 0; b.inputs['Base Color'].default_value=(*col.get(m.name,A),1); m.use_backface_culling=True
        if m.name=='dome':
            tc=nt.nodes.new('ShaderNodeTexCoord'); s=nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(tc.outputs['Object'],s.inputs[0]); a=nt.nodes.new('ShaderNodeMath'); a.operation='ABSOLUTE'; nt.links.new(s.outputs[0],a.inputs[0]); l_=nt.nodes.new('ShaderNodeMath'); l_.operation='LESS_THAN'; l_.inputs[1].default_value=.85; nt.links.new(a.outputs[0],l_.inputs[0]); x_=nt.nodes.new('ShaderNodeMix'); x_.data_type='RGBA'; x_.inputs[6].default_value=(.05,.055,.065,1); x_.inputs[7].default_value=(.75,.76,.77,1); nt.links.new(l_.outputs[0],x_.inputs[0]); nt.links.new(x_.outputs[2],b.inputs['Base Color'])
        if m.name in('skin','door','move'):
            p=nt.nodes.new('ShaderNodeNewGeometry'); s=nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(p.outputs['Position'],s.inputs[0])
            def M(op,a,c,k=None):
                n=nt.nodes.new('ShaderNodeMath'); n.operation=op
                for i,q in enumerate((a,c,k)):
                    if q is None: continue
                    (nt.links.new(q,n.inputs[i]) if hasattr(q,'links') else setattr(n.inputs[i],'default_value',q))
                return n.outputs[0]
            def mix(f,a,c):
                n=nt.nodes.new('ShaderNodeMix'); n.data_type='RGBA'; nt.links.new(f,n.inputs[0]); 
                for i,q in((6,a),(7,c)): (nt.links.new(q,n.inputs[i]) if hasattr(q,'links') else setattr(n.inputs[i],'default_value',(*q,1)))
                return n.outputs[2]
            X,Y,Z=s.outputs; inb=M('LESS_THAN',M('ABSOLUTE',X,0),2.3); base=A if m.name!='move' else col['move']
            low=M('MULTIPLY',inb,M('LESS_THAN',Z,-1.05)); c1=mix(low,base,G)
            sw=M('ADD',Y,M('MULTIPLY',Z,1.05)); t=M('MULTIPLY',M('LESS_THAN',sw,-10.6),M('MULTIPLY',inb,M('GREATER_THAN',M('ADD',Z,M('MULTIPLY',Y,.12)),-2.6))); t2=M('MULTIPLY',t,M('GREATER_THAN',sw,-11.5)); c2=mix(t2,mix(t,c1,B),S_)
            nt.links.new(c2,b.inputs['Base Color'])
BASE=['Nose','Cabin','Tail','Belly','Fin','Rudder','Port','PortDoor','MWell','NWell']; WG=['WingIn','WingOut','SlatIn','SlatOut','FlapA','FlapB','Flaperon','Aileron','SpoilA','SpoilB','TipLamp','Stab','Elevator']; GEAR=['MLeg','MAxle','MTyre','MDoor']; NOSE=['NLeg','NAxle','NTyre','NDoor','LampG']
shown=[]
def put(n,M_=Matrix(),mir=False): o=D[n].copy(); o.data=D[n].data; sc.collection.objects.link(o); o.hide_render=False; o.matrix_world=(Matrix.Scale(-1,4,(1,0,0)) if mir else Matrix())@M_; shown.append(o)
def craft(v,gear=True,boom=0):
    for o in shown: bpy.data.objects.remove(o)
    shown.clear(); mats(v); [put(n) for n in BASE]
    for m in(0,1): [put(n,Matrix(),m) for n in WG+(GEAR if gear else [])]; [put(n,Matrix.Translation((ENG[0],ENG[2],ENG[1])),m) for n in('Engine','Fan')]
    if gear: [put(n) for n in NOSE]
    if v=='air': [put(k) for k in('WinC','WinT')]
    if v!='cargo': put('TailBelly')
    put('MidC' if v=='cargo' else 'MidA')
    if v=='cargo':
        [put(k) for k in('Hold','HoldT')]; op=gear; T=Matrix.Translation((0,-8,FC)); put('RampPlate',T@Matrix.Rotation(math.radians(27 if op else 0),4,'X')@T.inverted())
        for s,g in((1,'PetalR'),(-1,'PetalL')):
            A_,B_=Vector(O(-8,s*(180-RA))),Vector(O(-15.6,s*(180-RA))); ax=(A_-B_).normalized(); T=Matrix.Translation(A_); put(g,T@Matrix.Rotation(math.radians((-s*105) if op else 0),4,ax)@T.inverted())
        A_=Vector(SX(HATCH[0],HATCH[3],-1)); T=Matrix.Translation(A_); put('CargoDoor',T@Matrix.Rotation(math.radians(120 if op else 0),4,'Y')@T.inverted())
    if v=='tank': put('TankerBits'); B=Matrix.Translation((0,BP[0],BP[1]-.18))@Matrix.Rotation(math.radians(-15+boom),4,'X'); [put(n,B) for n in('Boom','BoomFins')]; put('BoomTube',B@Matrix.Translation((0,-2.2 if boom else 0,0)))
    if v=='watch': [put(n) for n in('Dome','DomeStrut','SentryBits')]
sc.render.engine='BLENDER_EEVEE'; w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.62,.72,.84,1); bg.inputs[1].default_value=.75; sc.view_settings.view_transform='Standard'
l=bpy.data.lights.new('s','SUN'); l.energy=3.4; l.angle=.05; o=bpy.data.objects.new('s',l); o.rotation_euler=(.75,.25,.6); sc.collection.objects.link(o)
bpy.ops.mesh.primitive_plane_add(size=600,location=(0,0,GND)); gp=bpy.context.object; gm=bpy.data.materials.new('ground_'); gp.data.materials.append(gm)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_end=900; sc.render.resolution_x,sc.render.resolution_y=1400,800
V=dict(a1=('air',1,0,(30,41,6),(0,.5,.6),40),a2=('air',1,0,(-40,-40,14),(0,-2,.6),40),a3=('air',0,0,(9,30,1.2),(0,12,-.3),50),a4=('air',1,0,(14,14.5,-.6),(6.2,1.5,-1.8),46),plan=('air',0,0,(0,-1,110),(0,-1.01,0),80),side=('air',1,0,(95,-1,1),(0,-1,1.4),80),face=('air',1,0,(0,110,1),(0,0,1.6),80),
 h1=('cargo',1,0,(-3.5,-27,-1.6),(0,-4,-.3),24),h2=('cargo',1,0,(-15,14,1.5),(-1,6.5,0),34),h3=('cargo',1,0,(0,-7,.4),(0,12,-.4),20),g1=('air',1,0,(9,-9,-3.2),(2.5,-1,-1.9),30),g2=('air',1,0,(5,22,-3),(0,14.5,-2.2),40),
 c1=('cargo',1,0,(-26,-40,5),(0,-6,-.4),40),c2=('cargo',1,0,(-30,34,6),(0,3,.2),42),t1=('tank',0,24,(-27,-41,6),(0,-11,-.6),42),t2=('tank',1,0,(34,40,8),(0,1,.6),42),w1=('watch',0,0,(34,35,12),(0,-1.5,1.2),42),w2=('watch',1,0,(-32,-40,10),(0,-3,1.4),42),nose=('air',1,0,(6.5,26.5,1.6),(0,16.6,0),50),eng=('air',1,0,(13.5,-6.5,-.6),(6.6,1.5,-1.9),50),tip=('air',0,0,(30,-16,7),(17,-7,0),50))
for n in sys.argv[sys.argv.index('--')+1].split(','):
    v,g,b,p,t,L=V[n]; craft(v,g,b); gp.hide_render=not g or n in('face','side'); gm.use_nodes=True; pb=next(q for q in gm.node_tree.nodes if q.type=='OUTPUT_MATERIAL'); gm.node_tree.nodes.clear(); oo=gm.node_tree.nodes.new('ShaderNodeOutputMaterial'); bb=gm.node_tree.nodes.new('ShaderNodeBsdfDiffuse'); bb.inputs[0].default_value=(.32,.34,.35,1); gm.node_tree.links.new(bb.outputs[0],oo.inputs[0])
    p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=L; sc.render.filepath=f'{H}/q_{n}.png'; bpy.ops.render.render(write_still=True)
print('VIEWS done')
