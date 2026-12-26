"""Config of the one-part Stratolifter 2: part, cabin, patch."""
import json,os,sys,re,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H); import geo as S; from geo import ORG,X0
G='D:/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics'; STK='D:/KSP_Dev/KSP_Stock/GameData/Squad/Parts'
F_=open(H+'/../fighter/gen_cfg.py').read(); A_g=open(H+'/../airlifter/gen_cfg.py').read(); exec(A_g[A_g.index('def ind('):A_g.index('INFO=[]')]); exec(A_g[A_g.index('def block('):A_g.index('fx=block')])
INFO={}; TAGS='ele stratolifter strategic airlifter cargo heavy vtol transport'; exec(F_[F_.index('def part('):F_.index('SA=lambda')].replace('Parts/Fighter/','Parts/Strato/'))
Kp=lambda x,y,z:(y,X0-x,ORG[2]-z); SOFT=.55; N_=400
def panel(a,b,fr=.30): h=(b-a)/N_; Y=[a+h*(i+.5) for i in range(N_)]; A=sum((S.te(q)-S.le(q))*h for q in Y); return A,sum((S.te(q)-S.le(q))*h*q for q in Y)/A,sum((S.te(q)-S.le(q))*h*(X0-S.le(q)-fr*(S.te(q)-S.le(q))) for q in Y)/A
Ab,_,yb=panel(0,9); Ai,xi,yi=panel(9,22); Ao,xo,yo=panel(22,50); COMY=0.; flat=2*(Ab*yb+Ai*yi+Ao*yo)/(2*(Ab+Ai+Ao))
# as drawn the lift centre sits in front of the weight (the wing is swept from the nose), which would make it unstable without a computer; for the game the body's share is placed further back, so that it is stable
GOAL=COMY-4.; ybody=(GOAL*2*(Ab+Ai+Ao)-2*(Ai*yi+Ao*yo))/(2*Ab); print(f'areas {2*Ab:.0f} {2*Ai:.0f} {2*Ao:.0f}, centre as drawn {flat:.1f}, set to {GOAL}, body lift at {ybody:.1f}')
wing=lambda A,x,y,z,sd,n,t=2:mod('ModuleELEWing',useInternalDragModel=True,deflectionLiftCoeff=round(A*SOFT/3.52,2),dragAtMaxAoA=.6,dragAtMinAoA=.02,seat=n+sd,at=f3(((1 if sd=='R' else -1)*x,y,ORG[2]-z)),tilt=t)
flap=lambda A,x,y,z,sd,tr,rng,tilt=2,soft=SOFT,**k:mod('ModuleELEFlap',useInternalDragModel=True,dragCoeff=.6,deflectionLiftCoeff=round(A*soft/3.52,2),ctrlSurfaceRange=rng,ctrlSurfaceArea=.8,actuatorSpeed=24,transformName=tr+sd,seat='seat'+tr+sd,at=f3(((1 if sd=='R' else -1)*x,y,ORG[2]-z)),tilt=tilt,**k)
AIR=[mod('ModuleLiftingSurface',useInternalDragModel=True,deflectionLiftCoeff=round(2*Ab*SOFT/3.52,2),dragAtMaxAoA=.6,dragAtMinAoA=.02)]
for sd in'RL':
    AIR+=[wing(Ai,xi,yi,S.wz(xi),sd,'wingIn'),wing(Ao,xo,yo,S.wz(xo),sd,'wingOut'),wing(130,9.3,X0-94,16,sd,'fin',80)]
    for n,(y0,y1,c0,c1) in S.SURF.items(): q=(y0+y1)/2; flapA=(c0+c1)/2*(y1-y0); AIR.append(flap(flapA*1.6,q,X0-S.te(q)+(c0+c1)/4,S.wz(q),sd,n,22,ignorePitch=False,ignoreYaw=True,ignoreRoll=n=='FlapIn'))
    AIR.append(flap(48,9.4,X0-99.5,17,sd,'Rudder',24,80,ignorePitch=True,ignoreYaw=False,ignoreRoll=True))
eng=open(STK+'/Engine/jetEngines/jetEngineBig.cfg',encoding='utf-8-sig').read().replace('\r',''); fx=re.sub(r'PREFAB_PARTICLE\s*\{[^{}]*fx_smokeTrail_light[^{}]*\}','',block(eng,'EFFECTS')).replace('smokePoint','thrustTransform'); me=block(eng,'MODULE',eng.rindex('MODULE',0,eng.index('name = ModuleEnginesFX'))); me=re.sub(r'maxThrust = [\d.]+','maxThrust = 3600',me).replace('exhaustDamage = True','exhaustDamage = False'); me=re.sub(r'engineAccelerationSpeed = [\d.]+','engineAccelerationSpeed = 0.4',re.sub(r'engineDecelerationSpeed = [\d.]+','engineDecelerationSpeed = 0.5',me))
i=me.index('velCurve'); me=me.replace(block(me,'velCurve'),'velCurve\n\t{\n\t\tkey = 0 1 0 0\n\t\tkey = 0.5 1.02 0 0\n\t\tkey = 1 1.25 0.3 0.3\n\t\tkey = 1.7 1.45 0 0\n\t\tkey = 2.1 0.9 -1.5 -1.5\n\t\tkey = 2.6 0 0 0\n\t}'); print('engine thrust names',re.findall(r'thrustVectorTransformName = (\w+)',me))
pilot=mod('BDModulePilotAI',steerMult=7,steerKiAdjust=.25,steerDamping=6,defaultAltitude=4000,minAltitude=800,maxSpeed=420,takeOffSpeed=95,minSpeed=115,strafingSpeed=160,idleSpeed=220,cornerSpeed=200,maxSteer=1,lowSpeedSwitch=140,maxSteerAtMaxSpeed=.5,maxBank=50,maxAllowedGForce=2.5,maxAllowedAoA=14,postStallAoA=14,ImmelmannTurnAngle=0,controlSurfaceDeploymentTime=3,vesselCollisionAvoidanceLookAheadPeriod=6,extendDistanceAirToAir=6000,turnRadiusTwiddleFactorMin=3,turnRadiusTwiddleFactorMax=5,allowRamming=False,allowRammingGroundTargets=False,canExtend=True,evasionThreshold=0)
def gun(i,label,lo,hi): return mod('ModuleTurret',turretID=i,pitchTransformName=f'gunPitch{i}',yawTransformName=f'gunYaw{i}',pitchSpeedDPS=80,yawSpeedDPS=100,minPitch=lo,maxPitch=hi,yawRange=360,smoothRotation='true',smoothMultiplier=10),mod('ModuleWeapon',turretID=i,shortName=label,fireTransformName=f'gunFire{i}',shellEjectTransformName=f'gunEject{i}',hasDeployAnim='false',hasFireAnimation='false',roundsPerMinute=1100,maxDeviation=.20,maxEffectiveDistance=2500,maxTargetingRange=4500,engageRangeMin=0,engageRangeMax=2500,engageAir='true',engageMissile='true',engageGround='true',ammoName='50CalAmmo',bulletType='12.7mmAPIBullet',requestResourceAmount=1,hasRecoil='false',onlyFireInRange='true',bulletDrop='true',weaponType='ballistic',tracerLength=0,tracerDeltaFactor=2.65,tracerInterval=2,maxHeat=3600,heatPerShot=30,heatLoss=1000,fireSoundPath='BDArmory/Parts/50CalTurret/sounds/shot',overheatSoundPath='BDArmory/Parts/50CalTurret/sounds/turretOverheat',oneShotSound='true',explosive='false',autoProxyTrackRange=0)
GUN=[q for i,(n,lo,hi) in enumerate((('Top front',-4,80),('Top rear',-4,80),('Belly front',-4,70),('Belly rear',-4,70))) for q in gun(i,n,lo,hi)]
bay=lambda i,men,s:mod('ModuleELESquadBay',men=men,squad=f'Paratroops {i+1}',seat=f3((6.35,38-i*4.4,3.05)),row=.72,sill=f3((0,-20.7,3.52)),foot=13.9,hatch=f3((s*9.4,-18.4,2.3)))
MASS=236.; txt=part('ELE_Strato2','ELE Stratolifter 2','The whole Stratolifter 2 in one part: a 104 m strategic airlifter that goes straight up on four lift fans and then flies on its wings. Eight engines, 96 wheels on long springs that kneel to load, a hold of 64 by 14 m with two roof cranes that stack pallets, a rear ramp, side doors for paratroops, three decks in the nose, four gun turrets, missile warning with jammer, flares and towed decoys, fuel hoses, a workshop for vehicles in the hold and a bay for four Remora drones. Built in: weapons manager, AI pilot, radar and targeting camera. Buttons: VERTICAL TAKE-OFF, VERTICAL LANDING and HOVER. It still lands when one lift fan is lost.','Pods',MASS,1450000,
 node('INTERNAL',name='ELE_StratoIVA'),mod('ModuleCommand',minimumCrew=1),mod('ModuleSAS',SASServiceLevel=3),mod('ModuleReactionWheel',node('RESOURCE',name='ElectricCharge',rate=6),PitchTorque=1500,YawTorque=1200,RollTorque=1500),
 mod('ModuleDataTransmitter',antennaType='INTERNAL',packetInterval=1,packetSize=2,packetResourceCost=12,requiredResource='ElectricCharge',antennaPower=500000,optimumRange=25000,packetFloor='.1',packetCeiling=5),
 mod('ModuleResourceIntake',node('machCurve',key='0 1 0 0').replace('}','\tkey = 1.5 0.95 0 0\n\tkey = 2.5 0.79 0 0\n}'),resourceName='IntakeAir',checkForOxygen='true',area=.75,intakeSpeed=20,intakeTransformName='Intake'),
 mod('ModuleELEStrato'),mod('ModuleELEGroups',set='ModuleELEStrato:TakeOffAction:Custom04; ModuleELEStrato:LandAction:Custom05; ModuleELEStrato:HoverAction:Custom06; ModuleELEStratoHold:PalletAction:Custom07; ModuleELEStratoHold:MassAction:Custom08; ModuleELEStratoHold:SideAction:Custom09; ModuleELEStrato:KneelAction:Custom10'),mod('ModuleELEAutoTrim'),*AIR,fx,me,mod('ModuleAlternator',node('RESOURCE',name='ElectricCharge',rate=60)),
 mod('ModuleELERamp',rampName='Ramp',toeName='rampToe',levelAngle=22,maxAngle=37,speed=4),mod('ModuleELEStratoHold',halfWidth=6.9,halfLength=32.2,floor=-3.5,height=6.3,dropSpeed=12),mod('ModuleELEStratoRamp'),mod('ModuleELEStratoDrones'),
 *[bay(i,'leader,rifle,mg,at,sniper,medic',1 if i%2==0 else -1) for i in range(4)],mod('ModuleELEHoldLights',lightName='holdlight'),mod('ModuleELELamps'),
 *GUN,mod('MissileFire'),mod('RadarWarningReceiver',omniDetection='true',fieldOfView=360),mod('ModuleWingCommander'),pilot,mod('ModuleTargetingCamera',cameraTransformName='camTransform',eyeHolderTransformName='eyeHolderTransform',zoomFOVs='40,15.6,7.96,4,2,1.001,0.751,0.3756',gimbalLimit=130,rollCameraModel='false',traverseRate=180),
 mod('ModuleECMJammer',alwaysOn='false',resourceDrain=12,resourceName='ElectricCharge',jammerStrength=2600,lockBreaker='true',lockBreakerStrength=1400,rcsReduction='false',rcsReductionFactor=0,cooldownInterval=-1),
 mod('CMDropper',countermeasureType='flare',ejectTransformName='cmTransform',ejectVelocity=40),mod('CMDropper',countermeasureType='chaff',ejectTransformName='cmTransform',ejectVelocity=8),*[mod('CMDropper',countermeasureType=t,ejectTransformName='towPoint'+s,ejectVelocity=4) for s in'RL' for t in('flare','chaff')],
 mod('ModuleELEReceiver',range=80),mod('FuelProbe',fuelType='LiquidFuel',DrainSpeed=200),mod('IsAARSpart',ShowLog='false',Broken='false'),mod('ModuleCASE',CASELevel=2),mod('HitpointTracker',maxHitPoints=42000,ArmorThickness=25,maxSupportedArmor=120,ExplodeMode='Never'),
 node('DRAG_CUBE',procedural=False,cube='Default, 900,0.60,10, 900,0.60,10, 175,0.42,24, 175,0.55,20, 1850,0.95,6, 1850,0.95,6, 0,0,-1.5, 100,104,18'),
 res('ElectricCharge',12000),res('IntakeAir',60),res('LiquidFuel',36000),res('50CalAmmo',12000),res('CMFlare',480),res('CMChaff',480),
 tags='cockpit crew command engine lift fan ramp crane hold ai manager radar gear wing turret one piece',CrewCapacity=16,vesselType='Plane',bulk='srf',crash=60,com=(0,COMY,0.6),CoLOffset=f3((0,ybody,-1)),CoPOffset=f3((0,GOAL-1,0)))
os.makedirs(G+'/Parts/Strato',exist_ok=True); os.makedirs(G+'/Spaces/Strato',exist_ok=True); open(G+'/Parts/Strato/Strato2.cfg','w',newline='\n').write('// ELE Stratolifter 2, the whole aircraft in one part. Written by blender/strato2/gen_cfg.py.\n'+txt)
seats=''.join('\tMODULE\n\t{\n\t\tname = InternalSeat\n\t\tseatTransformName = Seat%d\n\t\tallowCrewHelmet = true\n\t\tdisplayseatName = %s\n\t}\n'%(i,('Pilot','Copilot','Loadmaster','Gunner')[i] if i<4 else 'Passenger') for i in range(16))
open(G+'/Spaces/Strato/strato_internal.cfg','w',newline='\n').write('INTERNAL\n{\n\tMODEL\n\t{\n\t\tmodel = BDArmoryAvionics/Spaces/Strato/StratoCabin\n\t}\n\tname = ELE_StratoIVA\n'+seats+'}\n')
open(G+'/Patches/ELE_Strato.cfg','w',newline='\n').write('''// ELE Stratolifter 2. The radar comes from BDArmory, the hook-up under a tanker from AARS.
@PART[ELE_Strato2]:NEEDS[BDArmory]:FOR[BDArmoryAvionics]
{
	#@PART[bdRadome1]/MODULE[ModuleRadar] {}
	@MODULE[ModuleRadar]
	{
		@radarName = Stratolifter nose radar
		!rotationTransformName = delete
		%multiLockFOV = 110
		%maxLocks = 6
		%canTrackWhileScan = true
		%resourceDrain = 3
	}
}
@PART[ELE_Strato2]:NEEDS[!AARS]:FOR[BDArmoryAvionics]
{
	!MODULE[FuelProbe] {}
	!MODULE[IsAARSpart] {}
}
'''); print('cfg ok, modules',txt.count('\tMODULE\n'))
