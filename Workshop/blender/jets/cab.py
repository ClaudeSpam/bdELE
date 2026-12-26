"""Cockpit furniture for both fighters, new drawing: used on the outside (seat and panel seen with the canopy up) and for the inside model.
P: seat (y,z), tub half width, colours by plane. mode 'hornet' = two screens high, one low between the knees, stick in the middle; 'classic' = one big screen and round dials."""
import math; from mathutils import Vector as V,Matrix,Quaternion; import kit as K; from kit import cyl,loft,lathe
box=K.box
def chair(g,sy,sz):
    """Seat with a tall slim back, side thigh wings, a drogue drum over the head and a striped loop between the knees."""
    b=lambda x,y,z,s,id,bev=.01,r=None:box(g,(x,sy+y,sz+z),s,id,bev,rot=r)
    b(0,.02,-.075,(.36,.40,.07),'shell',.015); b(0,.05,-.030,(.27,.34,.06),'seat',.022)
    for q in(1,-1): b(q*.175,.03,.005,(.03,.42,.13),'shell'); b(q*.150,.10,.012,(.03,.20,.05),'seat'); cyl(g,(q*.175,sy+.16,sz+.07),(q*.175,sy+.23,sz+.085),.012,'hazard',10)
    b(0,-.175,.20,(.34,.045,.50),'shell',.015,('X',12)); b(0,-.138,.12,(.25,.045,.20),'seat',.022,('X',12)); b(0,-.178,.32,(.23,.045,.17),'seat',.022,('X',12)); b(0,-.235,.52,(.22,.07,.17),'shell',.018,('X',6)); b(0,-.192,.52,(.15,.028,.12),'seat',.012,('X',6))
    cyl(g,(-.09,sy-.27,sz+.63),(.09,sy-.27,sz+.63),.045,'metal2',18); [cyl(g,(q*.09,sy-.27,sz+.63),(q*.105,sy-.27,sz+.63),.030,'orange',14) for q in(1,-1)]
    for q in(1,-1): cyl(g,(q*.13,sy-.245,sz-.10),(q*.13,sy-.335,sz+.58),.016,'metal',10); b(q*.065,-.120,.26,(.034,.012,.34),'belt',.003,('X',12)); b(q*.08,.04,.006,(.11,.034,.010),'belt',.003)
    b(0,.04,.014,(.055,.05,.018),'metal',.005); pts=[(-.045,.205,-.02),(-.040,.235,.045),(0,.245,.065),(.040,.235,.045),(.045,.205,-.02)]; [cyl(g,(a[0],sy+a[1],sz+a[2]),(c[0],sy+c[1],sz+c[2]),.009,'hazard',8) for a,c in zip(pts,pts[1:])]
class Dash:
    """the panel's face: foot and top measured from the seat"""
    def __init__(s,sy,sz,hw,cap,mode,hud=True):
        s.sy,s.sz,s.hw,s.cap,s.mode=sy,sz,hw,cap,mode; s.hud=hud; s.y0=sy+.50; s.z0,s.z1=sz+.15,sz+.475; s.lean=.07; s.n=V((0,-(s.z1-s.z0),s.lean)).normalized(); s.v=V((0,s.lean,s.z1-s.z0)).normalized(); s.u=V((1,0,0)); s.q=Matrix((s.u,s.v,s.n)).transposed().to_quaternion()
    def face(s,z): return s.y0+s.lean*(z-s.z0)/(s.z1-s.z0)
    def on(s,x,z): return V((x,s.face(z),z))
    def body(s,g):
        n=12; w=s.hw(s.y0+.03)-.012; X=[-w+2*w*i/n for i in range(n+1)]; hump=lambda x:s.z1+.030*max(0,1-(x/w)**2)**.7
        loft(g,[[(x,s.y0+.03,s.z0-.03),(x,s.y0-.004,s.z0-.012),(x,s.y0,s.z0),(x,s.face(s.z1),s.z1),(x,s.y0-.015,hump(x)),(x,s.y0+.02,hump(x)+.014),(x,s.y0+.24,min(hump(x),s.cap(x,s.y0+.24))),(x,s.y0+.24,s.z0-.03)] for x in X],'dash',cap0=True,cap1=True,sharp=25)
        pz=s.sz-.02; loft(g,[[(q*.105,s.y0-.045+(.045 if z>s.z0-.02 else 0),z) for q in(-1,1)]+[(q*.105,s.y0+.10,z) for q in(1,-1)] for z in(s.sz-.13,pz,s.z0+.01)],'dash',cap0=True,cap1=True,sharp=25)     # pedestal between the knees
        for q in(1,-1):   # side consoles
            loft(g,[[(q*x,y,z) for x,z in((.205,s.sz-.12),(.205,s.sz+.085),(.215,s.sz+.10),(s.hw(y)-.008,s.sz+.10),(s.hw(y)-.008,s.sz-.12))] for y in[s.sy-.42+.92*i/8 for i in range(9)]],'dash',cap0=True,cap1=True,flip=q>0,sharp=25)
        if not s.hud: return
        # head-up display: a box, two glass plates in a frame
        z=s.z1+.030; box(g,(0,s.y0+.13,z),(.110,.17,.034),'metal2',.010)
        for k,(dy,h) in enumerate(((.10,.105),(.15,.115))): box(g,(0,s.y0+dy+.03,z+.012+h/2),(.105,.004,h),'hudglass',.001,rot=('X',24)); [box(g,(q*.055,s.y0+dy+.03,z+.012+h/2),(.006,.012,h),'metal2',.002,rot=('X',24)) for q in(1,-1)]
def screens(d):
    """x, z, size of each picture"""
    return [(-.215,d.sz+.355,.74),(.215,d.sz+.355,.74),(0,d.sz+.235,.74)] if d.mode=='hornet' else [(0,d.sz+.30,.92),(.235,d.sz+.355,.62)]
