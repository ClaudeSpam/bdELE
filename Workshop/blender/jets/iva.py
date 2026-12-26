"""Writes the inside of a fighter. args: -- <plane> <Name> <outdir>"""
import sys; a_=sys.argv[sys.argv.index('--')+1:]; PL,NAME,OUTD=a_[:3]; H='D:/KSP_Dev/blender/truck'; D='D:/KSP_Dev/blender/'+PL+'/'; CT=NAME+'Cab'
src=open(H+'/export.py',encoding='utf-8-sig').read(); src=src[:src.index('# ---------------- truck body')].replace("json.load(open(H+'/dims.json'))","{}").replace("json.load(open(H+'/cabin.json'))","{}").replace("OUT=sys.argv[sys.argv.index('--')+1]","OUT=OUTD").replace("H=os.path.dirname(os.path.abspath(__file__)); ","").replace("tx=='Cabin'","tx==CT"); exec(src)
from mathutils import Quaternion
J=json.load(open(D+'cockpit.json')); bpy.ops.wm.open_mainfile(filepath=D+'cockpit.blend'); [setattr(o,'location',(0,0,0)) for o in bpy.data.objects]
import bmesh; t_=bpy.data.objects['Trim'].data; k_=[i for i,q in enumerate(t_.materials) if q and q.name.startswith('hudglass')]; b_=bmesh.new(); b_.from_mesh(t_); g_=[q for q in b_.faces if q.material_index in k_]; print('glass faces left out',len(g_)); bmesh.ops.delete(b_,geom=g_,context='FACES'); b_.to_mesh(t_); b_.free()     # the game's shader cannot be looked through, so only the frames stay
f=lambda v:(-v[0],v[2],-v[1]); m=begin(NAME+'IVA',20)
for g in('Shell','Frame','Seat','Trim','Plate'): m.node(g,layer=20); m.n+=m.mesh(M(g),f); m.end()
m.node('SeatP',f(J['seat']),look((0,0,-1),(0,1,0)),layer=16); m.end()
if J.get('seat2'): m.node('SeatB',f(J['seat2']),look((0,0,-1),(0,1,0)),layer=16); m.end(); m.light('cabinLightB',f((0,J['seat2'][1]+.12,J['seat2'][2]+.85)),(0,0,0,1),.7,1.5,(1,.95,.86,1),0)
for g,(c,q) in J['place'].items():
    if g in('stick','throttle'): p=f(c); m.node(g,p,layer=20); m.n+=m.mesh(M(g),f,0,p); m.end(); continue
    R=Quaternion(q).to_matrix(); d=lambda v:Vector((-v[0],v[2],-v[1])); fw,up=d(R.col[2]),d(R.col[1]); piv=Vector(f(c)); r=up.cross(fw); B=(r,up,fw); loc=lambda v,B=B,piv=piv:tuple((Vector(f(v))-piv).dot(k) for k in B)
    m.node(g,tuple(piv),look(fw,up),layer=20); m.n+=m.mesh(M(g),loc); sz=J['col'].get(g)
    if sz: m.I(28); m.B(0); m.F(*sz); m.F(0,0,sz[2]/2)
    m.end()
e=J['eye']; m.light('cabinLight',f((0,e[1]+.1,e[2]+.05)),(0,0,0,1),.7,1.5,(1,.95,.86,1),0); m.mats(CT,0); m.save(NAME+'IVA'); print('IVA ok')
