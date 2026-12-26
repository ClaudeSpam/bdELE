"""Long-range SAM for the Warhaul launcher tubes (0.69 m bore, 5.9 m deep). Nose +y, base at y=0. Groups: Booster, Terminal, fin (one, hinge at its origin)."""
import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); from kit import *
start(); B,T='Booster','Terminal'; N=40
def L(g,prof,id,sharp=28,n=N): lathe(g,prof,id,n=n,axis='Y',sharp=sharp,flip=True)
def disc(p): return [(y,r) for y,r in p]
# ---- booster
L(B,[(.09,.0),(.09,.150)],'black'); L(B,[(.09,.15),(.04,.232),(.04,.262),(.075,.274),(.46,.274),(.485,.262)],'dark')          # tail ring that carries the fins
L(B,[(.485,.262),(1.52,.262)],'body'); L(B,[(1.52,.262),(1.535,.268),(1.60,.268),(1.615,.262)],'joint'); L(B,[(1.615,.262),(2.60,.262)],'body')
L(B,[(2.60,.262),(2.72,.262)],'body')
c=[]                                                                    # cone: eases out of the booster and into the last stage, no shoulder
for i in range(15): q=i/14; e=q*q*(3-2*q)*.45+q*.55; c.append((2.72+.68*q,.262+(.1615-.262)*e))
L(B,c,'cone',sharp=40); L(B,[(3.40,.1615),(3.404,.1585),(3.404,.1545),(2.98,.1545)],'dark'); L(B,[(2.98,.1545),(2.98,0)],'black')
# bell: outside, lip, inside
L(B,[(.10,.10),(.02,.150),(-.10,.196),(-.105,.196),(-.105,.186),(-.02,.150),(.06,.095),(.10,.050),(.16,.075),(.20,0)],'nozzle',sharp=40)
for s in(1,-1): box(B,(s*.272,1.56,0),(.034,2.06,.075),'race',.010); box(B,(s*.272,.56,0),(.046,.10,.10),'dark',.01); box(B,(s*.272,2.55,0),(.046,.10,.10),'dark',.01)      # cable covers
for i in range(4):
    a=math.radians(45+90*i); c=(math.cos(a),math.sin(a)); R=Matrix.Rotation(-(a-math.pi/2),4,'Y')
    for y in(.13,.37):
        bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); [setattr(v,'co',Vector((v.co.x*.055,v.co.y*.07+y,v.co.z*.030+.283))) for v in bm.verts]; add(B,bm,'metal',xf=R)
# ---- terminal stage: one smooth bullet
r=.157; tip=.040; y0,y1=4.50,5.665
nose=[]; 
for i in range(19): t=i/18; nose.append((y0+(y1-y0)*t,tip+(r-tip)*(1-t**1.55)))
cap=[(y1+tip*math.sin(math.radians(q))*.95,tip*math.cos(math.radians(q))) for q in(18,36,54,72,90)]; cap[-1]=(cap[-1][0],0)
L(T,[(3.02,0),(3.02,.10)],'black'); L(T,[(3.02,.10),(3.02,.140),(3.05,r-.004),(3.42,r-.004)],'dark'); L(T,[(3.42,r-.004),(3.425,r),(3.74,r)],'white')
L(T,[(3.74,r),(3.748,r+.004),(4.06,r+.004),(4.068,r)],'ports'); L(T,[(4.068,r),(4.46,r)],'white'); L(T,[(4.46,r),(4.465,r+.003),(4.495,r+.003),(4.50,r)],'joint')
k=next(i for i,(y,_) in enumerate(nose) if y>5.30); L(T,nose[:k+1],'white',sharp=40); L(T,nose[k:]+cap,'tip',sharp=50)
L(T,[(3.04,.055),(2.965,.100),(2.96,.100),(2.96,.092),(3.02,.050),(3.03,0)],'nozzle',sharp=40)
# ---- fin, hinge along y through its origin, opens towards +z
z1=.200; pts=[(-.17,0),(.17,0),(.055,z1),(-.17,z1)]; bm=bmesh.new(); th=lambda z:.0125*(1-z/z1*.55)
def ring(k):   # a flat hexagon section: sharp nose and tail
    (a,z),(b,_)=((pts[0],pts[1]) if k==0 else (pts[3],pts[2])); h=th(z); c=min(.045,(b-a)*.25); return [(0,a,z),(h,a+c,z),(h,b-c,z),(0,b,z),(-h,b-c,z),(-h,a+c,z)]
loft('fin',[ring(0),ring(1)],'fin',cap0=True,cap1=True,sharp=12); cyl('fin',(0,-.175,0),(0,.175,0),.015,'metal',10)
finish('lrsam',2048,H,samples=16,ao=.25,bevel=.007,away={'fin':(3,0,0)},scale={'fin':.9})
