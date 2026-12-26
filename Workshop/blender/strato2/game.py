"""Light game version of the approved model. Repeated pieces are kept once and reused. args: -- ext|int [dry]
Result frame: x right, y forward (0 at model x=64), z up (0 = ground)."""
import sys,os,re,math; A=sys.argv[sys.argv.index('--')+1:]; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']
import tools as T; from tools import *; X0=64.
_box,_turn,_rod=T.box,T.turn,T.rod
def box(n,x0,x1,y0,y1,z0,z1,m,c,bev=0,tf=None): return _box(n,x0,x1,y0,y1,z0,z1,m,c,0 if c not in('Moving','Fittings') or bev<.03 else 0,tf)
def turn(n,P,at,ax,m,c,s=64,smooth=35): r=max(q[1] for q in P); return _turn(n,P,at,ax,m,c,s if c=='cut' else 56 if r>4 else 28 if r>1.6 else 20 if r>.9 else 12,smooth)
def rod(n,a,b,r,m,c,s=16,r2=None): return _rod(n,a,b,r,m,c,14 if r>.2 else 9 if r>.09 else 6,r2)
import skin,parts,rooms
for q in(parts,rooms): q.box=box; q.turn=turn; q.rod=rod
_bl=parts.blades; parts.blades=lambda n,at,ax,r0,r1,num,c0,c1,p0,p1,m,c,th_=.05,seg=7: _bl(n,at,ax,r0,r1,num,c0,c1,p0,p1,m,c,th_,3)
def wheel(x,y,r,w,c='Gear'):
    if x>45 or x<40 or y<0: return
    _turn('Tyre',[(-w/2,r*.60),(-w/2-.01,r*.86),(-w/2+.10,r),(w/2-.10,r),(w/2+.01,r*.86),(w/2,r*.60),(-w/2,r*.60)],(x,y,r),'y',R,c,20); _turn('Rim',[(-w/2+.02,r*.61),(-w/2+.14,r*.40),(-w/2+.03,.02),(w/2-.03,.02),(w/2-.14,r*.40),(w/2-.02,r*.61)],(x,y,r),'y',S,c,14)
parts.wheel=wheel; skin.build(); parts.build(); rooms.build()
if 'cut' in COL: [bpy.data.objects.remove(o) for o in list(COL['cut'].objects)]
ctr=lambda o:sum((o.matrix_world@Vector(c) for c in o.bound_box),Vector())/8
base=lambda o:re.sub(r'\.\d+$','',o.name)
# ---- replaced pieces: rollers and rings with fewer faces; gear doors long enough to close
for o in list(bpy.data.objects):
    if base(o) in('Rollers','Tie-down rings','Gear door','Door link','Cable','Roller track'): bpy.data.objects.remove(o)
for y in(-4.4,-2.2,0,2.2,4.4): _box('Roller lane',20.6,84,y-.42,y+.42,3.0,3.05,BS,'Hold')
bm=bmesh.new()
for i in range(21):
    for y in(-5.6,-3.3,-1.1,1.1,3.3,5.6): bmesh.ops.create_cone(bm,cap_ends=True,segments=6,radius1=.13,radius2=.11,depth=.03,matrix=Matrix.Translation((21.6+i*3.05,y,3.035)))
done(bm,'Rings',O,'Hold',40)
xm=43.03; _box('Main door',xm-3.56,xm+3.56,8.8+1.58,8.8+1.66,.12,1.72,G2,'Moving'); _box('Nose door',11.1,18.7,2.91,2.99,-.48,2.45,G2,'Moving')
sk=bpy.data.objects['Skin']; me=sk.data; names=[m.name for m in me.materials]
sh=sk.copy(); sh.data=me.copy(); sc.collection.objects.link(sh); sh.name='Shell'
for o,keep in((sk,('hull grey',)),(sh,('inside','inside dark'))):
    bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm,geom=[f for f in bm.faces if names[f.material_index] not in keep],context='FACES'); bm.to_mesh(o.data); bm.free()
near=lambda a,b,e=.05:abs(a-b)<e
def group(o):
    n=base(o); c=o.users_collection[0].name; p=ctr(o)
    if n=='Skin': return 'Hull'
    if n=='Shell': return 'Shell'
    if c in('Cockpit','Command room','Passenger deck','Crew deck'): return 'Rooms'
    if n in('Crane chord','Crane web','Crane end truck'): return 'Crane' if p.x<52 else None
    if n in('Trolley','Drum'): return 'Trolley' if p.x<52 else None
    if n in('Hook block','Hook'): return 'Hook' if p.x<52 else None
    if c=='Hold' or n in('Gallery glass','Ramp hinge','Ramp lamp','Upper door','Upper door rib'): return 'Hold'
    if n in('Ramp','Ramp toe','Ramp kerb','Ramp rib','Tread'): return 'Ramp'
    if n=='Ramp jack': return 'JackOut' if p.y>0 else None
    if n=='Ramp jack rod': return 'JackRod' if p.y>0 else None
    m=re.match(r'(Flap inner|Flap outer|Aileron|Rudder) ([LR])$',n)
    if m: return {'Flap inner':'FlapIn','Flap outer':'FlapOut','Aileron':'Aileron','Rudder':'Rudder'}[m[1]]+m[2]
    if n in('Crew door','Jump door'): return n.replace(' d','D')+('R' if p.y>0 else 'L')
    if n in('Main door','Nose door'): return n.replace(' d','D')
    if n in('Turret dome','Sight','Gun barrel','Gun sleeve','Muzzle'): return None if not(26<p.x<32 and p.z>9) else 'gunYaw' if n in('Turret dome','Sight') else 'gunPitch'
    if n in('Sensor ball','Sensor window'): return 'Cam'
    if n in('Boarding step','Stair rail'): return 'Stair' if p.y>0 else None
    if c=='Lift fans' or n in('Shutter','Vane'):
        if not(p.y>0 and p.x<65): return None
        if n=='Shutter': return 'Shut%d'%round((p.y-17.2+FR-.5)/((2*FR-1)/10))
        if n=='Vane': return 'Vane%d'%round((p.x-58+FR-.8)/((2*FR-1.6)/8))
        return 'LiftRotor' if n=='Fan rotor' else 'LiftFan'
    if n=='Pylon': return 'Hull'
    if c=='Engines' or n=='Nozzle leaf':
        if not(near(p.y,12.6,1.9) and p.y<14.5 and p.z<8.6): return None
        return 'EngFan' if n=='Engine fan' else 'Eng'
    if c=='Gear':
        if n in('Tyre','Rim'): return 'Wheels' if near(p.x,40.6) else None
        if not(p.y>0 and 40<p.x<46.4): return None
        return 'Leg' if n in('Strut outer','Collar','Drag brace') else None if n=='Brake pipe' else 'Bogie'
    return 'Hull'          # fittings, glass, rings, hatches
INT={'Shell','Rooms','Hold','Crane','Trolley','Hook'}; W=A[0]
import kit; kit.IDS.clear(); kit.OBJ.clear(); M4=Matrix(((0,1,0,0),(-1,0,0,X0),(0,0,1,0),(0,0,0,1)))
for m in bpy.data.materials: kit.IDS.append(m.name); m['id']=len(kit.IDS)-1
for o in [o for o in bpy.data.objects if o.type=='MESH']:
    g=group(o)
    if g is None or (g in INT)!=(W=='int'): bpy.data.objects.remove(o); continue
    o.data.transform(M4@o.matrix_world); o.matrix_world=Matrix()
    if o.name not in sc.collection.objects: sc.collection.objects.link(o)
    kit.OBJ.setdefault(g,[]).append(o)
tri=lambda o:sum(len(p.vertices)-2 for p in o.data.polygons); cnt={g:sum(map(tri,l)) for g,l in kit.OBJ.items()}; print('GROUPS',cnt,'total',sum(cnt.values()),flush=True)
if 'dry' in A: sys.exit(0)
if W=='ext': kit.finish('ext',4096,H,samples=10,ao=2.2,bevel=.05,soft=2,island=.0008,scale={'Hull':1,'Eng':1.3,'LiftFan':.9,'gunYaw':1.6,'gunPitch':1.8,'Cam':1.8,'Wheels':1.5,'Bogie':1.4})
else: kit.finish('int',2048,H,samples=10,ao=1.0,bevel=.03,soft=1,island=.0010,scale={'Rooms':2.0,'Hold':1,'Shell':.62})
