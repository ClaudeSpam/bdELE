"""Quick shaded pictures of the assembled carrier. args: views"""
import bpy,sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from plan import *; from mathutils import Matrix,Vector
bpy.ops.wm.read_factory_settings(use_empty=True); D={}; PT=os.environ.get('PAINT'); W_={}
for f in('hull','deck','island','arms','gear'):
    with bpy.data.libraries.load(f'{H}/{'' if PT else 'pv_'}{f}.blend') as (a,b): b.objects=list(a.objects)
    for o in b.objects: D[o.name.split('.')[0]]=o; W_[o.data.name]=f
def put(n,p=(0,0,0),rz=0,rx=0,sc=(1,1,1)): o=D[n].copy(); bpy.context.collection.objects.link(o); o.matrix_world=Matrix.Translation(p)@Matrix.Rotation(math.radians(rz),4,'Z')@Matrix.Rotation(math.radians(rx),4,'X')@Matrix.Diagonal((*sc,1)); return o
[put(n) for n in(*NAMES,'Deck','Under','Skirt','Island','IslandGlass')]; put('radar',RAD,20)
[put(f'prop{k+1}',p) for k,p in enumerate(PROP)]; [put(f'rudder{k+1}',p) for k,p in enumerate(RUD)]; put('ball',BALL)
lz=[0,F-FD,-3.6]
for k,l in enumerate(LIFT): put(f'lift{k+1}',((l[0]+l[1])/2,(l[2]+l[3])/2,FD+lz[k]))
for k,((x0,y0),(x1,y1)) in enumerate(CAT):
    a=math.degrees(math.atan2(-(x1-x0),y1-y0)); r=math.radians(a); put('shuttle',(x0,y0,FD),a); put('jbd',(x0+math.sin(r)*JBD,y0-math.cos(r)*JBD,FD+.01),a,-50 if k==0 else 0)
for y in WIRE: [put('wire',(AX(y)-WW,y,FD+.08),-90,0,(1,2*WW,1))]
def mt(n): return bpy.data.materials.get(n) or bpy.data.materials.new(n)
def prim(op,m,**k): op(**k); bpy.context.object.data.materials.append(mt(m))
def ker(x,y,z): prim(bpy.ops.mesh.primitive_cylinder_add,'suit',vertices=12,radius=.17,depth=.5,location=(x,y,z+.27)); prim(bpy.ops.mesh.primitive_uv_sphere_add,'suit',segments=16,ring_count=10,radius=.25,location=(x,y,z+.75))
def jet(x,y,z,a=0,k=1.):
    M=Matrix.Translation((x,y,z))@Matrix.Rotation(math.radians(a),4,'Z')@Matrix.Scale(k,4); V=[(0,5.9,1.3),(.7,3,1.0),(.9,-4.6,1.0),(4.1,-2.6,1.35),(4.1,-3.8,1.35),(1.0,1.2,1.35)]
    def msh(v,f,m): me=bpy.data.meshes.new('j'); me.from_pydata([tuple(M@Vector(p)) for p in v],[],f); o=bpy.data.objects.new('j',me); me.materials.append(mt(m)); bpy.context.collection.objects.link(o)
    B=[(0,5.9,1.2)]; ring=lambda y,w,h,c:[(w*math.cos(t*math.pi/4),y,c+h*math.sin(t*math.pi/4)) for t in range(8)]; v=ring(5.8,.1,.1,1.2)+ring(3.2,.55,.6,1.35)+ring(0,.95,.6,1.3)+ring(-4.8,.8,.5,1.3); msh(v,[(i*8+j,(i+1)*8+j,(i+1)*8+(j+1)%8,i*8+(j+1)%8)[::-1] for i in range(3) for j in range(8)]+[tuple(range(24,32))],'jet')
    for s in(1,-1):
        for P in([(s*.8,1.4),(s*4.1,-2.4),(s*4.1,-3.4),(s*.8,-3.2)],[(s*.7,-3.9),(s*2.2,-5.0),(s*2.2,-5.8),(s*.7,-5.4)]): v=[(p,q,1.38) for p,q in P]+[(p,q,1.28) for p,q in P]; msh(v,[(0,1,2,3),(7,6,5,4),(3,2,1,0),(4,5,6,7)],'jet')
        v=[(s*.6,-3,1.7),(s*1.1,-4.6,3.1),(s*1.1,-5.4,3.1),(s*.7,-5.1,1.7)]; msh(v,[(0,1,2,3),(3,2,1,0)],'jet')
    for p in((0,3.4),(1.1,-1),(-1.1,-1)): o=M@Vector((*p,.45)); prim(bpy.ops.mesh.primitive_cylinder_add,'black',vertices=10,radius=.14*k,depth=.9*k,location=o)
jet(5.6,37,FD); jet(-5.6,37,FD); jet(CAT[2][0][0]+.5,-33,FD,ANG); [jet(18.5,y,FD,70) for y in(24,34)]; jet(9,-60,FD,60); jet(9.5,-75,FD,60); jet(19.2,-53.5,F,-90); [jet(-6,y,F,20) for y in(-60,-45,-30,-15,0)]; [jet(6,y,F,-160) for y in(-68,-12,2)]; jet(4.2,17,FD,0,1.27)
[ker(*p) for p in((17.9,-22.2,L3+.15),(19.4,-24.5,L3),(18,-31.2,L2),(20.7,-28,L2),(9,-22.5,F),(2,-30,F),(1,-52,F),(10.5,-27.6,F+2.65))]
# ---- deck gear at its places
GN=dict(tug='Tug',fire='Fire',crane='Crane',trolley='Cart',power='Power')
def veh(kind,x,y,a):
    for n in list(D):
        if n==GN[kind] or n.startswith(GN[kind]+'_'): put(n,(x,y,FD),-a)
[veh(g[0],g[2],g[3],g[4]) for g in GEARS]; veh('tug',5.6,43.2,0); veh('trolley',1.8,36,0); veh('power',9.4,38.5,0)
for s_,y,w in EDGES:
    e=eR if s_>0 else eL; x=(max if s_>0 else min)(e(y-2.8),e(y),e(y+2.8)); a=-math.degrees(math.atan2(e(y+3)-e(y-3),6))+(0 if s_>0 else 180); put('Edge',(x-.02*s_,y,FD),a); w and put('Edge_whip',(x-.02*s_,y,FD),a)
# ---- guns, cells and people, posed with the plugin's own formulas
RX=lambda a:Matrix.Rotation(math.radians(a),4,'X'); RY=lambda a:Matrix.Rotation(math.radians(a),4,'Y'); RZ=lambda a:Matrix.Rotation(math.radians(a),4,'Z'); TT=lambda *p:Matrix.Translation(p)
def pm(n,m,tag=''): o=D[n].copy(); o.data=D[n].data if not tag else (bpy.data.meshes.get(n+tag) or D[n].data.copy()); o.data.name=n+tag if tag else o.data.name; bpy.context.collection.objects.link(o); o.matrix_world=m; return o
def gun(p,yaw,pitch,spin=20):
    m=TT(*p); pm('CWbase',m); m=m@TT(0,0,.95)@RZ(yaw); pm('CWyaw',m); m=m@TT(0,0,CWZ-.95)@RX(pitch); pm('CWpitch',m); pm('CWspin',m@RY(spin))
for p,a,e in zip(CWP,(38,160,-150),(25,18,35)): gun(p,a,e)
for t,(x,y) in enumerate(VLS):
    pm('VLS',TT(x,y,VZ))
    for i,(cx,cy) in enumerate(CELL): r=i<4; op=105 if t==0 and i in(1,6) else 0; pm('lid',TT(x+cx,y+cy-(.36 if r else -.36),VZ+.34)@RX(op if r else -op)@RZ(0 if r else 180))
VEST=dict(cat=(1,.82,.12),lift=(.25,.45,1),fuel=(.62,.25,.85),arms=(.95,.18,.14),wire=(.2,.75,.3),lso=(1,1,1))
def man(x,y,face,pose,role,t=.35):
    l,lf,lo,rf,ro,arm,leg,rate=POSES[pose]; S_=math.sin(2*math.pi*t); m=TT(x,y,FD)@RZ(-face); b=m@TT(0,0,.26)@RX(-l); pm('cBody',b); pm('cVest',b,'_'+role); w=leg>5
    pm('cArm',b@TT(-.165,0,.235)@RY(lo)@RX(lf+(-1 if w else 1)*arm*S_)); pm('cArm',b@TT(.165,0,.235)@RY(-ro)@RX(rf+arm*S_)); pm('cLeg',m@TT(-.065,0,.26)@RX(leg*S_)); pm('cLeg',m@TT(.065,0,.26)@RX(-leg*S_))
SHOW={('cat',0):'Launch',('cat',1):'Tension',('cat',2):'Come',('lift',1):'Halt',('fuel',0):'Walk',('lso',0):'Level'}
for r,i,x,y,a in HANDS: man(x,y,0 if (r,i)==('cat',0) else a,SHOW.get((r,i),'Stand'),r)
[man(-6+1.0*i,-90,180,q,('cat','lift','fuel','arms','wire','lso')[i%6]) for i,q in enumerate(POSES)] if 'poses' in sys.argv[-1] else None
C=dict(mount=(.64,.66,.68),lid=(.5,.52,.54),face=(.50,.74,.28),vest=(.95,.95,.95),trouser=(.18,.21,.30),glove=(.28,.26,.23),hull=(.62,.64,.66),deck=(.30,.31,.33),grey=(.5,.52,.54),dark=(.16,.17,.18),black=(.05,.05,.05),bronze=(.72,.52,.24),dome=(.35,.10,.08),skin=(.74,.75,.76),panel=(.62,.65,.66),glass=(.12,.28,.38),lino=(.36,.40,.43),ceil=(.70,.70,.68),door=(.6,.62,.64),orange=(.85,.42,.12),lamp=(1,.96,.8),lampg=(.2,.9,.4),lampy=(1,.7,.1),tread=(.28,.29,.3),metal=(.6,.6,.62),screen=(.05,.35,.4),seat=(.15,.17,.2),cream=(.85,.83,.76),frame=(.55,.57,.58),array=(.68,.69,.68),white=(.85,.85,.85),suit=(.38,.40,.43),jet=(.44,.50,.58),paint=(.9,.9,.88),water=(.10,.20,.27))
# quick stand-in for the painted lines
def line(P,w=.35,m='paint'):
    for (x0,y0),(x1,y1) in zip(P,P[1:]):
        L=math.hypot(x1-x0,y1-y0); prim(bpy.ops.mesh.primitive_plane_add,m,size=1); o=bpy.context.object; o.scale=(w,L,1); o.location=((x0+x1)/2,(y0+y1)/2,FD+.02); o.rotation_euler=(0,0,math.atan2(-(x1-x0),y1-y0))
c=math.cos(math.radians(ANG)); off=lambda y,o:(AX(y)+o/c,y); [line([off(-109,o),off(36,o)]) for o in(-SW,SW)]; [line([off(y,0),off(y+5,0)],.3) for y in range(-106,32,10)]
for l in LIFT: line([(l[0],l[2]),(l[0],l[3])],.2); line([(l[1],l[2]),(l[1],l[3])],.2) if l[1]<12 else None; line([(l[0],l[2]),(l[1],l[2])],.2); line([(l[0],l[3]),(l[1],l[3])],.2)
A=sys.argv[sys.argv.index('--')+1].split(',')
if PT:      # the baked and painted textures instead of flat colours, and no stand-in lines
    for f in('hull','deck','island','arms','gear'):
        m=bpy.data.materials.new('px_'+f); m.use_nodes=True; n=m.node_tree.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(f'{H}/Car{f.capitalize()}.png'); m.node_tree.nodes.active=n; n.image.alpha_mode='NONE'
        for me in bpy.data.meshes:
            if W_.get(me.name)==f and not me.name.startswith('IslandGlass'): me.materials.clear(); me.materials.append(m)
    for o in list(bpy.data.objects):
        if o.type=='MESH' and any(q and q.name=='paint' for q in o.data.materials): bpy.data.objects.remove(o)

if 'under' not in A: prim(bpy.ops.mesh.primitive_plane_add,'water',size=1400,location=(0,0,0))
for r_,c_ in VEST.items():
    me=bpy.data.meshes.get('cVest_'+r_)
    if me: me.materials.clear(); me.materials.append(mt('vest-'+r_)); C['vest-'+r_]=c_
for m in bpy.data.materials: m.diffuse_color=(*C.get(m.name.split('.')[0],(1,0,1)),1); m.use_backface_culling=True
sc=bpy.context.scene; sc.render.engine='BLENDER_WORKBENCH'; sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='TEXTURE' if PT else 'MATERIAL'; sh.show_cavity=True; sh.cavity_type='BOTH'; sh.show_backface_culling=True; sh.show_shadows=True
sc.view_settings.view_transform='Standard'; wd=bpy.data.worlds.new('w'); wd.color=(.80,.84,.88); sc.world=wd; c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_end=2000; c.data.clip_start=.05; sc.view_settings.exposure=.9 if PT else 0
V=dict(park=((12.5,14.5,16),(22.6,7,13),32),crane=((8,-88,19),(20.5,-73,14.5),32),edge=((40,-46,17),(25,-32,12.3),32),tow=((-4,46.5,16.5),(4.5,40,13),32),bowedge=((40,96,20),(12,80,10),32),port=((-42,30,17),(-27,20,12),32),trunk=((46,66,4),(18,46,9.5),40),gun=((-20.5,61.5,15.6),(-15.8,56,13.0),40),cells=((23.5,43.2,16.2),(19.5,47,12.8),36),crew=((15.2,51.5,14.6),(8.6,43.5,13.0),30),poses=((0,-101,14.6),(0,-90,13.0),30),all=((150,150,75),(0,-5,5),45),top=((0,-2,400),(0,-2,0),0),aft=((-75,-185,45),(0,-40,8),42),island=((-12,-66,24),(17,-28,17),32),hangar=((-2,-70,8.2),(2,0,7.2),19),lift=((62,-88,9),(14,-44,8),34),cats=((26,20,26),(0,60,12.5),26),bridge=((19.2,-29,L3+1.45),(19,-10,L3+.6),16),plot=((21.8,-37,L2+1.7),(18,-24,L2+.5),16),stair=((3.5,-37,FD+3),(13,-29,FD),24),under=((60,-150,-26),(0,-80,0),42))
for v in A:
    p,t,l=V[v]; c.location=p; c.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler(); c.data.type='ORTHO' if not l else 'PERSP'; c.data.ortho_scale=232; c.data.lens=l or 35
    if v=='top': c.rotation_euler=(0,0,math.pi/2)
    sc.render.resolution_x,sc.render.resolution_y=1000,620; sc.render.filepath=f'{H}/out/look_{v}.png'; bpy.ops.render.render(write_still=True)
