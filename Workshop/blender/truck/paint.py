import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); from paintkit import *
PAL={'paint':((236,236,230),.22,.5),'glass':((34,44,54),.95,0),'black':((52,54,58),.16,.7),'dark':((62,64,68),.10,.5),'metal':((156,159,162),.42,.6),'chrome':((214,217,220),.45,.2),'light':((242,238,214),.8,0),'red':((188,44,34),.6,0),'orange':((218,120,34),.3,.5),'white':((228,228,222),.3,.2),'rubber':((44,44,46),.05,.2),'grease':((92,88,82),.6,.4)}
P=Paint(H+'/truck_maps.npz',PAL); x,y,z=P.x,P.y,P.z; pt=P.is_('paint'); cab=pt&(y>-.12)&(z>.9)&(x<3); side=np.abs(P.n[...,0])>.6
# colours: orange waist stripe, darker lower body, white roof
P.fill(cab&(z<1.12),(126,131,136)); P.fill(cab&(z>1.40)&(z<1.475),(218,120,34)); P.fill(cab&(z>1.475)&(z<1.50),(70,73,78)); P.fill(pt&(z<.95),(126,131,136))
# joints: doors, roof line, corner panels, waist
P.rect((1,2),(.64,1.02),(1.70,2.22),cab&side); P.seam(2,2.36,cab&side); P.seam(1,.12,cab&(z<2.6)); P.seam(2,1.12,cab); P.seam(2,2.62,cab); P.seam(0,0,cab&(z>2.62)); P.seam(1,.75,cab&(z>2.62))
P.rect((1,2),(.70,1.05),(1.62,1.36),cab&side,.005); P.rect((1,2),(.18,1.18),(.58,1.36),cab&side,.005)
for s in(-1,1):
    P.rivet([(s*.985,yy,1.16) for yy in np.arange(.2,.62,.1)]+[(s*.95,yy,2.42) for yy in np.arange(.0,1.5,.15)]+[(s*.98,.06,zz) for zz in np.arange(1.2,2.3,.14)],.012,cab)
    P.rivet([(s*.92,yy,.755) for yy in np.arange(-.9,-.15,.12)],.012,pt)
rl=P.is_('dark')&(np.abs(x)<.4); P.rivet([(s*.376,yy,.80) for s in(-1,1) for yy in np.arange(-2.4,.9,.22)],.013,rl)
# glass: soft sky reflection with a diagonal break
g=P.is_('glass'); d=(z-1.5)/.7+.35*y*(np.abs(P.n[...,0])>.6)-.25*x*(np.abs(P.n[...,1])>.6); k=np.clip(d,0,1)*.32+.16*((d%.9)>.62)
P.c[g]+=(np.array((.45,.55,.62))*k[...,None])[g]
# hazard stripes on the bumper bar, tyre walls
bar=P.is_('dark')&(z<.40)&(y>1.95); P.fill(bar&(((x+z)*6)%1<.5),(216,172,40)); P.fill(bar&(((x+z)*6)%1>=.5),(44,45,48))
P.fill(P.is_('light')|P.is_('red'),(242,238,214)) if 0 else None
P.glow[P.is_('light')]=(1,.95,.8); P.glow[P.is_('red')]=(.9,.12,.08)
r=np.hypot(y,z); t=P.is_('rubber')&(x>3); P.line=np.maximum(P.line,(t&(r>.395)&(np.abs(x-6)>.06)&((np.arctan2(z,y)*24/np.pi%1)<.22)).astype(np.float32)*.8); P.fill(t&(r>.30)&(r<.312)&(np.abs(x-6)>.12),(120,120,118))
dirt=np.clip((.95-z)/.9,0,1)**2*.42*(x<3)*(~g); P.done(H+'/Truck',dirt=dirt)
