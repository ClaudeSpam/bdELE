"""Single-seat cockpit, in metres, same frame as the fighter. Walls follow the hull up to the canopy rail."""
import sys,os,json; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..',H+'/../tank']
from kit import *; import kit
from shape import *
src=open(H+'/../tank/seats.py').read().replace('from shape import *; ',''); exec(src)
start(); Sh='Shell'; T='Trim'; ZF=-.40; Y0,Y1=1.80,4.30; X,Y,Z=SEAT
def sec(y,s):
    w,h=rail(y/S); w=max(.10,w*S); h=h*S+.02; W=section(FORE,y/S,1)[0]*S-.06; wx=min(W,max(w+.10,.42)); return [(s*x,y,z) for x,z in((0,ZF),(.275,ZF),(.275,.08),(wx,.10),(min(wx,w+.07),h-.07),(w-.015,h))]
ys=[Y0+(Y1-Y0)*k/14 for k in range(15)]
for s in(1,-1):
    R=[sec(y,s) for y in ys]
    for k,id in enumerate(('carpet','panel','dash','panel','cream')):
        bm=bmesh.new(); V=[[bm.verts.new(r[k]),bm.verts.new(r[k+1])] for r in R]
        for a,q in zip(V,V[1:]):
            f=bm.faces.new([a[0],a[1],q[1],q[0]]); f.normal_update(); m=f.calc_center_median()
            if f.normal.dot(Vector((0,m.y,.55))-m)<0: f.normal_flip()
        add(Sh,bm,id,40)
def bulk(y,d):
    P=sec(y,1); Q=[(-x,q,z) for x,q,z in P[::-1]]; bm=bmesh.new(); f=bm.faces.new([bm.verts.new(p) for p in P[1:]+Q[:-1]]); f.normal_update()
    if f.normal.y*d<0: f.normal_flip()
    add(Sh,bm,'panel')
bulk(Y0,1); bulk(Y1,-1)
# glare shield from the screens forward to the windscreen
G=[[(q*(rail(y/S)[0]*S-.02),y,rail(y/S)[1]*S+.03) for q in(-1,1)] for y in(3.40,3.7,4.0,4.28)]
for a,b in zip(G,G[1:]): quad(Sh,[a[0],a[1],b[1],b[0]],'dash',(0,0,1))
quad(Sh,[G[0][0],G[0][1],(G[0][1][0],3.40,G[0][1][2]-.10),(G[0][0][0],3.40,G[0][0][2]-.10)],'dash',(0,-1,0))
place={}; seat('seatP',SEAT,.33); [box('seatP',(X+q*.13,Y-.22,Z+.62),(.03,.05,.22),'metal',.008) for q in(1,-1)]; box('seatP',(X,Y-.23,Z+.60),(.22,.08,.17),'seat',.025); [box('seatP',(X+q*.045,Y+.17,Z+.03),(.05,.02,.07),'orange',.008) for q in(1,-1)]
u,v=desk(T,SEAT,.265,('engine','gear','flaps','bays','sas','brake','light','exit'),place)
# right hand stick, left hand throttle, both on the side shelves
c=[.36,Y+.16,.12]; cyl(T,(c[0],c[1],c[2]-.03),(c[0],c[1],c[2]+.015),.05,'black',14); g='stick'; cyl(g,(0,0,0),(0,.0,.07),.016,'metal',10); cyl(g,(0,-.005,.05),(0,.02,.17),.023,'rubber',12); box(g,(0,.025,.18),(.045,.04,.035),'black',.008); cyl(g,(0,.045,.175),(0,.052,.177),.007,'orange',8); place[g]=[c,[1,0,0,0]]
c=[-.36,Y+.12,.12]; box(T,(c[0],c[1]+.02,c[2]-.01),(.09,.24,.03),'black',.006); g='throttle'; box(g,(0,0,.05),(.022,.03,.10),'metal',.005); box(g,(0,.01,.115),(.07,.10,.045),'rubber',.012); cyl(g,(.036,.03,.12),(.042,.03,.12),.008,'orange',8); place[g]=[c,[1,0,0,0]]
for q in(1,-1):
    for k in range(5):
        yk=2.30+.105*k-(.22 if q>0 else .25); box(T,(q*.36,yk,.105),(.12,.085,.02),'dash',.004); [cyl(T,(q*.36+.03*(j-1),yk,.114),(q*.36+.03*(j-1),yk,.134),.008,('metal','orange','lamp')[(k+j)%3],8) for j in range(3)]
    [box(T,(q*.10,Y+.72,Z-.20),(.10,.02,.14),'metal',.006,rot=('X',-30)) for _ in(1,)]
    cyl(T,(q*(rail(2.55/S)[0]*S+.02),2.5,.27),(q*(rail(3.1/S)[0]*S+.02),3.1,.30),.012,'metal',8)
json.dump(dict(place=place,u=tuple(u),v=tuple(v),P=SEAT),open(H+'/cockpit.json','w')); finishplace(place)
finish('cockpit',2048,H,samples=10,ao=.3,bevel=.006,scale={g:2.0 for g in place},soft=2)
