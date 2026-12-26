"""Writes the ship's .mu files. args: outdir hull|house|top|hangar|arms|iva"""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); W=sys.argv[sys.argv.index('--')+2]; HS=H
src=open(H+'/../airlifter/export.py').read().split("if W=='hold':")[0]
src=src.replace("'iva':'LiftDeck'}[W]","'iva':'LiftDeck'}.get(W,'')").replace("from shape import *;","").replace("if W!='iva': bpy.ops.wm.open_mainfile(filepath=f'{H}/{W}.blend')","")
__file__=os.path.join(H,'..','airlifter','export.py'); exec(src); H=HS; sys.path[:0]=[H]; from plan import *
TEX=dict(hull='ShipHull',house='ShipHouse',top='ShipTop',hangar='ShipHangar',arms='ShipArms',iva='ShipHouse')[W]; f3=None
bpy.ops.wm.open_mainfile(filepath=f"{H}/{'house' if W=='iva' else W}.blend"); COL=json.load(open(f"{H}/col_{'house' if W=='iva' else W}.json"))
def cols(m,gs,f,layer=0):
    for g in gs:
        for n,p,_ in COL.get(g,[]):
            if n=='rail' and layer: continue
            cvx(m,'col_'+n,p,f,layer,0)
def mats(m,glass=False):
    """0 painted metal with its own glow, 1 window glass."""
    m.I(10,2 if glass else 1); m.S(TEX+'0'); m.S('KSP/Emissive/Bumped Specular'); m.I(7); m.S('_MainTex'); m.I(4,0); m.F(1,1,0,0); m.S('_BumpMap'); m.I(4,1); m.F(1,1,0,0); m.S('_Color'); m.I(0); m.F(1,1,1,1); m.S('_SpecColor'); m.I(0); m.F(.4,.4,.41,1); m.S('_Shininess'); m.I(3); m.F(.25); m.S('_Emissive'); m.I(4,2); m.F(1,1,0,0); m.S('_EmissiveColor'); m.I(0); m.F(1,1,1,1); SH=None
    if glass: m.S(TEX+'Glass'); m.S('KSP/Alpha/Translucent Specular'); m.I(4); m.S('_MainTex'); m.I(4,0); m.F(1,1,0,0); m.S('_Color'); m.I(0); m.F(.55,.75,.85,.42); m.S('_SpecColor'); m.I(0); m.F(.6,.65,.7,1); m.S('_Shininess'); m.I(3); m.F(.4)
    m.I(12,3); [(m.S(TEX+e+'.png'),m.I(k)) for e,k in(('',0),('_NRM',1),('_GLOW',0))]
_m=m if 'm' in globals() else None
def out(m,name,glass=False): mats(m,glass); m.save(name)
P_=lambda n:PART(ORG[n]); ID=lambda v:(v[0],v[1],-v[2])
if W=='hull':
    for n in NAMES:
        f=P_(n); m=begin('Ship'+n); add(m,n,f); cols(m,[n],f)
        if n=='Stern':
            for g,x in(('propR',2.35),('propL',-2.35)): m.node(g,f((x,-37.7,-2.6))); m.n+=m.mesh(M(g),ID); m.end()
            m.node('rudder',f((0,-40,0))); m.n+=m.mesh(M('rudder'),ID); m.end()
        out(m,'Ship'+n)
    f=lambda v:(v[0],v[1],-v[2]); m=begin('ShipDome'); add(m,'Dome',f); cols(m,['Dome'],f); m.node('shaft'); m.end(); out(m,'ShipDome')
if W=='house':
    f=P_('House'); m=begin('ShipHouse'); add(m,'House',f); add(m,'Bridge',f); add(m,'HouseGlass',f,1); add(m,'BridgeGlass',f,1); cols(m,['House','Bridge'],f)
    for i,p in enumerate(((0,4.8,D1-.5),(-2.6,4.8,D1-.5),(0,-6.6,D1-.5),(0,4.0,D2-.4),(0,-1.6,D2-.4))): m.light('holdLight%d'%i,f(p),(0,0,0,1),.62,6.5,(1,.95,.86,1),0)
    # ways out: both bridge wings, and the two doors onto the after deck
    for n,p,d in(('airlockWingR',(4.35,.2,D1+.85),(1,0,0)),('airlockWingL',(-4.35,.2,D1+.85),(-1,0,0)),('airlockAftR',(3.86,-9.75,4.62),(0,-1,0)),('airlockAftL',(-3.86,-9.75,4.62),(0,-1,0))): m.caps(n,f(p),look(tuple(-a for a in ID(d)),(0,0,-1)),.30,.8,'Airlock')
    out(m,'ShipHouse',True)
if W=='top':
    f=P_('Mast'); m=begin('ShipMast'); add(m,'Mast',f); cols(m,['Mast'],f)
    # spun by BDArmory about its own y axis, so that axis has to point up the ship
    r=math.sqrt(.5); m.node('radarBase',f((0,1.15,15.57)),(-r,0,0,r)); m.node('radarSpin'); m.n+=m.mesh(M('radar'),UP); m.end(); m.end(); out(m,'ShipMast')
    f=P_('Stack'); m=begin('ShipStack'); add(m,'Stack',f); cols(m,['Stack'],f); [(m.node('smoke%d'%i,f((s*.85,-6.0,10.2)),look((0,0,-1),(0,1,0))),m.end()) for i,s in enumerate((1,-1))]; out(m,'ShipStack')
if W=='hangar':
    f=P_('Hangar'); m=begin('ShipHangar'); top=(0,-25.47,6.82); K=[(i/12,1-.94*(lambda u:u*u*(3-2*u))(i/12)) for i in range(13)]; clip(m,'HangarDoor',[('door','m_LocalScale.z',[(3*t,v) for t,v in K])])
    add(m,'Hangar',f); cols(m,['Hangar'],f); m.node('door',f(top)); m.n+=m.mesh(M('hdoor'),lambda v:(v[0],v[1],-(v[2]-2.92))); m.boxc('col_door',(0,0,1.46),(4.96,.10,2.92),lambda v:(v[0],v[1],-(v[2]-2.92))); m.end()
    for i,p in enumerate(((0,-17,7.2),(0,-22.5,7.2))): m.light('holdLight%d'%i,f(p),(0,0,0,1),.75,9,(1,.96,.88,1),0)
    out(m,'ShipHangar')
if W=='arms':
    PP=.78; XS=(-1.5*PP,-.5*PP,.5*PP,1.5*PP); f=ID; m=begin('ShipVLS'); add(m,'VLS',f); cols(m,['VLS'],f); k=0
    for y,s in((-.62,1),(.62,-1)):
        for x in XS: k+=1; m.node(f'lid{k}',f((x,y-s*.36,.34))); m.n+=m.mesh(M('lid'),lambda v,s=s:ID((s*v[0],s*v[1],v[2]))); m.end()
    out(m,'ShipVLS')
    r=math.sqrt(.5); ex=(-r,0,0,r)
    m=begin('ShipSAM'); add(m,'SAM',UP); cvx(m,'col',[(a*math.cos(t),y,a*math.sin(t)) for y,a in((-2.04,.15),(1.1,.135),(2.04,.02)) for t in[i*math.pi/4 for i in range(8)]],UP,0,0); m.node('exhaustTransform',(0,0,-2.06),ex); m.end(); out(m,'ShipSAM')
    m=begin('ShipCruise'); W_=[(i/10,(1-(lambda u:u*u*(3-2*u))(i/10))*math.radians(76)) for i in range(11)]
    clip(m,'ShipCruiseDeploy',[(f'rotationTransform/{g}',p,[(.6*t,fn(sg*a/2)) for t,a in W_]) for g,sg in(('wingR',1),('wingL',-1)) for p,fn in(('m_LocalRotation.y',math.sin),('m_LocalRotation.w',math.cos))])
    m.node('rotationTransform'); add(m,'Cruise',UP); [(m.node(g,(s*.05,.262,.15)),setattr(m,'n',m.n+m.mesh(M(g),UP)),m.end()) for g,s in(('wingR',1),('wingL',-1))]; m.node('boosterMesh',(0,0,-2.0)); m.n+=m.mesh(M('Booster'),UP); m.end(); cvx(m,'col',[(a*math.cos(t),y,a*math.sin(t)) for y,a in((-2.84,.15),(-2.0,.24),(1.4,.25),(2.1,.03)) for t in[i*math.pi/4 for i in range(8)]],UP,0,0)
    m.node('exhaustTransform',(0,0,-2.05),ex); m.end(); m.node('boostTransform',(0,0,-2.86),ex); m.end(); m.end(); out(m,'ShipCruise')
    m=begin('ShipGun'); add(m,'gbase',UP); cols(m,['gbase'],UP); m.node('aimRotate'); add(m,'gturret',UP); cols(m,['gturret'],UP); m.node('aimPitch',UP((0,.55,1.0))); m.node('barrel'); m.n+=m.mesh(M('gbarrel'),UP); m.end(); m.node('fireTransform',(0,0,5.5)); m.end(); m.end(); m.end(); out(m,'ShipGun')
    f=ID; m=begin('ShipTubes'); add(m,'Tubes',f); cols(m,['Tubes'],f); out(m,'ShipTubes')
    m=begin('ShipArray'); add(m,'Winch',f); cols(m,['Winch'],f); m.node('cable',f((0,-.12,.62))); m.n+=m.mesh(M('cable'),ID); m.end(); m.node('fish',f((0,-1,.62))); m.n+=m.mesh(M('fish'),ID); m.end(); out(m,'ShipArray')
if W=='iva':
    o=ORG['House']; f=lambda v:(-(v[0]-o[0]),v[2]-o[2],-(v[1]-o[1])); m=begin('ShipHouseIVA',20); bm=bmesh.new()
    for g in('House','Bridge'): m.node(g,layer=20); m.n+=m.mesh(M(g),f); m.end()
    for g in('House','Bridge'):
        for n,p,_ in COL[g]:
            if n!='rail': cvx(m,'c_'+n,p,f,16,0)
    for n,p,yaw in SEATS: a=math.radians(yaw); m.node(n,f(p),look(tuple(p_-q for p_,q in zip(f((-math.sin(a),math.cos(a),0)),f((0,0,0)))),(0,1,0)),layer=16); m.end()
    for i,p in enumerate(((0,4.8,D1-.5),(0,-6.6,D1-.5),(0,4.4,D2-.4),(0,-1.4,D2-.4))): m.light('cabinLight%d'%i,f(p),(0,0,0,1),.7,6.5,(1,.95,.86,1),0)
    # FreeIva wants one shell: the inside of both decks
    bpy.ops.object.select_all(action='DESELECT'); sh=bmesh.new(); [sh.from_mesh(M(g)) for g in('House','Bridge')]; bmesh.ops.triangulate(sh,faces=sh.faces); bmesh.ops.remove_doubles(sh,verts=sh.verts,dist=.001); sh.verts.index_update(); print('shell',len(sh.verts)); col(m,'shellCollider',sh,f,0,16)
    out(m,'ShipHouseIVA')
