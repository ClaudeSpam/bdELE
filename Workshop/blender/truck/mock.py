"""Spacing check: poses an oversized kerbal in a cabin, renders cutaways and eye views, and maps the free floor.
args: json file: {blend, tex, tag, bounds:[x0,x1,y0,y1], sit:[[x,y,yaw,z]], stand:[[x,y,yaw]], goals:{name:[x,y]}, start:[x,y], views:{name:[p,t,lens,cut]}}"""
import bpy,sys,os,math,json,heapq,numpy as np; from mathutils import Vector,Matrix; from mathutils.bvhtree import BVHTree
H=os.path.dirname(os.path.abspath(__file__)); J=json.load(open(sys.argv[sys.argv.index('--')+1])); F=1.0; bpy.ops.wm.open_mainfile(filepath=f"{H}/{J['blend']}.blend"); sc=bpy.context.scene
cab=[o for o in bpy.data.objects if o.type=='MESH']; 
for o in cab: o.location=(0,0,0)
# --- free floor: distance from a standing kerbal's middle line to the nearest thing
V=[];T=[]
for o in cab:
    n=len(V); V+=[v.co.copy() for v in o.data.vertices]; T+=[tuple(n+i for i in p.vertices) for p in o.data.polygons]
B=BVHTree.FromPolygons(V,T); x0,x1,y0,y1=J['bounds']; S=.025; xs=np.arange(x0,x1+S/2,S); ys=np.arange(y0,y1+S/2,S); C=np.zeros((len(ys),len(xs)))
up=Vector((0,0,1))
for i,y in enumerate(ys):
    for j,x in enumerate(xs):
        # inside a solid piece of furniture? count crossings straight down from head height
        hit=B.ray_cast(Vector((x,y,F+1.0)),-up,.93)
        C[i,j]=0 if hit[0] is not None and hit[0].z>F+.10 else min(B.find_nearest(Vector((x,y,z)))[3] for z in(F+.28,F+.45,F+.65,F+.80))
def widest(a,b):
    """Largest radius that can walk from a to b (max-min path)."""
    q=lambda p:(int(round((p[1]-y0)/S)),int(round((p[0]-x0)/S))); a,b=q(a),q(b); best={a:C[a]}; h=[(-C[a],a)]
    while h:
        r,c=heapq.heappop(h)
        if c==b: return -r
        for d in((0,1),(1,0),(0,-1),(-1,0)):
            n=(c[0]+d[0],c[1]+d[1])
            if 0<=n[0]<len(ys) and 0<=n[1]<len(xs):
                w=min(-r,C[n])
                if w>best.get(n,0): best[n]=w; heapq.heappush(h,(-w,n))
    return 0
for g,p in J['goals'].items(): w=widest(J['start'],p); print(f"FIT {J['tag']} -> {g}: gap {2*w:.2f} m, {'OK for oversized' if w>=.25 else 'OK for a real kerbal' if w>=.225 else 'OK without helmet' if w>=.2 else 'TOO TIGHT'}")
print(f"FIT {J['tag']} floor a helmeted kerbal can stand on: {(C>=.225).sum()*S*S:.2f} m2 of {(x1-x0)*(y1-y0):.2f}")
col=np.where((C>=.25)[...,None],(70,190,90),np.where((C>=.225)[...,None],(190,210,70),np.where((C>=.2)[...,None],(240,170,50),np.where((C>.01)[...,None],(150,90,80),(60,60,66))))).astype(np.uint8)[::-1]; np.save(f"{H}/fit_{J['tag']}.npy",col)
# --- textured cabin
def mat(n,c,r=.6): m=bpy.data.materials.new(n); m.use_nodes=True; b=next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=r; return m,b
M,b=mat('cab',(1,1,1),.7); nt=M.node_tree; t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(f"{H}/{J['tex']}.png"); t.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(t.outputs[0],b.inputs['Base Color']); M.use_backface_culling=True
for o in cab: o.data.materials.clear(); o.data.materials.append(M)
G=mat('skin',(.33,.62,.12))[0]; W=mat('suit',(.85,.83,.78))[0]; OR=mat('trim',(.85,.35,.08))[0]; K=mat('dark',(.03,.03,.04))[0]
gl,gb=mat('visor',(.6,.8,.9),.05); gb.inputs['Alpha'].default_value=.22; gl.surface_render_method='BLENDED'
def sph(c,s,m,seg=16): bpy.ops.mesh.primitive_uv_sphere_add(segments=seg,ring_count=8,location=c); o=bpy.context.object; o.scale=s; o.data.materials.append(m); return o
def tub(a,b,r,m): a,b=Vector(a),Vector(b); d=b-a; bpy.ops.mesh.primitive_cylinder_add(vertices=10,radius=r,depth=d.length,location=(a+b)/2); o=bpy.context.object; o.rotation_euler=d.to_track_quat('Z','Y').to_euler(); o.data.materials.append(m); return o
def kerbal(x,y,yaw,sit=None):
    """1.0 m tall, 0.5 m wide with helmet and pack: about a tenth bigger than the game's. Faces +y before yaw."""
    z=0 if sit is None else sit-.26; p=[sph((0,0,z+.48),(.17,.14,.20),W),sph((0,.0,z+.755),(.25,.245,.245),gl),sph((0,.0,z+.75),(.185,.17,.20),G),tub((0,0,z+.62),(0,0,z+.655),.15,OR)]
    for s in(1,-1): p+=[sph((s*.075,.15,z+.80),(.048,.03,.055),W),sph((s*.075,.176,z+.80),(.018,.012,.022),K)]
    p.append(sph((0,.165,z+.69),(.07,.02,.018),K))
    if sit is None:
        q=tub((0,-.20,.36),(0,-.20,.62),.13,W); q.scale=(1.3,.65,1); p.append(q)
        for s in(1,-1): p+=[tub((s*.17,0,.55),(s*.235,.03,.33),.048,W),sph((s*.235,.035,.30),(.05,.05,.055),OR),tub((s*.08,0,.34),(s*.09,0,.08),.065,W),sph((s*.09,.04,.05),(.07,.11,.05),K)]
    else:
        for s in(1,-1): p+=[tub((s*.17,0,z+.55),(s*.20,.20,z+.42),.048,W),sph((s*.20,.23,z+.42),(.05,.05,.05),OR),tub((s*.08,.03,z+.33),(s*.09,.24,z+.33),.065,W),tub((s*.09,.24,z+.33),(s*.09,.26,z+.14),.06,W),sph((s*.09,.30,z+.10),(.065,.10,.05),K)]
    R=Matrix.Translation((x,y,F))@Matrix.Rotation(math.radians(yaw),4,'Z'); bpy.context.view_layer.update()
    for o in p: o.matrix_world=R@o.matrix_world; [setattr(q,'use_smooth',True) for q in o.data.polygons]
    return p
people=[kerbal(x,y,w,z) for x,y,w,z in J['sit']]+[kerbal(x,y,w) for x,y,w in J['stand']]
sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=24; w=bpy.data.worlds.new('sky'); w.use_nodes=True; sc.world=w; bg=next(x for x in w.node_tree.nodes if x.type=='BACKGROUND'); bg.inputs[0].default_value=(.75,.80,.86,1); bg.inputs[1].default_value=.75
for lx,ly in J.get('lamps',[[0,.6],[0,1.35]]): l=bpy.data.lights.new('l','POINT'); l.energy=14; l.shadow_soft_size=.2; o=bpy.data.objects.new('l',l); o.location=(lx,ly,2.4); sc.collection.objects.link(o)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; sc.render.resolution_x,sc.render.resolution_y=960,640; names=[]
for n,(p,t,l,hide) in J['views'].items():
    for i,k in enumerate(people): [setattr(o,'hide_render',i==hide) for o in k]
    p,t=Vector(p),Vector(t); c.location=p; c.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler(); c.data.lens=l; cut=(p.z>2.6 or abs(p.x)>.9 or p.y<y0-.1); c.data.clip_start=.03; sc.render.filepath=f"{H}/fit_{J['tag']}_{n}.png"; bpy.ops.render.render(write_still=True); names.append(sc.render.filepath)
