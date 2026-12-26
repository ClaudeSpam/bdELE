"""Config of the one-piece Shard: every module of the plane sits on one part."""
import json,os,sys,re,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H); import shape as S_; from shape import *
G='D:/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics'; OR=json.load(open(H+'/origins.json')); STK='D:/KSP_Dev/KSP_Stock/GameData/Squad/Parts'; _N,_Q=NR,NW
F_=open(H+'/../fighter/gen_cfg.py').read(); A_g=open(H+'/../airlifter/gen_cfg.py').read(); exec(A_g[A_g.index('def ind('):A_g.index('INFO=[]')]); exec(A_g[A_g.index('def block('):A_g.index('fx=block')])
INFO={}; TAGS='ele stealth fighter strike shard faceted nighthawk jet'; exec(F_[F_.index('def part('):F_.index('SA=lambda')].replace('Parts/Fighter','Parts/ShardJet').replace('ELE.FtrNose,ELE.FtrBody,ELE.FtrTail','ELE.ShardBody'))
SA=lambda o,d:(('node_attach',f3((*o,*d))+', 1'),); st=lambda n,p,d,z=2:('node_stack_'+n,f3((*p,*d))+f', {z}'); out=[]; o=ORG; le=S_.le; te=S_.te
N_=500
import numpy as np; _P=[(x,2.72+(x-.66)/.47*.345) for x in(.72,.8,.9,1.0,1.1,1.13)]; _P+=[(x,y+.06) for x,y in _P]; SKIN=[float(v) for v in np.linalg.lstsq(np.array([[1,-x,y] for x,y in _P]),np.array([top(x,y) for x,y in _P]),rcond=None)[0]]; print('skin plane',SKIN,'off by',max(abs(SKIN[0]-SKIN[1]*x+SKIN[2]*y-top(x,y)) for x,y in _P))
def area(a,b): h=(b-a)/N_; X=[a+h*(i+.5) for i in range(N_)]; A=sum((le(x)-te(x))*h for x in X); return A,sum((le(x)-te(x))*h*(le(x)-.30*(le(x)-te(x))) for x in X)/A
Ab,yb=area(0,XJ); Ab*=2; Aw,yw=area(XJ,4.39); At=Ab+2*Aw; YL=(Ab*yb+2*Aw*yw)/At; YW=-2.9; YB=(At*YL-2*Aw*YW)/Ab; COM=YL+.32
eng=open(STK+'/Engine/jetEngines/jetEngineBasic.cfg',encoding='utf-8-sig').read().replace('\r',''); fx=block(eng,'EFFECTS'); me=block(eng,'MODULE',eng.rindex('MODULE',0,eng.index('name = ModuleEnginesFX'))); me=re.sub(r'maxThrust = \d+','maxThrust = 150',me).replace('exhaustDamage = True','exhaustDamage = False'); me=re.sub(r'engineAccelerationSpeed = [\d.]+','engineAccelerationSpeed = 0.6',re.sub(r'engineDecelerationSpeed = [\d.]+','engineDecelerationSpeed = 0.8',me))
AI=mod('ModuleResourceIntake',node('machCurve',key='0 1 0 0').replace('}','\tkey = 1.5 0.95 0 0\n\tkey = 2.5 0.79 0 0\n}'),resourceName='IntakeAir',checkForOxygen='true',area=.032,intakeSpeed=15,intakeTransformName='Intake')
an=lambda c,a,b,t,**k:mod('ModuleAnimateGeneric',animationName=c,startEventGUIName=a,endEventGUIName=b,actionGUIName=t,allowDeployLimit='false',**k)
pilot=mod('BDModulePilotAI',steerMult=9,steerKiAdjust=.3,steerDamping=5,defaultAltitude=2500,minAltitude=500,maxSpeed=320,takeOffSpeed=75,minSpeed=95,strafingSpeed=150,idleSpeed=200,cornerSpeed=165,maxSteer=1,lowSpeedSwitch=120,maxSteerAtMaxSpeed=.7,maxBank=180,maxAllowedGForce=8,maxAllowedAoA=22,postStallAoA=22,ImmelmannTurnAngle=30,controlSurfaceDeploymentTime=2,vesselCollisionAvoidanceLookAheadPeriod=3,extendDistanceAirToAir=2000,turnRadiusTwiddleFactorMin=2,turnRadiusTwiddleFactorMax=3,allowRamming=False,allowRammingGroundTargets=False,canExtend=True,evasionThreshold=60)

gfx=block(open(STK+'/Wheel/LandingGear/GearLarge.cfg',encoding='utf-8-sig').read().replace('\r',''),'EFFECTS')
inner=lambda b:b[b.index('{')+1:b.rindex('}')]
EFX='EFFECTS\n{'+inner(fx).rstrip()+'\n'+inner(gfx).strip('\n')+'\n}\n'
def flap(L,frac,tr,rng,at,tilt=0,**k): return mod('ModuleELEFlap',useInternalDragModel=True,dragCoeff=.6,deflectionLiftCoeff=round(L,3),ctrlSurfaceRange=rng,ctrlSurfaceArea=frac,actuatorSpeed=60,transformName=tr,seat='seat'+tr,at=f3(at),tilt=tilt,**k)
def wheel(g,rad,load,brake,steer):
    I='@@'+g; b=[mod('ModuleWheelBase',wheelColliderTransformName='WheelCollider'+g,wheelTransformName='WheelPivot'+g,wheelType='FREE',useNewFrictionModel='true',FitWheelColliderToMesh=False,radius=rad,center='0,0,0',mass=.05,groundHeightOffset=0,TooltipTitle='Landing gear',TooltipPrimaryField='Retractable'),
     mod('ModuleWheelSuspension',baseModuleIndex=I,suspensionTransformName='suspensionPivot'+g,maximumLoad=load,suspensionDistance=.20,targetPosition=.4,springRatio=20,damperRatio=6.0,useDistributedMass='true')]
    if brake: b.append(mod('ModuleWheelBrakes',baseModuleIndex=I,maxBrakeTorque=brake,brakeResponse=2))
    if steer: b.append(mod('ModuleWheelSteering',node('steeringCurve',key='0 35').replace('}','\tkey = 10 16\n\tkey = 30 4\n\tkey = 80 0.8\n}'),node('steeringMaxAngleCurve',key='0 1').replace('}','\tkey = 10 0.5\n\tkey = 30 0.12\n\tkey = 80 0.03\n}'),baseModuleIndex=I,caliperTransformName='SteeringPivot'+g,autoSteeringAdjust='true',steeringResponse=1.5,steeringRange=35))
    b+=[mod('ModuleWheelDeployment',shieldedCanDeploy=True,baseModuleIndex=I,animationTrfName='gearAnim'+g,animationStateName='GearMove'+g,deployedPosition=1,deployTargetTransformName='deployTgt'+g,TsubSys=1.0,useStandInCollider=False,fxDeploy='deploy',fxRetract='retract',fxDeployed='deployed',fxRetracted='retracted'),
     mod('ModuleWheelDamage',baseModuleIndex=I,stressTolerance=150000,impactTolerance=60000,deflectionMagnitude=10,deflectionSharpness=2,slipMagnitude=60,slipSharpness=2,explodeMultiplier=1,damagedTransformName='none',undamagedTransformName='none')]
    return b
FO_=fin(0,.42); fat=lambda q:(q*(FO_[0]+.7),FO_[1]-.6-o[1],-(FO_[2]+.63-o[2])); wat=lambda x,q:(q*x,YW-o[1],-((S_.top(x,-2.2)+S_.bot(x,-2.2))/2-o[2])); Lw=Aw/3.52; Af=(1.15+.80)/2*1.8
SURF=[flap(Lw*a_,.36,g+sd,22,wat(x,q),ignorePitch=False,ignoreYaw=True,ignoreRoll=False) for q,sd in((1,'R'),(-1,'L')) for g,a_,x in(('Elevon',.55,2.75),('Aileron',.45,3.60))]+[flap(Af/3.52,.62,'Blade'+sd,20,fat(q),90-CANT,ignorePitch=False,ignoreYaw=False,ignoreRoll=True) for q,sd in((1,'R'),(-1,'L'))]
CMY=1.10; MASS=round(5.2+.76+.28+.05+.44,2)
txt=part('ELE_ShardJet','ELE Shard','The whole Shard in one part: faceted stealth jet with one seat, wings, fins, landing gear, two buried engines and fuel. Built in: weapons manager, AI pilot, AESA radar under the nose lid, targeting camera and infrared search in the chin window, warning receiver, jammer, flares, tanker port, and two weapons bays with rails that slide out. Set the length and reach of the rails in the right-click menu; loader trucks fill them again. Canopy and steps open by themselves when the pilot climbs out on the ground. Fuel trucks plug in under the flap below the right side.','Pods',MASS,98000+30000,
 AI,an('BayDoors','Open bays','Close bays','Toggle weapons bays',defaultActionGroup='Custom01',layer=1),mod('ModuleCargoBay',DeployModuleIndex=1,closedPosition=0,lookupRadius=2.1,lookupCenter=f3((0,.83-o[1],.18))),
 an('Canopy','Open canopy','Close canopy','Toggle canopy',defaultActionGroup='Custom02',layer=2),an('Steps','Ladder down','Ladder up','Toggle ladder',defaultActionGroup='Custom02',layer=3),an('FuelDoor','Open fuel flap','Close fuel flap','Toggle fuel flap',layer=4),an('NoseLid','Open radar lid','Close radar lid','Toggle radar lid',layer=5),an('PortDoor','Open tanker port','Close tanker port','Toggle tanker port',allowManualControl='true',layer=6),
 mod('ModuleELEBoarding',seat=f3(SEAT),origin=f3(ORG),mastFoot=f3((-1.40,3.065,GND)),mastTop=f3((-1.23,3.065,-.12)),edge=f3((-1.30,3.065,top(1.30,3.065))),sill=f3((-.66,2.72,top(.66,2.72))),railUp=f3((0,-.075,1)),skin=f3(SKIN)),
 node('INTERNAL',name='ELE_ShardIVA'),mod('ModuleCommand',minimumCrew=1),mod('ModuleSAS',SASServiceLevel=3),mod('ModuleReactionWheel',node('RESOURCE',name='ElectricCharge',rate=.7),PitchTorque=22,YawTorque=22,RollTorque=14),
 mod('ModuleDataTransmitter',antennaType='INTERNAL',packetInterval=1,packetSize=2,packetResourceCost=12,requiredResource='ElectricCharge',antennaPower=50000,optimumRange=25000,packetFloor='.1',packetCeiling=5),
 mod('ModuleELEBay'),mod('ModuleELERails',deployAnimName='RailsOut',deployTransformName='railCarrier',rotationDelay=.1,nodes='mount',rails=4,baseLength=RLEN,down='0, 0, 1'),mod('ModuleELEAutoTrim'),mod('ModuleLiftingSurface',useInternalDragModel=False,deflectionLiftCoeff=round(Ab/3.52,2),dragAtMaxAoA=.3,dragAtMinAoA=.0),*SURF,EFX,me,mod('ModuleAlternator',node('RESOURCE',name='ElectricCharge',rate=8)),
 *wheel('MR',MR,170,20,False),*wheel('ML',MR,170,20,False),*wheel('N',_N,120,0,True),mod('ModuleELELamps'),
 mod('MissileFire'),mod('RadarWarningReceiver',omniDetection='true',fieldOfView=360),mod('ModuleWingCommander'),pilot,mod('ModuleTargetingCamera',cameraTransformName='camTransform',eyeHolderTransformName='eyeHolderTransform',zoomFOVs='40,15.6,7.96,4,2,1.001,0.751,0.3756',gimbalLimit=130,rollCameraModel='false',traverseRate=180),
 mod('ModuleECMJammer',alwaysOn='false',resourceDrain=5,resourceName='ElectricCharge',jammerStrength=700,lockBreaker='true',lockBreakerStrength=500,rcsReduction='false',rcsReductionFactor=0,cooldownInterval=-1),
 mod('CMDropper',countermeasureType='flare',ejectTransformName='cmTransform',ejectVelocity=40),mod('CMDropper',countermeasureType='chaff',ejectTransformName='cmTransform',ejectVelocity=5),
 mod('FuelProbe',fuelType='LiquidFuel',DrainSpeed=70),mod('IsAARSpart',ShowLog='false',Broken='false'),mod('ModuleELEReceiver'),mod('HitpointTracker',maxHitPoints=3200,ArmorThickness=10,maxSupportedArmor=50),
 node('DRAG_CUBE',procedural=False,cube='Default, 11.32,0.5885,2.251, 11.32,0.5867,2.251, 5.476,0.2969,8.368, 5.476,0.3095,6.776, 30.28,0.9447,1.516, 30.28,0.8603,1.533, 0,-0.1045,-0.468, 4.32,10.21,1.936'),
 res('ElectricCharge',800),res('IntakeAir',6),res('LiquidFuel',720),res('CMFlare',60),res('CMChaff',60),
 nodes=[st(f'mount{i+1}',(x,y-o[1],-(RZ-o[2])),(0,0,1),0) for i,(x,y) in enumerate(RAIL)],tags='cockpit crew command engine weapons bay intake fuel ai manager radar gear wing camera one piece',CrewCapacity=1,vesselType='Plane',bulk='srf',com=(0,round(CMY-o[1],3),.02),CoLOffset=f3((0,YB-o[1],0)),CoPOffset=f3((0,YL-.5-o[1],0)))
# the wheels find their own base by its place in the list of modules
def number(t):
    n=-1; at={}; lines=t.split('\n')
    for i,l in enumerate(lines):
        if l=='\tMODULE': n+=1
        if l.strip().startswith('wheelColliderTransformName'): at[l.split('WheelCollider')[-1].strip()]=n
    for g,k in at.items(): t=t.replace('@@'+g+'\n',f'{k}\n')
    assert '@@' not in t; print('wheels at',at,'modules',n+1); return t
os.makedirs(G+'/Parts/ShardJet',exist_ok=True); open(G+'/Parts/ShardJet/ShardJet.cfg','w',newline='\n').write('// ELE Shard, the whole plane in one part. Written by blender/shard1/gen_cfg.py.\n'+number(txt))
open(G+'/Patches/ELE_ShardJet.cfg','w',newline='\n').write('''// ELE Shard in one part. The radar, the infrared search and the refuelling come from BDArmory and AARS, so the plane needs no extra parts.
@PART[ELE_ShardJet]:NEEDS[BDArmory]:FOR[BDArmoryAvionics]
{
	#@PART[bdRadome1]/MODULE[ModuleRadar] {}
	#@PART[bahaIRSTpod]/MODULE[ModuleIRST] {}
	@MODULE[ModuleRadar]
	{
		@radarName = Shard AESA
		!rotationTransformName = delete
		%multiLockFOV = 110
		%maxLocks = 6
		%canTrackWhileScan = true
		%resourceDrain = 1.6
	}
	@MODULE[ModuleIRST]
	{
		@IRSTName = Shard chin sensor
	}
}
@PART[ELE_ShardJet]:HAS[!MODULE[RasterPropMonitorComputer]]:NEEDS[RasterPropMonitor]:FOR[BDArmoryAvionics]
{
	MODULE
	{
		name = RasterPropMonitorComputer
	}
}
@PART[ELE_ShardJet]:NEEDS[!AARS]:FOR[BDArmoryAvionics]
{
	!MODULE[FuelProbe] {}
	!MODULE[IsAARSpart] {}
}
// the old pieces stay for craft already built with them, but are no longer offered
@PART[ELE_ShardBody|ELE_ShardWing|ELE_ShardFin|ELE_ShardPort|ELE_ShardGear*]:FOR[BDArmoryAvionics]
{
	@category = none
}
''')
json.dump(dict(info=INFO,YL=YL,COM=CMY),open(H+'/info.json','w')); print(f'mass {MASS} t, balance {CMY}, lift centre {YL:.2f}, nose load {(CMY-MW[1])/(NW[1]-MW[1])*100:.0f} %')
