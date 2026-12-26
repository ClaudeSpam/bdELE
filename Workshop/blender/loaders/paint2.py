import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from paintkit import *; import dims
K=sys.argv[1]; O=(118,126,92)
PAL={'paint':(O,.16,.45),'olive2':((100,108,78),.16,.45),'glass':((34,44,50),.95,0),'black':((52,54,56),.14,.6),'dark':((64,67,66),.10,.5),'metal':((150,153,152),.4,.6),'chrome':((214,217,220),.45,.2),'light':((242,238,214),.8,0),'red':((188,44,34),.6,0),'orange':((218,120,34),.3,.5),'rubber':((46,46,46),.05,.25),'wood':((158,126,84),.08,.25),'wood2':((142,111,72),.08,.25),'tread':((92,96,92),.2,.6),'yellow':((214,170,52),.25,.55),'white':((226,224,212),.2,.3),'beacon':((236,150,40),.8,0)}
P=Paint(f'{H}/{K}_maps.npz',PAL); x,y,z=P.x,P.y,P.z
if K=='crates':
    w=P.is_('wood','wood2'); gr=P.noise((2.2,2.2,2.2),5,2)+P.noise((26,26,26),9,1)*.5; P.c[w]*=(1+gr[w]*.42)[:,None]
    for cx,(i,(W,L,T)),n in((0,dims.crates.S,'BOMBS'),(4,dims.crates.M,'MISSILES'),(8,dims.crates.L,'LONG')):
        for s in(-1,1):
            cy=.52 if L>4 else 0; cz=.62 if L<3 else .66; b=P.is_('white')&(np.abs(x-cx)<W); sx=cx+s*(W/2+.011); near=b&((x-cx)*s>0)&(P.n[...,0]*s>.5)
            P.text('MUNITIONS',(sx,cy,cz+.075),(0,s,0),(0,0,1),.076,(52,54,56),near); P.text(n,(sx,cy,cz-.065),(0,s,0),(0,0,1),.088,(188,44,34),near)
        # hazard end rails
        e=P.is_('paint')&(np.abs(x-cx)<W)&(z>T-.09)&(np.abs(P.n[...,1])>.6)&(np.abs(y)>L/2-.1); P.fill(e&(((x-cx)*5%1)<.5),(218,120,34)); P.fill(e&(((x-cx)*5%1)>=.5),(232,230,222))
    P.done(H+'/Crates',dirt=np.clip((.35-z)/.35,0,1)**1.5*.4)
else:
    main=x<(3 if K=='fork' else 6); side=np.abs(P.n[...,0])>.6; yl=P.is_('yellow')
    if K=='fork':
        P.fill(yl&(z<1.0)&main&(y<-1.3)&(((x*3+z*3+y*0)%1)<.5),(52,54,56)); pt=P.is_('paint')&main; P.seam(1,-.9,pt&(z<1.1)); P.seam(2,.62,pt&(y<-.8)); P.rivet([(xx,-1.79,.99) for xx in np.arange(-.4,.41,.13)],.012)
        for s in(-1,1): P.text('08',(s*.652,-.02,.80),(0,s,0),(0,0,1),.20,(226,224,210),P.is_('olive2')&side)
        P.text('4.5 T',(6,1.72,.98),(-1,0,0),(0,0,1),.1,(226,224,210))
    else:
        cab=P.is_('paint'); P.rect((1,2),(-2.75,1.03),(2.75,1.21),cab&side&(x<3)); [P.seam(1,yy,cab&side&(x<3)) for yy in(-.85,.85)]
        c=P.is_('paint')&(x>2.5)&(x<6); P.seam(2,1.80,c); P.seam(1,.12,c&side)
        for s in(-1,1): P.text('31',(4-.62+s*.33,-.2,1.70),(0,s,0),(0,0,1),.13,(226,224,210),c)
        b=yl&(x>6)&(x<8.4); 
        for s in(-1,1): P.text('ELE  8 T',(7+s*.161,2.6,2.262),(0,s,0),(0,0,1),.10,(52,54,56),b)
        P.fill(yl&(x>10)&(((y*3+z*2)%1)<.4),(52,54,56)); P.fill(yl&(x>2.5)&(x<6)&(y<-1.1)&(z<2.07)&(((y*2+z*2+x*2)%1)<.35),(52,54,56))
    g=P.is_('glass'); d=(z-1.2)/.8+.35*y*side-.25*x*(~side); k=np.clip(d,0,1)*.30+.14*((d%.9)>.62); P.c[g]+=(np.array((.42,.52,.52))*k[...,None])[g]
    P.glow[P.is_('light')]=(1,.95,.8); P.glow[P.is_('red')]=(.9,.12,.08); P.glow[P.is_('beacon')]=(1,.5,.08)
    P.done(f"{H}/{'Fork' if K=='fork' else 'Yard'}",dirt=np.where(main,np.clip((1.1-z)/1.05,0,1)**1.5*.45,0)*(~g))
