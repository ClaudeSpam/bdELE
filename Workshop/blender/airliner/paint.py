"""Paints the Meridian maps. arg: body|bits|hold|inter"""
import sys,os,json,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from paintkit import *; from shape import *; W=sys.argv[1]; ONLY=sys.argv[2].split(',') if len(sys.argv)>2 else None; OUT=H+'/tex'; os.makedirs(OUT,exist_ok=True)
CM=dict(mask=((20,21,24),.3,.05),glass=((22,30,40),.95,0),seam=((58,60,63),.15,0),black=((26,27,30),.15,.05),duct=((150,152,156),.3,.1),metal=((168,171,175),.6,.3),chrome=((214,217,221),.95,.05),dark=((52,54,57),.25,.2),fan=((62,64,70),.7,.35),steel=((172,175,179),.55,.2),hub=((196,197,195),.4,.2),tyre=((32,32,34),.08,.08),lamp=((250,246,232),.6,0),lampw=((250,246,232),.6,0),red=((196,30,24),.5,.1),green=((30,150,60),.5,.1),orange=((208,96,34),.25,.3),tread=((78,82,88),.2,.6),panel=((108,114,120),.15,.35),cream=((200,200,190),.12,.2))
CM.setdefault('skin',((214,217,220),.36,.1)); CM.setdefault('belly',((172,178,184),.32,.1)); CM.setdefault('move',((196,200,204),.33,.1)); CM.setdefault('door',((210,213,216),.36,.1)); CM.setdefault('trim',((200,203,207),.35,.1)); [CM.setdefault(k,((190,193,197),.35,.1)) for k in('slat','dome','boom','tank')]; WH=(236,238,240)
if W=='body':
    # name: skin, belly, tail, stripe, door shade, lettering colour, titles
    LV=dict(Air=((230,232,234),(172,178,184),(22,52,96),(236,124,40),1.0,(22,52,96),'MERIDIAN AIR','ELE-M100'),Cargo=((226,226,222),(120,125,130),(62,66,72),(214,92,34),1.0,(62,66,72),'MERIDIAN CARGO','ELE-M200'),Tanker=((134,140,147),(118,124,131),(112,118,126),(214,160,46),1.0,(52,56,62),'KERBIN AIR FORCE','KAF 0412'),Sentry=((168,174,181),(138,144,151),(128,135,143),(66,124,168),1.0,(48,54,62),'KERBIN AIR FORCE','KAF 0418'))
    for L,(A,B,Tc,St,dk,Tx,t1,t2) in LV.items():
        if ONLY and L not in ONLY: continue
        P=Paint(H+'/body_maps.npz',{**CM,'skin':(A,.38,.10),'belly':(B,.32,.10),'move':(A,.35,.10),'door':(tuple(int(q*.97) for q in A),.38,.12),'trim':(tuple(int(q*.93) for q in A),.35,.15)}); P.ao[P.is_('door')]=1; P.bev[P.is_('door','glass','seam','mask')]=.5; x,y,z=P.x,P.y,P.z; paintd=P.is_('skin','door','move','trim','belly'); fus_=np.abs(x)<2.25; finm=(np.abs(x)<.45)&(z>2.35)&(y<-11)&P.is_('skin','move')
        cu=lambda a,b,q:np.interp(q,a,b); low=-1.05+.20*np.clip((y-13)/6,0,1)+.0; P.fill(P.is_('belly')&(z>-1.05),A,.38); P.fill(paintd&fus_&(z<np.where(y>11,-1.05+(y-11)*.07,np.where(y<-9,-1.05+(-9-y)*.115,-1.05)))&~finm,B,.32)
        sw=y+1.05*z; tail=paintd&((sw<-10.6)|finm&(sw<-6.6))&((np.abs(x)<2.25)); 
        if L in('Air','Cargo'):
            tl=tail&(z+.12*y>-2.6); P.fill(tl,Tc,.4); P.fill(tl&(sw>-11.7)&~finm,St,.4); P.fill(finm&(sw>-8.0),St,.4) if 0 else None
            P.fill(paintd&fus_&(np.abs(z+.62)<.045)&(y>-13)&(y<18.2),St if L=='Air' else Tc,.4)
        else:
            P.fill(finm&(np.abs(z-7.2)<.16),St,.35); P.fill(paintd&fus_&(np.abs(y-9.62)<.05)&(L=='Sentry'),St,.35); P.fill(paintd&(y>18.7),tuple(int(q*.72) for q in A),.25)
        # panel joints
        sk=P.is_('skin')&fus_&~finm
        for q in(18.95,): P.seam(1,q,sk,.010)
        for q in(16.0,14.4,12.0,10.2,7.7,5.2,2.8,.4,-2.0,-4.4,-8.0,-10.2,-12.0,-14.2,-16.4,-18.6,-20.4): P.seam(1,q,sk,.010)
        a=np.degrees(np.arctan2(np.abs(x),z)); 
        for q in(28,60,104,146): P.line=np.maximum(P.line,np.clip(1.3-np.abs(a-q)*.037/.010,0,1)*(sk&(y<15.5)&(y>-18))*.75)
        for q in(3.7,5.2,6.6): P.seam(2,q,finm,.010)
        be=P.is_('belly'); [P.seam(1,q,be,.010) for q in(5.4,2.4,-1.0,-4.6)]; P.seam(0,0,be,.010)
        for s in(1,-1):
            d=np.maximum(np.abs(y-MG[1])-.86,np.abs(x-s*1.35)-.98); P.line=np.maximum(P.line,np.clip(1.3-np.abs(d)/.012,0,1)*(be&(z<-2.2)))
        d=np.maximum(np.abs(y-15.2)-1.35,np.abs(x)-.35); P.line=np.maximum(P.line,np.clip(1.3-np.abs(d)/.012,0,1)*(sk&(z<-1.4))); P.seam(0,0,sk&(z<-1.4)&(np.abs(y-15.2)<1.35),.010)
        for s in(1,-1):
            on=paintd&(x*s>1.0); big=.42 if L!='Cargo' else .5; yy=9.4 if L!='Cargo' else 1.2
            def T(t,c,h,col,where): 
                "lettering laid on the round side: measured along y and z only"
                from PIL import ImageFont,ImageDraw
                f=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',64); w=int(f.getlength(t))+8; im=Image.new('L',(w,80),0); ImageDraw.Draw(im).text((4,4),t,font=f,fill=255); im=np.asarray(im).astype(np.float32)/255; k=46/h; u=(y-c[0])*(-s)*k*-1*-1; u=(y-c[0])*k if s>0 else (c[0]-y)*k; v=40-(z-c[1])*k; m=map_coordinates(im,[v,u+w/2],order=1,cval=0)*where; P.c=P.c*(1-m[...,None])+np.array(col,np.float32)/255*m[...,None]
            T(t1,(3.4 if L!='Cargo' else 1.4,1.22 if L!='Cargo' else .55),.42 if L!='Cargo' else .95,Tx,on&(z>0)&(z<2.0)); T(t2,(-10.6,.98),.24,WH if L in('Air','Cargo') else Tx,on&(z>.5)&(z<1.6)&(y<-8.4))
            T('CARGO' if L=='Cargo' else 'RESCUE' if L!='Air' else 'ELE',(16.0 if L!='Cargo' else -5.2,-.45),.16,Tx,on&(z<0)&(z>-.8))
            fm=finm&(P.n[...,0]*s>.3)
            T({'Air':'M','Cargo':'M','Tanker':'0412','Sentry':'0418'}[L],(-19.0 if L in('Air','Cargo') else -18.4,5.75 if L in('Air','Cargo') else 5.4),1.5 if L in('Air','Cargo') else .42,WH if L in('Air','Cargo') else Tx,fm)
        P.glow[P.is_('lamp','lampw')]=(1,.96,.86); P.done(OUT+f'/MerBody{L}',brush=.012,ao=.45); print('PAINT',L,flush=True)
if W=='bits':
    for L,A,Mv in(('Civ',(214,217,220),(196,200,204)),('Mil',(134,140,147),(122,128,135))):
        if ONLY and L not in ONLY: continue
        P=Paint(H+'/bits_maps.npz',{**CM,'skin':(A,.36,.10),'move':(Mv,.33,.10),'slat':((186,189,193),.6,.2),'dome':((44,47,53),.3,.08),'boom':((178,182,187),.35,.2),'belly':(A,.33,.10),'door':(A,.33,.1),'trim':(A,.35,.1)}); x,y,z=P.x,P.y,P.z; X=np.abs(x)
        wg=P.is_('skin')&(X>2.4)&(z<1.6)&(y<6)&(y>-11)&(np.hypot(X-0,z*0)>0); stb=P.is_('skin')&(y<-15)
        for q in(3.6,5.4,7.6,9.9,12.1,13.7,16.0,18.3): P.seam(0,q,wg,.009)
        # spar lines run with the leading and trailing edges
        lx=np.linspace(1.6,21.5,200); le=np.interp(X,lx,[wing(q)[0] for q in lx]); ch=np.interp(X,lx,[wing(q)[1] for q in lx]); f=(le-y)/ch
        for q in(.16,.56): P.line=np.maximum(P.line,np.clip(1.3-np.abs(f-q)*ch/.009,0,1)*(wg&(np.abs(P.n[...,2])>.6)))
        for q in(2.6,4.4,6.0): P.seam(0,q,stb,.009)
        P.fill(P.is_('dome')&(np.abs(x)<.85),(196,199,203),.3); d=P.is_('dome'); [P.seam(0,s*q,d,.010) for s in(1,-1) for q in(.85,)]; P.line=np.maximum(P.line,np.clip(1.3-np.abs(np.hypot(x,y-DOME[0])-2.6)/.010,0,1)*d)
        en=P.is_('skin')&(np.hypot(x,z)<1.6)&(y<.2)&(y>-7.2)&(np.hypot(x,z)>.9); [P.seam(1,q,en,.009) for q in(-.62,-2.35)]; P.seam(0,0,en&(z<0),.009)
        fa=P.is_('fan'); P.fill(P.is_('dark')&(np.hypot(x,z)<.30)&(y>-1.2)&(np.abs(((np.degrees(np.arctan2(x,z))+(y+.5)*620)%360)-180)<26),(230,230,228),.4)
        bm=P.is_('boom'); [P.fill(bm&(np.abs(y+q)<.22),(208,96,34),.3) for q in(2.6,)]; P.glow[P.is_('lamp','lampw')]=(1,.96,.86); P.done(OUT+f'/MerBits{L}',brush=.012,ao=.5); print('PAINT',L,flush=True)
if W=='hold':
    P=Paint(H+'/hold_maps.npz',CM); x,y,z=P.x,P.y,P.z; t=P.is_('tread'); q=((np.floor(x*12)+np.floor(y*12))%2==0); P.c[t&q]*=.90; P.fill(t&(np.abs(np.abs(x)-1.12)<.025),(214,168,46),.2); P.fill(t&(np.abs(x)<.02),(190,190,184),.2); c=P.is_('cream'); [P.seam(1,q,c|P.is_('panel'),.007) for q in np.arange(-15,12,1.5)]
    P.text('MERIDIAN CARGO',(0,11.98,1.42),(1,0,0),(0,0,1),.13,(90,94,100),c&(y>11.9)); 
    for i in range(1,10): P.text(str(i),(1.30,11-1.9*i,FC),(0,1,0),(-1,0,0),.16,(214,168,46),t)
    P.glow[P.is_('lampw')]=(1,.95,.84); P.glow=np.maximum(P.glow,P.c*.05); P.done(OUT+'/MerHold',ao=.65,brush=.02); print('PAINT hold')
if W=='inter':
    PAL=dict(CM,ceil=((214,215,212),.1,.05),panel=((112,118,126),.12,.25),cream=((206,205,196),.12,.12),carpet=((40,56,84),.01,0),trim=((190,193,196),.25,.2),dash=((56,60,67),.14,.4),black=((34,36,40),.2,.35),seat=((36,62,112),.05,.05),seatb=((122,86,58),.2,.12),seatc=((52,56,64),.08,.12),wood=((128,88,56),.3,.15),shutter=((178,180,176),.15,.15),bunk=((92,56,46),.04,.05),blanket=((128,58,44),.03,0),tank=((186,190,170),.35,.3),button=((66,70,76),.25,.3),keys=((46,48,53),.15,.2),door=((192,194,192),.2,.2),glassin=((150,190,225),.9,0),gauge=((232,230,216),.3,0),lamp=((250,246,232),.4,0),exit=((30,140,70),.3,0),led=((60,220,110),.4,0),ledo=((246,150,40),.4,0),scrM=((18,34,62),.6,0),scrR=((8,30,22),.6,0),scrT=((14,34,52),.6,0),scrB=((16,34,58),.6,0),scrN=((10,26,24),.6,0))
    P=Paint(H+'/inter_maps.npz',PAL); J=json.load(open(H+'/interior.json')); x,y,z=P.x,P.y,P.z; X=np.abs(x)
    ca=P.is_('carpet'); P.c[ca]*=(1+P.noise(38,2)*.6)[ca][:,None]; P.fill(ca&(((x*5+y*5)%1<.06)|((x*5-y*5)%1<.06)),(58,78,112),0)
    for i in('seat','seatb','seatc','bunk','blanket'): m=P.is_(i); P.c[m]*=(1+P.noise(60,4)*.30)[m][:,None]
    s_=P.is_('seat'); P.line=np.maximum(P.line,(s_&(np.abs(((X-.21))%1-.0)<.004)).astype(np.float32)*.5); b_=P.is_('seatb'); P.line=np.maximum(P.line,(b_&((y*14%1)<.07)&(P.n[...,2]>.7)).astype(np.float32)*.5); P.fill(P.is_('blanket')&(((y*6)%1)<.12),(214,196,160)); w=P.is_('wood'); P.c[w]*=(1+P.noise((3,40,40),6)*.5)[w][:,None]
    tk=P.is_('tank'); [P.seam(1,q,tk,.006) for q in(-.78,0,.78)]
    J2=J['place']; bt=P.is_('button'); names=dict(gear='GEAR',flaps='FLAPS',brake='BRAKE',light='LIGHT',engine='ENGINE',reverse='REVERSE',sas='SAS',trim='TRIM',ramp='RAMP',door='DOOR',boom='BOOM',radar='RADAR',cabin='CABIN',chime='CHIME',spoil='SPOILER',exit='EXIT',boom2='BOOM',lamp2='LIGHTS',cabin2='CABIN',chime2='CHIME')
    for k,t in names.items(): P.text(t,J2['btn_'+k][0],*J['uv'][k],.0145 if len(t)<6 else .0118,(236,232,214),bt,glow=.9)
    # painted pictures on the screens, drawn in each piece's own frame
    def rings(m,cx,cz,u,v,R,col,ang):
        r=np.hypot(u-cx,v-cz); a=np.arctan2(u-cx,v-cz); g=np.zeros(P.x.shape,np.float32)
        for q in(.25,.5,.75,1): g=np.maximum(g,np.clip(1.4-np.abs(r-q*R)/.0018,0,1)*.55)
        g=np.maximum(g,np.clip(1.4-np.abs(u-cx)/.0012,0,1)*.3*(r<R)); g=np.maximum(g,np.clip(1.4-np.abs(v-cz)/.0012,0,1)*.3*(r<R)); d=(ang-a)%(2*np.pi); g=np.maximum(g,(r<R)*np.exp(-d*2.2)*.6)
        for q,b in((.35,.7),(.6,2.2),(.8,4.1),(.55,5.2),(.9,1.3)): g=np.maximum(g,np.clip(1.6-np.hypot(u-cx-q*R*np.sin(b),v-cz-q*R*np.cos(b))/.004,0,1))
        P.glow=np.maximum(P.glow,(m*g)[...,None]*np.array(col)); P.glow[m]=np.maximum(P.glow[m],np.array(col)*.06)
    m=P.is_('scrR'); rings(m,-.05,.63,x,z,.145,(.25,1,.45),.9)
    for i in range(6): P.text(f'TRK {i+1}  {210+37*i%360}  FL{180+20*i}',(.155,.104+.0,.75-.04*i) if 0 else (.15,.118-.006-(.75-.04*i-.63)*-.28,.75-.04*i),(1,0,0),(0,.28,.96),.012,(90,255,140),m,glow=1)
    m=P.is_('scrT'); rings(m,0,0,x,y,.17,(.3,.7,1),2.2)
    m=P.is_('scrB'); P.glow[m]=(.04,.09,.16); 
    for i,t in enumerate(('AIR PICTURE','DATA LINK  OK','SECTOR 7')): P.text(t,(-.30+.31*i,.172,1.34),(1,0,0),(0,0,1),.026,(150,210,255),m,glow=1)
    g_=np.clip(1.5-np.abs(z-1.27-.02*np.sin(x*22)-.012*np.sin(x*57))/.0025,0,1)*m; P.glow=np.maximum(P.glow,g_[...,None]*np.array((.4,.8,1)))
    m=P.is_('scrM'); P.glow[m]=np.array((.05,.12,.24)); r=np.hypot((X-.21)*1,z-.585); r2=np.hypot(x,z-.74); mm=m&((np.abs(np.where(z<.68,r,r2)-.040)<.004)|((np.abs(np.where(z<.68,X-.21,x))<.005)&(np.where(z<.68,r,r2)<.04))); P.glow[mm]=(1,.6,.25)
    m=P.is_('scrN'); P.glow[m]=(.02,.07,.05); [P.text(t,(-.34+.17*i,16.776,.748),(1,0,0),(0,0,1),.022,(110,255,170),m,glow=1) for i,t in enumerate(('SPD','HDG','NAV','ALT','V/S'))]
    m=P.is_('gauge'); [P.fill(m&(np.abs(np.hypot(y-c,z-.74)-.050)<.004),(40,42,46)) for c in(.27,.43)]; [P.fill(m&(np.abs((y-c)*.6-(z-.74)*.8)<.005)&(np.hypot(y-c,z-.74)<.045)&(z>.74),(200,40,30)) for c in(.27,.43)]
    P.text('MERIDIAN',(0,16.83,.735),(1,0,0),(0,0,1),.02,(214,120,40),P.is_('dash')&(y>16.7),glow=.4); P.text('BOOM CONTROL',(0,.12,1.68),(1,0,0),(0,0,1),.05,(60,64,70),P.is_('cream')&(np.abs(z-1.68)<.05))
    for n,c in(('lamp',(1,.96,.88)),('led',(.2,1,.45)),('ledo',(1,.55,.1)),('exit',(.1,.55,.25))): P.glow[P.is_(n)]=c
    P.glow=np.maximum(P.glow,P.c*.16*np.clip(P.ao,0,1)[...,None]); P.done(OUT+'/MerCab',ao=.6,brush=.02); print('PAINT inter')
