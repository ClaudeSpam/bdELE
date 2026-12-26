"""Stealth destroyer model. arg: hull | house | arms  [pv]"""
import sys,os; HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE); from shared import *
W=sys.argv[sys.argv.index('--')+1]
BY0,BY1,BX,BF0,BF1,BC=BAY; bf=lambda y:BF0+(BF1-BF0)*(y-BY0)/(BY1-BY0)               # floor of the boat bay
if W=='hull':
    for k,nm in enumerate(NAMES):
        g=nm; a,b=CUT[k],CUT[k+1]; Y=stations(a,b); R=[[(-x,y,z) for x,z in half(y)[::-1]]+[(x,y,z) for x,z in half(y)] for y in Y]
        grid(g,R,'hull',sharp=12)
        Yd=[y for y in Y if y<=51]; P=[(w(y),y) for y in Yd[::-1]]+[(-w(y),y) for y in Yd]; vy=VY[0] if nm=='Mid' else VY[1] if nm=='Waist' else None
        slab(g,P,ZD,.2,(-1.55,1.55,vy-.98,vy+.98) if vy else None,'deck',None,colid=nm!='Stern')
        if vy: H_=[(-1.55,vy-.98),(1.55,vy-.98),(1.55,vy+.98),(-1.55,vy+.98),(-1.55,vy-.98)]; grid(g,[[(*p,ZD) for p in H_],[(*p,ZD-.7) for p in H_]],'dark')
        for i,f in((0,False),(-1,True)):
            y=Y[i]; H=half(y)
            if nm=='Bow' and i==0: continue
            if nm=='Stern' and i==-1:                                                        # transom with the opening for the boats
                zs=[H[0][1],H[1][1]+.01,H[2][1],BF0,H[3][1],BC,ZD]; rows=[]
                for z in zs: e=float(np.interp(z,[q[1] for q in H[1:]],[q[0] for q in H[1:]])); i_=min(BX,e*.8); rows.append([(q,y,z) for q in(-e,-i_,i_,e)])
                grid(g,rows,'hull',flip=False,skip=lambda r,c:c==1 and r in(3,4),sharp=12); continue
            grid(g,[[(-x,y,z) for x,z in H],[(x,y,z) for x,z in H]],'bulk',flip=f)
        for p,q in zip(Y,Y[1:]):                                                             # colliders: below water, above water
            for s_,e_ in([(p,q)] if nm!='Stern' else [(p,BY1),(BY1,q)] if p>BY1>q else [(p,q)]):
                low=[(s*x,y,z) for y in(s_,e_) for x,z in half(y)[:3] for s in(1,-1)]; bay=nm=='Stern' and s_<=BY1+.01
                if not bay: col(g,'hull',low+[(s*x,y,z) for y in(s_,e_) for x,z in half(y)[2:4] for s in(1,-1)]); col(g,'hull',[(s*x,y,z) for y in(s_,e_) for x,z in half(y)[3:] for s in(1,-1)])
                else:
                    col(g,'hull',low); col(g,'deck',[(s*(w(y)+(ZD-z)*.5),y,z) for y in(s_,e_) for z in(BC+.15,ZD) for s in(1,-1)])
                    for s in(1,-1): col(g,'hull',[(s*x,y,z) for y in(s_,e_) for x,z in half(y)[2:]]+[(s*(BX+.12),y,z) for y in(s_,e_) for z in(half(y)[2][1],ZD)])
        if nm=='Bow':
            solid(g,[(x*q,y,ZD+z) for x,y in((.5,43.5),(.5,45.2),(.16,47)) for q in(1,-1) for z in(-.02,.05)],'hatch'); [solid(g,[(s*.8+a,40+b_,ZD+z) for a in(-.35,.35) for b_ in(-.9,.9) for z in(-.02,.045)],'hatch') for s in(1,-1)]
            col(g,'toe',[(s*w(51),51,z) for s in(1,-1) for z in(ZD,ZD+.7)]+[(s*w(49),49.,z) for s in(1,-1) for z in(ZD,ZD+.02)])
        for y in lin(a-2.2,b+2.2,3):                                                          # flush mooring and store hatches near the edge
            if nm in('Fore','Mid','Waist') or nm=='Aft' and y<-33: [solid(g,[(s*(w(y)-.62)+p,y+q,ZD+z) for p in(-.3,.3) for q in(-.5,.5) for z in(-.02,.04)],'hatch') for s in(1,-1)]
        if nm=='Stern':
            for s in(1,-1):
                cyl(g,(s*2.7,-44.0,-2.55),(s*2.7,-51.6,-3.0),.14,'bronze',12); solid(g,[(s*(2.7+p),q,z) for p in(-.08,.08) for q,z in((-51.2,-2.95),(-50.6,-2.95),(-50.9,-1.9),(-50.1,-1.9))],'hull'); lathe(g,[(-51.7,.20),(-50.4,.26),(-49.9,.14)],'hull',14,'Y',(s*2.7,0,-2.97))
    for s,g in((1,'propR'),(-1,'propL')):
        lathe(g,[(-.42,.02),(-.30,.15),(0,.26),(.28,.24)],'bronze',16,'Y')
        for i in range(7):
            a=2*math.pi*i/7; bm=bmesh.new(); P=[]
            for r,c,t in((.18,.18,.9),(.6,.36,.62),(1.05,.42,.42),(1.35,.24,.34),(1.5,.05,.3)):
                row=[]
                for q in(-1,0,1): u=(q*c-r*.25)*math.cos(t)*s; v=q*c*math.sin(t); row.append(bm.verts.new((r*math.cos(a)-u*math.sin(a),v+(.03 if q==0 else 0),r*math.sin(a)+u*math.cos(a))))
                P.append(row)
            for p,q in zip(P,P[1:]):
                for j in(0,1): bm.faces.new([p[j],p[j+1],q[j+1],q[j]])
            b2=bm.copy(); bmesh.ops.reverse_faces(b2,faces=b2.faces); add(g,bm,'bronze'); add(g,b2,'bronze')
    solid('rudder',[(t*k,q*k-.1,z) for z,k in((-1.9,1.),(-4.0,.75)) for t,q in((0,.7),(.13,.1),(0,-1.2),(-.13,.1))],'hull')
    # ---- boat bay: liner, slip with rollers, lamps, and the gate in the transom
    g='Bay'; z1=BC-.02; X=BX-.02; y0=BY0+.16
    grid(g,[[(q,y,bf(y)) for q in lin(-X,X,3)] for y in lin(BY1,y0,5)],'lino',flip=True); grid(g,[[(q,y,z1) for q in(-X,X)] for y in(BY1,y0)],'ceil',flip=False); grid(g,[[(q,BY1,z) for q in(-X,X)] for z in(bf(BY1),z1)],'panel',flip=True)
    for s in(1,-1): grid(g,[[(s*X,y,bf(y)) for y in lin(y0,BY1,4)],[(s*X,y,z1) for y in lin(y0,BY1,4)]],'panel',flip=s>0); grid(g,[[(s*X,y,q(y)) for y in(BY0-.01,y0)] for q in(bf,lambda y:z1)],'dark',flip=s>0); [box(g,(s*(X-.12),y,bf(y)+.75),(.24,.5,.10),'orange',.02) for y in(-46,-49,-52)]; bxc(g,'side',s*X,s*(X+.1),BY0,BY1,0,z1)
    for q in(-.55,.55): solid(g,[(q+a,y,bf(y)+z) for a in(-.09,.09) for y in(y0,BY1+.4-1) for z in(-.02,.10)],'metal'); [cyl(g,(q-.16,y,bf(y)+.12),(q+.16,y,bf(y)+.12),.09,'dark',10) for y in lin(-54,-45,8)]
    col(g,'floor',[(s*X,y,bf(y)+z) for s in(1,-1) for y in(BY0,BY1) for z in(0,-.3)]); bxc(g,'end',-X,X,BY1,BY1+.1,1,z1)
    [box(g,(s*1.5,y,z1-.03),(.24,1.4,.05),'lamp',.01) for s in(1,-1) for y in(-46,-50.5)]; box(g,(0,BY1-.35,bf(BY1)+.45),(.9,.6,.9),'grey',.04); cyl(g,(-.3,BY1-.66,bf(BY1)+.55),(.3,BY1-.66,bf(BY1)+.55),.18,'metal',14); bxc(g,'winch',-.45,.45,BY1-.7,BY1,1,2.2)
    H=half(-55.); g='gate'; pts=[(s*BX*.995,-55-n,z) for s in(1,-1) for z in(BF0+.01,BC-.01) for n in(.015,-.13)]; solid(g,pts,lambda f:'hull' if f.normal.y<-.5 else 'dark')      # built in place; hinge along its top edge
if W=='house':
    g='House'; L=[edge(HO,i) for i in range(6)]; h0=F1-Z0; D=(h0,h0+1.66); DR={0:[13.6],4:[L[4]-13.6],5:[2.0,L[5]-2.0]}
    H={e:[(c-.52,c+.52,*D,'door') for c in v] for e,v in DR.items()}; P1=walls(g,HO,Z0,D1-.15,lean=LH,holes=H,t=.16); P1b=walls(g,P1,D1-.15,D1,LH,.14,{},'skin',None); HD1=inset(HO,[l*(D1-Z0) for l in LH])
    slab(g,inset(HO,.1),F1,.12,top='lino',bot=None); STH=(-.62,.62,-3.7,-.25); slab(g,inset(P1,.02),D1,.15,STH,'lino','ceil')
    n=0
    for e,v in DR.items():
        for c in v:
            q=lambda u,o,z:(*on(HO,e,c+u,o),z); zd=ZD+.01; P=[[q(u,-.25,F1) for u in(-.52,.52)],[q(u,.03,F1) for u in(-.52,.52)],[q(u,.62,zd) for u in(-.52,.52)]]; grid(g,P,'tread',flip=True); [grid(g,[[q(u,.03,F1),q(u,.62,zd)],[q(u,.03,zd-.1),q(u,.62,zd-.1)]],'dark',flip=u>0) for u in(-.52,.52)]; col(g,'sill',[p for r in P for p in r]+[q(u,-.25,F1-.2) for u in(-.52,.52)])
            n+=1; dg=f'odoor{n}'; k1=lambda u,z:[p+(r-p)*(z-Z0)/(D1-.15-Z0) for p,r in zip(on(HO,e,c+u),on(P1,e,(c+u)/L[e]*edge(P1,e)))]; nn=[p-r for p,r in zip(on(HO,e,c,1),on(HO,e,c))]; pp=[(k1(u,z)[0]-nn[0]*k,k1(u,z)[1]-nn[1]*k,z) for u in(-.51,.51) for z in(F1+.01,F1+1.65) for k in(.02,.12)]; solid(dg,pp,'skin',c='door')      # sliding armoured leaf, built shut
    T=D1-.15; IW=lambda y:lambda z:float(np.interp(y,[-12,3,12],[4.3,4.3,1.1]))-(z-Z0)*(TUMB if y<3 else .4)-.12
    bulkhead(g,.75,IW(.75),F1,T,[(1.3,2.4)]); bulkhead(g,-5.3,IW(-5.3),F1,T,[(-2.4,-1.3)])
    stairs(g,-.55,.55,-3.85,F1,-.28,D1); rail(g,[(-.68,-.3,D1),(-.68,-3.75,D1),(.68,-3.75,D1),(.68,-.3,D1)],gap=1.1)
    for x,y,a in((-1.75,5.35,20),(-.62,5.9,8),(.62,5.9,-8),(1.75,5.35,-20)): console(g,x,y,F1,a)
    for s in(1,-1): console(g,s*2.75,3.3,F1,-s*62,False)
    plot(g,2.9,F1); mess(g,2.2,-8.6,F1); mess(g,-2.2,-8.6,F1); bunks(g,2.85,-2.4,F1,1); bunks(g,-2.85,-2.4,F1,-1)
    box(g,(0,-5.62,F1+.42),(2.2,.5,.84),'cream',.02); box(g,(0,-5.62,F1+.86),(2.24,.54,.04),'metal',.01); box(g,(0,-5.50,F1+1.55),(2.2,.30,.5),'cream',.02); bxc(g,'galley',-1.1,1.1,-5.9,-5.35,F1,F1+.88)
    [box(g,(s*1.9,y,T-.02),(.22,1.4,.05),'lamp',.01) for s in(1,-1) for y in(-8.6,-2.2,3.0)]
    # bridge: same leaning walls carried on upwards, one unbroken strip of glass
    g='Bridge'; B=[edge(HD1,i) for i in range(6)]; win=lambda n,L,a=.18,b=.10:[(a+(L-2*a+b)/n*i,a+(L-2*a+b)/n*(i+1)-b,.72,1.42,'win') for i in range(n)]; HB={2:win(2,B[2]),1:win(5,B[1]),3:win(5,B[3]),0:[(B[0]-6+a,B[0]-6+b,c,d,k) for a,b,c,d,k in win(4,6)],4:win(4,6)}
    P2=walls(g,HD1,D1,D2-.15,lean=LH,holes=HB,t=.14); RF=inset(HD1,[l*(D2-D1) for l in LH]); walls(g,P2,D2-.15,D2,LH,.14,{},'skin',None); slab(g,RF,D2,.15,None,'skin','ceil')
    helm(g,6.2,D1,1.55,5); [chair(g,x,5.05,D1) for x in(-1.05,1.05)]
    for s in(1,-1): box(g,(s*2.05,1.2,D1+.38),(.7,1.6,.76),'cream',.02); bxc(g,'cab',s*1.7,s*2.4,.4,2.0,D1,D1+.8); box(g,(s*2.05,1.2,D1+.77),(.6,1.4,.02),'screen')
    for s in(1,-1): box(g,(s*2.0,-8,D1+.55),(.6,3.4,1.1),'panel',.03); bxc(g,'rack',s*1.7,s*2.3,-9.7,-6.3,D1,D1+1.1); [box(g,(s*1.695,-9.2+.8*i,D1+.7),(.015,.6,.6),'screen' if i%2 else 'dark',.004) for i in range(4)]
    [box(g,(x,y,D2-.18),(.9,.16,.05),'lamp',.01) for x in(-1.1,1.1) for y in(-6.5,-2,2.6)]
    for x in(-1.1,-.37,.37,1.1): solid(g,[(x+a,-8.9+b,D2+z) for a in(-.3,.3) for b in(-.75,.75) for z in(-.02,.05)],'black')      # flush exhaust slots
    # enclosed mast
    g='Mast'; Q=walls(g,MP,D2,ZM,lean=LM,t=.1,inn=None); slab(g,Q,ZM,.1,None,'dark',None,colid=False); col(g,'mast',[(*p,D2) for p in MP]+[(*p,ZM) for p in Q])
    LL=[edge(MP,i) for i in range(6)]
    for e,u,z,a,b_ in((0,3.2,11.5,2.4,2.4),(4,3.2,11.5,2.4,2.4),(1,1.55,11.5,1.5,2.2),(3,LL[3]-1.55,11.5,1.5,2.2),(5,LL[5]/2,11.3,1.3,2.0),(0,3.4,13.6,1.4,.8),(4,3.0,13.6,1.4,.8)): plate(g,MP,D2,LM[e],e,u,z,a,b_,.02,'array')
if W=='arms':
    # ---- hangar (ship frame)
    g='Hangar'; L=[edge(HG,i) for i in range(4)]; d=(FH-Z0,FH-Z0+1.66); HH={1:[(L[1]/2-.52,L[1]/2+.52,*d,'door')],3:[(L[3]/2-2.4,L[3]/2+2.4,FH-Z0,FH-Z0+3.3,'door')]}; T=ZH-.15
    P=walls(g,HG,Z0,T,lean=LG,holes=HH,t=.18); walls(g,P,T,ZH,LG,.14,{},'skin',None); R4=inset(HG,[l*(ZH-Z0) for l in LG]); slab(g,inset(HG,.1),FH,.12,top='lino',bot=None); slab(g,R4,ZH,.15,None,'skin','ceil')
    grid(g,[[(q,-18.9,FH) for q in(-.52,.52)],[(q,-18.2,ZD+.01) for q in(-.52,.52)]],'tread'); col(g,'sill',[(q,y,z) for q in(-.52,.52) for y,z in((-19.1,FH),(-18.2,ZD),(-19.1,FH-.2))]); grid(g,[[(q,-32.8,FH) for q in(-2.4,2.4)],[(q,-33.6,ZD+.01) for q in(-2.4,2.4)]],'tread',flip=True); col(g,'sill',[(q,y,z) for q in(-2.4,2.4) for y,z in((-32.6,FH),(-33.6,ZD),(-32.6,FH-.2))])
    [box(g,(s*1.6,y,T-.03),(.30,2.0,.05),'lamp',.01) for s in(1,-1) for y in(-30.5,-26,-22.5)]
    for s in(1,-1): box(g,(s*3.4,-25,FH+.45),(.7,6.,.9),'cream',.03); bxc(g,'bench',s*3.05,s*3.75,-28,-22,FH,FH+.9); [box(g,(s*3.045,-27.4+i*1.2,FH+.45),(.015,1.0,.75),'orange' if i%2 else 'grey',.004) for i in range(5)]
    for i in range(10): box('hdoor',(0,-32.80+.04*(FH-Z0)+.014+.0132*i,.166+.33*i),(4.78,.08,.325),'skin',.01)       # origin at the door's sill
    solid('fdoor',[(q,-18.8-(z-Z0)*.4-k,z) for q in(-.51,.51) for z in(FH+.01,FH+1.65) for k in(.02,.12)],'skin')
    # ---- flush vertical launcher, 8 cells, origin on the deck
    g='VLS'; PP=.78; O=.31; XS=[q*PP for q in(-1.5,-.5,.5,1.5)]; YS=(-.56,.56); X=sorted([q+s*O for q in XS for s in(1,-1)]+[-1.62,1.62]); Y=sorted([q+s*O for q in YS for s in(1,-1)]+[-1.05,1.05]); cell=lambda i,j:any(abs((Y[i]+Y[i+1])/2-y)<.05 for y in YS) and any(abs((X[j]+X[j+1])/2-x)<.05 for x in XS); TP=.03
    grid(g,[[(x,y,TP) for x in X] for y in Y],'frame',skip=cell); B=[(-1.62,-1.05),(1.62,-1.05),(1.62,1.05),(-1.62,1.05),(-1.62,-1.05)]; grid(g,[[(x*1.04,y*1.06,0) for x,y in B],[(x,y,TP) for x,y in B]],'frame')
    for x in XS:
        for y in YS: c=[(x-O,y-O),(x+O,y-O),(x+O,y+O),(x-O,y+O),(x-O,y-O)]; grid(g,[[(*p,TP) for p in c],[(*p,-.66) for p in c]],'black'); grid(g,[[(x-O,y-O,-.66),(x+O,y-O,-.66)],[(x-O,y+O,-.66),(x+O,y+O,-.66)]],'black')
    bxc(g,'c',-1.62,1.62,-1.05,1.05,-.66,TP); g='lid'; solid(g,[(x,y,z) for x in(-.34,.34) for y,z in((0,0),(0,.045),(.67,0),(.67,.045))],'skin'); solid(g,[(x,y,-.03) for x in(-.27,.27) for y in(.07,.61)]+[(x,y,0) for x in(-.27,.27) for y in(.07,.61)],'black')
    # ---- gun: faceted cover, barrel lies inside it until two shutters slide apart. Origin on the deck
    g='gbase'; lathe(g,[(0,1.35),(.10,1.32),(.10,.01)],'dark',32,'Z'); col(g,'c',[(1.3*math.cos(a),1.3*math.sin(a),z) for a in lin(0,6.283,13) for z in(0,.09)])
    g='gturret'; A=[(-1.05,-3.3),(1.05,-3.3),(1.5,-1.4),(1.5,1.0),(.42,3.3),(-.42,3.3),(-1.5,1.0),(-1.5,-1.4)]; C=[(-.42,-1.75),(.42,-1.75),(.80,-1.0),(.80,.1),(.34,.62),(-.34,.62),(-.80,.1),(-.80,-1.0)]; zb,zt=.14,1.85
    P=[[(x,y,z) for x,y in Q_] for Q_,z in((A,zb),(C,zt))]; loft(g,P,'skin',cap0=False,sharp=12,skip=lambda i,j:j==4)
    fr=lambda t,x,n=0.:(x,3.3+(.62-3.3)*t+n*.53,zb+(zt-zb)*t+n*.85); sw=.21; ew=lambda t:.42+(.34-.42)*t                    # front facet with the barrel slot
    for s in(1,-1): grid(g,[[fr(t,s*sw),fr(t,s*ew(t))] for t in(0,1)],'skin',flip=s>0); grid(g,[[(s*sw,.62,zt),(s*.34,.62,zt),],[(s*sw,-.35,zt),(s*.6,-.35,zt)]],'skin',flip=s<0) if 0 else None; grid(g,[[fr(t,s*sw),fr(t,s*sw,-.35)] for t in(0,1)],'black',flip=s<0)
    grid(g,[[fr(t,s*sw,-.35) for s in(1,-1)] for t in(0,1)],'black',flip=True); bm=bmesh.new(); bm.faces.new([bm.verts.new((*q,zt)) for q in C]); add(g,bm,'skin'); col(g,'c',[(*q,z) for Q_,z in((A,zb),(C,zt)) for q in Q_])
    for s,g in((1,'shutR'),(-1,'shutL')): solid(g,[fr(t,x,n) for t in(.02,.985) for x in(0,s*(sw+.05)) for n in(.012,.05)],'skin')
    g='gbarrel'; cyl(g,(-.16,0,0),(.16,0,0),.16,'dark',14); lathe(g,[(-.10,.001),(-.10,.15),(.5,.15),(.55,.12),(2.0,.10),(2.05,.075),(3.75,.066),(3.77,.092),(4.09,.092),(4.10,.055)],'grey',16,'Y'); lathe(g,[(4.10,.055),(4.10,.05),(3.8,.048),(3.8,.001)],'black',14,'Y')
    # ---- the ship's boat, 7 m, origin amidships on its waterline
    from boat import BH
    g='Boat'; YB=sorted(BH,reverse=True); grid(g,[[(-x,y,z) for x,z in BH[y][::-1]]+[(x,y,z) for x,z in BH[y]] for y in YB],'dark',sharp=20); H=BH[YB[-1]]; grid(g,[[(-x,YB[-1],z) for x,z in H],[(x,YB[-1],z) for x,z in H]],'dark',flip=True)
    grid(g,[[(q*BH[y][-1][0],y,BH[y][-1][1]-.30) for q in(-1,1)] for y in YB[1:]],'lino',flip=True); 
    for s in(1,-1):
        E=[(s*(BH[y][-1][0]-.02),y,BH[y][-1][1]) for y in YB]; [cyl(g,a,b,.17,'orange',8) for a,b in zip(E,E[1:])]
    solid(g,[(s*x,y,z) for s in(1,-1) for x,y,z in((.45,-.1,.15),(.38,.0,.95),(.45,.55,.15),(.36,.35,.9))],'skin',c='console'); solid(g,[(s*.36,y,z) for s in(1,-1) for y,z in((.40,.92),(.60,.92),(.28,1.3),(.32,1.3))],'glass'); box(g,(0,-.15,.90),(.60,.12,.20),'screen',.01)
    [box(g,(s*.36,-.85,.42),(.36,.6,.50),'seat',.03) for s in(1,-1)]; box(g,(0,-2.2,.38),(1.1,1.0,.5),'grey',.04); col(g,'hull',[(s*x,y,z) for y in(YB[0],YB[1],YB[-1]) for x,z in BH[y] for s in(1,-1)])
AW={'hull':{'propR':(14,0,0),'propL':(19,0,0),'rudder':(24,0,0),'Bay':(0,-30,0),'gate':(40,0,0)},'house':{'Bridge':(20,0,0),'BridgeGlass':(20,0,0),'Mast':(40,0,0),**{f'odoor{i}':(60+3*i,0,0) for i in range(1,5)}},'arms':{'hdoor':(0,70,0),'fdoor':(8,70,0),'VLS':(0,10,0),'lid':(4,10,0),'gbase':(8,10,0),'gturret':(14,10,0),'gbarrel':(20,10,0),'shutR':(24,10,0),'shutL':(26,10,0),'Boat':(32,10,0)}}[W]
finish_pv(W,HERE,size=4096 if W=='hull' else 2048,ao=.7,away=AW)
