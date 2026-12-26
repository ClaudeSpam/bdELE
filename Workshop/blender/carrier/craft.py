# part file and ready-made craft. args: parts folder, craft folders...
import sys,os,re,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/../truck']; from dims import *; from rigs import *
HH=os.path.dirname(os.path.abspath(__file__)); out=sys.argv[1]; W=open(out+'/../Truck/Warhaul.cfg').read(); t=W[W.index('PART\n'):W.index('\nPART\n',W.index('PART\n')+5)]
t=re.sub(r'\t// ModuleELEHitch goes.*?(?=\tMODULE\n\t\{\n\t\tname = ModuleELETruck)','',t,flags=re.S); t=re.sub(r'\tnode_stack_.*\n','',t); p=Plan(1.1,10.5,1)
nd=''
for i in range(1,10):
    for sg,q in((-1,'L'),(1,'R')): y=p.ax[min(i,len(p.ax))-1]; nd+=f'\tnode_stack_wheel{i}{q} = {sg*.63}, {y:.4g}, 0.6, {sg}, 0, 0, 0\n'
for i in(1,2): x,y,z=p.tn[0]; nd+=f'\tnode_stack_tube{i} = {x}, {y:.4g}, {z:.4g}, 0, 1, 0, 1\n'; x,y,z=p.rn[0]; nd+=f'\tnode_stack_tubeRail{i} = {x}, {y:.4g}, {z:.4g}, 0, 0, 1, 0\n'
for k,v in dict(name='ELE_MissileCarrier',title='ELE Warhaul Missile Carrier',mass=f'{p.mass:.3g}',cost=33000,CoMOffset='0.0, -3.5, 0.0',tags='missile launcher carrier tel tube ballistic icbm scud cruise hypersonic strategic truck ground launch erector rover ele',
  description='A launcher truck for long-range ground-to-ground missiles. Right-click it in the hangar to set the tube diameter (0.6 to 3.6 m; two tubes stop at 1.5 m), the tube length (3 to 18 m), one or two tubes, and a hinged hatch or an explosive cap; the bed grows and shrinks with the tubes. Attach a missile by its tail to the node at the back of a tube, or press Fit tubes to missile. Fit wheels puts the wheels on. Fire with BDArmory: the jacks go down, the tubes go up, the cap opens and the missile leaves. A hatch closes again; an explosive cap comes with the next missile.').items(): t=re.sub(rf'\t{k} = .*',lambda _:f'\t{k} = {v}',t,count=1)
t=t.replace('Parts/Truck/TruckMil','Parts/Carrier/MissileCarrier').replace('\trescaleFactor = 1\n','\trescaleFactor = 1\n'+nd); t=re.sub(r'(name = ModuleELERollGuard\n)',r'\1\t\tmaxSideways = 3\n',t)
mod=lambda **k:'\tMODULE\n\t{\n'+''.join(f'\t\t{a} = {b}\n' for a,b in k.items())+'\t}\n'
i=t.index('\tRESOURCE\n'); t=t[:i]+'\t// the carrier goes first: it sizes the launcher before the turret looks at it\n'+mod(name='ModuleELECarrier',diameter=1.1,length=10.5,tubes=1,cap='hatch')+mod(name='ModuleTurret',turretID=0,pitchTransformName='pitchTransform',yawTransformName='yawTransform',minPitch=0,maxPitch=90,yawRange=0,yawSpeedDPS=0,pitchSpeedDPS=0)+mod(name='MissileTurret',finalTransformName='pitchTransform',turretID=0,railLength=10,firePauseTime=1.5,fireFOV=180,autoReturn=False,mouseControllable=False)+mod(name='ModuleELEErector',launchAngle=90,speed=9)+t[i:]
open(out+'/MissileCarrier.cfg','w',newline='\n').write('// ELE missile carrier: launcher truck with one or two tubes of any size.\n'+t.rstrip()+'\n')
# outline of each missile along its nose (part z): tail end, node, lateral centre (x,y); measured in the game
MS={'NKDRscud':None}
import json; MS=json.load(open(HH+'/missiles.json')) if os.path.exists(HH+'/missiles.json') else {}
Hc=1.22; WMP=(.30,-.45,-1.5)
def craft(title,D,L,T,cap,load,desc):
    p=Plan(D,L,T); c=(0,Hc,0); cab='ELE.MissileCarrier_4200000001'; w,l,a=wheels(cab,c,p.nodes,lambda n:'ELE.HeavyWheelSteer' if n[5] in '1234' else 'ELE.HeavyWheelDrive',4200000010); ms=[]
    for i,mn in enumerate(load):
        if not mn: continue
        q=MS[mn]; id=4200000040+i; nm=f'{mn}_{id}'; l.append(nm); x,y,z=p.tn[i]; at=(x-q['cx'],y-q['tail'],z+q['cy']); rot=(0,0,0,1)     # part z along the truck, part y up
        nd,own=('tube','bottom') if q['node'] is not None else ('tubeRail','top'); a.append((f'{nd}{i+1}',nm)); ms.append(block(id,mn,add(c,R(at)),rot,att=[(q['own'],cab)]))
    wm=f'{WM}_4200000060'; l.append(wm); ms.append(srf(block(4200000060,WM,add(c,R((.44,.62,-1.86))),(-S,0,0,S)),cab))
    b=block(4200000001,'ELE.MissileCarrier',c,CAB,l,a).rstrip()[:-1]+f'\tMODULE\n\t{{\n\t\tname = ModuleELECarrier\n\t\tisEnabled = True\n\t\tdiameter = {D}\n\t\tlength = {L}\n\t\ttubes = {T}\n\t\tcap = {cap}\n\t}}\n}}\n'
    return f'ship = {title}\nversion = 1.12.5\ndescription = {desc}\ntype = SPH\nsize = {p.W:.1f},4,{2.3-p.YE:.1f}\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Rover\n'+b+''.join(w+ms)
DO='Right-click the truck for tube size, one or two tubes and hatch or explosive cap. Drive with WASD (rover controls), B is the brake. Fire with BDArmory.'
CR=[('ELE Missile Carrier empty',1.1,10.5,1,'hatch',[],)]
if MS: CR+=eval(open(HH+'/crafts.txt').read())
for d in sys.argv[2:]:
    for q in CR: open(f'{d}/{q[0]}.craft','w',newline='\n').write(craft(*q,DO))
