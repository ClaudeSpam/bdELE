"""Strategic weapons. arg big|small [pv]. y forward, z up, each round its own middle; the launch stand stands on z=0. Moving pieces are drawn round their own hinge."""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; exec(open(H+'/../kit.py').read().replace('float16','float32')); H=os.path.dirname(os.path.abspath(sys.argv[sys.argv.index('-P')+1]))
S=sys.argv[sys.argv.index('--')+1]; PV='pv' in sys.argv; start(); pi=math.pi
def body(g,p,i,n=32,c=(0,0,0)): return lathe(g,p,i,n,'Y',c,flip=True)
def hull(g,pts,id,sharp=30): bm=bmesh.new(); [bm.verts.new(p) for p in pts]; bmesh.ops.convex_hull(bm,input=bm.verts); bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS'); bmesh.ops.dissolve_limit(bm,angle_limit=.02,verts=bm.verts,edges=bm.edges); bm.normal_update(); return add(g,bm,id,sharp)
def rad(a,r,y,t=0): a=math.radians(a); return (r*math.cos(a)-t*math.sin(a),y,r*math.sin(a)+t*math.cos(a))
def fin(g,rot,r0,r1,root,tip,th,id,edge=None):
    """Flat-sided fin with a wedge front and back. root, tip: (rear y, front y)."""
    P=[]
    for r,(b,f),h in((r0,root,th),(r1,tip,th*.5)): c=(f-b)*.22; P+=[rad(rot,r,b),rad(rot,r,f)]+[rad(rot,r,y,s*h) for y in(b+c,f-c) for s in(1,-1)]
    hull(g,P,id,18)
    if edge: hull(g,[rad(rot,r1-.001,y,s*th*.62) for y in(tip[0]-.01,tip[1]+.01) for s in(1,-1)]+[rad(rot,r1+.02,y,s*th*.62) for y in(tip[0]+.03,tip[1]-.03) for s in(1,-1)],edge,18)
def pod(g,rot,r,y0,y1,w,h,id,nose=.15,tail=.1): hull(g,[rad(rot,r-.02,y,s*w/2) for y in(y0,y1) for s in(1,-1)]+[rad(rot,r+h,y,s*w*.36) for y in(y0+tail,y1-nose) for s in(1,-1)],id,20)
def band(g,y,w,r,id,up=.006,n=32): body(g,[(y,r),(y+.0015,r+up),(y+w,r+up),(y+w+.0015,r)],id,n)
def studs(g,n,r,y,s,id,off=0): [pod(g,off+360*i/n,r,y-s/2,y+s/2,s,s*.45,id,s*.2,s*.2) for i in range(n)]
def bell(g,x,z,y,l,r0,r1,n=20):
    p=[(y,r0),(y-l*.25,r0*1.05),(y-l*.6,r0+(r1-r0)*.62),(y-l,r1)]; body(g,p[::-1],'metal',n,(x,0,z)); body(g,[(y-l,r1),(y-l,r1*.93)][::-1]+[],'dark',n,(x,0,z)); body(g,[(a,r*.93) for a,r in p],'black',n,(x,0,z))
def plate(g,r,l,half,th,id,ribs='dark',n=10):
    """Curved brake petal, drawn as (sideways, along, outward) from the hinge at its front end."""
    bm=bmesh.new(); A=[math.radians(-half+2*half*i/n) for i in range(n+1)]; G=lambda R,y:[bm.verts.new((R*math.sin(a),y,R*math.cos(a)-r)) for a in A]
    o0,o1,i0,i1=G(r+th,-.012),G(r+th,-l),G(r+.004,0),G(r+.004,-l+.02)
    for i in range(n):
        for q in((o0[i],o1[i],o1[i+1],o0[i+1]),(i0[i+1],i1[i+1],i1[i],i0[i]),(i0[i],o0[i],o0[i+1],i0[i+1]),(o1[i],i1[i],i1[i+1],o1[i+1])): bm.faces.new(q)
    for k in(0,n): bm.faces.new((o0[k],i0[k],i1[k],o1[k]) if k==0 else (o1[k],i1[k],i0[k],o0[k]))
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); add(g,bm,lambda f:id if f.normal.z>-.2 else 'red',25)
    for q in(-.55,.55): a=math.radians(half*q); c=(r+th+.004); box(g,(c*math.sin(a),-l*.5,c*math.cos(a)-r),(.03*r/.3,l*.82,.012),ribs,.003,('Y',math.degrees(a)))
if S=='big':
    # ---- Reckoning: 16 m, three stages
    g='Stage1'; R=.95; r3=.78; n=40
    body(g,[(-7.62,.70),(-8.0,.88),(-8.02,1.03),(-7.9,1.05),(-7.25,R),(-1.65,R)],lambda f:'dark' if f.calc_center_median().y<-7.95 else 'olive',n)
    body(g,[(-7.62,.70),(-7.60,.001)][::-1],'black',n); [bell(g,.42*math.cos(a),.42*math.sin(a),-7.60,.72,.13,.34) for a in(pi/4,3*pi/4,5*pi/4,7*pi/4)]
    body(g,[(-1.65,R),(-1.64,R-.035),(-.96,R-.035),(-.95,R)],'dark',n); [pod(g,i*10,R-.037,-1.62,-.98,.05,.034,'grey',.02,.02) for i in range(36)]
    body(g,[(-1.60,.001),(-1.60,R-.05),(-.952,R-.05),(-.95,R-.034)][::-1],'dark',n)
    g='ICBM'; body(g,[(-.95,R),(-.951,.20),(-.951,.001)][::-1],'dark',n); bell(g,0,0,-.95,.60,.20,.52,28)
    body(g,[(-.95,R),(3.15,R)],'olive',n); body(g,[(3.15,R),(3.16,R-.03),(3.84,r3-.03),(3.85,r3)],'dark',n)
    for i in range(30): a=12*i; hull(g,[rad(a,q,y,s*.022) for q,y in((R-.06,3.17),(R-.004,3.18),(r3-.004,3.83),(r3-.06,3.84)) for s in(1,-1)],'grey')
    body(g,[(3.85,r3),(5.20,r3)],'olive',n); body(g,[(5.20,r3),(5.21,r3-.02),(5.30,r3-.02),(5.31,r3+.03),(5.55,r3+.03),(6.25,.70),(6.95,.55),(7.45,.38),(7.78,.22),(7.92,.13)],'cream',n); body(g,[(7.92,.13),(7.98,.085),(8.10,.06),(8.12,.001)],'metal',n)
    for y,w,r,c in((-7.2,.16,R,'orange'),(-1.9,.12,R,'cream'),(-.82,.12,R,'cream'),(2.95,.12,R,'orange'),(3.95,.10,r3,'cream'),(5.02,.10,r3,'orange')): band('Stage1' if y<-.95 else g,y,w,r,c,n=n)
    for y,r in((-5.4,R),(-3.5,R),(1.0,R)): band('Stage1' if y<-.95 else g,y,.05,r,'dark',.010,n)
    for y,r,k in((-7.12,R,30),(-1.76,R,30),(-.76,R,30),(3.02,R,30),(5.12,r3,24)): studs('Stage1' if y<-.95 else g,k,r+.004,y+.02,.045,'metal')
    for a in(0,180): pod('Stage1',a,R,-6.9,-1.72,.20,.075,'grey',.25,.25); pod(g,a,R,-.70,2.9,.20,.075,'grey',.25,.25); pod(g,a,r3,4.05,5.0,.16,.06,'grey',.15,.15); [pod('Stage1' if y<-.95 else g,a,R+.03,y,y+.10,.25,.055,'dark',.02,.02) for y in(-6.0,-4.4,-2.6,.2,1.8)]
    for a in(45,135,225,315):
        pod('Stage1',a+14,R,-1.60-.75,-1.95,.16,.13,'cream',.12,.03); pod(g,a-14,R,2.1,2.75,.14,.11,'cream',.12,.03)      # separation motors
        # lattice fins: a frame, crossed blades, and a stub arm
        r0,w,h=1.12,.62,.60; y0=-7.45
        pod('Stage1',a,R-.02,y0-.09,y0+.09,.16,.17,'dark',.03,.03); rr=r0+h/2
        M=Matrix.Rotation(-math.radians(a),4,'Y')
        def bl(c,s,id): bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); bm.transform(M@Matrix.Translation(c)@Matrix.Diagonal((*s,1))); add('Stage1',bm,id,30)
        for q in(-1,1): bl((rr,y0,q*w/2),(h,.13,.025),'dark'); bl((rr+q*h/2,y0,0),(.025,.13,w+.025),'dark')
        for i in range(1,5): bl((rr-h/2+h*i/5,y0,0),(.010,.10,w),'metal'); bl((rr,y0,-w/2+w*i/5),(h,.10,.010),'metal')
    hull(g,[rad(90,r3-.03,y,s*.17) for y in(4.35,4.75) for s in(1,-1)]+[rad(90,r3+.012,y,s*.15) for y in(4.37,4.73) for s in(1,-1)],'cream')
    # ---- launch stand, 1.9 m table with a leaning cable mast
    g='Stand'; T=1.9; k=lambda a,r,z:(r*math.cos(math.radians(a)),r*math.sin(math.radians(a)),z)
    def tub(p,q,r,id='steel',n=10): cyl(g,p,q,r,id,n)
    def vz(p,id,n=36): lathe(g,p,id,n,'Z',(0,0,0))
    ring=[(T-.34,1.02),(T-.34,1.42),(T-.28,1.48),(T-.06,1.48),(T,1.42),(T,1.02),(T-.34,1.02)]
    bm=bmesh.new(); Q=[[bm.verts.new((r*math.cos(2*pi*i/36),r*math.sin(2*pi*i/36),z)) for i in range(36)] for z,r in ring[:-1]]
    for a,b in zip(Q,Q[1:]+Q[:1]):
        for i in range(36): bm.faces.new((a[i],a[(i+1)%36],b[(i+1)%36],b[i]))
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); add(g,bm,'steel',30)
    for i in range(4):
        a=45+90*i; tub(k(a,1.30,T-.2),k(a,2.05,.14),.11); tub(k(a,1.9,.42),k(a+90,1.9,.42),.055); tub(k(a,1.42,T-.42),k(a+90,1.9,.42),.045); tub(k(a+90,1.42,T-.42),k(a,1.9,.42),.045)
        cyl(g,k(a,2.08,0),k(a,2.08,.10),.34,'dark',12,.26); cyl(g,k(a,2.08,.10),k(a,2.08,.30),.12,'metal',12)
        hull(g,[(*k(a+s*7,r,z)[:2],z) for r,z in((1.10,T-.02),(1.42,T-.02),(1.08,T+.34),(1.20,T+.34)) for s in(1,-1)],'orange'); studs_=[cyl(g,k(a+d,1.30,T-.01),k(a+d,1.30,T+.05),.035,'metal',6) for d in(-13,13)]
    for i in range(24): p=k(15*i+7.5,1.47,T-.17); box(g,p,(.05,.05,.24),'dark',.008,('Z',15*i+7.5))
    bm=bmesh.new(); apex=bm.verts.new((0,0,1.35)); sq=[bm.verts.new((x*1.05,y*1.05,.06)) for x,y in((1,1),(-1,1),(-1,-1),(1,-1))]; md=[bm.verts.new((x*.42,y*.42,.62)) for x,y in((1,1),(-1,1),(-1,-1),(1,-1))]
    for i in range(4): j=(i+1)%4; bm.faces.new((apex,md[i],md[j])); bm.faces.new((md[i],sq[i],sq[j],md[j]))
    bm.faces.new(sq[::-1]); bm.normal_update(); add(g,bm,'dark',25)
    X=2.55; HT=10.6; w=.42
    for sx in(-1,1):
        for sy in(-1,1): tub((X+sx*w,sy*w,.05),(X+.30+sx*w*.55,sy*w*.55,HT),.05)
    lv=[.35+(HT-.6)*i/9 for i in range(10)]; at=lambda z,sx,sy:(X+.30*z/HT+sx*w*(1-.45*z/HT),sy*w*(1-.45*z/HT),z)
    for i,z in enumerate(lv):
        C=[(-1,-1),(1,-1),(1,1),(-1,1)]
        for j in range(4): tub(at(z,*C[j]),at(z,*C[(j+1)%4]),.028,n=6); i<9 and tub(at(z,*C[j]),at(lv[i+1],*C[(j+1)%4]),.022,n=6)
    box(g,(X,0,.06),(1.3,1.3,.12),'dark',.03); tub((1.3,0,.42),(X-.3,0,.42),.09); tub((X-.05,.10,.2),(X+.24,.06,HT-.3),.055,'orange'); tub((X-.05,-.10,.2),(X+.24,-.06,HT-.3),.045,'black')
    for z,re in((5.6,1.20),(9.6,1.20)):          # cable arms stop short of the round
        q=at(z,-1,0)[0]; [tub((q+.1,s*.16,z),(re+.12,s*.07,z+.08),.032,n=8) for s in(1,-1)]; tub((q+.1,0,z-.55),(re+.35,0,z+.02),.026,n=8); box(g,(re+.09,0,z+.08),(.12,.30,.22),'orange',.025); tub((q,.03,z+.12),(re+.14,.02,z+.17),.03,'black',8)
    box(g,(X+.34,0,HT+.05),(.62,.62,.07),'dark',.015); cyl(g,(X+.34,0,HT+.08),(X+.34,0,HT+.30),.055,'red',10); box(g,(X-.02,-.62,.75),(.5,.22,.8),'cream',.03); box(g,(X-.02,-.735,.85),(.34,.02,.34),'dark',.004)
    # ---- Old King: 7.6 m
    g='King'; R=1.0; n=40
    body(g,[(-3.25,.36),(-2.6,.50),(-1.9,.78),(-1.45,.93),(-1.05,R),(1.1,R),(1.9,.95),(2.6,.82),(3.15,.62),(3.5,.40),(3.68,.20),(3.72,.001)],'olive',n); body(g,[(3.50,.402),(3.51,.415),(3.70,.205),(3.745,.001)],'dark',n)
    body(g,[(-3.60,.30),(-3.62,.36),(-3.25,.36)],'dark',n); body(g,[(-3.60,.30),(-3.45,.28),(-3.44,.001)][::-1],'black',n)
    band(g,2.05,.16,.925,'orange',.02,n); band(g,1.02,.06,R,'dark',.012,n); band(g,-1.02,.05,R,'dark',.012,n); studs(g,32,R+.006,1.05,.05,'metal'); band(g,.45,.10,R,'cream',n=n)
    for a in(0,90,180,270): fin(g,a+45,.36,1.12,(-3.45,-2.05),(-3.62,-2.9),.030,'olive')
    for i in range(8):                       # box ring round the fins
        a=45*i; P=[]; 
        for d in(-22.5,22.5):
            for q in(1.06,1.10): P+=[rad(a+d,q/math.cos(math.radians(22.5)),y) for y in(-3.70,-3.05)]
        hull(g,P,'dark' if i%2 else 'olive')
    for a in(90,): pod(g,a,R-.01,-.55,.55,.34,.07,'grey',.12,.12); [box(g,(0,y,R+.13),(.07,.16,.18),'metal',.02) for y in(-.4,.4)]
    for a in(0,180): pod(g,a,R-.01,-.3,.9,.18,.05,'grey',.12,.12)
    plate('petalK',R,1.25,31,.028,'olive')
else:
    # ---- Nightfall: 5.8 m, faceted body, wings that swing out
    g='Night'; rg=lambda y,w,t,b,z=0:[(w,y,z),(w*.52,y,z+t),(-w*.52,y,z+t),(-w,y,z),(-w*.62,y,z-b),(w*.62,y,z-b)]
    st=[rg(2.90,.030,.012,.012,-.03),rg(2.45,.175,.085,.075,-.015),rg(1.70,.30,.175,.15),rg(1.2,.33,.205,.18),rg(-1.25,.33,.205,.18),rg(-2.25,.26,.16,.13),rg(-2.80,.20,.095,.085)]
    loft(g,st,'char',cap0=True,cap1=False,sharp=12); loft(g,[rg(-2.80,.20,.095,.085),rg(-2.80,.165,.066,.058),rg(-2.55,.14,.05,.045)],'black',cap1=True,sharp=12)
    hull(g,[(s*.17,y,z) for s in(1,-1) for y,z in((-.15,-.17),(-.02,-.315),(-1.7,-.165),(-1.0,-.315))],'char',12); hull(g,[(s*.145,y,z) for s in(1,-1) for y,z in((-.115,-.195),(-.024,-.295),(-.45,-.20),(-.45,-.295))],'black',12)      # belly intake
    for a in(38,142,218,322): fin(g,a,.17,.66,(-2.72,-2.22),(-2.80,-2.52),.018,'dark')
    hull(g,[(s*q,y,z) for s in(1,-1) for q,y,z in((.165,.30,.19),(.10,.18,.262),(.165,-1.75,.17),(.10,-1.55,.25))],'dark',12)                                                # wing box on the back
    hull(g,[(s*q,2.16+d,z) for s in(1,-1) for d in(.10,-.10) for q,z in((.05,-.115),(.03,-.150))],'glass',15)
    for q,nm in((1,'wingR'),(-1,'wingL')):
        P=[]
        for x,b,f,t in((-.03,-.23,.23,.022),(1.45,.12,.36,.009)): P+=[(q*x,b,0),(q*x,f,0)]+[(q*x,y,s*t) for y in(b+(f-b)*.35,f-(f-b)*.25) for s in(1,-1)]
        hull(nm,P,'dark',15)
    # ---- Firebrand: 6.6 m ramjet, two side ducts
    g='Fire'; R=.27; body(g,[(-3.05,.215),(-2.95,.255),(-2.6,R),(1.45,R),(2.05,.245),(2.6,.185),(3.0,.115),(3.25,.045),(3.38,.022),(3.40,.001)],lambda f:'dark' if f.calc_center_median().y>1.75 else 'cream',32); bell(g,0,0,-3.0,.32,.17,.235,24); body(g,[(-3.05,.215),(-3.04,.10)][::-1],'dark',32)
    for q in(0,180):
        P=lambda pts,w:[rad(q,r,y,s*w) for r,y in pts for s in(1,-1)]
        hull(g,P(((.24,.95),(.24,-2.9),(.475,.55),(.475,-2.2),(.30,-2.9)),.135),'cream',15); hull(g,P(((.285,.885),(.285,.35),(.452,.60),(.452,.35)),.108),'black',15); hull(g,P(((.20,1.45),(.27,1.42),(.20,.6),(.345,.75)),.09),'grey',15)
        hull(g,P(((.47,.45),(.490,.40),(.490,-1.9),(.47,-2.05)),.045),'orange',15)
    for a in(45,135,225,315): fin(g,a,.25,.62,(-2.85,-2.05),(-2.92,-2.55),.020,'dark'); pod(g,a,.262,-1.6,.9,.045,.05,'grey',.35,.2)
    for y in(1.40,.05,-1.95): band(g,y,.05,R,'dark',.006)
    band(g,1.18,.08,R,'orange')
    # ---- Ember: 3.6 m slim guided bomb
    g='Ember'; R=.17; body(g,[(-1.72,.075),(-1.45,.105),(-1.0,.155),(-.75,R),(.95,R),(1.25,.158),(1.5,.125),(1.68,.082),(1.78,.040),(1.80,.001)],lambda f:'metal' if f.calc_center_median().y>1.22 else 'dark' if f.calc_center_median().y<-.78 else 'cream',28); body(g,[(-1.72,.075),(-1.80,.06),(-1.80,.001)][::-1],'black',28)
    for a in(45,135,225,315): fin(g,a,.09,.345,(-1.70,-1.16),(-1.78,-1.45),.011,'grey'); pod(g,a,.155,-.98,-.72,.05,.022,'grey',.08,.05)
    band(g,.98,.05,R,'orange',.004,28); band(g,-.60,.035,R,'dark',.004,28); band(g,.30,.02,R,'dark',.004,28); [box(g,(0,y,R+.018),(.028,.07,.05),'metal',.008) for y in(-.19,.19)]; pod(g,90,R-.005,-.42,.42,.05,.013,'grey',.05,.05)
    # ---- Anvil: 4 m heavy bomb with four brake petals
    g='Anvil'; R=.30; body(g,[(-1.95,.15),(-1.55,.20),(-1.10,.275),(-.90,R),(1.15,R),(1.55,.285),(1.80,.245),(1.93,.185),(1.98,.150),(2.0,.001)],lambda f:'metal' if f.calc_center_median().y>1.60 else 'olive',32); body(g,[(-1.95,.15),(-2.0,.13),(-2.0,.001)][::-1],'black',32)
    for a in(0,90,180,270): fin(g,a,.16,.56,(-1.92,-1.12),(-1.98,-1.55),.016,'dark'); 
    band(g,1.22,.09,.298,'orange',.006); band(g,.24,.05,R,'dark',.006); band(g,-.875,.04,R,'dark',.006); studs(g,20,R+.003,.265,.022,'metal'); [box(g,(0,y,R+.03),(.04,.11,.085),'metal',.012) for y in(.40,.95)]; pod(g,90,R-.006,.33,1.05,.10,.02,'grey',.06,.06); band(g,.62,.10,R,'cream',.004)
    plate('petalA',R,.98,33,.014,'olive')
print('NUKES',S,{g:sum(len(o.data.polygons) for o in l) for g,l in OBJ.items()})
if PV:
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]; len(l)>1 and bpy.ops.object.join(); l[0].name=g
    bpy.ops.wm.save_as_mainfile(filepath=f'{H}/pv_{S}.blend'); sys.exit()
AW={'big':{'ICBM':(0,0,0),'Stand':(20,0,0),'King':(40,0,0),'petalK':(60,0,0),'Stage1':(80,0,0)},'small':{'Night':(0,0,0),'wingR':(10,0,0),'wingL':(20,0,0),'Fire':(30,0,0),'Ember':(40,0,0),'Anvil':(50,0,0),'petalA':(60,0,0)}}[S]
finish(S,2048,H,samples=6,ao=.4,bevel=.012,away=AW,scale={'Stand':.7} if S=='big' else {'Ember':1.25,'Anvil':1.15})
