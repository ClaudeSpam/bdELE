import sys; sys.path[:0]=['D:/KSP_Dev/blender']; from paintkit import *; import paintkit; W=sys.argv[1]; H='D:/KSP_Dev/blender/uniforms/'
SAGE=(98,106,74);SAGE2=(78,86,60);BLK=(34,35,37);DK=(52,54,56);NAVY=(42,54,82);NAVY2=(32,41,64);TAN=(150,126,88);TAN2=(122,101,70);GOLD=(214,168,60);WHT=(218,216,206);ORG=(212,104,34);MET=(150,152,154);RUB=(38,39,40)
def weave(p,k=.05): y,x=np.mgrid[:p.N,:p.N]; p.c*=(1+k*.4*(((x+y)//2%2)-.5)*1.0)[...,None]
def patch(p,c,n,r,ring,field,draw=None):
    """round patch on the surface at c, facing n"""
    c,n=[np.array(q,np.float32) for q in(c,n)]; n/=np.linalg.norm(n); up=np.array((0,1,0) if abs(n[2])>.9 else (0,0,1),np.float32); u=np.cross(up,n); u/=np.linalg.norm(u); v=np.cross(n,u); d=p.p-c; a,b,h=d@u,d@v,d@n; q=np.hypot(a,b); ok=(np.abs(h)<.03)&((p.n@n)>.25)&p.valid; p.line[ok&(q<r*1.1)]=0
    p.fill(ok&(q<r),ring,.1); p.fill(ok&(q<r*.84),field,.1); 
    if draw: draw(p,a/r,b/r,ok&(q<r*.84))
def jet(p,a,b,ok):      # a small delta over a horizon
    p.fill(ok&(b<-.25),(58,92,58)); s=(np.abs(a)<(.62-b)*.42*(b>-.42))&(b<.62); s&=~((b<-.12)&(np.abs(a)<.10+(-.12-b)*.9)&(b<-.2)); p.fill(ok&s,WHT)
def anchor(p,a,b,ok):   # a star over two waves
    t=np.arctan2(a,b-.16); q=np.hypot(a,b-.16); f=np.abs((t/(2*np.pi/5)+.5)%1-.5)*2*np.pi/5; R0,R1=.52,.21; p.fill(ok&(q*(R0*np.sin(f)+0)<1)&(q*np.sin(np.pi/5-f)*R1+q*np.sin(f)*R0<R0*R1*np.sin(np.pi/5)),GOLD); [p.fill(ok&(np.abs(b+.42+k-.05*np.sin(a*9))<.05),WHT) for k in(0,.17)]
if W in('pilotSuit','crewSuit'):
    pi=W[0]=='p'; base,dark=(SAGE,SAGE2) if pi else (NAVY,NAVY2); p=Paint(H+'suit_maps.npz',{'body':(base,.06,0),'helmet':(base if pi else (196,198,198),.25,.1)}); b=p.is_('body'); hm=p.is_('helmet'); x,y,z=np.abs(p.x),p.y,p.z; hz=z-2
    boot=b&(z<-.155)&(x<.2); sole=b&(z<-.245)&(x<.2); glove=b&(x>.292); arm=b&(x>.115)
    p.fill(b,base,.06); p.fill(boot,BLK if pi else (58,44,34),.22); p.fill(sole,(24,24,25),.05); p.fill(glove,(70,76,58) if pi else (52,50,48),.08); p.fill(glove&(p.n[...,2]<-.2),BLK if pi else (96,74,50),.08)
    neck=b&(z>.082)&(x<.09); p.fill(neck,dark,.05)
    p.seam(0,.292,arm,.0025); p.seam(2,-.155,b&(x<.2),.0025); p.seam(2,-.243,b&(x<.2),.002)
    if pi:                                                      # zips, knee board pocket, leg pockets
        p.fill(b&(np.abs(p.x)<.004)&(y>.0)&(z>-.13),(120,118,96),.4); p.seam(2,-.062,b&(x<.115),.002); p.rect((0,2),(.030,-.145),(.082,-.105),b&(y>.0)&(p.x>0),.0018); p.rect((0,2),(-.082,-.145),(-.030,-.105),b&(y>.0)&(p.x<0),.0018)
        p.fill(b&(np.abs(x-.284)<.007),dark,.05)
    else:                                                       # high-visibility bands and rank rings
        for a in(.262,.272,.282): p.fill(b&(np.abs(x-a)<.0028),GOLD,.3)
        for a in(.205,): p.fill(b&(np.abs(x-a)<.009),(196,198,190),.5)
        p.fill(b&(np.abs(z+.128)<.009)&(x<.2),(196,198,190),.5); p.fill(b&(np.abs(z+.072)<.008)&(x<.12),(70,56,40),.2); p.fill(b&(np.abs(z+.072)<.008)&(np.abs(p.x)<.013)&(y>0),MET,.6)
    for s in(1,-1): patch(p,(s*.165,-.03,.085),(0,0,1),.021,GOLD if not pi else ORG,(40,60,104) if pi else (28,36,56),None)
    for s in(1,-1):                                             # shoulder boards
        q=b&(p.n[...,2]>.35)&(np.abs(p.x-s*.165)<.021)&(np.abs(y+.03)<.021)
    if pi:                                                      # sealed helmet: olive with a grey stripe
        p.fill(hm&(np.abs(p.x)<.03),(120,124,116),.25); p.fill(hm&(hz<.13),DK,.2)
    else: p.fill(hm&(np.abs(hz-.45)<.018),NAVY,.25); p.fill(hm&(hz<.13),NAVY,.2)
    inner=hm&(np.einsum('ijk,ijk->ij',p.n,p.p-np.array((0,-.02,2.36)))<0); p.fill(inner,(26,27,29),.05)
    weave(p); out=H+W; paintkit.dds=lambda o:None; p.done(out,brush=.05,ao=.65,dirt=np.clip((-.19-z)*2.2,0,.16)*b)
    a=np.asarray(Image.open(out+'.png').convert('RGBA')); write_dds(a[::-1],out+'.dds')      # the game reads suit textures upside down, unlike part textures
if W=='pilot':
    pal={'shell':((112,118,110),.3,.5),'liner':((40,40,40),.05,0),'rubber':(RUB,.1,0),'dark':(DK,.2,.2),'metal':(MET,.6,.3),'cover':((96,102,95),.3,.5),'lens':((20,18,14),1,0),'mask':((70,74,66),.15,.2),'strap':(SAGE2,.05,0),'hose':((64,66,62),.12,.1),'vest':((104,96,68),.05,.05),'roll':((74,80,56),.06,0),'pocket':((112,103,74),.05,.05),'flap':((96,88,62),.05,.05),'web':((62,64,48),.05,0),'orange':(ORG,.15,.1)}
    p=Paint(H+'pilot_maps.npz',pal); sh=p.is_('shell','stripe','cover'); vz=p.z+1
    top=sh&(np.einsum('ijk,ijk->ij',p.n,p.p-np.array((0,-.02,.38)))>0)&(p.z>.385); p.fill(top&(np.abs(p.x)<.026),(44,56,86),.3); p.fill(top&(np.abs(np.abs(p.x)-.030)<.0045),GOLD,.3)
    for s in(1,-1): patch(p,(s*.17,-.08,.40),(s,0,0),.030,WHT,(40,60,104),jet)
    p.seam(2,.300,p.is_('shell')&(p.y<-.06),.002)
    v=p.is_('vest'); p.seam(2,-1.045,v,.0018); p.seam(2,-1.012,v,.0018); p.seam(2,-1.078,v,.0018); r=p.is_('roll'); [p.fill(r&(np.abs(vz-a)<.0035),(56,60,42)) for a in(.028,-.012)]
    weave(p,.04); p.done(H+'pilotGear',brush=.045,ao=.6)
if W=='crew':
    pal={'cap':(NAVY,.05,.05),'band':(NAVY2,.05,0),'brim':(NAVY2,.08,.1),'under':((60,64,60),.03,0),'dark':((40,42,44),.2,.3),'pad':((30,30,31),.05,0),'cup':((78,92,70),.25,.4),'metal':(MET,.6,.3),'foam':((26,26,27),.02,0),'vest':(TAN,.05,.05),'pocket':(TAN,.05,.08),'flap':(TAN2,.05,.08),'zip':((70,62,50),.4,0),'radio':((36,38,38),.2,.4),'panel':(TAN2,.05,0)}
    p=Paint(H+'crew_maps.npz',pal); p.x[p.is_('dark','pad','cup','metal','foam')]+=0; c=p.is_('cap'); r=np.arctan2(p.x,p.y+.022)
    [p.seam(0,0,c&(p.z>.47),.0022)]; d=np.abs((r/(np.pi/3)+.5)%1-.5)*np.hypot(p.x,p.y+.022); p.line=np.maximum(p.line,np.clip(1.3-d/.0022,0,1)*c*(p.z>.468))
    patch(p,(0,.125,.500),(0,1,0),.030,GOLD,(28,36,56),anchor); br=p.is_('brim'); p.fill(br&(p.y>.215-.55*np.abs(p.x)**1.6*2),GOLD,.3)
    v=p.is_('vest'); [p.seam(2,-1+q,v,.0018) for q in(-.074,-.034,.034)]; p.fill(v&(np.abs(p.z+1-.028)<.0045),(196,198,190),.5); p.text('CREW',(0,-.12,-1.010),(1,0,0),(0,0,1),.020,WHT,where=p.is_('panel'))
    weave(p,.04); p.done(H+'crewGear',brush=.045,ao=.6)
print('PAINTED',W)
