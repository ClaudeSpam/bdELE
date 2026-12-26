"""Stock-style paint for both atlases. arg: hull|kit"""
import sys,os,json,numpy as np; H='D:/KSP_Dev/navy/cargo'; sys.path[:0]=[H,'D:/KSP_Dev/blender']; from paintkit import *; import plan as Q; from PIL import ImageFont,ImageDraw
W=sys.argv[1]; WH=(232,231,224); per=lambda v,p:((v/p+.5)%1-.5)*p
def L(d,m,k=1.,w=.05): P.line=np.maximum(P.line,np.clip(1.3-np.abs(d)/w,0,1)*m*k*P.valid)
if W=='hull':
    P=Paint(H+'/hull_maps.npz',dict(hull=((40,44,52),.16,.3),deck=((104,116,110),.08,.25),hold=((132,112,98),.06,.2),bulk=((120,122,122),.1,.1))); k=np.clip(np.rint(P.x/60),0,2).astype(int); X=P.x-60*k; Y,Z=P.y,P.z; n=P.n; hu=P.is_('hull'); F=list(Q.FORMS.values())
    TOP=[(34,78,142),(44,48,58),(46,104,82)]; DK=[(104,116,110),(142,64,52),(118,122,116)]; RED=(136,54,44)
    for i,f in enumerate(F):
        m=(k==i)&P.valid; P.c[hu&m]=np.array(TOP[i])/255; P.c[hu&m&(Z<.12)]=np.array(WH)/255; P.c[hu&m&(Z<-.02)]=np.array(RED)/255; P.c[P.is_('deck')&m]=np.array(DK[i])/255
        L(per(Y,6 if i<2 else 4),hu&m,.55,.05); [L(Z-q,hu&m,.45,.05) for q in(-f.T*.6,-f.T*.25,1.5,3.2)]; L(per(Y,6),P.is_('deck')&m,.5,.05); L(per(X,3),P.is_('deck')&m,.4,.05); L(per(Y,3),P.is_('hold')&m,.5,.05); L(per(Z,1.4),P.is_('hold')&m&(np.abs(n[...,2])<.5),.4,.05)
    def side(t,i,y,z,h,col,s,w=1):
        "letters thrown onto the ship's side s, whatever its curve"
        f=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',64); l=int(f.getlength(t))+8; im=Image.new('L',(l,80),0); ImageDraw.Draw(im).text((4,4),t,font=f,fill=255); im=np.asarray(im).astype(np.float32)/255; q=46/h
        a=-(Y-y)*s*-1*q*w+l/2 if s>0 else -(Y-y)*q*w+l/2; b=40-(Z-z)*q; m=map_coordinates(im,[b,a],order=1,cval=0)*hu*(k==i)*(n[...,0]*s>.25)*P.valid; P.c=P.c*(1-m[...,None])+np.array(col,np.float32)/255*m[...,None]
    def stern(t,i,z,h): P.text(t,(60*i,-F[i].L/2,z),(1,0,0),(0,0,1),h,WH,hu&(k==i))
    for s in(1,-1):
        side('KERBLINE',0,3,2.5,3.0,WH,s); side('MUN PROMISE',0,72,4.0,1.0,WH,s); side('KSC MARITIME',1,0,1.9,2.2,WH,s); side('MINMUS TRADER',1,63.5,3.2,.9,WH,s); side('KERBIN COAST',2,1,1.25,1.2,WH,s); side('LITTLE JEB',2,21.5,1.55,.8,WH,s)
        for i,f in enumerate(F):
            for y in(f.L*.40,-f.L*.40): [side(str(d),i,y,-f.T+d+.2,.42,WH,s) for d in range(2,int(f.T)+1)]     # draught marks
            r=np.hypot(Y-f.L*.02,(Z-.0))*1.; P.fill(hu&(k==i)&(n[...,0]*s>.5)&((np.abs(r-.42)<.06)|((np.abs(Z)<.05)&(np.abs(Y-f.L*.02)<.75))),WH)                                                            # load line
    stern('MUN PROMISE',0,3.2,1.0); stern('KSC HARBOUR',0,2.0,.7); stern('KSC MARITIME',1,2.2,.9); stern('LITTLE JEB',2,1.3,.6)
    run=np.clip(P.noise((1.2,1.2,.12),12,3)*2.2-.25,0,1)*(np.abs(n[...,2])<.7)*hu; ru=hu&(Z>.1)&(P.noise((.8,.8,.5),5,3)>.33); P.c[ru]=P.c[ru]*.6+np.array((112,58,32))/255*.4; g=P.noise((.3,.3,.3),6,3); f=P.is_('deck'); P.c[f]*=(1+g[f]*.25)[:,None]; P.done(H+'/CargoHull',ao=.55,brush=.05,dirt=run*.2)
else:
    A=json.load(open(H+'/away_kit.json')); names=[q for q in A if q!='WheelGlass']
    PAL=dict(c0=((166,58,42),.15,.45),c1=((44,86,140),.15,.45),c2=((198,148,50),.15,.45),c3=((56,110,72),.15,.45),c4=((162,164,162),.15,.45),hatch=((134,80,62),.12,.4),coam=((148,151,148),.14,.35),red=((142,64,52),.08,.25),dark=((44,46,50),.14,.2),pipe=((170,174,174),.25,.3),white=((222,221,213),.15,.35),yellow=((214,162,40),.18,.45),metal=((152,155,158),.5,.4),grate=((106,110,114),.2,.2),red2=((184,46,36),.2,.4),grey=((134,138,142),.2,.4),dome=((218,218,210),.2,.2),ore=((88,66,52),.03,0),green=((58,102,84),.18,.45),rope=((172,156,118),.03,0),orange=((226,106,34),.2,.4),black=((26,27,30),.2,.1),bronze=((178,136,72),.65,.3),redhull=((136,54,44),.12,.2),lampR=((190,40,34),.5,0),lampG=((40,170,80),.5,0),lampW=((240,236,220),.5,0),lamp=((250,244,224),.4,0),win=((38,50,60),.95,0),door=((82,100,112),.18,.45),funnel=((34,78,142),.18,.35),lino=((84,96,102),.12,.12),ceil=((210,210,202),.08,.1),panel=((184,188,182),.10,.2),glass=((40,74,92),.95,0),tread=((78,82,86),.24,.5),cream=((202,200,186),.12,.25),seat=((48,60,76),.08,.15),bunk=((60,84,116),.04,.1),screen=((12,34,38),.7,0),chart=((214,206,178),.04,0))
    P=Paint(H+'/kit_maps.npz',PAL); C=np.array([A[q][:2] for q in names],np.float32); w=np.clip(np.clip(np.rint(P.y/40),0,9).astype(int)*8+np.clip(np.rint(P.x/40),0,7).astype(int),0,len(names)-1); X=P.x-C[w][...,0]; Y=P.y-C[w][...,1]; Z=P.z; n=np.abs(P.n); on=lambda *a:np.isin(w,[names.index(q) for q in a])&P.valid
    def T(g,t,at,h,c,u,v=(0,0,1),ids=None): o=A[g]; P.text(t,(at[0]+o[0],at[1]+o[1],at[2]),u,v,h,c,on(g)&(P.is_(*ids) if ids else True))
    # containers: ribs, frame, doors, names
    B=on(*[f'Box{i}' for i in range(5)]); edge=(np.abs(Z-1.225)>1.09)|((n[...,0]>.6)&(np.abs(Y)>2.86))|((n[...,1]>.6)&(np.abs(X)>1.07)); rb=np.where(n[...,0]>.6,np.sin(Y*2*np.pi/.30),np.where(n[...,2]>.6,np.sin(Y*2*np.pi/.45),0)); P.c[B&~edge]*=(1+.15*rb[B&~edge])[:,None]; P.c[B&edge]*=.80
    D=B&(n[...,1]>.6); L(X,D,1,.025); [L(X-q,D,.8,.03) for q in(-.8,-.35,.35,.8)]; P.fill(D&(np.abs(np.abs(X)-.35)<.05)&(np.abs(Z-1.0)<.12),(60,62,64))
    for i,t in enumerate(('KERBLINE','JEB CARGO','KSC FREIGHT','GREEN SEA','MUN LINES')): [T(f'Box{i}',t,(s*1.2,0,1.35),.62,(238,236,228),(0,s,0)) for s in(1,-1)]
    h=P.is_('hatch'); L(per(X,3),h&(n[...,2]>.5),.6); L(per(Y,1.85),h&(n[...,2]>.5),.6); L(per(X,1.5),h&(P.n[...,2]<-.5),.8,.08)
    m=P.is_('red')&on('Plate'); L(per(X,2),m,.5); L(per(Y,2),m,.5); L(per(X+Y,.35),P.is_('grate'),.5,.03); L(per(X-Y,.35),P.is_('grate'),.5,.03)
    m=P.is_('dome'); a=np.arctan2(Y,X); L(per(a,np.pi/9)*9,m,.5,.05); [L(Z-q,m,.5,.05) for q in(3.0,5.6,8.2)]; T('Dome','',(0,0,0),1,WH,(1,0,0)) if 0 else None
    m=P.is_('white')&on('House'); L(per(X,4.25),m&(n[...,1]>.6),.4); L(per(Y,3.6),m&(n[...,0]>.6),.4)
    m=P.is_('funnel'); z0=np.where(on('House'),10.9,2.0); hh=np.where(on('House'),1.0,.5); P.fill(m&(np.abs(Z-z0)<hh),WH); [T('FunnelS','K',(s*.95,0,2.0),.8,(34,78,142),(0,s,0)) for s in(1,-1)]
    m=on('Manifold')&P.is_('coam'); P.fill(m&(n[...,2]<.5)&((((Z+X)/.5)%1)<.5),(206,156,34)); cr=on('CraneTop')&P.is_('dark'); P.fill(cr&(P.n[...,1]<-.5)&((((Z+X)/.6)%1)<.5),(206,156,34)); T('Jib','SWL 40 t',(0,0,0),.3,(30,30,34),(0,1,0)) if 0 else None; T('Boat','LITTLE JEB',(0,0,1),.01,WH,(0,1,0)) if 0 else None
    m=on('Wheel')&P.is_('white')&(n[...,2]<.5); L(per(X,2.25),m&(n[...,1]>.6),.35,.03); L(per(Y,2.1),m&(n[...,0]>.6),.35,.03); L(per(X,.6),P.is_('lino'),.3,.02); L(per(Y,.6),P.is_('lino'),.3,.02)
    # glow: lamps, windows, bridge screens, chart
    for q,c in(('lampR',(1,.12,.08)),('lampG',(.1,1,.3)),('lampW',(1,.97,.85)),('lamp',(1,.95,.82))): P.glow[P.is_(q)]=c
    wn=P.is_('win')&(P.noise((.45,.45,.45),21,1)>.02); P.glow[wn]=(.50,.38,.17)
    s=P.is_('screen'); u,v=X,Z*1.4+Y; g=np.clip(.12+.35*np.clip(1.3-np.abs(per(np.hypot(per(u,.88),per(v,.9)),.09))/.012,0,1)+(P.noise((4,4,4),4,1)>.33)*.7,0,1); P.glow[s]=(g[...,None]*np.array((.2,.9,.75)))[s]
    c=P.is_('chart'); se=P.noise((1.3,1.3,1.3),31,3); P.c[c&(se>.05)]=np.array((150,184,196))/255; L(per(se,.12),c,.5,.012); L(per(X,.3),c,.3,.008); L(per(Y,.3),c,.3,.008)
    run=np.clip(P.noise((1.6,1.6,.18),12,3)*2.2-.25,0,1)*(n[...,2]<.7)*~on('Wheel'); ru=P.is_('c0','c1','c2','c3','c4','hatch','coam','dark')&(P.noise((1.1,1.1,.6),5,3)>.30); P.c[ru]=P.c[ru]*.6+np.array((112,58,32))/255*.4; o=P.is_('ore'); P.c[o]*=(1+P.noise((3,3,3),9,3)[o]*1.0)[:,None]; P.done(H+'/CargoKit',ao=.55,brush=.05,dirt=run*.22)
print('PAINT',W)
