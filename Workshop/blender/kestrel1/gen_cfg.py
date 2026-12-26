"""Part, interior and patch configs of the fighter."""
import json,math,os,sys; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H); from shape import *
G='D:/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics'; OR=json.load(open(H+'/origins.json')); STK='D:/KSP_Dev/KSP_Stock/GameData/Squad/Parts'
A=open(H+'/../airlifter/gen_cfg.py').read(); exec(A[A.index('def ind('):A.index('INFO=[]')]); exec(A[A.index('def block('):A.index('fx=block')]); exec(A[A.index('def qm('):A.index('z0=FD')].replace('oy=3','oy=ORG[1]'))
INFO={}; TAGS='ele fighter jet stealth multirole raptor'
def part(name,title,desc,cat,mass,cost,*body,nodes=(),tags='',rules='1,1,1,1,1',drag='default',crash=25,bulk='size2, srf',com=(0,0,0),handed=False,**k):
    INFO[name]=(mass,com); d=dict(rescaleFactor=1,**dict(nodes),attachRules=rules,TechRequired='start',entryCost=0,cost=cost,category=cat,subcategory=0,title=title,manufacturer='Enhanced Lethality Edition',description=desc,tags=f'{TAGS} {tags}',mass=mass,dragModelType=drag,maximum_drag=.1,minimum_drag=.1,angularDrag=2,crashTolerance=crash,breakingForce=20000,breakingTorque=20000,maxTemp=2200,skinMaxTemp=2600,fuelCrossFeed=True,bulkheadProfiles=bulk,**k)
    if any(com): d['CoMOffset']=f3(com)
    if handed: d['mirrorRefAxis']='0, 0, -1'; body=(*body,mod('ModuleELEHanded',body='ELE.FtrNose,ELE.FtrBody,ELE.FtrTail'))
    return node('PART',node('MODEL',model='BDArmoryAvionics/Parts/Kestrel/'+name[4:]),*body,name=name,module='Part',author='ELE',**d)+'\n'
SA=lambda o,d:(('node_attach',f3((*o,*d))+', 1'),); st=lambda n,p,d,z=2:('node_stack_'+n,f3((*p,*d))+f', {z}'); out=[]

pilot=mod('BDModulePilotAI',steerMult=9,steerKiAdjust=.3,steerDamping=5,defaultAltitude=2500,minAltitude=500,maxSpeed=430,takeOffSpeed=75,minSpeed=95,strafingSpeed=150,idleSpeed=230,cornerSpeed=165,maxSteer=1,lowSpeedSwitch=120,maxSteerAtMaxSpeed=.7,maxBank=180,maxAllowedGForce=9,maxAllowedAoA=22,postStallAoA=22,ImmelmannTurnAngle=30,controlSurfaceDeploymentTime=2,vesselCollisionAvoidanceLookAheadPeriod=3,extendDistanceAirToAir=2000,turnRadiusTwiddleFactorMin=2,turnRadiusTwiddleFactorMax=3,allowRamming=False,allowRammingGroundTargets=False,canExtend=True,evasionThreshold=60)
AI=lambda area,k='1':mod('ModuleResourceIntake',node('machCurve',key='0 1 0 0').replace('}','\tkey = 1.5 0.95 0 0\n\tkey = 2.5 0.79 0 0\n\tkey = 4 0.5 0 0\n}'),resourceName='IntakeAir',checkForOxygen='true',area=area,intakeSpeed=15,intakeTransformName='Intake')
eng=open(STK+'/Engine/jetEngines/jetEngineAfterBurning.cfg',encoding='utf-8-sig').read().replace('\r',''); fx=block(eng,'EFFECTS'); mm=block(eng,'MODULE',eng.rindex('MODULE',0,eng.index('name = MultiModeEngine')))
i1=eng.index('engineID = Dry'); i2=eng.index('engineID = Wet'); dry=block(eng,'MODULE',eng.rindex('MODULE',0,i1)).replace('maxThrust = 85','maxThrust = 116'); wet=block(eng,'MODULE',eng.rindex('MODULE',0,i2)).replace('maxThrust = 130','maxThrust = 196')
q=lambda t:t.replace('exhaustDamage = True','exhaustDamage = False')
def geo(plan,at,cant=None,dih=0,fr=.36):
    A_=X=Y=0; n=200; top=plan[-1][0]
    for i in range(n): s=(i+.5)/n*top; a,b=on(plan,at,s,0,cant,dih),on(plan,at,s,1,cant,dih); c=a[1]-b[1]; A_+=c*top/n*S; X+=c*top/n*S*s*S; Y+=c*top/n*S*(a[1]-fr*c)
    return A_,X/A_,Y/A_
Aw,xw,yw=geo(WP,WA,None,DIH); As,xs_,ys_=geo(SP,SA_); Af,xf,yf=geo(FP,FA,CANT); no=dict(ignorePitch=True,ignoreYaw=True,ignoreRoll=True)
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

an=lambda n,a,b,c,**k:mod('ModuleAnimateGeneric',animationName=n,startEventGUIName=a,endEventGUIName=b,actionGUIName=c,**{'allowDeployLimit':'false',**k})
pp=lambda x,y,z,q:(q*x,y-ORG[1],-(z-ORG[2])); L=Aw/3.52; ALL=dict(ignorePitch=True,ignoreYaw=True,ignoreRoll=True); SURF=[]
wz=lambda s,c:on(WP,WA,s,c,None,DIH)
for q_,sd in((1,'R'),(-1,'L')):
    c=pp(WA[0]*S+xw,yw-.09,WA[2]*S+xw*math.sin(math.radians(DIH)),q_); a_=wz(2.7,.6)
    SURF+=[flap(L*.62,.22,'Flap'+sd,10,c,deployAngle=26,**ALL),flap(L*.30,.40,'Aileron'+sd,15,pp(a_[0],yw-.09,a_[2],q_),ignorePitch=True,ignoreYaw=True,ignoreRoll=False),flap(L*.08,.3,'Slat'+sd,8,c,deployAngle=18,**ALL),
     flap(As/3.52,1,'Stab'+sd,7.5,pp(SA_[0]*S+xs_,ys_,SA_[2]*S,q_),ignorePitch=False,ignoreRoll=True,ignoreYaw=True),flap(Af/3.52,.30,'Rudder'+sd,22,pp(FA[0]*S+xf*math.sin(math.radians(CANT)),yf,FA[2]*S+xf*math.cos(math.radians(CANT)),q_),90-CANT,ignorePitch=True,ignoreRoll=True,ignoreYaw=False)]
Lt=2*L+1.1+2*As/3.52; YL=(2*L*(yw-.09)+1.1*(-.40)+2*As/3.52*ys_)/Lt; CMY=round(-1.034,3); MASS=8.75
PARTS=[AI(.048),an('BayDoors','Open bays','Close bays','Toggle weapons bay',defaultActionGroup='Custom01',layer=1),mod('ModuleCargoBay',DeployModuleIndex=1,closedPosition=0,lookupRadius=1.95,lookupCenter=f3((0,RY-ORG[1],.24))),an('PortDoor','Open tanker port','Close tanker port','Toggle tanker port',allowManualControl='true',layer=2),
 node('INTERNAL',name='ELE_KesIVA'),mod('ModuleCommand',minimumCrew=1),mod('ModuleSAS',SASServiceLevel=3),mod('ModuleReactionWheel',node('RESOURCE',name='ElectricCharge',rate=.4),PitchTorque=8,YawTorque=8,RollTorque=8),
 mod('ModuleDataTransmitter',antennaType='INTERNAL',packetInterval=1,packetSize=2,packetResourceCost=12,requiredResource='ElectricCharge',antennaPower=50000,optimumRange=25000,packetFloor='.1',packetCeiling=5),
 mod('ModuleELEBay'),mod('ModuleELERails',deployAnimName='RailsOut',deployTransformName='railCarrier',rotationDelay=.1,nodes='mount',rails=4,baseLength=RLEN,length=RLEN,down='0, 0, 1'),mod('ModuleELELimiter',range=7.5,slow=235),mod('ModuleELEGroups',set='ModuleELEFlap:ActionToggle:Custom04:Flap;ModuleELEFlap:ActionToggle:Custom04:Slat;MultiModeEngine:ModeAction:Custom02'),
 mod('ModuleLiftingSurface',useInternalDragModel=False,deflectionLiftCoeff=1.1,dragAtMaxAoA=.1,dragAtMinAoA=.0),*SURF,EFX,mm,q(dry),q(wet),mod('ModuleGimbal',gimbalTransformName='Gimbal',gimbalRange=5,gimbalResponseSpeed=8,useGimbalResponseSpeed='true'),*[mod('ModuleAlternator',node('RESOURCE',name='ElectricCharge',rate=r),engineName=n) for n,r in(('Wet',10),('Dry',8))],
 *wheel('MR',MR,140,10.5,False),*wheel('ML',MR,140,10.5,False),*wheel('N',NR,80,0,True),mod('ModuleELELamps'),
 mod('MissileFire'),mod('RadarWarningReceiver',omniDetection='true',fieldOfView=360),mod('ModuleWingCommander'),pilot,mod('ModuleTargetingCamera',cameraTransformName='camTransform',eyeHolderTransformName='eyeHolderTransform',zoomFOVs='40,15.6,7.96,4,2,1.001,0.751,0.3756',gimbalLimit=130,rollCameraModel='false',traverseRate=180),
 mod('ModuleECMJammer',alwaysOn='false',resourceDrain=5,resourceName='ElectricCharge',jammerStrength=700,lockBreaker='true',lockBreakerStrength=500,rcsReduction='false',rcsReductionFactor=0,cooldownInterval=-1),
 mod('CMDropper',countermeasureType='flare',ejectTransformName='cmTransform',ejectVelocity=40),mod('CMDropper',countermeasureType='chaff',ejectTransformName='cmTransform',ejectVelocity=5),
 mod('FuelProbe',fuelType='LiquidFuel',DrainSpeed=70),mod('IsAARSpart',ShowLog='false',Broken='false'),mod('ModuleELEReceiver'),mod('HitpointTracker',maxHitPoints=3200,ArmorThickness=10,maxSupportedArmor=50),
 node('DRAG_CUBE',procedural=False,cube='Default, 10.75,0.68,2.0, 10.75,0.68,2.0, 3.0,0.26,5.0, 3.0,0.37,4.5, 24.0,0.88,1.3, 24.0,0.90,1.3, 0,1.1,0, 2.7,12.2,1.5'),res('ElectricCharge',800),res('IntakeAir',8),res('LiquidFuel',820),res('CMFlare',60),res('CMChaff',60)]
txt=part('ELE_Kestrel','ELE Kestrel','The whole Kestrel in one part: stealth multirole fighter with one seat, trapezoid wings, slats and flaps, all-moving tail, landing gear, two swivelling afterburners and fuel. Built in: weapons manager, AI pilot, radar, targeting camera and infrared search under the nose, warning receiver, jammer, flares, tanker port on the spine, and a weapons bay with four rails that slide out. Set the length and reach of the rails in the right-click menu; loader trucks fill them again. Weapons also fit under the wings.','Pods',MASS,120000,*PARTS,
 nodes=[st(f'mount{i+1}',(x,y-ORG[1],-(BZ*S-.080)),(0,0,1),0) for i,(x,y) in enumerate(RAILS)],tags='cockpit crew command engine afterburner vector weapons bay intake fuel ai manager radar gear wing camera one piece',CrewCapacity=1,vesselType='Plane',bulk='srf',com=(0,round(CMY-ORG[1],3),0),CoLOffset=f3((0,-.40-ORG[1],0)),CoPOffset=f3((0,round(-1.5-ORG[1],3),0)))
# the wheels find their own base by its place in the list of modules
def number(t):
    n=-1; at={}; lines=t.split('\n')
    for i,l in enumerate(lines):
        if l=='\tMODULE': n+=1
        if l.strip().startswith('wheelColliderTransformName'): at[l.split('WheelCollider')[-1].strip()]=n
    for g,k in at.items(): t=t.replace('@@'+g+'\n',f'{k}\n')
    assert '@@' not in t; print('wheels at',at,'modules',n+1); return t
os.makedirs(G+'/Parts/Kestrel',exist_ok=True); open(G+'/Parts/Kestrel/Kestrel.cfg','w',newline='\n').write('// ELE Kestrel, the whole plane in one part. Written by blender/kestrel1/gen_cfg.py.\n'+number(txt))
X_,Y_,Z_=SEAT; q75=qm(ax(1,0),ax(0,75)); p0=(0,Y_+.524,Z_+.447); P=[prop('ELE_MFD',iv(p0),q75,.90)]
os.makedirs(G+'/Spaces/Kestrel',exist_ok=True); open(G+'/Spaces/Kestrel/kestrel_internal.cfg','w',newline='\n').write(node('INTERNAL',node('MODEL',model='BDArmoryAvionics/Spaces/Kestrel/KesIVA'),mod('InternalSeat',seatTransformName='SeatP',allowCrewHelmet='true',displayseatName='Pilot'),mod('InternalELEFighter'),*P,name='ELE_KesIVA')+'\n')
open(G+'/Patches/ELE_Kestrel.cfg','w',newline='\n').write('''// ELE Kestrel in one part. The radar, the infrared search and the refuelling come from BDArmory and AARS, so the plane needs no extra parts.
@PART[ELE_Kestrel]:NEEDS[BDArmory]:FOR[BDArmoryAvionics]
{
	#@PART[bdRadome1]/MODULE[ModuleRadar] {}
	#@PART[bahaIRSTpod]/MODULE[ModuleIRST] {}
	@MODULE[ModuleRadar]
	{
		@radarName = Kestrel radar
		!rotationTransformName = delete
		%multiLockFOV = 110
		%maxLocks = 5
		%canTrackWhileScan = true
		%resourceDrain = 1.6
	}
	@MODULE[ModuleIRST]
	{
		@IRSTName = Kestrel nose sensor
	}
}
@PART[ELE_Kestrel]:HAS[!MODULE[RasterPropMonitorComputer]]:NEEDS[RasterPropMonitor]:FOR[BDArmoryAvionics]
{
	MODULE
	{
		name = RasterPropMonitorComputer
	}
}
@PART[ELE_Kestrel]:NEEDS[!AARS]:FOR[BDArmoryAvionics]
{
	!MODULE[FuelProbe] {}
	!MODULE[IsAARSpart] {}
}
// the old pieces stay for craft already built with them, but are no longer offered
@PART[ELE_Ftr*]:FOR[BDArmoryAvionics]
{
	@category = none
}
''')
json.dump(dict(info=INFO,COM=CMY),open(H+'/info.json','w')); print(f'mass {MASS} t, balance {CMY}, lift centre {YL:.2f}, nose load {(CMY-MW[1])/(NW[1]-MW[1])*100:.0f} %, wing {Aw:.1f} stab {As:.1f} fin {Af:.1f} at {xf:.2f} {yf:.2f}')
