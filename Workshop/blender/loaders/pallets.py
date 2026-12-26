import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']
from kit import *; from dims import pallets as D
start()
for g in 'SMLB':
    (w,l,h),(W,L,T)=getattr(D,g); xs=(-W/2+.09,0,W/2-.09); e=L/2-.10
    ys={'S':(-e,0,e),'M':(-e,-.85,.85,e),'L':(-e,-L/4-.1,-.80,.80,L/4+.1,e),'B':(-e,-3.75,-2.3,-.80,.80,2.3,3.75,e)}[g]
    for x in xs:
        [box(g,(x,y,.085),(.16,.18,.11),'wood',.006) for y in ys]; box(g,(x,0,.015),(.16,L,.03),'wood',.004)
    k=int(L/.17); [box(g,(0,-L/2+(i+.5)*L/k,.17),(W-.06,L/k-.018,.06),'wood' if i%3 else 'wood2',.006) for i in range(k)]
    n={'S':2,'M':3,'L':4,'B':6}[g]
    for s in(1,-1):
        X=s*(W/2-.02); box(g,(X,0,.185),(.04,L,.10),'paint',.008); box(g,(0,s*(L/2-.02),.185),(W-.08,.04,.10),'paint',.008)
        for y in np.linspace(-L/2+.45,L/2-.45,n): box(g,(X+s*.014,y,.185),(.03,.13,.07),'metal',.006); cyl(g,(X+s*.032,y-.045,.185),(X+s*.032,y+.045,.185),.018,'dark',8)      # strap winches
        for t in(1,-1): box(g,(s*(W/2-.05),t*(L/2-.05),.215),(.11,.11,.06),'orange',.01); lathe(g,[(-.012,.035),(-.012,.018),(.012,.018),(.012,.035),(-.012,.035)],'metal',10,'X',(s*(W/2-.05),t*(L/2-.05),.265))
        box(g,(0,s*(L/2-.02),.30),(.86,.03,.17),'paint',.008); box('sign'+g,(0,s*(L/2-.003),.30),(.78,.012,.13),'white',.004)        # end stop with the stencil
finish('pallets',2048,H,samples=12,away={p+k:(i*4,0,0) for i,k in enumerate('SMLB') for p in('','sign')},scale={'sign'+k:4 for k in 'SMLB'})
