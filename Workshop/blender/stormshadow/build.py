# Storm Shadow for KSP: geometry + UVs. Blender axes: x right, y forward (nose), z up. Metres.
import bpy, bmesh, math, json, os
from mathutils import Vector, Matrix
HERE = os.path.dirname(os.path.abspath(__file__)); L = 5.1; H = L/2
bpy.ops.wm.read_factory_settings(use_empty=True)
mat = bpy.data.materials.new('StormShadow')

def lerp(a,b,t): return a+(b-a)*t
def smooth(t): t=max(0,min(1,t)); return t*t*(3-2*t)

def section(top, chine, bottom, rad, arc=6):
    """Half outline (x>=0) from bottom centre to top centre, corners rounded by quadratic curves."""
    pts=[Vector((0,bottom[1])),Vector(bottom),Vector(chine),Vector(top),Vector((0,top[1]))]
    out=[pts[0]]
    for i in (1,2,3):
        p,a,b=pts[i],pts[i-1],pts[i+1]
        da,db=(a-p),(b-p); r=rad[i-1]
        ra=min(r,da.length*.48); rb=min(r,db.length*.48)
        s=p+(da.normalized()*ra if da.length>1e-6 else da); e=p+(db.normalized()*rb if db.length>1e-6 else db)
        for k in range(arc+1):
            t=k/arc; out.append(s*(1-t)**2+p*2*t*(1-t)+e*t*t)
    out.append(pts[4]); return out

def ring(half): return [(p.x,p.y) for p in half]+[(-p.x,p.y) for p in half[-2::-1]]   # closed: first and last coincide

REF=dict(top=(.27,.2),chine=(.315,-.05),bottom=(.2,-.2),rad=(.07,.05,.07))
ref=ring(section(**REF)); acc=[0]
for a,b in zip(ref,ref[1:]): acc.append(acc[-1]+math.dist(a,b))
PER=acc[-1]; V=[a/PER for a in acc]
json.dump(dict(ref=ref,v=V,per=PER,L=L),open(HERE+'/ref.json','w'))

def body_section(y):
    d=H-y; t=d/1.3
    if t<1:                                   # nose: an ogive that becomes rounder towards the tip
        s=max(.004,1-(1-t)**2.5); q=(1-t)**1.2
        top=(lerp(.27,.17,q)*s,.2*s-.035*(1-s)); ch=(.315*s,-.05*s-.035*(1-s)); bo=(lerp(.2,.15,q)*s,-.2*s-.035*(1-s))
        r=[lerp(v,.32,q)*s for v in REF['rad']]
        return section(top,ch,bo,r)
    top,ch,bo=[list(REF[k]) for k in('top','chine','bottom')]; r=list(REF['rad'])
    u=smooth((.17-y)/.13)                      # belly steps up into the intake roof
    bo[1]=lerp(-.2,-.085,u); bo[0]=lerp(.2,.27,u); r[0]=lerp(.07,.02,u); r[1]=lerp(.05,.03,u)
    w=max(0,min(1,(-1.35-y)/1.2))             # boat tail
    if w>0:
        k=w**1.7
        top=[lerp(top[0],.115,k),lerp(top[1],.135,k)]; ch=[lerp(ch[0],.2,k),lerp(ch[1],0,k)]; bo=[lerp(bo[0],.12,k),lerp(bo[1],-.115,k)]
        r=[lerp(a,.11,k) for a in r]
    e=max(0,(-H+.07-y)/.07)                   # rounded end
    if e>0:
        f=.8+.2*math.sqrt(max(0,1-e*e))
        top,ch,bo=[(p[0]*f,p[1]*f) for p in(top,ch,bo)]
    return section(top,ch,bo,r)

def new(name,verts,faces,uvs,flat=30,origin=(0,0,0)):
    me=bpy.data.meshes.new(name); me.from_pydata([tuple(Vector(v)-Vector(origin)) for v in verts],[],faces)
    ul=me.uv_layers.new(name='UV')
    for p in me.polygons:
        for li,uv in zip(p.loop_indices,uvs[p.index]): ul.data[li].uv=uv
    bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); bmesh.ops.dissolve_degenerate(bm,edges=bm.edges,dist=1e-6)
    vol=bm.calc_volume(signed=True); print(name,'volume',round(vol,4))
    if vol<0: bmesh.ops.reverse_faces(bm,faces=bm.faces)
    bm.to_mesh(me); bm.free()
    me.materials.append(mat); me.shade_smooth(); me.set_sharp_from_angle(angle=math.radians(flat))
    o=bpy.data.objects.new(name,me); o.location=origin; bpy.context.collection.objects.link(o); return o

def loft(rings,us,vs,flip=False):
    n=len(rings[0]); v=[p for r in rings for p in r]; f=[];uv=[]
    for i in range(len(rings)-1):
        for j in range(n-1):
            q=[(i,j),(i,j+1),(i+1,j+1),(i+1,j)]
            if flip: q=q[::-1]
            f.append([a*n+b for a,b in q]); uv.append([(us[a],vs[b]) for a,b in q])
    return v,f,uv
def join(*parts):
    V_,F_,U_=[],[],[]
    for v,f,u in parts: k=len(V_); V_+=v; F_+=[[i+k for i in q] for q in f]; U_+=u
    return V_,F_,U_
def fan(ringpts,centre,box,flip=False):
    n=len(ringpts); x0,x1,y0,y1=box; f=[];uv=[]
    for j in range(n-1):
        t=[j,j+1,n]; f.append(t[::-1] if flip else t); uv.append([((x0+x1)/2,(y0+y1)/2)]*3)
    return ringpts+[centre],f,uv

DARK=(.84,.97,.145,.225)      # soot-black corner of the texture
BV=lambda v:.255+.74*v         # body occupies the top three quarters
BU=lambda y:.004+.992*(H-y)/L
# ---- body
ys=[H-d for d in(0,.012,.03,.06,.1,.16,.23,.31,.4,.5,.62,.75,.9,1.05,1.2,1.3)]+[1.0,.6,.171,.15,.13,.105,.08,.06,.04,-.3,-.75,-1.15,-1.35,-1.5,-1.65,-1.8,-1.95,-2.1,-2.25,-2.38,-2.48,-2.51,-2.53,-2.545,-2.55]
rings=[[(x,y,z) for x,z in ring(body_section(y))] for y in ys]
body=loft(rings,[BU(y) for y in ys],[BV(v) for v in V])
end=rings[-1]; cz=sum(p[2] for p in end)/len(end)
R=.085; m=len(end); hole=[]
for p in end:
    a=math.atan2(p[2]-cz,p[0]); hole.append((math.cos(a)*R,-H,math.sin(a)*R+cz))
u0=.8
cap=loft([end,hole],[.985,.995],[BV(v) for v in V])
pipe=[[(p[0]*s,-H+d,(p[2]-cz)*s+cz) for p in hole] for d,s in((0,1),(.03,.9),(.3,.8))]
noz=loft(pipe,[DARK[0],DARK[0]+.02,DARK[1]],[lerp(DARK[2],DARK[3],v) for v in V])
plug=fan(pipe[-1],(0,-H+.3,cz),DARK)
new('Body',*join(body,cap,noz,plug))
# ---- engine fairing with the intake
def scoop(y,inset=0):
    w=smooth((-1.0-y)/1.45)
    top=(.24,.03); ch=(lerp(.309,.17,w)-inset,-.052); bo=(lerp(.205,.09,w)-inset*.7,lerp(-.285,-.06,w**1.15)+inset)
    return ring(section(top,ch,bo,(.045,.02,.02)))
def rake(z): return .1+.36*(min(z,-.05)+.05)
sy=[0,-.12,-.3,-.7,-1.0,-1.2,-1.4,-1.55,-1.7,-1.85,-2.0,-2.15,-2.3,-2.42]
fr=[(x,rake(z),z) for x,z in scoop(0)]
rs=[fr]+[[(x,y,z) for x,z in scoop(y)] for y in sy[1:]]
sacc=[0]; r0=scoop(0)
for a,b in zip(r0,r0[1:]): sacc.append(sacc[-1]+math.dist(a,b))
SV=[.012+.215*a/sacc[-1] for a in sacc]; SU=lambda y:.006+.54*(.1-y)/2.55
json.dump(dict(v=SV,ring=r0),open(HERE+'/scoop.json','w'))
outer=loft(rs,[SU(.1)]+[SU(y) for y in sy[1:]],SV)
lip=[(x,rake(z)-.004,z) for x,z in scoop(0,.014)]
lipm=loft([fr,lip],[SU(.1),SU(.1)-.003],SV,flip=True)
inn=[lip]+[[(x*s,y,z*s+o) for x,z in scoop(0,.014)] for y,s,o in((-.12,.97,0),(-.45,.9,-.01),(-.8,.8,-.02))]
inner=loft(inn,[DARK[0],DARK[0]+.03,DARK[0]+.07,DARK[1]],[lerp(DARK[2],DARK[3],v/ SV[-1]) for v in SV],flip=True)
new('Fairing',*join(outer,lipm,inner,fan(inn[-1],(0,-.8,-.15),DARK,flip=True)))
# ---- wings and fins: symmetric or cambered foils, root at the origin, span along +x, leading edge +y
def foil(chord,thick,camber=0,n=9):
    up=[];lo=[]
    for i in range(n+1):
        c=(1-math.cos(math.pi*i/n))/2; t=5*thick*(.2969*math.sqrt(c)-.126*c-.3516*c*c+.2843*c**3-.1036*c**4); m=camber*4*c*(1-c)
        up.append((c,(m+t)*chord)); lo.append((c,(m-t)*chord))
    return up,lo
def wing(name,side,root,tip,span,sweep,thick,box,origin,rot=None,camber=0,rootchordfrac=.68,cut=0):
    x0,x1,y0,y1=box; vm=(y0+y1)/2; parts=[]; st=[0,.5,.97,1]
    ends=[]
    for face in(0,1):
        rr=[];us=[]
        for s in st:
            c=lerp(root,tip,s)*(1 if s<1 else .93); f=foil(1,thick*(1 if s<1 else .25),camber)[face]
            le=root*rootchordfrac-sweep*s-(0 if s<1 else tip*.03)
            rr.append([(side*span*s,le-cc*c,z*c) for cc,z in f]); us.append(lerp(x0,x1,s))
        cs=[cc for cc,_ in foil(1,thick)[0]]
        vs=[lerp(vm+.002,y1,1-c) if face==0 else lerp(vm-.002,y0,1-c) for c in cs]
        parts.append(loft(rr,us,vs,flip=(face==0)!=(side<0))); ends.append(rr[-1])
    a,b=ends; tipv=a+b[::-1]; n=len(tipv)
    tf=[[i,i+1,n-2-i,n-1-i] for i in range(n//2-1)]
    if side<0: tf=[q[::-1] for q in tf]
    parts.append((tipv,tf,[[(x1,vm)]*4 for _ in tf]))
    v,f,u=join(*parts)
    if rot: v=[tuple(rot@Vector(p)) for p in v]
    v=[tuple(Vector(p)+Vector(origin)) for p in v]
    return new(name,v,f,u,flat=40,origin=origin)
WB=(.565,.825,.012,.225); FB=(.835,.99,.012,.125)
for s,n in((1,'wingStbd'),(-1,'wingPort')): wing(n,s,.27,.235,1.42,0.0,.115,WB,(s*.1,-.1,.214),camber=.02)
for s,tag in((1,'Stbd'),(-1,'Port')):
    R_=lambda deg:Matrix.Rotation(math.radians(-deg*s),4,'Y')
    wing('finUp'+tag,s,.27,.15,.33,.12,.09,FB,(s*.13,-2.05,.10),R_(58))
    wing('finMid'+tag,s,.32,.17,.5,.17,.09,FB,(s*.17,-2.10,.02),R_(3))
    wing('finLow'+tag,s,.27,.17,.5,.10,.09,FB,(s*.14,-2.02,-.07),R_(-50))
for o in bpy.data.objects:
    o.data.calc_loop_triangles(); print(o.name,len(o.data.loop_triangles))
# ---- AO bake
sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.samples=32
w=bpy.data.worlds.new('w'); sc.world=w; w.light_settings.distance=.6
img=bpy.data.images.new('ao',2048,1024); img.generated_color=(1,1,1,1)
mat.use_nodes=True; nt=mat.node_tree; tn=nt.nodes.new('ShaderNodeTexImage'); tn.image=img; nt.nodes.active=tn
bpy.ops.object.select_all(action='SELECT'); bpy.context.view_layer.objects.active=bpy.data.objects['Body']
bpy.ops.object.bake(type='AO',margin=8)
img.filepath_raw=HERE+'/ao.png'; img.file_format='PNG'; img.save()
nt.nodes.remove(tn)
bpy.ops.wm.save_as_mainfile(filepath=HERE+'/stormshadow.blend')
