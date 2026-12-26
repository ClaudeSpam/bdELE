import sys,os; H=os.path.dirname(os.path.abspath(__file__)); TR=H+'/../truck'; TK=H+'/../tank'; sys.path[:0]=[H,H+'/..',TR]
src=open(TR+'/export.py').read(); src=src[:src.index('# ---------------- truck body')].replace("dim=json.load(open(H+'/dims.json')); cab=json.load(open(H+'/cabin.json'))","").replace("sys.path.insert(0,H+'/..'); ","").replace("tx=='Cabin'","tx=='HeliCab'"); exec(src); from shape import *
s_=open(TK+'/export.py').read(); exec(s_[s_.index('WHAT='):s_.index("if WHAT=='hull'")])      # rel, frame, put, trig, capx, convex, mir
a_=s_.index('    def controls(J'); b_=s_.index('    controls(J)\n'); CTL=__import__('textwrap').dedent(s_[a_:b_])
HX,HZ=json.load(open(H+'/hinge.json'))
def mirrored(n):
    me=M(n).copy(); me.transform(Matrix.Diagonal((-1,1,1,1))); me.flip_normals(); return me
def mats(m,tx,lamps=0,glass=False):
    """0 painted skin with its own small glows, then lamps that switch, then window glass."""
    n=1+lamps+glass; m.I(10,n)
    for i in range(1+lamps):
        m.S(f'{tx}{i}'); m.S('KSP/Emissive/Bumped Specular'); m.I(7); m.S('_MainTex'); m.I(4,0); m.F(1,1,0,0); m.S('_BumpMap'); m.I(4,1); m.F(1,1,0,0); m.S('_Color'); m.I(0); m.F(1,1,1,1); m.S('_SpecColor'); m.I(0); m.F(.4,.4,.41,1); m.S('_Shininess'); m.I(3); m.F(.25); m.S('_Emissive'); m.I(4,2); m.F(1,1,0,0); m.S('_EmissiveColor'); m.I(0); m.F(*((0,0,0,1) if i else (1,1,1,1)))
    if glass: m.S(tx+'Glass'); m.S('KSP/Alpha/Translucent Specular'); m.I(4); m.S('_MainTex'); m.I(4,0); m.F(1,1,0,0); m.S('_Color'); m.I(0); m.F(.34,.33,.32,.62); m.S('_SpecColor'); m.I(0); m.F(.8,.8,.8,1); m.S('_Shininess'); m.I(3); m.F(.75)
    m.I(12,3); [(m.S(tx+e+'.png'),m.I(k)) for e,k in(('',0),('_NRM',1),('_GLOW',0))]
def rot(m,name,p,q): m.node(name,p,q)
def yq(d): a=math.radians(d)/2; return (0,math.sin(a),0,math.cos(a))
if WHAT=='body':
    op('body'); [setattr(o,'location',(0,0,0)) for o in bpy.data.objects]; f=PART((0,0,OZ)); m=begin('HeliBody'); GL=3
    for g,i in(('Body',0),('LampF',1),('LampR',2),('wellC',0)): m.node(g); m.n+=m.mesh(M(g),f,i); m.end()
    for g in 'GP':
        p=(.70,0,1.70); frame(m,'lid'+g,p,f)
        for n,i in(('can',0),('glass',GL)): m.node(n+g); m.n+=m.mesh(M(n+g),rel(p),i); m.end()
        m.end()
    for s,n in((1,'R'),(-1,'L')):
        put(m,'bay'+n,'bay'+n,(s*HX,0,HZ),f)
        frame(m,'leg'+n,(s*MG[0],MG[1],MG[2]),f); m.n+=m.mesh(M('leg') if s>0 else mirrored('leg'),UP); m.node('wheel'+n,(s*(MW[0]+.14-MG[0]),MG[3]-MG[2],MW[1]-MG[1])); m.n+=m.mesh(M('wheel') if s>0 else mirrored('wheel'),UP); m.end(); m.end()
    frame(m,'legT',TG[:3],f); m.n+=m.mesh(M('legT'),UP); m.node('wheelT',(0,TG[3]-TG[2],TW-TG[1])); m.n+=m.mesh(M('wheelT'),UP); m.end(); m.end()
    put(m,'fan','fan',(0,FY,FZ),f)
    frame(m,'sight',(0,SY,SZ),f); m.n+=m.mesh(M('sight'),UP); m.node('camTransform',(0,0,.34)); m.end(); m.end()
    frame(m,'gunBase',(0,GY,GZ),f); m.node('yawTransform',(0,0,0)); m.n+=m.mesh(M('gunyaw'),UP);      # BDArmory sets the turret's own rotation to zero, so the base carries it
    m.node('pitchTransform',(0,-GP,0)); m.n+=m.mesh(M('gunpit'),UP)
    m.node('barrels',(0,0,.36)); m.n+=m.mesh(M('barrels'),UP); m.end(); m.node('fireTransform',(0,0,1.50)); m.end(); m.node('shellEject',(.18,-.05,-.10),look((1,-.3,-.2),(0,1,0))); m.end(); m.end(); m.end(); m.end()
    def pts(ys,idx=(0,1,2,3,4)):
        o=[]
        for y in ys: v=next(q for q in ST if abs(q[0]-y)<1e-6)[1:]; o+=[(v[2*i],y,v[2*i+1]) for i in idx]
        return mir(o)
    convex(m,'col_mid',pts((-2.05,-1.30,.50,2.05)),f); convex(m,'col_nose',pts((2.05,3.00,3.95,4.65,5.12)),f); convex(m,'col_tail',pts((-2.05,-3.00,-4.30,-5.30)),f)
    convex(m,'col_eng',mir([(.95,y,z) for y in(.5,-1.7) for z in(1.95,2.4)]+[(.5,y,2.55) for y in(.3,-1.7)]+[(.4,y,2.0) for y in(.5,-1.7)]),f)
    convex(m,'col_fan',mir([(.17,FY+(FR+.14)*math.cos(a),FZ+(FR+.14)*math.sin(a)) for a in(math.pi*k/4 for k in range(8))]),f)
    q=look((0,-1,0),(0,0,-1))
    for g,p in(('P',P_P),('G',G_P)): trig(m,'airlock'+g,(-.95,p[1]-.10,p[2]+.60),(1.3,.95,1.1),f,q,'Airlock')
    for s,n in((-1,'Left'),(1,'Right')):
        for k,(y,x) in enumerate(((1.02,1.04),(2.58,.95))): m.caps(f'ladder{n}{k}',f((s*(x+.16),y,1.20)),look((-s,0,0),(0,0,-1)),.25,2.3,'Ladder')
    m.light('headlight',f((0,4.5,.72)),look((0,1,.28),(0,0,-1)),2.2,140,(1,.95,.82,1),48)
    for s in(1,-1): m.node('cmTransform',f((s*.60,-2.85,2.05)),look((s*.85,-.35,-.25),(0,1,0))); m.end()
    m.node('effectsTransform',f((0,-2.8,2.3))); m.end()
    mats(m,'HeliBody',2,True); m.save('HeliBody')
if WHAT=='rotor':
    op('rotor'); [setattr(o,'location',(0,0,0)) for o in bpy.data.objects]; m=begin('HeliRotor'); m.node('mast'); m.n+=m.mesh(M('mast'),UP); m.end()
    m.node('rotor'); m.n+=m.mesh(M('hub'),UP)
    for k in range(NB):
        az=360/NB*k; r=math.radians(az); m.node(f'blade{k}',(-HIN*math.sin(r),HUBZ,HIN*math.cos(r)),yq(-az)); m.n+=m.mesh(M('blade'),UP); m.end()
    m.end(); m.node('dome'); m.n+=m.mesh(M('dome'),UP); m.end(); m.node('radarScan',(0,DOME,0)); m.end()
    m.node('eye',(0,DOME-.235,.40)); m.n+=m.mesh(M('eye'),UP); m.node('camTransform',(0,0,.16)); m.end(); m.end()
    convex(m,'col_dome',[(r*math.cos(a),r*math.sin(a),z) for r,z in((.18,.30),(.50,.45),(.53,.54),(.20,.67)) for a in(math.pi*k/4 for k in range(8))],UP); capx(m,'col_mast',(0,0,.16),.24,.40,1,UP)
    mats(m,'HeliRotor'); m.save('HeliRotor')
if WHAT=='cabin':
    J=json.load(open(H+'/cockpit.json')); op('cockpit'); f=lambda v:(-v[0],v[2]-OZ,-v[1]); m=begin('HeliIVA',20); frame(m,'cab',(0,0,OZ),f,layer=20); g=rel((0,0,OZ))
    for n in('Shell','Trim'): m.node(n,layer=20); m.n+=m.mesh(M(n),g); m.end()
    for n in 'PG': P=J['P'+n]; m.node('seat'+n,g(P),layer=20); m.n+=m.mesh(M('seat'+n),rel(P)); m.node('Seat'+n,(0,0,0),layer=16); m.end(); m.end()
    exec(CTL); st={k:J['place'].pop(k) for k in('stickP','stickG')}; controls(J)
    for n,(c,q) in st.items(): m.node(n,g(c),layer=20); m.n+=m.mesh(M(n),rel(c)); m.end()
    for n in 'PG': P=J['P'+n]; m.light('cabinLight',g((0,P[1]+.25,P[2]+.62)),(0,0,0,1),1.0,1.6,(1,.94,.82,1),0)
    m.end(); m.mats('HeliCab',0); m.save('HeliIVA')
