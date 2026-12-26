"""Writes the .mu files. args: outdir hull|house|arms|iva"""
import sys,os; MY=os.path.dirname(os.path.abspath(__file__)); SH='D:/KSP_Dev/blender/ship'; sys.path.insert(0,MY); import lines,plan
_s=open(SH+'/export.py').read(); _s=_s[:_s.index("P_=lambda")].replace("H=HS; sys.path[:0]=[H]; from plan import *","H=MY; from plan import *").replace("TEX=dict(hull='ShipHull',house='ShipHouse',top='ShipTop',hangar='ShipHangar',arms='ShipArms',iva='ShipHouse')[W]","TEX=dict(hull='AmpHull',house='AmpHouse',arms='AmpArms',iva='AmpHouse')[W]")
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
for _m in bpy.data.meshes:
    if not _m.uv_layers: _m.uv_layers.new(name='UVMap'); print('NO UV',_m.name); _b=bmesh.new(); _b.from_mesh(_m); bmesh.ops.triangulate(_b,faces=_b.faces); _b.to_mesh(_m); _b.free()
if W=='hull':
    for k,n in enumerate(NAMES):
        f=P_(n); m=begin('Amp'+n); add(m,n,f); cols(m,[n],f)
        if n=='Stern':
            for g,s in(('propR',1),('propL',-1)): m.node(g,f((s*SHAFT[0],SHAFT[1],-SHAFT[2]))); m.n+=m.mesh(M(g),ID); m.end()
            for g,s in(('rudder',1),('rudderL',-1)): m.node(g,f((s*RUD[0],RUD[1],0))); m.n+=m.mesh(M('rudder'),ID); m.end()
            hg=(0,-80,ZC-.03); g=lambda v:(v[0],v[1]-hg[1],-(v[2]-hg[2])); m.node('gate',f(hg)); m.n+=m.mesh(M('gate'),g); cvx(m,'col_gate',[(x,y,z) for x in(-XW+.05,XW-.05) for y in(-80.03,-79.8) for z in(FW+.05,ZC-.05)],g,0,0); m.end()
        if n!='Bow': m.light('holdLight0',f((0 if not n in('Fore','Mid') else 5,ORG[n][1],ZC-.9)),(0,0,0,1),.8,20,(1,.96,.88,1),0)
        out(m,'Amp'+n)
if W=='house':
    f=lambda v:(v[0],v[1],-v[2]); m=begin('AmpHouse'); T=1.6
    clips(m,[('DeckDoors',pos('odoor1',T,0,T,(0,0,0),(0,1.1,0))+pos('odoor2',T,0,T,(0,0,0),(0,1.1,0))+pos('odoor3',T,0,T,(0,0,0),(1.1,0,0)))]); add(m,'House',f); add(m,'Bridge',f); add(m,'BridgeGlass',f,1); add(m,'Mast',f); cols(m,['House','Bridge','Mast'],f)
    for i in(1,2,3): m.node(f'odoor{i}'); ground(m,f'odoor{i}',f); m.end()
    for i,p in enumerate(((0,4.5,D1-.5),(0,-2,D1-.5),(0,-9,D1-.5),(0,5,D2-.4),(0,-5,D2-.4))): m.light('holdLight%d'%i,f(p),(0,0,0,1),.62,6.5,(1,.95,.86,1),0)
    for n,p,q in(('airlockSideF',(-3.25,1,F1+.45),(-1,0,0)),('airlockSideA',(-3.25,-9,F1+.45),(-1,0,0)),('airlockAft',(0,-12.8,F1+.45),(0,-1,0))): m.caps(n,f(p),look(tuple(-a for a in ID(q)),(0,0,-1)),.30,.8,'Airlock')
    r=math.sqrt(.5); m.node('radarBase',f((0,1.0,ZM+.35)),(-r,0,0,r)); m.node('radarSpin'); m.n+=m.mesh(M('radar'),lambda v:(v[0],v[2],v[1])); m.end(); m.end(); out(m,'AmpHouse',True)
if W=='arms':
    f=ID; 
    for q in('','B'): m=begin('AmpLift'+q); add(m,'Guides',f); cols(m,['Guides'],f); m.node('platform'+q); ground(m,'Platform',f); m.end(); out(m,'AmpLift'+q)
    m=begin('AmpCraft'); add(m,'Craft',f); [add(m,g,f,1) for g in('CraftGlass',) if g in bpy.data.objects]; cols(m,['Craft'],f); m.node('bowramp',f((0,11.5,.92))); m.n+=m.mesh(M('bowramp'),f); cvx(m,'col_ramp',[(x,y,z) for x in(-2.7,2.7) for y in(.0,.18) for z in(0,3.0)],f,0,0); m.node('rampToe',f((0,.18,3.0))); m.end(); m.end()
    m.light('holdLight0',f((0,-7.2,3.4)),(0,0,0,1),.6,9,(1,.96,.88,1),0); out(m,'AmpCraft')
if W=='iva':
    f=lambda v:(-v[0]-ISL[0],v[2],-v[1]-ISL[1])                                 # the part's origin is amidships, the island is not
    m=begin('AmpHouseIVA',20)
    for g in('House','Bridge'): m.node(g,layer=20); m.n+=m.mesh(M(g),f); m.end()
    for g in('House','Bridge'):
        for n,p,_ in COL[g]:
            if n!='rail': cvx(m,'c_'+n,p,f,16,0)
    for n,p,yaw in SEATS: a=math.radians(yaw); m.node(n,f(p),look(tuple(p_-q for p_,q in zip(f((-math.sin(a),math.cos(a),0)),f((0,0,0)))),(0,1,0)),layer=16); m.end()
    for i,p in enumerate(((0,4.5,D1-.5),(0,-7,D1-.5),(0,5,D2-.4),(0,-5,D2-.4))): m.light('cabinLight%d'%i,f(p),(0,0,0,1),.7,6.5,(1,.95,.86,1),0)
    bpy.ops.object.select_all(action='DESELECT'); sh=bmesh.new(); [sh.from_mesh(M(g)) for g in('House','Bridge')]; bmesh.ops.triangulate(sh,faces=sh.faces); bmesh.ops.remove_doubles(sh,verts=sh.verts,dist=.001); sh.verts.index_update(); col(m,'shellCollider',sh,f,0,16); out(m,'AmpHouseIVA')
