"""Stock-style paint for the strategic weapons. arg big|small"""
import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H+'/..']; from paintkit import *; from PIL import ImageFont,ImageDraw
S=sys.argv[1]; OL=(98,105,78); CR=(214,211,196); DK=(38,40,44); OR=(206,98,40); YE=(222,172,52); RD=(168,46,38)
PAL=dict(olive=(OL,.14,.42),cream=(CR,.16,.40),dark=((54,57,62),.16,.35),black=((24,25,28),.2,.12),grey=((132,137,143),.2,.45),metal=((160,163,166),.6,.4),orange=(OR,.18,.4),steel=((104,116,128),.24,.5),red=(RD,.14,.3),char=((62,66,73),.12,.40),glass=((40,86,112),.95,0))
P=Paint(f'{H}/{S}_maps.npz',PAL); x,y,z=P.x,P.y,P.z
def word(t,x0,yc,h,ids,col=DK,R=None,sides=(0,180)):
    """Lettering along the body, the right way up on both sides."""
    f=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',96); L=int(f.getlength(t))+8; im=Image.new('L',(L,124),0); ImageDraw.Draw(im).text((4,6),t,font=f,fill=255); im=np.asarray(im).astype(np.float32)/255; K=70/h; a=np.arctan2(z,x-x0); r=np.hypot(z,x-x0) if R is None else R
    for q in sides:
        s=1 if np.cos(np.radians(q))>0 else -1; dv=(a-np.radians(q)+np.pi)%(2*np.pi)-np.pi; g=map_coordinates(im,[60-s*dv*r*K,s*(y-yc)*K+L/2],order=1,cval=0)*P.is_(*ids)*(np.abs(dv)<1.2)*(np.abs(x-x0)<2); P.c[...]=P.c*(1-g[...,None])+np.array(col,np.float32)/255*g[...,None]
def trefoil(x0,yc,rr,ids,sides=(0,180)):
    a=np.arctan2(z,x-x0); r=np.hypot(z,x-x0)
    for q in sides:
        dv=(a-np.radians(q)+np.pi)%(2*np.pi)-np.pi; u=(1 if q==0 else -1)*(y-yc); v=dv*r*(1 if q==0 else -1); d=np.hypot(u,v)/rr; t=np.degrees(np.arctan2(v,u)); w=P.is_(*ids)&(np.abs(dv)<1.2)&(np.abs(x-x0)<2)
        P.fill(w&(d<1.0),YE); P.fill(w&(d<1.0)&(d>.93),DK); P.fill(w&(d<.17),DK); P.fill(w&(d>.26)&(d<.80)&(((t+60)%120)<60),DK)
near=lambda x0,d=4:np.abs(x-x0)<d
def seams(x0,ys,ids,w=.010): [P.seam(1,q,P.is_(*ids)&near(x0),w) for q in ys]
def long(x0,n,ids,ylo,yhi,off=0,w=.010):
    a=np.arctan2(z,x-x0); r=np.hypot(z,x-x0); k=2*np.pi/n; d=np.abs((a-np.radians(off)+k/2)%k-k/2)*r; P.line=np.maximum(P.line,np.clip(1.3-d/w,0,1)*P.is_(*ids)*near(x0)*(y>ylo)*(y<yhi)*(r>.05))
def checks(x0,y0,y1,n,ids): a=np.arctan2(z,x-x0); P.fill(P.is_(*ids)&near(x0)&(y>y0)&(y<y1)&(((a*n/np.pi)%2)>1),DK)
if S=='big':
    # the first stage lies 80 m aside in the maps; same drawing for both
    for x0 in(0,80):
        seams(x0,(-6.2,-4.4,-2.6,.2,2.0,4.5),('olive',)); long(x0,4,('olive',),-7.9,3.1,45); long(x0,4,('olive',),3.8,5.1,45)
        ns=P.noise((1.2,1.2,1.2),5); P.c[P.is_('olive')&near(x0)]*=(1+ns*.16)[P.is_('olive')&near(x0)][:,None]
    word('RECKONING',0,1.05,.62,('olive',),CR,sides=(270,)) if 0 else None
    for q in(35,215):
        pass
    word('RECKONING',0,-.0+1.55,.46,('olive',),CR,.95,(0,180)) if 0 else None
    # big letters on the clear quarters, between the cable ducts
    f=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',96)
    for q in(90,270):
        for t,x0,yc,h in(('RECKONING',0,1.12,.46),('03',80,-3.5,.80)):
            L=int(f.getlength(t))+8; im=Image.new('L',(L,124),0); ImageDraw.Draw(im).text((4,6),t,font=f,fill=255); im=np.asarray(im).astype(np.float32)/255; K=70/h; a=np.arctan2(z,x-x0); dv=(a-np.radians(q)+np.pi)%(2*np.pi)-np.pi; g=map_coordinates(im,[60-dv*.95*K,(y-yc)*K+L/2],order=1,cval=0)*P.is_('olive')*near(x0,2)*(np.abs(dv)<1); P.c[...]=P.c*(1-g[...,None])+np.array(CR,np.float32)/255*g[...,None]
    trefoil(0,5.95,.27,('cream',),(0,180)); checks(0,2.955,3.065,14,('orange',)); checks(80,-7.195,-7.045,14,('orange',)); seams(0,(5.42,6.6,7.3),('cream',)); long(0,2,('cream',),5.3,7.9,90)
    k=40; seams(k,(1.6,.2,-1.5),('olive',)); long(k,6,('olive',),-1.4,3.4,30); trefoil(k,1.38,.24,('olive',)); word('OLD KING',k,-.36,.185,('olive',),CR,None,(45,135)); checks(k,2.055,2.205,12,('orange',)); m=P.is_('olive')&near(k,5); P.c[m]*=(1+P.noise((1.4,1.4,1.4),5)*.18)[m][:,None]
    s=P.is_('steel')&near(20,6); P.c[s]*=(1+P.noise(3,2)*.2)[s][:,None]
    o=P.is_('orange')&near(20,6)&(np.hypot(x-20,y)<1.6); P.fill(o&(((z*5+0*x)%1)<.45),DK)
else:
    n=P.is_('char'); [P.seam(1,q,n&near(0),.005) for q in(2.45,1.70,1.2,.45,-.6,-1.25,-1.9,-2.25)]; P.c[n&(z>.0)]*=1.05; P.fill(n&(np.abs(y-1.45)<.02)&near(0),OR); 
    for s in(1,-1): P.text('NIGHTFALL',(s*.265,.62,-.085),(0,s,0),(0,0,1),.10,(150,155,160),n) if 0 else None
    # lettering on the sloped flanks, laid on from the side
    f=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',96)
    for t,yc,h in(('NIGHTFALL',.35,.085),):
        L=int(f.getlength(t))+8; im=Image.new('L',(L,124),0); ImageDraw.Draw(im).text((4,6),t,font=f,fill=255); im=np.asarray(im).astype(np.float32)/255; K=70/h
        for s in(1,-1): g=map_coordinates(im,[60-(z+.085)*K,s*(y-yc)*K+L/2],order=1,cval=0)*n*(x*s>.1)*(np.abs(x)<1)*(z<0); P.c[...]=P.c*(1-g[...,None])+np.array((178,182,186),np.float32)/255*g[...,None]
    d=P.is_('dark'); [P.seam(0,q,d&near(q,1),.004) for q in(10.35,10.95,20-.35,20-.95)]; P.fill(d&((x>11.33)&(x<11.42)|(x<20-1.33)&(x>20-1.42)),OR)
    k=30; seams(k,(1.0,-.5,-1.2,-2.3),('cream',),.005); trefoil(k,1.52,.10,('cream',),(90,270)); g_=P.is_('cream')&near(k); word('FIREBRAND',k,-.62,.062,('orange',),CR,.48); P.seam(1,-1.2,P.is_('orange')&near(k),.004)
    k=40; seams(k,(.62,-.25),('cream',),.004); word('EMBER',k,.44,.10,('cream',)); trefoil(k,.80,.065,('cream',)); checks(k,.982,1.03,8,('orange',))
    k=50; seams(k,(.82,.12,-.45),('olive',),.005); long(k,4,('olive',),-.9,1.2,45,.005); trefoil(k,.98,.10,('olive',)); word('ANVIL',k,-.30,.095,('olive',),CR); m=P.is_('olive')&near(k); P.c[m]*=(1+P.noise((3,3,3),5)*.18)[m][:,None]
P.done(f'{H}/Nuke{S.title()}',ao=.55,brush=.03); print('PAINT',S)
