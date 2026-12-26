import sys,os,json; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/..']; from seats import *
start(); S='Shell'; T='Trim'; X,YB,YF,ZT=.76,-.68,.61,.615; F=-.86; RD=.765; GX=.16; n=32
# drum below the ring, room above it
lathe(S,[(F,RD),(-.02,RD)],lambda f:'bay',40,axis='Z'); inward(OBJ[S][-1],(0,0,-.4)); cyl(S,(0,0,F-.02),(0,0,F),RD,'carpet',40)
corner_fill(S,-X,X,YB,YF,-.02,0,0,n,'panel',(0,0,1,RD if 0 else .60)) if 0 else None
for sx in(1,-1):
    for y0,y1 in((-.68,-.42),(.42,.61)): pass
box(S,(0,.60,-.02),(1.52,.03,.02),'panel'); 
for s in(1,-1): corner_fill(S,0 if s>0 else -X,X if s>0 else 0,YB,YF,ZT,s*CX,0,24,'cream',(0,0,-1,HR)); lathe(S,[(ZT,HR),(ROOF+.03,HR)],lambda f:'dark',24,axis='Z',at=(s*CX,0,0)); inward(OBJ[S][-1],(s*CX,0,.64)); quad(S,[(s*X,YB,-.02),(s*X,YF,-.02),(s*X,YF,ZT),(s*X,YB,ZT)],'cream',(-s,0,0))
# corners between drum and square room
bm=bmesh.new(); N=48
for k in range(N):
    a0,a1=[2*math.pi*(k+q)/N for q in(0,1)]; pr=lambda a:(lambda d:(lambda t:(d[0]*t,d[1]*t,-.02))(min(X/abs(d[0]) if abs(d[0])>1e-6 else 9,(YF/d[1] if d[1]>0 else YB/d[1]) if abs(d[1])>1e-6 else 9)))((math.cos(a),math.sin(a))); q=lambda a:(RD*math.cos(a),RD*math.sin(a),-.02); A,B=pr(a0),pr(a1)
    if math.hypot(*A[:2])>RD-.001 or math.hypot(*B[:2])>RD-.001:
        try: bm.faces.new([bm.verts.new(p) for p in(q(a0),A,B,q(a1))])
        except ValueError: pass
bm.normal_update(); [f.normal_flip() for f in bm.faces if f.normal.z<0]; add(S,bm,'panel')
quad(S,[(-X,YF,-.02),(X,YF,-.02),(X,YF,ZT),(-X,YF,ZT)],'panel',(0,-1,0))
# bulkhead with a barred window, magazine behind it
W0,W1,WX,YM=.22,.595,.60,-1.62
for x0,x1,z0,z1 in((-X,X,-.02,W0),(-X,-WX,W0,ZT),(WX,X,W0,ZT),(-WX,WX,W1,ZT)): box(S,((x0+x1)/2,YB-.02,(z0+z1)/2),(x1-x0,.04,z1-z0),lambda f:'panel' if f.calc_center_median().y>YB-.005 else 'bay')
for z in(W0,W1-.012): box(T,(0,YB+.008,z+.006),(2*WX,.03,.026),'hazard',.004)
for x in(-WX,-.30,-.115,.115,.30,WX): box(T,(x,YB+.004,(W0+W1)/2),(.022,.022,W1-W0),'metal' if abs(x)<WX else 'hazard',.004)
MZ=.17; quad(S,[(-WX,YM,MZ),(WX,YM,MZ),(WX,YB-.04,MZ),(-WX,YB-.04,MZ)],'bay',(0,0,1)); quad(S,[(-WX,YM,ZT),(WX,YM,ZT),(WX,YB-.04,ZT),(-WX,YB-.04,ZT)],'bay',(0,0,-1)); quad(S,[(-WX,YM,MZ),(WX,YM,MZ),(WX,YM,ZT),(-WX,YM,ZT)],'bay',(0,1,0)); [quad(S,[(s*WX,YM,MZ),(s*WX,YB-.04,MZ),(s*WX,YB-.04,ZT),(s*WX,YM,ZT)],'bay',(-s,0,0)) for s in(1,-1)]
# conveyor: chain plates front and back of the shells, end wheels, loading tray
for y in(-1.36,-.95): [box(T,(0,y,z),(1.0,.03,.016),'dark',.003) for z in(.305,.445,.575)]; [cyl(T,(s*.50,y-.015,.435),(s*.50,y+.015,.435),.075,'metal',16) for s in(1,-1)]
box(T,(0,YM+.02,.40),(.30,.04,.30),'olive',.01)
box(T,(0,-.40,.265),(.15,.46,.022),'metal',.005); [box(T,(s*.075,-.40,.295),(.014,.46,.05),'orange',.004) for s in(1,-1)]; box(T,(0,-.40,.05),(.05,.10,.42),'metal',.01)
# floor details, wall boxes, lamps
for k in range(10): a=math.radians(36*k); box(T,(.66*math.cos(a),.66*math.sin(a),F+.01),(.10,.03,.02),'metal',.004,rot=('Z',math.degrees(a)))
for s in(1,-1):
    box(T,(s*.735,-.38,.34),(.05,.42,.26),'dash',.012); [cyl(T,(s*.708,-.52+.09*k,.40),(s*.700,-.52+.09*k,.40),.012,'lamp' if k%2 else 'orange',8) for k in range(4)]; box(T,(s*.715,.10,.545),(.05,.40,.05),'black',.01)
    box(T,(s*CX,-.45,ZT-.012),(.34,.07,.02),'lamp',.004); [cyl(T,(s*.62,-.42-.05*k,-.70),(s*.62,-.42-.05*k,-.40),.02,'olive',8) for k in range(2)]
    for q in(-.16,0,.16): box(T,(s*CX+q*1.05,.50-abs(q)*.25,.545),(.155,.05,.11),'black',.01); box(T,(s*CX+q*1.05,.473-abs(q)*.25,.54),(.125,.012,.075),'glass',0)
box(T,(0,YM+.05,ZT-.02),(.8,.03,.02),'lamp',.004)
place={}; PC,PG=(-CX,.0,-.17),(CX,.0,-.17); seat('seatC',PC,.69); seat('seatG',PG,.69)
u,v=desk(T,PC,.27,('guard','smoke2','rear','loader','radar','lock','drop','hatchC'),place,off=-.015); desk(T,PG,.27,('guns','coax','sight','fire','stow','guard3','rear2','hatchG'),place,off=.015)
# --- gun breech, drawn round the bore; block slides down
A='breech'; box(A,(0,.20,0),(.25,.46,.25),'metal',.03); box(A,(0,-.035,0),(.28,.05,.28),'dark',.01); cyl(A,(0,-.066,0),(0,-.058,0),.064,'black',16); cyl(A,(0,.42,0),(0,.62,0),.09,'metal',16); [cyl(A,(q*.10,-.05,.145),(q*.10,.60,.145),.030,'olive',10) for q in(1,-1)]; box(A,(0,.30,-.16),(.10,.30,.08),'olive',.01)
box('block',(0,-.075,0),(.19,.035,.19),'steel',.010); box('block',(0,-.095,-.05),(.08,.02,.03),'orange',.004)
box('shield',(0,.36,.205),(.30,.40,.02),'olive',.006); [box('shield',(q*.15,.22,-.02),(.012,.56,.36),'olive',.004) for q in(1,-1)]     # guards between crew and gun
box('door',(0,0,0),(.21,.02,.24),'olive',.008); box('door',(0,.014,0),(.05,.014,.16),'orange',.004)
cyl('ram',(0,0,0),(0,.025,0),.045,'orange',14); cyl('ram',(0,-.14,0),(0,0,0),.022,'metal',10)
lathe('round',[(-.28,0),(-.28,.052),(-.262,.052),(-.258,.044),(-.02,.046),(.03,.036)],lambda f:'brass' if f.calc_center_median().y<0 else 'steel',14,axis='Y',flip=True); lathe('round',[(.03,.036),(.12,.036),(.20,.026),(.27,.006),(.28,0)],lambda f:'orange' if f.calc_center_median().y<.075 else 'olive',14,axis='Y',flip=True)
lathe('stub',[(-.045,0),(-.045,.052),(-.027,.052),(-.02,.046),(.045,.046),(.045,.040),(-.015,.040),(-.015,0)],lambda f:'brass',14,axis='Y',flip=True); inlid('lidin',HR)
json.dump(dict(place=place,u=tuple(u),v=tuple(v),PC=PC,PG=PG),open(H+'/basket.json','w')); finishplace(place)
finish('basket',2048,H,samples=6,ao=.3,bevel=.008,scale={**{g:2.0 for g in place},'round':1.8,'Shell':.8},away={'breech':(5,0,0),'block':(5,2,0),'shield':(5,4,0),'door':(5,6,0),'ram':(5,8,0),'round':(5,10,0),'stub':(5,12,0),'lidin':(5,14,0)})
