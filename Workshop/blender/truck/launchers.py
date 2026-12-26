# Launcher trailers on the standard hitch. Kingpin at y=0, height 1.06; frame pivots up from the rear. arg: sam | rail
import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); from kit import *
KIND=sys.argv[sys.argv.index('--')+1]; SAM=KIND=='sam'; start(); T='Trailer'; E='erector'; F,R=.6,-5.0; AX=(-3.5,-4.42); PV=(0,-4.6,1.42); CB=(-2.6,.95); RP=(-3.85,1.42)
# chassis: solid front deck, open slot at the back for the lifting rams
box(T,(0,(F-2.3)/2,1.165),(1.94,F+2.3,.07),lambda f:'tread' if f.normal.z>.9 else 'dark',.01)
for s in(1,-1):
    box(T,(s*.73,(-2.3+R)/2,1.165),(.48,-R-2.3,.07),lambda f:'tread' if f.normal.z>.9 else 'dark',.01)
    box(T,(s*.99,(F+R)/2,1.13),(.05,F-R+.04,.17),'olive',.012); box(T,(s*.40,(R-1.55)/2,1.0),(.10,-R-1.55,.28),'dark',.01); box(T,(s*.40,-.35,1.105),(.10,1.7,.05),'dark',.008)
    for y in(.2,-.8,-1.8,-2.8,-3.8,-4.7): box(T,(s*.99,y,1.225),(.045,.09,.03),'metal',.006)
    for a in AX:
        ring=lambda x,r:[(s*x,a+r*math.cos(t),.42+r*math.sin(t)) for t in [math.radians(22+136*i/8) for i in range(9)]]
        loft(T,[ring(.98,.52),ring(.62,.52)],'olive',closed=False,flip=s<0); loft(T,[ring(.62,.49),ring(.98,.49),ring(.98,.52)],'dark',closed=False,flip=s<0)
    # side lockers with handles and hinges
    for y,l in((-2.32,1.12),):      # nothing hangs below the deck ahead of y=-1.25: the truck's rear wheels swing there
        box(T,(s*.80,y,.88),(.36,l,.46),'olive',.02); box(T,(s*.985,y,.88),(.012,l-.12,.36),'panel',.004); [box(T,(s*.996,y+d,.98),(.02,.05,.03),'metal',.004) for d in(-l*.3,l*.3)]
    # legs: front pair and rear pair share one retracting mesh
    for y in(-1.45,-4.92):
        box(T,(s*.62,y,.89),(.17,.15,.46),'dark',.012); box('legs',(s*.62,y,.37),(.09,.09,.62),'metal',.008); box('legs',(s*.62,y,.065),(.30,.26,.05),'orange',.012)
    # pivot brackets and ram mounts
    box(T,(s*.40,PV[1],1.30),(.12,.42,.34),'olive',.02); cyl(T,(s*.32,PV[1],PV[2]),(s*.50,PV[1],PV[2]),.085,'metal',14); box(T,(s*.26,CB[0],.93),(.16,.24,.18),'dark',.012)
    box(T,(s*.78,R-.02,1.0),(.30,.05,.12),'black',.01); box('LampR',(s*.82,R-.047,1.0),(.14,.012,.08),'red')
for y in(.3,-.6,-1.45,-2.25): box(T,(0,y,1.08),(1.9,.08,.09),'dark',.006)
box(T,(0,R-.0,1.0),(1.5,.06,.24),'olive',.012); box(T,(0,CB[0],.86),(.9,.14,.08),'dark',.006); box(T,(0,-3.96,1.0),(.8,.10,.12),'dark',.006)
box(T,(0,0,1.075),(1.0,.9,.03),'metal',.005); cyl(T,(0,0,1.07),(0,0,.95),.045,'metal',14); cyl(T,(0,0,.985),(0,0,.95),.06,'metal',14)
for a in AX: cyl(T,(-.62,a,.42),(.62,a,.42),.06,'dark',10); [box(T,(s*.40,a,.70),(.09,.5,.36),'dark',.02) for s in(1,-1)]
# rams: modelled pointing up at the origin of their own pivot (see export)
AW=(20,0,0)
cyl('ram',(0,0,-.05),(0,0,1.22),.062,'olive',16); cyl('ram',(0,0,1.18),(0,0,1.25),.072,'metal',16); cyl('ram',(-.09,0,0),(.09,0,0),.07,'metal',12)
cyl('rod',(0,0,0),(0,0,1.27),.038,'chrome',14); cyl('rod',(-.09,0,0),(.09,0,0),.062,'metal',12)
# frame shared by both
for s in(1,-1): box(E,(s*.22,-2.3,1.40),(.11,4.8,.16),'olive',.014); box(E,(s*.26,RP[0],1.40),(.13,.22,.22),'metal',.014)
for y in(-.1,-1.2,-2.4,-3.3,-4.55): box(E,(0,y,1.40),(.42,.12,.12),'dark',.01)
if SAM:
    r,ro=.345,.375; X,Z=.40,(1.87,2.66); Y0,Y1=-4.95,1.12
    for x in(-X,X):
        for z in Z:
            lathe(E,[(Y0,0),(Y0,ro*.80),(Y0+.07,ro),(Y1-.02,ro),(Y1,ro-.012),(Y1,r)],lambda f:'tube',n=28,axis='Y',at=(x,0,z),flip=True); lathe(E,[(Y1,r),(Y0+.12,r),(Y0+.12,0)],'inner',n=28,axis='Y',at=(x,0,z),flip=True)
            for y in(-4.5,-3.6,-2.7,-1.8,-.9,0,.82): lathe(E,[(y,ro),(y,ro+.022),(y+.055,ro+.022),(y+.055,ro)],'rib',n=28,axis='Y',at=(x,0,z),flip=True)
            lathe(E,[(Y1-.10,ro),(Y1-.10,ro+.028),(Y1+.012,ro+.028),(Y1+.012,r)],'orange',n=28,axis='Y',at=(x,0,z),flip=True); box(E,(x+(.33 if x>0 else -.33),-4.2,z+.18),(.10,.36,.12),'panel',.012)
    for y in(-4.1,-2.25,-.45):
        for zz in(1.485,2.265,3.055): box(E,(0,y,zz),(1.34 if zz<3 else .7,.13,.055),'dark',.01)
        [box(E,(s*.0,y,zz),(.06,.13,.70),'dark',.008) for s in(1,) for zz in(1.87,2.66)]
else:
    ZR=1.98
    for y in(-.15,-1.55,-2.95):
        box(E,(0,y,1.80),(.13,.30,.72),'olive',.016,taper=(1,.7)); box(E,(0,y,2.10),(1.56,.17,.10),'olive',.014)
        for s in(1,-1): box(E,(s*.17,y,1.96),(.05,.08,.34),'dark',.006,rot=('Y',s*48))
    for s in(1,-1):
        box(E,(s*.68,-1.75,2.035),(.15,4.7,.11),'panel',.012); box(E,(s*.68,-1.75,1.985),(.21,4.5,.022),'metal',.004)
        for y in(-3.4,-1.75,-.2): box(E,(s*.68,y,2.035),(.19,.20,.115),'orange',.01)
        for y in(-2.45,-1.05): box(E,(s*.68,y,1.955),(.17,.05,.045),'metal',.006)      # sway braces
        cyl(E,(s*.68,-3.9,2.12),(s*.68,-2.2,2.12),.03,'black',8)
    box(E,(0,-2.2,2.10),(.10,3.0,.09),'olive',.01); box(E,(0,-.75,2.22),(.30,.42,.15),'panel',.014)
box(T,(0,.20,1.36),(.95,.42,.32),'olive',.03); [box(T,(x,.42,1.36),(.26,.012,.18),'panel',.004) for x in(-.28,.28)]; box(T,(0,.20,1.53),(.5,.24,.03),'black',.004)
finish('launch_'+KIND,2048,H,samples=16,scale={'legs':.7},away={'ram':(20,0,2),'rod':(22,0,2)})
import json; json.dump(dict(PV=PV,CB=CB,RP=RP),open(H+'/launch.json','w'))
