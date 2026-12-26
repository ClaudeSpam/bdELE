"""HQ buildings: walls baked per site, windows as a separate mesh on a small shared picture. args: -- hq|base [dry]"""
import sys,os,random; A=sys.argv[sys.argv.index('--')+1:]; W=A[0]; H0=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H0+'/..')
s=open(H0+'/hq.py').read(); s=s[:s.index('SITES=(')]; first,s=s.split('import sys,os;',1); i=s.index('\n'); L0,s=s[:i],s[i:]
exec('import sys,os;'+L0); random.seed(7); WIN={}; CUR=['']; BOX=[]
exec(s); H=H0
_B,_C,_P=B,C,P
def B(x,y,z,w,l,h,id='body',b=.35):
    if min(w,l)>2.2 and h>2.2: BOX.append((CUR[0],(x,y,z+h/2),(w,l,h)))
    return _B(x,y,z,w,l,h,id,b)
def C(x,y,z,r,h,id='body',n=32,r2=None):
    if r>2 and h>3: BOX.append((CUR[0],(x,y,z+h/2),(r*1.8,r*1.8,h)))
    return _C(x,y,z,r,h,id,n,r2)
def windows(x,y,z,w,l,h,floors,pitch=3.4,sides='xXyY',ww=1.5,wh=1.9):
    """Each window is a shallow frame: front face on one of 16 little pictures, sides in the frame colour."""
    out=WIN.setdefault(CUR[0],[])
    def q(c,n,u):
        k=random.choices(range(16),weights=[3]*4+[2]*4+[2]*4+[1]*4)[0]; c=V(c)+V((*Q,0)); n,u=V(n),V(u); up=V((0,0,1)); out.append((c+n*.10,u*ww/2,up*wh/2,k)); [out.append((c+n*.05+d*(e/2),t,n*.05,-1)) for d,e,t in((up,wh,u*ww/2),(-up,wh,-u*ww/2),(u,ww,-up*wh/2),(-u,ww,up*wh/2))]
    for f in range(floors):
        zz=z+h*(f+.55)/floors
        for s,k in((1,'X'),(-1,'x')):
            if k in sides: n=int((l-3)/pitch); [q((x+s*w/2,y+(i-(n-1)/2)*pitch,zz),(s,0,0),(0,s,0)) for i in range(n)]
        for s,k in((1,'Y'),(-1,'y')):
            if k in sides: n=int((w-3)/pitch); [q((x+(i-(n-1)/2)*pitch,y+s*l/2,zz),(0,s,0),(-s,0,0)) for i in range(n)]
def winmesh(g):
    """quads: centre, half right (seen from outside), half up, picture"""
    bm=bmesh.new(); uv=bm.loops.layers.uv.new()
    for c,r,u,k in WIN[g]:
        f=bm.faces.new([bm.verts.new(c-r-u),bm.verts.new(c+r-u),bm.verts.new(c+r+u),bm.verts.new(c-r+u)]); a,b=(k%4)/4,(k//4)/4; m=.004
        for l,(p,t) in zip(f.loops,((0,0),(1,0),(1,1),(0,1))): l[uv].uv=(a+m+(.25-2*m)*p,b+m+(.25-2*m)*t) if k>=0 else (.003+.004*p,.003+.004*t)
    bm.normal_update(); me=bpy.data.meshes.new('win_'+g); bm.to_mesh(me); bm.free(); me.materials.append(bpy.data.materials.new('W')) ; o=bpy.data.objects.new('win_'+g,me); sc.collection.objects.link(o); o['pos']=list(Q); return o
globals().update(B=B,C=C,windows=windows)
SITES=(('Headquarters',headquarters,(0,0)),) if W=='hq' else (('AirWing',airwing,(0,0)),('Operations',operations,(150,0)),('Radar',radar,(300,0)),('Academy',academy,(0,150)),('Arsenal',arsenal,(150,150)),('Ministry',ministry,(300,150)))
GR={}; WO=[]
for n,f,p in SITES:
    Q=p; CUR[0]=n; n0=set(bpy.data.objects); f(); GR[n]=list(set(bpy.data.objects)-n0); n in WIN and WO.append(winmesh(n)); print(n,len(GR[n]),len(WIN.get(n,[]))//5,'windows',flush=True)
import json; json.dump([[n,list(c),list(z)] for n,c,z in BOX],open(f'{H}/{W}_box.json','w'))
import kit; kit.IDS.clear(); kit.OBJ.clear(); bpy.context.view_layer.update()
for m in MATS.values(): kit.IDS.append(m.name); m['id']=len(kit.IDS)-1
for g,l in GR.items():
    for o in l:
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.convert(target='MESH'); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
        # faces that stand on the ground are never seen
        bm=bmesh.new(); bm.from_mesh(o.data); bm.normal_update(); d=[f for f in bm.faces if f.normal.z<-.99 and f.calc_center_median().z<.05]; d and bmesh.ops.delete(bm,geom=d,context='FACES'); bm.to_mesh(o.data); bm.free()
    kit.OBJ[g]=l
print({g:sum(len(o.data.polygons) for o in l) for g,l in kit.OBJ.items()},flush=True)
if 'dry' in A: sys.exit(0)
for o in WO: sc.collection.objects.unlink(o); o.use_fake_user=True; o.data.use_fake_user=True
kit.finish(W,4096,H,samples=12,ao=6,bevel=.12,soft=2,island=.001)
