import sys,os,json; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from seats import *
start(); S='Shell'; T='Trim'; X0,X1=DX-.33,DX+.33; Y0,Y1,YS=.95,2.24,1.72; F=.37; zc=lambda x,y:1.245-max(0,y-YS)*.19; P=(DX,DY,.55); c=(DX,1.5,.9)
corner_fill(S,X0,X1,Y0,YS,1.245,DX,DY,24,'cream',(0,0,-1,HR)); quad(S,[(X0,YS,1.245),(X1,YS,1.245),(X1,Y1,zc(0,Y1)),(X0,Y1,zc(0,Y1))],'cream',(0,0,-1))
lathe(S,[(1.245,HR),(1.30,HR)],lambda f:'dark',24,axis='Z',at=(DX,DY,0),flip=True); inward(OBJ[S][-1],(DX,DY,1.27))
for x,w in((X0,(1,0,0)),(X1,(-1,0,0))): quad(S,[(x,Y0,F),(x,Y1,F),(x,Y1,.80),(x,Y0,.80)],'panel',w); quad(S,[(x,Y0,.80),(x,Y1,.80),(x,Y1,zc(0,Y1)),(x,YS,1.245),(x,Y0,1.245)],'cream',w)
quad(S,[(X0,Y0,F),(X1,Y0,F),(X1,Y1,F),(X0,Y1,F)],'carpet',(0,0,1)); quad(S,[(X0,Y0,F),(X1,Y0,F),(X1,Y0,1.245),(X0,Y0,1.245)],'panel',(0,1,0)); quad(S,[(X0,Y1,F),(X1,Y1,F),(X1,Y1,zc(0,Y1)),(X0,Y1,zc(0,Y1))],'panel',(0,-1,0))
place={}; seat('seatD',P,.16); u,v=desk(T,P,.31,('light','brake','horn','engine','smoke','sas','guard2','hatchD'),place)
# steering yoke on a short column, turns round its own z
ax=Vector((0,-.80,.60)).normalized(); SW=Vector((DX,DY+.235,.55+.34)); R=ax.to_track_quat('Z','Y'); cyl(T,SW-ax*.02,SW-ax*.20,.022,'black',12)
box('steering',(0,0,0),(.22,.045,.03),'black',.01); [cyl('steering',(q*.12,-.05,0),(q*.12,.065,0),.018,'rubber',10) for q in(1,-1)]; cyl('steering',(0,0,.015),(0,0,.020),.018,'orange',12); place['steering']=[tuple(SW),[*R]]
for x in(-.09,.09): box(T,(DX+x,2.0,.50),(.09,.02,.13),'metal',.006,rot=('X',-30))
for q in(-.20,0,.20): box(T,(DX+q,2.10-abs(q)*.2,1.075),(.17,.05,.12),'black',.01); box(T,(DX+q,2.073-abs(q)*.2,1.07),(.14,.012,.08),'glass',.0)
box(T,(X0+.03,1.30,.95),(.05,.44,.26),'dash',.012); [cyl(T,(X0+.055,1.16+.09*k,1.0),(X0+.063,1.16+.09*k,1.0),.012,'lamp' if k%2 else 'orange',8) for k in range(4)]; cyl(T,(X1-.06,1.08,.42),(X1-.06,1.08,.68),.045,'orange',12); box(T,(DX,1.0,1.22),(.30,.05,.02),'lamp',.004)
inlid('lidD',HR); json.dump(dict(place=place,u=tuple(u),v=tuple(v),P=P),open(H+'/driver.json','w')); finishplace(place)
finish('driver',1024,H,samples=12,ao=.3,bevel=.008,scale={g:2.0 for g in place},away={'lidD':(5,0,0)})
