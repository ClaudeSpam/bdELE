"""Ground vehicles, grey shape stage. x right, y forward, z up, ground at 0. Uses the shapes of ../apron/base.py."""
import os,sys,math; H=os.path.dirname(os.path.abspath(__file__)); _h=H
exec(open(H+'/../apron/base.py').read().split("H=os.path.dirname")[0]); H=_h; sys.path.insert(0,H+'/../tank2'); import belt
COL.update(body=(.225,.24,.245),plate=(.29,.305,.31),low=(.13,.14,.15),inner=(.36,.38,.37),light=(.75,.73,.65),dark=(.05,.053,.058),gun=(.09,.097,.105),rubber=(.022,.022,.025),track=(.06,.06,.064),lens=(.05,.16,.28),seat=(.14,.155,.145),wood=(.28,.21,.13),metal=(.36,.37,.39))
BAKE='bake' in sys.argv; NOW=['Hull']; _obj=obj
def obj(*a,**k): o=_obj(*a,**k); o['g']=NOW[0]; return o
def at(g): NOW[0]=g
class part:
    def __init__(s,g): s.g=g
    def __enter__(s): s.old=NOW[0]; NOW[0]=s.g
    def __exit__(s,*a): NOW[0]=s.old
_k=kerbal
def kerbal(*a):
    if not BAKE: _k(*a)
def both(f): [f(s) for s in(1,-1)]
def solid(side,front,bev=.03):
    """body = side outline (y,z) cut to front outline (x,z): flat plates and clean corners"""
    a=prism(side,'x',-3,3,'hull',bev=0); b=prism(front,'y',-9,9,bev=0); m=a.modifiers.new('i','BOOLEAN'); m.object=b; m.operation='INTERSECT'; m.solver='EXACT'; bpy.context.view_layer.objects.active=a; bpy.ops.object.modifier_apply(modifier='i'); bpy.data.objects.remove(b)
    return bevel(a,bev)
def bevel(a,w):
    m=a.modifiers.new('b','BEVEL'); m.width=w; m.segments=2; m.limit_method='ANGLE'; m.angle_limit=math.radians(20); smooth(a,30); return a
def many(items,id,name='many'):
    """many small boxes in one object: (centre, size, matrix or None)"""
    bm=bmesh.new()
    for c,s,R in items:
        t=bmesh.ops.create_cube(bm,size=1)['verts']; M=Matrix.Translation(c)@(R.to_4x4() if R else Matrix())@Matrix.Diagonal((*s,1)); [setattr(v,'co',M@v.co) for v in t]
    return obj(bm,name,id,25)
def track(x,w,cs,n):
    """cs: idler, road wheels front to back, sprocket as (y,z,r)"""
    if BAKE:
        if x<0: return
        at('link'); many([(V((0,0,0)),(w,_pitch(cs,n)*.90,.04),None),(V((0,0,.045)),(.05,_pitch(cs,n)*.5,.06),None)],'track'); many([(V((q*w*.25,0,-.036)),(w*.40,_pitch(cs,n)*.55,.036),None) for q in(1,-1)],'rubber')
        for g,c in(('idler',cs[0]),('road',cs[1]),('sprocket',cs[-1])): at(g); disc(0,0,0,c[2],w,1,g=='sprocket')
        at('Hull'); return
    L,_=belt.links(cs,n); P=[];Q=[]; pitch=_/n
    for y,z,a in L:
        R=Matrix.Rotation(a,3,'X'); c=V((x,y,z)); P.append((c,(w,pitch*.90,.04),R)); [Q.append((c+R@V((q*w*.25,0,-.036)),(w*.40,pitch*.55,.036),R)) for q in(1,-1)]; P.append((c+R@V((0,0,.045)),(.05,pitch*.5,.06),R))
    many(P,'track'); many(Q,'rubber'); s=1 if x>0 else -1
    for i,(y,z,r) in enumerate(cs): disc(x,y,z,r,w,s,i==len(cs)-1)
def _pitch(cs,n): return belt.links(cs,n)[1]/n
def disc(x,y,z,r,w,s,last):
        if last:
            for q in(-.3,.3): cyl((x+q*w-.03,y,z),(x+q*w+.03,y,z),r+.02,'metal',14)
            cyl((x-w*.4,y,z),(x+w*.46,y,z),r*.66,'low',20); [cyl((x+s*w*.46,y+r*.42*math.cos(a),z+r*.42*math.sin(a)),(x+s*w*.50,y+r*.42*math.cos(a),z+r*.42*math.sin(a)),.022,'dark',6) for a in[math.pi/4*k for k in range(8)]]
        else:
            for q in(-1,1): cyl((x+q*w*.13,y,z),(x+q*w*.45,y,z),r-.02,'rubber',28,bev=.01); cyl((x+q*w*.12,y,z),(x+q*w*.47,y,z),r*.80,'low',28)
            cyl((x+s*w*.40,y,z),(x+s*w*.52,y,z),r*.34,'metal',18,bev=.01); [cyl((x+s*w*.46,y+r*.56*math.cos(a),z+r*.56*math.sin(a)),(x+s*w*.49,y+r*.56*math.cos(a),z+r*.56*math.sin(a)),.018,'dark',6) for a in[math.pi/4*k for k in range(8)]]
def slab(pts,x,t,id='plate',bolts=True):
    """armour plate on the side: outline in y,z, outer face at x"""
    s=1 if x>0 else -1; prism(pts,'x',min(x,x-s*t),max(x,x-s*t),'slab',id,.018)
    if bolts:
        cy=sum(p[0] for p in pts)/len(pts); cz=sum(p[1] for p in pts)/len(pts)
        for y,z in pts: y=y+(cy-y)*.16; z=z+(cz-z)*.22; cyl((x-s*.005,y,z),(x+s*.014,y,z),.020,'low',6)
def hatch(x,y,z,r=.27,open_=0,scopes=5,face=90):
    cyl((x,y,z-.03),(x,y,z+.035),r+.055,'low',32,bev=.01); cyl((x,y,z+.03),(x,y,z+.075),r,'plate',32,bev=.015); box((x,y,z+.10),(r*.9,.035,.03),'dark',.008); box((x,y-r-.03,z+.07),(.20,.07,.05),'low',.01)
    for k in range(scopes): a=math.radians(face-60+120*k/max(1,scopes-1)); scope(x+(r+.12)*math.cos(a),y+(r+.12)*math.sin(a),z,math.degrees(a)-90)
def scope(x,y,z,yaw=0): box((x,y,z+.05),(.17,.10,.11),'low',.015,(0,0,yaw)); a=math.radians(yaw); box((x-.052*math.sin(a),y+.052*math.cos(a),z+.065),(.13,.012,.05),'lens',.003,(0,0,yaw))
def grille(c,w,l,n=9,across=True,z=0):
    box(c,(w,l,.05),'dark',.01); many([((c[0],c[1]-l*.42+l*.84*k/(n-1),c[2]+.040),(w*.90,l*.50/n,.014),Matrix.Rotation(.4,3,'X')) for k in range(n)] if across else [((c[0]-w*.42+w*.84*k/(n-1),c[1],c[2]+.028),(w*.55/n,l*.9,.022),Matrix.Rotation(.4,3,'Y')) for k in range(n)],'low')
def lamp(x,y,z,back=False,guard=True):
    n0=set(bpy.data.objects); _lamp(x,y,z,back,guard)
    for o in set(bpy.data.objects)-n0:
        i=o.data.materials[0].name
        if i=='light' and not back: o['g']='LampF'
        if back and i=='mark': o['g']='LampR'
def _lamp(x,y,z,back,guard):
    if back: box((x,y,z),(.22,.06,.11),'dark',.015); box((x-.05,y-.03,z),(.08,.02,.07),'mark',.005); box((x+.05,y-.03,z),(.07,.02,.07),'light',.005); return
    box((x,y,z),(.34,.14,.18),'low',.03); cyl((x-.08,y+.06,z),(x-.08,y+.085,z),.062,'light',18); cyl((x+.08,y+.06,z),(x+.08,y+.085,z),.048,'light',18)
    if guard: [cyl((x+q,y+.14,z-.12),(x+q,y+.14,z+.13),.010,'dark',6) for q in(-.16,0,.16)]; cyl((x-.17,y+.14,z+.13),(x+.17,y+.14,z+.13),.010,'dark',6)
def hook(x,y,z): box((x,y,z),(.12,.14,.18),'low',.02); cyl((x-.09,y+(.05 if y>0 else -.05),z-.02),(x+.09,y+(.05 if y>0 else -.05),z-.02),.032,'metal',12)
def smoke(x,y,z,s,n=4):
    box((x,y,z),(.16,.10+.13*(n-1),.10),'low',.02)
    for k in range(n): q=(k-(n-1)/2)*.13; cyl((x,y+q,z+.02),(x+s*.20,y+q+.06,z+.17),.045,'gun',14); cyl((x+s*.195,y+q+.058,z+.166),(x+s*.21,y+q+.063,z+.178),.047,'dark',14)
def aerial(x,y,z,h=1.6): cyl((x,y,z),(x,y,z+.14),.035,'dark',12,.022); cyl((x,y,z+.13),(x-.05,y-.10,z+h),.009,'dark',6)
def ball(x,y,z,yaw=0,s=1):
    """sight head: two lenses in a small armoured box on a ring"""
    cyl((x,y,z),(x,y,z+.10*s),.15*s,'low',24,bev=.01); box((x,y,z+.25*s),(.36*s,.32*s,.30*s),'plate',.05*s,(0,0,yaw)); a=math.radians(yaw); f=V((-math.sin(a),math.cos(a),0)); r=V((math.cos(a),math.sin(a),0)); c=V((x,y,z+.27*s))+f*.155*s
    for q,rr in((-.08,.075),(.09,.045)): p=c+r*q*s; cyl(p,p+f*.02*s,rr*s,'dark',20); cyl(p+f*.018*s,p+f*.026*s,rr*.78*s,'lens',20)
MGS=[]
def mg(x,y,z,pitch=0,L=1.1,shield=True):
    if BAKE: MGS.append((x,y,z)); x=y=z=0
    n0=set(bpy.data.objects); _mg(x,y,z,pitch,L,shield)
    for o in set(bpy.data.objects)-n0:
        zz=sum((o.matrix_world@V(c)).z for c in o.bound_box)/8-z; o['g']='rwsYaw' if zz<.27 else 'rwsPitch'
def _mg(x,y,z,pitch,L,shield):
    """remote machine gun"""
    cyl((x,y,z),(x,y,z+.12),.17,'low',24,bev=.01); box((x,y-.04,z+.22),(.16,.26,.22),'plate',.03); a=math.radians(pitch); f=V((0,math.cos(a),math.sin(a))); p=V((x,y,z+.36)); box(p-f*.08,(.11,.52,.13),'gun',.02,(pitch,0,0)); cyl(p+f*.15,p+f*L,.024,'gun',12); cyl(p+f*(L-.12),p+f*L,.036,'dark',12); box((x+.20,y-.04,z+.33),(.20,.30,.20),'low',.02); box((x-.19,y+.02,z+.36),(.15,.24,.17),'plate',.03); cyl((x-.19,y+.13,z+.36),(x-.19,y+.15,z+.36),.05,'lens',16)
    if shield: box((x+.10,y+.26,z+.36),(.14,.03,.30),'plate',.01); box((x-.10+.0,y+.26,z+.18),(.34,.03,.12),'plate',.01)
def tube(pts,r,id='gun',n=20): [cyl(a,b,r if not isinstance(r,(list,tuple)) else r[i],id,n) for i,(a,b) in enumerate(zip(pts,pts[1:]))]
def soldier(x,y,z=0,yaw=0): kerbal(x,y,z)
def basket(c,s):
    x,y,z=c; a,b,h=[q/2 for q in s]
    for zz in(-h,0,h): [cyl((x-a,y+q*b,z+zz),(x+a,y+q*b,z+zz),.013,'dark',6) for q in(1,-1)]; [cyl((x+q*a,y-b,z+zz),(x+q*a,y+b,z+zz),.013,'dark',6) for q in(1,-1)]
    [cyl((x+p*a,y+q*b,z-h),(x+p*a,y+q*b,z+h),.013,'dark',6) for p in(1,-.33,.33,-1) for q in(1,-1)]
SZ=(1000,600)
def done(tag,views,L):
    if BAKE: return
    n=sum(len(o.data.polygons) for o in bpy.data.objects if o.type=='MESH'); print('SHAPE',tag,n,'faces',L); bpy.ops.wm.save_as_mainfile(filepath=f'{H}/{tag}.blend'); shoot(tag,views,SZ)
