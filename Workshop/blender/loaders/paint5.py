import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); src=open(H+'/paint3.py').read(); sys.argv=['x','fuel']
exec(src[:src.index('P=Paint(')]); P=Paint(f'{H}/{K}_maps.npz',PAL); x,y,z=P.x,P.y,P.z; INK=(52,54,56); W=(226,224,210)
def curved(t,c,u,v,h,col,where):
    s0=1 if c[0]>0 else -1
    for q in np.arange(.80,1.16,.055): P.text(t,(s0*q,)+tuple(c[1:]),u,v,h,col,where)
pt=P.is_('paint'); side=np.abs(P.n[...,0])>.6; cab=pt&(z>1.1)&(y>-.15); tank=pt&(y<-.5)&(y>-5.05)&(z>1.2)&(np.abs(x)<1.14); n1=P.noise((1.5,1.15,1.7),21,1); n2=P.noise((1.3,1.0,1.5),57,1); cm=pt|(P.is_('olive2')&(y<-.5)); P.fill(cm&(n1>.12),(78,90,64)); P.fill(cm&(n2>.17)&(n1<.10),(158,146,108))
P.rect((1,2),(.68,1.20),(1.72,2.42),cab&side); P.seam(1,.62,cab&side); P.seam(2,1.76,cab); P.seam(2,2.46,cab); P.seam(0,.0,cab&(z>2.5)); P.seam(1,.98,cab&(z>2.85))
for s in(-1,1):
    P.text('27',(s*1.008,1.20,1.485),(0,s*1.,0),(0,0,1),.17,W,cab); P.rivet([(s*1.006,yy,zz) for zz in(1.31,1.66) for yy in np.arange(.80,1.62,.13)],.013,cab)
    r=tank&(x*s>1.0); band=r&(np.abs(z-1.72)<.05); P.fill(band,(188,44,34)); curved('FUEL',(s*1.13,-2.55,2.16),(0,s*1.,0),(0,0,1),.42,W,tank&(x*s>.75)); 
    curved('NO SMOKING',(s*1.12,-3.72,1.92),(0,s*1.,0),(0,0,1),.10,W,tank&(x*s>.75)); curved('ELE 27',(s*1.12,-1.22,2.0),(0,s*1.,0),(0,0,1),.12,W,tank&(x*s>.75))
for yy in(-1.4,-2.55,-3.72): P.seam(1,yy,tank,.005)
P.seam(2,2.02,tank&(np.abs(x)>1.0)&False)
P.text('FLAMMABLE',(.18,-6.10,2.52),(1,0,0),(0,0,1),.105,(188,44,34),P.is_('white')&(z>2.4))
e=pt&(y<-6.08)&(z<.75); P.fill(e&((x*3%1)<.5),(218,120,34)); P.fill(e&((x*3%1)>=.5),(232,230,222)); e=pt&(y<-5.9)&(np.abs(x)>1.0)&(z>1.0); P.fill(e&(((z*3)%1)<.5),(218,120,34)); P.fill(e&(((z*3)%1)>=.5),(232,230,222))
yl=P.is_('yellow')&(x>3); P.fill(yl&((np.arctan2(y,z)*3/np.pi%1)<.4),INK)
g=P.is_('glass'); d=(z-1.7)/.7+.35*y*side-.25*x*(~side); k=np.clip(d,0,1)*.30+.14*((d%.9)>.62); P.c[g]+=(np.array((.42,.52,.52))*k[...,None])[g]
t=P.is_('tread'); P.line=np.maximum(P.line,(t&(((x+y)*9%1<.12)^((x-y)*9%1<.12))).astype(np.float32)*.6)
P.glow[P.is_('light')]=(1,.95,.8); P.glow[P.is_('red')&(z<1)]=(.9,.12,.08); P.glow[P.is_('beacon')]=(1,.5,.08)
P.done(H+'/Fuel',dirt=np.where(x>3,0,np.clip((1.05-z)/1.0,0,1)**1.5*.45)*(~g))
