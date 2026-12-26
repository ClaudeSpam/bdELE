import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H+'/..',H+'/../tank']; import importlib.util
def imp(n,p): s=importlib.util.spec_from_file_location(n,p); m=importlib.util.module_from_spec(s); sys.modules[n]=m; s.loader.exec_module(m); return m
imp('shape',H+'/shape.py'); from kit import *; from shape import *; from util import *
start()
g='mast'; lathe(g,[(-.02,.22),(.03,.20),(.05,.13),(HUBZ-.05,.12)],'dark',24,axis='Z'); lathe(g,[(.02,.27),(.045,.27),(.045,.10)],'metal',24,axis='Z')
g='hub'; z=HUBZ; lathe(g,[(z-.075,.0),(z-.075,.24),(z-.04,.29),(z+.04,.29),(z+.085,.20),(z+.12,.13),(z+.12,0)],'dark',30,axis='Z')
for k in range(NB):
    M=Matrix.Rotation(2*math.pi*k/NB,4,'Z')
    def bx(c,s,id,bv=.01):
        n=len(OBJ[g]); o=box(g,c,s,id,bv); o.data.transform(M)
    bx((0,.42,z),(.15,.36,.10),'metal'); bx((.085,.40,z),(.03,.32,.07),'dark'); bx((-.085,.40,z),(.03,.32,.07),'dark'); bx((0,.56,z+.005),(.20,.09,.13),'dark',.02)
    o=cyl(g,(0,HIN,z-.09),(0,HIN,z+.09),.045,'metal',12); o.data.transform(M); o=cyl(g,(.13,.30,.06),(.11,.46,z-.02),.014,'metal',8); o.data.transform(M); o=cyl(g,(-.10,.24,z),(-.15,.52,z),.028,'metal',8); o.data.transform(M)
lathe(g,[(.055,.0),(.055,.20),(.085,.20),(.085,.0)],'metal',24,axis='Z')
# one blade, root hinge at the origin, lying along +y, drooped; broad, with a swept tip
g='blade'; L=RR-HIN; droop=lambda t:-.17*t*t*(3-t)/2*1.0
def sec(t,c,sw,th,tw):
    y=t*L; a=math.radians(tw); return [((x*c+.0)*math.cos(a)-q*th*math.sin(a),y-sw,(x*c)*math.sin(a)+q*th*math.cos(a)+droop(t)) for x,q in((.30,0),(.20,.6),(.0,.65),(-.70,0),(.0,-.35),(.20,-.45))]
loft(g,[sec(-.012,.10,0,.055,0),sec(.05,.12,0,.05,6),sec(.12,.29,0,.036,8),sec(.45,.29,0,.032,5),sec(.86,.29,0,.028,2),sec(.93,.33,.02,.026,1),sec(1.0,.17,.0,.014,0)],lambda f:'tip' if f.calc_center_median().y>L*.945 else 'blade',cap0=True,cap1=True,sharp=40)
box(g,(0,.03,0),(.12,.22,.07),'metal',.015)
# --- radar dome on the mast, standing still over the turning head; its sight looks out underneath
g='dome'; z=DOME; cyl(g,(0,0,HUBZ+.10),(0,0,z-.20),.085,'dark',18); lathe(g,[(z-.225,0),(z-.225,.17),(z-.20,.24),(z-.15,.38),(z-.07,.50),(z+.0,.535),(z+.06,.525),(z+.13,.44),(z+.18,.30),(z+.205,.14),(z+.21,0)],lambda f:'dark' if f.calc_center_median().z<z-.16 else 'dome',44,axis='Z',sharp=30)
[box(g,(.20*math.cos(a),.20*math.sin(a),z-.225),(.05,.05,.04),'metal',.008) for a in(math.radians(60*k) for k in range(6))]
g='eye'; box(g,(0,.02,0),(.20,.20,.11),'dark',.025); cyl(g,(-.045,.12,0),(-.045,.130,0),.036,'lens',14); cyl(g,(.045,.12,.0),(.045,.130,.0),.024,'lensr',12)
finish('rotor',1024,H,samples=10,scale={'eye':2,'blade':.9},away={'blade':(4,-2,0),'dome':(-4,0,0),'eye':(-4,3,0),'mast':(-2,4,0)})
