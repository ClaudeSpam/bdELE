"""Stock-style paint: charcoal hull with sound tiles, red-brown keel, white marks, light warm interior. args: ext|int|arms A|B|X"""
import sys,os,json,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from paintkit import *; from slines import *
W,K=sys.argv[1:3]; NAME={'ext':'Sub'+K,'int':'Sub'+K+'In','arms':'SubArms'}[W]
WH=(224,226,224); DK=(38,40,44); OR=(206,98,40); RED=(112,52,44); CH=(70,75,82); YE=(196,150,60)
PAL=dict(hull=(CH,.16,.38),deck=((54,57,62),.08,.30),bulk=((132,137,143),.12,.2),white=((214,216,214),.16,.4),grey=((132,137,143),.2,.45),dark=((50,53,58),.16,.35),black=((26,27,30),.2,.15),bronze=((178,136,72),.65,.3),skin=(CH,.16,.42),glass=((40,74,92),.95,0),lid=((86,91,98),.16,.45),orange=(OR,.18,.4),tread=((72,75,80),.24,.5),metal=((160,163,166),.6,.4),panel=((172,178,176),.10,.2),lino=((74,84,92),.12,.15),ceil=((206,208,202),.08,.1),frame=((142,148,152),.18,.4),lamp=((250,246,232),.4,0),screen=((14,30,36),.7,0),seat=((50,54,60),.08,.15),cream=((200,200,190),.12,.25),bunk=((58,78,104),.04,.1),red=((158,48,38),.14,.25),green=((70,112,92),.14,.3),pipe=((150,156,160),.3,.35),glow=((40,120,170),.6,0),tube=((208,211,208),.16,.35),torp=((62,96,82),.16,.35),wood=((124,84,54),.10,.25))
from PIL import ImageFont,ImageDraw
def text(s,t,c,u,v,h,col,where=True,glow=0):
    """Like Paint.text, but only looks at the pixels close to the word."""
    f=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',64); w=int(f.getlength(t))+8; im=Image.new('L',(w,80),0); ImageDraw.Draw(im).text((4,4),t,font=f,fill=255); im=np.asarray(im).astype(np.float32)/255; c,u,v=[np.array(q,np.float32) for q in(c,u,v)]; k=46/h; R=(w/k)/2+h
    I=np.nonzero((np.abs(s.p[...,1]-c[1])<R)&(np.abs(s.p[...,2]-c[2])<R)&(np.abs(s.p[...,0]-c[0])<R)&where&s.valid); d=s.p[I]-c; m=map_coordinates(im,[40-d@v*k,d@u*k+w/2],order=1,cval=0)*(np.abs(d@np.cross(u,v))<.03); s.c[I]=s.c[I]*(1-m[:,None])+np.array(col,np.float32)/255*m[:,None]
Paint.text=text
P=Paint(f'{H}/{W}_{K}_maps.npz',PAL); x,y,z=P.x,P.y,P.z; nx,ny,up=P.n[...,0],P.n[...,1],P.n[...,2]
if W!='arms': s=Sub(K); k=s.R/4.6; J=json.load(open(f'{H}/{W}_{K}.json')); wl=s.float_(.86)[0]; YY=s.Y; L_,M_,U_=s.decks
if W=='ext':
    near=x<20; h=P.is_('hull')&near; keel=z<-.34*s.R; P.fill(h&keel,RED); P.fill(h&(np.abs(z+.34*s.R)<.05),WH)
    # sound tiles: joints along and round the hull, a slightly different grey for every tile
    a=np.degrees(np.arctan2(z,np.abs(x))); t=h&~keel; ty,ta=2.4*k,11.; i=np.floor(y/ty).astype(int); j=np.floor(a/ta).astype(int); rnd=np.random.default_rng(4).random((97,41)); P.c[t]*=(.93+.12*rnd[i%97,(j+3*(x>0)*7)%41])[t][:,None]
    r=np.hypot(x,z)+1e-3; da=np.abs((a/ta+.5)%1-.5)*np.radians(ta)*r; P.line=np.maximum(P.line,np.clip(1.3-da/.014,0,1)*t*(np.abs(ny)<.9)); [P.seam(1,q,t,.014) for q in np.arange(np.floor(s.cut[3]/ty)*ty,s.cut[0],ty)]; [P.seam(1,q,h&keel,.012) for q in np.arange(s.cut[3],s.cut[0],3.0)]
    from PIL import ImageFont,ImageDraw
    # draught marks at bow and stern, laid on by height
    for yc in(s.cut[1]+1.4*k,s.cut[2]-1.6*k):
        for q in np.arange(-.30*s.R,.80*s.R,.5): P.fill(h&(np.abs(y-yc)<(.22 if round(q*2)%2 else .12))&(np.abs(z-q)<.035),WH)
    d=P.is_('deck')&near; P.c[d]*=(1+P.noise(5,2)*.25)[d][:,None]; [P.seam(1,q,d,.011) for q in np.arange(s.cut[3],s.cut[0],2.4)]; wd=np.interp(y,np.linspace(s.cut[3],s.cut[0],300),[s.half(q)[-1][0] for q in np.linspace(s.cut[3],s.cut[0],300)]); body=d&(z<s.R*s.top+.3); P.fill(body&(np.abs(np.abs(x)-wd+.42)<.03)&(wd>1.0),YE)
    dd=np.hypot(x,y-s.dy); P.fill(body&(np.abs(dd-.72)<.05),WH)
    for i,(cx,cy) in enumerate(s.cells):
        rr=np.hypot(x-cx,y-cy); P.fill(body&(np.abs(rr-s.cell_r*1.12-.09)<.032),WH if K=='B' else OR)
        if K=='B': P.text(str(i+1),(cx-np.sign(cx)*1.42,cy,s.ztop(cy)),(1,0,0),(0,1,0),.42,WH,body)
    l=P.is_('lid'); P.fill(l&(np.abs(np.hypot(x-30,y)-s.cell_r*.80)<.022)&(up>.8),OR); P.fill(l&(np.abs(x-30)<.02*k)&(np.hypot(x-30,y)<s.cell_r*.5)&(up>.8),DK)
    # sail: number on both sides, light top edge, orange lip round the bridge
    o=s.org['Sail']; k_=P.is_('skin'); zz=z-o[2]-30 if z[k_].mean()>25 else z-o[2]; hh=s.sail[3]; [P.seam(1,q,k_,.013) for q in np.arange(np.floor(s.sail[0]),s.sail[1]+1,1.6*k)]; m=np.abs(zz-hh*.52)<.013; P.line=np.maximum(P.line,(m&k_).astype(np.float32)); P.c[k_&(zz<hh*.52)]*=.94; P.fill(k_&(zz>hh-.16*k),(150,156,160))
    fnt=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',128); T_={'A':'31','B':'52'}[K]; w=int(fnt.getlength(T_))+8; im=Image.new('L',(w,160),0); ImageDraw.Draw(im).text((4,8),T_,font=fnt,fill=255); im=np.asarray(im).astype(np.float32)/255; K_=92/(1.15*k); yc=s.sail[1]-4.3*k
    for q in(1,-1): g=map_coordinates(im,[80-(zz-hh*.62)*K_,(y-yc)*q*K_+w/2],order=1,cval=0)*k_*(x*q>0)*(np.abs(nx)>.5); P.c[...]=P.c*(1-g[...,None])+np.array(WH,np.float32)/255*g[...,None]
if W=='int':
    pn=P.is_('panel'); deck=np.where(z>U_-.02,U_,np.where((z>M_-.02),M_,L_)); hall=(y<YY['X'])|((K=='B')&(y<YY['M'])&(y>YY['T'])); deck=np.where(hall&(deck==U_),M_,deck); q=z-deck
    P.fill(pn&(q<.58),(112,128,134)); P.fill(pn&(np.abs(q-.60)<.022),OR); [P.seam(1,v,pn,.008) for v in np.arange(np.floor(YY['E']),YY['F'],1.2)]; [P.seam(1,v,P.is_('ceil'),.008) for v in np.arange(np.floor(YY['E']),YY['F'],1.2)]; [P.seam(0,v,P.is_('ceil'),.008) for v in np.arange(-6,7,1.2)]
    f=P.is_('lino'); c=((np.floor(x*1.6)+np.floor(y*1.6))%2==0); P.c[f&c]*=.90; P.fill(f&(np.abs(np.abs(x)-.62)<.022)&(z<M_+.05)&(y<YY['H'])&(y>YY['X']),YE)
    B=K=='B'
    def sign(t,y_,z_,face,x_=0,h=.17): P.text(t,(x_,y_+face*.061,z_),(-face,0,0),(0,0,1),h,DK,pn)
    hi=1.62+.22
    for t1,t2,y_,d in((('CONTROL ROOM','STAIRS',YY['C'],M_),('TORPEDO ROOM','STAIRS',YY['C'],L_),('CREW BUNKS','STAIRS',YY['C'],U_),('STAIRS','MESS',YY['H'],M_),('STAIRS','STORES',YY['H'],L_),('STAIRS','WARDROOM',YY['H'],U_))+((('MESS','MISSILE HALL',YY['M'],M_),('STORES','MISSILE HALL',YY['M'],L_),('MISSILE HALL','REACTOR PASSAGE',YY['T'],M_)) if B else (('MESS','REACTOR PASSAGE',YY['M'],M_),))+(('REACTOR PASSAGE','ENGINE ROOM',YY['X'],M_),)): sign(t1,y_,d+hi,-1); sign(t2,y_,d+hi,1)
    if K=='B':
        for i,(cx,cy) in enumerate(s.cells):
            e=np.sign(cx); P.text(str(i+1),(cx-e*1.02,cy,M_+2.05),(0,-e,0),(0,0,1),.40,DK,P.is_('tube')); 
        tb=P.is_('tube'); P.fill(tb&(np.abs(z-(M_+1.62))<.03),OR); P.fill(tb&(z<L_+.6),(150,158,160))
    sc=P.is_('screen'); g=np.maximum((np.abs((x*9)%1-.5)<.04),np.maximum((np.abs((z*9)%1-.5)<.04)&(np.abs(up)<.8),(np.abs((y*9)%1-.5)<.04)&(np.abs(nx)<.8)&(np.abs(ny)<.7))); P.glow[sc]=(.02,.10,.12); P.glow[sc&g]=(.06,.34,.36)
    if J['plot']:
        px,py,pz=J['plot']; rr=np.hypot(x-px,y-py); tab=sc&(np.abs(z-pz)<.03)&(rr<.8); P.glow[tab]=(.02,.10,.12); ring=(np.abs((rr*6)%1-.5)<.07)|(np.abs(x-px)<.006)|(np.abs(y-py)<.006); P.glow[tab&ring]=(.10,.62,.50); [P.glow.__setitem__(tab&(np.hypot(x-px-a,y-py-b)<.022),c_) for a,b,c_ in((.2,.3,(1,.4,.1)),(-.35,.12,(.3,1,.6)),(.05,-.4,(.3,1,.6)),(-.1,.45,(1,.4,.1)))]
    G_=P.is_('glow'); P.glow[G_]=(.16,.55,.95); b=np.clip(1-np.abs(((y*2.4)%1)-.5)*3,0,1); P.glow[G_]=(P.glow*(.5+.8*b[...,None]))[G_]
    P.glow[P.is_('lamp')]=(1,.96,.86); m=~P.is_('screen','lamp','glow','glass'); P.glow=np.maximum(P.glow,(P.c*.10*np.clip(P.ao,0,1)[...,None])*m[...,None])
if W=='arms':
    t=P.is_('torp'); [P.seam(1,v,t,.006) for v in(1.2,.4,-.6,-1.3)]; w=P.is_('white'); P.text('JUDGEMENT',(5,-.4,.752),(0,1,0),(-1,0,0),.34,DK,w) if 0 else None
    from PIL import ImageFont,ImageDraw
    fnt=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',128); L=int(fnt.getlength('JUDGEMENT'))+8; im=Image.new('L',(L,160),0); ImageDraw.Draw(im).text((4,8),'JUDGEMENT',font=fnt,fill=255); im=np.asarray(im).astype(np.float32)/255; K_=92/.34; an=np.arctan2(z,x-5)
    for c0 in(np.pi/2,-np.pi/2): dv=(an-c0+np.pi)%(2*np.pi)-np.pi; g=map_coordinates(im,[80+dv*.75*K_*-1,(y+.3)*K_+L/2],order=1,cval=0)*w*(np.abs(dv)<.6); P.c[...]=P.c*(1-g[...,None])+np.array(DK,np.float32)/255*g[...,None]
    [P.seam(1,v,w,.008) for v in(-3.4,-2.6,.2,1.9)]; P.fill(w&(y>2.75)&(y<4.4),(74,79,86)); P.fill(w&(np.abs(y-.35)<.10)&(((an*4/np.pi)%1)>.5),DK)
P.glow[0,0]=(.01,.01,.01); v=np.clip(-P.noise((1.6,1.6,.5),8)*.5-.05,0,.18)*P.is_('hull','skin','deck') if W=='ext' else None
P.done(f'{H}/{NAME}',ao=.55,brush=.03,dirt=v); print('PAINT',NAME)
