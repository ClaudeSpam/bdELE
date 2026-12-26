"""Model of the Stormhammer. Right wing, fin and tailplane only; the left ones are mirrors."""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from kit import *; from shape import *
start(); C=lambda a,b,t:a+(b-a)*t; W=sys.argv[-1]; xs=lambda a,b,n:[a+(b-a)*i/n for i in range(n+1)]
T_=open(H+'/../thunder/build.py').read(); cut=lambda a,b:exec(T_[T_.index(a):T_.index(b,T_.index(a))],globals())
cut('def face(','U=[i/12'); U=[i/10 for i in range(11)]+[1+i/4 for i in range(1,5)]+[2.35,2.6,2.8,3]; NU=len(U)-1; cut('_lathe=lathe','body(xs(14.7'); cut('def side(','for s in(1,-1):'); cut('def blade(','blade(0,9.2'); cut('def air(','D=dict(')
body(xs(7.4,5.7,8),'radome',cap0=True); body(xs(5.7,2.2,12)+xs(2.2,.9,8)[1:]+xs(.9,-5.7,22)[1:],lambda f:'under' if f.normal.z<-.55 else 'body',cap1=True)
cyl('Body',(0,7.35,.02),(0,7.95,.02),.012,'metal',8)
# ---- canopy: windscreen, two long panes, thin bows
def bub(y,k=1,dz=0):
    w,h,_=curve(CP,y); w=max(.012,w)*k; b=up(w,y)-.03; t=curve(TAB,y)[2]+h; return [(w*math.cos(a),y,b+dz+(t-b)*max(0,math.sin(a))**.9) for a in[math.pi*i/18 for i in range(19)]]
loft('Body',[bub(y) for y in xs(5.44,2.05,26)],'glass',closed=False,sharp=60); loft('Body',[bub(y,1,.004) for y in xs(2.05,1.22,8)],'body',closed=False,sharp=50)
for y in(4.72,3.42,2.10): R=[bub(y+q,k,d) for q,k,d in((.055,1.0,-.02),(.045,1.012,.012),(-.045,1.012,.012),(-.055,1.0,-.02))]; loft('Body',R,'frame',closed=False,sharp=30)
for s in(1,-1): loft('Body',[[(s*x,y,z) for x,z in((w*1.03+.03,up(w*1.03+.03,y)+.002),(w*1.03+.01,up(w,y)+.028),(w*.97,up(w,y)+.032))] for y in xs(5.2,1.9,20) for w in[max(.02,curve(CP,y)[0])]],'frame',closed=False,flip=s>0,sharp=30)
# ---- spine
loft('Body',[[(w*math.cos(a),y,curve(TAB,y)[2]-.04+h*max(0,math.sin(a))**.8) for a in[math.pi*i/12 for i in range(13)]] for y,w,h in((1.9,.10,.08),(1.3,.20,.20),(.2,.24,.23),(-1.8,.22,.20),(-3.6,.16,.12),(-4.6,.05,.03))],'body',closed=False,sharp=40)
# ---- intakes: raked boxes beside the cockpit, with a gap to the body
for s in(1,-1):
    A=lambda y,g,rake=0:[(s*x,y+rake*(z+.55),z) for x,z in((.72+g,-.40+g),(.80+g,-.54+g),(1.22-g,-.54+g),(1.35-g,-.40+g),(1.36-g,.34-g),(1.26-g,.50-g),(.84+g,.50-g),(.72+g,.40-g))]
    o=lambda R,id,**k:loft('Body',R,id,flip=(s<0),sharp=28,**k)
    o([A(2.55,0,.42),A(2.0,0,.25),A(1.5,0),A(.85,0)],lambda f:'under' if f.normal.z<-.55 else 'body'); o([A(2.55,.035,.42),A(2.55,0,.42)],'lip'); loft('Body',[A(2.55,.035,.42),A(2.1,.05,.2),A(1.3,.10)],'duct',flip=(s>0),sharp=30)
    bm=bmesh.new(); face(bm,A(1.31,.09),(0,1,0)); add('Body',bm,'black'); box('Body',(s*1.03,2.22,.10),(.56,.03,.03),'metal',.005)
    box('Body',(s*.68,1.9,.05),(.10,1.0,.60),'dark',.02)
    # glove with a rounded slot edge
    P=[(s*x,y) for x,y in GLV]; h=lambda x:.17-.10*max(0,(abs(x)-1.5)/.7); b=bmesh.new(); tp=[b.verts.new((x,y,WA[2]+h(x))) for x,y in P]; bt=[b.verts.new((x,y,WA[2]-h(x))) for x,y in P]; Q=[(x+s*.05,y+(.05 if y>.3 else 0 if y>-1 else -.03)) for x,y in P]; md=[b.verts.new((x,y,WA[2])) for x,y in Q]
    n=len(P)
    for i in range(n-1): b.faces.new((tp[i],tp[i+1],md[i+1],md[i])); b.faces.new((md[i],md[i+1],bt[i+1],bt[i]))
    b.faces.new(tp); b.faces.new(bt[::-1]); bmesh.ops.recalc_face_normals(b,faces=b.faces[:]); add('Body',b,lambda f:'under' if f.normal.z<-.55 else 'body',sharp=28)
    cyl('Body',(s*PIV[0],PIV[1],WA[2]+.10),(s*PIV[0],PIV[1],WA[2]+h(PIV[0])+.012),.19,'panel',26); cyl('Body',(s*PIV[0],PIV[1],WA[2]+.1),(s*PIV[0],PIV[1],WA[2]+h(PIV[0])+.018),.05,'metal',12)
    # tail boom that carries fin and tailplane
    loft('Body',[[(s*(1.24+a*w),y,c+e*h_) for a,e in((1,-.6),(1,.6),(.6,1),(-.6,1),(-1,.6),(-1,-.6),(-.6,-1),(.6,-1))] for y,w,h_,c in((-2.6,.05,.08,.12),(-3.4,.15,.26,.12),(-5.2,.16,.27,.12),(-6.5,.13,.20,.12),(-7.0,.06,.09,.12))],lambda f:'under' if f.normal.z<-.7 else 'body',cap0=True,cap1=True,sharp=32,flip=(s>0))
    # engines
    at=(s*EX,-5.55,EZ); lathe('Body',[(.15,.46),(-.30,.445),(-.42,.44)],'panel',30,axis='Y',at=at,out=True)
    for i in range(15):
        a=2*math.pi*i/15; w=.19; g=lambda r,y,t:(at[0]+r*math.cos(a+t),at[1]+y,EZ+r*math.sin(a+t)); bm=bmesh.new(); vs=[[g(.445,-.42,-w),g(.455,-.42,0),g(.445,-.42,w)],[g(.445,-.70,-w),g(.46,-.70,0),g(.445,-.70,w)],[g(.365,-1.12,-w),g(.375,-1.12,0),g(.365,-1.12,w)]]; c=Vector((at[0],0,EZ))
        for p,q in zip(vs,vs[1:]):
            for k in(0,1): m=(Vector(p[k])+Vector(q[k+1]))/2; m.y=0; face(bm,[p[k],q[k],q[k+1],p[k+1]],m-c)
        add('Body',bm,'nozzle',sharp=20)
    lathe('Body',[(-1.12,.365),(-1.12,.33),(-.6,.40),(-.1,.40)],'burner',30,axis='Y',at=at,out=False); lathe('Body',[(-.30,.40),(-.31,0)],'burner',30,axis='Y',at=at); lathe('Body',[(-.2,.13),(-.5,.11),(-.72,0)],'nozzle',16,axis='Y',at=at,out=True); [lathe('Body',[(-.40,r),(-.40,r+.02),(-.44,r+.02),(-.44,r)],'metal',24,axis='Y',at=at) for r in(.18,.28)]
    # panels, lights, steps
    for y0,y1,u0,u1 in((5.3,4.7,.75,.98),(4.5,4.4,1.1,1.6),(3.4,2.9,1.15,1.7),(-1.2,-2.2,.35,.65),(-2.6,-3.3,.3,.6),(.6,-.2,.35,.6),(.4,-.6,2.1,2.5),(-3.0,-4.2,2.1,2.7)): pane('Body',y0,y1,u0,u1,s,'panel',.010,.05)
    pane('Body',4.2,3.98,.70,.80,s,'strip',.010,.1); [box('Body',(s*.63,y,-.30),(.03,.18,.05),'black',.005) for y in(3.6,3.75)]
    cyl('Body',(s*.30,6.2,-.18),(s*.42,6.55,-.20),.010,'metal',6)
    # glove pylon
    px=MNT[0][0]; loft('Body',[[(s*(px+w*.07*k),y,z) for w,y,k in((0,ya,1),(1,ya-.35,1),(1,yb+.2,1),(0,yb,1),(-1,yb+.2,1),(-1,ya-.35,1))] for ya,yb,z in((.75,-1.35,.13),(.95,-1.25,-.17))],'body',cap0=True,cap1=True,flip=(s<0),sharp=30)
for x,y,z in MNT: box('Body',(x,y,z+.075 if abs(x)<1 else z+.02),(.11,1.5 if abs(x)<1 else .9,.10 if abs(x)<1 else .05),'rail',.014); [box('Body',(x,y+q,z+.015),(.13,.10,.05),'metal',.01) for q in(.32,-.32)]
blade(0,1.6,lo,.14,.34); blade(0,-3.2,lo,.16,.36); lathe('Body',[(0,0),(-.06,.10),(-.25,.17),(-.6,.18),(-.85,.10),(-.92,0)],'sensor',18,axis='Y',at=(-.42,2.55,-.66),out=True); box('Body',(-.42,2.1,-.58),(.10,.5,.14),'body',.03)
box('Body',(0,-5.75,.05),(.26,.7,.20),'panel',.05); box('Body',(0,-6.12,.05),(.10,.05,.08),'lamp',.01)
# ---- moving wing: slat, skin, flaperon
surf('Wing',WP,WT,0,.09,0,4.8,'edge',WA,n=10,m=3); surf('Wing',WP,WT,.09,.74,0,4.8,'wing',WA,n=10,m=8,gap=0); surf('Wing',WP,WT,.74,1,0,.75,'wing',WA,n=1,m=3); surf('Flap',WP,WT,.74,1,.75,4.4,'wing',WA,n=6,m=3); surf('Wing',WP,WT,.74,1,4.4,4.8,'wing',WA,n=1,m=3)
box('Wing',(WA[0]+4.80,-1.75,WA[2]),(.05,.26,.045),'lamp',.015); [box('Wing',(WA[0]+s,C(-1.55,-2.2,s/4.8),WA[2]-.06),(.06,.55,.10),'panel',.02) for s in(1.4,3.2)]
# ---- fin, tailplane
surf('Fin',FP,.12,0,.10,0,2.15,'edge',FA,n=5,m=2,gap=0,cant=CANT); surf('Fin',FP,.12,.10,.70,0,2.15,'fin',FA,n=5,m=5,gap=0,cant=CANT); surf('Fin',FP,.12,.70,1,1.75,2.15,'fin',FA,n=1,m=2,cant=CANT); surf('Fin',FP,.12,.70,1,0,.25,'fin',FA,n=1,m=2,cant=CANT); surf('Rudder',FP,.12,.70,1,.25,1.75,'fin',FA,n=4,m=3,cant=CANT)
tx=lambda h:FA[0]+h*math.sin(math.radians(CANT)); box('Fin',(tx(2.2),-5.4,FA[2]+2.17),(.09,1.0,.09),'radome',.03); box('Fin',(tx(2.2),-5.93,FA[2]+2.17),(.06,.05,.06),'lamp',.01)
surf('Stab',SP,.11,0,.10,0,2.05,'edge',SA_,n=5,m=2,gap=0); surf('Stab',SP,.11,.10,1,0,2.05,'wing',SA_,n=5,m=7,gap=0); cyl('Stab',(1.30,SPIV,.02),(1.46,SPIV,.02),.07,'steel',14)
# ---- wheels
dk=lambda f:'under' if f.normal.z<-.3 else 'bay'
for s,n in((1,'R'),(-1,'L')): g='M'+n; gear(g,(s*MP[0],*MP[1:]),(s*MW[0],*MW[1:]),MR,.80); flat(g+'Well',s*.80,s*1.12,-1.95,-.35,'black',.006,0); flat(g+'Door',s*.79,s*1.125,-1.97,-.33,dk,.022,.016)
gear('N',NP,NW,NR,.70); flat('NWell',-.20,.20,2.95,4.25,'black',.004,0); [flat('NDoor'+n,s*.004,s*.21,2.93,4.27,dk,.016,.012) for s,n in((1,'R'),(-1,'L'))]
cyl('NLeg',(0,NP[1]+.06,-.86),(0,NP[1]+.11,-.86),.065,'steel',14); cyl('LampF',(0,NP[1]+.108,-.86),(0,NP[1]+.114,-.86),.055,'lamp',14)
AW={'Wing':(4,0,0),'Flap':(4,-3,0),'Fin':(0,0,3),'Rudder':(0,-4,3),'Stab':(3,-3,0)}
for i,g in enumerate(k for k in OBJ if k[:2] in('ML','MR') or k=='LampF' or k[0]=='N'): AW[g]=(-10-2*(i%4),8+3*(i//4),0)
if W=='quick':
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]
        if len(l)>1: bpy.ops.object.join()
        l[0].name=g
    print('KITQ',sum(len(o.data.polygons) for o in bpy.data.objects)); bpy.ops.wm.save_as_mainfile(filepath=H+'/quick.blend')
else: finish('hammer',4096,H,samples=8,ao=.4,soft=2,bevel=.010,away=AW,island=.002,scale={'NLeg':1.5,'NAxle':1.5,'NTyre':1.4,'MRLeg':1.3,'MLLeg':1.3,'MRWell':.3,'MLWell':.3,'NWell':.3})
