# "Longhaul" tractor unit, Kerbal sized: 2.0 m wide, 2.95 m tall. Ground is z=0, nose is +y.
import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); from kit import *
start(); C='Cab'
FA,RA,WR=1.2,-1.85,.42                         # front/rear axle, wheel radius
YB,HW,ZF=-.1,.98,.98                           # cab back, half width, floor height
# --- cab shell: rings going up; front face leans back above the dash
prof=[(ZF-.06,2.02,.97),(1.2,2.03,.98),(1.52,2.02,.98),(1.56,2.0,.975),(2.2,1.83,.95),(2.26,1.82,.95),(2.5,1.74,.94),(2.62,1.6,.92),(2.78,1.15,.88),(2.92,.55,.82),(2.95,.2,.78)]
rings=[rrect(hw,YB,yf,.2 if z<2.6 else .24,.07,z) for z,yf,hw in prof]
def cabid(f):
    c=f.calc_center_median(); n=f.normal
    if c.z>2.93 and n.z>.9: return 'paint'
    if 1.56<c.z<2.2 and n.y>.35: return 'glass'
    if 2.2<c.z<2.5 and n.y>.35: return 'black'
    return 'paint'
loft(C,rings,cabid,cap0=True,cap1=True,sharp=32)
for s in(1,-1):
    # door window, quarter window and door handle sit just proud of the skin
    def pane(pts,id,t=.012):
        bm=bmesh.new(); a=[bm.verts.new((s*(x),y,z)) for y,z,x in pts]; c=sum((v.co for v in a),Vector())/len(a)
        b=[bm.verts.new((v.co.x+s*t,c.y+(v.co.y-c.y)*.96,c.z+(v.co.z-c.z)*.95)) for v in a]; bm.faces.new(b if s>0 else b[::-1])
        for i in range(len(a)): q=[a[i],a[(i+1)%len(a)],b[(i+1)%len(a)],b[i]]; bm.faces.new(q if s>0 else q[::-1])
        add(C,bm,id)
    xw=lambda z:float(np.interp(z,[p[0] for p in prof],[p[2] for p in prof]))-.003
    P=lambda y,z:(y,z,xw(z))
    pane([P(.72,1.62),P(1.62,1.5),P(1.60,1.72),P(1.50,2.16),P(.72,2.16)],'glass'); pane([P(.2,1.66),P(.6,1.63),P(.6,2.16),P(.28,2.16)],'glass')
    box(C,(s*.995,.8,1.36),(.03,.2,.05),'black',.01)
    # mirrors on arms
    box(C,(s*1.12,1.72,1.92),(.09,.12,.42),'black',.03); box(C,(s*1.12,1.655,1.92),(.07,.012,.36),'chrome'); box(C,(s*1.04,1.70,2.16),(.16,.05,.04),'black',.01); box(C,(s*1.04,1.70,1.70),(.16,.05,.04),'black',.01)
    # lower front corner, headlight, steps
    box(C,(s*.80,1.90,.62),(.36,.26,.62),'paint',.05); box(C,(s*.84,2.035,.86),(.22,.05,.30),'black',.02,rot=('Y',s*14)); box('LampF',(s*.845,2.066,.87),(.13,.02,.20),'light',rot=('Y',s*14)); box('LampF',(s*.80,2.035,.42),(.18,.03,.07),'light',.01)
    for z in(.42,.68): box(C,(s*.86,.42,z),(.24,.42,.04),'metal',.01)
    box(C,(s*.80,.42,.55),(.12,.46,.72),'dark',.02); box(C,(s*.93,1.735,.62),(.07,.06,.5),'dark',.01)
    # wheel arch over the front wheel
    A=[]
    for r,x0,x1 in((.50,.55,.99),):
        ring=lambda x,r:[(s*x,FA+r*math.cos(t),WR+r*math.sin(t)) for t in [math.radians(-8+196*i/14) for i in range(15)]]
        loft(C,[ring(x1,r+.05),ring(x1,r),ring(x0,r)],'dark',closed=False,flip=s<0); loft(C,[ring(x1-.02,r+.05),ring(x1,r+.05)],'dark',closed=False,flip=s<0)
    # chassis side: fuel tank (right) and battery box (left), rear fender, tail lamp
    if s>0: cyl(C,(.72,-.15,.62),(.72,-1.2,.62),.25,'metal',20); [cyl(C,(.72,y,.62),(.72,y-.05,.62),.262,'black',20) for y in(-.35,-.95)]; cyl(C,(.86,-.6,.82),(.9,-.6,.88),.05,'orange',10)
    else: box(C,(-.72,-.55,.62),(.46,.8,.46),'paint',.03); box(C,(-.72,-1.07,.62),(.42,.2,.40),'metal',.03)
    ring=lambda x,r:[(s*x,RA+r*math.cos(t),WR+r*math.sin(t)) for t in [math.radians(18+144*i/10) for i in range(11)]]
    loft(C,[ring(.99,.53),ring(.6,.53)],'black',closed=False,flip=s<0); loft(C,[ring(.6,.5),ring(.99,.5),ring(.99,.53)],'dark',closed=False,flip=s<0)
    box(C,(s*.8,RA-.6,.45),(.36,.02,.36),'dark',.005); box(C,(s*.72,-2.56,.80),(.26,.04,.12),'black',.01); box('LampR',(s*.76,-2.583,.80),(.12,.012,.08),'red'); box(C,(s*.65,-2.583,.80),(.07,.012,.08),'orange')
    # chassis rails, sun-visor brackets, side deflectors behind the cab, exhaust stack
    box(C,(s*.33,-.62,.80),(.09,3.9,.17),'dark',.008); box(C,(s*.93,-.22,1.95),(.05,.28,1.8),'paint',.02)
    cyl(C,(s*.66,-.24,1.0),(s*.66,-.24,2.75),.055,'metal',12); cyl(C,(s*.66,-.24,2.72),(s*.66,-.30,2.92),.055,'metal',12)
    for y in(1.62,1.30,.98): pass
# --- front: grille, bumper, badge
box(C,(0,2.0,.62),(1.26,.12,.62),'black',.03); box(C,(0,2.02,1.24),(1.5,.06,.44),'black',.02)
for z in(1.09,1.17,1.25,1.33): box(C,(0,2.052,z),(1.4,.03,.035),'metal',.006)
for z in(.50,.60,.70,.80): box(C,(0,2.066,z),(1.14,.03,.04),'metal',.006)
box(C,(0,2.05,.33),(1.7,.16,.12),'dark',.02); box(C,(0,2.05,1.44),(1.62,.03,.03),'chrome',.005); cyl(C,(0,2.04,1.40),(0,2.075,1.40),.075,'orange',20); cyl(C,(0,2.05,1.40),(0,2.082,1.40),.05,'white',20)
# sun visor, roof lights, horns, wipers
box(C,(0,1.93,2.24),(1.66,.24,.035),'black',.01,rot=('X',-14))
for x in(-.5,-.25,0,.25,.5): box('LampF',(x,1.66,2.60),(.13,.07,.05),'orange' if abs(x)>.4 else 'light',.012)
for x in(-.62,.62): cyl(C,(x,1.0,2.88),(x,1.42,2.86),.022,'chrome',10,r2=.055); cyl(C,(x,1.12,2.72),(x,1.12,2.88),.02,'dark',8)
for x in(-.42,.30): box(C,(x,1.985,1.60),(.55,.02,.02),'dark',rot=('Y',-7))
# engine bay, cross members, deck plate, axles
box(C,(0,1.05,.70),(1.0,1.75,.50),'dark',.02); box(C,(0,-.42,.92),(1.1,.5,.03),'metal',.006); box(C,(0,-2.52,.78),(1.6,.06,.2),'dark',.01); box(C,(0,-1.2,.80),(.6,.12,.14),'dark')
for y in(FA,RA): cyl(C,(-.64,y,WR),(.64,y,WR),.075,'dark',12)
cyl(C,(0,RA+.02,WR),(0,RA-.02,WR),.2,'dark',14); box(C,(0,RA,.60),(1.0,.12,.26),'dark',.02)
# --- fifth wheel: a plate with a slot, tilted lead-in ramps
FW=(0,-1.62,1.06); y0=FW[1]
for s in(1,-1):
    pts=[(s*.055,y0-.42),(s*.055,y0+.0),(s*.055,y0+.05),(0.0,y0+.075),(0,y0+.30),(s*.24,y0+.27),(s*.34,y0+.12),(s*.34,y0-.18),(s*.20,y0-.46)]
    bm=bmesh.new(); t=[bm.verts.new((x,y,1.06)) for x,y in pts]; b=[bm.verts.new((x,y,1.0)) for x,y in pts]
    if s>0: t0,b0=t[::-1],b[::-1]
    else: t0,b0=t,b
    f=bm.faces.new(t0); bm.faces.new(b0[::-1]); n=len(t0)
    for i in range(n): bm.faces.new([t0[(i+1)%n],t0[i],b0[i],b0[(i+1)%n]])
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); add(C,bm,lambda f:'grease' if f.normal.z>.9 else 'metal')
    box(C,(s*.26,y0,.94),(.08,.3,.14),'orange',.01)
# --- wheel (own part): tyre spins round x; hub cap faces -x (outwards on the left side)
W='wheel'
ty=[(.15,.25),(.15,.36),(.12,.41),(.055,.42),(.045,.40),(.035,.42),(-.035,.42),(-.045,.40),(-.055,.42),(-.12,.41),(-.15,.36),(-.15,.25)]
lathe(W,ty,'rubber',36); lathe(W,[(-.15,.25),(-.13,.235),(-.06,.20),(-.05,.12),(-.09,.10),(-.17,.085),(-.18,0.0001)],'chrome',36); lathe(W,[(.04,.0001),(.04,.2),(.13,.235),(.15,.25)],'metal',36)
for i in range(8): a=2*math.pi*i/8; cyl(W,(-.05,.16*math.cos(a),.16*math.sin(a)),(-.085,.16*math.cos(a),.16*math.sin(a)),.018,'dark',6)
cyl('hub',(.02,0,0),(.17,0,0),.07,'dark',12)
import json; json.dump(dict(prof=prof,FW=FW,FA=FA,RA=RA,WR=WR,YB=YB,ZF=ZF),open(H+'/dims.json','w'))
finish('truck',2048,H,samples=16,scale={'wheel':.9},away={'wheel':(6,0,0),'hub':(6,3,0)})
