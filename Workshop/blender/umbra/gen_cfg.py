"""Part, interior and patch configs of the Umbra."""
import json,os,sys,re; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H); from shape import *
G='D:/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics'; OR=json.load(open(H+'/origins.json')); STK='D:/KSP_Dev/KSP_Stock/GameData/Squad/Parts'
F_=open(H+'/../fighter/gen_cfg.py').read(); A=open(H+'/../airlifter/gen_cfg.py').read(); exec(A[A.index('def ind('):A.index('INFO=[]')]); exec(A[A.index('def block('):A.index('fx=block')])
INFO={}; TAGS='ele bomber stealth umbra flying wing strategic jet'
p_=F_[F_.index('def part('):F_.index('SA=lambda')].replace('Parts/Fighter','Parts/Umbra').replace('ELE.FtrNose,ELE.FtrBody,ELE.FtrTail','ELE.UmbBody'); exec(p_)
SA=lambda o,d:(('node_attach',f3((*o,*d))+', 1'),); st=lambda n,p,d,z=2:('node_stack_'+n,f3((*p,*d))+f', {z}'); out=[]; o=ORG
# lift: whole planform; the wings' share acts at the elevons, the body's share is moved forward so the total stays where it belongs
N=400; S=lambda a,b:[(a+(b-a)*(i+.5)/N) for i in range(N)]
def area(a,b): h=(b-a)/N; A_=sum((le(x)-te(x))*h for x in S(a,b)); return A_,sum((le(x)-te(x))*h*(le(x)-.30*(le(x)-te(x))) for x in S(a,b))/A_
Ab,yb=area(0,XJ); Ab*=2; Aw,yw=area(XJ,TIPX); At=Ab+2*Aw; YL=-.75; YW=-3.0; YB=(At*YL-2*Aw*YW)/Ab; COM=YL+.30
eng=open(STK+'/Engine/jetEngines/jetEngineBasic.cfg',encoding='utf-8-sig').read().replace('\r',''); fx=block(eng,'EFFECTS'); me=block(eng,'MODULE',eng.rindex('MODULE',0,eng.index('name = ModuleEnginesFX'))); me=re.sub(r'maxThrust = \d+','maxThrust = 230',me).replace('exhaustDamage = True','exhaustDamage = False')
AI=mod('ModuleResourceIntake',node('machCurve',key='0 1 0 0').replace('}','\tkey = 1.5 0.95 0 0\n\tkey = 2.5 0.79 0 0\n}'),resourceName='IntakeAir',checkForOxygen='true',area=.045,intakeSpeed=15,intakeTransformName='Intake')
rails=[(s*x,y) for y in RYS for x in(-RX[1],-RX[0],RX[0],RX[1]) for s in(1,)]
body_y=COM-.0
out.append(part('ELE_UmbBody','ELE Umbra Bomber Body','Middle of the Umbra stealth bomber: one pilot, buried engines breathing over the back, fuel for long trips and two weapons bays with four mounts each. BDArmory opens the doors by itself before a drop.','Pods',13.6,145000,
 AI,mod('ModuleAnimateGeneric',animationName='BayDoors',startEventGUIName='Open bays',endEventGUIName='Close bays',actionGUIName='Toggle weapons bays',defaultActionGroup='Custom01',layer=1,allowDeployLimit='false'),
 mod('ModuleCargoBay',DeployModuleIndex=1,closedPosition=0,lookupRadius=2.6,lookupCenter=f3((0,(BY0+BY1)/2-o[1],-(-.10-o[2])))),
 node('INTERNAL',name='ELE_UmbIVA'),mod('ModuleCommand',minimumCrew=1),mod('ModuleSAS',SASServiceLevel=3),mod('ModuleReactionWheel',node('RESOURCE',name='ElectricCharge',rate=1.2),PitchTorque=60,YawTorque=90,RollTorque=60),
 mod('ModuleDataTransmitter',antennaType='INTERNAL',packetInterval=1,packetSize=2,packetResourceCost=12,requiredResource='ElectricCharge',antennaPower=50000,optimumRange=25000,packetFloor='.1',packetCeiling=5),
 mod('ModuleELEBay'),mod('ModuleLiftingSurface',useInternalDragModel=False,deflectionLiftCoeff=round(Ab/3.52,2),dragAtMaxAoA=.3,dragAtMinAoA=.0),fx,me,mod('ModuleAlternator',node('RESOURCE',name='ElectricCharge',rate=9)),
 res('ElectricCharge',1200),res('IntakeAir',8),res('LiquidFuel',2600),
 nodes=[st(f'mount{i+1}',(x,y-o[1],-(BZ-.155-o[2])),(0,0,1),0) for i,(x,y) in enumerate(rails)],tags='cockpit crew command engine weapons bay intake fuel',CrewCapacity=1,vesselType='Plane',bulk='srf',com=(0,round(-.20-o[1],3),round(o[2]-.05,3)),CoLOffset=f3((0,YB-o[1],o[2])),CoPOffset=f3((0,YL-.4-o[1],o[2]))))
def ctl(L,frac,tr,rng,**k): return mod('ModuleControlSurface',useInternalDragModel=True,dragCoeff=.6,deflectionLiftCoeff=round(L,3),ctrlSurfaceRange=rng,ctrlSurfaceArea=frac,actuatorSpeed=50,transformName=tr,**k)
air=lambda tr:mod('ModuleAeroSurface',useInternalDragModel=True,dragCoeff=.6,deflectionLiftCoeff=.30,ctrlSurfaceRange=62,ctrlRangeFactor=.2,ctrlSurfaceArea=1,actuatorSpeed=40,transformName=tr,defaultActionGroup='Brakes',liftingSurfaceCurve='SpeedBrake',ignorePitch='true',ignoreRoll='true',ignoreYaw='false',uncasedTemp=1200,casedTemp=2400)
w=OR['wing']; L=Aw/3.52
out.append(part('ELE_UmbWing','ELE Umbra Wing','Outer wing of the Umbra with fuel, two elevons and a split rudder at the tip that opens like a clam: one side turns the aircraft, both together are the air brake.','Aero',2.3,38000,
 ctl(L*.62,.30,'Elevon',18,ignorePitch=False,ignoreYaw=True,ignoreRoll=False),ctl(L*.38,.35,'Aileron',18,ignorePitch=False,ignoreYaw=True,ignoreRoll=False),air('RudU'),air('RudL'),
 mod('ModuleLiftingSurface',useInternalDragModel=False,deflectionLiftCoeff=1.6,transformDir='X',transformSign=1,dragAtMaxAoA=0,dragAtMinAoA=0),res('LiquidFuel',700),
 nodes=SA((0,0,0),(-1,0,0)),drag='none',tags='wing elevon rudder fuel',bulk='srf',handed=True,com=(3.0,round(-1.05-w[1],3),0),CoLOffset=f3((3.2,YW-w[1],0)),CoPOffset=f3((3.2,YW-w[1],0))))
gfx=block(open(STK+'/Wheel/LandingGear/GearLarge.cfg',encoding='utf-8-sig').read().replace('\r',''),'EFFECTS')
exec(F_[F_.index('def gear('):F_.index('up=lambda')])
u_=lambda a,p:lo(p[0],p[1])-GZ
out+=[gear('ELE_UmbGearR','ELE Umbra Main Gear, Right','Twin wheels that fold forward into the right side of the body.',.42,MR,420,34,False,u_(MW,MP),MP[0]-MW[0]),gear('ELE_UmbGearL','ELE Umbra Main Gear, Left','Twin wheels that fold forward into the left side of the body.',.42,MR,420,34,False,u_(MW,MP),MW[0]-MP[0]),gear('ELE_UmbGearN','ELE Umbra Nose Gear','Steerable twin nosewheel with a taxi light.',.28,NR,260,0,True,u_(NW,NP),0)]
os.makedirs(G+'/Parts/Umbra',exist_ok=True); open(G+'/Parts/Umbra/Umbra.cfg','w',newline='\n').write('// ELE Umbra: stealth flying-wing bomber. Written by blender/umbra/gen_cfg.py.\n'+'\n'.join(out))
iva=open(G+'/Spaces/Fighter/fighter_internal.cfg').read().replace('ELE_FtrIVA','ELE_UmbIVA'); os.makedirs(G+'/Spaces/Umbra',exist_ok=True); open(G+'/Spaces/Umbra/umbra_internal.cfg','w',newline='\n').write(iva)
pt=open(G+'/Patches/ELE_Fighter.cfg').read().replace('ELE_FtrNose','ELE_UmbBody').replace('ELE Kestrel fighter','ELE Umbra bomber').replace('copied into the nose','copied into the body'); open(G+'/Patches/ELE_Umbra.cfg','w',newline='\n').write(pt)
json.dump(dict(info=INFO,Ab=Ab,Aw=Aw,YL=YL,YB=YB,YW=YW,COM=COM),open(H+'/info.json','w')); print(f'body {Ab:.0f} m2, wing {Aw:.1f} m2, lift centre {YL:.2f}, body share {YB:.2f}, wanted balance {COM:.2f}')
