"""Assault ship model. arg: hull | house | arms  [pv]"""
import sys,os; HERE=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[HERE]; import lines; sys.path.append(HERE+'/../stealth'); from shared import *
W=sys.argv[sys.argv.index('--')+1]
if W=='hull':
    for k,nm in enumerate(NAMES):
        g=nm; a,b=CUT[k],CUT[k+1]; Y=stations(a,b); grid(g,[[(-x,y,z) for x,z in half(y)[::-1]]+[(x,y,z) for x,z in half(y)] for y in Y],'hull',sharp=25)
        lift=LIFT[0] if nm=='Fore' else LIFT[1] if nm=='Mid' else None; hole=(lift[0]-LX,lift[0]+LX,lift[1]-LY,lift[1]+LY) if lift else STAIR if nm=='Waist' else None
        slab(g,[(w(y),y) for y in Y[::-1]]+[(-w(y),y) for y in Y],ZD,ZD-ZC,hole,'deck','ceil',cell=6)
        for i,f in((0,False),(-1,True)):                                                      # section ends, open where the decks run through
            y=Y[i]; yy=y+(-.01 if i==0 else .01); op=y<=YV-1 and y>-81
            if nm=='Bow' and i==0: grid(g,[[(-x,y,z) for x,z in half(y)[4:]],[(x,y,z) for x,z in half(y)[4:]]],'hull',flip=False); continue
            H=half(y); hw,fl=(inner(yy),floor(y)) if op and not(nm=='Fore' and i==0) else (3.,3.); zs=[H[0][1],H[2][1],H[3][1]]+([] if fl<H[3][1]+.02 else [fl])+([4.] if fl<3.9 else [])+[7.4,ZC,ZD]; zs=sorted(set(zs)); rows=[]
            for z in zs: e=float(np.interp(z,[H[0][1]]+[q[1] for q in H[2:]],[H[1][0]]+[q[0] for q in H[2:]])); q=min(hw,e*.9); rows.append([(s,y,z) for s in(-e,-q,q,e)])
            grid(g,rows,'hull' if nm=='Stern' and i==-1 else 'bulk',flip=f==False,skip=(lambda r,c:c==1 and zs[r]>=fl-.01 and zs[r+1]<=ZC+.01) if op and not(nm=='Fore' and i==0) else None,sharp=20)
        # rooms: well, ramp, vehicle deck
        y1=min(a,YV); y0=b
        if nm!='Bow':
            ys=sorted({y0,y1,*[q for q in(YR0,YR1) if y0<q<y1]})
            for p,q in zip(ys,ys[1:]):
                hw=inner((p+q)/2); fp,fq=floor(p+1e-6),floor(q-1e-6); n=max(1,round((q-p)/6)); L=lin(p,q,n+1); fl=lambda y:fp+(fq-fp)*(y-p)/(q-p)
                if lift: slab(g,[(hw,p),(hw,q),(-hw,q),(-hw,p)],FV,.35,hole,'lino',None,cell=6); grid(g,[[(hole[0],hole[2],FV-.35),(hole[1],hole[2],FV-.35)],[(hole[0],hole[3],FV-.35),(hole[1],hole[3],FV-.35)]],'dark')
                else: grid(g,[[(x,y,fl(y)) for x in lin(-hw,hw,5)] for y in L],'tread' if hw==XW and fp!=fq else 'lino'); col(g,'floor',[(s*hw,y,z) for s in(1,-1) for y,z in((p,fp),(q,fq),(p,fp-.4),(q,fq-.4))])
                for s in(1,-1):
                    grid(g,[[(s*hw,y,fl(y)) for y in L],[(s*hw,y,ZC) for y in L]],'panel',flip=s>0)
                    for y in L[1:-1]: box(g,(s*(hw-.10),y,(fl(y)+ZC)/2),(.20,.30,ZC-fl(y)),'frame')
                    if p<YR0: [box(g,(s*(XW-.10),(p+q)/2,z),(.20,q-p-.3,.30),'black',.04) for z in(1.6,2.8,4.0)]          # rubber fenders for the landing craft
                    else: box(g,(s*(hw-.03),(p+q)/2,fl((p+q)/2)+1.1),(.06,q-p,.10),'orange') if fp==fq else None
                for y in L[1:-1]:
                    X=[(-hw,hw)] if not hole or not hole[2]-.3<y<hole[3]+.3 else [(-hw,hole[0]-.05),(hole[1]+.05,hw)]
                    [box(g,((u+v)/2,y,ZC-.12),(v-u,.30,.24),'frame') for u,v in X if v-u>.3]
                for s in(1,-1):
                    for y,u in zip(L,L[1:]):
                        m=(y+u)/2; x=s*hw*.55
                        if hole and hole[0]-.3<x<hole[1]+.3 and hole[2]-1.3<m<hole[3]+1.3: x=hole[0]-.7
                        box(g,(x,m,ZC-.05),(.35,2.4,.08),'lamp',.01)
            if y0<=YR1<=y1:
                for s in(1,-1): grid(g,[[(s*XW,YR1,FV),(s*XV,YR1,FV)],[(s*XW,YR1,ZC),(s*XV,YR1,ZC)]],'panel',flip=s>0); bxc(g,'wall',s*XW,s*XV,YR1-.3,YR1,FV,ZC)
            if nm=='Fore': grid(g,[[(s,YV,FV) for s in(-XV,XV)],[(s,YV,ZC) for s in(-XV,XV)]],'panel',flip=False); bxc(g,'wall',-XV,XV,YV,YV+.3,FV,ZC)
        # colliders of the sides: bottom, lower wall, flared upper wall
        cuts=sorted({*Y,*([YV] if b<YV<a else []),*[q for q in(YR0,YR1) if b<q<a]},reverse=True)
        for p,q in zip(cuts,cuts[1:]):
            solid_=q>=YV or nm=='Bow'; hw=0 if solid_ else inner((p+q)/2); T=lambda y:min(floor(y),FV)-.3 if not solid_ else .3
            col(g,'hull',[(s*x,y,z) for y in(p,q) for x,z in half(y)[:3] for s in(1,-1)]+[(s*side(y,min(.2,T(y))),y,max(half(y)[0][1],min(.2,T(y)))) for y in(p,q) for s in(1,-1)])
            for s in(1,-1):
                for lo,hi in((.2,4.),(4.,8.3)): col(g,'hull',[(s*x,y,max(z,half(y)[0][1])) for y in(p,q) for z in(lo,hi) for x in(hw+.02,max(hw+.1,side(y,z)))]+[(s*side(y,7.4),y,7.4) for y in(p,q) if hi>5])
        for s in(1,-1):                                                                      # safety nets, fender strip, deck-edge lamps
            if nm not in('Bow',):
                L=lin(b+.6,a-.6,2); [grid(g,[[(s*(w(y)+.01),y,ZD-.25) for y in L],[(s*(w(y)+1.1),y,ZD-.05) for y in L]],'net',flip=f) for f in(True,False)]; col(g,'net',[(s*(w(y)+q),y,z) for y in L for q,z in((0,ZD-.4),(1.1,ZD-.2),(0,ZD-.2),(1.1,ZD+.02))])
            Ys=[y for y in lin(b,min(a,66),3)]; R=[[(s*(side(y,z)+o),y,z) for z,o in((4.25,-.02),(4.2,.14),(3.85,.14),(3.75,-.02))] for y in Ys]; loft(g,R,'grey',closed=False,flip=s>0,sharp=25)
            for y in lin(b+4,a-4,4): box(g,(s*(w(y)-.35),y,ZD+.02),(.22,.22,.06),'lamp')
            if nm in('Mid','Waist','Dock','Stern'):                                              # life-raft drums in cradles under the deck edge
                for k in range(3):
                    y=a-7-k*2.2; x=s*(w(y)+.42); lathe(g,[(y-.75,.001),(y-.74,.30),(y+.74,.30),(y+.75,.001)],'white',12,'Y',(x,0,ZD-.72)); [box(g,(x,y+q,ZD-.98),(.7,.10,.12),'dark') for q in(-.45,.45)]; [box(g,(s*(w(y)+.40),y+q,ZD-.5),(.08,.08,.8),'dark') for q in(-.45,.45)]
            if nm in('Fore','Mid','Waist'):                                                    # hose reel, fire bottles and lashing chains on the vehicle deck walls
                y=(max(b,YR1)+min(a,YV))/2+1.5; X=s*(XV-.28); lathe(g,[(X-.12,.001),(X-.12,.48),(X-.09,.48),(X-.09,.30),(X+.09,.30),(X+.09,.48),(X+.12,.48),(X+.12,.001)],'orange',14,'X',(0,y,FV+1.9)); [cyl(g,(s*(XV-.2),y+1.2+q,FV+.75),(s*(XV-.2),y+1.2+q,FV+1.35),.11,'orange',10) for q in(0,.3)]; box(g,(s*(XV-.3),y-1.6,FV+.55),(.5,1.2,1.1),'grey',.02); [box(g,(s*(XV-.1),y-2.8-q*.25,FV+1.5),(.05,.06,.9),'metal') for q in range(4)]
        if nm=='Bow': [cyl(g,(s*2.2,72,ZD),(s*2.2,72,ZD+.5),.3,'grey',12) for s in(1,-1)]; col(g,'toe',[(s*9.4,y,z) for s in(1,-1) for y in(79.8,80) for z in(ZD,ZD+.5)]); box(g,(0,79.9,ZD+.12),(18.6,.2,.24),'grey')
        if nm=='Waist':                                                                      # stairs up to the flight deck
            x0,x1,ya,yb=STAIR; stairs(g,x0+.05,x1-.05,ya+.6,FV,yb-.02,ZD,n=22); rail(g,[(x0-.05,yb,ZD),(x0-.05,ya,ZD),(x1+.05,ya,ZD),(x1+.05,yb,ZD)])
        if nm=='Stern':
            for s in(1,-1): cyl(g,(s*7.4,-62,-3.6),(s*7.4,-76.6,-3.7),.18,'bronze',12); solid(g,[(s*(7.4+p),y,z) for p in(-.1,.1) for y,z in((-76,-3.6),(-75.2,-3.6),(-75.6,-2.4),(-74.4,-2.4))],'hull'); lathe(g,[(-76.6,.24),(-75.2,.32),(-74.6,.16)],'hull',14,'Y',(s*7.4,0,-3.7))
    for s,g in((1,'propR'),(-1,'propL')):
        lathe(g,[(-.45,.02),(-.30,.18),(0,.30),(.30,.27)],'bronze',16,'Y')
        for i in range(5):
            A=2*math.pi*i/5; bm=bmesh.new(); P=[]
            for r,c,t in((.22,.24,.9),(.65,.48,.62),(1.05,.54,.42),(1.35,.34,.34),(1.5,.06,.3)):
                row=[]
                for q in(-1,0,1): u=q*c*math.cos(t)*s; v=q*c*math.sin(t); row.append(bm.verts.new((r*math.cos(A)-u*math.sin(A),v+(.03 if q==0 else 0),r*math.sin(A)+u*math.cos(A))))
                P.append(row)
            for p,q in zip(P,P[1:]):
                for j in(0,1): bm.faces.new([p[j],p[j+1],q[j+1],q[j]])
            b2=bm.copy(); bmesh.ops.reverse_faces(b2,faces=b2.faces); add(g,bm,'bronze'); add(g,b2,'bronze')
    solid('rudder',[(t*k,q*k,z) for z,k in((-2.6,1.1),(-4.7,.9)) for t,q in((0,.8),(.15,.2),(0,-1.4),(-.15,.2))],'hull')
    g='gate'; solid(g,[(s*(XW-.04),-80-n,z) for s in(1,-1) for z in(FW+.03,ZC-.03) for n in(.03,-.25)],lambda f:'hull' if f.normal.y<-.5 else 'dark'); [box(g,(x,-80.08,(FW+ZC)/2),(.3,.14,ZC-FW-.4),'grey') for x in(-3.9,-1.3,1.3,3.9)]
if W=='house':
    g='House'; L=[edge(HO,i) for i in range(6)]; h0=F1-Z0; D=(h0,h0+1.66); DR={4:[8.,L[4]-3.],5:[L[5]/2]}
    H={e:[(c-.52,c+.52,*D,'door') for c in v] for e,v in DR.items()}; P1=walls(g,HO,Z0,D1-.15,lean=LH,holes=H,t=.16); walls(g,P1,D1-.15,D1,LH,.14,{},'skin',None); HD1=inset(HO,[l*(D1-Z0) for l in LH])
    STH=(.25,1.45,-3.7,-.25); slab(g,inset(HO,.1),F1,.12,top='lino',bot=None); slab(g,inset(P1,.02),D1,.15,STH,'lino','ceil'); n=0; T=D1-.15
    for e,v in DR.items():
        for c in v:
            q=lambda u,o,z:(*on(HO,e,c+u,o),z); P=[[q(u,-.25,F1) for u in(-.52,.52)],[q(u,.03,F1) for u in(-.52,.52)],[q(u,.72,.01) for u in(-.52,.52)]]; grid(g,P,'tread',flip=True); [grid(g,[[q(u,.03,F1),q(u,.72,.01)],[q(u,.03,-.1),q(u,.72,-.1)]],'dark',flip=u>0) for u in(-.52,.52)]; col(g,'sill',[p for r in P for p in r]+[q(u,-.25,F1-.2) for u in(-.52,.52)])
            n+=1; k1=lambda u,z:[p+(r-p)*(z-Z0)/(D1-.15-Z0) for p,r in zip(on(HO,e,c+u),on(P1,e,(c+u)/L[e]*edge(P1,e)))]; nn=[p-r for p,r in zip(on(HO,e,c,1),on(HO,e,c))]; solid(f'odoor{n}',[(k1(u,z)[0]-nn[0]*k,k1(u,z)[1]-nn[1]*k,z) for u in(-.51,.51) for z in(F1+.01,F1+1.65) for k in(.02,.12)],'door',c='door')
    IW=lambda y:lambda z:float(np.interp(y,[9,12],[2.45,1.5]))-(z-Z0)*TUMB-.12
    bulkhead(g,.75,IW(.75),F1,T,[(-1.6,-.5)]); bulkhead(g,-5.3,IW(-5.3),F1,T,[(-1.6,-.5)])
    stairs(g,.32,1.38,-3.85,F1,-.28,D1); rail(g,[(.2,-.3,D1),(.2,-3.75,D1),(1.5,-3.75,D1)],gap=1.1)
    for x,y,a in CONS: console(g,x,y,F1,a)
    plot(g,3.6,F1); mess(g,1.2,-8.8,F1,1.4); bunks(g,1.75,-6.6,F1,1) if 0 else None; bunks(g,-1.75,-3.4,F1,-1); box(g,(1.7,-10.9,F1+.42),(1.0,1.4,.84),'cream',.02); bxc(g,'galley',1.2,2.2,-11.6,-10.2,F1,F1+.88)
    [box(g,(0,y,T-.02),(.22,1.4,.05),'lamp',.01) for y in(-9,-2.2,3.2,6.8)]
    g='Bridge'; B=[edge(HD1,i) for i in range(6)]; win=lambda n,L,a=.16,b=.12:[(a+(L-2*a+b)/n*i,a+(L-2*a+b)/n*(i+1)-b,.72,1.60,'win') for i in range(n)]; HB={2:win(3,B[2]),1:win(3,B[1]),3:win(3,B[3]),0:[(a+9,b+9,c,d,k) for a,b,c,d,k in win(8,B[0]-9)],4:win(14,B[4]-4)}
    P2=walls(g,HD1,D1,D2-.15,lean=LH,holes=HB,t=.14); RF=inset(HD1,[l*(D2-D1) for l in LH]); walls(g,P2,D2-.15,D2,LH,.14,{},'skin',None); slab(g,RF,D2,.15,None,'deck','ceil')
    helm(g,9.3,D1,1.4,4); [chair(g,x,8.1,D1) for x in(-.75,.75)]; box(g,(1.5,3.5,D1+.38),(.7,2.4,.76),'cream',.02); bxc(g,'cab',1.15,1.85,2.3,4.7,D1,D1+.8); box(g,(1.5,3.5,D1+.77),(.6,2.2,.02),'screen')
    box(g,(-1.6,1.5,D1+.36),(.5,3.4,.72),'panel',.02); bxc(g,'desk',-1.85,-1.35,-.2,3.2,D1,D1+.72); [box(g,(-1.62,.2+.85*i,D1+.76),(.32,.6,.03),'screen',.006) for i in range(4)]; [box(g,(x,y,D2-.18),(.9,.16,.05),'lamp',.01) for x in(0,) for y in(-8,-4,1,6)]
    rail(g,[(P[0]*.97,P[1]*.985,D2) for P in RF]+[(RF[0][0]*.97,RF[0][1]*.985,D2)])
    g='Mast'; MP=[(1.5,-1.5),(1.5,2.2),(-1.5,2.2),(-1.5,-1.5)]; Q=walls(g,MP,D2,ZM,lean=[.12,.16,.12,.10],t=.1,inn=None); slab(g,Q,ZM,.1,None,'dark',None,colid=False); col(g,'mast',[(*p,D2) for p in MP]+[(*p,ZM) for p in Q])
    [cyl(g,(-s,.1,z),(s,.1,z),.06,'dark',8) for s,z in((2.6,10.4),(2.0,11.8))]; [cyl(g,(q,.1,10.4),(q,.1,11.2),.03,'white',6) for q in(-2.5,-1.5,1.5,2.5)]; cyl(g,(0,-.3,ZM),(0,-.3,ZM+4),.10,'dark',10,r2=.04); cyl(g,(0,1.0,ZM-.02),(0,1.0,ZM+.35),.2,'grey',12)
    S0=[(1.55,-9.6),(1.55,-4.4),(-1.55,-4.4),(-1.55,-9.6)]; Q=walls(g,S0,D2,9.6,lean=[.12,.10,.12,.28],t=.1,inn=None); slab(g,Q,9.6,.1,None,'black',None,colid=False); col(g,'stack',[(*p,D2) for p in S0]+[(*p,9.6) for p in Q]); [lathe(g,[(9.5,.42),(10.0,.40),(10.0,.32),(9.55,.30),(9.55,.001)],'black',18,'Z',(0,y,0)) for y in(-7.2,-5.6)]
    for x,y in((1.0,7.6),(-1.0,-10.6)): cyl(g,(x,y,D2),(x,y,D2+.5),.4,'grey',12); lathe(g,[(D2+.5+.62-.62*math.cos(k*math.pi/8),max(.002,.62*math.sin(k*math.pi/8))) for k in range(9)],'white',18,'Z',(x,y,0))
    box('radar',(0,0,.35),(3.6,.25,.7),'grey',.03); box('radar',(0,.14,.35),(3.5,.03,.6),'dark',.005); cyl('radar',(0,0,-.15),(0,0,.05),.15,'dark',12)
if W=='arms':
    # ---- deck lift: platform with sloping lips, four guide columns; origin at flight-deck level
    g='Platform'; X,Y_=LX-.06,LY-.06; solid(g,[(s*X,t*Y_,z) for s in(1,-1) for t in(1,-1) for z in(0,-.30)],lambda f:'deck' if f.normal.z>.9 else 'dark',c='lift')
    for s in(1,-1): [box(g,(s*(X-.12),0,.012),(.16,2*Y_-.2,.02),'yellow'),box(g,(0,s*(Y_-.12),.012),(2*X-.2,.16,.02),'yellow')]
    g='Guides'
    for s in(1,-1):
        for t in(1,-1): box(g,(s*(LX+.14),t*(LY-.5),(FV-ZD-.8)/2),(.22,.40,ZD-FV-.8),'metal'); bxc(g,'g',s*(LX+.03),s*(LX+.25),t*(LY-.5)-.2,t*(LY-.5)+.2,FV-ZD,-.8)
    # ---- landing craft
    g='Craft'; YB=sorted(BH,reverse=True); FL=.30; grid(g,[[(-x,y,z) for x,z in BH[y][::-1]]+[(x,y,z) for x,z in BH[y]] for y in YB],'hull',sharp=25); IX=2.75; yi=(10.4,-6.8)
    for i,f in((0,True),(-1,True)):
        H=BH[YB[i]]
        if i: grid(g,[[(-x,YB[i],z) for x,z in H],[(x,YB[i],z) for x,z in H]],'hull',flip=True)
    top=lambda y:float(np.interp(y,YB[::-1],[BH[q][-1][1] for q in YB[::-1]])); ox=lambda y:float(np.interp(y,YB[::-1],[BH[q][-1][0] for q in YB[::-1]]))
    grid(g,[[(x,y,FL) for x in lin(-IX,IX,5)] for y in(yi[1],-2,4,yi[0])],'tread',flip=False)
    for s in(1,-1):
        Ys=[yi[1],-2,4,6,9,yi[0]]; grid(g,[[(s*IX,y,FL) for y in Ys],[(s*IX,y,top(y)) for y in Ys]],'panel',flip=s>0); grid(g,[[(s*IX,y,top(y)) for y in Ys+[11.5]],[(s*ox(y),y,top(y)) for y in Ys+[11.5]]],'deck',flip=s<0); [box(g,(s*(IX-.05),y,FL+.75),(.10,.35,.12),'yellow') for y in(-4.5,-1,2.5,6)]
        grid(g,[[(s*IX,yi[0],FL),(s*IX,yi[0],top(yi[0]))],[(s*IX,11.5,.9),(s*IX,11.5,top(11.5))]],'dark',flip=s<0)
        for p,q in((yi[1]-4.7,4),(4,yi[0])): col(g,'side',[(s*x,y,z) for y in(p,q) for x,z in((IX+.02,FL-.3),(ox(y),FL),(IX+.02,top(y)),(ox(y),top(y)))])
    grid(g,[[(x,yi[0],FL) for x in(-IX,IX)],[(x,11.5,.9) for x in(-IX,IX)]],'dark',flip=True) if 0 else grid(g,[[(x,yi[0],FL) for x in(-IX,IX)],[(x,11.5,.92) for x in(-IX,IX)]],'tread',flip=True)
    col(g,'bottom',[(s*x,y,z) for y in(9.0,6.,-9.,-11.5) for x,z in BH[y][:3] for s in(1,-1)]); col(g,'floor',[(s*IX,y,z) for s in(1,-1) for y in(yi[1],yi[0]) for z in(FL,FL-.3)]); col(g,'bow',[(s*IX,y,z) for s in(1,-1) for y,z in((yi[0],FL),(11.5,.92),(yi[0],FL-.3),(11.5,.7))])
    grid(g,[[(x,yi[1],FL) for x in(-IX,IX)],[(x,yi[1],1.9) for x in(-IX,IX)]],'panel',flip=True); slab(g,[(3.5,-11.5),(3.55,-9),(3.5,yi[1]),(-3.5,yi[1]),(-3.55,-9),(-3.5,-11.5)],1.9,.4,None,'deck',None)
    solid(g,[(x,y,z) for x in(-1.5,1.5) for y,z in((-10.4,1.9),(-7.6,1.9),(-10.2,4.0),(-7.9,4.0))],'skin',c='house'); solid(g,[(x,y,z) for x in(-1.35,1.35) for y,z in((-7.72,3.05),(-7.66,3.05),(-7.86,3.75),(-7.80,3.75))],'glass'); [solid(g,[(s*q,y,z) for q in(1.49,1.52) for y in(-9.8,-8.3) for z in(3.05,3.75)],'glass') for s in(1,-1)]; cyl(g,(0,-9.6,4),(0,-9.6,5.6),.06,'dark',8); box(g,(0,-9.6,4.9),(1.4,.08,.08),'dark'); [cyl(g,(s*2.6,-10.6,1.9),(s*2.6,-10.6,2.4),.18,'grey',10) for s in(1,-1)]
    for s in(1,-1): [cyl(g,(s*(ox(y)+.02),y,1.2),(s*(ox(y)+.24),y,1.2),.42,'black',14) for y in(-7,-1.5,4)]
    g='bowramp'; solid(g,[(s*(IX-.05),y,z) for s in(1,-1) for z in(0,3.0) for y in(0,.18)],lambda f:'hull' if f.normal.y>.5 else 'tread'); [box(g,(0,-.02,z),(2*IX-.3,.05,.07),'dark') for z in lin(.4,2.7,7)]      # upright, hinge along its lower edge
AW={'hull':{'propR':(30,0,0),'propL':(36,0,0),'rudder':(42,0,0),'gate':(0,-20,0)},'house':{'Bridge':(20,0,0),'BridgeGlass':(20,0,0),'Mast':(40,0,0),'radar':(60,0,0),**{f'odoor{i}':(70+3*i,0,0) for i in range(1,4)}},'arms':{'Guides':(20,0,0),'Craft':(40,0,0),'bowramp':(60,0,0)}}[W]
finish_pv(W,HERE,size=4096 if W=='hull' else 2048,ao=1.0,away=AW)
