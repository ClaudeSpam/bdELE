"""The supercarrier's outside, hangar and island. arg: hull | deck | island  [pv]"""
import sys,os; HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE); import lines,plan; from plan import *
sys.path.insert(0,'D:/KSP_Dev/blender/ship'); from build import *; from plan import *
_l=lathe
def lathe(*a,**k): k['flip']=not k.get('flip',False); return _l(*a,**k)
W=sys.argv[sys.argv.index('--')+1]; PV='pv' in sys.argv
def quad(g,P,id,up=True):
    "flat or bent patch from four corners, facing up (or down)"
    bm=bmesh.new(); f=bm.faces.new([bm.verts.new(p) for p in P]); f.normal_update()
    if (f.normal.z>0)!=up: f.normal_flip()
    add(g,bm,id)
if W=='hull':
    op={1:LIFT[1][2:],2:LIFT[2][2:]}                                               # hangar openings on the starboard side
    def isopen(y,s): return s>0 and any(a<y<b for a,b in op.values())
    for i,n in enumerate(NAMES):
        a,b=CUT[i],CUT[i+1]; k=14 if n in('Bow','Stern') else 9; ys=sorted({round(q,3) for q in lin(b,a,k)}|{q for o in op.values() for q in o if b<q<a}); H_=[half(y) for y in ys]; nz=len(H_[0]); hang=n in('Fwd','Mid','Aft')
        for s in(1,-1):
            def sk(r,c,s=s): z=(H_[r][c][1]+H_[r][c+1][1])/2; return isopen((ys[r]+ys[r+1])/2,s) and F<z<11.0
            grid(n,[[(s*x,y,z) for x,z in H_[r]] for r,y in enumerate(ys)],lambda f:'hull' if f.normal.z>-2 else 'hull',flip=s>0,skip=sk,sharp=40)
        # lower body as two convex lumps, up to the hangar floor or the hull top
        top=F if hang else ZT; m=(a+b)/2
        for y0,y1 in((b,m),(m,a)):
            P=[]
            for y in lin(y0,y1,3 if n!='Bow' else 4): P+=[(s*x,y,z) for x,z in half(y,5) if z<=top+.01 for s in(1,-1)]
            col(n,'body',P)
        if hang:
            quad(n,[(-IW,b,F),(IW,b,F),(IW,a,F),(-IW,a,F)],'lino')
            for s in(1,-1):
                cuts=sorted({b,a}|{q for o in op.values() for q in o if b<q<a and s>0})
                for y0,y1 in zip(cuts,cuts[1:]):
                    if isopen((y0+y1)/2,s):
                        e=[side(y,8) for y in(y0,y1)]                              # frame round the opening
                        quad(n,[(IW,y0,F),(e[0]-.01,y0,F),(e[1]-.01,y1,F),(IW,y1,F)],'tread'); quad(n,[(IW,y0,11.0),(e[0],y0,11.0),(e[1],y1,11.0),(IW,y1,11.0)],'dark',up=False)
                        for y,q in((y0,1),(y1,-1)): grid(n,[[(IW,y,F),(side(y,8),y,F)],[(IW,y,11.0),(side(y,8),y,11.0)]],'orange',flip=q<0)
                        quad(n,[(IW,y0,11.0),(IW,y1,11.0),(IW-.001,y1,ZT),(IW-.001,y0,ZT)],'panel',up=False); col(n,'lintel',[(x,y,z) for x in(IW,13.1) for y in(y0,y1) for z in(11.0,ZT)])
                        col(n,'sill',[(x,y,z) for x in(IW-.2,13.25) for y in(y0,y1) for z in(F-.4,F)]); continue
                    Y=lin(y0,y1,max(2,round((y1-y0)/4)+1)); grid(n,[[(s*IW,y,z) for y in Y] for z in(F,F+1.3,8.5,ZT)],'panel',flip=s>0); bxc(n,'wall',s*IW,s*13.1,y0,y1,F,ZT)
                    for y in np.arange(math.ceil(y0/4)*4+.01,y1-.2,4): box(n,(s*(IW-.12),float(y),(F+ZT)/2),(.24,.22,ZT-F),'frame',.03)
                    for y in np.arange(math.ceil(y0/8)*8+4,y1-1.2,8): box(n,(s*(IW-.25),float(y),F+1.0),(.4,1.6,1.1),'cream' if int(y)%3 else 'grey',.04); box(n,(s*(IW-.06),float(y),F+3.1),(.10,1.3,.45),'orange',.02); box(n,(s*(IW-.35),float(y),ZT-.45),(.5,1.8,.10),'lamp',.02)
            if n=='Fwd': grid(n,[[(x,a-.05,z) for x in lin(-IW,IW,7)] for z in(F,F+1.3,8.5,ZT)],'panel',flip=False); bxc(n,'wall',-IW,IW,a-.3,a-.05,F,ZT)
            if n=='Aft': grid(n,[[(x,b+.05,z) for x in lin(-IW,IW,7)] for z in(F,F+1.3,8.5,ZT)],'panel',flip=True); bxc(n,'wall',-IW,IW,b+.05,b+.3,F,ZT)
        if n=='Mid':
            stairs(n,STAIR[0]+.05,STAIR[1]-.05,FLIGHT[0],F,FLIGHT[1],FD,n=30)
        # sliding doors: two leaves each, stored beside the opening
        for j,sec in((1,'Aft'),(2,'Mid')):
            if n==sec:
                y0,y1=op[j]; w=(y1-y0)/2
                for q in(0,1): box(f'hdoor{j}{"AB"[q]}',(0,0,3.0),(.16,w,5.98),'door',.02); [box(f'hdoor{j}{"AB"[q]}',(k_*.10,w*u,3.0),(.05,.18,5.9),'grey',.01) for u in(-.33,0,.33) for k_ in(1,-1)]
    # stern: flat transom with a stage, mooring ports; bow: anchors
    H=half(-110); T=lin(-1,1,13); grid('Stern',[[(t*x,-110,z) for t in T] for x,z in H],'hull',sharp=40)
    g='Stern'
    for x in(-9.,-6.6,6.6,9.): box(g,(x,-110,8.6),(1.5,.12,1.1),'black',.05); box(g,(x,-110.02,8.6),(1.75,.08,1.35),'grey',.04)
    box(g,(0,-110.02,7.4),(7.6,.10,4.2),'door',.05); [box(g,(0,-110.09,5.7+k*.7),(7.4,.05,.08),'grey') for k in range(6)]; box(g,(0,-110.3,5.15),(9,.7,.2),'deck',.03)
    for s in(1,-1):
        y=99.; x=side(y,7.6); box('Bow',(s*(x+.02),y,7.4),(.5,1.6,1.9),'dark',.12); cyl('Bow',(s*(x+.25),y,8.2),(s*(x+.25),y,6.2),.16,'black',10); box('Bow',(s*(x+.25),y,6.2),(.3,1.8,.34),'black',.08)
        for k,(nm,yy) in enumerate((('Fore',66),('Fore',46),('Fwd',12),('Mid',-29),('Aft',-68),('Stern',-84),('Stern',-98))):
            box(nm,(s*(side(yy,7.4)+.0),yy,7.4),(.14,2.6,.9),'dark',.03); [box(nm,(s*(side(yy,7.4)+.08),yy-1.0+q*.5,7.4),(.05,.08,.86),'grey') for q in range(5)]
        for nm,y0,y1 in(('Fore',39,72),('Fwd',2,35),('Mid',-35,-20),('Aft',-73,-64),('Stern',-108,-76)):
            Y=lin(y0,y1,8); [cyl(nm,(s*(side(p,3.4)+.03),p,3.4),(s*(side(q,3.4)+.03),q,3.4),.13,'grey',8) for p,q in zip(Y,Y[1:])]            # rubbing strake
    r=1.75
    for k,(x,y,z) in enumerate(PROP):
        g=f'prop{k+1}'; lathe(g,[(.55,.05),(.45,.22),(.1,.34),(-.4,.34)],'bronze',18,'Y')
        for q in range(5):
            A=2*math.pi*q/5; bm=bmesh.new(); R=[]
            for u in lin(.25,r,6):
                w=.62*math.sin(math.pi*min(1,(u/r)**.8*.86+.10)); tw=math.atan2(1.15,u*1.6); d=(math.cos(A),math.sin(A)); t=(-d[1],d[0]); R.append([bm.verts.new((d[0]*u+t[0]*e*w*math.cos(tw)*sg,e*w*math.sin(tw)*sg+o,d[1]*u+t[1]*e*w*math.cos(tw)*sg)) for e,o in((-1,0),(0,.07),(1,0)) for sg in(1 if k%2 else -1,)])
            for p,c in zip(R,R[1:]):
                for j in(0,1): bm.faces.new([p[j],p[j+1],c[j+1],c[j]])
            ge=bmesh.ops.duplicate(bm,geom=bm.faces[:]+bm.edges[:]+bm.verts[:])['geom']; bmesh.ops.reverse_faces(bm,faces=[f for f in ge if isinstance(f,bmesh.types.BMFace)]); [setattr(v.co,'y',v.co.y-.05) for v in ge if isinstance(v,bmesh.types.BMVert)]
            me=add(g,bm,'bronze',30)
        s=1 if x>0 else -1; y1=y+13; cyl('Stern',(x,y+.3,z),(x*.96,min(y1,-75),z-.0+.1),.22,'dark',12); cyl('Stern',(x,y+.9,z),(x,y+1.4,-2.2 if abs(x)<5 else -2.6),.17,'dark',8); cyl('Stern',(x,y+.9,z),(x*.8,y+1.4,-2.2),.15,'dark',8)
    for k in(1,2): box(f'rudder{k}',(0,-.3,-1.7),(.42,3.0,3.6),'dome',.12); cyl(f'rudder{k}',(0,0,.1),(0,0,1.4),.2,'dark',10)
if W=='deck':
    g='Deck'; Yb=sorted({q[0] for q in ER}|{q[0] for q in EL}|{q for l in LIFT for q in l[2:]}|set(STAIR[2:])|{0.,-90.,24.,90.}); holes=[LIFT[0],STAIR]
    def spans(y0,y1):
        m=(y0+y1)/2; e=1e-6; nt=[l for l in LIFT[1:] if l[2]<m<l[3]]; rr=(lambda y:nt[0][0]) if nt else eR; S=[(eL,rr)]
        for h in holes:
            if h[2]<m<h[3]: S=[q for a,b in S for q in((a,lambda y,h=h:h[0]),(lambda y,h=h:h[1],b))]
        return S
    for y0,y1 in zip(Yb,Yb[1:]):
        for a,b in spans(y0,y1):
            P=[(a(y0),y0),(b(y0),y0),(b(y1),y1),(a(y1),y1)]; quad(g,[(*p,FD) for p in P],'deck'); col(g,'deck',[(*p,z) for p in P for z in(FD-1.2,FD)])
            quad('Under',[(*p,ZT) for p in P],'ceil',up=False)
    rim=lambda pts,z0=FD-1.2:grid(g,[[(x,y,FD) for x,y in pts],[(x,y,z0) for x,y in pts]],'grey',flip=True)      # edge, walked counter-clockwise from above
    R=[(eR(-110),-110)]
    for y in[q for q in Yb if q>-110]: R.append((eR(y),y))
    def cutout(R):
        out=[]
        for (x0,a),(x1,b) in zip(R,R[1:]):
            l=[q for q in LIFT[1:] if q[2]<=a and b<=q[3]]; out.append(((x0,a),(x1,b),l[0] if l else None))
        return out
    for p,q,l in cutout(R):
        if not l: rim([p,q])
        else:
            rim([(l[0],p[1]),(l[0],q[1])])
            if p[1]==l[2]: rim([(eR(l[2]),l[2]),(l[0],l[2])])
            if q[1]==l[3]: rim([(l[0],l[3]),(eR(l[3]),l[3])])
    rim([(eR(110),110),(eL(110),110)]); LL=[(eL(y),y) for y in Yb[::-1]]; [rim([p,q]) for p,q in zip(LL,LL[1:])]; rim([(eL(-110),-110),(eR(-110),-110)])
    for h in holes: grid(g,[[(x,y,FD) for x,y in((h[0],h[2]),(h[1],h[2]),(h[1],h[3]),(h[0],h[3]),(h[0],h[2]))],[(x,y,ZT) for x,y in((h[0],h[2]),(h[1],h[2]),(h[1],h[3]),(h[0],h[3]),(h[0],h[2]))]],'orange')
    # slanting sides under the overhang, left out at the edge lifts
    Ys=sorted(set(Yb)|set(lin(-110,110,45)))
    for s,e in((1,eR),(-1,eL)):
        for y0,y1 in zip(Ys,Ys[1:]):
            if s>0 and any(l[2]-1e-6<=y0 and y1<=l[3]+1e-6 for l in LIFT[1:]): continue
            D=[(abs(e(y))-.15,side(y,8.4)+.02) for y in(y0,y1)]
            if min(d-h for d,h in D)<-.2 and max(d-h for d,h in D)<.2: continue
            grid('Skirt',[[(s*D[0][1],y0,8.4 if D[0][0]>D[0][1] else ZT),(s*D[1][1],y1,8.4 if D[1][0]>D[1][1] else ZT)],[(s*D[0][0],y0,ZT+.02),(s*D[1][0],y1,ZT+.02)]],'hull',flip=s<0)
    for l in LIFT[1:]:                                                             # end walls and rails of the edge lifts
        for y,q in((l[2],1),(l[3],-1)): h=side(y,8.4); bm=bmesh.new(); f=bm.faces.new([bm.verts.new(p) for p in((h,y,8.4),(eR(y)-.15,y,ZT),(h,y,ZT))]); f.normal_update(); (f.normal.y*q<0) and f.normal_flip(); add('Skirt',bm,'hull')
        [box('Skirt',(13.42,y,8.0),(.36,.5,8.6),'dark',.03) for y in(l[2]+.5,l[3]-.5)]
    # platforms, origin in the middle of their top face
    for k,l in enumerate(LIFT):
        n=f'lift{k+1}'; w,d=l[1]-l[0]-.12,l[3]-l[2]-.12; box(n,(0,0,-.30),(w,d,.60),lambda f:'deck' if f.normal.z>.9 else 'orange' if abs(f.normal.z)<.5 else 'dark',.0); [box(n,(0,q*d,-.80),(w*.94,.4,.45),'dark',.03) for q in(-.38,0,.38)]; bxc(n,'lift',-w/2,w/2,-d/2,d/2,-.6,0)
        if k: [box(n,(-w/2+.2,q*(d/2-.45),-1.3),(.35,.6,1.6),'dark',.03) for q in(1,-1)]
    # catapults: a flush track, the shuttle and three deflector panels
    for k,((x0,y0),(x1,y1)) in enumerate(CAT):
        L=math.hypot(x1-x0,y1-y0); d=((x1-x0)/L,(y1-y0)/L); r=(d[1],-d[0]); at=lambda s,o,z:(x0+d[0]*s+r[0]*o,y0+d[1]*s+r[1]*o,z)
        quad(g,[at(-3,-.32,FD+.008),at(-3,.32,FD+.008),at(L+1.5,.32,FD+.008),at(L+1.5,-.32,FD+.008)],'metal'); quad(g,[at(-3,-.05,FD+.012),at(-3,.05,FD+.012),at(L+1.5,.05,FD+.012),at(L+1.5,-.05,FD+.012)],'black')
        quad(g,[at(-JBD-3.1,-4.3,FD+.008),at(-JBD-3.1,4.3,FD+.008),at(-JBD+.1,4.3,FD+.008),at(-JBD+.1,-4.3,FD+.008)],'dark')
    box('shuttle',(0,0,.07),(.36,1.1,.14),'white',.04); box('shuttle',(0,.35,.17),(.14,.3,.14),'orange',.03)
    # deflector: hinge at its forward edge, lies aft
    for q in(-1,0,1): box('jbd',(q*2.8,-1.5,.035),(2.7,2.9,.07),lambda f:'metal' if f.normal.z>.9 else 'dark',.01); [box('jbd',(q*2.8+u,-1.5,-.03),(.12,2.7,.08),'orange',.01) for u in(-.9,.9)]
    bxc('jbd','jbd',-4.2,4.2,-2.95,-.05,-.02,.07)
    # arresting gear: sheaves on deck, cable of length one along y
    for y in WIRE: [(cyl(g,(AX(y)+s*WW,y+s*WW*DIR[0]*-1*-1*0,FD-.02),(AX(y)+s*WW,y,FD+.10),.42,'orange',16)) for s in(1,-1)]
    cyl('wire',(0,0,0),(0,1,0),.045,'black',8,caps=False)
    # landing lamp array on a small platform outboard
    x,y,z=BALL; box(g,(x-.3,y,FD-.25),(2.6,5.4,.3),'grey',.03); box(g,(x,y,z+.0),(.35,4.6,.45),'dark',.04); box(g,(x,y,z+.0),(.5,.55,2.2),'dark',.05); [box(g,(x,y+q,z),(.38,.26,.26),'lampg',.03) for q in(-2,-1.6,-1.2,1.2,1.6,2)]; box('ball',(0,0,0),(.30,.42,.26),'lampy',.05); col(g,'ball',[(x+a,y+b,q) for a in(-.3,.3) for b in(-2.4,2.4) for q in(FD-.1,z+1.1)])
    # tubs for the close-in guns, launcher pads, edge lamps, catwalk, rails round the stairs
    for x,y,z in CIWS:
        s=1 if x>0 else -1; e=abs(eR(y) if s>0 else eL(y)); cyl(g,(x+s*.9,y,z-.35),(x+s*.9,y,z),1.75,lambda f:'deck' if f.normal.z>.9 else 'grey',24); cyl(g,(x+s*.9,y,z-2.4),(x+s*.9,y,z-.35),.5,'grey',14,r2=1.6); box(g,(x+s*.05,y,z-.2),(2.2,2.6,.3),'grey',.03); col(g,'tub',[(x+s*.9+1.75*math.cos(q*math.pi/4),y+1.75*math.sin(q*math.pi/4),h) for q in range(8) for h in(z-.35,z)])
    for y in np.arange(-108,109,6.): [box(g,(s*(abs(e(float(y)))-.25),float(y),FD+.03),(.16,.16,.06),'lamp') for s,e in((1,eR),(-1,eL)) if not(s>0 and any(l[2]-.3<y<l[3]+.3 for l in LIFT[1:]))]
    a,b,c,d=STAIR; rail(g,[(a-.08,c,FD),(a-.08,d+.08,FD),(b+.08,d+.08,FD),(b+.08,c,FD)])
    for s,e,Y in((-1,eL,(-72,-54)),(-1,eL,(-46,6)),(1,eR,(12,40)),(1,eR,(-104,-92))):     # catwalks just below the edge
        P=[(s*(abs(e(y))+.55),y) for y in Y]; quad(g,[(P[0][0]-s*.55,P[0][1],FD-.9),(P[0][0]+s*.45,P[0][1],FD-.9),(P[1][0]+s*.45,P[1][1],FD-.9),(P[1][0]-s*.55,P[1][1],FD-.9)],'tread'); quad(g,[(P[0][0]-s*.55,P[0][1],FD-.95),(P[0][0]+s*.45,P[0][1],FD-.95),(P[1][0]+s*.45,P[1][1],FD-.95),(P[1][0]-s*.55,P[1][1],FD-.95)],'dark',up=False)
        col(g,'walk',[(p[0]+s*q,p[1],z) for p in P for q in(-.55,.45) for z in(FD-1.05,FD-.9)]); rail(g,[(p[0]+s*.42,p[1],FD-.9) for p in(P if s>0 else P[::-1])],gap=3.)
if W=='island':
    g='Island'; hs=[(L1,L2),(L2,L3),(L3,L4)]; P=IS; per=lambda P:[math.dist(P[i],P[(i+1)%6]) for i in range(6)]; xs=lambda z:TUMB*(z-FD)
    win=lambda L,a=.25,w=1.15,b=.14,lo=.72,hi=1.55:[(a+(w+b)*i,a+(w+b)*i+w,lo,hi,'win') for i in range(int((L-2*a+b)/(w+b)))]
    hol=[{4:[(1.2,2.2,.10,1.80,'door'),(9.0,9.7,.9,1.4,'win'),(12.0,12.7,.9,1.4,'win')],5:[(5.6,6.6,.10,1.80,'door')]},{4:[(1.4+2.6*i,2.1+2.6*i,.9,1.4,'win') for i in range(5)],2:[(1.4,2.1,.9,1.4,'win')]},{0:win(18)[7:],1:win(3.2),2:win(3.5),3:win(3.2),4:win(18)[:10]}]
    for k,(z0,z1) in enumerate(hs):
        Z=FD if k==0 else z0; off=0. ; h={e:[(a,b,c+(z0-Z),d+(z0-Z),q) for a,b,c,d,q in v] if k==0 else v for e,v in hol[k].items()}
        if k==0: h={e:[(a,b,c if q=='door' else c+.1,d if q=='door' else d+.1,q) for a,b,c,d,q in v] for e,v in hol[0].items()}
        slab(g,inset(P,.05),z0,.10 if k==0 else .15,None if k==0 else (STEPS[k-1][0],STEPS[k-1][1],STEPS[k-1][2]+.3,STEPS[k-1][3]),top='lino',bot=None if k==0 else 'ceil',cell=3.); P=walls(g,P,Z,z1-.15 if k<2 else z1-.15,holes=h,t=.14)
        if k<2: walls(g,P,z1-.15,z1,0,.14,{},'skin',None,colid=False) if 0 else walls(g,P,z1-.15,z1,0,.14,{},'skin',None)
    slab(g,P,L4,.15,None,'deck','ceil',cell=4.); walls(g,P,L4-.15,L4,0,.14,{},'skin',None); roof=P
    for k,(x0,x1,a,b) in enumerate(STEPS): z0,z1=hs[k][0],hs[k+1][0]; stairs(g,x0,x1,a,z0,b,z1); rail(g,[(x0-.05,b,z1),(x0-.05,a+.3,z1),(x1+.02,a+.3,z1)])
    for x,y in((15.44,-24.2+.5-.0),): col(g,'sill',[(q,w_,z) for w_ in(-24.4,-22.8) for q,z in((15.7,L1),(14.9,FD),(15.7,FD-.1))])
    col(g,'sill',[(w_,y,z) for w_ in(21.0,22.2) for y,z in((-39.8,L1),(-40.6,FD),(-39.8,FD-.1))])
    lamp=lambda x,y,z:box(g,(x,y,z-.18),(.9,.22,.06),'lamp',.01)
    [lamp(x,y,z) for z in(L2,L3,L4) for x in(17.4,20.2) for y in(-37,-31,-25)]
    def desk(x,y,z,a,w=1.1):
        c,s=math.cos(math.radians(a)),math.sin(math.radians(a)); p=lambda u,v,h:(x+u*c-v*s,y+u*s+v*c,z+h)
        for (u,v,h),sz,id,rx in(((0,0,.30),(w,.55,.60),'panel',0),((0,.02,.80),(w,.10,.52),'dark',0),((0,-.12,.62),(w,.42,.04),'dark',0)): box(g,p(u,v,h),sz,id,.02,rot=('Z',a))
        [box(g,p(u,-.05,.82),(w*.42,.03,.38),'screen',.005,rot=('Z',a)) for u in(-w*.24,w*.24)]; cyl(g,p(0,-.85,0),p(0,-.85,.36),.06,'dark',8); box(g,p(0,-.85,.40),(.46,.46,.09),'seat',.03,rot=('Z',a)); box(g,p(0,-1.07,.72),(.44,.09,.56),'seat',.03,rot=('Z',a)); col(g,'desk',[p(u,v,h) for u in(-w/2,w/2) for v in(-.3,.3) for h in(0,1.05)])
    # deck control: the table with the model deck, lockers, benches
    box(g,(18.6,-28.5,L1+.32),(1.6,4.2,.64),'cream',.03); box(g,(18.6,-28.5,L1+.655),(1.5,4.1,.03),'screen'); bxc(g,'table',17.8,19.4,-30.6,-26.4,L1,L1+.67); desk(17.2,-20.9,L1,0); desk(19.4,-20.9,L1,0)
    for y in(-37.5,-35.6): box(g,(16.4,y,L1+.8),(.7,1.6,1.6),'grey',.03); bxc(g,'lock',16.05,16.8,y-.8,y+.8,L1,L1+1.6)
    # flag plot: round holding table, six consoles, wall screens
    cyl(g,(18.9,-29,L2),(18.9,-29,L2+.60),1.25,'dark',28); cyl(g,(18.9,-29,L2+.60),(18.9,-29,L2+.63),1.15,'screen',28); bxc(g,'table',18.0,19.8,-29.9,-28.1,L2,L2+.62); [desk(x,-21.6,L2,0) for x in(17.6,18.9,20.2)]; [desk(16.5,y,L2,90) for y in(-33.0,-30.6)]; desk(16.5,-26.5,L2,90)
    box(g,(19.2,-39.5,L2+1.3),(4.6,.06,1.3),'screen',.01); [box(g,(19.2+q*1.18,-39.45,L2+1.3),(.04,.05,1.3),'dark') for q in(-1,0,1)]
    # bridge
    for x in(17.9,20.6): cyl(g,(x,-22.6,L3),(x,-22.6,L3+.36),.07,'dark',10); box(g,(x,-22.6,L3+.40),(.52,.50,.10),'seat',.03); box(g,(x,-22.85,L3+.76),(.50,.10,.66),'seat',.03); bxc(g,'chair',x-.26,x+.26,-22.9,-22.35,L3,L3+.45)
    box(g,(19.25,-21.0,L3+.30),(4.4,.5,.60),'panel',.02); box(g,(19.25,-21.08,L3+.62),(4.46,.64,.05),'dark',.01,rot=('X',8)); [box(g,(17.5+.7*i,-20.98,L3+.69),(.56,.30,.03),'screen',.006,rot=('X',30)) for i in range(6)]; bxc(g,'helm',17.0,21.5,-21.35,-20.75,L3,L3+.66)
    box(g,(18.4,-27,L3+.38),(1.0,1.5,.76),'cream',.02); box(g,(18.4,-27,L3+.77),(.9,1.4,.02),'screen'); bxc(g,'chart',17.9,18.9,-27.8,-26.2,L3,L3+.78); desk(16.9,-33.0,L3,90); desk(16.9,-30.0,L3,90); [box(g,(19,-37.5,L3+.9),(2.6,.6,1.8),'grey',.03)]; bxc(g,'rack',17.7,20.3,-37.8,-37.2,L3,L3+1.8)
    # outside: mast with flat radar faces, turning radar, domes, funnel-like exhaust, bridge wing gallery, number boards
    M0=[(21.6,-36.5),(21.6,-29.5),(20.2,-28.0),(18.3,-28.0),(16.9,-29.5),(16.9,-36.5)]; T=walls(g,M0,L4,L4+4.6,lean=.12,t=.1,inn=None); slab(g,T,L4+4.6,.12,None,'deck',None,colid=False); col(g,'mast',[(*p,L4) for p in M0]+[(*p,L4+4.6) for p in T]); zt=L4+4.6
    for e in(0,2,4,5):
        a,b=M0[e],M0[(e+1)%6]; L=math.dist(a,b); u=Vector((b[0]-a[0],b[1]-a[1],0))/L; n=Vector((u.y,-u.x,.12)).normalized(); v=n.cross(u); c=Vector(((a[0]+b[0])/2,(a[1]+b[1])/2,L4+2.5))-Vector((u.y,-u.x,0))*.12*2.5; r=min(1.5,L*.48)
        for k,d,i in((1.0,.05,'grey'),(.86,.07,'array')): ring=[tuple(c+(u*math.cos(math.pi/8+q*math.pi/4)+v*math.sin(math.pi/8+q*math.pi/4))*r*k+n*d) for q in range(8)]; loft(g,[[tuple(Vector(p)-n*(d+.05)) for p in ring],ring],i,cap1=True,sharp=30)
    cx,cy=RAD[0],RAD[1]; cyl(g,(cx,cy,zt),(cx,cy,RAD[2]-.15),.75,'grey',16,r2=.38); cyl(g,(cx,cy-2.0,zt),(cx,cy-2.0,38),.30,'dark',12,r2=.08); [cyl(g,(cx-w_,cy-2.0,h),(cx+w_,cy-2.0,h),.06,'dark',8) for w_,h in((3.0,31.5),(2.0,33.6),(1.1,35.4))]; [cyl(g,(cx+q,cy-2.0,31.5),(cx+q,cy-2.0,32.8),.035,'white',6) for q in(-2.9,-1.6,1.6,2.9)]
    dome=lambda x,y,z,r:(cyl(g,(x,y,z),(x,y,z+r*.6),r*.55,'grey',14),lathe(g,[(z+r*.6+r-r*math.cos(k*math.pi/8),max(.002,r*math.sin(k*math.pi/8))) for k in range(9)],'white',20,'Z',(x,y,0)))
    dome(17.6,-24.6,L4,.7); dome(20.9,-24.6,L4,.7); dome(17.4,-38.6,L4,.55); dome(21.2,-38.6,L4,.55); [dome(x,-29.6,zt,.4) for x in(18.2,20.3)]
    box('radar',(0,0,.55),(5.2,.30,1.1),'grey',.05); box('radar',(0,.17,.55),(5.0,.04,.95),'array',.01); cyl('radar',(0,0,-.15),(0,0,.1),.3,'dark',14)
    rail(g,[(roof[i][0]*.985+.29,roof[i][1]*.99-.3,L4) for i in range(6)]+[(roof[0][0]*.985+.29,roof[0][1]*.99-.3,L4)],gap=2.)
    at=lambda P,y,x:x
    for y in(-38.5,-30.,-26.5): box(g,(23.05,y,FD+1.6),(.16,1.2,.9),'dark',.03); [box(g,(23.14,y-.45+q*.3,FD+1.6),(.05,.08,.86),'grey') for q in range(4)]
    for y in(-37.8,-36.2,-28.0): cyl(g,(15.42,y,FD+.1),(15.66,y,L3+.4),.05,'grey',8)
if W=='arms':
    # launcher block: same layout as the Halberd's, eight cells
    P=.78; O=.31; TOP=.34; XS=(-1.5*P,-.5*P,.5*P,1.5*P); YS=(-.62,.62); g='VLS'; X=sorted([q+s*O for q in XS for s in(1,-1)]+[-1.62,1.62]); Y=sorted([q+s*O for q in YS for s in(1,-1)]+[-1.05,1.05])
    hole=lambda i,j:any(abs((Y[i]+Y[i+1])/2-y)<.05 for y in YS) and any(abs((X[j]+X[j+1])/2-x)<.05 for x in XS)
    grid(g,[[(x,y,TOP) for x in X] for y in Y],'frame',skip=hole); B=[(-1.62,-1.05),(1.62,-1.05),(1.62,1.05),(-1.62,1.05),(-1.62,-1.05)]; grid(g,[[(x*1.03,y*1.05,-.1) for x,y in B],[(x*1.03,y*1.05,TOP-.06) for x,y in B],[(x,y,TOP) for x,y in B]],'grey')
    for x in XS:
        for y in YS: c=[(x-O,y-O),(x+O,y-O),(x+O,y+O),(x-O,y+O),(x-O,y-O)]; grid(g,[[(*p,TOP) for p in c],[(*p,-.55) for p in c]],'black'); grid(g,[[(x-O,y-O,-.55),(x+O,y-O,-.55)],[(x-O,y+O,-.55),(x+O,y+O,-.55)]],'black')
    [box(g,(-1.43+.26*i,0,TOP+.012),(.20,.44,.024),'dark',.006) for i in range(12)]; bxc(g,'c',-1.62,1.62,-1.05,1.05,-.1,TOP); g='lid'
    box(g,(0,.36,.035),(.69,.69,.07),'lid',.018); box(g,(0,.36,.078),(.46,.46,.02),'lid',.008); [cyl(g,(q-.06,0,.02),(q+.06,0,.02),.032,'metal',8) for q in(-.22,.22)]; box(g,(0,.345,-.02),(.56,.56,.04),'black',.01)
    g='VLS'; T=[(-1.5,-.98),(1.5,-.98),(1.5,.98),(-1.5,.98),(-1.5,-.98)]; grid(g,[[(x*.9,y*.9,-4.25) for x,y in T],[(x,y,-3.95) for x,y in T],[(x,y,-.6) for x,y in T]],'grey'); quad(g,[(x*.9,y*.9,-4.25) for x,y in T[:4]],'grey',up=False)      # armoured trunk round the tubes, seen under the deck overhang
    # own close-in gun; each piece round its own axis
    g='CWbase'; lathe(g,[(0,.98),(.10,.98),(.16,.80),(.72,.68),(.82,.86),(.95,.86),(.95,0)],'mount',32,'Z'); [cyl(g,(.9*math.cos(a),.9*math.sin(a),.09),(.9*math.cos(a),.9*math.sin(a),.13),.035,'metal',8) for a in lin(0,2*math.pi,17)[:-1]]; box(g,(0,-.74,.45),(.42,.10,.44),'dark',.02); bxc(g,'c',-.8,.8,-.8,.8,0,.95)
    g='CWyaw'; lathe(g,[(0,.90),(.13,.90),(.17,.84),(.17,0)],'mount',32,'Z')
    for s in(1,-1):
        P=[(-.62,.16),(.52,.16),(.40,1.02),(.20,1.30),(-.20,1.30),(-.44,1.02)]; bm=bmesh.new(); A=[bm.verts.new((s*.53,y,z)) for y,z in P]; C=[bm.verts.new((s*.76,y*.94,z if z<1.1 else z-.04)) for y,z in P]; bm.faces.new(A); bm.faces.new(C[::-1]); [bm.faces.new((A[i],C[i],C[(i+1)%6],A[(i+1)%6])) for i in range(6)]; bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bmesh.ops.bevel(bm,geom=bm.edges[:],offset=.02,segments=1,affect='EDGES',profile=.5); add(g,bm,'mount'); cyl(g,(s*.75,0,CWZ-.95),(s*.82,0,CWZ-.95),.17,'dark',20)
    box(g,(0,-.72,.30),(.94,.26,.26),'dark',.03); box(g,(.88,-.1,.62),(.12,.42,.34),'grey',.02)
    g='CWpitch'; box(g,(0,.08,.02),(.84,1.10,.50),'mount',.05); cyl(g,(-.40,-.28,-.42),(.40,-.28,-.42),.34,'grey',28); [cyl(g,(q-.02,-.28,-.42),(q+.02,-.28,-.42),.355,'dark',28) for q in(-.3,0,.3)]; cyl(g,(0,.60,-.02),(0,1.02,-.02),.21,'dark',24,.17)
    lathe(g,[(0,.40),(.06,.40),(.08,.36),(.62,.36),(.80,.30),(.92,.18),(.965,0)],'white',28,'Z',(0,-.10,.26)); box(g,(.30,.46,.36),(.20,.30,.20),'grey',.03); cyl(g,(.30,.60,.36),(.30,.625,.36),.07,'glass',16); [cyl(g,(s*.42,0,0),(s*.54,0,0),.13,'metal',16) for s in(1,-1)]; bxc(g,'c',-.42,.42,-.5,.62,-.7,1.0)
    g='CWspin'; [cyl(g,(.095*math.cos(a),.75,.095*math.sin(a)),(.095*math.cos(a),2.34,.095*math.sin(a)),.030,'black',8) for a in lin(0,2*math.pi,7)[:-1]]; [cyl(g,(0,y,0),(0,y+.07,0),.142,'metal',18) for y in(1.35,1.85,2.24)]; cyl(g,(0,.80,0),(0,1.15,0),.15,'metal',18)
    # deck crew, one kerbal in pieces: hip at 0 for body and leg, shoulder at 0 for the arm
    ball=lambda g,c,r,id,n=14,sq=1.,lo=-90,hi=90,k=9:lathe(g,[(r*sq*math.sin(math.radians(a)),max(1e-4,r*math.cos(math.radians(a)))) for a in lin(lo,hi,k)],id,n,'Z',c,60)
    g='cBody'; lathe(g,[(-.03,.0001),(-.03,.09),(.05,.115),(.24,.11),(.30,.06),(.31,.0001)],'suit',14,'Z',sharp=60); ball(g,(0,0,.44),.165,'face',16,1.05); [ball(g,(s*.06,.135,.47),.040,'white',10) for s in(1,-1)]; [ball(g,(s*.06,.168,.47),.016,'black',8) for s in(1,-1)]; box(g,(0,.155,.375),(.10,.02,.012),'black')
    g='cVest'; lathe(g,[(.03,.118),(.05,.128),(.23,.124),(.275,.095)],'vest',14,'Z',sharp=60); ball(g,(0,-.012,.455),.183,'vest',16,1.05,8,90,7); [cyl(g,(s*.155,-.01,.44),(s*.20,-.01,.44),.052,'vest',12) for s in(1,-1)]
    g='cArm'; cyl(g,(0,0,.02),(0,0,-.17),.040,'suit',10,.033); ball(g,(0,0,-.195),.040,'glove',10)
    g='cLeg'; cyl(g,(0,0,.0),(0,0,-.17),.055,'trouser',10,.048); box(g,(0,.025,-.205),(.10,.17,.07),'black',.02)
json.dump(COL,open(f'{HERE}/col_{W}.json','w'))
for g,l in OBJ.items(): print('SHIP',g,sum(len(o.data.polygons) for o in l),'faces',len(COL.get(g,[])),'colliders')
if PV:
    for g,l in OBJ.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]; len(l)>1 and bpy.ops.object.join(); l[0].name=g
    bpy.ops.wm.save_as_mainfile(filepath=f'{HERE}/pv_{W}.blend'); sys.exit()
AW={'hull':{**{f'prop{k+1}':(30+6*k,0,0) for k in range(4)},'rudder1':(60,0,0),'rudder2':(66,0,0),**{f'hdoor{j}{q}':(75+8*j+4*(q=='B'),0,0) for j in(1,2) for q in'AB'}},'deck':{'Under':(0,0,-60),'lift1':(60,0,0),'lift2':(60,40,0),'lift3':(60,80,0),'shuttle':(60,-40,0),'jbd':(60,-60,0),'wire':(60,-80,0),'ball':(60,-90,0)},'island':{'radar':(20,0,0),'IslandGlass':(0,60,0)},'arms':{g:(6*i,0,0) for i,g in enumerate(OBJ)}}[W]
if W=='arms': finish(W,2048,HERE,samples=16,ao=.25,bevel=.012,away=AW,soft=1,scale={g:(1.3 if g[0]=='c' else 1) for g in OBJ}); sys.exit()
finish(W,4096,HERE,samples=6,ao=.9,bevel=.03,away=AW,soft=2,scale={'Under':.35,'Skirt':.6} if W=='deck' else None,island=.0015)
