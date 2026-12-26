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
# 1: close-coupled canard delta, twin engine, one fin
def one(at):
    loft([(7.6,.03,.03,.03,-.10,2),(6.6,.26,.24,.24,-.06,2),(5.2,.47,.48,.44,0,2.1),(3.4,.62,.62,.58,.04,2.4),(1.5,.86,.66,.62,.05,3),(-2,1.05,.60,.58,.02,3.2),(-5.2,.98,.50,.50,0,3),(-6.4,.88,.42,.44,0,2.6)],'skin',at)
    loft([(3.3,.36,.34,.42,-.22,3.2),(1.6,.42,.44,.44,-.16,3),(-2,.30,.3,.36,-.1,2.6)],'skin',at,x=.72,mirror=True); loft([(3.32,.30,.28,.36,-.22,3.2),(3.29,.30,.28,.36,-.22,3.2)],'dark',at,x=.72,mirror=True)
    loft([(5.35,.05,.05,.1,.40,2),(4.5,.34,.50,.2,.42,2),(3.5,.38,.62,.2,.45,2),(2.4,.26,.42,.2,.50,2),(1.5,.08,.16,.1,.58,2)],'glass',at)
    wing([(0,2.6,-5.4,1),(4.3,-3.55,-5.1,.25)],.17,at,dih=-3,x0=.7,z=-.08); wing([(0,3.55,2.0,1),(1.65,2.15,1.5,.3)],.07,at,dih=6,x0=.85,z=.30)
    wing([(0,-2.4,-5.9,1),(2.35,-4.9,-6.35,.3)],.10,at,z=.5,cant=0); nozzle(.48,-6.9,.42,0,at,True); rail(4.95,-4.1,-.34,2.6,at)
# 2: stealth cranked delta, no canards, canted fins, chined body
def two(at):
    loft([(8.0,.02,.02,.02,-.05,1.4),(6.6,.46,.26,.18,-.04,1.35),(4.8,.86,.50,.34,0,1.4),(3.0,1.25,.62,.46,0,1.6),(.5,1.75,.66,.50,0,2),(-2.8,1.80,.56,.46,0,2.3),(-5.8,1.45,.36,.34,0,2.6),(-6.5,1.3,.26,.26,0,2.8)],'skin',at)
    loft([(3.7,.32,.30,.38,-.12,1.7),(2.2,.44,.40,.44,-.06,2),(-.5,.3,.3,.3,0,2)],'skin',at,x=1.12,mirror=True); loft([(3.72,.27,.25,.32,-.12,1.7),(3.69,.27,.25,.32,-.12,1.7)],'dark',at,x=1.12,mirror=True)
    loft([(5.9,.04,.04,.1,.28,2),(4.9,.38,.42,.2,.34,2),(3.8,.44,.56,.2,.40,2),(2.4,.30,.34,.2,.50,2),(1.3,.06,.08,.1,.6,2)],'glass',at)
    wing([(0,4.3,-5.2,1),(1.4,1.6,-5.75,.8),(4.6,-2.9,-4.4,.2)],.20,at,dih=-1.5,x0=1.0,z=0)
    wing([(0,-2.9,-5.4,1),(1.9,-4.75,-5.95,.3)],.09,at,x0=1.35,z=.3,cant=32); nozzle(.62,-7.0,.52,0,at,True,p=3.5,flat=.62)
# 3: cranked arrow, one big engine, chin intake
def three(at):
    loft([(7.4,.03,.03,.03,0,2),(6.3,.27,.25,.24,.02,2),(4.9,.46,.47,.42,.05,2),(3.0,.58,.66,.55,.05,2.1),(0,.74,.66,.72,.02,2.3),(-3.2,.76,.62,.68,0,2.2),(-5.8,.62,.56,.58,0,2)],'skin',at)
    loft([(4.0,.52,.28,.36,-.72,3),(2.2,.60,.45,.40,-.62,2.8),(-.8,.55,.4,.34,-.42,2.4)],'skin',at); loft([(4.02,.45,.22,.30,-.72,3),(3.99,.45,.22,.30,-.72,3)],'dark',at)
    loft([(5.2,.04,.04,.1,.40,2),(4.3,.32,.52,.2,.44,2),(3.3,.36,.62,.2,.48,2),(2.2,.24,.46,.2,.52,2),(1.0,.10,.24,.1,.6,2)],'glass',at)
    wing([(0,4.1,-4.7,1),(2.35,-1.15,-5.35,.7),(4.5,-3.3,-5.0,.22)],.19,at,x0=.45,z=-.02)
    wing([(0,-1.7,-5.3,1),(2.7,-4.55,-6.0,.3)],.10,at,z=.52,cant=0); wing([(0,-3.4,-5.4,1),(.7,-4.1,-5.3,.5)],.06,at,x0=.42,z=-1.1+.55,cant=152); nozzle(0,-6.28,.60,0,at); rail(4.98,-3.9,-.02,2.6,at)
for i,f in enumerate((one,two,three)): f((i*40,0,0))
from bpy_extras.object_utils import world_to_camera_view
sc.render.engine='BLENDER_WORKBENCH'; s=sc.display.shading; s.light='STUDIO'; s.color_type='MATERIAL'; s.show_cavity=True; s.cavity_type='BOTH'; s.show_shadows=True; s.shadow_intensity=.35; sc.display.render_aa='8'; sc.render.resolution_x=640; sc.render.resolution_y=420
w=bpy.data.worlds.new('w'); w.color=(.75,.78,.82); sc.world=w; s.background_type='WORLD'; sc.view_settings.view_transform='Standard'
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'
for i in range(3):
    for n,d,sz,up in(('hero',(.62,.75,.52),14.5,'Y'),('top',(0,0,1),17,'Y'),('front',(0,1,.06),13,'Y'),('side',(1,0,0),17,'Y')):
        c=Vector((i*40,.4,0)); v=Vector(d).normalized(); cam.location=c+v*18; q=(-v).to_track_quat('-Z','Y'); cam.rotation_euler=(q@Matrix.Rotation(math.pi/2,3,'Z').to_quaternion() if n=='top' else q).to_euler(); cam.data.ortho_scale=sz*1.05
        sc.render.filepath=f'{H}/o{i+1}_{n}.png'; bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=H+'/shapes.blend')
