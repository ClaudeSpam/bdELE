import bpy,bmesh,math,os; from mathutils import Vector,Matrix
H=os.path.dirname(os.path.abspath(__file__)); bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
COL={'skin':(.42,.45,.48,1),'dark':(.07,.075,.08,1),'glass':(.55,.36,.10,1),'edge':(.28,.30,.33,1)}
mats={}
for k,c in COL.items(): m=bpy.data.materials.new(k); m.diffuse_color=c; m.metallic=.2; m.roughness=.45; mats[k]=m
def obj(bm,mat,at,smooth=True):
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); me=bpy.data.meshes.new('m'); bm.to_mesh(me); bm.free(); me.materials.append(mats[mat])
    if smooth: me.polygons.foreach_set('use_smooth',[True]*len(me.polygons)); me.set_sharp_from_angle(angle=math.radians(35))
    o=bpy.data.objects.new('o',me); o.location=at; sc.collection.objects.link(o); return o
def loft(secs,mat,at,n=28,x=0,mirror=False):
    """secs: y, half width, up, down, centre z, power (2 round, 1.2 diamond, 4 boxy)"""
    for s in((1,-1) if mirror else (1,)):
        bm=bmesh.new(); R=[]
        for y,w,u,d,z,p in secs:
            r=[]
            for i in range(n):
                t=2*math.pi*i/n; c,q=math.cos(t),math.sin(t); f=lambda a:math.copysign(abs(a)**(2/p),a); r.append(bm.verts.new((s*x+w*f(c),y,z+(u if q>0 else d)*f(q))))
            R.append(r)
        for a,b in zip(R,R[1:]): [bm.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i])) for i in range(n)]
        bm.faces.new(R[0]); bm.faces.new(R[-1]); obj(bm,mat,at)
def wing(pts,th,at,dih=0,x0=0,z=0,cant=None,mat='skin'):
    """pts: (span, front y, back y, thickness factor) from root to tip. cant: degrees from vertical for fins."""
    for s in(1,-1) if cant!=0 else (1,):
        bm=bmesh.new(); R=[]
        for sp,f,b,k in pts:
            h=th*k; L=f-b; prof=[(f,0),(f-.18*L,h*.75),(f-.45*L,h),(b,.012),(b,-.012),(f-.45*L,-h),(f-.18*L,-h*.75)]
            r=[]
            for y,t in prof:
                if cant is None: a=math.radians(dih); p=(x0+sp*math.cos(a)-t*math.sin(a),y,z+sp*math.sin(a)+t*math.cos(a))
                else: a=math.radians(cant); p=(x0+sp*math.sin(a)+t*math.cos(a),y,z+sp*math.cos(a)-t*math.sin(a))
                r.append(bm.verts.new((s*p[0],p[1],p[2])))
            R.append(r)
        for a,b in zip(R,R[1:]): [bm.faces.new((a[i],a[(i+1)%7],b[(i+1)%7],b[i])) for i in range(7)]
        bm.faces.new(R[0]); bm.faces.new(R[-1]); obj(bm,mat,at)
def nozzle(x,y,r,z,at,mirror=False,p=2,flat=1):
    loft([(y+.5,r*1.05,r*flat,r*flat,z,p),(y,r*.86,r*.82*flat,r*.82*flat,z,p)],'edge',at,x=x,mirror=mirror); loft([(y+.01,r*.74,r*.7*flat,r*.7*flat,z,p),(y-.012,r*.74,r*.7*flat,r*.7*flat,z,p)],'dark',at,x=x,mirror=mirror)
def rail(x,y,z,L,at): loft([(y+L/2,.02,.02,.02,z,2),(y+L/2-.35,.075,.075,.075,z,2),(y-L/2,.075,.075,.075,z,2)],'edge',at,n=8,x=x,mirror=True)

def pit(at,y=0,z=0,k=1): loft([(5.3+y,.05,.05,.1,.40+z,2),(4.5+y,.34*k,.48,.2,.42+z,2),(3.5+y,.38*k,.62,.2,.45+z,2),(2.4+y,.28*k,.42,.2,.50+z,2),(1.3+y,.08,.14,.1,.56+z,2)],'glass',at)
def inlets(at,x,y,w,h,z,L=5,p=3.4): loft([(y,w,h,h,z,p),(y-1.6,w*1.12,h*1.1,h*1.05,z,p),(y-L,w*.8,h*.7,h*.7,z*.5,2.6)],'skin',at,x=x,mirror=True); loft([(y+.02,w*.84,h*.84,h*.84,z,p),(y-.02,w*.84,h*.84,h*.84,z,p)],'dark',at,x=x,mirror=True)
# 1: swept wing, tailplanes, twin fins, strakes
def one(at):
    loft([(7.8,.03,.03,.03,-.08,2),(6.6,.29,.27,.27,-.05,2),(5.0,.50,.50,.46,0,2.1),(3.2,.66,.62,.56,.04,2.3),(1,.95,.58,.55,.05,3),(-3,1.25,.48,.50,0,3.2),(-5.6,1.12,.44,.44,0,3)],'skin',at)
    inlets(at,1.02,2.0,.34,.44,-.28); pit(at,.1); wing([(0,4.0,.9,1),(.55,2.4,.9,.8),(.95,.9,.6,.6)],.10,at,x0=.45,z=.16)
    wing([(0,1.15,-2.9,1),(3.9,-1.5,-3.0,.3)],.16,at,x0=1.1,z=.10); wing([(0,-4.1,-6.2,1),(2.0,-5.6,-6.8,.35)],.08,at,x0=1.15,z=-.02)
    wing([(0,-2.6,-5.0,1),(2.1,-4.2,-5.5,.35)],.09,at,x0=.95,z=.35,cant=18); nozzle(.56,-6.05,.50,0,at,True); rail(5.02,-2.1,.10,2.7,at)
# 2: stealth, trapezoid wing, big tailplanes, canted fins
def two(at):
    loft([(7.9,.02,.02,.02,-.05,1.4),(6.5,.44,.27,.20,-.03,1.35),(4.8,.84,.50,.36,0,1.4),(3.0,1.30,.62,.50,0,1.6),(.5,1.72,.64,.54,0,2),(-2.8,1.70,.54,.48,0,2.4),(-5.6,1.35,.38,.36,0,2.8)],'skin',at)
    inlets(at,1.18,3.3,.34,.36,-.06,4.2,2); pit(at,.4,-.04,1.12); wing([(0,2.4,-3.7,1),(3.55,-1.35,-2.75,.25)],.19,at,dih=-2,x0=1.5,z=.02)
    wing([(0,-3.5,-6.3,1),(2.15,-5.4,-6.75,.3)],.09,at,x0=1.35); wing([(0,-2.2,-4.8,1),(2.1,-4.1,-5.4,.3)],.09,at,x0=1.25,z=.32,cant=28); nozzle(.58,-6.05,.50,0,at,True,p=3.6,flat=.62)
# 3: forward swept wing, canards, twin fins
def three(at):
    loft([(7.9,.03,.03,.03,-.10,2),(6.7,.27,.25,.25,-.06,2),(5.1,.50,.50,.46,0,2.1),(3.2,.68,.62,.56,.04,2.4),(1,1.0,.60,.56,.05,3),(-3,1.25,.52,.52,0,3.2),(-5.8,1.05,.44,.44,0,3)],'skin',at)
    inlets(at,1.0,2.6,.34,.44,-.26); pit(at,.2); wing([(0,3.0,1.2,1),(1.75,1.3,.55,.3)],.08,at,x0=1.0,z=.22)
    wing([(0,1.0,-4.6,1),(1.1,-1.35,-4.2,.8),(4.1,.35,-1.0,.25)],.18,at,x0=1.1,z=.08); wing([(0,-4.0,-6.0,1),(1.3,-5.3,-6.4,.35)],.08,at,x0=1.15)
    wing([(0,-2.8,-5.2,1),(2.0,-4.5,-5.8,.35)],.09,at,x0=1.0,z=.38,cant=8); nozzle(.56,-6.25,.50,0,at,True)
# 4: swing wing (shown half swept)
def four(at):
    loft([(8.0,.03,.03,.03,-.10,2),(6.8,.30,.28,.28,-.06,2),(5.2,.55,.52,.48,0,2.1),(3.2,.72,.66,.58,.05,2.4),(1,1.15,.58,.55,.05,3.2),(-3,1.55,.44,.46,0,3.4),(-5.8,1.35,.36,.38,0,3.2)],'skin',at)
    inlets(at,1.28,2.7,.40,.50,-.24,6); pit(at,.2,0,1.05); wing([(0,3.0,-3.2,1),(1.25,.1,-3.0,.8)],.20,at,x0=1.1,z=.18); wing([(0,.35,-1.55,1),(4.0,-2.35,-3.3,.35)],.13,at,x0=2.1,z=.18)
    wing([(0,-3.7,-6.3,1),(2.0,-5.9,-7.0,.35)],.08,at,x0=1.4); wing([(0,-2.8,-5.2,1),(2.1,-4.6,-5.8,.35)],.09,at,x0=1.15,z=.3,cant=5); nozzle(.78,-6.25,.52,0,at,True)
for i,f in enumerate((one,two,three,four)): f((i*40,0,0))
from bpy_extras.object_utils import world_to_camera_view
sc.render.engine='BLENDER_WORKBENCH'; s=sc.display.shading; s.light='STUDIO'; s.color_type='MATERIAL'; s.show_cavity=True; s.cavity_type='BOTH'; s.show_shadows=True; s.shadow_intensity=.35; sc.display.render_aa='8'; sc.render.resolution_x=640; sc.render.resolution_y=420
w=bpy.data.worlds.new('w'); w.color=(.75,.78,.82); sc.world=w; s.background_type='WORLD'; sc.view_settings.view_transform='Standard'
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'
for i in range(4):
    for n,d,sz,up in(('hero',(.62,.75,.52),15,'Y'),('top',(0,0,1),17,'Y'),('front',(0,1,.06),14,'Y'),('side',(1,0,0),17,'Y')):
        c=Vector((i*40,.4,0)); v=Vector(d).normalized(); cam.location=c+v*18; q=(-v).to_track_quat('-Z','Y'); cam.rotation_euler=(q@Matrix.Rotation(math.pi/2,3,'Z').to_quaternion() if n=='top' else q).to_euler(); cam.data.ortho_scale=sz*1.05
        sc.render.filepath=f'{H}/p{i+1}_{n}.png'; bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=H+'/shapes2.blend')
