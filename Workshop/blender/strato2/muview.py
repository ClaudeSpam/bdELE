"""Shows the exported part as the game builds it. args: -- mu outprefix textures(0|1) state(park|fly|hover)"""
import bpy,sys,struct,math,os; from mathutils import Vector,Matrix,Quaternion; a=sys.argv[sys.argv.index('--')+1:]; F_=open(a[0],'rb'); H=os.path.dirname(os.path.abspath(__file__)); tex=a[2]=='1'; ST=a[3]
rd=lambda n:F_.read(n); I=lambda:struct.unpack('<i',rd(4))[0]; F=lambda n:struct.unpack('<%df'%n,rd(4*n)); B=lambda:rd(1)[0]
def S():
    n=s=0
    while 1:
        b=B(); n|=(b&127)<<s; s+=7
        if b<128: return rd(n).decode()
I(); ver=I(); S(); N=[]
def mesh():
    I(); nv=I(); I(); d={}
    while 1:
        t=I()
        if t==22: return d
        if t==14: v=F(3*nv); d['v']=[v[i:i+3] for i in range(0,3*nv,3)]
        elif t in(15,16): v=F(2*nv); d['uv']=[v[i:i+2] for i in range(0,2*nv,2)]
        elif t==17: v=F(3*nv); d['n']=[v[i:i+3] for i in range(0,3*nv,3)]
        elif t==18: F(4*nv)
        elif t==19: k=I(); q=struct.unpack('<%di'%k,rd(4*k)); d['t']=[q[i:i+3] for i in range(0,k,3)]
def obj(par):
    o=dict(name=S(),pos=F(3),rot=F(4),scl=F(3),par=par,mat=0); N.append(o); me=len(N)-1
    while 1:
        b=rd(4)
        if len(b)<4: return
        t=struct.unpack('<i',b)[0]
        if t==0: obj(me)
        elif t==1: return
        elif t==7: o['mesh']=mesh()
        elif t==8: B(); B(); o['mat']=[I() for _ in range(I())][0]
        elif t==24: S(); I()
        elif t==25: B(); B(); o['col']=mesh()
        elif t==3: B(); o['col']=mesh()
        elif t==28: B(); F(6)
        elif t==27: B(); F(2); I(); F(3)
        elif t==26: B(); F(4)
        elif t==23: I(); F(6); I(); (ver>1 and F(1))
        elif t==10: return
        else: raise Exception(t)
obj(None); print('NODES',len(N))
rotx=lambda d:Quaternion((1,0,0),math.radians(d)); roty=lambda d:Quaternion((0,1,0),math.radians(d))
W=[]; U=Matrix(((1,0,0,0),(0,1,0,0),(0,0,-1,0),(0,0,0,1)))         # part space back to a right-handed picture: up = -z
for o in N:
    q=Quaternion((o['rot'][3],*o['rot'][:3])); p=Vector(o['pos']); n=o['name']
    if n=='Ramp': q=q@rotx(-37 if ST=='park' else 0) if ST!='hover' else q
    if n.startswith('shut') and ST=='hover': q=q@roty(76)
    if n.startswith('vane') and ST=='hover': q=q@rotx(-82)
    if n.startswith('bogie') and ST=='fly': p=p-Vector((0,0,2.6))
    sc_=1
    if n=='leg' and N[o['par']]['name'] in('Gear10','Gear11'): sc_=(4.2-(2.55 if ST=='fly' else 1.72))/2.08; p=Vector((0,0,-4.2+4.2*sc_))
    if n.startswith('door') and '_' in n: q=q@roty(0 if ST=='fly' else 140)
    m=Matrix.Translation(p)@q.to_matrix().to_4x4()@Matrix.Diagonal((1,1,sc_,1)); W.append((W[o['par']] if o['par'] is not None else Matrix())@m)
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; MT=[]
for i,tx in enumerate(('Strato','StratoIn')):
    m=bpy.data.materials.new(tx); m.use_nodes=True; nt=m.node_tree; b=next(x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value=.55; b.inputs['Base Color'].default_value=((.35,.37,.39,1),(.55,.5,.42,1))[i]; m.use_backface_culling=True
    if tex: n=nt.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(f'{H}/{tx}.png'); n.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(n.outputs[0],b.inputs['Base Color'])
    MT.append(m)
for o,w in zip(N,W):
    if o['name'].startswith('Stair') and ST!='park': continue
    d=o.get('mesh')
    if not d or o['mat']>1: continue
    me=bpy.data.meshes.new(o['name']); me.from_pydata(d['v'],[],[(t[0],t[1],t[2]) for t in d['t']]); uv=me.uv_layers.new(name='u'); [setattr(uv.data[l.index],'uv',d['uv'][l.vertex_index]) for l in me.loops]; me.shade_smooth(); me.materials.append(MT[o['mat']]); ob=bpy.data.objects.new(o['name'],me); ob.matrix_world=U@w; sc.collection.objects.link(ob)
sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=16; w=bpy.data.worlds.new('s'); w.use_nodes=True; sc.world=w; next(x for x in w.node_tree.nodes if x.type=='BACKGROUND').inputs[0].default_value=(.62,.72,.8,1)
s=bpy.data.lights.new('s','SUN'); s.energy=3.2; so=bpy.data.objects.new('s',s); so.rotation_euler=(.7,.35,.5); sc.collection.objects.link(so); c=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',c); sc.collection.objects.link(co); sc.camera=co; c.clip_end=2000; sc.render.resolution_x=1000; sc.render.resolution_y=620; sc.view_settings.view_transform='Standard'
V=dict(side=((55,42,3),(3,38,1),40),sideL=((-55,42,3),(-3,38,1),40),fanx=((17,20,16),(17.2,6,2.5),32),spot=((40,-6,-1),(10,-6,-2),45),belly=((9,2,-22),(8.8,2,-5),28),nosed=((0,49,-16),(0,49,-4),30),front=((62,88,16),(0,8,1),38),rear=((-48,-88,22),(0,-6,2),40),under=((40,70,-30),(0,5,-2),38),hold=((1.5,-46,1.6),(0,10,-1),22))
for k in a[4:]:
    p,t,l=V[k]; co.location=p; co.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler(); c.lens=l; sc.render.filepath=f'{a[1]}_{k}.png'; bpy.ops.render.render(write_still=True)
