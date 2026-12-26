"""Renders the exported missiles. args: jobs... (contact | hero:<Name>:<az>:<el>:<lens fill> | editor)"""
import bpy,json,sys,math,os; from mathutils import Vector,Matrix
from bpy_extras.object_utils import world_to_camera_view as proj
H='D:/KSP_Dev/procmissile'; W=sys.argv[sys.argv.index('--')+1:]; bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
def lin(c): return c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4
imgs={}
def I(p,nc):
    if p not in imgs: imgs[p]=bpy.data.images.load(f'{H}/Art/{p}'); imgs[p].alpha_mode='CHANNEL_PACKED'; imgs[p].colorspace_settings.name='Non-Color' if nc else 'sRGB'
    return imgs[p]
def mat(rgb,slot):
    m=bpy.data.materials.new('s%d'%slot); m.use_nodes=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
    def T(p,nc): n=nt.nodes.new('ShaderNodeTexImage'); n.image=I(p,nc); return n
    t=T('Skin.png',0); x=nt.nodes.new('ShaderNodeMix'); x.data_type='RGBA'; x.blend_type='MULTIPLY'; x.inputs[0].default_value=1; nt.links.new(t.outputs[0],x.inputs[6]); x.inputs[7].default_value=(*[lin(c) for c in rgb],1); nt.links.new(x.outputs[2],b.inputs['Base Color'])
    nm=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(T('Skin_NRM.png',1).outputs[0],nm.inputs['Color']); nt.links.new(nm.outputs[0],b.inputs['Normal']); b.inputs['Roughness'].default_value={6:.07,5:.42,4:.6}.get(slot,.5); b.inputs['Metallic'].default_value={5:.55}.get(slot,0)
    nt.links.new(T('Skin_cut.png',1).outputs[0],b.inputs['Alpha']); m.use_backface_culling=True; return m
def load(name):
    d=json.load(open(f'{H}/Preview/mesh/{name}.json')); me=bpy.data.meshes.new(name); F=[];S=[]
    for s,t in enumerate(d['tri']):
        for i in range(0,len(t),3): F.append((t[i],t[i+2],t[i+1])); S.append(s)
    o0=d['length']/2; me.from_pydata([(p[0],p[2]-o0,p[1]) for p in d['v']],[],F); [me.materials.append(mat(c,i)) for i,c in enumerate(d['colours'])]; me.polygons.foreach_set('material_index',S)
    uv=me.uv_layers.new(name='uv'); [setattr(uv.data[l.index],'uv',(d['uv'][2*l.vertex_index],d['uv'][2*l.vertex_index+1])) for l in me.loops]
    me.normals_split_custom_set_from_vertices([(q[0],q[2],q[1]) for q in d['n']]); me.update()
    bad=sum((f.normal.dot(Vector((d['n'][f.vertices[0]][0],d['n'][f.vertices[0]][2],d['n'][f.vertices[0]][1])))<-.2) for f in me.polygons); print('LOADED',name,len(me.polygons),'inside-out faces',bad)
    o=bpy.data.objects.new(name,me); sc.collection.objects.link(o); return o,d
sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=int(os.environ.get("SAMPLES","16")); sc.view_settings.view_transform='Standard'
try: sc.eevee.use_raytracing=True
except Exception: pass
w=bpy.data.worlds.new('sky'); sc.world=w; w.use_nodes=True; bg=next(x for x in w.node_tree.nodes if x.type=='BACKGROUND'); bg.inputs[0].default_value=(.50,.54,.58,1); bg.inputs[1].default_value=.8
def sun(e,rx,ry,rz): s=bpy.data.lights.new('s','SUN'); s.energy=e; s.angle=.06; o=bpy.data.objects.new('s',s); o.rotation_euler=[math.radians(q) for q in(rx,ry,rz)]; sc.collection.objects.link(o)
sun(3.0,42,-12,130); sun(.8,72,0,-60)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_start=.02
def shot(n,p,t,l,res): c.location=p; c.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler(); c.data.lens=l; sc.render.resolution_x,sc.render.resolution_y=res; sc.render.filepath=f'{H}/shots/{n}.png'; bpy.ops.render.render(write_still=True)
COLS=[['Longbow','Heron','Flash','Shade'],['Pike','Lancer','Wasp','Brick','AnvilDrop']]
for j in W:
    k=j.split(':'); obs=[]
    if k[0]=='contact':
        ext=[]
        for ci,col in enumerate(COLS):
            z=0; hs=[]
            for n in col:
                o,d=load(n); obs.append(o); o.rotation_euler=(0,math.radians(14),math.radians(90)); bpy.context.view_layer.update(); q=[o.matrix_world@v.co for v in o.data.vertices]; lo,hi=min(p.z for p in q),max(p.z for p in q); hs.append((o,lo,hi))
            H0=4.6; free=(H0-sum(h-l for _,l,h in hs))/len(hs)
            for o,l,h in hs: z-=free/2; o.location=((-2.35,2.95)[ci],0,z-h); z-=(h-l)+free/2
        c.data.type='ORTHO'; c.data.ortho_scale=10.7; shot('contact',(0.15,-14,-2.3),(0.15,0,-2.3),50,(1900,840)); c.data.type='PERSP'
    if k[0]=='hero':
        o,d=load(k[1]); obs.append(o); az,el=math.radians(float(k[2])),math.radians(float(k[3])); D=d['length']*float(k[4]); ty=d['length']*float(k[5]) if len(k)>5 else 0; tag=k[6] if len(k)>6 else k[1]; shot(tag,(-D*math.cos(el)*math.cos(az),ty+D*math.cos(el)*math.sin(az),D*math.sin(el)),(0,ty,0),60,(1500,800))
    if k[0]=='editor':
        o,d=load(k[1]); obs.append(o); L=d['length']; ap=k[1]=='Shade'
        def slab(v,rgb,rough):
            me=bpy.data.meshes.new('b'); me.from_pydata(v,[],[(0,1,2,3)]); q=bpy.data.objects.new('b',me); sc.collection.objects.link(q); m=bpy.data.materials.new('b'); m.use_nodes=True; b=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'); b.inputs[0].default_value=(*rgb,1); b.inputs['Roughness'].default_value=rough; me.materials.append(m)
        slab([(-30,-30,-1.15),(30,-30,-1.15),(30,30,-1.15),(-30,30,-1.15)],(.16,.17,.18),.45)
        for i in range(-14,15): slab([(-14,i*1.5,-1.148),(14,i*1.5,-1.148),(14,i*1.5+.035,-1.148),(-14,i*1.5+.035,-1.148)],(.07,.075,.08),.6)
        for y in(-1.9,1.9): slab([(-14,y,-1.146),(14,y,-1.146),(14,y+.12,-1.146),(-14,y+.12,-1.146)],(.62,.43,.06),.6)
        bg.inputs[0].default_value=(.36,.40,.45,1); az=math.radians(38); D=L*2.0; t=Vector((0,0,0)); fwd=Vector((math.cos(az),-math.sin(az),0)); rt=Vector((-math.sin(az)*-1*-1,-math.cos(az),0)); el=math.radians(19)
        cam=Vector((-D*math.cos(el)*math.cos(az),D*math.cos(el)*math.sin(az),D*math.sin(el))); rt=(-cam).cross(Vector((0,0,1))).normalized(); off=-rt*L*.24+Vector((0,0,.28)); shot('editor_bg',cam+off,off,44,(1920,1080)); bpy.context.view_layer.update()
        pts=[]
        for f in(0,.18,.44,.7,1):
            y=min(max((f-.5)*L,-L/2+.04),L/2-.06); RC=lambda q,dr:o.ray_cast(Vector(q),Vector(dr))[1]; z1=RC((.004,y,3),(0,0,-1)).z; z0=RC((.004,y,-3),(0,0,1)).z; x0=RC((-3,y,(z0+z1)/2),(1,0,0)).x
            P=lambda q:(lambda e:(e.x*1920,(1-e.y)*1080))(proj(sc,c,Vector(q))); pts.append(dict(t=f,top=P((0,y,z1)),bottom=P((0,y,z0)),side=P((x0,y,(z0+z1)/2)),mid=P((0,y,(z0+z1)/2))))
        json.dump(pts,open(f'{H}/shots/editor_pts.json','w')); obs+=[q for q in bpy.data.objects if q.name.startswith('b')]
    for o in obs: bpy.data.objects.remove(o)
