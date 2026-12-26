# Flatbed trailer. Kingpin at y=0; hitch height 1.06 to match the truck.
import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); from kit import *
start(); T='Trailer'; F,R=.6,-5.0; AX=(-3.5,-4.42)
box(T,(0,(F+R)/2,1.165),(1.94,F-R,.07),lambda f:'deck' if f.normal.z>.9 else 'dark',.01)
for s in(1,-1):
    box(T,(s*.99,(F+R)/2,1.15),(.05,F-R+.04,.13),'orange',.01); box(T,(s*.34,(R-1.2)/2,1.0),(.10,-R-1.2,.26),'dark',.01); box(T,(s*.34,-.35,1.105),(.10,1.7,.05),'dark',.008)
    for y in(-1.0,-2.0,-3.0,-4.0): box(T,(s*1.02,y,1.10),(.03,.10,.06),'metal',.006)
    for y in(.2,-.8,-1.8,-2.8,-3.8,-4.7): box(T,(s*.99,y,1.225),(.045,.09,.03),'metal',.006)
    for a in AX:
        ring=lambda x,r:[(s*x,a+r*math.cos(t),.42+r*math.sin(t)) for t in [math.radians(22+136*i/8) for i in range(9)]]
        loft(T,[ring(.98,.52),ring(.62,.52)],'black',closed=False,flip=s<0); loft(T,[ring(.62,.49),ring(.98,.49),ring(.98,.52)],'dark',closed=False,flip=s<0)
    box(T,(s*.78,R-.02,1.0),(.30,.05,.12),'black',.01); box('LampR',(s*.82,R-.047,1.0),(.14,.012,.08),'red'); box(T,(s*.78,AX[1]-.60,.5),(.36,.02,.34),'dark',.004)
    box(T,(s*.55,-1.75,.89),(.16,.16,.46),'dark',.01); box('legs',(s*.55,-1.75,.37),(.09,.09,.62),'metal',.008); box('legs',(s*.55,-1.75,.065),(.26,.30,.05),'orange',.012); box(T,(s*.90,-2.5,.72),(.04,1.1,.30),'panel',.008)
for y in(.3,-.6,-1.75,-2.5,-3.2,-3.96,-4.85): box(T,(0,y,1.08),(1.9,.08,.09),'dark',.006)
box(T,(0,F-.02,1.42),(1.94,.05,.46),'panel',.012); [box(T,(x,F-.05,1.42),(.06,.05,.46),'dark',.006) for x in(-.9,-.3,.3,.9)]; box(T,(0,R-.02,.99),(1.7,.05,.16),'dark',.01); box(T,(0,-1.75,.86),(1.1,.05,.05),'dark',.006)
box(T,(0,0,1.075),(1.0,.9,.03),'metal',.005); cyl(T,(0,0,1.07),(0,0,.95),.045,'metal',14); cyl(T,(0,0,.985),(0,0,.95),.06,'metal',14)
for a in AX: cyl(T,(-.62,a,.42),(.62,a,.42),.06,'dark',10); [box(T,(s*.34,a,.68),(.09,.5,.40),'dark',.02) for s in(1,-1)]
finish('trailer',1024,H,samples=16)
