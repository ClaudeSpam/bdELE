from PIL import Image,ImageDraw,ImageFont; from shape import *
W_,H_=2400,3060; BG=(22,38,58); INK=(222,234,246); DIM=(134,176,214); HOT=(244,186,74); a=Image.new('RGB',(W_,H_),BG); d=ImageDraw.Draw(a); F=lambda z:ImageFont.truetype('C:/Windows/Fonts/bahnschrift.ttf',z)
def T(x,y,s,z=26,c=INK,an='la'): d.text((x,y),s,font=F(z),fill=c,anchor=an)
T(50,34,'ELE "SHARD"  -  stealth strike jet, master design',52); T(50,100,'Every view and number on this sheet comes from the same 3D shape. All sizes in metres. The orange figure is kerbal height.',26,DIM)
for i,n in enumerate(('front','rear')): p=Image.open(f'h_{n}.png').convert('RGB').resize((1140,608)); a.paste(p,(50+1160*i,150))
def view(n,cx,cy,sc):
    i=Image.open(f'o_{n}.png'); i=i.resize((int(i.width*sc/100),int(i.height*sc/100)),Image.LANCZOS); a.paste(i,(int(cx-i.width/2),int(cy-i.height/2)),i)
def arrow(p,q,s,off=0,side='above'):
    d.line([p,q],fill=DIM,width=2); v=p[0]==q[0]
    for e,k in((p,1),(q,-1)):
        k*=1 if (q[1]>p[1] if v else q[0]>p[0]) else -1; d.polygon([e,(e[0]-6,e[1]+14*k),(e[0]+6,e[1]+14*k)] if v else [e,(e[0]+14*k,e[1]-6),(e[0]+14*k,e[1]+6)],fill=DIM)
    m=((p[0]+q[0])/2,(p[1]+q[1])/2); w=F(26).getlength(s)
    if v: d.rectangle((m[0]-w/2-6,m[1]-17,m[0]+w/2+6,m[1]+17),fill=BG); T(*m,s,26,INK,'mm')
    else: d.rectangle((m[0]-w/2-6,m[1]-17,m[0]+w/2+6,m[1]+17),fill=BG); T(*m,s,26,INK,'mm')
ext=lambda p,q:d.line([p,q],fill=(70,98,126),width=1)
SC=92; back=min(TAIL[2][1],T2[1]); LEN=LEN_N-back; SPAN=2*T2[0]; HT=TAIL[2][2]-GND
# top view + what goes where
cx,cy=640,1450; X=lambda x:cx+x*SC; Y=lambda y:cy-y*SC; view('top',cx,cy,SC); T(50,800,'TOP',30,HOT)
def dash(poly,c):
    for p,q in zip(poly,poly[1:]+poly[:1]):
        L=math.dist(p,q); n=max(1,int(L/14))
        for i in range(0,n,2): u,v=i/n,min(1,(i+1)/n); d.line([(p[0]+(q[0]-p[0])*u,p[1]+(q[1]-p[1])*u),(p[0]+(q[0]-p[0])*v,p[1]+(q[1]-p[1])*v)],fill=c,width=3)
R=lambda x0,y0,x1,y1:[(X(x0),Y(y0)),(X(x1),Y(y0)),(X(x1),Y(y1)),(X(x0),Y(y1))]
dash(R(-.95,BAY[0],.95,BAY[1]),(20,30,44)); dash(R(.12,-1.2,.95,-2.6),(150,40,30)); dash(R(-.95,-1.2,-.12,-2.6),(150,40,30))
def tag(x,y,tx,ty,s): d.line([(X(x),Y(y)),(tx,ty)],fill=HOT,width=2); d.ellipse((X(x)-5,Y(y)-5,X(x)+5,Y(y)+5),fill=HOT); r=tx>X(x); T(tx+(8 if r else -8),ty,s,24,INK,'lm' if r else 'rm')
tag(.25,3.0,900,1000,'Cockpit, 1 seat'); tag(.7,1.2,960,1120,'Weapon bay'); tag(1.72,1.95,930,1060,'Intake grid') if 0 else tag(1.6,1.75,1000,1240,'Air intake'); tag(.6,-1.9,1040,1560,'2 engines'); tag(3.4,-3.55,1090,1660,'Elevons')
bc=(X(0),Y(COM)); d.ellipse((bc[0]-15,bc[1]-15,bc[0]+15,bc[1]+15),fill=(20,28,40),outline=HOT,width=4); lc=(X(0),Y(AC)); d.ellipse((lc[0]-11,lc[1]-11,lc[0]+11,lc[1]+11),fill=(70,150,235)); d.line([bc,(400,1190)],fill=HOT,width=2); T(392,1190,'Balance point',24,INK,'rm'); d.line([lc,(400,1240)],fill=(70,150,235),width=2); T(392,1240,'Lift centre',24,INK,'rm')
yy=Y(back)+45; ext((X(-4.4),Y(T2[1])),(X(-4.4),yy+10)); ext((X(4.4),Y(T2[1])),(X(4.4),yy+10)); arrow((X(-4.4),yy),(X(4.4),yy),f'span {SPAN:.1f}'); xx=130; ext((X(0),Y(LEN_N)),(xx-10,Y(LEN_N))); ext((X(-1.56),Y(back)),(xx-10,Y(back))); arrow((xx,Y(LEN_N)),(xx,Y(back)),f'{LEN:.1f}')
# side
sx,sy=1780,1040; view('side',sx,sy,SC); S=lambda y:sx+y*SC; Z=lambda z:sy-(z-.2)*SC; T(1240,800,'SIDE',30,HOT); g=Z(GND); d.line([(1180,g),(2360,g)],fill=(90,120,150),width=2)
arrow((S(MW[1]),g+45),(S(NW[1]),g+45),f'wheelbase {NW[1]-MW[1]:.1f}'); xs=S(back)-45; arrow((xs,Z(TAIL[2][2])),(xs,g),f'{HT:.1f}'); ext((S(back),Z(TAIL[2][2])),(xs-10,Z(TAIL[2][2])))
ts=min(math.degrees(math.atan2(z-GND,MW[1]-y)) for x,y,z in [Q,T2,TAIL[2],TAIL[1]]); e=S(back)+20; d.line([(S(MW[1]),g),(e,g-(S(MW[1])-e)*math.tan(math.radians(ts)))],fill=HOT,width=2); T(S(-2.7),g+45,f'can tip back {ts:.0f} deg before the tail touches',22,HOT,'mm')
# front
fx,fy=1780,1490; view('front',fx,fy,SC); T(1240,1290,'FRONT',30,HOT); G=lambda z:fy-(z-.2)*SC; g=G(GND); d.line([(1300,g),(2260,g)],fill=(90,120,150),width=2); tw=MW[0]+.13; arrow((fx-tw*SC,g+40),(fx+tw*SC,g+40),f'wheels {2*tw:.1f} apart')
BH=P[2]-BF[2]; bx=fx+4.4*SC+50; BH=P[2]-U1[2]; arrow((bx,G(P[2])),(bx,G(U1[2])),f'body {BH:.1f}'); ext((fx,G(P[2])),(bx+10,G(P[2]))); ext((fx+1.05*SC,G(U1[2])),(bx+10,G(U1[2])))
# numbers
load=100*(COM-MW[1])/(NW[1]-MW[1]); y=1790; T(1240,y,'SIZES',30,HOT); y+=44
rows=[('Length',f'{LEN:.1f} m'),('Wingspan',f'{SPAN:.1f} m'),('Height on wheels',f'{HT:.1f} m'),('Wing area (whole flat shape)',f'{AREA:.0f} m2'),('Front edge swept back',f'{math.degrees(math.atan(9.6/4.2)):.0f} deg'),('Back edges, all the same angle',f'{math.degrees(math.atan(TE)):.0f} deg'),('Weapon bay',f'{BAY[0]-BAY[1]:.1f} x 1.9 x {BAY[2]:.1f} m'),('Target weight, loaded','11 t'),('Weight on nose wheel',f'{load:.0f} %')]
for k,v in rows: T(1240,y,k,27,INK); T(2350,y,v,27,INK,'ra'); d.line([(1240,y+36),(2350,y+36)],fill=(48,70,96),width=1); y+=44
y=2330; T(50,y,'THE SANITY RULES  (why it should not come out ugly)',34,HOT); y+=54
rules=['One closed skin first. Nose, body and wing are the same plates, never separate pieces stuck together.','One sharp edge runs right round the plane at one height. The front edge is a dead straight line, nose to wingtip.','Only a few angles: every back edge uses the same one, so nothing looks random.','The body rises and falls once: up to the cockpit, then down to the tail. No bumps after that.',f'Body depth is {BH/LEN*100:.0f}% of the length: thin enough to look fast, deep enough for a pilot, engines and missiles.','Wheels sit inside the body width, and the main pair is just behind the balance point.','Balance point is ahead of the lift centre, so it should fly nose-steady.','Plates are big in the middle and small only near the cockpit and tail. Detail goes on seams, never across a plate.','Plain grey picture first, from six sides. No paint until the shape is approved.']
for i,r in enumerate(rules): T(50,y,f'{i+1}.',28,HOT); T(100,y,r,28); y+=50
a=a.crop((0,0,W_,y+40)); a.save('sheet.png'); print(a.size,round(load),round(ts,1),round(LEN,2))
