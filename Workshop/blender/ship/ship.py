"""The destroyer's outside and rooms. arg: hull | house | top | hangar  [pv]. Ship frame: z=0 waterline, y forward."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from build import *
HERE=os.path.dirname(os.path.abspath(__file__))
_lathe=lathe
def lathe(*a,**k): k['flip']=not k.get('flip',False); return _lathe(*a,**k)
W=sys.argv[sys.argv.index('--')+1]; PV='pv' in sys.argv
w=lambda y:st(y)[1]; F1=4.06                                                      # deck edge; floor of the lower deckhouse
def mirror(P): return [(-x,y) for x,y in P[::-1]]
RB=[(3.7,-3.3),(3.7,3.9),(2.2,6.8)]; BR=RB+mirror(RB)                              # bridge outline
RH=[(w(-9)-.10,-9.0),(w(3)-.10,3.0),(3.3,8.6)]; HO=RH+mirror(RH)                   # lower deckhouse outline
STH=(-.62,.62,-2.7,.75)                                                            # hole for the stairs in the bridge floor
RAKE=lambda z:.18+1.05*max(0,min(1,(z+.75)/4.55))                                  # how far the stern reaches behind y=-42 at height z
def ty(x,z): b=max(.05,side(-42,max(z,0))); t=min(1,abs(x)/b); return -42-RAKE(z)*(1-t**6)**.5
def stern(g):
    "raked stern with rounded corners, boat door, mooring ports, ladder"
    H_=half(-42); T_=[math.copysign(1-(1-abs(a))**2.2,a) for a in lin(-1,1,25)]; cor=lambda t:(1-abs(t)**6)**.5
    grid(g,[[(t*x,-42-RAKE(z)*cor(t),z) for t in T_] for x,z in H_],'hull',flip=False,sharp=40)
    x,z=H_[-1]; top=[(t*x,-42-RAKE(z)*cor(t),z) for t in T_]; grid(g,[[(q[0],-42,z) for q in top],top],'deck',flip=True)
    for a,b in((-.75,1.4),(1.4,3.8)): col(g,'stern',[(t*side(-42,max(0,z_)),-42-RAKE(z_)*cor(t),z_) for t in(-1,-.9,-.6,.6,.9,1) for z_ in(a,b)]+[(t*side(-42,max(0,z_)),-42,z_) for t in(-1,1) for z_ in(a,b)])
    lean=math.degrees(math.atan(1.05/4.55)); on=lambda x,z,o=0:(x,ty(x,z)-o,z)
    bx_=lambda x,z,sx,sz,o,d,id,bv=.02:box(g,on(x,z,o),(sx,d,sz),id,bv,rot=('X',lean))
    # boat door: frame, ribbed leaf, hinges, lamps
    bx_(0,1.62,3.7,1.96,.02,.10,'dark'); bx_(0,1.62,3.36,1.68,.05,.10,'door'); [bx_(q,1.62,.10,1.60,.12,.07,'grey',.012) for q in(-1.4,-.7,0,.7,1.4)]; [bx_(0,q,3.30,.09,.12,.06,'grey',.012) for q in(1.1,1.62,2.14)]
    [bx_(q,.66,.22,.20,.13,.14,'dark') for q in(-1.3,-.45,.45,1.3)]; bx_(0,2.70,3.9,.12,.10,.22,'grey',.03); [bx_(q,3.12,.24,.14,.08,.14,'lamp') for q in(-1.8,1.8)]
    for q in(1,-1):
        bx_(q*3.35,2.62,1.62,.92,.03,.12,'grey',.05); bx_(q*3.35,2.62,1.36,.68,.075,.06,'black',.02); [cyl(g,on(q*3.35+k,2.30,.13),on(q*3.35+k,2.94,.13),.055,'metal',10) for k in(-.40,.40)]; cyl(g,on(q*3.35-.6,2.32,.12),on(q*3.35+.6,2.32,.12),.05,'metal',10)
        a=on(q*2.3,.35,.10); b=on(q*2.3,3.72,.10); [cyl(g,(a[0]+k,a[1],a[2]),(b[0]+k,b[1],b[2]),.022,'white',6) for k in(-.17,.17)]; [cyl(g,on(q*2.3-.17,h_,.10),on(q*2.3+.17,h_,.10),.016,'white',6) for h_ in lin(.5,3.6,11)]
        cyl(g,on(q*4.35,1.55,-.05),on(q*4.35,1.55,.12),.17,'dark',14); cyl(g,on(q*4.35,1.0,-.05),on(q*4.35,1.0,.10),.11,'dark',12); bx_(q*4.45,3.35,.16,.16,.02,.14,'lamp')
    # rubbing band and deck-edge coaming round the stern, trim wedge below the water
    for z_,r_,id in((3.62,.075,'grey'),(.50,.06,'dark')):
        P=[(t*(side(-42,z_)+.02),-42-(RAKE(z_)+.02)*cor(t),z_) for t in T_]; [cyl(g,a,b,r_,id,8) for a,b in zip(P,P[1:]) if math.dist(a,b)>.01]
    loft(g,[[(q,-42.0,-.70),(q,-43.0,-.86),(q,-43.0,-.78),(q,-42.0,-.45)] for q in(-3.6,3.6)],'hull',cap0=True,cap1=True)
HOLES=[(y,z) for y in(33.5,31.2,28.9,26.6,14.6,12.3,10.0,7.7,1.4,-.9,-3.2,-12.4,-14.7,-17.0,-19.3,-21.6) for z in(2.55,)]; OUT=[(22.0,1.35),(3.6,1.2),(-6.4,1.3),(-8.2,1.0),(-24.0,1.35),(-30.5,1.3)]      # portholes, pipe outlets
def hullbits(g,y0,y1):
    "portholes, outlets, strakes, doubler plates and bilge keels between two stations"
    for s in(1,-1):
        for y,z in HOLES:
            if y0+.4<y<y1-.4: x=side(y,z); cyl(g,(s*(x-.06),y,z),(s*(x+.035),y,z),.185,'grey',16); cyl(g,(s*(x+.030),y,z),(s*(x+.045),y,z),.125,'glass',14); box(g,(s*(x+.05),y,z+.21),(.10,.42,.03),'grey',.008)
        for y,z in OUT:
            if y0+.4<y<y1-.4: x=side(y,z); cyl(g,(s*(x-.08),y,z),(s*(x+.07),y,z),.15,'grey',14,r2=.13); cyl(g,(s*(x+.069),y,z),(s*(x+.074),y,z),.10,'black',12)
        a,b=max(y0,-41.6),min(y1,30.0)                                          # rubbing strake
        if b>a:
            Y=lin(a,b,max(2,round((b-a)/1.6))+1); R=[[(s*(side(y,z)+o),y,z) for z,o in((3.02,-.01),(2.99,.085),(2.87,.085),(2.82,-.01))] for y in Y]; loft(g,R,'grey',closed=False,flip=s<0,sharp=30)
        a,b=max(y0,-22.),min(y1,14.)                                            # bilge keel
        if b>a:
            Y=lin(a,b,max(2,round((b-a)/2))+1); f=lambda y:min(half(y),key=lambda q:abs(q[0]-.86*st(y)[2]) if q[1]<-.5 else 9); R=[]
            for y in Y: x,z=f(y); k=.42*min(1,max(.05,min(y+22,14-y)/3)); R.append([(s*(x-.03),y,z+.05),(s*(x+k*.75),y,z-k*.62),(s*(x-.03),y,z-.05)])
            loft(g,R,'hull',flip=s>0,cap0=True,cap1=True,sharp=20)
        for y,z,L_,h_ in((24.2,1.9,2.2,.9),(4.8,1.75,2.6,1.0),(-11.5,1.6,1.6,.9),(-27.8,2.0,2.0,1.0)):
            if y0<y-L_/2 and y+L_/2<y1: R=[[(s*(side(y+q,z+v)+.022),y+q,z+v) for v in lin(-h_/2,h_/2,4)] for q in lin(-L_/2,L_/2,5)]; loft(g,R,'hull',closed=False,flip=s<0,sharp=20)
if W=='hull':
    for k,nm in enumerate(NAMES):
        y1,y0=CUT[k],CUT[k+1]; g=nm; n=max(4,round((y1-y0)/(.75 if nm=='Bow' else 1.25))); ys=lin(y1 if nm!='Bow' else 41.98,y0,n+1); R=[]
        for y in ys: H=half(y); R.append([(-x,y,z) for x,z in H[::-1]]+[(x,y,z) for x,z in H[1:]])
        grid(g,R,'hull',sharp=40)
        grid(g,[[(x*w(y),y,deck(y)) for x in lin(-1,1,9)] for y in ys],'deck',flip=True)
        for i,f in((0,False),(-1,True)):                                          # closed ends
            y=ys[i]; H=half(y); (nm=='Stern' and i==-1) or grid(g,[[(-x,y,z) for x,z in H],[(x,y,z) for x,z in H]],'bulk',flip=f)
        m=max(2,round((y1-y0)/6)); Y=lin(ys[0],y0,m+1)
        for a,b in zip(Y,Y[1:]):
            for lo in(0,1): col(g,'hull',[(s*x,y,z) for y in(a,(a+b)/2,b) for x,z in half(y) for s in(1,-1) if (z>=-.01)==bool(lo)])
        hullbits(g,y0,y1)
        if nm in('Bow','Fore'):
            for s in(1,-1): Y=[q for q in lin(y1,y0,9) if q<40.3 and q>8.2]; Y=([40.3] if nm=='Bow' else [18])+[q for q in Y if q<(40.2 if nm=='Bow' else 17.9)]; rail(g,[(s*(w(y)-.07),y,deck(y)) for y in Y])
        if nm=='Aft':
            for s in(1,-1): rail(g,[(s*(w(y)-.07),y,deck(y)) for y in(-13.3,-11.2,-10.05)])
        if nm=='Mid':
            for s in(1,-1): rail(g,[(s*(w(y)-.07),y,deck(y)) for y in(-9.1,-9.95)])
        if nm=='Bow':
            box(g,(0,39.2,deck(39.2)+.12),(.7,.5,.24),'white',.04); [cyl(g,(s*.75,37.6,deck(37.6)),(s*.75,37.6,deck(37.6)+.35),.22,'grey',14) for s in(1,-1)]; [cyl(g,(s*.75,37.6,deck(37.6)+.35),(s*.75,37.6,deck(37.6)+.42),.28,'dark',14) for s in(1,-1)]
            [cyl(g,(s*.75,37.4,deck(37.4)+.06),(s*.5,39.4,deck(39.4)+.06),.045,'dark',6) for s in(1,-1)]; box(g,(0,32.6,deck(32.6)+.17),(1.5,.10,.50),'grey',.02); [box(g,(s*.95,32.9,deck(32.9)+.17),(.9,.10,.50),'grey',.02,rot=('Z',-s*35)) for s in(1,-1)]      # breakwater
            for s in(1,-1): box(g,(s*(side(36.6,3.3)+.02),36.6,3.3),(.16,.8,.9),'dark',.04); cyl(g,(s*(side(36.6,3.3)+.12),36.6,3.0),(s*(side(36.6,3.3)+.12),36.6,3.9),.07,'grey',8)
        for s in(1,-1):
            for y in lin(y1-1.5,y0+1.5,4):
                if y>39 or -9<y<8.8 or -26.2<y<-13.3: continue
                d=deck(y); [cyl(g,(s*(w(y)-.42),y+q,d),(s*(w(y)-.42),y+q,d+.22),.075,'grey',10) for q in(-.18,.18)]; box(g,(s*(w(y)-.42),y,d+.02),(.24,.62,.04),'dark',.01)
        if nm=='Stern':
            for s in(1,-1):                                                      # shafts, brackets; nets round the flight deck
                cyl(g,(s*2.35,-31.0,-1.95),(s*2.35,-37.2,-2.55),.13,'bronze',12); cyl(g,(s*2.35,-30.0,-1.75),(s*2.35,-31.2,-1.96),.30,'hull',14,r2=.16); [cyl(g,(s*2.35,-36.7,-2.45),(s*(2.35+q),-36.4,-1.0),.07,'hull',8) for q in(-.8,.8)]; lathe(g,[(-37.35,.20),(-36.3,.24),(-36.0,.14)],'hull',14,'Y',(s*2.35,0,-2.48))
                for y in lin(-27.2,-41,9): cyl(g,(s*w(y),y,3.72),(s*(w(y)+1.0),y,3.95),.025,'white',6)
                Y=lin(-27.2,-41,9); [grid(g,[[(s*(w(y)+.02),y,3.74) for y in Y],[(s*(w(y)+1.0),y,3.96) for y in Y]],'net',flip=f) for f in(True,False)]; col(g,'net',[(s*(w(y)+q),y,z) for y in(-27.2,-41) for q,z in((0,3.6),(1.0,3.86),(0,3.74),(1.0,3.96))])
            stern(g)
    for s,g in((1,'propR'),(-1,'propL')):
        lathe(g,[(-.42,.02),(-.30,.15),(0,.24),(.28,.22)],'bronze',16,'Y')
        for i in range(5):
            a=2*math.pi*i/5; bm=bmesh.new(); P=[]
            for r,c,t in((.18,.20,.9),(.5,.36,.62),(.85,.42,.42),(1.12,.30,.32),(1.25,.06,.28)):
                row=[]
                for q in(-1,0,1): u=q*c*math.cos(t)*s; v=q*c*math.sin(t); row.append(bm.verts.new((r*math.cos(a)-u*math.sin(a),v+(.03 if q==0 else 0),r*math.sin(a)+u*math.cos(a))))
                P.append(row)
            for p,q in zip(P,P[1:]):
                for j in(0,1): bm.faces.new([p[j],p[j+1],q[j+1],q[j]])
            b2=bm.copy(); bmesh.ops.reverse_faces(b2,faces=b2.faces); add(g,bm,'bronze'); add(g,b2,'bronze')
    for x,g in((0,'rudder'),): loft(g,[[(t*1.0,-a*c+c*.28,z) for a,t in((0,0),(.12,.085),(.35,.115),(.7,.06),(1,.0),(.7,-.06),(.35,-.115),(.12,-.085))] for z,c in((-.75,1.9),(-1.6,1.8),(-3.0,1.4))],'hull',cap0=True,cap1=True)
    d='Dome'; lathe(d,[(-4.6,.05),(-3.4,.55),(-1.6,.98),(.6,1.12),(2.0,1.02),(3.1,.72),(3.75,.30),(3.9,.02)],'dome',28,'Y',(0,0,0)); col(d,'dome',[(r*math.cos(a),u,r*math.sin(a)) for u,r in((-4.6,.05),(-1.6,.98),(.6,1.12),(2.6,.9),(3.9,.02)) for a in lin(0,6.283,13)])
    loft(d,[[(-.55,-3.6,z),(.55,-3.6,z),(.7,0,z),(.35,2.4,z),(0,3.0,z),(-.35,2.4,z),(-.7,0,z)] for z in(.4,1.5)],'dome',cap0=True,cap1=True,sharp=50)
if W=='house':
    g='House'; ed=lambda P,i:math.dist(P[i],P[(i+1)%len(P)]); L=[ed(HO,i) for i in range(6)]; Z0=3.70; h0=F1-Z0; D=(h0,h0+1.62)
    door=lambda c,e:(c-.52,c+.52,*D,'door')
    H={1:[door(L[1]*.42,1)],3:[door(L[3]*.58,3)],5:[door(2.0,5),door(L[5]-2.0,5)],0:[(q-.24,q+.24,1.35,1.75,'win') for q in(1.8,3.2,8.0,9.4)],4:[(q-.24,q+.24,1.35,1.75,'win') for q in(L[4]-1.8,L[4]-3.2,L[4]-8.0,L[4]-9.4)],2:[]}
    P1=walls(g,HO,Z0,D1-.15,holes=H,t=.16); slab(g,inset(HO,.05),F1,.12,top='lino',bot=None); slab(g,P1,D1,.15,STH,'deck','ceil')
    walls(g,P1,D1-.15,D1,0,.14,{},'skin',None)
    for e,c in((1,L[1]*.42),(3,L[3]*.58),(5,2.0),(5,L[5]-2.0)):                       # door sills: small ramps, so nobody trips
        a,b=HO[e],HO[(e+1)%6]; ux,uy=(b[0]-a[0])/L[e],(b[1]-a[1])/L[e]; nx,ny=uy,-ux; q=lambda u,n,z:(a[0]+ux*(c+u)+nx*n,a[1]+uy*(c+u)+ny*n,z); zd=deck(q(0,.6,0)[1])
        P=[[q(u,-.2,F1) for u in(-.52,.52)],[q(u,.05,F1) for u in(-.52,.52)],[q(u,.75,zd) for u in(-.52,.52)]]; grid(g,P,'tread',flip=True); [grid(g,[[q(u,.05,F1),q(u,.75,zd)],[q(u,.05,zd-.05),q(u,.75,zd-.05)]],'dark',flip=u>0) for u in(-.52,.52)]; col(g,'sill',[p for r in P for p in r]+[q(u,-.2,F1-.2) for u in(-.52,.52)])
        # the door itself, folded back against the wall outside
        lean=lambda z:-(z-Z0)*TUMB; dd=[q(.55+u,.05+k+lean(z),z) for u in(0,1.0) for z in(F1,F1+1.60) for k in(0,.05)]; bm=bmesh.new(); [bm.verts.new(p) for p in dd]; bmesh.ops.convex_hull(bm,input=bm.verts); bm.normal_update(); add(g,bm,'door'); cyl(g,q(1.02,.08+lean(F1+.85),F1+.85),q(1.02,.16+lean(F1+.85),F1+.85),.10,'orange',12)
        box(g,q(0,-.24,F1+1.86),(.5,.5,.08),'lamp',.01)
    # inside: operations room forward, stairs in the middle, mess and bunks aft
    IW=inset(HO,.16); xw=lambda y:float(np.interp(y,[IW[0][1],IW[1][1],IW[2][1]],[IW[0][0],IW[1][0],IW[2][0]]))-(D1-.15-Z0)*TUMB*.5
    for y,(a,b) in((1.7,(1.3,2.4)),(-4.2,(-2.4,-1.3))):
        for x0,x1 in((-xw(y)-.1,a),(b,xw(y)+.1)): box(g,((x0+x1)/2,y,(F1+D1-.15)/2),(x1-x0,.10,D1-.15-F1),'panel'); bxc(g,'part',x0,x1,y-.05,y+.05,F1,D1-.15)
        box(g,((a+b)/2,y,D1-.15-.24),(b-a,.10,.48),'panel'); bxc(g,'part',a,b,y-.05,y+.05,D1-.63,D1-.15); [box(g,(q,y,(F1+D1-.63)/2),(.06,.14,D1-.63-F1),'orange',.01) for q in(a,b)]; box(g,((a+b)/2,y,D1-.62),(b-a+.06,.14,.06),'orange',.01)
    stairs(g,-.55,.55,-2.85,F1,.72,D1); rail(g,[(-.68,.70,D1),(-.68,-2.75,D1),(.68,-2.75,D1),(.68,.70,D1)],gap=1.1)
    # operations room: consoles in a horseshoe, plotting table, big wall screens
    for x,y,a in((-1.9,6.6,20),(-.65,7.1,8),(.65,7.1,-8),(1.9,6.6,-20),(-3.1,5.3,55),(3.1,5.3,-55)):
        R=Matrix.Translation((x,y,F1))@Matrix.Rotation(math.radians(a),4,'Z'); q=lambda *p:tuple(R@Vector(p)); 
        for c,s,i,t in(((0,0,.30),(1.05,.55,.60),'panel',0),((0,.16,.86),(1.05,.16,.62),'panel',-18),((0,-.10,.62),(1.02,.40,.05),'dark',12)): bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); add(g,bm,i,xf=R@Matrix.Translation(c)@Matrix.Rotation(math.radians(t),4,'X')@Matrix.Diagonal((*s,1)))
        for k in(-.26,.26): bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); add(g,bm,'screen',xf=R@Matrix.Translation((k,.065,.88))@Matrix.Rotation(math.radians(-18),4,'X')@Matrix.Diagonal((.46,.02,.40,1)))
        col(g,'console',[q(i,j,k) for i in(-.52,.52) for j in(-.28,.28) for k in(0,1.0)]); cyl(g,q(0,-.62,0),q(0,-.62,.30),.05,'dark',8); cyl(g,q(0,-.62,.30),q(0,-.62,.36),.20,'seat',14)
    cyl(g,(0,4.0,F1),(0,4.0,F1+.55),.35,'panel',16); cyl(g,(0,4.0,F1+.55),(0,4.0,F1+.62),.75,'dark',24); cyl(g,(0,4.0,F1+.62),(0,4.0,F1+.635),.68,'screen',24); bxc(g,'table',-.55,.55,3.45,4.55,F1,F1+.62)
    # mess: tables, benches, galley, bunks
    for s in(1,-1):
        box(g,(s*3.3,-6.4,F1+.52),(1.5,.70,.05),'cream',.01); cyl(g,(s*3.3,-6.4,F1),(s*3.3,-6.4,F1+.5),.06,'metal',8); bxc(g,'table',s*2.55,s*4.05,-6.75,-6.05,F1,F1+.55); [box(g,(s*3.3,-6.4+q,F1+.28),(1.5,.28,.08),'seat',.02) for q in(-.62,.62)]
        for z in(.35,1.15): box(g,(s*(xw(-2)-.45),-1.4,F1+z),(.80,1.8,.14),'bunk',.03); box(g,(s*(xw(-2)-.45),-.62,F1+z+.10),(.6,.3,.10),'cream',.03); box(g,(s*(xw(-2)-.86),-1.4,F1+z+.02),(.04,1.8,.22),'orange',.01)
        bxc(g,'bunk',s*(xw(-2)-.88),s*(xw(-2)-.02),-2.35,-.45,F1,F1+1.35); [box(g,(s*(xw(-2)-.86),y,F1+.75),(.05,.05,1.5),'metal') for y in(-2.32,-.48)]
        [box(g,(s*2.9,y,D1-.17),(.22,1.4,.05),'lamp',.01) for y in(-6.6,-1.0,4.2)]
    box(g,(0,-4.52,F1+.42),(2.2,.5,.84),'cream',.02); box(g,(0,-4.52,F1+.86),(2.24,.54,.04),'metal',.01); box(g,(0,-4.40,F1+1.55),(2.2,.30,.5),'cream',.02); bxc(g,'galley',-1.1,1.1,-4.78,-4.25,F1,F1+.88)
    # the bridge
    g='Bridge'; h=D2-.15-D1; B=[ed(BR,i) for i in range(6)]; win=lambda n,L,a=.16,b=.12:[(a+(L-2*a+b)/n*i,a+(L-2*a+b)/n*(i+1)-b,.70,1.48,'win') for i in range(n)]
    dy=.9; HB={2:win(5,B[2]),1:win(3,B[1]),3:win(3,B[3]),0:[(dy+3.3-.5,dy+3.3+.5,.0,1.62,'door')]+[(a+5.0,b+5.0,c,d,k) for a,b,c,d,k in win(2,B[0]-5.0)],4:[(B[4]-dy-3.3-.5,B[4]-dy-3.3+.5,.0,1.62,'door')]+win(2,B[4]-5.0),5:[(B[5]/2+1.0,B[5]/2+2.0,.0,1.62,'door')]}
    P2=walls(g,BR,D1,D2-.15,holes=HB,t=.14); slab(g,P2,D2,.15,None,'deck','ceil'); walls(g,P2,D2-.15,D2,0,.14,{},'skin',None)
    q=inset(BR,-.10); grid(g,[[(*p,D1+.62-.0) for p in [(x-(0),y) for x,y in inset(BR,.62*TUMB-.05)][1:5]],[(*p,D1+.66) for p in inset(BR,.62*TUMB-.05)[1:5]]],'dark')      # sill under the windows
    # helm desk along the front windows, captain's chairs, chart table
    for x0,x1,y,a in((-1.75,1.75,5.85,0),): 
        box(g,(0,y,D1+.30),(3.5,.45,.60),'panel',.02); box(g,(0,y-.08,D1+.62),(3.56,.62,.05),'dark',.01,rot=('X',8)); [box(g,(-1.4+.7*i,y+.02,D1+.69),(.56,.30,.03),'screen',.006,rot=('X',30)) for i in range(5)]; bxc(g,'helm',-1.78,1.78,y-.32,y+.24,D1,D1+.66)
    for x in(-1.05,1.05): cyl(g,(x,4.7,D1),(x,4.7,D1+.36),.07,'dark',10); box(g,(x,4.7,D1+.40),(.52,.50,.10),'seat',.03); box(g,(x,4.46,D1+.76),(.50,.10,.66),'seat',.03,rot=('X',8)); [box(g,(x+q,4.7,D1+.60),(.06,.40,.05),'orange',.01) for q in(-.28,.28)]; bxc(g,'chair',x-.26,x+.26,4.42,4.95,D1,D1+.45)
    cyl(g,(0,5.35,D1),(0,5.35,D1+.62),.05,'metal',8); lathe(g,[(5.25,.20),(5.225,.175),(5.20,.20),(5.225,.225),(5.25,.20)],'dark',20,'Y',(0,0,D1+.70)); [cyl(g,(0,5.225,D1+.70),(.2*math.cos(k*2.09+.5),5.225,D1+.70+.2*math.sin(k*2.09+.5)),.012,'metal',6) for k in range(3)]
    for s in(1,-1): box(g,(s*2.55,2.6,D1+.38),(.9,1.3,.76),'cream',.02) if s>0 else box(g,(s*2.75,2.6,D1+.62),(.55,1.3,1.24),'panel',.02); bxc(g,'cab',s*2.1 if s>0 else -3.05,s*3.0 if s>0 else -2.45,1.95,3.25,D1,D1+.8)
    box(g,(2.55,2.6,D1+.77),(.8,1.2,.02),'screen'); [box(g,(-2.465,2.15+.45*i,D1+.85),(.015,.38,.55),'screen' if i!=1 else 'dark',.004) for i in range(3)]
    [box(g,(x,y,D2-.18),(.9,.16,.05),'lamp',.01) for x in(-1.4,1.4) for y in(-1.8,1.2,4.2)]
    for s in(1,-1):                                                               # lookout decks beside the bridge
        E=[(s*(P1[0][0]-.08),-8.7,D1),(s*(P1[1][0]-.08),2.9,D1),(s*(P1[2][0]-.06),8.0,D1)]; rail(g,E); box(g,(s*(P1[1][0]-.32),2.0,D1+.62),(.10,.10,1.0),'grey',.01); cyl(g,(s*(P1[1][0]-.32),1.75,D1+1.15),(s*(P1[1][0]-.32),2.30,D1+1.15),.10,'dark',12)
    rail(g,[(-P1[2][0]+.06,8.0,D1),(P1[2][0]-.06,8.0,D1)]); rail(g,[(-P1[0][0]+.08,-8.7,D1),(P1[0][0]-.08,-8.7,D1)])
def fit(g,poly,Z0,lean=TUMB):
    "returns a function that places boxes and pipes on a leaning wall: edge, metres along, height"
    def at(e,u,z,o=0):
        P=inset(poly,(z-Z0)*lean); a,b=poly[e],poly[(e+1)%len(poly)]; L_=math.dist(a,b); d=((b[0]-a[0])/L_,(b[1]-a[1])/L_); n=(d[1],-d[0]); k=(z-Z0)*lean; return (a[0]+d[0]*u+n[0]*(o-k),a[1]+d[1]*u+n[1]*(o-k),z)
    def plate_(e,u,z,su,sz,o,d_,id,bv=.015):
        a=Vector(at(e,u-su/2,z-sz/2,o)); b=Vector(at(e,u+su/2,z-sz/2,o)); c=Vector(at(e,u-su/2,z+sz/2,o)); U_=(b-a).normalized(); V__=(c-a).normalized(); N_=U_.cross(V__).normalized(); M_=Matrix((U_,V__,N_)).transposed().to_4x4(); M_.translation=Vector(at(e,u,z,o)); bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1)
        for v in bm.verts: v.co=Vector((v.co.x*su,v.co.y*sz,v.co.z*d_))
        if bv: bmesh.ops.bevel(bm,geom=bm.edges[:],offset=min(bv,d_*.4),segments=1,affect='EDGES',profile=.5)
        add(g,bm,id,xf=M_)
    return at,plate_
def vent_(pl,e,u,z,su,sz): pl(e,u,z,su+.12,sz+.12,.02,.07,'grey'); pl(e,u,z,su,sz,.045,.05,'black',.005); [pl(e,u,z-sz/2+(i+.5)*sz/5,su,.045,.075,.03,'grey',.006) for i in range(5)]
def pipe_(g,at,e,u,z0,z1,r=.035,id='grey'): cyl(g,at(e,u,z0,.07),at(e,u,z1,.07),r,id,8); [cyl(g,at(e,u,q,-.02),at(e,u,q,.07),r*1.5,'dark',8) for q in lin(z0+.12,z1-.12,3)]
def rung_(g,at,e,u,z0,z1): [cyl(g,at(e,u+k,z0,.11),at(e,u+k,z1,.11),.020,'white',6) for k in(-.17,.17)]; [cyl(g,at(e,u-.17,q,.11),at(e,u+.17,q,.11),.015,'white',6) for q in lin(z0+.12,z1-.08,max(3,round((z1-z0)/.27)))]
def rafts(g,x,ys,z):
    for y in ys:
        s=1 if x>0 else -1; cyl(g,(x,y-.42,z+.42),(x,y+.42,z+.42),.25,'white',16); [cyl(g,(x,y+q,z+.42),(x,y+q+.05,z+.42),.262,'dark',16) for q in(-.27,.0,.22)]; [box(g,(x,y+q,z+.10),(.50,.06,.20),'grey',.01) for q in(-.27,.27)]
    col(g,'raft',[(x+a,y,z+c) for a in(-.27,.27) for y in(ys[0]-.45,ys[-1]+.45) for c in(0,.68)])
if W=='house':
    at,pl=fit('House',HO,3.70); g='House'
    for e in(0,4):
        L_=L[e]; q=(lambda u:u) if e==0 else (lambda u:L_-u)
        [vent_(pl,e,q(u),4.55,.9,.5) for u in(5.6,11.0)]; [pipe_(g,at,e,q(u),3.95,6.15) for u in(4.3,4.45,7.1)]; rung_(g,at,e,q(6.55),3.85,6.35); [pl(e,q(u),z,.55,.42,.05,.12,'grey',.03) for u,z in((.75,4.7),(2.5,4.35),(10.3,5.7))]
        [pl(e,q(u),6.02,.26,.16,.07,.16,'lamp',.02) for u in(2.5,8.7)]; pl(e,q(6.0),6.20,11.6,.07,.03,.08,'grey',.02)
    for e,m_ in((1,1),(3,-1)):
        L_=L[e]; q=(lambda u:u) if m_>0 else (lambda u:L_-u); vent_(pl,e,q(L_*.78),4.75,.7,.55); pipe_(g,at,e,q(L_*.66),4.2,6.15); pl(e,q(L_*.42),6.02,.26,.16,.07,.16,'lamp',.02); pl(e,q(L_*.16),4.75,.6,.8,.05,.16,'orange',.03)
    vent_(pl,2,L[2]*.28,5.0,1.1,.6); vent_(pl,2,L[2]*.72,5.0,1.1,.6); pl(2,L[2]/2,5.0,.7,.9,.03,.08,'door',.02)
    vent_(pl,5,L[5]/2,4.75,1.4,.6); [pipe_(g,at,5,L[5]/2+k,4.0,6.15) for k in(-1.15,-1.0,1.05)]
    rafts(g,-4.35,(-7.7,-6.7,-5.7,-4.7),D1); rafts(g,4.35,(-4.9,-3.9),D1)
    # small boat on its cradle with a davit, starboard side
    X0,Y0,Z_=4.15,-7.15,D1; R=[]
    for y,w_,k in((1.45,.04,.30),(1.15,.26,.14),(.5,.42,.04),(-1.2,.44,.0),(-1.35,.42,.02)): R.append([(X0-w_,Y0+y,Z_+.62),(X0-w_*.8,Y0+y,Z_+.36),(X0,Y0+y,Z_+.22+k),(X0+w_*.8,Y0+y,Z_+.36),(X0+w_,Y0+y,Z_+.62)])
    loft(g,R,'dark',cap0=True,cap1=True,flip=True,sharp=30)
    for s in(1,-1): P=[(X0+s*w_,Y0+y,Z_+.66+k*.4) for y,w_,k in((1.45,.02,.30),(1.15,.27,.14),(.5,.44,.04),(-1.35,.45,0))]; [cyl(g,a,b,.105,'orange',10) for a,b in zip(P,P[1:])]
    box(g,(X0,Y0-.35,Z_+.78),(.30,.34,.36),'grey',.03); box(g,(X0,Y0-1.42,Z_+.72),(.26,.20,.44),'black',.04); [box(g,(X0,Y0+q,Z_+.13),(.7,.08,.26),'grey',.01) for q in(-.8,.6)]
    cyl(g,(3.0,-8.35,Z_),(3.0,-8.35,Z_+1.7),.075,'white',10); cyl(g,(3.0,-8.35,Z_+1.7),(4.15,-7.15,Z_+2.0),.055,'white',10); cyl(g,(4.15,-7.15,Z_+2.0),(4.15,-7.15,Z_+.95),.012,'dark',6); col(g,'boat',[(X0+a,Y0+b,Z_+c) for a in(-.55,.55) for b in(-1.5,1.4) for c in(0,.85)])
    at,pl=fit('Bridge',BR,D1); g='Bridge'
    for e in(0,4):
        L_=B[e]; q=(lambda u:u) if e==0 else (lambda u:L_-u); vent_(pl,e,q(.95),D1+1.1,.8,.6); vent_(pl,e,q(2.2),D1+1.1,.8,.6); pipe_(g,at,e,q(2.95),D1+.2,D1+2.35); pl(e,q(3.6),D1+2.30,.26,.16,.07,.16,'lamp',.02)
    rung_(g,at,5,B[5]*.22,D1+.1,D1+2.4); vent_(pl,5,B[5]*.40,D1+1.2,.8,.6)
    [pl(e,B[e]/2,D1+1.72,B[e]*.94,.05,.05,.12,'dark',.01) for e in(1,2,3)]
if W=='top':
    g='Mast'; R3=[(3.0,-2.6),(3.0,2.4),(1.7,5.0)]; T3=R3+mirror(R3); z=D2; zt=11.7; P=walls(g,T3,z,zt,lean=TUMB,t=.1,inn=None); slab(g,P,zt,.12,None,'deck',None,colid=False); col(g,'block',[(*p,z) for p in T3]+[(*p,zt) for p in P])
    for e in(1,3,0,4):                                                            # flat radar faces, eight-sided
        a,b=T3[e],T3[(e+1)%6]; L=math.dist(a,b); u=Vector((b[0]-a[0],b[1]-a[1],0))/L; n=Vector((u.y,-u.x,-0)); n.z=TUMB; n.normalize(); v=n.cross(u); c=Vector(((a[0]+b[0])/2,(a[1]+b[1])/2,(z+zt)/2))-Vector((u.y,-u.x,0))*TUMB*(zt-z)/2; r=.98
        for k,d,i in((1.0,.05,'grey'),(.86,.07,'array')):
            ring=[tuple(c+(u*math.cos(math.pi/8+q*math.pi/4)+v*math.sin(math.pi/8+q*math.pi/4))*r*k+n*d) for q in range(8)]; base=[tuple(Vector(p)-n*(d+.05)) for p in ring]; loft(g,[base,ring],i,cap1=True,sharp=30)
    RM=[(1.05,-1.2),(1.05,1.0),(.55,1.8)]; TM=RM+mirror(RM); P=walls(g,TM,zt,15.2,lean=math.tan(math.radians(7)),t=.1,inn=None); slab(g,P,15.2,.1,None,'dark',None,colid=False); col(g,'mast',[(*p,zt) for p in TM]+[(*p,15.2) for p in P])
    cyl(g,(0,0,15.2),(0,0,19.2),.16,'dark',12,r2=.07); [cyl(g,(-s,-.1,zz),(s,-.1,zz),.05,'dark',8) for s,zz in((2.4,16.3),(1.3,17.6))]; [cyl(g,(q,-.1,16.3),(q,-.1,17.0),.03,'white',6) for q in(-2.3,-1.2,1.2,2.3)]; lathe(g,[(18.0,.30),(18.05,.62),(18.15,.62),(18.2,.30)],'grey',20,'Z'); cyl(g,(0,0,19.2),(0,0,19.6),.12,'white',12)
    sph=lambda x,y,zz,r,i='white':(cyl(g,(x,y,zz),(x,y,zz+r*.6),r*.55,'grey',14),lathe(g,[(zz+r*.6+r-r*math.cos(k*math.pi/8),max(.002,r*math.sin(k*math.pi/8))) for k in range(9)],i,20,'Z',(x,y,0)))
    [sph(s*2.0,-1.4,zt,.55) for s in(1,-1)]; [sph(s*1.75,2.2,zt,.36) for s in(1,-1)]; box('radar',(0,0,.22),(2.1,.22,.44),'grey',.03); box('radar',(0,.12,.22),(2.0,.03,.36),'array',.005); cyl('radar',(0,0,-.12),(0,0,.05),.12,'dark',12); cyl(g,(0,1.15,15.2-.02),(0,1.15,15.45),.16,'grey',12)
    g='Stack'; S0=[(2.4,-8.4),(2.4,-4.6)]; SK=[(2.4,-8.4),(2.4,-4.6),(-2.4,-4.6),(-2.4,-8.4)]; P=walls(g,SK,D1,9.9,lean=[TUMB,.10,TUMB,.24],t=.1,inn=None); slab(g,P,9.9,.1,None,'dark',None,colid=False); col(g,'stack',[(*p,D1) for p in SK]+[(*p,9.9) for p in P])
    for s in(1,-1): box(g,(s*(2.4-TUMB*2.7+.01),-6.3,9.15),(.06,2.5,.8),'dark',.01,rot=('Y',-s*8)); [box(g,(s*(2.4-TUMB*2.7+.035),-6.3+q,9.15),(.05,.05,.8),'grey',rot=('Y',-s*8)) for q in(-.8,0,.8)]; lathe(g,[(9.85,.62),(10.25,.60),(10.25,.50),(9.75,.48)],'black',22,'Z',(s*.85,-6.0,0)); lathe(g,[(9.9,.48),(9.9,.001)],'black',22,'Z',(s*.85,-6.0,0))
if W=='hangar':
    g='Hangar'; HR=[(w(-26)-.10,-25.6),(w(-14)-.10,-13.6)]; HP=HR+mirror(HR); L=[math.dist(HP[i],HP[(i+1)%4]) for i in range(4)]; Z0=3.70; ZT=7.6; F=3.90; D=(F-Z0,F-Z0+1.62)
    HH={1:[(L[1]/2+s*3.4-.52,L[1]/2+s*3.4+.52,*D,'door') for s in(-1,1)],3:[(L[3]/2-2.5,L[3]/2+2.5,F-Z0,F-Z0+2.9,'door')]}; P=walls(g,HP,Z0,ZT-.15,lean=[TUMB,.07,TUMB,.05],holes=HH,t=.18); slab(g,inset(HP,.05),F,.12,top='lino',bot=None); slab(g,P,ZT,.15,None,'deck','ceil'); walls(g,P,ZT-.15,ZT,0,.14,{},'skin',None)
    for s in(1,-1): c=s*3.4; col(g,'sill',[(c+q,y,z) for q in(-.52,.52) for y,z in((-13.75,F),(-13.0,3.80),(-13.75,F-.15))]); grid(g,[[(c+q,-13.75,F) for q in(-.52,.52)],[(c+q,-13.0,3.805) for q in(-.52,.52)]],'tread')
    col(g,'sill',[(q,y,z) for q in(-2.5,2.5) for y,z in((-25.4,F),(-26.2,3.80),(-25.4,F-.15))]); grid(g,[[(q,-25.4,F) for q in(-2.5,2.5)],[(q,-26.2,3.805) for q in(-2.5,2.5)]],'tread',flip=True)
    [box(g,(s*2.2,y,ZT-.17),(.30,2.2,.05),'lamp',.01) for s in(1,-1) for y in(-23,-19.5,-16)]; [box(g,(0,y,ZT-.24),(9.2,.16,.2),'frame',.02) for y in(-24,-21.2,-18.4,-15.6)]
    for s in(1,-1): box(g,(s*4.75,-20,F+.45),(.7,5.0,.9),'cream',.03); bxc(g,'bench',s*4.4,s*5.1,-22.5,-17.5,F,F+.9); [box(g,(s*4.395,-22+i,F+.45),(.015,.85,.75),'orange' if i%2 else 'grey',.004) for i in range(5)]
    for i in range(9): box('hdoor',(0,0,.17+.322*i),(4.96,.08,.315),'door',.012)
    rail(g,[(P[0][0]-.08,P[0][1]+.1,ZT),(P[1][0]-.08,P[1][1]-.1,ZT),(P[2][0]+.08,P[2][1]-.1,ZT),(P[3][0]+.08,P[3][1]+.1,ZT),(P[0][0]-.08,P[0][1]+.1,ZT)])
    SK=[(1.9,-17.2),(1.9,-14.6),(-1.9,-14.6),(-1.9,-17.2)]; Q=walls(g,SK,ZT,10.2,lean=[TUMB,.12,TUMB,.12],t=.1,inn=None); slab(g,Q,10.2,.1,None,'dark',None,colid=False); col(g,'stack',[(*p,ZT) for p in SK]+[(*p,10.2) for p in Q]); [(lathe(g,[(10.15,.5),(10.5,.48),(10.5,.4),(10.05,.38)],'black',20,'Z',(s*.7,-15.9,0)),lathe(g,[(10.2,.38),(10.2,.001)],'black',20,'Z',(s*.7,-15.9,0))) for s in(1,-1)]
    for s in(1,-1): cyl(g,(s*3.6,-15.2,ZT),(s*3.6,-15.2,ZT+.4),.30,'grey',14); lathe(g,[(ZT+.4+.6-.6*math.cos(k*math.pi/8),max(.002,.6*math.sin(k*math.pi/8))) for k in range(9)],'white',20,'Z',(s*3.6,-15.2,0))
if W=='hangar':
    at,pl=fit(g,HP,3.70)
    for e in(0,2):
        L_=L[e]; q=(lambda u:u) if e==0 else (lambda u:L_-u); [vent_(pl,e,q(u),4.75,1.0,.6) for u in(1.6,6.2,10.8)]; [vent_(pl,e,q(u),6.6,.7,.4) for u in(3.9,8.5)]; [pipe_(g,at,e,q(u),3.95,7.3) for u in(3.0,3.15,7.6,9.9)]; rung_(g,at,e,q(5.0),3.85,7.55); [pl(e,q(u),7.05,.26,.16,.07,.16,'lamp',.02) for u in(2.2,6.2,10.2)]; [pl(e,q(u),5.75,.5,.42,.05,.12,'grey',.03) for u in(2.3,9.2)]
    for q in(1,-1): vent_(pl,3,L[3]/2+q*3.7,5.0,.8,.6) if 0 else None
    rafts(g,4.35,(-24.4,-23.4,-22.4,-21.4),ZT); rafts(g,-4.35,(-24.4,-23.4,-22.4,-21.4),ZT)
    for x_,y_ in((0,-19.4),(1.6,-20.6),(-1.6,-20.6)): cyl(g,(x_,y_,ZT),(x_,y_,ZT+.42),.16,'grey',12); cyl(g,(x_,y_,ZT+.42),(x_,y_,ZT+.54),.30,'grey',14,r2=.22); col(g,'cowl',[(x_+a,y_+b,ZT+c) for a in(-.25,.25) for b in(-.25,.25) for c in(0,.54)])
json.dump(COL,open(f'{HERE}/col_{W}.json','w'))
for g,l in OBJ.items(): print('SHIP',g,sum(len(o.data.polygons) for o in l),'faces',len(COL.get(g,[])),'colliders')
if PV:
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]; len(l)>1 and bpy.ops.object.join(); l[0].name=g
    bpy.ops.wm.save_as_mainfile(filepath=f'{HERE}/pv_{W}.blend'); sys.exit()
AW={'hull':{'propR':(14,0,0),'propL':(18,0,0),'rudder':(22,0,0),'Dome':(0,60,0)},'house':{'Bridge':(20,0,0),'BridgeGlass':(20,0,0)},'top':{'Stack':(12,0,0),'radar':(0,14,0)},'hangar':{'hdoor':(0,14,0)}}[W]
finish(W,4096 if W in('hull','house') else 2048,HERE,samples=6,ao=.7,bevel=.02,away=AW,soft=2)
