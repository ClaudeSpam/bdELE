"""Kerbal infantry: the game's own body on a small skeleton (numpy skinning, two-joint arms and legs), helmet, vest, packs and weapons. Metres; feet at 0."""
import os; exec(open(os.path.dirname(os.path.abspath(__file__))+'/common.py').read())
import numpy as np; sys.path[:0]=[H+'/../uniforms']; from load import load,texmat
COL.update(suit=(.255,.27,.262),glove=(.075,.08,.08),boot=(.05,.052,.055),vest=(.13,.137,.133),pouch=(.185,.194,.188),helmet=(.26,.275,.27),strap=(.06,.062,.062),steel=(.055,.058,.062),band=(.8,.8,.8))
G0=.283                                             # sole below the body origin
E=lambda a,b,c:Matrix.Rotation(math.radians(c),4,'Z')@Matrix.Rotation(math.radians(a),4,'X')@Matrix.Rotation(math.radians(b),4,'Y')
about=lambda p,R:Matrix.Translation(p)@R@Matrix.Translation(-V(p))
_d,_o=load('kerbalEVASlimSuit',only=('body01','head02')); BODY=_o['model01/body01'].data; HEAD=[o for p,o in _o.items() if 'head02' in p]; [sc.collection.objects.unlink(o) for o in _o.values()]
RV=np.array([v.co[:] for v in BODY.vertices]); FACES=[tuple(p.vertices) for p in BODY.polygons]
ramp=lambda x,a,b:np.clip((x-a)/(b-a),0,1)
def weights():
    x,z=RV[:,0],RV[:,2]; t=abs(x); w={}; arm=(z>0)*ramp(t,.080,.115); up=ramp(z,-.040,-.004); leg=ramp(-z,.066,.100)*(1-arm)
    w['chest']=(1-arm)*(1-leg)*up; w['pelvis']=(1-arm)*(1-leg)*(1-up)
    e=ramp(t,.170,.208); h=ramp(t,.262,.290); k=ramp(-z,.112,.142); f=ramp(-z,.182,.206)
    for s,m in(('L',x<0),('R',x>=0)): w['ua'+s]=arm*(1-e)*m; w['la'+s]=arm*e*(1-h)*m; w['ha'+s]=arm*h*m; w['th'+s]=leg*(1-k)*m; w['sh'+s]=leg*k*(1-f)*m; w['fo'+s]=leg*f*m
    return w
WG=weights(); J=dict(sh=(.095,-.030,.068),el=(.190,-.038,.0645),wr=(.278,-.037,.057),pa=(.332,-.030,.052),hip=(.064,-.028,-.061),kn=(.071,-.028,-.126),an=(.078,-.038,-.190))
side=lambda k,s:V((s*J[k][0],J[k][1],J[k][2]))
def ik(a,t,l1,l2,hint):
    d=t-a; L=min(max(d.length,abs(l1-l2)+.004),(l1+l2)*.998); d.normalize(); c=(l1*l1+L*L-l2*l2)/(2*l1*L); h=V(hint)-d*V(hint).dot(d); h.normalize(); return a+d*l1*c+h*l1*math.sqrt(max(0,1-c*c)),a+d*L
def turn(p0,q0,p1,q1): return Matrix.Translation(p1)@(q0-p0).rotation_difference(q1-p1).to_matrix().to_4x4()@Matrix.Translation(-p0)
def pose(chest=(0,0,0),head=(0,0,0),pel=(0,0,0),off=(0,0,0),hands=None,elbows=None,feet=None,knees=None,toes=(0,0)):
    """bone matrices in body space. angles: pitch (forward is negative), roll, yaw. hands and feet: targets right, left"""
    M={}; M['pelvis']=Matrix.Translation(off)@about((0,-.03,-.05),E(*pel)); M['chest']=M['pelvis']@about((0,-.033,-.022),E(*chest)); M['head']=M['chest']@about((0,-.045,.125),E(*head))
    hands=hands or[(.20,.03,-.07),(-.20,.03,-.07)]; elbows=elbows or[(.6,-.6,-.5),(-.6,-.6,-.5)]; feet=feet or[(.075,-.038,-.190),(-.075,-.038,-.190)]; knees=knees or[(.1,1,0),(-.1,1,0)]
    for i,(s,n) in enumerate(((1,'R'),(-1,'L'))):
        S,El,Pa=side('sh',s),side('el',s),side('pa',s); a=M['chest']@S; e,p=ik(a,V(hands[i]),(El-S).length,(Pa-El).length,elbows[i]); M['ua'+n]=turn(S,El,a,e); M['la'+n]=M['ha'+n]=turn(El,Pa,e,p)
        S,K,A=side('hip',s),side('kn',s),side('an',s); a=M['pelvis']@S; k,q=ik(a,V(feet[i]),(K-S).length,(A-K).length,knees[i]); M['th'+n]=turn(S,K,a,k); M['sh'+n]=turn(K,A,k,q); M['fo'+n]=Matrix.Translation(q)@E(toes[i],0,-s*8)@Matrix.Translation(-A)
    return M
def grp(f,M):
    a=set(bpy.data.objects); f(); bpy.context.view_layer.update(); N=[o for o in bpy.data.objects if o not in a]
    for o in N: o.matrix_world=M@o.matrix_world
    return N
_t={}
def tex(n): _t[n]=_t.get(n) or texmat(f'{H}/../uniforms/dump/tex_{n}.png'); return _t[n]
def flatc(n): return mat(n)
COL.update(eye=(.85,.85,.85),pupil=(.01,.01,.01))
# ---------------- gear, in rest position
S_,C_=math.sin,math.cos
def se(a,hx,hf,hb,n=2.6): x,y=S_(a),C_(a); h=hf if y>0 else hb; r=(abs(x/hx)**n+abs(y/h)**n)**(-1/n); return r*x,r*y
smst=lambda t:(lambda t:t*t*(3-2*t))(min(1,max(0,t)))
def helmet(role):
    at('helmet')
    z0,z1=.44,.606; N=56; A=[2*math.pi*i/N-math.pi for i in range(N)]
    rim=lambda a:.418-.128*smst((abs(math.degrees(a))-48)/34)+.010*smst((abs(math.degrees(a))-125)/40)
    dm=lambda z:1 if z<=z0 else max(0,1-((z-z0)/(z1-z0))**2.4)**(1/2.4)
    def pt(a,z,k): q=se(a,.180,.170,.178); f=dm(z)*k; fl=1+.035*smst((.32-z)/.05)*smst((abs(math.degrees(a))-60)/30); return(q[0]*f*fl,q[1]*f*fl-.022,z-(.010 if k<1 and z>.58 else 0))
    K=[0,.06,.16,.32,.5,.64,.76,.86,.93,.97,1]; out=loft([[pt(a,rim(a)+(z1-rim(a)-.0004)*t,1) for a in A] for t in K],'hel','helmet',50,False); loft([[pt(a,rim(a)+(z1-rim(a)-.0004)*t,.945) for a in A] for t in K],'lin','strap',50,False); loft([[pt(a,rim(a),k) for a in A] for k in(.945,1.012)],'edge','strap',50,False)
    cyl((0,-.022,.600),(0,-.022,.6065),.030,'helmet',24,.016)
    # cover band, brow mount, side rails, ear cups, chin strap
    B=[2*math.pi*i/N-math.pi for i in range(N)]; loft([[pt(a,z,1.022) for a in B] for z in(.430,.452)],'bandh','strap',50,False)
    box((0,.150,.452),(.055,.030,.050),'steel',.006); 
    for s in(1,-1):
        box((s*.183,-.02,.392),(.012,.15,.026),'steel',.004); cyl((s*.150,-.030,.300),(s*.196,-.030,.300),.050,'strap',24,.042,.004); cyl((s*.196,-.030,.300),(s*.202,-.030,.300),.026,'steel',16)
        for a,b in(((s*.158,.030,.330),(s*.128,.070,.150)),((s*.150,-.075,.275),(s*.128,.060,.155)),((s*.128,.065,.152),(s*.040,.120,.098)),((s*.040,.120,.098),(0,.122,.095))): cyl(a,b,.007,'strap',8)
    if role in('rifle','leader','medic'): at('h_gog')
    if role in('rifle','leader','medic'): # goggles pushed up on the brow
        for s in(1,-1): box((s*.052,.158,.482),(.094,.036,.056),'steel',.014,(24,0,-s*16)); box((s*.055,.176,.490),(.074,.010,.038),'lens',.004,(24,0,-s*16))
    if role in('at','mg'): at('h_nv')
    if role in('at','mg'): # night sights folded up
        box((0,.170,.490),(.030,.03,.075),'steel',.005); [cyl((s*.032,.150,.535),(s*.032,.215,.560),.021,'steel',18) for s in(1,-1)]; [cyl((s*.032,.213,.559),(s*.032,.219,.561),.016,'lens',18) for s in(1,-1)]
    if role=='sniper': at('h_net')
    if role=='sniper':
        for i in range(34): a=B[(i*17)%N]; z=.42+.17*((i*7)%11)/11; p=V(pt(a,max(z,rim(a)+.02),1.02)); box(p,(.030,.012,.05),('pouch','vest','suit')[i%3],.003,(((i*37)%50)-25,((i*53)%80)-40,-math.degrees(a)))
    if role=='leader': at('h_mic')
    if role=='leader': cyl((-.196,-.03,.29),(-.150,.125,.165),.0055,'strap',8); box((-.140,.135,.160),(.030,.022,.018),'strap',.006)
with bpy.data.libraries.load(H+'/../uniforms/crew.blend') as(s,d): d.objects=['Vest']
VEST=d.objects[0]; VEST.location=(0,0,0)
def vest(role):
    at('vest'); o=VEST.copy(); o['g']='vest'; o.data=VEST.data.copy(); o.data.materials.clear(); o.data.materials.append(mat('vest')); sc.collection.objects.link(o); o.matrix_world=Matrix()
    box((0,.106,.004),(.150,.022,.092),'vest',.008,(6,0,0)); 
    for i in(-1,0,1): box((i*.048,.122,-.018),(.042,.024,.062),'pouch',.006,(4,0,-i*10)); box((i*.048,.124,.008),(.044,.027,.016),'vest',.004,(4,0,-i*10))
    for s in(1,-1): box((s*.094,.055,-.062),(.034,.056,.050),'pouch',.008,(0,0,-s*36)); cyl((s*.052,.114,.040),(s*.052,.116,.062),.010,'steel',10)
    box((-.060,.116,.040),(.030,.020,.046),'strap',.004); cyl((-.066,.112,.06),(-.072,.105,.135),.004,'strap',6)
    if role=='medic': at('v_medic')
    if role=='medic': box((.045,.124,.040),(.050,.014,.040),'band',.004); box((.045,.132,.040),(.026,.004,.008),'mark',0); box((.045,.132,.040),(.008,.004,.026),'mark',0)
    # packs
    at('v_'+(role if role in('mg','leader','medic','at') else 'std'))
    if role=='mg': box((0,-.140,-.010),(.19,.09,.13),'pouch',.018); cyl((-.10,-.150,-.075),(.10,-.150,-.075),.030,'vest',18,bev=.006)
    elif role=='leader': box((0,-.142,.0),(.17,.085,.16),'pouch',.014); box((0,-.142,.086),(.13,.065,.02),'steel',.004); cyl((.07,-.155,.09),(.10,-.21,.62),.0045,'steel',6); cyl((-.09,-.135,-.03),(-.09,-.135,.06),.018,'strap',12)
    elif role=='medic': box((0,-.150,.0),(.20,.11,.17),'pouch',.022); box((0,-.208,.005),(.075,.006,.075),'band',.003); box((0,-.212,.005),(.055,.004,.018),'mark',0); box((0,-.212,.005),(.018,.004,.055),'mark',0)
    elif role=='at': box((0,-.128,-.02),(.15,.06,.11),'pouch',.014); [cyl((s*.052,-.175,-.10),(s*.052,-.175,.075),.036,'vest',18,bev=.005) for s in(1,-1)]
    else: box((0,-.130,-.012),(.15,.065,.12),'pouch',.016); cyl((-.085,-.135,-.080),(.085,-.135,-.080),.022,'vest',16,bev=.005)
def pads(M):
    for s,n in((1,'R'),(-1,'L')): grp(lambda:box((s*.072,.030,-.120),(.062,.022,.046),'strap',.010),M['th'+n]); grp(lambda:box((s*.190,-.074,.064),(.052,.018,.050),'strap',.008),M['ua'+n])
# ---------------- weapons: grip at 0, muzzle along +y
def rifle():
    box((0,.020,.030),(.026,.170,.044),'steel',.005); box((0,.165,.032),(.024,.130,.034),'gun',.005); [box((0,.115+.026*k,.052),(.016,.014,.008),'steel',.001) for k in range(5)]; cyl((0,.22,.034),(0,.345,.034),.0085,'steel',12); cyl((0,.325,.034),(0,.375,.034),.013,'dark',12)
    box((0,-.005,-.012),(.022,.030,.054),'gun',.006,(-14,0,0)); box((0,.055,-.024),(.020,.036,.080),'gun',.004,(10,0,0)); box((0,-.115,.026),(.018,.110,.022),'steel',.004); box((0,-.165,.014),(.026,.034,.064),'gun',.006); box((0,.030,.062),(.024,.062,.030),'gun',.005); cyl((0,.061,.064),(0,.064,.064),.010,'lens',14); box((0,.150,.006),(.018,.022,.036),'gun',.005)
def dmr():
    box((0,.030,.030),(.028,.20,.046),'steel',.005); box((0,.200,.032),(.026,.17,.034),'gun',.005); cyl((0,.28,.034),(0,.52,.034),.010,'steel',12); cyl((0,.49,.034),(0,.59,.034),.018,'dark',14); box((0,-.005,-.012),(.022,.030,.054),'gun',.006,(-14,0,0)); box((0,.060,-.018),(.022,.040,.060),'gun',.004); box((0,-.130,.018),(.028,.150,.046),'gun',.008); box((0,-.115,.050),(.022,.07,.014),'strap',.004)
    cyl((0,-.050,.082),(0,.110,.082),.015,'gun',18); cyl((0,.10,.082),(0,.150,.082),.022,'gun',18,bev=.002); cyl((0,.149,.082),(0,.152,.082),.018,'lens',18); cyl((0,-.075,.082),(0,-.045,.082),.019,'gun',18); [box((0,y,.062),(.018,.018,.022),'steel',.002) for y in(-.02,.08)]; both(lambda s:cyl((s*.010,.265,.018),(s*.018,.180,.006),.005,'steel',8))
def mgun(leg=.12):
    box((0,.020,.030),(.040,.230,.056),'steel',.006); box((0,.030,.062),(.042,.120,.016),'gun',.004); cyl((0,.13,.034),(0,.47,.034),.0115,'steel',14); cyl((0,.45,.034),(0,.51,.034),.018,'dark',14); cyl((0,.15,.012),(0,.36,.012),.007,'steel',10); box((0,.185,.008),(.034,.11,.026),'gun',.006); box((0,-.030,-.018),(.024,.032,.058),'gun',.006,(-14,0,0)); box((0,-.165,.024),(.026,.150,.050),'gun',.008); box((-.062,.050,.000),(.075,.100,.085),'pouch',.010); [box((-.028+.006*k,.050,.050-.004*k),(.006,.040,.010),'mark',.001) for k in range(3)]; cyl((0,.10,.075),(0,.19,.095),.007,'gun',8)
    both(lambda s:cyl((s*.006,.36,.020),(s*.065,.385,.034-leg),.0055,'steel',8)); both(lambda s:box((s*.065,.385,.034-leg),(.022,.03,.007),'steel',.002)); box((0,-.01,.082),(.020,.05,.024),'gun',.004)
def launcher():
    cyl((0,-.34,.050),(0,.36,.050),.050,'vest',28,bev=.004); [cyl((0,a,.050),(0,b,.050),.060,'strap',28,bev=.006) for a,b in((-.36,-.31),(.33,.38))]; cyl((0,.375,.05),(0,.383,.05),.046,'dark',24); cyl((0,-.365,.05),(0,-.358,.05),.046,'dark',24); [cyl((0,y,.05),(0,y+.02,.05),.054,'pouch',28) for y in(-.17,.17)]
    box((-.072,.06,.075),(.056,.15,.082),'steel',.010); cyl((-.072,.134,.080),(-.072,.142,.080),.024,'lens',18); cyl((-.072,-.015,.085),(-.072,-.035,.085),.017,'strap',16); box((0,.0,-.020),(.022,.028,.060),'gun',.006,(-10,0,0)); box((0,.12,-.018),(.022,.028,.056),'gun',.006); box((0,-.09,-.008),(.06,.09,.016),'strap',.005)
ARM=dict(rifle=rifle,leader=rifle,medic=rifle,mg=mgun,at=launcher,sniper=dmr)
def soldier(at,yaw,role,M,gun=None,arm=None,root=None):
    """at: point on the ground. gun: matrix of the weapon in body space"""
    R=Matrix.Translation((at[0],at[1],at[2]+G0))@Matrix.Rotation(math.radians(yaw),4,'Z')@(root or Matrix())
    P=np.zeros((len(RV),3)); h=np.c_[RV,np.ones(len(RV))]
    for b,w in WG.items(): P+=(h@np.array(R@M[b]).T)[:,:3]*w[:,None]
    me=bpy.data.meshes.new('body'); me.from_pydata(P.tolist(),[],FACES); o=bpy.data.objects.new('body',me); sc.collection.objects.link(o); [me.materials.append(mat(k)) for k in('suit','glove','boot')]
    for p in me.polygons: c=RV[list(p.vertices)].mean(0); p.use_smooth=True; p.material_index=1 if abs(c[0])>.272 else 2 if c[2]<-.165 else 0
    for q in HEAD:
        n=q.name; c=q.copy(); c.data=q.data.copy(); sc.collection.objects.link(c); c.data.materials.clear(); c.data.materials.append(mat('eye') if 'eyeball' in n else mat('pupil') if 'pupil' in n else tex('kerbalHead')); c.matrix_world=R@M['head']
    grp(lambda:helmet(role),R@M['head']); grp(lambda:vest(role),R@M['chest']); pads({k:R@m for k,m in M.items()})
    if gun is not None: grp(arm or ARM[role],R@gun)
G=lambda x,y,z,p=0,r=0,yw=0:Matrix.Translation((x,y,z))@E(p,r,yw)
at_=lambda g,y,z=0,x=0:g@V((x,y,z))
def p_aim(): g=G(.085,.135,.060,0,0,4); return pose(chest=(-6,0,-26),head=(-3,8,20),pel=(0,0,-14),hands=[at_(g,-.005,-.012),at_(g,.150,.006)],elbows=[(1,-.3,-.3),(-.5,.2,-1)],feet=[(.085,-.085,-.190),(-.080,.030,-.190)]),g
def p_kneel(): g=G(.085,.140,.062,0,0,4); return pose(off=(0,-.01,-.060),chest=(-8,0,-24),head=(-2,8,18),pel=(0,0,-8),hands=[at_(g,-.005,-.012),at_(g,.150,.006)],elbows=[(1,-.3,-.3),(-.3,.3,-1)],feet=[(.085,-.115,-.215),(-.085,.055,-.190)],knees=[(.2,.6,-1),(-.2,1,.3)],toes=(-50,0)),g
def p_at(): g=G(.262,.060,.115,4,0,0); return pose(off=(0,-.01,-.060),chest=(-2,0,-8),head=(-1,-4,4),pel=(0,0,-4),hands=[at_(g,.0,-.020),at_(g,.12,-.018)],elbows=[(1,-.2,-.8),(-.2,1,-.2)],feet=[(.085,-.115,-.215),(-.085,.055,-.190)],knees=[(.2,.6,-1),(-.2,1,.3)],toes=(-50,0)),g
def p_run(k=1): g=G(.020,.150,.010,14,0,52); return pose(off=(0,0,.012),chest=(-16,0,-10*k),head=(10,0,8*k),pel=(-6,0,10*k),hands=[at_(g,-.005,-.012),at_(g,.140,.006)],elbows=[(1,-.6,-.4),(-1,-.3,-.4)],feet=[(.075,.085*k,-.165 if k>0 else -.120),(-.075,-.105*k,-.120 if k>0 else -.165)],toes=(14*k-6,-14*k-6)),g
def p_point(): g=G(.105,.120,-.030,-32,0,20); return pose(chest=(0,0,-8),head=(0,0,12),pel=(0,0,0),hands=[at_(g,-.005,-.012),(-.27,.13,.16)],elbows=[(1,-.5,-.4),(-.6,-.2,-1)],feet=[(.085,-.06,-.190),(-.080,.0,-.190)]),g
def p_sit(): g=G(.055,.120,.020,64,0,0); return pose(off=(0,0,0),chest=(4,0,0),head=(-2,0,0),hands=[at_(g,-.005,-.012),at_(g,.140,.006)],elbows=[(1,-.3,-.6),(-1,-.2,-.6)],feet=[(.075,.085,-.115),(-.075,.085,-.115)],knees=[(0,.4,1),(0,.4,1)]),g
def p_walk(): g=G(.060,.140,-.015,-26,0,26); return pose(chest=(-3,0,-10),head=(2,0,8),pel=(0,0,6),hands=[at_(g,-.005,-.012),at_(g,.145,.006)],elbows=[(1,-.4,-.4),(-.8,.0,-.6)],feet=[(.075,.045,-.190),(-.075,-.085,-.170)],toes=(8,-28)),g
def p_prone():
    """lying: the body is tipped forward 82 degrees, the head and arms look along the ground"""
    g=G(.070,.115,.150,0,0,0); return g
