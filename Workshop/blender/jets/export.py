"""Writes a finished fighter as one .mu file. args: -- <plane> <PartName> <outdir> [dry]"""
import sys,os; a_=sys.argv[sys.argv.index('--')+1:]; PL,NAME,OUTD=a_[:3]; DRY='dry' in a_; H='D:/KSP_Dev/blender/truck'; BL='D:/KSP_Dev/blender/'
src=open(H+'/export.py',encoding='utf-8-sig').read(); src=src[:src.index('# ---------------- truck body')].replace("json.load(open(H+'/dims.json'))","{}").replace("json.load(open(H+'/cabin.json'))","{}").replace("OUT=sys.argv[sys.argv.index('--')+1]","OUT=OUTD"); exec(src.replace("H=os.path.dirname(os.path.abspath(__file__)); ",""))
import bmesh; from mathutils import Quaternion
L=open(BL+'airlifter/export.py',encoding='utf-8-sig').read(); exec(L[L.index('def add(m,g'):L.index('pts=lambda')])
D=BL+PL+'/'; R=json.load(open(D+'rig.json')); HI=R['hinge']; GZ=R['gnd']; bpy.ops.wm.open_mainfile(filepath=D+('final_quick.blend' if DRY else PL+'.blend'))
for o in bpy.data.objects:
    if o.type=="MESH":
        o.location=(0,0,0)
        if DRY: b_=bmesh.new(); b_.from_mesh(o.data); bmesh.ops.triangulate(b_,faces=b_.faces); b_.to_mesh(o.data); b_.free(); [setattr(d_,'uv',(d_.uv[0]*0+round(o.data.vertices[o.data.loops[i_].vertex_index].co.x,2),round(o.data.vertices[o.data.loops[i_].vertex_index].co.y,2))) for i_,d_ in enumerate((o.data.uv_layers.active or o.data.uv_layers.new()).data)]
pts=lambda g:[tuple(v.co) for v in M(g).vertices]; ee=lambda u:(lambda u:u*u*(3-2*u))(min(1,max(0,u))); f=FB=PART((0,0,0)); m=begin(NAME)
def swing(g,f,T,k=lambda u:u,n=24,as_=None):
    """curves that turn g round its own hinge; the frame flips handedness, so the angle changes sign"""
    a,b,d=HI[g]; x=(Vector(f(b))-Vector(f(a))).normalized(); K=[(T*i/n,-math.radians(d)/2*k(i/n)) for i in range(n+1)]
    return [(as_ or g,'m_LocalRotation.'+c,[(t,v*math.sin(h)) for t,h in K]) for c,v in zip('xyz',x)]+[(as_ or g,'m_LocalRotation.w',[(t,math.cos(h)) for t,h in K])]
def leaf(g,f,as_=None): p=f(HI[g][0]); m.node(as_ or g,p); m.n+=m.mesh(M(g),f,0,p); m.end()
def panes(g,new,ids):
    """takes the glass out of a piece and keeps it as a piece of its own"""
    o=bpy.data.objects[g]; k=[i for i,q in enumerate(o.data.materials) if q and q.name.split('.')[0] in ids]; n=o.copy(); n.data=o.data.copy(); n.name=new; bpy.context.scene.collection.objects.link(n); c=[]
    for ob,keep in((o,False),(n,True)): b=bmesh.new(); b.from_mesh(ob.data); bmesh.ops.delete(b,geom=[x for x in b.faces if (x.material_index in k)!=keep],context='FACES'); c.append(len(b.faces)); b.to_mesh(ob.data); b.free()
    print('panes',g,c); assert c[1]
panes('Body','GlassHud',('hudglass',)); panes('Canopy','GlassCan',('glass',)); panes('Windscreen','GlassWind',('glass',))
def pane(g,p=(0,0,0)): m.node('CanGlass'); m.n+=m.mesh(M(g),f,0,p); m.end()
add(m,'Body',f); add(m,'EjSeat',f)
# windscreen stands still, the canopy behind it swings; both sit under one name so that the pilot can look through them
m.node('Canopy'); clip(m,'CanopyOpen',swing('Canopy',f,2.6,ee,as_='CanopyMove')); m.n+=0; add(m,'Windscreen',f); pane('GlassWind'); pane('GlassHud'); p_=f(HI['Canopy'][0]); m.node('CanopyMove',p_); m.n+=m.mesh(M('Canopy'),f,0,p_); pane('GlassCan',p_); m.end(); m.end()
if 'Nose' in HI: m.node('noseAnim'); clip(m,'NoseOpen',swing('Nose',f,3.2,ee)); leaf('Nose',f); m.end(); add(m,'Radar',f)
m.node('portAnim'); clip(m,'PortDoor',swing('PortLeafR',f,1.4,ee)+swing('PortLeafL',f,1.4,ee)); [leaf(g,f) for g in('PortLeafR','PortLeafL')]; m.end()
m.node('ProbeTransform',f(R['port']),look((0,-.35,.94),(0,1,0))); m.I(27); m.B(1); m.F(.10,.30); m.I(2); m.F(0,0,0); m.end()
# colliders
for who,P in R['col']: cvx(m,'col_'+(who or 'body'),P,f,0,8)
[cvx(m,'col_wing',P,f,0,4) for P in R['wingcol']]; [cvx(m,'col_fin',P,f,0,4) for P in R['fincol']]; gp=pts('GlassCan')+pts('GlassWind'); mid_=[sum(p[i] for p in gp)/len(gp) for i in range(3)]; sc_=[max(p[i] for p in gp)-min(p[i] for p in gp) for i in range(3)]; dr_=[(math.sqrt(1-z*z)*math.cos(a),math.sqrt(1-z*z)*math.sin(a),z) for k in range(80) for z,a in((1-2*(k+.5)/80,k*2.39996),)]     # the outermost points in 80 directions are enough
cvx(m,'col_can',list({max(gp,key=lambda p:sum((p[i]-mid_[i])/sc_[i]*d[i] for i in range(3))) for d in dr_}),f,0,10)
CY=R['cab']['sy']; q=look((1,0,0),(0,0,-1)); m.caps('airlock',f((-1.0,CY+.05,.45)),q,.30,.8,'Airlock'); m.caps('ladder',f((-.86,CY+.05,-.50)),q,.28,2.0,'Ladder')
d=look((0,1,0),(0,0,-1)); r=look((0,-1,0),(0,0,-1)); m.node('Intake',f(R['intake']),d); m.end()
def framed(name,at,X,Y,Z,g=None,inner=None):
    """node at a point with its own axes; the mesh is written in those axes"""
    a=Vector(f(at)); q=Matrix((X,Y,Z)).transposed().to_quaternion(); loc=lambda v:tuple((Vector(f(v))-a).dot(k) for k in(X,Y,Z)); m.node(name,tuple(a),(q.x,q.y,q.z,q.w)); inner and (m.node(inner)); g and setattr(m,'n',m.n+m.mesh(M(g),loc))
    inner and m.end()
nz=['NozR','NozL'] if len(R['eng'])>1 else ['Noz']
for g,o in zip(nz,R['eng']):
    Z=Vector((0,-1,0)); Y=Vector((0,0,-1)); X=Y.cross(Z); framed('Gimbal',o,X,Y,Z,g); m.node('thrustTransform',(0,0,o[1]-R['engend']-.05)); m.end(); m.end()     # its z points along the exhaust, so it swivels up, down and sideways
    m.node('smokePoint',f((o[0],R['engend']+.1,o[2])),r); m.end(); cvx(m,'col_noz',pts(g),f,0,20)
for c in R['cm']: m.node('cmTransform',f(c),look((math.copysign(.35,c[0]),-.55,.75),(0,1,0))); m.end()
def flap(g):
    a,b=Vector(f(HI[g][0])),Vector(f(HI[g][1])); X=(b-a).normalized(); Y=Vector((0,1,0)); Y=(Y-X*Y.dot(X)).normalized(); framed(g+'Hinge',HI[g][0],X,Y,X.cross(Y),g,g); m.end()
SF=[g for g in HI if g[:4] in('Flap','Aile','Slat','Rudd','Stab')]; [flap(g) for g in SF]; [cvx(m,'col_'+g,pts(g),f,0,14) for g in SF if g[:4]=='Stab']
m.node('eotsBase',f(R['eots']),d); m.node('camTransform'); m.end(); m.node('eyeHolderTransform'); m.end(); m.end()
c,s=R['fuel']; m.node('GroundFuelPort',f(c),look((s,0,0),(0,0,-1))); m.end(); m.node('fireTransform',f(R['muzzle']),d); m.end()
def gear(g,P,W,R_,doors):
    P=Vector(HI[g+'Leg'][0]); W=Vector(W); f=lambda v:(v[0]-W.x,v[2]-GZ,v[1]-W.y); p=f(P); g2=lambda v:tuple(a-b for a,b in zip(f(v),p)); m.node('Gear'+g,FB((W.x,W.y,GZ)),look((0,1,0),(0,0,-1))); m.node('gearAnim'+g); T=2.8
    cv=swing(g+'Leg',f,T,lambda u:1-ee((u-.24)/.76),as_='move'); [cv.extend(swing(d_,f,T,lambda u:ee(u/.26))) for d_ in doors]; clip(m,'GearMove'+g,cv); [leaf(d_,f) for d_ in doors]
    m.node('move',p); m.node('deployTgt'+g,g2(W)); m.end(); m.node(g+'Leg'); m.n+=m.mesh(M(g+'Leg'),g2); m.end()
    if g=='N': m.node('LampF'); m.n+=m.mesh(M('LampF'),g2,1); m.end(); m.light('headlight',g2((0,R['lamp'][1]+.06,R['lamp'][2])),(0,0,0,1),1.9,140,(1,.96,.86,1),46)
    w0=f(W); fw=lambda v:tuple(a-b for a,b in zip(f(v),w0)); m.node('suspensionPivot'+g,g2(W)); m.node('SteeringPivot'+g); m.node(g+'Axle'); m.n+=m.mesh(M(g+'Axle'),fw); m.end(); m.node('WheelPivot'+g); m.node('tyre'); m.n+=m.mesh(M(g+'Tyre'),fw); m.end(); m.end(); m.end(); m.end(); m.end(); m.end()
    m.boxc('legCollider'+g,(P.x,P.y,-.40),(.14,.14,.16),f,26); m.node('WheelCollider'+g,f(W),layer=27); m.I(29); m.F(20,R_,0,0,0,0,3,.5,.05,.4,1,.8,.5,1,.2,1,.5,.75,1); m.end(); m.end()
for g,v in R['gear'].items(): gear(g,v['P'],v['W'],v['R'],v['doors'])
m.mats(NAME,1); m.save(NAME); print('EXPORT ok')
