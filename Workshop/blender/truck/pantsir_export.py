import sys,os; H=os.path.dirname(os.path.abspath(__file__)); src=open(H+'/export.py').read(); src=src[:src.index('# ---------------- truck body')].replace("H+'/cabin.json'","H+'/crew.json'").replace("tx=='Cabin'","tx=='Crew'"); exec(src)
D=json.load(open(H+'/pantsir.json')); T=json.load(open(H+'/turret.json')); J=cab; WHAT=sys.argv[sys.argv.index('--')+2]
if WHAT=='hull':
    bpy.ops.wm.open_mainfile(filepath=H+'/pantsir.blend'); f=PART((0,0,1.1)); m=begin('Pantsir')
    # jacks: stowed at rest, down at the end of the clip
    m.I(2,1); m.S('Jacks'); m.F(*[0]*6); m.I(0,1); m.S('legs'); m.S('m_LocalPosition.z'); m.I(0,8,8,13)
    for i in range(13): u=i/12; k=.42*6*u*(1-u)/1.6; m.F(1.6*u,-.42+.42*u*u*(3-2*u),k,k); m.I(0)
    m.S('Jacks'); m.B(0)
    for g,i in(('Cab',0),('LampF',1),('LampR',2)): m.node(g); m.n+=m.mesh(M(g),f,i); m.end()
    m.node('legs',(0,0,-.42)); m.n+=m.mesh(M('legs'),f); m.end()
    hull(m,'col_cab',['Cab'],f,lambda c:c.y>-1.96 and 1.11<c.z<2.93 and abs(c.x)<.985 and c.y<2.08)
    m.boxc('col_front',(0,2.05,.84),(1.9,.24,.40),f); m.boxc('col_frame',(0,-1.2,.89),(.76,6.1,.19),f); m.boxc('col_engine',(0,1.2,.92),(.9,1.45,.40),f); m.boxc('col_deck',(0,-3.12,1.20),(1.92,2.34,.10),f)
    for s in(1,-1): m.boxc('col_box',(s*.76,-.78,.78),(.42,1.05,.44),f); m.boxc('col_step',(s*.93,.90,.74),(.16,.36,.27),f)
    for s,n in((-1,'Left'),(1,'Right')):
        q=look((-s,0,0),(0,0,-1)); m.caps('airlock'+n,f((s*1.36,1.12,1.62)),q,.30,.76,'Airlock'); m.caps('ladder'+n,f((s*1.16,.90,1.15)),q,.25,1.9,'Ladder')
    q=look((1,0,0),(0,0,-1)); m.caps('airlockCrew',f((-1.40,-1.46,1.62)),q,.30,.76,'Airlock'); m.caps('ladderCrew',f((-1.18,-1.46,1.15)),q,.25,1.9,'Ladder')
    for s in(1,-1): m.light('headlight',f((s*.71,2.2,1.36)),look((0,1,.07),(0,0,-1)),1.6,60,(1,.95,.82,1),62)
    m.light('cabGlow',f((0,1.75,3.03)),look((0,1,0),(0,0,-1)),.5,4,(1,.8,.5,1),0); m.mats('Pantsir',2); m.save('Pantsir')
if WHAT=='turret':
    bpy.ops.wm.open_mainfile(filepath=H+'/turret.blend'); AX=T['AX']; m=begin('PantsirTurret')
    m.node('base'); m.n+=m.mesh(M('base'),UP); m.end()
    m.node('turretBase'); m.node('yawTransform'); m.node('body'); m.n+=m.mesh(M('body'),UP); m.end()
    m.boxc('col_body',(0,-.10,.90),(1.30,1.24,1.44),UP); m.boxc('col_mast',(0,-.44,2.1),(.18,.18,.9),UP)
    P=(0,-.44,2.5); m.node('scanRotation',UP(P)); m.node('radar'); m.n+=m.mesh(M('radar'),lambda v:UP((v[0]-P[0],v[1]-P[1],v[2]-P[2]))); m.end(); m.end()
    e=lambda v:UP((v[0],v[1],v[2]-AX)); m.node('pitchTransform',UP((0,0,AX))); m.node('guns'); m.n+=m.mesh(M('guns'),e); m.end()
    for s in(1,-1):
        m.boxc('col_gun',(s*.545,-.12,AX),(.15,.86,.26),e)
        m.boxc('col_side',(s*1.085,.35,AX),(.03,2.4,.66),e)
        for z in(-.06,.06): m.node('fireTransform',e((s*.545,1.94,AX+z))); m.end()
        m.node('shellEject',e((s*.60,-.2,AX-.14)),look((s,-.4,0),(0,0,1))); m.end()
    m.end(); m.end(); m.end(); m.mats('Turret',0); m.save('PantsirTurret')
    m=begin('PantsirMissile'); m.node('missile'); m.n+=m.mesh(M('missile'),UP); m.end(); m.boxc('col',(0,0,0),(.08,2.36,.08),UP)
    r=math.sqrt(.5); m.node('exhaustTransform',(0,0,-1.2),(-r,0,0,r)); m.end(); m.mats('Turret',0); m.save('PantsirMissile')
if WHAT=='iva':
    i=src_all=open(H+'/export.py').read(); a=i.index("bpy.ops.wm.open_mainfile(filepath=H+'/cabin.blend')"); b=i.index("import bmesh\nbm=bmesh.new()"); exec(i[a:b].replace('cabin.blend','crew.blend').replace('TruckIVA','PantsirIVA'))
    import bmesh
    bm=bmesh.new(); pr=[(-1.85,1.0),(1.92,1.0),(1.92,1.55),(1.76,2.2),(1.60,2.6),(-1.85,2.6)]; a=[bm.verts.new((-.9,*p)) for p in pr]; b=[bm.verts.new((.9,*p)) for p in pr]; bm.faces.new(a); bm.faces.new(b)
    for i in range(6): j=(i+1)%6; bm.faces.new([a[i],a[j],b[j],b[i]])
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bmesh.ops.reverse_faces(bm,faces=bm.faces); bmesh.ops.triangulate(bm,faces=bm.faces); bm.verts.index_update(); col(m,'shellCollider',bm,f,0,16)
    C=[('c_dash',(0,1.75,1.30),(1.8,.34,.58)),('c_console',(.05,1.60,1.30),(.44,.36,.6)),('c_lockers',(0,1.56,2.45),(1.8,.30,.30)),('c_rack',(-.84,-.40,1.52),(.13,1.10,1.0)),('c_rackTop',(-.84,-.40,2.38),(.12,1.10,.26)),('c_back',(.35,-1.79,1.55),(1.0,.12,1.0))]
    for x in(-.55,.55): C+=[('c_seat',(x,.98,1.14),(.42,.36,.27)),('c_seatBack',(x,.80,1.5),(.40,.10,.55))]
    for yc in J['ST']: C+=[('c_desk',(.74,yc,1.38),(.38,.74,.76)),('c_shelf',(.76,yc,2.38),(.28,.74,.26)),('c_opSeat',(.21,yc,1.14),(.36,.38,.27)),('c_opBack',(.02,yc,1.5),(.10,.38,.55))]
    for n,c,s in C: m.boxc(n,c,s,f,16)
    for n,x in(('SeatL',-.55),('SeatR',.55)): m.node(n,f((x,.99,1.19)),look((0,0,-1),(0,1,0)),layer=16); m.end()
    for n,yc in zip(('SeatRadar','SeatGun'),J['ST']): m.node(n,f((.21,yc,1.19)),look((-1,0,0),(0,1,0)),layer=16); m.end()
    for y,i in((1.35,.45),(.45,.7),(-.55,.7),(-1.4,.6)): m.light('cabinLight',f((-.1,y,2.42)),(0,0,0,1),i,2.8,(1,.94,.82,1),0)
    m.mats('Crew',0); m.save('PantsirIVA')
