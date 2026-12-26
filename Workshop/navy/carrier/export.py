"""Writes the carrier's .mu files. args: outdir hull|deck|island|iva"""
import sys,os; HM_='D:/KSP_Dev/navy/carrier'; S_='D:/KSP_Dev/blender/ship'; sys.path.insert(0,HM_); import lines,plan
W=sys.argv[sys.argv.index('--')+2]; src=open(S_+'/export.py').read().split("if W=='hull':")[0]
src=src.replace("H=os.path.dirname(os.path.abspath(__file__)); W=","H=S_; W=",1).replace("TEX=dict(hull='ShipHull',house='ShipHouse',top='ShipTop',hangar='ShipHangar',arms='ShipArms',iva='ShipHouse')[W]","TEX=dict(hull='CarHull',deck='CarDeck',island='CarIsland',iva='CarIsland',arms='CarArms',gear='CarGear')[W]").replace("HS=H","HS=H",1)
src=src.replace("bpy.ops.wm.open_mainfile(filepath=f\"{H}/{'house' if W=='iva' else W}.blend\"); COL=json.load(open(f\"{H}/col_{'house' if W=='iva' else W}.json\"))","B_='island' if W=='iva' else W; bpy.ops.wm.open_mainfile(filepath=f'{HM_}/{os.environ.get(chr(80)+chr(86)) or str()}{B_}.blend'); COL=json.load(open(f'{HM_}/col_{B_}.json'))")
exec(src); from plan import *
if os.environ.get('PV'):
    for q in bpy.data.meshes: b_=bmesh.new(); b_.from_mesh(q); bmesh.ops.triangulate(b_,faces=b_.faces); b_.to_mesh(q); q.uv_layers or q.uv_layers.new(name='UVMap')
P_=lambda n:PART(ORG[n]); ID=lambda v:(v[0],v[1],-v[2]); I4=(0,0,0,1); rz=lambda d:(0,0,math.sin(math.radians(-d)/2)*-1*-1,math.cos(math.radians(d)/2))
def mv(m,g,name,pos,rot=I4,cg=None,close=True):
    "moving piece g under its own node, with its colliders"
    m.node(name,pos,rot); m.n+=m.mesh(M(g),ID); cg and cols(m,[cg],ID); close and m.end()
if W=='hull':
    for n in NAMES:
        f=P_(n); m=begin('CarHull'+n); door={'Aft':1,'Mid':2}.get(n)
        if door:
            x0,x1,y0,y1=LIFT[door]; w=(y1-y0)/2; pos={q:f((12.3,(y0+w/2) if q=='A' else (y1-w/2),F)) for q in'AB'}; K=[(i/12,(lambda u:u*u*(3-2*u))(i/12)) for i in range(13)]
            clip(m,'CarDoor'+n,[(f'hdoor{q}',f'm_LocalPosition.{"xyz"[a]}',[(6*t,pos[q][a]+(v*(w-.3)*(-1 if q=='A' else 1) if a==1 else 0)) for t,v in K]) for q in'AB' for a in range(3)])
        add(m,n,f); cols(m,[n],f)
        if door:
            for q in'AB': m.node('hdoor'+q,pos[q]); m.n+=m.mesh(M(f'hdoor{door}{q}'),ID); m.boxc('col_door',(0,0,3.0),(.2,w,5.98),ID); m.end()
        if n in('Fwd','Mid','Aft'):
            for i,(x,y) in enumerate((x,ORG[n][1]+d) for d in(-12,12) for x in(-5.5,5.5)): m.light(f'hangarLight{i}',f((x,y,ZT-.6)),I4,.9,17,(1,.96,.88,1),0)
        if n=='Stern':
            for k,g in enumerate(('propR','propL','propR2','propL2')): mv(m,f'prop{k+1}',g,f(PROP[k]))
            for k,g in enumerate(('rudder','rudder2')): mv(m,f'rudder{k+1}',g,f(RUD[k]))
        out(m,'CarHull'+n)
def piece(g,name,y0,y1):
    "the part of mesh g between two stations, as its own object; texture coordinates stay"
    bm=bmesh.new(); bm.from_mesh(M(g))
    for y,q in((y0,-1),(y1,1)):
        if abs(y)<109: bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=(0,y,0),plane_no=(0,q,0),clear_outer=True,dist=1e-5)
    bmesh.ops.triangulate(bm,faces=bm.faces); bmesh.ops.dissolve_degenerate(bm,edges=bm.edges,dist=1e-5); bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>3]); me=bpy.data.meshes.new(name); bm.to_mesh(me); n=len(bm.faces); bm.free(); bpy.data.objects.new(name,me); return n
def cutpts(p,y0,y1):
    "a convex block between two stations, or nothing"
    if min(q[1] for q in p)>=y0-1e-4 and max(q[1] for q in p)<=y1+1e-4: return p
    if max(q[1] for q in p)<=y0+.02 or min(q[1] for q in p)>=y1-.02: return None
    bm=bmesh.new(); [bm.verts.new(q) for q in {tuple(q) for q in p}]; bmesh.ops.convex_hull(bm,input=bm.verts)
    for y,q in((y0,-1),(y1,1)): bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=(0,y,0),plane_no=(0,q,0),clear_outer=True,dist=1e-5)
    r=[tuple(v.co) for v in bm.verts if v.link_faces]; bm.free(); return r if len(r)>3 else None
if W=='deck':
    f=P_('Deck'); 
    for i,n in enumerate(NAMES):
        y1,y0=CUT[i],CUT[i+1]; m=begin('CarDeck'+n)
        for g in('Deck','Under','Skirt'):
            if piece(g,g+n,y0-(5 if n=='Stern' else 0),y1+(5 if n=='Bow' else 0)): add(m,g+n,f)
        for c,p,_ in COL['Deck']:
            q=cutpts(p,y0 if n!='Stern' else -999,y1 if n!='Bow' else 999); q and cvx(m,'col_'+c,q,f,0,0)
        for k,l in enumerate(LIFT):
            if sect((l[2]+l[3])/2)==n: mv(m,f'lift{k+1}',f'lift{k+1}',f(((l[0]+l[1])/2,(l[2]+l[3])/2,FD)),cg=f'lift{k+1}')
        for k,((x0,ya),(x1,yb)) in enumerate(CAT):
            a=math.atan2(-(x1-x0),yb-ya); q=(0,0,math.sin(a/2),math.cos(a/2)); d=(x0+math.sin(a)*JBD,ya-math.cos(a)*JBD,FD+.012)
            if sect(ya)==n: mv(m,'shuttle',f'shuttle{k+1}',f((x0,ya,FD)),q)
            if sect(d[1])==n: mv(m,'jbd',f'jbd{k+1}',f(d),q,'jbd')
        for i_,y in enumerate(WIRE):
            if sect(y)==n: [mv(m,'wire',f'wire{s}{i_+1}',f((AX(y)+q*WW,y,FD+.08))) for s,q in(('L',-1),('R',1))]
        if sect(BALL[1])==n: mv(m,'ball','ball',f(BALL))
        out(m,'CarDeck'+n)
if W=='arms':
    for t,ks in zip('AB',CIDX):
        m=begin('CarVLS'+t); add(m,'VLS',ID); cols(m,['VLS'],ID); k=0
        for y,s in((-.62,1),(.62,-1)):
            for x in(-1.17,-.39,.39,1.17): m.node(f'lid{ks[k]}',ID((x,y-s*.36,.34))); k+=1; m.n+=m.mesh(M('lid'),lambda v,s=s:ID((s*v[0],s*v[1],v[2]))); m.end()
        out(m,'CarVLS'+t)
    for t in(1,2,3):
        m=begin(f'CarCIWS{t}'); H60=[(i/12*.1,math.radians(60*i/12)/2) for i in range(13)]; clip(m,f'CarSpin{t}',[(f'gunYaw{t}/gunPitch{t}/gunSpin{t}','m_LocalRotation.'+c,[(q,math.sin(h) if c=='z' else math.cos(h) if c=='w' else 0.) for q,h in H60]) for c in'xyzw'])
        add(m,'CWbase',UP); cols(m,['CWbase'],UP); m.node(f'gunYaw{t}',UP((0,0,.95))); m.n+=m.mesh(M('CWyaw'),UP); m.node(f'gunPitch{t}',UP((0,0,CWZ-.95))); m.n+=m.mesh(M('CWpitch'),UP); cols(m,['CWpitch'],UP)
        m.node(f'gunSpin{t}'); m.n+=m.mesh(M('CWspin'),UP); m.end(); m.node(f'gunFire{t}',UP((0,2.42,0))); m.end(); m.end(); m.end(); out(m,f'CarCIWS{t}')
    m=begin('CarCrew'); hip=UP((0,0,.26)); m.node('body',hip); m.n+=m.mesh(M('cBody'),UP); m.node('vest'); m.n+=m.mesh(M('cVest'),UP); m.end()
    for q,s in(('L',-1),('R',1)): m.node('arm'+q,UP((s*.165,0,.235))); m.n+=m.mesh(M('cArm'),UP); m.end()
    m.end()
    for q,s in(('L',-1),('R',1)): m.node('leg'+q,UP((s*.065,0,.26))); m.n+=m.mesh(M('cLeg'),UP); m.end()
    out(m,'CarCrew')
if W=='island':
    f=P_('Island'); m=begin('CarIsland'); add(m,'Island',f); add(m,'IslandGlass',f,1); cols(m,['Island'],f)
    for i,p in enumerate((x,y,z-.5) for z in(L2,L3,L4) for x,y in((18.8,-25),(18.8,-35))): m.light(f'roomLight{i}',f(p),I4,.6,8,(1,.95,.86,1),0)
    for n,p,d in(('airlockDeck',(14.95,-23.7,L1+.6),(-1,0,0)),('airlockAft',(21.6,-40.55,L1+.6),(0,-1,0))): m.caps(n,f(p),look(tuple(-a for a in ID(d)),(0,0,-1)),.30,.8,'Airlock')
    r=math.sqrt(.5); m.node('radarBase',f(RAD),(-r,0,0,r)); m.node('radarSpin'); m.n+=m.mesh(M('radar'),lambda v:UP((v[0]*.66,v[1],v[2]))); m.end(); m.end(); out(m,'CarIsland',True)
if W=='iva':
    o=(0,0,FD); f=lambda v:(-(v[0]-o[0]),v[2]-o[2],-(v[1]-o[1])); m=begin('CarIslandIVA',20); m.node('Island',layer=20); m.n+=m.mesh(M('Island'),f); m.end()
    for n,p,_ in COL['Island']:
        if n!='rail': cvx(m,'c_'+n,p,f,16,0)
    for n,_,p,yaw in SEATS: a=math.radians(yaw); m.node(n,f(p),look(tuple(p_-q for p_,q in zip(f((-math.sin(a),math.cos(a),0)),f((0,0,0)))),(0,1,0)),layer=16); m.end()
    for i,p in enumerate((x,y,z-.5) for z in(L2,L3,L4) for x,y in((18.8,-25),(18.8,-35))): m.light(f'cabinLight{i}',f(p),I4,.65,8,(1,.95,.86,1),0)
    sh=bmesh.new(); sh.from_mesh(M('Island')); bmesh.ops.triangulate(sh,faces=sh.faces); bmesh.ops.remove_doubles(sh,verts=sh.verts,dist=.001); sh.verts.index_update(); print('shell',len(sh.verts)); col(m,'shellCollider',sh,f,0,16); out(m,'CarIslandIVA')
if W=='gear':
    G_=json.load(open(HM_+'/gear.json'))
    for c,n in(('Tug','CarTug'),('Fire','CarFire'),('Crane','CarCrane'),('Cart','CarTrolley'),('Power','CarPower')):
        m=begin(n); add(m,c,UP)
        for i,(x,y,z,r) in enumerate(G_[c]['wheels']): p=(x,y,z); m.node(f'wheel{i+1}',UP(p)); m.n+=m.mesh(M(f'{c}_w{i+1}'),lambda v,p=p:UP(tuple(a-b for a,b in zip(v,p)))); m.end()
        for i,p in enumerate(G_[c].get('guns',())): m.node(f'nozzle{i+1}',UP(p)); m.n+=m.mesh(M(f'Fire_g{i+1}'),lambda v,p=p:UP(tuple(a-b for a,b in zip(v,p)))); m.end()
        if c=='Crane':
            t=(.25,6.92,6.68); q=lambda v:UP(tuple(a-b for a,b in zip(v,t))); m.node('boom',UP(t)); m.node('cable'); m.n+=m.mesh(M('Crane_cable'),q); m.end(); m.node('hook'); m.n+=m.mesh(M('Crane_hook'),q); m.end(); m.end()
        out(m,n)
    for n in NAMES:
        L=[e for e in EDGES if sect(e[1])==n]
        if not L: continue
        m=begin('CarEdge'+n)
        for s_,y,w in L:
            e=eR if s_>0 else eL; x=max(e(y-2.8),e(y),e(y+2.8)) if s_>0 else min(e(y-2.8),e(y),e(y+2.8)); a=math.atan2(e(y+3)-e(y-3),6); ca,sa=math.cos(a),math.sin(a)
            f=lambda v,s_=s_,y=y,x=x,ca=ca,sa=sa:(lambda X,Y:(x-.02*s_+X*ca+Y*sa,y+Y*ca-X*sa,-v[2]))(s_*v[0],s_*v[1])
            add(m,'Edge',f); w and add(m,'Edge_whip',f)
        out(m,'CarEdge'+n)
