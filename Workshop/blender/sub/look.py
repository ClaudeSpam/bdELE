"""Quick grey pictures. args: A|B ext|int views  (int: the inside only)"""
import bpy,sys,os,math,json; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from slines import *; from mathutils import Matrix,Vector
K,W,VS=sys.argv[sys.argv.index('--')+1:][:3]; s=Sub(K); k=s.R/4.6; bpy.ops.wm.read_factory_settings(use_empty=True); T=Matrix.Translation; D={}
with bpy.data.libraries.load(f'{H}/pv_{W}_{K}.blend') as (a,b): b.objects=list(a.objects)
for o in b.objects: D[o.name.split('.')[0]]=o
def put(n,M): o=D[n].copy(); bpy.context.collection.objects.link(o); o.matrix_world=M
if W=='ext':
    E=json.load(open(f'{H}/ext_{K}.json')); fx,fy,fz=E['fin']; x0,ty=E['tail']
    for n in('Bow','Hull','Stern','Sail','SailGlass'): put(n,Matrix())
    for i,p in enumerate(E['tubeDoor']): put(f'tubeDoor{i+1}',T(p))
    for p in E['cells']: put('lid',T((p[0],p[1],p[2]+.018)))
    put('planeFR',T((fx,fy,fz))); put('planeFL',T((-fx,fy,fz))); put('propR',T(E['prop']))
    for a in(45,135,-45,-135): put('blade',Matrix.Rotation(-math.radians(a),4,'Y')@T((x0,ty,0)))
    up=4.8*k if 'up' in sys.argv else 0
    for n,p in zip('ABCD',E['mast']): put('mast'+n,T((p[0],p[1],p[2]+.03+up)))
else: [put(n,Matrix()) for n in D]
def mt(n): return bpy.data.materials.get(n) or bpy.data.materials.new(n)
def ker(x,y,z):
    bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=.17,depth=.5,location=(x,y,z+.27)); bpy.context.object.data.materials.append(mt('suit')); bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=10,radius=.25,location=(x,y,z+.75)); bpy.context.object.data.materials.append(mt('suit'))
yy=s.Y; L_,M_,U_=s.decks
if W=='ext': [ker(*p) for p in((0,yy['M'],s.ztop(0)),(.4,s.cut[1]-1,s.ztop(5)),tuple(E['well']))]
else: [ker(*p) for p in((0,yy['C']+3,M_),(.6,yy['C']+7,M_),(0,yy['H']+1.5,M_),(-.6,yy['M']+3,M_),(0,yy['X']-2,M_),(0,yy['C']+4,L_),(0,yy['C']+5,U_),(0,2,M_),(.3,-5,M_),(-.3,-8,L_))]
C=dict(hull=(.34,.36,.39),deck=(.20,.21,.22),bulk=(.4,.4,.42),white=(.85,.85,.85),grey=(.5,.52,.54),dark=(.15,.16,.17),black=(.03,.03,.03),bronze=(.72,.52,.24),skin=(.36,.38,.41),glass=(.12,.28,.38),lid=(.30,.31,.33),orange=(.85,.42,.12),tread=(.28,.29,.3),metal=(.6,.6,.62),suit=(.95,.75,.2),panel=(.62,.65,.66),lino=(.30,.36,.40),ceil=(.8,.8,.78),frame=(.46,.49,.52),lamp=(1,.96,.8),screen=(.05,.35,.4),seat=(.15,.17,.2),cream=(.80,.78,.70),bunk=(.22,.32,.44),red=(.7,.1,.08),green=(.25,.42,.34),pipe=(.55,.58,.6),glow=(.3,.75,1),tube=(.82,.83,.82),torp=(.20,.36,.30),wood=(.5,.33,.2))
for m in bpy.data.materials: m.diffuse_color=(*C.get(m.name.split('.')[0],(1,0,1)),1)
sc=bpy.context.scene; sc.render.engine='BLENDER_WORKBENCH'; sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='MATERIAL'; sh.show_cavity=True; sh.cavity_type='BOTH'; sh.show_backface_culling=True; sh.show_shadows=W=='ext'
wd=bpy.data.worlds.new('w'); wd.color=(.80,.84,.88); sc.world=wd; c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_end=900; c.data.clip_start=.03
q=s.L/72; e=1.0
V=dict(bow=((34*q,62*q,16*q),(0,6*q,0),40),stern=((-30*q,-62*q,16*q),(0,-10*q,0),40),side=((200,0,0),(0,0,0),0),plan=((0,0,200),(0,.01,0),0),face=((9*q,60*q,3),(0,30*q,0),50),tail=((14*q,-52*q,5),(0,-30*q,0),45),sail=((13*k,s.sail[1]+9*k,s.R+7.5*k),(0,sum(s.sail[:2])/2,s.R+2*k),40),deck=((1.2,s.sail[0]-9*k,s.R+1.9),(0,s.sail[1],s.R+2.0),26),
 ctl=((.0,yy['C']+.4,M_+1.55),(0,yy['F'],M_+.7),17),ctl2=((-2.6,yy['F']-1.0,M_+1.6),(1.6,yy['C'],M_+.5),16),torp=((0,yy['C']+.4,L_+1.5),(0,yy['F'],L_+.7),17),bunk=((0,yy['C']+.4,U_+1.4),(0,yy['F'],U_+.8),17),hall=((.0,yy['H']+.3,M_+1.6),(0,yy['C'],M_+.8),15),mess=((2.6,yy['H']-.4,M_+1.6),(-1.4,yy['M'],M_+.4),15),eng=((0,yy['X']-.25,M_+1.5),(0,yy['E'],M_+.2),15),reac=((0,yy['T']-.2,M_+1.3),(0,yy['X'],M_+1.0),16),mis=((0,yy['M']-.3,M_+1.5),(0,yy['T'],M_+1.5),17),mis2=((-4.6,yy['M']-.6,M_+1.7),(-2.5,yy['T'],M_+1.9),17),misl=((0,yy['M']-.3,L_+1.5),(0,yy['T'],L_+1.0),17),halu=((0,yy['H']+.3,U_+1.5),(0,yy['C'],U_+.7),15))
for v in VS.split(','):
    p,t,l=V[v]; c.location=p; c.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler(); c.data.type='ORTHO' if not l else 'PERSP'; c.data.ortho_scale=s.L*1.06; c.data.lens=l or 35; sc.render.resolution_x,sc.render.resolution_y=1000,560; sc.render.filepath=f'{H}/look_{K}_{v}.png'; bpy.ops.render.render(write_still=True)
