"""Finishing tools for the two fighters (twin45, swept). The approved grey build runs first in its own axes (x aft, y right, z up);
conv() turns it into the kit's axes (x right, y forward, z up, metres) and everything after that works there."""
import sys,os,json; sys.path[:0]=['D:/KSP_Dev/blender']
import bpy,bmesh,math; from mathutils import Vector,Matrix; from mathutils.bvhtree import BVHTree
import kit as K
from kit import OBJ,cyl,lathe,loft
kb=K.box; V=Vector; C=lambda a,b,t:a+(b-a)*t; HINGE={}; RIG=dict(hinge=HINGE,nodes=[],col=[]); C0,Z0=6.4,2.1
KP=lambda p:V((p[1],C0-p[0],p[2]-Z0)); TM=Matrix(((0,1,0,0),(-1,0,0,C0),(0,0,1,-Z0),(0,0,0,1)))
MAP={'skin grey':'skin','panel':'panel','canopy':'glass','flame cans':'petal','inside dark':'duct','dark':'dark','steel':'steel','bright steel':'chrome','lamp':'lamp','lamp red':'navred','lamp green':'navgrn','rubber':'tyre'}
def conv(group):
    """group(name) -> group for a finished object of the grey build, or None to throw it away"""
    K.IDS.clear(); OBJ.clear()
    for m in list(bpy.data.materials): m.name='t_'+m.name
    for o in [o for o in bpy.data.objects if o.type=='MESH']:
        if 'cut' in [c.name for c in o.users_collection]: bpy.data.objects.remove(o); continue
        g=group(o.name.split('.')[0],o)
        if g is None: bpy.data.objects.remove(o); continue
        for i,m in enumerate(o.data.materials): o.data.materials[i]=K.mat(MAP[m.name[2:].split('.')[0]])
        o.data.transform(TM@o.matrix_world); o.matrix_world=Matrix(); [c.objects.unlink(o) for c in list(o.users_collection)]; bpy.context.scene.collection.objects.link(o); OBJ.setdefault(g,[]).append(o)
def bobj(n,bm,id):
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]); me=bpy.data.meshes.new(n); bm.to_mesh(me); bm.free(); me.materials.append(K.mat(id)); o=bpy.data.objects.new(n,me); bpy.context.scene.collection.objects.link(o); return o
def solid(P,Q,id):
    """closed body between two rings of points"""
    bm=bmesh.new(); a=[bm.verts.new(p) for p in P]; b=[bm.verts.new(p) for p in Q]; n=len(P); bm.faces.new(a); bm.faces.new(b); [bm.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i])) for i in range(n)]; return bobj('s',bm,id)
def block(x0,x1,y0,y1,z0,z1,id='bay'): return solid([(x0,y0,z0),(x1,y0,z0),(x1,y1,z0),(x0,y1,z0)],[(x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1)],id)
def prism(P,z0,z1,id='bay'): return solid([(x,y,z0) for x,y in P],[(x,y,z1) for x,y in P],id)
def boo(o,c,op='DIFFERENCE',keep=False):
    v0=len(o.data.polygons); m=o.modifiers.new('b','BOOLEAN'); m.object=c; m.operation=op; m.solver='EXACT'; m.material_mode='TRANSFER'; bpy.context.view_layer.objects.active=o; bpy.ops.object.modifier_apply(modifier='b')
    if op!='INTERSECT' and len(o.data.polygons)<v0*.6: print('LOST',c.name,op,v0,len(o.data.polygons),flush=True)
    if not keep: bpy.data.objects.remove(c)
    return o
def dup(o): q=o.copy(); q.data=o.data.copy(); bpy.context.scene.collection.objects.link(q); return q
def smooth(o,a=30): [setattr(p,'use_smooth',True) for p in o.data.polygons]; o.data.set_sharp_from_angle(angle=math.radians(a))
def check(o,n):
    bm=bmesh.new(); bm.from_mesh(o.data); print('SOLID',n,'open edges',sum(not e.is_manifold for e in bm.edges),'faces',len(bm.faces),'volume %.3f'%bm.calc_volume(),flush=True); bm.free()
def put(g,o,a=30): smooth(o,a); o.name=g; OBJ.setdefault(g,[]).append(o); return o
class Jet: pass
J=Jet()
def begin(skin):
    """keeps the uncut skin: doors, heights and depth checks all come from it"""
    J.skin=skin; J.s0=dup(skin); J.s0.name='uncut'; dg=bpy.context.evaluated_depsgraph_get(); J.bvh=BVHTree.FromObject(J.s0,dg)
def zb(x,y): h=J.bvh.ray_cast(V((x,y,-5)),V((0,0,1))); return h[0].z
def zt(x,y): h=J.bvh.ray_cast(V((x,y,5)),V((0,0,-1))); return h[0].z
def xs(y,z,s=1):
    """side of the skin; a ray that slips exactly between two faces is tried again a hair higher"""
    for e in(0,.0007,-.0009,.0013):
        h=J.bvh.ray_cast(V((9*s,y+e,z+e)),V((-s,0,0)))
        if h[0]: return h[0].x
def depth(p):
    """how far inside the skin a point is; negative outside"""
    q,n,_,d=J.bvh.find_nearest(p); return d if (p-q).dot(n)<0 else -d
def cut(c):
    boo(J.skin,c)
    for k in range(4):
        bm=bmesh.new(); bm.from_mesh(J.skin.data); n=sum(not e.is_manifold for e in bm.edges)
        if not n: bm.free(); return
        if k==3: bm.free(); break
        if k==0: bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=5e-5); bmesh.ops.dissolve_degenerate(bm,dist=5e-5,edges=bm.edges)
        elif k==1: bmesh.ops.holes_fill(bm,edges=[e for e in bm.edges if e.is_boundary],sides=0)
        else: bmesh.ops.delete(bm,geom=[e for e in bm.edges if e.is_wire],context='EDGES'); bmesh.ops.remove_doubles(bm,verts=[v for e in bm.edges if not e.is_manifold for v in e.verts],dist=1e-3); bmesh.ops.holes_fill(bm,edges=[e for e in bm.edges if e.is_boundary],sides=0)
        bm.to_mesh(J.skin.data); bm.free()
    import traceback; f=traceback.extract_stack()[-2]; print('OPEN',n,f.name,f.lineno,f.line[:90],flush=True)
def door(n,a,shift,id='bay',th=.022,gap=.006):
    """a=(x0,x1,y0,y1,z0,z1): that piece of the uncut skin, th thick, the outside untouched"""
    x0,x1,y0,y1,z0,z1=a; x0,x1=min(x0,x1),max(x0,x1); d=boo(dup(J.s0),block(x0+gap,x1-gap,y0+gap,y1-gap,z0,z1,'bay'),'INTERSECT'); i=boo(dup(J.s0),block(x0-.2,x1+.2,y0-.1,y1+.1,z0-.2,z1+.2,'bay'),'INTERSECT')
    i.data.transform(Matrix.Translation(V(shift).normalized()*th))
    for k in range(len(i.data.materials)): i.data.materials[k]=K.mat('bay')
    boo(d,i); check(d,n); put(n,d); return d
def rot(h,k=1): a,b,d=h; a,b=V(a),V(b); return Matrix.Translation(a)@Matrix.Rotation(math.radians(d*k),4,(b-a).normalized())@Matrix.Translation(-a)
def hinge(n,a,b,deg,want=None):
    """want: direction the piece should move when it opens"""
    HINGE[n]=(tuple(a),tuple(b),deg)
    if want is not None:
        P=[v.co for o in OBJ[n] for v in o.data.vertices]; c=sum(P,V())/len(P); m=rot((a,b,math.copysign(15,deg)))@c-c
        if m.dot(V(want))<0: HINGE[n]=(tuple(a),tuple(b),-deg)
def fold_of(P,W,W1,box,lim=110,quiet=False):
    """turn that swings a main leg P->W into the well with the wheel at W1: scans the free roll of the leg for the deepest seat"""
    P,W,W1=V(P),V(W),V(W1); s=1 if W.x>0 else -1; d0=(W-P); L=d0.length; d0=d0/L; d1=(W1-P).normalized(); a0=V((1,0,0)); F=lambda d,a:Matrix((d,(a-d*a.dot(d)).normalized(),d.cross((a-d*a.dot(d)).normalized()))).transposed(); best=None
    R,w=J.tyre; ring=[V((x,R*math.cos(t),R*math.sin(t))) for x in(-w,w) for t in[2*math.pi*i/20 for i in range(20)]]
    for i in range(120):
        a=Matrix.Rotation(math.radians(3*i),3,d1)@(V((0,0,1)) if abs(d1.z)<.9 else V((1,0,0))); M=F(d1,a)@F(d0,a0).transposed(); Q=[M@(W+r-P)+P for r in ring]
        q=M.to_quaternion(); an=math.degrees(q.angle); an=min(an,360-an); bad=max(max(box[2*k]-p[k],p[k]-box[2*k+1]) for p in Q for k in range(3)); dp=min(depth(p) for p in Q); s_=min(dp,.03-bad if bad>.012 else .03)-(9 if an>lim else 0)
        if best is None or s_>best[0]: best=(s_,3*i,M,bad,dp)
    if quiet: return best[0],best[3],best[4]
    s_,i,M,bad,dp=best; q=M.to_quaternion(); ax,an=q.axis,math.degrees(q.angle)
    if an>180: an=360-an; ax=-ax
    print('FOLD roll',i,'turn %.0f'%an,'over the well by %.3f'%bad,'least depth %.3f'%dp,flush=True); return tuple(P),tuple(P+ax),an
# ---------------------------------------------------------------- landing gear
def tyre(g,W,R,w,ax=1):
    X,Y,Z=W; lathe(g,[(-w*.72,R*.60),(-w,R*.76),(-w*.96,R*.92),(-w*.62,R),(-w*.40,R),(-w*.36,R*.975),(-w*.28,R*.975),(-w*.24,R),(w*.24,R),(w*.28,R*.975),(w*.36,R*.975),(w*.40,R),(w*.62,R),(w*.96,R*.92),(w,R*.76),(w*.72,R*.60)],'tyre',36,at=W,flip=True)
    for q in(1,-1):
        lathe(g,[(q*w*.30,0),(q*w*.34,R*.18),(q*w*.66,R*.22),(q*w*.42,R*.28),(q*w*.48,R*.50),(q*w*.76,R*.61)],'hub',28,at=W,flip=q<0,sharp=25)
        for i in range(8): a=2*math.pi*i/8; cyl(g,(X+q*w*.42,Y+R*.39*math.cos(a),Z+R*.39*math.sin(a)),(X+q*w*.50,Y+R*.39*math.cos(a),Z+R*.39*math.sin(a)),R*.05,'black',8)
        cyl(g,(X+q*w*.6,Y,Z),(X+q*w*.74,Y,Z),R*.11,'metal',6)
def mainleg(g,q,P,B,W,R,w):
    """right-hand numbers, q=-1 for the left. P pivot, B foot of the leg, W wheel"""
    m=lambda p:V((q*p[0],p[1],p[2])); P,B,W=m(P),m(B),m(W); d=(B-P).normalized(); M=P+(B-P)*.60; S=P+(B-P); ax=(V(HINGE[g+'Leg'][1])-P).normalized(); s=d.cross(V((1,0,0))).normalized(); s=s if s.y>0 else -s
    cyl(g+'Leg',P-ax*.10,P+ax*.10,.050,'steel',18); cyl(g+'Leg',P,M,.060,'gearw',20); cyl(g+'Leg',M-d*.08,M+d*.02,.071,'steel',20); cyl(g+'Leg',P+d*.12,P+d*.17,.069,'steel',20); cyl(g+'Leg',P+d*.32,P+d*.35,.066,'steel',20)
    cyl(g+'Leg',P+s*.055+d*.14,M+s*.066-d*.03,.010,'orange',6); cyl(g+'Leg',P+s*.050+d*.14+V((q*.03,0,0)),M+s*.060-d*.03+V((q*.03,0,0)),.008,'black',6)
    cyl(g+'Leg',P-s*.02+V((-q*.0,0,0))+d*.03,P-s*.085+d*.42,.022,'chrome',10); cyl(g+'Leg',P-s*.05+d*.22,P-s*.085+d*.46,.030,'steel',12)
    cyl(g+'Axle',M-d*.03,B,.042,'chrome',18); cyl(g+'Axle',B-d*.13,B+d*.06,.056,'steel',18); cyl(g+'Axle',B,W-V((q*w*.2,0,0)),.038,'steel',16); lathe(g+'Axle',[(-.020,0),(-.020,R*.52),(.020,R*.52),(.020,0)],'brake',28,at=tuple(W-V((q*(w+.012),0,0))),flip=True)
    kb(g+'Axle',tuple(W-V((q*(w+.012),-R*.42,0))),(.06,.07,.12),'steel',.010)
    a,c=M+s*.05,B+s*.05-d*.06; b=(a+c)/2+s*.13
    for e in(.035,-.035): cyl(g+'Leg',a+V((e*.5,0,0)),b+V((e,0,0)),.013,'steel',8); cyl(g+'Axle',b+V((e,0,0)),c+V((e*.5,0,0)),.013,'steel',8)
    cyl(g+'Leg',b-V((.05,0,0)),b+V((.05,0,0)),.015,'metal',10); tyre(g+'Tyre',tuple(W),R,w); [cyl(g+'Leg',(M-d*.10)+V((e,0,0))+s*.0,(M-d*.10)+V((e*1.25,0,0)),.022,'yellow',12) for e in(.066,)]
def noseleg(P,W,R,w,twin):
    g='N'; P,W=V(P),V(W); d=(V((0,W.y,W.z))-P).normalized(); L=(W-P).length; hub=R+.05; M=P+d*(L*.52); E=P+d*(L-hub-.02); s=V((0,1,0)); s=(s-d*s.dot(d)).normalized()
    cyl(g+'Leg',P-V((.12,0,0)),P+V((.12,0,0)),.040,'steel',16); cyl(g+'Leg',P,M,.050,'gearw',18); cyl(g+'Leg',M-d*.08,M+d*.02,.062,'steel',18); [cyl(g+'Leg',P+V((q*.10,0,0)),P+d*.30+V((q*.02,0,0)),.018,'steel',10) for q in(1,-1)]
    cyl(g+'Leg',P+s*.05+V((.03,0,0))+d*.08,M+s*.055+V((.03,0,0)),.008,'orange',6); H=P+d*(L*.40)+s*.085; kb(g+'Leg',tuple(H-s*.03),(.20,.05,.09),'steel',.010)
    for q in(.055,-.055): cyl('LampF',tuple(H+s*.008+V((q,0,0))),tuple(H+s*.018+V((q,0,0))),.036,'lamp',16); lathe(g+'Leg',[(-.01,.045),(.020,.045),(.020,.038),(.006,.036)],'chrome',18,axis='Y',at=tuple(H+V((q,0,0))),flip=True)
    if twin:
        cyl(g+'Axle',M-d*.03,W,.036,'chrome',16); cyl(g+'Axle',W-d*.09,W+d*.04,.046,'steel',16); cyl(g+'Axle',W-V((.16,0,0)),W+V((.16,0,0)),.024,'metal',14); [tyre(g+'Tyre',(q*.11,W.y,W.z),R,w) for q in(1,-1)]
    else:
        cyl(g+'Axle',M-d*.03,E,.034,'chrome',16); kb(g+'Axle',tuple(E),(.21,.07,.06),'steel',.012); [cyl(g+'Axle',tuple(E+V((q*.092,0,0))),tuple(W+V((q*.092,0,0))),.020,'steel',10) for q in(1,-1)]; cyl(g+'Axle',W-V((.105,0,0)),W+V((.105,0,0)),.022,'metal',12); tyre(g+'Tyre',tuple(W),R,w)
    a,c=M-s*.05,E-s*.045; b=(a+c)/2-s*.10
    for e in(.03,-.03): cyl(g+'Leg',a+V((e*.5,0,0)),b+V((e,0,0)),.011,'steel',8); cyl(g+'Axle',b+V((e,0,0)),c+V((e*.5,0,0)),.011,'steel',8)
    RIG['lamp']=tuple(H+s*.06)
def ribs(x0,x1,ys,z,h=.03): [kb('Body',((x0+x1)/2,y,z-h/2),(abs(x1-x0),.03,h),'bayrib',.004) for y in ys]
# ---------------------------------------------------------------- receptacle on the spine: a sunk ramp behind two leaves that part in the middle
def port(py,hw=.15,hl=.36):
    """two leaves part sideways over a sloping chute; the round socket sits at its back end"""
    t=lambda x,y:zt(x,y); f=[t(0,py+hl)-.05,t(0,py-hl)-.17]
    for q,s in((1,'R'),(-1,'L')): n='PortLeaf'+s; door(n,(q*.0005,q*hw,py-hl,py+hl,t(0,py)-.10,t(0,py)+.3),(0,0,-1),th=.014,gap=.004); a,b=(q*hw,py-hl,t(hw,py-hl)),(q*hw,py+hl,t(hw,py+hl)); hinge(n,a,b,100,(0,0,1))
    cut(solid([(-hw,py-hl,f[1]),(hw,py-hl,f[1]),(hw,py-hl,2),(-hw,py-hl,2)],[(-hw,py+hl,f[0]),(hw,py+hl,f[0]),(hw,py+hl,2),(-hw,py+hl,2)],'portin'))
    a=V((0,py-hl*.52,C(f[1],f[0],.24)+.004)); n=V((0,-(f[0]-f[1])/(2*hl),1)).normalized(); g='Body'
    cyl(g,a-n*.01,a+n*.030,.092,'yellow',28); cyl(g,a+n*.028,a+n*.036,.070,'steel',28); cyl(g,a+n*.034,a+n*.038,.052,'black',24); [kb(g,(q*.098,a.y,a.z+.02),(.022,.10,.05),'steel',.006) for q in(1,-1)]
    for q in(1,-1): loft(g,[[(q*(hw-.012),y,C(f[1],f[0],(y-py+hl)/(2*hl))+.002+dz) for dz in(0,.045)]+[(q*(hw-.05),y,C(f[1],f[0],(y-py+hl)/(2*hl))+.002)] for y in(a.y+.10,py+hl-.02)],'portguide',cap0=True,cap1=True,flip=q>0)
    [kb(g,(q*(hw-.02),py+hl*.75,C(f[1],f[0],.875)+.06),(.016,.05,.02),'lamp',.003) for q in(1,-1)]; RIG['port']=(0,a.y,t(0,a.y)+.05)
def fuelpoint(x,y,z,s=1,g='Body'):
    """round pressure-fuel cap sunk in the side; the truck's hose goes here"""
    X=xs(y,z,s); c=V((X,y,z)); cut(cylc((X-s*.05,y,z),(X+s*.1,y,z),.085,'bay')); cyl(g,c-V((s*.052,0,0)),c-V((s*.020,0,0)),.062,'yellow',24); cyl(g,c-V((s*.022,0,0)),c-V((s*.010,0,0)),.044,'metal',20); cyl(g,c-V((s*.012,0,0)),c-V((s*.006,0,0)),.020,'black',12); [kb(g,tuple(c+V((-s*.028,.071*math.cos(a),.071*math.sin(a)))),(.03,.018,.018),'steel',.003) for a in(.5,2.6,4.7)]; RIG['fuel']=(tuple(c),s)
def cylc(a,b,r,id,n=28):
    a,b=V(a),V(b); bm=bmesh.new(); bmesh.ops.create_cone(bm,cap_ends=True,segments=n,radius1=r,radius2=r,depth=(b-a).length); bm.transform(Matrix.Translation((a+b)/2)@(b-a).to_track_quat('Z','Y').to_matrix().to_4x4()); return bobj('c',bm,id)
def rail(n,x,y,L=.9,h=.07,z=None):
    """short launch rail under the skin; its underside is the mount"""
    z0=min(zb(x,y+L*.45),zb(x,y-L*.45)) if z is None else z; loft('Body',[[(x+a,Y,z_) for a,z_ in((-.022,z0+.05),(.022,z0+.05),(.030,z0-h*.5),(.030,z0-h),(-.030,z0-h),(-.030,z0-h*.5))] for Y in(y-L/2,y-L/2+.05,y+L/2-.05,y+L/2)],'steel',cap0=True,cap1=True,sharp=20); [kb('Body',(x,y+d,z0-h-.002),(.045,.05,.012),'metal',.002) for d in(.28,-.28)]; RIG['nodes'].append((x,y,z0-h-.008))
def glassball(x,y,r=.10,drop=.045):
    """targeting window under the chin: a low collar and half a ball"""
    z=zb(x,y); cyl('Body',(x,y,z+.06),(x,y,z-drop*.55),r*1.18,'panel',28,r2=r*1.12); lathe('Body',[(-drop*.5-.001,r),(-drop*.5-r*.35,r*.94),(-drop*.5-r*.66,r*.75),(-drop*.5-r*.88,r*.47),(-drop*.5-r*.98,r*.18),(-drop*.5-r,.0005)],'sensor',28,axis='Z',at=(x,y,z),flip=True); RIG['eots']=(x,y,z-drop*.5-r*1.02)
# ---------------------------------------------------------------- canopy
def canopy(xhoop,hinge_x,frames,glass,deg=36):
    """hollows the approved bubble, trims it on the skin, parts it at the front hoop. Windscreen stays, the rest swings up at the back."""
    boo(glass,dup(J.s0)); bm=bmesh.new(); bm.from_mesh(glass.data); ids=[m.name for m in glass.data.materials]; bmesh.ops.delete(bm,geom=[f for f in bm.faces if not ids[f.material_index].startswith('glass')],context='FACES'); bmesh.ops.delete(bm,geom=[f for f in bm.faces if f.normal.z<-.7],context='FACES'); bm.to_mesh(glass.data); bm.free()
    m=glass.modifiers.new('s','SOLIDIFY'); m.thickness=.018; m.offset=-1; bpy.context.view_layer.objects.active=glass; bpy.ops.object.modifier_apply(modifier='s'); y=C0-xhoop
    for g,keep in(('Windscreen',1),('Canopy',-1)):
        o=dup(glass); b=bmesh.new(); b.from_mesh(o.data); bmesh.ops.bisect_plane(b,geom=b.verts[:]+b.edges[:]+b.faces[:],dist=1e-5,plane_co=(0,y,0),plane_no=(0,-keep,0),clear_outer=True); bmesh.ops.holes_fill(b,edges=[e for e in b.edges if e.is_boundary],sides=0); b.to_mesh(o.data); b.free(); put(g,o,60)
    bpy.data.objects.remove(glass)
    for o in frames:
        c=sum((v.co for v in o.data.vertices),V())/len(o.data.vertices); boo(o,dup(J.s0)); bm=bmesh.new(); bm.from_mesh(o.data)
        if abs(c.y-y)<.05: h=bm.verts[:]+bm.edges[:]+bm.faces[:]; bmesh.ops.bisect_plane(bm,geom=h,dist=1e-5,plane_co=(0,y,0),plane_no=(0,1,0),clear_outer=False)
        bm.to_mesh(o.data); bm.free(); put('Windscreen' if c.y>y-.05 else 'Canopy',o,40)
    hy=C0-hinge_x; hz=zt(0,hy)-.02; hinge('Canopy',(-1,hy,hz),(1,hy,hz),deg,(0,0,1)); [kb('Canopy',(q*.10,hy+.16,hz+.03),(.045,.22,.05),'steel',.01) for q in(1,-1)]
def arc(t,c0,c1,ct,cw,top_,grow=0):
    x=c0+(c1-c0)*t; z=top_(x)-.16; h=ct(t)+.165+grow; w=cw(t)+grow; return [tuple(KP((x,w*math.cos(a),z+h*max(0,math.sin(a))**.9))) for a in[math.pi*j/24 for j in range(25)]]
def finish_all(name,H,scale={}):
    bpy.data.objects.remove(J.s0); check(J.skin,'Skin finished'); smooth(J.skin,30); json.dump(RIG,open(H+'rig.json','w'),default=lambda v:tuple(v)); AW={}; big=[g for g in OBJ if g!='Body']
    for i,g in enumerate(sorted(big)): AW[g]=(-22-3.2*(i%6),12-4.2*(i//6),0)
    json.dump(AW,open(H+'away.json','w'))
    if sys.argv[-1]=='bake': K.finish(name,4096,H.rstrip('/'),samples=10,ao=.45,soft=2,bevel=.007,away=AW,island=.0018,scale=scale)
    else:
        for g,l in OBJ.items():
            bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]; len(l)>1 and bpy.ops.object.join(); l[0].name=g
        print('KITQ',{g:sum(len(p.vertices)-2 for p in l[0].data.polygons) for g,l in OBJ.items()}); bpy.ops.wm.save_as_mainfile(filepath=H+'final_quick.blend')
# ---------------------------------------------------------------- cockpit pocket and what is seen of it with the canopy up
def nosecone(yn,deg=112):
    """parts the radome at yn: a hollow shell that swings to the right, and behind it a flat radar array on the bulkhead"""
    mid=lambda y:(0,y,(zt(0,y)+zb(0,y))/2); half=lambda y:(xs(y,mid(y)[2]),(zt(0,y)-zb(0,y))/2)
    bm=bmesh.new(); bm.from_mesh(J.s0.data); al=lambda b:b.verts[:]+b.edges[:]+b.faces[:]; bmesh.ops.bisect_plane(bm,geom=al(bm),dist=1e-5,plane_co=(0,yn+.004,0),plane_no=(0,-1,0),clear_outer=True)
    me=bpy.data.meshes.new('n'); me.materials.append(K.mat('skin')); me.materials.append(K.mat('radin')); [setattr(f,'material_index',0) for f in bm.faces]
    b2=bm.copy(); ye=yn+.72; bmesh.ops.bisect_plane(b2,geom=al(b2),dist=1e-5,plane_co=(0,ye,0),plane_no=(0,1,0),clear_outer=True)
    for v in b2.verts: c=V(mid(max(yn+.004,v.co.y))); d=V((v.co.x,0,v.co.z-c.z)); v.co=V((0,v.co.y,c.z))+d*max(.05,1-.022/max(.03,d.length))
    e=[e for e in b2.edges if e.is_boundary and all(v.co.y>ye-.01 for v in e.verts)]; bmesh.ops.holes_fill(b2,edges=e,sides=0); bmesh.ops.reverse_faces(b2,faces=b2.faces[:]); [setattr(f,'material_index',1) for f in b2.faces]
    t=bpy.data.meshes.new('t'); b2.to_mesh(t); b2.free(); bm.from_mesh(t); bpy.data.meshes.remove(t); e=[e for e in bm.edges if e.is_boundary]; r=bmesh.ops.bridge_loops(bm,edges=e); [setattr(f,'material_index',1) for f in r['faces']]; bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    bm.to_mesh(me); bm.free(); o=bpy.data.objects.new('Nose',me); bpy.context.scene.collection.objects.link(o); check(o,'Nose'); put('Nose',o,30)
    k=J.skin; k.data.materials.append(K.mat('bay')); n=len(k.data.materials)-1; bm=bmesh.new(); bm.from_mesh(k.data); bmesh.ops.bisect_plane(bm,geom=al(bm),dist=1e-5,plane_co=(0,yn,0),plane_no=(0,1,0),clear_outer=True); r=bmesh.ops.holes_fill(bm,edges=[e for e in bm.edges if e.is_boundary],sides=0); [setattr(f,'material_index',n) for f in r['faces']]; bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]); bm.to_mesh(k.data); bm.free(); check(k,'Skin without nose')
    cz=mid(yn)[2]; w,h=half(yn); x=xs(yn,cz); HINGE['Nose']=((x-.004,yn,cz-.5),(x-.004,yn,cz+.5),-deg)
    g='Radar'; el=lambda a,s_,y:(math.cos(a)*w*s_,y,cz+math.sin(a)*h*s_); N=48; A=[2*math.pi*i/N for i in range(N)]
    loft(g,[[el(a,s_,y) for a in A] for s_,y in((.93,yn-.001),(.93,yn+.014),(.80,yn+.014),(.80,yn-.001))],'steel',sharp=30); [cyl(g,el(a,.865,yn+.013),el(a,.865,yn+.022),.009,'metal2',8) for a in[2*math.pi*(i+.5)/20 for i in range(20)]]
    for a in(math.pi*.72,math.pi,math.pi*1.28): p=V(el(a,.80,yn+.02)); kb(g,tuple(p),(.035,.045,.03),'orange',.005)
    for q in(1,-1): cyl(g,(x-.030,yn+.004,cz+q*.15-.03),(x-.030,yn+.004,cz+q*.15+.03),.013,'steel',12)
    # the array: a round plate, tipped back a little, with rows of small radiating blocks
    ya=yn+.185; wa,ha=half(ya+.06); ra=min(wa,ha)-.034; tl=math.radians(10); nn=V((0,math.cos(tl),math.sin(tl))); vv=V((0,-math.sin(tl),math.cos(tl))); O=V((0,ya,mid(ya)[2])); at=lambda u,v,d=0:tuple(O+V((u,0,0))+vv*v+nn*d); disc=lambda r,d:[at(r*math.cos(a),r*math.sin(a),d) for a in A]
    loft(g,[disc(ra*.96,-.040),disc(ra,-.034),disc(ra,-.004),disc(ra*.975,0)],'aplate',cap0=True,cap1=True,sharp=30); loft(g,[disc(ra+.012,-.022),disc(ra+.012,.006),disc(ra*.985,.006),disc(ra*.985,-.002)],'steel',sharp=30); pu,pv=.0350,.0300; c_=0
    for i in range(-12,13):
        for j in range(-12,13):
            u=(i+(.5 if j%2 else 0))*pu; v=j*pv
            if math.hypot(abs(u)+pu*.42,abs(v)+pv*.42)>ra*.965: continue
            loft(g,[[at(u+a*pu*s_,v+b*pv*s_,d) for a,b in((-1,-1),(1,-1),(1,1),(-1,1))] for s_,d in((.41,-.002),(.36,.008))],'aesa',cap1=True,sharp=10); c_+=1
    # behind it: mount, electronics with cooling fins, coolant lines
    cyl(g,(0,yn-.002,cz),at(0,0,-.038),.075,'metal2',24)
    for a in(math.pi*.25,math.pi*.75,math.pi*1.25,math.pi*1.75): cyl(g,el(a,.70,yn),at(ra*.72*math.cos(a),ra*.72*math.sin(a),-.036),.011,'steel',10)
    for q in(1,-1):
        kb(g,(q*.145,yn+.055,cz),(.09,.11,.20),'panel',.008); [kb(g,(q*.145,yn+.115,cz-.08+.032*k),(.080,.012,.010),'metal',.001) for k in range(6)]
        P=[(q*.05,yn,cz-.17),(q*.05,yn+.07,cz-.17),(q*.07,yn+.12,cz-.12),at(q*.07,-.10,-.036)]; [cyl(g,a,b,.010,'cool' if q>0 else 'orange',10) for a,b in zip(P,P[1:])]
    kb(g,(0,yn+.045,cz+.175),(.17,.09,.06),'panel',.008); [cyl(g,(-.05+.05*k,yn+.09,cz+.175),(-.05+.05*k,yn+.105,cz+.175),.014,'metal',12) for k in range(3)]; print('NOSE array elements',c_,'radius %.3f'%ra,'section %.3f %.3f'%(w,h))
def cockpit(sy,sz,yc,hl,zf,foot,mode,cwid=None,seat2=None):
    """tub: rounded trough round yc, half length hl; foot=(y0,y1,z) deeper part for the feet"""
    import cab; J.mode=mode; ss=lambda q,e:math.copysign(abs(q)**e,q); W=lambda z:.36+.04*(z-zf)/.7
    # the pocket stays inside the foot of the glass everywhere, so no hole shows beside it
    lim=(lambda y:max(.03,cwid(y)-.022)) if cwid else (lambda y:9)
    ring=lambda z:[(math.copysign(min(abs(W(z)*ss(math.cos(a),.62)),lim(yc+hl*ss(math.sin(a),.62))),math.cos(a)),yc+hl*ss(math.sin(a),.62),z) for a in[(i+.5)*2*math.pi/48 for i in range(48)]]
    cut(solid(ring(zf),ring(1.2),'tub')); y0,y1,z=foot; z<zf-.01 and cut(block(-.24,.24,y0,y1,z,zf+.01,'tub')); hw=lambda y,z=.35:min(lim(y),W(z)*max(0,1-abs((y-yc)/hl)**(2/.62))**(.62/2))
    for k,(sy_,sz_) in enumerate([(sy,sz)]+([seat2] if seat2 else [])):
        d=cab.Dash(sy_,sz_,hw,lambda x,y:zt(x,y)-.05,mode,k==0); cab.chair('EjSeat',sy_,sz_); d.body('Body')
        for x,z_,s in cab.screens(d): box_on('Body',d,x,z_,(.255*s,.245*s,.012),'panel'); box_on('Body',d,x,z_,(.215*s,.205*s,.018),'screen')
        [kb('Body',(q*.285,sy_,sz_+.106),(.12,.46,.012),'panel',.003) for q in(1,-1)]; cyl('Body',(0,sy_+.30,sz_-.10),(0,sy_+.27,sz_+.13),.016,'metal',10); cyl('Body',(0,sy_+.27,sz_+.13),(0,sy_+.285,sz_+.24),.024,'black',12,r2=.019); kb('Body',(-.285,sy_+.12,sz_+.16),(.10,.05,.05),'black',.012)
    RIG['cab']=dict(seat2=seat2,sy=sy,sz=sz,yc=yc,hl=hl,zf=zf,foot=foot,mode=mode,hw=[(y,hw(y),zt(hw(y),y)) for y in[yc-hl+2*hl*i/40 for i in range(41)]],rim=[(x,y,zt(x,y)) for x,y,_ in ring(.35)])
def box_on(g,d,x,z,s,id,bev=.003,off=0):
    c=d.on(x,z)+d.n*off; return kb(g,tuple(c),(s[0],s[2],s[1]),id,bev,rot=('X',-math.degrees(math.atan2(d.lean,d.z1-d.z0))))
def hulls(rows,cuts,who=''):
    """collider point lists from rows of rings (grey-build axes) between the given stations"""
    for a,b in cuts: P=[KP(p) for r in rows for p in r[::3] if a-1e-6<=sum(q.x for q in r)/len(r)<=b+1e-6]; RIG['col'].append((who,[tuple(p) for p in P]))
def ringsof(o):
    d={}; [d.setdefault(round(v.co.x,3),[]).append(v.co.copy()) for v in o.data.vertices]; return [d[k] for k in sorted(d)]
