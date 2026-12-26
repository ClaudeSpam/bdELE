"""Low, dull greys in flat panels; nothing bright outside. arg: hull|house|arms"""
import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,'D:/KSP_Dev/blender']; from paintkit import *; from lines import *
W=sys.argv[1]; NAME=dict(hull='StlHull',house='StlHouse',arms='StlArms')[W]; SK=(134,143,151); DK=(52,56,61); OR=(206,98,40); YL=(196,150,60); PALE=(182,189,194)
PAL=dict(hull=(SK,.12,.25),skin=((140,149,157),.12,.25),deck=((72,77,83),.06,.3),bulk=((120,126,132),.1,.2),hatch=((84,89,95),.08,.3),grey=((118,124,131),.18,.4),dark=(DK,.14,.3),black=((26,27,30),.2,.15),bronze=((178,136,72),.65,.3),panel=((166,172,172),.10,.2),glass=((26,44,56),.95,0),lino=((74,84,92),.12,.15),ceil=((206,208,202),.08,.1),door=((130,138,146),.14,.4),orange=(OR,.18,.4),lamp=((250,246,232),.4,0),tread=((72,75,80),.24,.4),metal=((160,163,166),.6,.4),screen=((14,30,36),.7,0),seat=((50,54,60),.08,.15),cream=((198,198,188),.12,.25),bunk=((92,56,46),.04,.1),frame=((92,98,104),.12,.3),array=((112,121,129),.08,.1),white=(PALE,.14,.3))
MAPS=f'{H}/{W}_maps.npz'
if W=='hull':                                        # painted at the size it is used at
    z=np.load(MAPS); MAPS=f'{H}/hull_half.npz'; np.savez(MAPS,**{k:(z[k] if k=='ids' else z[k][::2,::2]) for k in z.files}); del z
P=Paint(MAPS,PAL); x,y,z=P.x,P.y,P.z; ny,up=P.n[...,1],P.n[...,2]
def plates(m,ax,step,rows,seed=3):
    return                                              # smooth skin: no panel lines, no patchwork
    a=P.p[...,ax]
    if not m.any(): return
    [P.seam(ax,q,m,.02 if W=='hull' else .012) for q in np.arange(np.ceil(float(a[m].min())/step)*step,float(a[m].max()),step)]; [P.seam(2,q,m&(np.abs(up)<.9),.011) for q in rows]
    t=np.random.default_rng(seed).random((200,40)); j=np.floor(a/step).astype(int)%200; k=(np.digitize(z,sorted(rows))+3*(P.n[...,0]>0))%40; P.c[m]*=(.955+.08*t[j,k])[m][:,None]
if W=='hull':
    s=P.is_('hull')&(x<9); far=P.is_('hull')&(x>9)&(x<30); P.fill(s&(z<.25)&(y>-60),(44,47,51)); P.fill(s&(z<-.35)&(y>-60),(98,48,42)); P.fill(far,(98,48,42)); plates(s&(z>.25)&(y>-60),1,6.0,(2.3,)); plates(s&(z<-.35)&(y>-60),1,6.0,(-2.2,),5)
    d=P.is_('deck'); r=np.hypot(x,y+44)
    for q in((np.abs(r-3.6)<.09),(r<.40),(np.abs(x)<.08)&(np.abs(y+44)<9.5)&(r>3.6),(np.abs(np.abs(x)-4.3)<.06)&(y<-34)): P.fill(d&(y<-33.8)&q,PALE)
    l=P.is_('lino'); P.fill(l&(np.abs(np.abs(x)-1.9)<.05),YL)
if W=='house':
    k=P.is_('skin'); b=(x>9)&(x<35); plates(k&(np.abs(ny)<.75),1,3.0,()); pass
    pn=P.is_('panel'); P.fill(pn&(np.abs(z-F1-.64)<.02)&~b,OR); P.fill(pn&~b&(z<F1+.62),(118,126,132)); P.fill(pn&b&(z<D1+.5),(118,126,132)); [P.seam(1,q,pn,.008) for q in np.arange(-12,12,1.5)]; [P.seam(1,q,P.is_('ceil'),.008) for q in np.arange(-12,12,1.2)]
    f=P.is_('lino'); pass
    sc=P.is_('screen'); g=np.maximum((np.abs((x*9)%1-.5)<.04),(np.abs((z*9+y*5)%1-.5)<.04)); rr=np.hypot(x,y-2.9); tab=sc&(np.abs(z-F1-.635)<.05)&(rr<.8); P.glow[sc]=(.02,.10,.12); P.glow[sc&g&~tab]=(.06,.34,.36); P.glow[tab&((np.abs((rr*6)%1-.5)<.07)|(np.abs(x)<.006)|(np.abs(y-2.9)<.006))]=(.10,.62,.50)
if W=='arms':
    k=P.is_('skin'); hg=(y<-15); plates(k&hg&(np.abs(ny)<.75),1,3.0,(6.5,)); [P.seam(1,q,k&~hg&(np.abs(x)<2),.006) for q in()]; pn=P.is_('panel'); P.fill(pn&(z<FH+1),(118,126,132)); P.fill(pn&(np.abs(z-FH-1.02)<.025),OR); [P.seam(1,q,pn,.009) for q in np.arange(-33,-18,1.5)]; f=P.is_('lino')&hg; P.fill(f&(np.abs(np.abs(x)-2.5)<.05),YL)
P.glow[P.is_('lamp')]=(1,.96,.86); m=P.is_('panel','ceil','lino','cream','frame','seat','bunk','tread'); P.glow=np.maximum(P.glow,(P.c*.09*np.clip(P.ao,0,1)[...,None])*m[...,None]); P.glow[0,0]=(.01,.01,.01)
P.done(f'{H}/{NAME}',ao=.5,brush=.025)
if P.N>2048 and 'keep' not in sys.argv:
    from PIL import Image
    for q in('.png','_NRM.png','_GLOW.png'): im=Image.open(f'{H}/{NAME}{q}'); im.resize((2048,2048)).save(f'{H}/{NAME}{q}')
print('PAINT',W)
