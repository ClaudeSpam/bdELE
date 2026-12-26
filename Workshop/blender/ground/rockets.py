import os; exec(open(os.path.dirname(os.path.abspath(__file__))+'/common.py').read())
# rocket artillery on the existing Warhaul truck: turntable, two pods of six 240 mm rockets, legs down
with bpy.data.libraries.load(H+'/../truck/mil.blend') as(s,d): d.objects=['Cab','LampF','LampR','wheel']
O={o.name:o for o in d.objects}; ids={}
import numpy as np; nm=[str(q) for q in np.load(H+'/../truck/mil_maps.npz')['ids']]
CM=dict(paint='body',olive2='plate',dark='low',black='dark',metal='metal',glass='glass',light='light',orange='mark',red='mark',rubber='tyre',chrome='metal',wood='wood')
def grey(o):
    for i,m in enumerate(o.data.materials): o.data.materials[i]=mat(CM.get(m.name.split('.')[0],'low'))
for o in O.values(): grey(o)
for n in('Cab','LampF','LampR'): sc.collection.objects.link(O[n]); O[n].location=(0,0,0); O[n]['g']='Hull' if n=='Cab' else n
if BAKE: sc.collection.objects.link(O['wheel']); O['wheel'].location=(0,0,0); O['wheel']['g']='road'
for y in(1.50,.30,-1.25,-2.30):
    for s in(() if BAKE else(1,-1)): w=O['wheel'].copy(); sc.collection.objects.link(w); w.location=(s*.80,y,.50); w.rotation_euler=(0,0,0 if s>0 else math.pi)
# bed, longer than the frame, with lockers and legs
Y0,Y1=-3.35,-.42; box((0,(Y0+Y1)/2,1.10),(1.90,Y1-Y0,.12),'body',.02); both(lambda s:box((s*.86,(Y0+Y1)/2,1.03),(.20,Y1-Y0-.1,.14),'low',.02)); box((0,-3.1,.90),(.86,.5,.24),'low',.02)
def leg(s):
    for y in(-3.20,-.72): at('Hull'); box((s*.86,y,.96),(.34,.20,.20),'low',.02); cyl((s*1.10,y,1.16),(s*1.10,y,.42),.085,'plate',18,bev=.01); at('legs'); cyl((s*1.10,y,.62),(s*1.10,y,.07),.055,'metal',16); cyl((s*1.10,y,.0),(s*1.10,y,.07),.20,'low',24,.13)
    at('Hull'); box((s*.90,-1.78,.92),(.12,.62,.32),'plate',.02) ; lamp(s*.70,-3.38,1.02,True)
both(leg)
C=V((0,-2.35,1.16)); cyl(C,C+V((0,0,.12)),.66,'low',48,bev=.01); az=0 if BAKE else math.radians(24); el=0 if BAKE else math.radians(42)
TR=Matrix.Translation(C)@Matrix.Rotation(az,4,'Z'); EL=TR@Matrix.Translation((0,-.55,.78))@Matrix.Rotation(el,4,'X')
def on(M,o): bpy.context.view_layer.update(); o.matrix_world=M@o.matrix_world; return o
at('turn'); on(TR,box((0,0,.20),(1.30,1.35,.16),'body',.03)); [on(TR,prism([(-.85,.24),(-.10,.24),(-.38,.92),(-.70,.92)],'x',s*.60-.05,s*.60+.05,'cheek','plate',.02)) for s in(1,-1)]; on(TR,cyl((-.68,-.55,.78),(.68,-.55,.78),.085,'metal',20)); on(TR,box((.0,-.20,.42),(.7,.5,.30),'low',.04))
NS=[]; at('pods'); L0,L1=-.75,2.45; on(EL,box((0,.62,.09),(1.50,2.1,.12),'low',.02)); 
for s in(1,-1):
    px=s*.53; q=on(EL,box((px,(L0+L1)/2,.57),(.98,L1-L0,.78),'body',.025))
    [on(EL,box((px,y,.57),(1.02,.07,.82),'plate',.015)) for y in(L0+.12,.30,1.45,L1-.10)]
    for i in(-1,0,1):
        for j in(0,1):
            x=px+i*.305; z=.385+j*.37; on(EL,cyl((x,L1-.01,z),(x,L1+.05,z),.150,'low',28)); on(EL,cyl((x,L1+.045,z),(x,L1+.055,z),.128,'dark',28)); at(f'nose{len(NS)}'); NS.append((x,L1,z)); on(EL,cyl((x,L1-.03,z),(x,L1+.13,z),.105,'mark',24,.012)); at('pods'); on(EL,cyl((x,L0+.01,z),(x,L0-.05,z),.150,'low',28)); on(EL,cyl((x,L0-.045,z),(x,L0-.055,z),.128,'dark',28))
    [on(EL,cyl((px-.34*1,y,.99),(px+.34,y,.99),.022,'metal',10)) for y in(.0,1.7)]
    a=TR@V((s*.44,-.10,.25)); b=EL@V((s*.44,1.35,.02)); d_=(b-a).normalized(); BAKE or (cyl(a,a+d_*1.0,.075,'low',18),cyl(a+d_*.9,b,.048,'metal',16))
if BAKE: at('ram'); cyl((0,0,0),(0,1.0,0),.075,'low',18); at('rod'); cyl((0,-.02,0),(0,.95,0),.048,'metal',16); at('Hull')
if BAKE:
    at('rocket'); cyl((0,-1.30,0),(0,.95,0),.105,'body',24); cyl((0,.95,0),(0,1.40,0),.105,'mark',24,.012); cyl((0,-1.36,0),(0,-1.30,0),.075,'dark',20,.10); [box((.155*math.cos(a),-1.16,.155*math.sin(a)),(.12,.26,.012),'low',.002,(0,-math.degrees(a),0)) for a in[math.pi/4+math.pi/2*k for k in range(4)]]; at('Hull')
kerbal(2.0,1.2); kerbal(2.1,-2.6)
print('width',2.4); done('rockets',[((7.4,7.6,3.4),(0,-.5,1.75),42),((-6.2,-8.6,3.8),(0,-1.0,1.7),42),((12,-.6,2.0),(0,-.6,1.8),42)],'5.5 x 2.4 x 3.0 m')
