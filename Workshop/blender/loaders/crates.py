import sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']
from kit import *; from dims import crates as D
start()
for g,((w,l,h),(W,L,T)) in(('S',D.S),('M',D.M),('L',D.L)):
    xs=(-W/2+.09,0,W/2-.09); n=3 if L<3 else 4 if L<5 else 5; ys=np.linspace(-L/2+.10,L/2-.10,n)
    if n==4: ys=np.array([-L/2+.10,-.85,.85,L/2-.10])
    if n==5: ys=np.array([-L/2+.10,-L/4-.1,-.80,.80,L/4+.1,L/2-.10])
    for x in xs:
        [box(g,(x,y,.085),(.16,.18,.11),'wood',.006) for y in ys]; box(g,(x,0,.015),(.16,L,.03),'wood',.004)
    k=int(L/.17); [box(g,(0,-L/2+(i+.5)*L/k,.17),(W,L/k-.018,.06),'wood' if i%3 else 'wood2',.006) for i in range(k)]
    # steel frame: corner posts, top rails, ends with slats
    for sx in(1,-1):
        X=sx*(W/2-.035)
        for y in ([-L/2+.035,L/2-.035]+([0] if L>4 else [])+([-L/4,L/4] if L>6 else [])): box(g,(X,y,(T+.2)/2),(.07,.07,T-.2),'paint',.008)
        box(g,(X,0,T-.035),(.06,L-.1,.07),'paint',.008); box(g,(X,0,.235),(.06,L-.1,.07),'paint',.008); 
        if L<3: box(g,(X,0,(T+.2)/2),(.03,L-.1,.045),'metal',.004)
        a=[-L/2+.07,0,L/2-.07] if L<5 else [-L/2+.07,-L/4,0,L/4,L/2-.07]
        if L>4: [cyl(g,(X,p,.27),(X,q,T-.07),.012,'metal',6) if i%2 else cyl(g,(X,q,.27),(X,p,T-.07),.012,'metal',6) for i,(p,q) in enumerate(zip(a,a[1:]))]
        [box(g,(sx*(W/2-.04),sy*(L/2-.04),T+.005),(.085,.085,.03),'orange',.008) for sy in(1,-1)]; [lathe(g,[(-.012,.035),(-.012,.018),(.012,.018),(.012,.035),(-.012,.035)],'metal',10,'X',(sx*(W/2-.04),sy*(L/2-.04),T+.045)) for sy in(1,-1)]
        box(g,(sx*(W/2+.001),(.52 if L>4 else .0),.62 if L<3 else .66),(.02,.62,.34 if L>3 else .30),'white',.004)        # stencil board
    for sy in(1,-1):
        Y=sy*(L/2-.03); m=5; z0,z1=.22,T-.08; [box(g,(0,Y,z0+(i+.5)*(z1-z0)/m),(W-.13,.03,(z1-z0)/m-.016),'wood' if i%2 else 'wood2',.005) for i in range(m)]; box(g,(0,Y,T-.035),(W-.1,.06,.07),'paint',.008); [box(g,(x,Y+sy*.02,(T+.2)/2),(.07,.018,T-.28),'paint',.004) for x in(-W/4,W/4)]
finish('crates',2048,H,samples=12,away={'S':(0,0,0),'M':(4,0,0),'L':(8,0,0)})
