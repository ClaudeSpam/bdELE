"""Stock-style paint for the ship: light upper works, grey hull, near-black window band, black waterline, red-brown bottom. arg: hull|house|top|hangar|arms"""
import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from paintkit import *; from lines import *
W=sys.argv[1]; NAME=dict(hull='ShipHull',house='ShipHouse',top='ShipTop',hangar='ShipHangar',arms='ShipArms')[W]
WH=(226,228,228); DK=(38,40,44); GR=(132,137,143); CH=(56,59,64); OR=(206,98,40); RED=(116,50,42)
PAL=dict(hull=((158,163,168),.16,.4),deck=((78,82,88),.08,.35),bulk=((132,137,143),.12,.2),white=((214,216,214),.16,.4),grey=((132,137,143),.2,.45),dark=((50,53,58),.16,.35),black=((26,27,30),.2,.15),bronze=((178,136,72),.65,.3),dome=(RED,.12,.25),net=((96,100,106),.1,.2),skin=((204,206,204),.16,.45),panel=((166,172,172),.10,.2),glass=((40,74,92),.95,0),lino=((74,84,92),.12,.15),ceil=((206,208,202),.08,.1),door=((150,154,158),.2,.5),orange=(OR,.18,.4),lamp=((250,246,232),.4,0),tread=((72,75,80),.24,.5),metal=((160,163,166),.6,.4),screen=((14,30,36),.7,0),seat=((50,54,60),.08,.15),cream=((198,198,188),.12,.25),bunk=((92,56,46),.04,.1),frame=((150,154,158),.18,.4),array=((186,190,188),.10,.15),lid=((196,199,198),.16,.5))
P=Paint(f'{H}/{W}_maps.npz',PAL); x,y,z=P.x,P.y,P.z; nx,ny,up=P.n[...,0],P.n[...,1],P.n[...,2]
def tone(m,k): P.c[m]*=k
def plates(m,ax,step,rows,seed=3):
    """Panel joints with slightly uneven plates and rivet rows."""
    a=P.p[...,ax]; lo,hi=float(a[m].min()),float(a[m].max()); [P.seam(ax,q,m,.013) for q in np.arange(np.ceil(lo/step)*step,hi,step)]; [P.seam(2,q,m&(np.abs(up)<.75),.011) for q in rows]
    t=np.random.default_rng(seed).random((200,40)); j=np.floor(a/step).astype(int)%200; k=(np.digitize(z,sorted(rows))+3*(nx>0)+7*(ny>0))%40; P.c[m]*=(.94+.11*t[j,k])[m][:,None]
    near=np.abs(((a/step)%1)*step-.09)<.016; P.riv=np.maximum(P.riv,(near&(np.abs(z*5%1-.5)<.10)&(np.abs(up)<.75)&m).astype(np.float32)*.6)
if W=='hull':
    s=P.is_('hull')&(x<9)&(y<43); P.fill(s&(z<.38),CH); P.fill(s&(z<-.38),RED); m=s&(z>.38); plates(m,1,3.0,(1.6,2.9)); plates(s&(z<-.38),1,3.0,(-1.6,-2.6),5)
    P.fill(m&(z>st_deck-.16) if (st_deck:=np.interp(y,[t[0] for t in sorted(TAB)],[t[1] for t in sorted(TAB)])) is not None else m,CH)
    P.fill(P.is_('hull')&(x>9),RED)
    for q in(1,-1): P.text('77',(q*side(32,3.0),32,3.0),(0,q*1.0,0),(0,0,1),1.7,WH,m&(x*q>0)&(np.abs(y-32)<3)) if 0 else None
    # bow number and stern name follow the curved side, so they are laid on by height and length instead of on a flat card
    from PIL import ImageFont,ImageDraw
    def lay(t,c,h,q,zc,col):
        f=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',128); w=int(f.getlength(t))+8; im=Image.new('L',(w,160),0); ImageDraw.Draw(im).text((4,8),t,font=f,fill=255); im=np.asarray(im).astype(np.float32)/255; k=92/h
        g=map_coordinates(im,[80-(z-zc)*k,(y-c)*(-q)*-1*k*q*q+w/2 if q>0 else w/2-(y-c)*k],order=1,cval=0)*m*(x*q>0); P.c[...]=P.c*(1-g[...,None])+np.array(col,np.float32)/255*g[...,None]
    [lay('77',31.5,1.5,q,2.7,c) or 0 for q in(1,-1) for c in(WH,)]
    for q in(1,-1):
        for i,d in enumerate((-2,-1,0,1)): P.fill(m&(x*q>0)&(np.abs(y-38.0-.0)<.22)&(np.abs(z-(.9+.5*(i)))<.05),WH)
    d=P.is_('deck'); P.c[d]*=(1+P.noise(5,2)*.25)[d][:,None]; [P.seam(1,q,d,.010) for q in np.arange(-42,42,3.0)]; [P.seam(0,q,d,.010) for q in(-4,-2,2,4)]
    fd=d&(y<-26.3); r=np.hypot(x,y+34); P.fill(fd&(np.abs(r-3.6)<.10),WH); P.fill(fd&(r<.42),WH); P.fill(fd&((np.abs(x)<.09))&(np.abs(y+34)<7)&(np.abs(y+34)>3.6),WH); P.fill(fd&(np.abs(np.abs(x)-4.9)<.07),WH); P.fill(fd&(np.abs(x)<3)&(np.abs(y+34)<.08)&(np.abs(x)>1.0),WH)
    wk=d&(y>-26)&(np.abs(np.abs(x)-np.interp(y,[t[0] for t in sorted(TAB)],[t[2] for t in sorted(TAB)])+1.35)<.035); P.fill(wk,(196,150,60))
RUST=np.zeros_like(x); RN=.65+.7*np.clip(P.noise((6,6,1.5),5)+.5,0,1)
def streak(m,u,uc,z0,L_,w_,a_,seed=0):
    "rust running down from a point: u is the coordinate along the wall"
    r_=np.random.default_rng(int(abs(uc)*97+z0*13)+seed); L2=L_*r_.uniform(.7,1.3); i=np.nonzero(m&(np.abs(u-uc)<w_*7)&(z<z0)&(z0-z<L_*1.4)); zz=z[i]; t=np.clip((z0-zz)/L2,0,1); k=np.exp(-((u[i]-uc-.02*np.sin(zz*7+uc*5))/(w_*(1+t*1.2)))**2)*(1-t)**1.3; RUST[i]=np.maximum(RUST[i],k*a_*RN[i])
if W=='hull':
    H0=P.is_('hull')&(z>.30)&(x<9)&(y<43); nm=H0&(y<-42)
    for y_ in(33.5,31.2,28.9,26.6,14.6,12.3,10.0,7.7,1.4,-.9,-3.2,-12.4,-14.7,-17.0,-19.3,-21.6): streak(H0,y,y_,2.42,.9,.05,.45)
    for y_,z_ in((22.0,1.25),(3.6,1.1),(-6.4,1.2),(-8.2,.9),(-24.0,1.25),(-30.5,1.2)): streak(H0,y,y_,z_,1.1,.09,.75)
    for y_ in np.arange(-40,36,3.7): streak(H0,y,y_,float(np.interp(y_,[-42,10,36],[3.6,3.95,5.2])),1.5,.06,.42,3)
    streak(H0,y,36.6,2.9,2.2,.22,.8)
    for x_ in(-3.9,-2.75,2.75,3.9): streak(nm,x,x_,2.2,1.4,.07,.6)
    for x_ in(-1.65,-.7,.7,1.65): streak(nm,x,x_,.72,.5,.06,.6)
    # the thin doubler plates sit so close to the hull that the bake shades them black
    for y_,z_,L_,h_ in((24.2,1.9,2.2,.9),(4.8,1.75,2.6,1.0),(-11.5,1.6,1.6,.9),(-27.8,2.0,2.0,1.0)): P.ao[H0&(np.abs(y-y_)<L_/2+.05)&(np.abs(z-z_)<h_/2+.05)]=.93; P.rect((1,2),(y_-L_/2,z_-h_/2),(y_+L_/2,z_+h_/2),H0,.012)
    # boot-top stripe and the ship's name across the stern
    P.fill(H0&(np.abs(z-.44)<.05),WH); keep=P.p[...,1].copy(); P.p[...,1][nm]=0; P.text('HALBERD',(0,0,3.10),(1,0,0),(0,0,1),.36,DK,nm); P.p[...,1]=keep
if W in('house','top','hangar'):
    k=P.is_('skin'); far=(x>9); rows=dict(house=(5.2,6.3),top=(10.4,12.9,14.0),hangar=(4.6,6.6,7.45))[W]; plates(k&(np.abs(ny)<.7),1,2.0,rows); plates(k&(np.abs(ny)>=.7),0,2.0,rows,8)
    if W=='house':
        b=k&far; P.fill(b&(z>D1+.58)&(z<D1+1.60),CH); P.fill(k&~far&(z<4.55),GR); P.fill(k&(z>D2-.13),GR); [P.text('77',(q*3.78,-6.4,5.35),(0,q,0),(0,0,1),.8,DK,k&(x*q>0)&~far) for q in()]
        dr=P.is_('door'); P.rect((2,2),(4.25,4.25),(5.5,5.5),dr,.01)
        f=P.is_('lino'); q=((np.floor(x*1.6)+np.floor(y*1.6))%2==0); P.c[f&q]*=.90; pn=P.is_('panel'); P.fill(pn&(np.abs(z-(F:=4.06)-.62)<.02)&~far,OR); P.fill(pn&~far&(z<4.06+.60),(118,126,132)); P.fill(pn&far&(z<D1+.5),(118,126,132)); [P.seam(1,q,pn,.008) for q in np.arange(-9,9,1.5)]; [P.seam(0,q,P.is_('ceil'),.008) for q in np.arange(-4,24,1.2)]; [P.seam(1,q,P.is_('ceil'),.008) for q in np.arange(-9,9,1.2)]
        sc=P.is_('screen'); g=np.maximum((np.abs((x*9)%1-.5)<.04),(np.abs((z*9+y*5)%1-.5)<.04)); rr=np.hypot(x,y-4.0); tab=sc&(np.abs(z-4.69)<.05)&(rr<.8); P.glow[sc]=(.02,.10,.12); P.glow[sc&g&~tab]=(.06,.34,.36); ring=(np.abs((rr*6)%1-.5)<.07)|(np.abs(x)<.006)|(np.abs(y-4)<.006); P.glow[tab&ring]=(.10,.62,.50); [P.glow.__setitem__(tab&(np.hypot(x-a,y-4-b)<.022),c) for a,b,c in((.2,.3,(1,.4,.1)),(-.35,.12,(.3,1,.6)),(.05,-.4,(.3,1,.6)),(-.1,.45,(1,.4,.1)))]
        o=P.is_('orange'); P.fill(P.is_('deck')&~far&(np.abs(np.abs(x)-3.0)<.03),(196,150,60)) if 0 else None
    if W=='top': P.fill(k&(z>15.0)&(x<9),CH); P.fill(k&(z<9.35)&(x<9),CH); P.fill(k&(x>9)&(z>9.55),CH); a=P.is_('array'); g=((np.abs((y*7)%1-.5)<.05)|(np.abs((z*7)%1-.5)<.05))&a; tone(g,.82)
    if W=='hangar':
        P.fill(k&(z<4.55),GR); P.fill(k&(z>7.45)&(z<7.7),GR); P.fill(k&(z>9.85),CH); pn=P.is_('panel'); P.fill(pn&(z<4.9),(118,126,132)); P.fill(pn&(np.abs(z-4.92)<.025),OR); [P.seam(1,q,pn,.009) for q in np.arange(-26,-13,1.5)]
        P.text('HALBERD',(0,-25.55,7.15),(1,0,0),(0,0,1),.42,DK,k&(ny<-.5)); f=P.is_('lino'); P.fill(f&(np.abs(np.abs(x)-2.6)<.05),(196,150,60)); dr=P.is_('door')&(y>-6)|P.is_('door')&(y<-2) 
if W=='arms':
    P.text('KESTREL',(6,.2,.137),(0,1,0),(-1,0,0),.12,DK,P.is_('white')&(np.abs(x-6)<.3)); P.text('LONGBOW',(7.5-.236,-.4,.0),(0,-1,0),(0,0,1),.17,DK,P.is_('white')&(np.abs(x-7.5)<.3))
    g=P.is_('skin'); P.fill(g&(z<.75)&(x<18)&(x>14),GR); P.seam(1,0,g&(x<18),.008); P.seam(0,16,g&(x<18),.008); P.fill(g&(x>18)&(y>5.05),CH); P.fill(P.is_('grey')&(x<2)&(z<.0),CH); l=P.is_('lid'); P.fill(l&(np.abs(np.abs(x-4)-.29)<.018)&(up>.8),OR)
P.glow[P.is_('lamp')]=(1,.96,.86); m=P.is_('panel','ceil','lino','cream','frame','seat','bunk','tread'); P.glow=np.maximum(P.glow,(P.c*.09*np.clip(P.ao,0,1)[...,None])*m[...,None]); P.glow[0,0]=(.01,.01,.01)
v=np.clip(-P.noise((1.6,1.6,.5),8)*.55-.04,0,.22)*(P.is_('hull','skin','deck','lid','white','grey')) if W!='arms' else None
if W in('house','hangar'):
    K0=P.is_('skin')&(np.abs(up)<.5)
    for c_ in np.arange(-25,22,2.9): streak(K0,y,c_,(6.2 if W=='house' else 7.3) if c_<9 else 8.9,1.1,.05,.38)
P.c[:]=P.c*(1-RUST[...,None])+np.array((.44,.27,.17),np.float32)*RUST[...,None]
P.done(f'{H}/{NAME}',ao=.55,brush=.03,dirt=v)
for q in('.png','_NRM.png','_GLOW.png'): im=Image.open(f'{H}/{NAME}{q}'); im.size[0]>2048 and im.resize((2048,2048)).save(f'{H}/{NAME}{q}')
print('PAINT',W)
