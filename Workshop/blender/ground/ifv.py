import os; exec(open(os.path.dirname(os.path.abspath(__file__))+'/common.py').read())
# tracked troop carrier: engine front right, driver front left, small turret, six seats behind, ramp at the back
W=1.56; TX=1.27; RW=.33
SIDE=[(3.42,.98),(3.20,.62),(2.70,.42),(-3.15,.42),(-3.35,.62),(-3.42,1.98),(-3.30,2.06),(1.25,2.06),(3.20,1.20)]
FRONT=[(-.98,.2),(.98,.2),(.98,1.02),(W,1.02),(W,1.50),(1.30,2.3),(-1.30,2.3),(-W,1.50),(-W,1.02),(-.98,1.02)]
h=solid(SIDE,FRONT,.025); print(edges(h))
boo(h,prism([(-3.9,.62),(-.95,.62),(-.95,1.88),(-3.9,1.88)],'x',-.92,.92,bev=.03),id='inner'); print(edges(h)); smooth(h,30)
cs=[(2.92,.78,.30)]+[(y,RW+.045,RW) for y in(2.20,1.18,.16,-.86,-1.88,-2.62)]+[(-3.06,.80,.28)]
both(lambda s:track(s*TX,.52,cs,78))
def sides(s):
    # skirt: six plates, lower edge cut back at both ends; add-on blocks on the slope above
    Y=[2.95,2.05,1.10,.15,-.80,-1.75,-2.70,-3.30]
    for k in range(7):
        a,b=Y[k]-.02,Y[k+1]+.02; lo=.60; p=[(a,lo+(.26 if k==0 else 0)),(a,1.40 if k else 1.22),(b,1.40),(b,lo+(.20 if k==6 else 0))]; slab(p,s*(W+.11),.09,'plate')
        if 0<k<6: ym=(a+b)/2; n=V((s*(.8),0,.26)).normalized(); box((s*1.475,ym,1.735),(.07,.84,.42),'body',.02,(0,-s*18 if s>0 else 18,0))
        box((s*(W+.03),(a+b)/2,1.425),(.16,.12,.05),'low',.01)
    many([((s*(W+.075),y,.50),(.03,.88,.20),None) for y in(1.57,.62,-.32,-1.28,-2.22)],'rubber')
    prism([(3.52,.86),(3.46,.90),(3.20,1.14),(2.95,1.24),(2.95,1.18),(3.16,1.09),(3.42,.86)],'x',min(s*1.0,s*(W+.10)),max(s*1.0,s*(W+.10)),'guard','body',.01); box((s*1.33,3.50,.68),(.60,.03,.34),'rubber',.01)
    lamp(s*1.18,2.95,1.42); hook(s*.62,3.36,.80); hook(s*.70,-3.42,.56); lamp(s*1.32,-3.43,1.62,True); box((s*1.25,-3.44,1.18),(.44,.08,.62),'plate',.03); box((s*1.25,-3.49,1.18),(.30,.03,.46),'low',.01)
    smoke(s*1.02,1.05,2.10,s,3) if 0 else None
both(sides)
# nose: bolt-on plates, trim vane, engine deck
for i in range(4): box(((i-1.5)*.56,2.26,1.665),(.53,.95,.05),'plate',.015,(-23.8,0,0))
box((0,3.05,1.315),(1.9,.34,.05),'plate',.015,(-23.8,0,0))
hatch(-.62,1.02,2.065,.27); hatch(.10,-1.55,2.065,.24,scopes=0); grille((.72,.98,2.075),.95,.62); box((1.44,1.55,1.63),(.20,.80,.26),'low',.03,(0,0,0)); many([((1.545,1.25+.075*k,1.63),(.02,.045,.18),None) for k in range(9)],'dark')
box((.62,-2.45,2.09),(.95,1.35,.05),'plate',.02); box((-.62,-2.45,2.09),(.95,1.35,.05),'plate',.02); both(lambda s:cyl((s*.13,-2.0,2.12),(s*.13,-2.9,2.12),.030,'low',10)); both(lambda s:box((s*.62,-2.45,2.13),(.26,.05,.04),'dark',.01))
# turret: low wedge, nobody inside
at('turret')
TY=-.30; T=solid([(TY+1.02,2.20),(TY+.92,2.12),(TY-1.15,2.12),(TY-1.25,2.24),(TY-1.12,2.62),(TY+.15,2.68)],[(-.98,2.0),(.98,2.0),(1.02,2.22),(.68,2.8),(-.68,2.8),(-1.02,2.22)],.02); cyl((0,TY,2.04),(0,TY,2.14),.98,'low',48,bev=.01)
both(lambda s:box((s*.86,TY-.10,2.40),(.05,1.05,.32),'plate',.015,(0,-s*31,0))); both(lambda s:box((s*.45,TY+.62,2.44),(.50,.72,.05),'plate',.015,(-29,0,0)))
at('gun'); box((0,TY+.80,2.37),(.40,.46,.32),'low',.05); g=(0,TY+.95,2.40); cyl(g,(0,TY+1.50,2.40),.085,'gun',24,.070,.01); cyl((.17,TY+.95,2.36),(.17,TY+1.42,2.36),.020,'gun',10); at('barrel'); cyl((0,TY+1.5,2.40),(0,TY+3.05,2.40),.044,'gun',20,.038); cyl((0,TY+3.0,2.40),(0,TY+3.24,2.40),.064,'dark',20,bev=.008); [box((0,TY+3.05+.07*k,2.40),(.15,.028,.05),'dark',.004) for k in range(3)]; at('turret')
# two anti-tank missiles in an armoured box that lifts, on the left
box((-1.10,TY-.20,2.62),(.10,.5,.22),'low',.02); at('launcher'); box((-1.34,TY-.12,2.66),(.42,1.42,.36),'plate',.03); both(lambda s:cyl((-1.34+s*.095,TY+.56,2.66),(-1.34+s*.095,TY+.60,2.66),.082,'dark',22)); box((-1.34,TY-.12,2.855),(.30,1.1,.03),'low',.01); [box((-1.34,TY-.12+q,2.66),(.45,.04,.39),'low',.01) for q in(-.45,.35)]
at('sight'); ball(.42,TY-.10,2.66,0,.95); at('turret'); ball(-.36,TY-.62,2.64,20,.72); smoke(.84,TY+.46,2.46,1,3); smoke(-.84,TY+.46,2.46,-1,3); basket((0,TY-1.42,2.42),(1.55,.40,.34)); [box((q*.42,TY-1.42,2.38),(.62,.32,.22),'seat',.08) for q in(1,-1)]; aerial(.72,TY-1.05,2.58,1.7); aerial(-.72,TY-1.05,2.58,1.2)
at('Hull')
# ramp down, six folding seats inside
at('ramp'); A=0 if BAKE else math.radians(103); r=box((0,0,0),(1.80,.09,1.24),'plate',.02); r.matrix_world=Matrix.Translation((0,-3.44,.62))@Matrix.Rotation(A,4,'X')@Matrix.Translation((0,0,.62)); t=many([((q*.42,.055,-.45+.18*k),(.66,.02,.05),None) for q in(1,-1) for k in range(6)],'low'); t.matrix_world=r.matrix_world.copy()
at('Hull'); BAKE or both(lambda s:cyl((s*.86,-3.40,1.66),(s*.86,-4.32,.42),.018,'metal',8))
for s in(1,-1):
    for y in(-1.45,-2.12,-2.79): box((s*.66,y,1.00),(.40,.48,.07),'seat',.03); box((s*.865,y,1.30),(.07,.46,.52),'seat',.03); [box((s*.82,y+q,1.36),(.03,.035,.44),'mark',.006) for q in(-.11,.11)]
box((0,-2.2,1.865),(.12,2.3,.03),'light',.006); box((0,-.97,1.25),(1.2,.05,.9),'low',.02)
kerbal(.35,-4.7); kerbal(-.35,-5.4); kerbal(2.5,1.6); kerbal(-.62,1.02,1.72)
done('ifv',[((6.6,7.4,3.3),(0,0,1.15),50),((-5.6,-9.0,3.4),(0,-.9,1.1),50),((13,0,1.7),(0,0,1.25),52)],'7.0 x 3.3 x 2.9 m')
