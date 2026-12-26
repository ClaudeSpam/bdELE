import sys,os; H=os.path.dirname(os.path.abspath(__file__)); T=H+'/../truck'; sys.path[:0]=[H,H+'/..']
import dims
src=open(T+'/export.py').read(); src=src[:src.index('# ---------------- truck body')].replace("H=os.path.dirname(os.path.abspath(__file__));",f"H=r'{T}';"); exec(src)
L=os.path.dirname(os.path.abspath(__file__)); I=(0,0,0,1)
for k,tx,out in(('crane','Crane','CraneTruck'),('lift','Lift','LoaderTruck')):
    D=getattr(dims,k); bpy.ops.wm.open_mainfile(filepath=f'{L}/{k}.blend'); f=PART(D.O); m=begin(out)
    if k=='crane':
        m.I(2,1); m.S('CraneJacks'); m.F(*[0]*6); m.I(0,1); m.S('legs'); m.S('m_LocalPosition.z'); m.I(0,8,8,13)
        for i in range(13): u=i/12; q=.42*6*u*(1-u)/1.6; m.F(1.6*u,-.42+.42*u*u*(3-2*u),q,q); m.I(0)
        m.S('CraneJacks'); m.B(0)
    for g,i in(('Cab',0),('LampF',1),('LampR',2)): m.node(g); m.n+=m.mesh(M(g),f,i); m.end()
    if k=='crane':
        m.node('legs',(0,0,-.42)); m.n+=m.mesh(M('legs'),f); m.end()
        hull(m,'col_cab',['Cab'],f,lambda c:c.y>-.105 and 1.11<c.z<2.93 and abs(c.x)<.985 and c.y<2.08)
        m.boxc('col_front',(0,2.05,.84),(1.9,.24,.40),f); m.boxc('col_frame',(0,-2.7,.89),(.76,9.2,.19),f); m.boxc('col_engine',(0,1.2,.92),(.9,1.45,.40),f); m.boxc('col_deck',(0,(-1.35+D.YE)/2,1.20),(1.96,-1.35-D.YE,.07),f); m.boxc('col_mast',(0,-.8,2.1),(.6,.5,1.8),f); m.boxc('col_spine',(0,-3.9,1.8),(.12,4.0,1.1),f)
        a0,l0,hx=1.62,1.15,1.36; lampy,lampz,lampx=2.2,1.36,.71
    else:
        m.boxc('col_cab',(0,1.68,1.10),(1.92,1.52,1.10),f); m.boxc('col_frame',(0,-.5,.62),(.80,5.4,.16),f); m.boxc('col_deck',(0,(.85+D.YE)/2,.755),(1.96,.85-D.YE,.07),f); [m.boxc('col_box',(s*.80,-.32,.52),(.34,1.45,.34),f) for s in(1,-1)]; [m.boxc('col_post',(s*.985,y,1.52),(.09,.12,1.46),f) for s in(1,-1) for y in(-.62,-2.30)]; m.boxc('col_mast',(0,D.P[1],1.1),(.4,.4,.5),f)
        lampy,lampz,lampx=2.6,.88,.70
    for s,n in((-1,'Left'),(1,'Right')):
        q=look((-s,0,0),(0,0,-1)); az=1.62 if k=='crane' else 1.12
        m.caps('airlock'+n,f((s*1.36,1.12 if k=='crane' else 1.5,az)),q,.30,.76,'Airlock'); m.caps('ladder'+n,f((s*1.16,.90 if k=='crane' else 1.45,1.15 if k=='crane' else .8)),q,.25,1.9 if k=='crane' else 1.2,'Ladder')
    for s in(1,-1): m.light('headlight',f((s*lampx,lampy,lampz)),look((0,1,.07),(0,0,-1)),1.6,60,(1,.95,.82,1),62)
    # boom: turntable > elevation > two telescoping sections > spreader bar or cradle
    P=D.P; e=lambda v:(v[0]-P[0],v[2]-P[2],v[1]-P[1]); g=lambda v:(v[0],v[2],v[1])
    m.node('boomBase',f(P),look((0,1,0),(0,0,-1))); m.node('boomYaw'); m.node('turnMesh'); m.n+=m.mesh(M('turn'),e); m.end(); m.node('boomPitch')
    m.node('boomMesh'); m.n+=m.mesh(M('boom'),e); m.end(); m.node('boomExt1'); m.node('ext1Mesh'); m.n+=m.mesh(M('ext1'),e); m.end(); m.node('boomExt2'); m.node('ext2Mesh'); m.n+=m.mesh(M('ext2'),e); m.end()
    m.node('boomHead',(0,-.33,D.L0-.85) if k=='crane' else (0,0,D.L0)); m.n+=m.mesh(M('head'),g); m.end()
    for _ in range(5): m.end()
    m.mats(tx,2); m.save(out)
