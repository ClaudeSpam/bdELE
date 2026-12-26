"""Fast look at the assembled plane from the pv_*.blend files, no textures. args: views"""
import bpy,sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from shape import *; from mathutils import Matrix,Vector
bpy.ops.wm.read_factory_settings(use_empty=True); T=Matrix.Translation; D={}; OPEN='open' in sys.argv; views=sys.argv[sys.argv.index('--')+1].split(',')
def lib(f):
    with bpy.data.libraries.load(f'{H}/pv_{f}.blend') as (a,b): b.objects=list(a.objects)
    for o in b.objects: D[o.name.split('.')[0]]=o
[lib(f) for f in('nose','hold','tail','wing','misc')]
def put(n,M=Matrix(),mir=False):
    o=D[n].copy(); bpy.context.collection.objects.link(o); o.matrix_world=(Matrix.Scale(-1,4,(1,0,0)) if mir else Matrix())@M; o['g']=n; return o
[put(n) for n in('Nose','LampF','Bulk')]; [put('hold',T((0,-2.5-5*i,0))) for i in range(4)]; [put(n,T((0,-10,0))) for n in('hump','beacon')]
Z=T((0,-20,0)); put('Tail',Z); put('LampR',Z)
piv=lambda y,z,a:T((0,y,z))@Matrix.Rotation(math.radians(a),4,'X')@T((0,-y,-z))
put('ramp',Z@piv(0,FL,RDOWN+RUP if OPEN else 0)); put('cdoor',Z@piv(DOOR[1],S(TS,DOOR[1],180)[2],38 if OPEN else 0))
for m in(0,1):
    [put(n,Matrix(),m) for n in('wingIn','flap','wingOut','aileron')]
    for (x,) in ENG: le,c,z=wing(x); E=T((x,le+.2,z-1.95)); put('engine',E,m); put('fan',E,m)
    put('sponson',T((0,-14,0)),m)
    for y in(-12.7,-15.3):
        G=T((3.15,y,GND+.55)); put('axle',G,m); put('leg',G,m); [put('tyre',G@T((d,0,0)),m) for d in(-.4,0,.4)]
    put('tyre',T((.22,4.2,GND+.55)),m)
FIN=T((0,-23.6,3.3)); [put(n,FIN) for n in('fin','rudder')]; [put(n,FIN@T((0,-.50*6.25-.3,6.25))) for n in('stab','elev')]
[put(n,T((0,4.2,GND+.55))) for n in('naxle','nleg')]
C=dict(skin=(.72,.74,.76),band=(.6,.62,.64),lining=(.62,.66,.6),frame=(.5,.54,.5),tread=(.35,.36,.38),dark=(.22,.23,.25),black=(.06,.06,.07),orange=(.85,.42,.12),metal=(.6,.6,.62),lamp=(1,.95,.8),net=(.55,.3,.2),glass=(.1,.2,.3),door=(.8,.8,.78),light=(1,1,.9),red=(.8,.1,.1),panel=(.5,.52,.54),shutter=(.7,.7,.66),move=(.60,.63,.67),rubber=(.07,.07,.08),chrome=(.85,.85,.88),glowy=(1,.5,.1))
for m in bpy.data.materials: m.diffuse_color=(*C.get(m.name.split('.')[0],(1,0,1)),1); m.use_backface_culling=True
sc=bpy.context.scene; sc.render.engine='BLENDER_WORKBENCH'; sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='MATERIAL'; sh.show_cavity=True; sh.cavity_type='BOTH'; sh.show_backface_culling=True
w=bpy.data.worlds.new('w'); w.color=(.80,.84,.88); sc.world=w; c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_end=400
V=dict(front=((26,34,6),(0,-6,0),32),nose=((9,19,2.5),(0,5,0),38),left=((-13,15,-1),(0,4,-.5),34),rear=((-12,-46,1.5),(0,-22,0),30),hold=((-.5,-.9,-.6),(0,-20,-.8),20),aft=((1.2,-19,-.4),(0,-1,-.3),20),low=((14,2,-3.0),(0,-14,-1),24),top=((28,-46,26),(0,-14,0),32),ramp=((0,-36,-1.6),(0,-10,.2),32),wing=((24,8,3),(7,-10,1.5),34))
for v in views:
    p,t,l=V[v]; c.location=p; c.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler(); c.data.lens=l; sc.render.resolution_x,sc.render.resolution_y=1000,620; sc.render.filepath=f'{H}/pv_{v}.png'; bpy.ops.render.render(write_still=True)
