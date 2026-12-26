"""Tandem cockpit: gunner in front and low, pilot behind and higher. Walls follow the hull's own window line."""
import sys,os,json; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..',H+'/../tank']; import importlib.util
def imp(n,p): s=importlib.util.spec_from_file_location(n,p); m=importlib.util.module_from_spec(s); sys.modules[n]=m; s.loader.exec_module(m); return m
imp('shape',H+'/shape.py'); from kit import *; from shape import *
class _T: pass
src=open(H+'/../tank/seats.py').read(); exec(src); from shape import *
b=open(H+'/body.py').read(); exec(b[b.index("Ys=np.array"):b.index("def ring(y)")])
start(); S='Shell'; T='Trim'; YM=2.27; F=lambda y:1.10 if y<YM else .74
def sec(y,zf,s):
    w=half(y)[10]; w9=half(y)[9]; xi=.40 if y<YM else .40-.07*max(0,(y-YM)/1.6); xw=w9.x-.035
    return [(s*x,y,z) for x,z in((0,zf),(xi,zf),(xi,w9.z-.17),(xw-.02,w9.z-.13),(xw,w9.z+.0),(w.x-.02,w.z-.004))]
def strip(ys,zf,c):
    for s in(1,-1):
        R=[sec(y,zf,s) for y in ys]
        for k,id in enumerate(('carpet','panel','dash','panel','cream')):
            bm=bmesh.new(); V=[[bm.verts.new(r[k]),bm.verts.new(r[k+1])] for r in R]; [bm.faces.new([a[0],a[1],q[1],q[0]]) for a,q in zip(V,V[1:])]; bm.normal_update()
            for f in bm.faces:
                m=f.calc_center_median()
                if f.normal.dot(Vector((0,m.y,zf+.9))-m)<0: f.normal_flip()
            add(S,bm,id,40)
yy=lambda a,b_,n:[a+(b_-a)*k/n for k in range(n+1)]
strip(yy(CY0+.02,YM,8),1.10,0); strip(yy(YM,3.86,8),.74,0)
quad(S,[(-.40,YM,.74),(.40,YM,.74),(.40,YM,1.10),(-.40,YM,1.10)],'panel',(0,1,0))
def bulk(y,zf,want,id):          # closes one end across the whole section
    P=sec(y,zf,1); Q=[(-x,q,z) for x,q,z in P[::-1]]; pts=P[1:]+Q[:-1]; bm=bmesh.new(); f=bm.faces.new([bm.verts.new(p) for p in pts]); bm.normal_update()
    if f.normal.dot(Vector(want))<0: f.normal_flip()
    add(S,bm,id)
bulk(CY0+.02,1.10,(0,1,0),'panel'); bulk(3.86,.74,(0,-1,0),'panel')
g0,g1=half(3.34)[9],half(3.86)[9]; quad(S,[(-g0.x+.04,3.34,g0.z+.02),(g0.x-.04,3.34,g0.z+.02),(g1.x-.03,3.86,g1.z+.02),(-g1.x+.03,3.86,g1.z+.02)],'dash',(0,0,1)); quad(S,[(-g0.x+.04,3.34,g0.z+.02),(g0.x-.04,3.34,g0.z+.02),(g0.x-.05,3.34,g0.z-.13),(-g0.x+.05,3.34,g0.z-.13)],'dash',(0,-1,0))
place={}; seat('seatP',P_P,.42); seat('seatG',G_P,.42)
u,v=desk(T,P_P,.29,('rotor','gear','light','bays','sas','flares','auto','hatchP'),place); desk(T,G_P,.27,('radar','lock','eye','guns','missile','fire','guard2','hatchG'),place)
for n,p in(('P',P_P),('G',G_P)):
    x,y,z=p; box(T,(0,y-.27,z+.60),(.22,.07,.16),'seat',.025)
    c=(.27,y+.13,z-.03); cyl(T,(c[0],c[1],c[2]-.10),(c[0],c[1],c[2]),.035,'black',12); g='stick'+n; cyl(g,(0,0,0),(0,.02,.17),.014,'metal',10); cyl(g,(0,.02,.15),(0,.035,.25),.020,'rubber',10); box(g,(0,.040,.255),(.035,.03,.03),'black',.006); cyl(g,(.0,.055,.262),(.0,.060,.264),.006,'orange',8); place[g]=[c,[1,0,0,0]]
    cyl(T,(-.27,y-.02,z-.08),(-.27,y+.20,z+.06),.016,'metal',10); cyl(T,(-.27,y+.18,z+.05),(-.27,y+.27,z+.10),.021,'rubber',10)     # collective
    for q in(1,-1):              # side consoles: switches and dials along the shelf
        for k in range(6):
            yk=y-.12+.10*k; w=half(yk)[9]; box(T,(q*(.46 if n=='P' else .43),yk,w.z-.150),(.07,.075,.02),'dash',.004); [cyl(T,(q*((.46 if n=='P' else .43)+.018*(2*j-1)),yk,w.z-.142),(q*((.46 if n=='P' else .43)+.018*(2*j-1)),yk,w.z-.125),.007,('metal','orange','lamp')[(k+j)%3],8) for j in(0,1)]
    [box(T,(q*.10,y+.62,z-.27),(.10,.02,.14),'metal',.006,rot=('X',-30)) for q in(1,-1)]
box(T,(0,CY0+.05,1.80),(.40,.03,.03),'lamp',.004)
json.dump(dict(place=place,u=tuple(u),v=tuple(v),PP=P_P,PG=G_P),open(H+'/cockpit.json','w')); finishplace(place)
finish('cockpit',2048,H,samples=10,ao=.3,bevel=.008,scale={g:2.0 for g in place})
