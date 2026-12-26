# Puts the pieces together the way the game does, for a look. args after --: blend, D, L, T, cap(hatch|petal), angle, open, out, [cam]
import bpy,sys,os,math; from mathutils import Vector,Matrix; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H); from dims import *
a=sys.argv[sys.argv.index('--')+1:]; bpy.ops.wm.open_mainfile(filepath=f'{H}/{a[0]}.blend'); D,L,T=float(a[1]),float(a[2]),int(a[3]); cap=a[4]; ang=math.radians(float(a[5])); op=float(a[6]); p=Plan(D,L,T); sc=bpy.context.scene
COL={'paint':(118,126,92),'olive2':(100,108,78),'glass':(34,44,50),'black':(52,54,56),'dark':(64,67,66),'metal':(150,153,152),'chrome':(214,217,220),'light':(242,238,214),'red':(188,44,34),'orange':(218,120,34),'rubber':(46,46,46),'tread':(92,96,92),'yellow':(214,170,52),'white':(232,230,222),'beacon':(236,150,40),'wood':(150,116,76),'capwhite':(214,206,178)}
for m in bpy.data.materials: m.diffuse_color=[(c/255)**2.2 for c in COL.get(m.name,(255,0,255))]+[1]
src={o.name:o for o in bpy.data.objects}; keep=[]
def put(n,f,flip=False):
    me=src[n].data.copy(); 
    for v in me.vertices: v.co=f(v.co)
    me.normals_split_custom_set([(0,0,0)]*len(me.loops)) if 0 else None
    o=bpy.data.objects.new('g_'+n,me); sc.collection.objects.link(o); keep.append(o); return o
sg=lambda x:(x>0)-(x<0)
def wide(v,y,k=1): return Vector((v.x+(sg(v.x)*p.dx if abs(v.x)>.40 else 0),y+v.y*k,v.z))
n=max(1,round(p.bed/SEG)); k=p.bed/n/SEG
for i in range(n): put('bed',lambda v:wide(v,YF-i*SEG*k,k))
put('tail',lambda v:wide(v,p.YE)) ; put('LampR',lambda v:wide(v,p.YE))
for y in p.ax[2:]: put('axle',lambda v:wide(v,y))
top=p.ax[-1]+.65; room=-1.30-top; m=int(room/1.0)
for i in range(m): put('tank' if i%3==1 else 'locker',lambda v:wide(v,-1.30-(room-m)/2-.5-i))
for y in(-1.02,p.YE+.22): [put(q,lambda v:wide(v,y)) for q in('jackbox','jackleg')]
piv=Vector((0,p.yp,PZ)); rot=Matrix.Rotation(ang,4,'X'); up=lambda v:(rot@v)+piv
cl=L-.30-.35; n=max(1,round(cl/SEG)); k=cl/n/SEG
for i in range(n): put('beam',lambda v:up(Vector((v.x,(i*SEG+v.y)*k,v.z))))
put('hinge',up); put('tip',lambda v:up(Vector((v.x,cl+v.y,v.z)))); hw=max(.62,p.W/2-.12 if T>1 else p.Ro*.8)
nc=max(2,round(cl/3)+1)
for i in range(nc):
    y=.35+(cl-.7)*i/(nc-1); put('cross',lambda v:up(Vector((v.x+sg(v.x)*(hw-1) if abs(v.x)>.5 else v.x,y+v.y,v.z))))
    for x in p.x:
        for s in(-1,1): q=.55*p.Ro; ht=p.h-math.sqrt(p.Ro**2-q*q)-.12; put('chock',lambda v:up(Vector((x+s*q+v.x,y+v.y,.12+v.z*ht))))
def rad(v,x,y,k=1):
    r=math.hypot(v.x,v.z); R=r*(D/2)/R0 if r<=R0+1e-4 else r+D/2-R0; c=R/r if r>1e-6 else 0; return up(Vector((x+v.x*c,y-.30+v.y*k,p.h+v.z*c)))
ml=L-.45-.20; n=max(1,round(ml/TSEG)); k=ml/n/TSEG
for x in p.x:
    put('tbase',lambda v:rad(v,x,0)); put('tmouth',lambda v:rad(v,x,L-.20)); [put('tseg',lambda v:rad(v,x,.45+i*TSEG*k,k)) for i in range(n)]
    if cap=='hatch':
        hz=.69+D/2-R0; q=Matrix.Rotation(math.radians(110)*op,4,'X')
        def f(v):
            r=math.hypot(v.x,v.z); R=r*(D/2)/R0 if r<=R0+1e-4 else r+D/2-R0; c=R/r if r>1e-6 else 0; w=q@Vector((v.x*c,v.y,v.z*c-hz)); return up(Vector((x+w.x,L-.30+w.y,p.h+hz+w.z)))
        put('hatch',f)
    elif op<.5:
        for t in range(4): m4=Matrix.Rotation(t*math.pi/2,3,'Y'); put('petal',lambda v:rad(m4@v,x,L))
b=min(6,max(1.3,.42*L)); aa=.45*b; P0=Vector((0,p.yp+aa,1.36)); P1=up(Vector((0,b,.02))); d=P1-P0; le=d.length; st=.5*b
for i,q in enumerate(('ramA','ramB','ramC')):
    o=(le-st)*i/2; M=Matrix.Translation(P0+d.normalized()*o)@d.to_track_quat('Y','Z').to_matrix().to_4x4()
    for s in(-1,1): put(q,lambda v:M@Vector((v.x+s*.26,v.y*st,v.z)))
for i,y in enumerate(p.ax,1):
    for s in(-1,1): bpy.ops.mesh.primitive_cylinder_add(radius=.5,depth=.34,location=(s*(.8+(p.dx if i>2 else 0)),y,.5),rotation=(0,math.pi/2,0)); keep.append(bpy.context.object)
for o in src.values(): o.hide_render=o.name not in('Cab','LampF')
sc.render.engine='BLENDER_WORKBENCH'; sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='MATERIAL'; sh.show_cavity=True; sh.show_shadows=True
sc.render.resolution_x,sc.render.resolution_y=1400,700; c=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',c); sc.collection.objects.link(co); sc.camera=co
cam=a[8] if len(a)>8 else 'side'; mid=Vector((0,(2+p.YE)/2,1.6+(math.sin(ang)*L*.45))); w=max(2-p.YE,L*math.sin(ang)*1.5+4)
off={'side':(12,9,5),'rear':(-7,-14,6),'front':(8,14,4),'close':(6,-6,2.5)}[cam]; 
if cam=='close': mid=Vector((0,p.YE+1.5,1.6)); w=7
co.location=mid+Vector(off).normalized()*60; co.rotation_euler=(mid-co.location).to_track_quat('-Z','Y').to_euler(); c.type='ORTHO'; c.ortho_scale=w*1.12; c.clip_end=200
w0=bpy.data.worlds.new('w'); sc.world=w0; sc.render.filepath=a[7]; bpy.ops.render.render(write_still=True)
