# Warhaul missile carrier: cab, launch cabinet, and the pieces the game joins into a bed, erector and tubes of any size.
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']
s0=open(H+'/../truck/mil.py').read(); s0=s0[:s0.index('# --- fifth wheel')]
for a,b in(('AX=(1.50,.30,-1.25,-2.30)','AX=(1.50,.30)'),('YE=-2.85','YE=-1.15'),("(0,-2.3,.60)","(0,-1.15,.60)"),('(-.75,-1.75,-2.5)','(-.75,)'),("box(C,(0,-.93,1.0),(1.0,.26,.03),'tread',.006)",""),("box(C,(0,YE,.89),(1.5,.06,.20),'dark',.012); box(C,(0,YE-.04,.80),(.16,.10,.10),'orange',.02)","")):
    assert a in s0,a; s0=s0.replace(a,b)
i=s0.index("    # tail lamps and mud flaps"); j=s0.index("    # tow hooks"); s0=s0[:i]+s0[j:]; exec(s0)
# --- fixed deck behind the cab with the launch cabinet
box(C,(0,-.66,1.205),(2.24,.98,.07),lambda f:'tread' if f.normal.z>.9 else 'dark',.01)
box(C,(0,-.77,1.86),(1.96,.56,1.22),'paint',.035); box(C,(0,-.77,2.49),(2.0,.60,.05),'dark',.012)
for s in(1,-1):
    box(C,(s*1.13,-.66,1.165),(.06,.98,.17),'paint',.012); box(C,(s*.52,-.66,1.08),(.10,.96,.18),'dark',.01)
    box(C,(s*.985,-.77,1.86),(.012,.44,1.0),'dark',.004); box(C,(s*.992,-.77,1.86),(.012,.41,.97),'paint',.004); box(C,(s*1.005,-.63,1.86),(.025,.03,.16),'metal',.006); [box(C,(s*1.0,-.965,z),(.03,.03,.09),'dark',.006) for z in(1.5,2.2)]
    box(C,(s*.5,-.77,2.53),(.60,.40,.05),'black',.01); [box(C,(s*.5,-.77+q,2.56),(.56,.03,.03),'dark',.004) for q in(-.14,-.07,0,.07,.14)]
    # panel of the crew's launch controls on each side
    box(C,(s*.9,-1.055,1.9),(.10,.02,.5),'dark',.004)
box(C,(0,-1.055,1.86),(1.1,.02,.8),'dark',.004); [box(C,(0,-1.062,1.56+.1*k),(1.0,.03,.05),'black',.004) for k in range(7)]
cyl(C,(.86,-.55,2.5),(.86,-.55,2.95),.022,'black',8); cyl(C,(.86,-.55,2.95),(.86,-.55,3.02),.06,'white',14); box(C,(-.86,-.6,2.56),(.16,.16,.10),'beacon',.02)
# --- bed section, 1.5 m, y 0..-1.5
def deck(G,n0,n1):
    m=(n0+n1)/2; l=n0-n1
    box(G,(0,m,1.205),(2.24,l,.07),lambda f:'tread' if f.normal.z>.9 else 'dark'); [box(G,(s*1.13,m,1.165),(.06,l,.17),'paint') for s in(1,-1)]; [box(G,(s*.52,m,1.08),(.10,l,.18),'dark') for s in(1,-1)]; [box(G,(s*.33,m,.89),(.10,l,.19),'dark') for s in(1,-1)]
B='bed'; deck(B,0,-1.5); cyl(B,(0,0,.60),(0,-1.5,.60),.035,'metal',8,caps=False); box(B,(0,-.75,.86),(.62,.12,.12),'dark',.01); box(B,(0,-.75,1.10),(2.1,.08,.12),'dark',.008)
for s in(1,-1):
    [box(B,(s*1.165,y,1.165),(.03,.10,.05),'metal',.006) for y in(-.375,-1.125)]; box(B,(s*1.163,-.75,1.20),(.008,.14,.04),'orange')
# --- tail, y=0 at the end of the bed: beam, lamps, flaps, pivot blocks
T='tail'; box(T,(0,.03,1.0),(1.9,.08,.24),'paint',.02); box(T,(0,.0,.89),(1.5,.06,.20),'dark',.012); box(T,(0,-.05,.80),(.20,.12,.12),'orange',.02); cyl(T,(0,.0,.60),(0,.9,.60),.035,'metal',8)
for s in(1,-1):
    box(T,(s*.86,-.03,.92),(.36,.05,.16),'dark',.012); box(T,(s*.72,-.06,.92),(.09,.012,.09),'orange'); box('LampR',(s*.92,-.06,.92),(.18,.012,.09),'red')
    box(T,(s*.52,.02,.80),(.07,.16,.12),'orange',.02)
    bm=bmesh.new(); pr=[(-.08,1.24),(.42,1.24),(.22,1.56),(.16,1.61),(.04,1.61),(-.02,1.56)]; L_=[bm.verts.new((s*.62,y,z)) for y,z in pr]; R_=[bm.verts.new((s*.72,y,z)) for y,z in pr]; bm.faces.new(L_); bm.faces.new(R_)
    for k in range(6): bm.faces.new([L_[k],L_[(k+1)%6],R_[(k+1)%6],R_[k]])
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); add(T,bm,'yellow',12); cyl(T,(s*.60,.10,1.50),(s*.76,.10,1.50),.065,'metal',16)
# --- one rear axle, centred on y=0
A='axle'; cyl(A,(-.64,0,WR),(.64,0,WR),.075,'dark',10); lathe(A,[(-.18,.0001),(-.17,.12),(-.06,.19),(.06,.19),(.17,.12),(.18,.0001)],'dark',14,at=(0,0,WR))
for s in(1,-1):
    g=[(.60,-.02),(.42,.40),(.24,.575),(-.24,.575),(-.42,.40),(-.60,-.02)]; ring=lambda x,k=1,d=0:[(s*x,y*k,WR+z+d) for y,z in g]
    loft(A,[ring(1.12),ring(.58)],'paint',closed=False,flip=s<0,sharp=12); loft(A,[ring(.58,.95,-.02),ring(1.12,.95,-.02),ring(1.12)],'dark',closed=False,flip=s<0,sharp=12)
    box(A,(s*.47,0,.68),(.10,.62,.05),'metal',.01); box(A,(s*.47,0,.735),(.09,.40,.05),'dark',.01); cyl(A,(s*.52,.16,.52),(s*.44,.10,.92),.035,'orange',10); cyl(A,(s*.44,-.18,.92),(s*.50,-.18,.55),.028,'dark',8)
# --- side lockers, one metre pitch, centred on y=0; and a fuel tank to break them up
K='locker'; N='tank'
for s in(1,-1):
    box(K,(s*.86,0,.80),(.46,.88,.52),'paint',.02); box(K,(s*1.095,0,.80),(.012,.76,.42),'dark',.004); box(K,(s*1.10,0,.80),(.012,.73,.39),'paint',.004); [box(K,(s*1.112,q*.24,.80),(.02,.06,.04),'metal',.004) for q in(1,-1)]
    cyl(N,(s*.84,-.44,.80),(s*.84,.44,.80),.26,'olive2',24); [cyl(N,(s*.84,y-.03,.80),(s*.84,y+.03,.80),.27,'dark',24) for y in(-.26,.26)]
# --- jack housing and its leg, centred on the leg
J='jackbox'; F='jackleg'
for s in(1,-1):
    box(J,(s*.95,0,.84),(.26,.24,.62),'dark',.012); box(J,(s*1.085,0,1.0),(.02,.16,.16),'orange',.006)
    box(F,(s*.95,0,.66),(.16,.15,.60),'metal',.008); box(F,(s*.95,0,.36),(.46,.42,.06),'orange',.014); box(F,(s*.95,0,.41),(.24,.24,.05),'dark',.01)
# --- erector, about the pivot (y=0,z=0 here is the hinge line)
E='beam'
for s in(1,-1): box(E,(s*.48,.75,0),(.12,1.5,.14),'olive2'); box(E,(s*.48,.75,.075),(.14,.10,.02),'dark',.004)
box(E,(0,.75,0),(.90,.10,.09),'olive2',.01)
E2='hinge'; cyl(E2,(-.58,0,0),(.58,0,0),.075,'metal',18)
for s in(1,-1): box(E2,(s*.48,.09,0),(.15,.34,.17),'orange',.02)
box('tip',(0,0,0),(1.10,.10,.13),'orange',.015)
Q='cross'; box(Q,(0,0,.095),(2.0,.16,.07),'dark',.01); [box(Q,(s*.97,0,.10),(.06,.18,.10),'orange',.01) for s in(1,-1)]
V='chock'; box(V,(0,0,.5),(.14,.20,1.0),'dark',.012); box(V,(0,0,1.0),(.20,.22,.10),'rubber',.01)
# --- launch tube about its own axis, inner radius .50, wall .07; y=0 at the outer face of the base
def tl(g,prof,id,**k): return lathe(g,prof,id,40,axis='Y',**k)
lat=lambda g,p,id:tl(g,[(-a,r) for a,r in p][::-1],id)
def ringed(g,p,id):      # lathe along +y with outward normals for increasing y
    bm=bmesh.new(); n=40; R=[[bm.verts.new((r*math.sin(2*math.pi*i/n),y,r*math.cos(2*math.pi*i/n))) for i in range(n)] for y,r in p]
    for a,b in zip(R,R[1:]):
        for i in range(n): bm.faces.new([a[(i+1)%n],b[(i+1)%n],b[i],a[i]])
    return add(g,bm,id,28)
r=.57; ri=.50; Z='tbase'
ringed(Z,[(.02,.0001),(.0,.20),(.0,.40),(.05,.55),(.10,.60),(.20,.60),(.20,r)],'dark'); ringed(Z,[(.20,r),(.45,r)],'paint'); ringed(Z,[(.45,ri),(.12,ri)],'black'); ringed(Z,[(.12,ri),(.12,.0001)],'black')
for k in range(12): a=2*math.pi*k/12; cyl(Z,(.575*math.sin(a),.10,.575*math.cos(a)),(.575*math.sin(a),.055,.575*math.cos(a)),.018,'metal',6)
box(Z,(0,-.03,0),(.24,.08,.24),'olive2',.02); cyl(Z,(.05,-.05,.10),(.05,-.05,.30),.02,'black',6)
Y='tseg'; ringed(Y,[(0,r),(.70,r)],'paint'); ringed(Y,[(.70,r),(.70,.60),(.80,.60),(.80,r)],'dark'); ringed(Y,[(.80,r),(2.20,r)],'paint'); ringed(Y,[(2.20,r),(2.20,.60),(2.30,.60),(2.30,r)],'dark'); ringed(Y,[(2.30,r),(3.0,r)],'paint'); ringed(Y,[(3.0,ri),(0,ri)],'black')
for s in(1,-1): box(Y,(s*.60,1.5,-.02),(.05,2.9,.09),'olive2'); [box(Y,(s*.615,y,-.02),(.05,.08,.13),'metal',.006) for y in(.35,1.5,2.65)]
X='tmouth'; ringed(X,[(0,r),(.10,r)],'paint'); ringed(X,[(.10,r),(.10,.62),(.18,.62),(.20,.60),(.20,ri)],'metal'); ringed(X,[(.20,ri),(0,ri)],'black')
for k in range(16): a=2*math.pi*(k+.5)/16; cyl(X,(.60*math.sin(a),.08,.60*math.cos(a)),(.60*math.sin(a),.11,.60*math.cos(a)),.016,'dark',6)
for s in(1,-1): box(X,(s*.11,.14,.67),(.05,.12,.12),'orange',.01)
# hatch about the tube axis, y=0 at the mouth face, hinge at z=.69
Hh='hatch'; ringed(Hh,[(-.10,.0001),(-.10,.46),(0,.485)],'dark'); ringed(Hh,[(0,.485),(0,.61),(.05,.61),(.07,.585)],'dark'); ringed(Hh,[(.07,.585),(.12,.46),(.165,.25),(.18,.0001)],'paint')
for k in range(4): a=math.pi/4+math.pi*k/2; box(Hh,(.40*math.sin(a),.13,.40*math.cos(a)),(.05,.05,.34),'dark',.008,rot=('Y',math.degrees(a)))
box(Hh,(0,.05,.66),(.15,.08,.14),'orange',.012); cyl(Hh,(-.16,.0,.69),(.16,.0,.69),.028,'metal',12); box(Hh,(0,.06,-.62),(.10,.07,.07),'metal',.01); cyl(Hh,(0,.10,-.10),(0,.10,.10),.0,'dark',4) if 0 else None
# explosive cap: one quarter of a shallow dome; the game sets out four
P4='petal'; bm=bmesh.new(); n=10; pr=[(.02,.61),(.06,.61),(.085,.56),(.13,.40),(.155,.20),(.165,.012)]; g0=.012
rows=[[bm.verts.new((r_*math.sin(a),y,r_*math.cos(a))) for a in [math.asin(min(1,g0/max(r_,.0125)))+(math.pi/2-2*math.asin(min(1,g0/max(r_,.0125))))*k/n for k in range(n+1)]] for y,r_ in pr]
back=[[bm.verts.new((v.co.x*.985,v.co.y-.045,v.co.z*.985)) for v in q] for q in rows]
for a,b in zip(rows,rows[1:]):
    for k in range(n): bm.faces.new([a[k],b[k],b[k+1],a[k+1]])
for a,b in zip(back,back[1:]):
    for k in range(n): bm.faces.new([a[k+1],b[k+1],b[k],a[k]])
for k in range(n): bm.faces.new([back[0][k],rows[0][k],rows[0][k+1],back[0][k+1]])
for a in range(len(rows)-1): bm.faces.new([rows[a][0],back[a][0],back[a+1][0],rows[a+1][0]]); bm.faces.new([back[a][n],rows[a][n],rows[a+1][n],back[a+1][n]])
bmesh.ops.recalc_face_normals(bm,faces=bm.faces); add(P4,bm,lambda f:'capwhite' if f.normal.y>.25 and (f.calc_center_median().x**2+f.calc_center_median().z**2)**.5<.52 else 'orange',28)
for a in(.5,): box(P4,(.40*math.sin(math.pi/4),.135,.40*math.cos(math.pi/4)),(.14,.04,.07),'dark',.008,rot=('Y',45)); 
for k in range(3): a=math.pi/2*(k+.5)/3; cyl(P4,(.585*math.sin(a),.04,.585*math.cos(a)),(.585*math.sin(a),.085,.585*math.cos(a)),.02,'metal',6)
# lifting ram, one metre long stages
for nme,rad,idn in(('ramA',.105,'olive2'),('ramB',.082,'chrome'),('ramC',.060,'chrome')): cyl(nme,(0,0,0),(0,1,0),rad,idn,16); cyl(nme,(0,.95,0),(0,1.0,0),rad+.012,'dark',16)
AW={'bed':(6,0,0),'tail':(9,0,0),'axle':(12,0,0),'locker':(15,0,0),'tank':(18,0,0),'jackbox':(21,0,0),'jackleg':(24,0,0),'beam':(27,0,0),'hinge':(30,0,0),'tip':(33,0,0),'cross':(36,0,0),'chock':(39,0,0),'tbase':(6,8,0),'tseg':(9,8,0),'tmouth':(12,8,0),'hatch':(15,8,0),'petal':(18,8,0),'ramA':(21,8,0),'ramB':(22,8,0),'ramC':(23,8,0),'LampR':(9,0,4)}
if '--fast' in sys.argv:
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]; len(l)>1 and bpy.ops.object.join(); l[0].name=g
    bpy.ops.wm.save_as_mainfile(filepath=H+'/fast.blend')
else: finish('carrier',2048,H,samples=12,scale={'tseg':1.0},away=AW)
