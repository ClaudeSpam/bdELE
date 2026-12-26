"""Writes the .mu files. args: outdir hull|house|arms|iva"""
import sys,os; MY=os.path.dirname(os.path.abspath(__file__)); SH='D:/KSP_Dev/blender/ship'; sys.path.insert(0,MY); import lines,plan
_s=open(SH+'/export.py').read(); _s=_s[:_s.index("P_=lambda")].replace("H=HS; sys.path[:0]=[H]; from plan import *","H=MY; from plan import *").replace("TEX=dict(hull='ShipHull',house='ShipHouse',top='ShipTop',hangar='ShipHangar',arms='ShipArms',iva='ShipHouse')[W]","TEX=dict(hull='StlHull',house='StlHouse',arms='StlArms',iva='StlHouse')[W]")
__file__=SH+'/export.py'; exec(_s); P_=lambda n:PART(ORG[n]); ID=lambda v:(v[0],v[1],-v[2]); H=MY
def clips(m,L):
    "several animations: name -> [(path, property, [(time,value)])]"
    m.I(2,len(L))
    for name,curves in L:
        m.S(name); m.F(*[0]*6); m.I(0,len(curves))
        for path,prop,K in curves:
            m.S(path); m.S(prop); m.I(0,8,8,len(K))
            for i,(t,v) in enumerate(K): a=K[max(0,i-1)]; b=K[min(len(K)-1,i+1)]; k=(b[1]-a[1])/(b[0]-a[0]); m.F(t,v,k,k); m.I(0)
    m.S(L[0][0]); m.B(0)
ez=lambda u:(lambda u:u*u*(3-2*u))(min(1,max(0,u)))
def ramp(t0,t1,T,a,b,n=16,fn=lambda q:q): return [(T*i/n,fn(a+(b-a)*ez((T*i/n-t0)/(t1-t0)))) for i in range(n+1)]
def rot(path,ax,T,a,b,n=20): r=math.radians; return [(path,'m_LocalRotation.'+c,ramp(0,T,T,a,b,n,(lambda q:math.sin(r(q)/2)) if c==ax else (lambda q:math.cos(r(q)/2)) if c=='w' else (lambda q:0.))) for c in 'xyzw']
def pos(path,T,t0,t1,p0,p1): return [(path,'m_LocalPosition.'+c,ramp(t0,t1,T,a,b)) for c,a,b in zip('xyz',p0,p1)]
def ground(m,n,f,cn=None):
    m.n+=m.mesh(M(n),f)
    for q,p,_ in COL.get(n,[]): cvx(m,'col_'+q,p,f,0,0)
if W=='hull':
    for n in NAMES:
        f=P_(n); m=begin('Stl'+n); add(m,n,f); cols(m,[n],f)
        if n=='Stern':
            for g,s in(('propR',1),('propL',-1)): m.node(g,f((s*SHAFT[0],SHAFT[1],-SHAFT[2]))); m.n+=m.mesh(M(g),ID); m.end()
            m.node('rudder',f((0,RUD[1],0))); m.n+=m.mesh(M('rudder'),ID); m.end()
        out(m,'Stl'+n)
    f=P_('Bay'); m=begin('StlBay'); hg=(0,-55,BAY[5]); clips(m,[('SternGate',rot('gate','x',6,0,95))]); add(m,'Bay',f); cols(m,['Bay'],f); g=lambda v:(v[0],v[1]-hg[1],-(v[2]-hg[2])); m.node('gate',f(hg)); m.n+=m.mesh(M('gate'),g); cvx(m,'col_gate',[tuple(v.co) for v in M('gate').vertices],g,0,0); m.end()
    for i,y in enumerate((-46.2,-51)): m.light('holdLight%d'%i,f((0,y,3.2)),(0,0,0,1),.7,7,(1,.96,.88,1),0)
    out(m,'StlBay')
if W=='house':
    f=P_('House'); m=begin('StlHouse'); T=1.6; cu=[]; Ls=[edge_(HO,i) for i in range(6)] if 0 else None
    d=lambda e:(lambda a,b,L:((b[0]-a[0])/L,(b[1]-a[1])/L))(HO[e],HO[(e+1)%6],math.dist(HO[e],HO[(e+1)%6])); S=[(1,0,-1.12),(2,4,1.12),(3,5,1.12),(4,5,-1.12)]
    for i,e,k in S: u=d(e); cu+=pos(f'odoor{i}',T,0,T,(0,0,0),(u[0]*k,u[1]*k,0))
    clips(m,[('DeckDoors',cu)]); add(m,'House',f); add(m,'Bridge',f); add(m,'BridgeGlass',f,1); cols(m,['House','Bridge'],f)
    for i,e,k in S: m.node(f'odoor{i}'); ground(m,f'odoor{i}',f); m.end()
    for i,p in enumerate(((0,3.6,D1-.5),(0,-2.2,D1-.5),(0,-8.6,D1-.5),(0,4.2,D2-.4),(0,-4,D2-.4))): m.light('holdLight%d'%i,f(p),(0,0,0,1),.62,6.5,(1,.95,.86,1),0)
    for n,p,q in(('airlockSideR',(4.6,1.6,F1+.45),(1,0,0)),('airlockSideL',(-4.6,1.6,F1+.45),(-1,0,0)),('airlockAftR',(2.5,-12.7,F1+.45),(0,-1,0)),('airlockAftL',(-2.5,-12.7,F1+.45),(0,-1,0))): m.caps(n,f(p),look(tuple(-a for a in ID(q)),(0,0,-1)),.30,.8,'Airlock')
    out(m,'StlHouse',True); f=P_('Mast'); m=begin('StlMast'); add(m,'Mast',f); cols(m,['Mast'],f); r=math.sqrt(.5); m.node('radarBase',f((0,-3,12)),(-r,0,0,r)); m.node('radarSpin'); m.end(); m.end(); out(m,'StlMast')
if W=='arms':
    f=P_('Hangar'); m=begin('StlHangar'); K=[(4*i/14,1-.94*ez(i/14)) for i in range(15)]; clips(m,[('HangarDoor',[('door','m_LocalScale.z',K)]),('ForwardDoor',pos('fdoor',1.6,0,1.6,(0,0,0),(1.12,0,0)))])
    add(m,'Hangar',f); cols(m,['Hangar'],f); g=lambda v:(v[0],v[1],-(v[2]-3.3)); m.node('door',f((0,0,FH+3.3))); m.n+=m.mesh(M('hdoor'),g); cvx(m,'col_door',[(x,y,z) for x in(-2.38,2.38) for y,z in((-32.83,0),(-32.75,0),(-32.70,3.3),(-32.62,3.3))],g,0,0); m.end(); m.node('fdoor'); m.n+=m.mesh(M('fdoor'),f); cvx(m,'col_fdoor',[tuple(v.co) for v in M('fdoor').vertices],f,0,0); m.end()
    for i,y in enumerate((-29.5,-23)): m.light('holdLight%d'%i,f((0,y,ZH-.6)),(0,0,0,1),.75,9,(1,.96,.88,1),0)
    out(m,'StlHangar'); 
    for tag,ks in(('A',(1,2,3,4,9,10,11,12)),('B',(5,6,7,8,13,14,15,16))):                # two launchers on one part: 16 cells, forward rows first
        f=ID; m=begin('StlVLS'+tag); add(m,'VLS',f); cols(m,['VLS'],f); k=0
        for y,s in((-.56,1),(.56,-1)):
            for x in(-1.17,-.39,.39,1.17): m.node(f'lid{ks[k]}',f((x,y-s*.335,.03))); k+=1; m.n+=m.mesh(M('lid'),lambda v,s=s:ID((s*v[0],s*v[1],v[2]))); m.end()
        out(m,'StlVLS'+tag)
    for q in('','B'):
        m=begin('StlGun'+(q or 'A')); clips(m,[('GunUnmask'+q,pos(f'aimRotate{q}/shutR',2.2,0,.9,(0,0,0),(.27,0,0))+pos(f'aimRotate{q}/shutL',2.2,0,.9,(0,0,0),(-.27,0,0))+pos(f'aimRotate{q}/aimPitch{q}/barrel',2.2,.8,2.2,(0,0,-2.4),(0,0,0)))])
        add(m,'gbase',UP); cols(m,['gbase'],UP); m.node('aimRotate'+q); m.node('gturret'); ground(m,'gturret',UP); m.end(); [(m.node(g),setattr(m,'n',m.n+m.mesh(M(g),UP)),m.end()) for g in('shutR','shutL')]; m.node('aimPitch'+q,UP((0,.1,.95))); m.node('barrel',(0,0,-2.4)); m.n+=m.mesh(M('gbarrel'),UP); m.node('fireTransform'+q,(0,0,4.2)); m.end(); m.end(); m.end(); m.end(); out(m,'StlGun'+(q or 'A'))
    f=ID
    m=begin('StlBoat'); add(m,'Boat',f); cols(m,['Boat'],f); out(m,'StlBoat')
if W=='iva':
    o=ORG['House']; f=lambda v:(-(v[0]-o[0]),v[2]-o[2],-(v[1]-o[1])); m=begin('StlHouseIVA',20)
    for g in('House','Bridge'): m.node(g,layer=20); m.n+=m.mesh(M(g),f); m.end()
    for g in('House','Bridge'):
        for n,p,_ in COL[g]:
            if n!='rail': cvx(m,'c_'+n,p,f,16,0)
    for n,p,yaw in SEATS: a=math.radians(yaw); m.node(n,f(p),look(tuple(p_-q for p_,q in zip(f((-math.sin(a),math.cos(a),0)),f((0,0,0)))),(0,1,0)),layer=16); m.end()
    for i,p in enumerate(((0,3.6,D1-.5),(0,-7,D1-.5),(0,4.2,D2-.4),(0,-3.5,D2-.4))): m.light('cabinLight%d'%i,f(p),(0,0,0,1),.7,6.5,(1,.95,.86,1),0)
    bpy.ops.object.select_all(action='DESELECT'); sh=bmesh.new(); [sh.from_mesh(M(g)) for g in('House','Bridge')]; bmesh.ops.triangulate(sh,faces=sh.faces); bmesh.ops.remove_doubles(sh,verts=sh.verts,dist=.001); sh.verts.index_update(); col(m,'shellCollider',sh,f,0,16); out(m,'StlHouseIVA')
