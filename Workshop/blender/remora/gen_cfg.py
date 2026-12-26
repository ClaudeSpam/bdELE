"""Part, interior and patch configs of the Remora."""
import json,os,sys,re; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H); from shape import *
G='D:/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics'; OR=json.load(open(H+'/origins.json')); STK='D:/KSP_Dev/KSP_Stock/GameData/Squad/Parts'
F_=open(H+'/../fighter/gen_cfg.py').read(); A=open(H+'/../airlifter/gen_cfg.py').read(); exec(A[A.index('def ind('):A.index('INFO=[]')]); exec(A[A.index('def block('):A.index('fx=block')])
INFO={}; TAGS='ele drone wingman uncrewed remora jet ai'
p_=F_[F_.index('def part('):F_.index('SA=lambda')].replace('Parts/Fighter','Parts/Remora').replace('ELE.FtrNose,ELE.FtrBody,ELE.FtrTail','ELE.RemBody'); exec(p_)
SA=lambda o,d:(('node_attach',f3((*o,*d))+', 1'),); st=lambda n,p,d,z=2:('node_stack_'+n,f3((*p,*d))+f', {z}'); out=[]; o=ORG
# lift: whole planform; the wings' share acts at the elevons, the body's share is moved forward so the total stays where it belongs
Aw,Ab=3.4,8.0; At=Ab+2*Aw; LK=1.35; YL=-.56; YW=-1.75; YB=(At*YL-2*Aw*YW)/Ab; COM=-.30; rails=[(x,RY) for x in RX]
eng=open(STK+'/Engine/jetEngines/jetEngineBasic.cfg',encoding='utf-8-sig').read().replace('\r',''); fx=block(eng,'EFFECTS'); me=block(eng,'MODULE',eng.rindex('MODULE',0,eng.index('name = ModuleEnginesFX'))); me=re.sub(r'maxThrust = \d+','maxThrust = 58',me).replace('exhaustDamage = True','exhaustDamage = False')
AI=mod('ModuleResourceIntake',node('machCurve',key='0 1 0 0').replace('}','\tkey = 1.5 0.95 0 0\n\tkey = 2.5 0.79 0 0\n}'),resourceName='IntakeAir',checkForOxygen='true',area=.012,intakeSpeed=15,intakeTransformName='Intake')
def ctl(L,frac,tr,rng,**k): return mod('ModuleControlSurface',useInternalDragModel=True,dragCoeff=.6,deflectionLiftCoeff=round(L,3),ctrlSurfaceRange=rng,ctrlSurfaceArea=frac,actuatorSpeed=50,transformName=tr,**k)
air=lambda tr:mod('ModuleAeroSurface',useInternalDragModel=True,dragCoeff=.6,deflectionLiftCoeff=.30,ctrlSurfaceRange=62,ctrlRangeFactor=.2,ctrlSurfaceArea=1,actuatorSpeed=40,transformName=tr,defaultActionGroup='Brakes',liftingSurfaceCurve='SpeedBrake',ignorePitch='true',ignoreRoll='true',ignoreYaw='false',uncasedTemp=1200,casedTemp=2400)
out.append(part('ELE_RemBody','ELE Remora Drone Body','Uncrewed wingman that flies beside your jet: it takes off after you, holds formation, sorts out who fights whom, shields you when you are chased and goes home by itself. One jet engine, a radar nose, a camera ball and a bay with two mounts.','Pods',1.95,42000,
 AI,mod('ModuleAnimateGeneric',animationName='BayDoors',startEventGUIName='Open bay',endEventGUIName='Close bay',actionGUIName='Toggle weapons bay',defaultActionGroup='Custom01',layer=1,allowDeployLimit='false'),
 mod('ModuleCargoBay',DeployModuleIndex=1,closedPosition=0,lookupRadius=1.75,lookupCenter=f3((0,.1-o[1],-(-.10-o[2])))),
 mod('ModuleCommand',node('RESOURCE',name='ElectricCharge',rate=.02),minimumCrew=0),mod('ModuleSAS',SASServiceLevel=3),mod('ModuleReactionWheel',node('RESOURCE',name='ElectricCharge',rate=.4),PitchTorque=9,YawTorque=14,RollTorque=6),
 mod('ModuleDataTransmitter',antennaType='INTERNAL',packetInterval=1,packetSize=2,packetResourceCost=12,requiredResource='ElectricCharge',antennaPower=50000,optimumRange=25000,packetFloor='.1',packetCeiling=5),
 mod('ModuleELEBay'),mod('ModuleELEWingman'),mod('ModuleLiftingSurface',useInternalDragModel=False,deflectionLiftCoeff=round(Ab*LK/3.52,2),dragAtMaxAoA=.3,dragAtMinAoA=.0),
 fx,me,mod('ModuleAlternator',node('RESOURCE',name='ElectricCharge',rate=4)),
 res('ElectricCharge',300),res('IntakeAir',2),res('LiquidFuel',260),
 nodes=[st(f'mount{i+1}',(x,y-o[1],-(BZ-.075-o[2])),(0,0,1),0) for i,(x,y) in enumerate(rails)],tags='drone probe wingman ai command engine weapons bay intake fuel',CrewCapacity=0,vesselType='Plane',bulk='srf',com=(0,round(-.05-o[1],3),0),CoLOffset=f3((0,YB-o[1],0)),CoPOffset=f3((0,YL-.5-o[1],0))))
w=OR['wing']; L=Aw*LK/3.52
out.append(part('ELE_RemWing','ELE Remora Wing','Wing of the Remora drone with fuel and an elevon.','Aero',.30,6000,
 ctl(L,.34,'Elevon',20,ignorePitch=True,ignoreYaw=True,ignoreRoll=False),res('LiquidFuel',50),
 nodes=SA((0,0,0),(-1,0,0)),drag='none',tags='wing elevon fuel',bulk='srf',handed=True,com=(1.0,round(-.55-w[1],3),0),CoLOffset=f3((1.05,YW-w[1],0)),CoPOffset=f3((1.05,YW-w[1],0))))
out.append(part('ELE_RemTail','ELE Remora Tail Fin','Moving half of the Remora drone tail: turns and pitches it.','Aero',.04,1500,ctl(.55,.75,'TailR',18,ignorePitch=False,ignoreYaw=False,ignoreRoll=True),nodes=SA((0,0,0),(-1,0,0)),drag='none',tags='tail fin rudder',bulk='srf',handed=True,CoLOffset=f3((0,-.12,0)),CoPOffset=f3((0,-.12,0))))
gfx=block(open(STK+'/Wheel/LandingGear/GearLarge.cfg',encoding='utf-8-sig').read().replace('\r',''),'EFFECTS')
exec(F_[F_.index('def gear('):F_.index('up=lambda')])
gfx=block(open(STK+'/Wheel/LandingGear/GearSmall.cfg',encoding='utf-8-sig').read().replace('\r',''),'EFFECTS') if os.path.exists(STK+'/Wheel/LandingGear/GearSmall.cfg') else gfx
u_=lambda a,p:lo(p[0],p[1])-GZ
out+=[gear('ELE_RemGearR','ELE Remora Main Gear, Right','Folds forward into the right side of the body.',.05,MR,60,4.5,False,u_(MW,MP),MP[0]-MW[0]),gear('ELE_RemGearL','ELE Remora Main Gear, Left','Folds forward into the left side of the body.',.05,MR,60,4.5,False,u_(MW,MP),MW[0]-MP[0]),gear('ELE_RemGearN','ELE Remora Nose Gear','Steerable nosewheel with a taxi light.',.04,NR,36,0,True,u_(NW,NP),0)]
os.makedirs(G+'/Parts/Remora',exist_ok=True); open(G+'/Parts/Remora/Remora.cfg','w',newline='\n').write('// ELE Remora: uncrewed wingman. Written by blender/remora/gen_cfg.py.\n'+'\n'.join(out))
pt=open(G+'/Patches/ELE_Fighter.cfg').read().split('@PART[ELE_FtrNose]:HAS')[0].replace('ELE_FtrNose','ELE_RemBody').replace('ELE Kestrel fighter','ELE Remora drone').replace('copied into the nose','copied into the body'); open(G+'/Patches/ELE_Remora.cfg','w',newline='\n').write(pt)
json.dump(dict(info=INFO,Ab=Ab,Aw=Aw,YL=YL,YB=YB,YW=YW,COM=COM),open(H+'/info.json','w')); print(f'body lift at {YB:.2f}, lift centre {YL:.2f}, wanted balance {COM:.2f}')
