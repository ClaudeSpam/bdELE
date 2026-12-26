"""Paint for the carrier, same look as the Halberd. arg: hull|deck|island"""
import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,'D:/KSP_Dev/blender']; from paintkit import *; from plan import *
from PIL import ImageFont,ImageDraw
import paintkit
_rs=Image.Image.resize
def _resize(im,*a,**k):      # each channel alone: Pillow otherwise multiplies colour by the shine in alpha and rounds it to a few steps
    return Image.merge(im.mode,[_rs(q,*a,**k) for q in im.split()]) if im.mode=='RGBA' else _rs(im,*a,**k)
Image.Image.resize=_resize
W=sys.argv[1]; NAME=dict(hull='CarHull',deck='CarDeck',island='CarIsland',arms='CarArms',gear='CarGear')[W]
WH=(226,228,228); DK=(38,40,44); GR=(132,137,143); CH=(56,59,64); OR=(206,98,40); RED=(116,50,42); YE=(206,164,54)
PAL=dict(hull=((150,155,161),.16,.4),deck=((74,77,82),.06,.25),white=((214,216,214),.16,.4),grey=((132,137,143),.2,.45),dark=((50,53,58),.16,.35),black=((26,27,30),.2,.15),bronze=((178,136,72),.65,.3),dome=(RED,.12,.25),skin=((198,200,201),.16,.45),panel=((172,177,178),.10,.2),glass=((40,74,92),.95,0),lino=((84,92,98),.12,.15),ceil=((150,153,152),.08,.1),door=((150,154,158),.2,.5),orange=(OR,.18,.4),lamp=((250,246,232),.4,0),lampg=((60,220,110),.4,0),lampy=((255,180,40),.4,0),tread=((72,75,80),.24,.5),metal=((140,143,147),.5,.4),screen=((14,30,36),.7,0),seat=((50,54,60),.08,.15),cream=((198,198,188),.12,.25),frame=((150,154,158),.18,.4),array=((186,190,188),.10,.15))
PAL.update(mount=((168,173,178),.2,.45),lid=((140,145,150),.2,.4),frame=((120,125,130),.18,.4),vest=((236,236,236),.12,0),face=((128,186,72),.22,0),suit=((92,98,104),.08,0),trouser=((44,52,74),.08,0),glove=((70,66,58),.1,0),metal=((128,130,133),.6,.4)) if W=='arms' else None
PAL.update(tugbody=((214,166,48),.22,.5),firebody=((168,44,36),.28,.45),cranebody=((214,166,48),.2,.5),cartbody=((206,160,52),.18,.5),powerbody=((214,166,48),.2,.45),edgebody=((168,44,36),.2,.4),edgedeck=((92,97,102),.12,.4),bomb=((86,94,78),.14,.3),raft=((226,228,226),.25,.2),gpanel=((84,88,93),.18,.4),gdark=((30,32,35),.1,.2),gtyre=((26,26,28),.05,0),gglass=((40,62,76),.9,0),glamp=((240,238,222),.7,0),gsteel=((138,142,146),.45,.4),gbright=((186,190,194),.75,.2)) if W=='gear' else None
P=Paint(f'{H}/{W}_maps.npz',PAL); x,y,z=P.x,P.y,P.z; nx,ny,up=P.n[...,0],P.n[...,1],P.n[...,2]; near=np.abs(x)<28
def plates(m,ax,step,rows,seed=3,w=.03):
    a=P.p[...,ax]; [P.seam(ax,q,m,w) for q in np.arange(np.ceil(float(a[m].min())/step)*step,float(a[m].max()),step)]; [P.seam(2,q,m&(np.abs(up)<.75),w*.8) for q in rows]
    t=np.random.default_rng(seed).random((400,40)); j=np.floor(a/step).astype(int)%400; k=(np.digitize(z,sorted(rows))+3*(nx>0)+7*(ny>0))%40; P.c[m]*=(.95+.09*t[j,k])[m][:,None]
def big(t,c,u,h,col,m,tol=1e9):
    "letters laid straight onto a wall or the deck: u reading direction, v up, both unit vectors"
    u,v=[np.array(q,np.float32) for q in u]; f=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',160); w=int(f.getlength(t))+8; im=Image.new('L',(w,200),0); ImageDraw.Draw(im).text((4,10),t,font=f,fill=255); im=np.asarray(im).astype(np.float32)/255; k=115/h; d=P.p-np.array(c,np.float32)
    g=map_coordinates(im,[100-(d@v)*k,(d@u)*k+w/2],order=1,cval=0)*m; P.c[...]=P.c*(1-g[...,None])+np.array(col,np.float32)/255*g[...,None]
# The user wants no plate lines: smooth paint everywhere.
P.seam=lambda *a,**b:None
def plates(*a,**b): pass
if W=='hull':
    m=P.is_('hull')&near; plates(m,1,6.,(1.,3.4,6.2,8.8)); P.fill(m&(z<.55),RED,.12); P.fill(m&(np.abs(z-.75)<.22),CH); P.fill(m&(np.abs(z-1.08)<.07),WH)
    for s in(1,-1): big('81',(0,86,8.6),((0,s,0),(0,0,1)),3.6,WH,m&(x*s>0)&(z>1.4)); big('COLOSSUS',(0,-97,9.5),((0,s,0),(0,0,1)),1.3,WH,m&(x*s>0)&(z>1.4)&(y>-109))
    big('COLOSSUS',(0,-110,10.2),((1,0,0),(0,0,1)),1.1,DK,m&(ny<-.7)); 
    f=P.is_('lino'); P.fill(f&(np.abs(np.abs(x)-9.6)<.10),YE); [P.seam(1,q,f,.02) for q in np.arange(-72,37,4.)]; [P.seam(0,q,f,.02) for q in(-6,-2,2,6)]; a=LIFT[0]
    e=np.maximum(np.maximum(a[0]-x,x-a[1]),np.maximum(a[2]-y,y-a[3])); P.fill(f&(np.abs(e-.35)<.35)&(((x+y)%1.6)<.8),YE); P.fill(f&(np.abs(e-.35)<.35)&(((x+y)%1.6)>=.8),DK)
    pn=P.is_('panel'); P.fill(pn&(z<F+1.3),(118,126,132)); P.fill(pn&(np.abs(z-F-1.35)<.06),OR)
    for i,yy in enumerate(range(-68,36,12)): [big(f'BAY {i+1}',(s*IW,yy+2,F+2.3),((0,-s,0),(0,0,1)),.8,DK,pn&(x*s>0)&(np.abs(nx)>.7)) for s in(1,-1)]
    big('NO SMOKING',(0,36.95,F+3.6),((1,0,0),(0,0,1)),.9,OR,pn&(ny<-.7)); big('NO SMOKING',(0,-73.95,F+3.6),((-1,0,0),(0,0,1)),.9,OR,pn&(ny>.7))
if W=='deck':
    d=P.is_('deck')&near&(z>FD-.05)&(up>.8); P.c[d]*=(1+P.noise((.6,.6,.6),2)*.22+P.noise(3,5)*.10)[d][:,None]; [P.seam(1,q,d,.03) for q in np.arange(-108,110,6.)]; [P.seam(0,q,d,.03) for q in np.arange(-24,25,6.)]
    c,s=math.cos(math.radians(ANG)),math.sin(math.radians(ANG)); off=(x-3.0)*c+(y+110)*s; al=-(x-3.0)*s+(y+110)*c; on=d&(al>1)&(al<150)
    tyre=np.exp(-((np.abs(off)-1.3)/1.1)**2)*np.exp(-((al-46)/26)**2)*.35; P.c[on]*=(1-tyre)[on][:,None]
    # lines with smooth edges: how much of each pixel is covered, instead of yes or no. PX = one pixel in metres
    PX=.042; cov=lambda dist,w:np.clip((w-dist)/PX+.5,0,1); per=lambda q,p,a,b:cov(np.abs(((q-(a+b)/2+p/2)%p)-p/2),(b-a)/2)       # stripe from a to b, repeated every p
    def soft(m,col,*cs): g=(np.minimum.reduce(cs)*m).astype(np.float32)[...,None]; P.c[...]=P.c*(1-g)+np.array(col,np.float32)/255*g
    soft(on,WH,cov(np.abs(np.abs(off)-SW),.22)); soft(on,WH,cov(np.abs(off),.2),per(al,10,0,6)); soft(on,WH,cov(np.abs(off),SW),cov(np.abs(al-3),.5),per(off,2,0,1)); soft(on,OR,cov(np.abs(np.abs(off)-SW-.65),.12),per(al,2,0,1.2))
    for (a,b),(e,f) in CAT:                                                      # catapult lanes
        L=math.hypot(e-a,f-b); q=((e-a)/L,(f-b)/L); o=(x-a)*q[1]-(y-b)*q[0]; l=(x-a)*q[0]+(y-b)*q[1]; soft(d,WH,cov(np.abs(np.abs(o)-.75),.07),cov(-l,3),cov(l,L+1)); soft(d,YE,cov(np.abs(l),.12),cov(np.abs(o),2.2)); soft(d,YE,cov(np.abs(np.abs(o)-4.6),.08),cov(-l,JBD+3.4),cov(l,0))
    for i,l in enumerate(LIFT):
        e=np.maximum(np.maximum(l[0]-x,x-l[1]),np.maximum(l[2]-y,y-l[3])); rim=(d&(e>.1),cov(np.abs(e-.425),.325)); soft(rim[0],DK,rim[1]); soft(rim[0],YE,rim[1],per((x+y)/math.sqrt(2),1.6/math.sqrt(2),0,.8/math.sqrt(2)))
    big('81',(0,97,FD),((1,0,0),(0,1,0)),6.,WH,d); big('81',(AX(-97)+4.4,-97,FD),((1,0,0),(0,1,0)),4.5,WH,d)
    lf=P.is_('deck')&(x>45)&(z<.1)&(up>.8); P.fill(lf&(np.abs(x-60)<.1)&(np.abs(y%40-0)<0),WH)
    cl=P.is_('ceil')&(z<0); [P.seam(1,q,cl,.09) for q in np.arange(-108,110,4.)]; [P.seam(0,q,cl,.09) for q in(-8,-4,0,4,8)]; k=P.is_('hull'); plates(k,1,6.,(9.8,)); w=P.is_('tread')
if W=='island':
    k=P.is_('skin'); rows=(L2,L3,L4,L4+2.3); plates(k&(np.abs(ny)<.7),1,2.4,rows,3,.013); plates(k&(np.abs(ny)>=.7),0,2.4,rows,8,.013); P.fill(k&(z<FD+.5),GR); P.fill(k&(z>L3+.60)&(z<L3+1.68),CH); P.fill(k&(z>L4+4.2),CH); P.fill(P.is_('grey')&(z>26),CH)
    for s,xx in((1,23.),(-1,15.5)): big('81',(xx,-29.5 if s>0 else -36.8,L2+(1.2)),((0,s,0),(0,0,1)),1.9 if s>0 else 1.6,DK,k&(nx*s>.7)&(z<L3)&((x-19)*s>0))
    big('COLOSSUS',(19.25,-40,FD+3.4),((1,0,0),(0,0,1)),.8,DK,k&(ny<-.7)&(y<-39.3)&(z<L3))
    pn=P.is_('panel'); [P.fill(pn&(z>h)&(z<h+.6),(118,126,132)) for h in(L1,L2,L3)]; [P.fill(pn&(np.abs(z-h-.62)<.02),OR) for h in(L1,L2,L3)]; [P.seam(1,q,pn,.01) for q in np.arange(-40,-19,1.5)]; [P.seam(0,q,P.is_('ceil'),.01) for q in np.arange(15,24,1.2)]; [P.seam(1,q,P.is_('ceil'),.01) for q in np.arange(-40,-19,1.2)]
    f=P.is_('lino'); P.c[f&((np.floor(x*1.6)+np.floor(y*1.6))%2==0)]*=.90; a=P.is_('array'); P.c[(((np.abs((y*7)%1-.5)<.05)|(np.abs((z*7)%1-.5)<.05))&a)]*=.82
    sc=P.is_('screen'); g=np.maximum(np.abs((x*9)%1-.5)<.04,np.abs((z*9+y*5)%1-.5)<.04); P.glow[sc]=(.02,.10,.12); P.glow[sc&g]=(.06,.34,.36); r=np.hypot(x-18.9,y+29); t=sc&(np.abs(z-L2-.63)<.05)&(r<1.2); P.glow[t]=(.02,.10,.12); P.glow[t&((np.abs((r*5)%1-.5)<.07)|(np.abs(x-18.9)<.008)|(np.abs(y+29)<.008))]=(.10,.62,.50)
    # deck control table: the flight deck in small
    t=sc&(np.abs(z-L1-.67)<.06)&(np.abs(x-18.6)<.8); X=(x-18.6)*54; Y=(y+28.5)*54; ins=t&(X>np.interp(Y,*zip(*EL)))&(X<np.interp(Y,*zip(*ER)))&(np.abs(Y)<110); P.glow[t]=(.01,.03,.05); P.glow[ins]=(.05,.22,.26); P.glow[ins&(np.abs(np.abs(X-3+(Y+110)*.1419)-8.5)<.5)]=(.3,.7,.6)
if W=='gear':                                                     # black and yellow ends on what drives, seen from afar
    U=(x+40)%16-8                                                  # each machine stands 16 m from the next
    for q,a,b in(('tugbody',-1.62,1.50),('cranebody',-3.12,3.05)): m=P.is_(q)&((y<a)|(y>b)); P.fill(m&(((U+z)%.5)<.25),DK)
    m=P.is_('bomb'); P.fill(m&(y>.52)&(y<.60),YE)
    P.glow[P.is_('glamp')]=(.5,.48,.40)
P.glow[P.is_('lamp')]=(1,.96,.86); P.glow[P.is_('lampg')]=(.1,1,.35); P.glow[P.is_('lampy')]=(1,.65,.05); m=P.is_('panel','lino','cream','frame','seat','ceil')&~(P.is_('ceil')&(z<-49)&((np.abs(x)>IW)|(y<-74)|(y>37))); P.glow=np.maximum(P.glow,(P.c*(.09 if W=='island' else .16)*np.clip(P.ao,0,1)[...,None])*m[...,None]); P.glow[0,0]=(.01,.01,.01)
v=np.clip(-P.noise((.5,.5,.25),8)*.5-.05,0,.18)*P.is_('hull','skin','deck','grey')
P.done(f'{H}/{NAME}',ao=.5,brush=.02,dirt=v)
if W in('arms','gear'):
    os.path.exists(f'{H}/{NAME}_GLOW.png') and save_dds(f'{H}/{NAME}_GLOW.png',f'{H}/{NAME}_GLOW.dds'); print('PAINT',W); sys.exit()
im=Image.open(f'{H}/{NAME}_GLOW.png'); im.resize((2048,2048)).save(f'{H}/{NAME}_GLOW.png'); save_dds(f'{H}/{NAME}_GLOW.png',f'{H}/{NAME}_GLOW.dds')
for q in('.png','_NRM.png'): Image.open(f'{H}/{NAME}{q}').resize((2048,2048)).save(f'{H}/{NAME}{q}')
print('PAINT',W)
