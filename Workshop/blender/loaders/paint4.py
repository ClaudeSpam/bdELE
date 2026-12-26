import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); src=open(H+'/paint3.py').read(); K=sys.argv[1]
exec(src[:src.index('P=Paint(')].replace('K=sys.argv[1]; ','')); PAL['wood']=((158,126,84),.08,.25); PAL['wood2']=((142,111,72),.08,.25); P=Paint(f'{H}/{K}_maps.npz',PAL); x,y,z=P.x,P.y,P.z; INK=(52,54,56)
w=P.is_('wood','wood2'); gr=P.noise((2.2,2.2,2.2),5,2)+P.noise((26,26,26),9,1)*.5; P.c[w]*=(1+gr[w]*.42)[:,None]
if K=='pallets':
    for cx,g,n in((0,'S','BOMBS'),(4,'M','MISSILES'),(8,'L','LONG'),(12,'B','BALLISTIC')):
        W,L,T=getattr(D,g)[1]
        for s in(-1,1): P.text(n,(cx,s*(L/2+.003),.30),(-s,0,0),(0,0,1),.095,(188,44,34),P.is_('white')&(np.abs(x-cx)<W/2)&(y*s>0))
        e=P.is_('paint')&(np.abs(x-cx)<W/2+.05)&(np.abs(y)>L/2-.5)&(z<.24); P.fill(e&(((x+y)*4%1)<.5),(218,120,34)); P.fill(e&(((x+y)*4%1)>=.5),(232,230,222))
    P.done(H+'/Pallets',dirt=np.clip((.22-z)/.22,0,1)**1.5*.35)
else:
    pt=P.is_('paint'); side=np.abs(P.n[...,0])>.6; cab=pt&(z>1.1)&(y>-.15); n1=P.noise((1.5,1.15,1.7),21,1); n2=P.noise((1.3,1.0,1.5),57,1); cm=pt|(P.is_('olive2')&(y<-1.9)); P.fill(cm&(n1>.12),(78,90,64)); P.fill(cm&(n2>.17)&(n1<.10),(158,146,108))
    P.rect((1,2),(.68,1.20),(1.72,2.42),cab&side); P.seam(1,.62,cab&side); P.seam(2,1.76,cab); P.seam(2,2.46,cab); P.seam(0,.0,cab&(z>2.5)); P.seam(1,.98,cab&(z>2.85))
    for s in(-1,1): P.text('52',(s*1.008,1.20,1.485),(0,s*1.,0),(0,0,1),.17,(226,224,210),cab); P.rivet([(s*1.006,yy,zz) for zz in(1.31,1.66) for yy in np.arange(.80,1.62,.13)],.013,cab)
    P.text('MUNITIONS',(0,D.YE-.052,1.165),(1,0,0),(0,0,1),.085,(188,44,34),P.is_('white'))
    e=pt&(np.abs(x)>1.1)&(z>1.08)&(z<1.25)&((y<D.YE+.9)|((y<D.Y0)&(y>D.Y0-.9))); P.fill(e&((y*2.5%1)<.5),(218,120,34)); P.fill(e&((y*2.5%1)>=.5),(232,230,222))
    e=pt&(y<D.YE-.03)&(z<.75); P.fill(e&((x*3%1)<.5),(218,120,34)); P.fill(e&((x*3%1)>=.5),(232,230,222))
    g=P.is_('glass'); d=(z-1.7)/.7+.35*y*side-.25*x*(~side); k=np.clip(d,0,1)*.30+.14*((d%.9)>.62); P.c[g]+=(np.array((.42,.52,.52))*k[...,None])[g]
    t=P.is_('tread'); P.line=np.maximum(P.line,(t&(((x+z)*9%1<.12)^((x-z)*9%1<.12))).astype(np.float32)*.6)
    P.glow[P.is_('light')]=(1,.95,.8); P.glow[P.is_('red')]=(.9,.12,.08); P.glow[P.is_('beacon')]=(1,.5,.08)
    P.done(H+'/Flat',dirt=np.clip((1.05-z)/1.0,0,1)**1.5*.45*(~g))
