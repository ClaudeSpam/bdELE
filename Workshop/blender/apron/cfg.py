"""Part configs and crafts for the tug, fire truck and heavy helicopter. args: GameData/BDArmoryAvionics SPH"""
import sys,os,re; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H+'/../truck']; from rigs import *
G,SPH=sys.argv[1:3]; gun=open(G+'/Parts/Gunship/Gunship.cfg',encoding='utf-8-sig').read()
def mod(name,**k): return f'\tMODULE\n\t{{\n\t\tname = {name}\n'+''.join(f'\t\t{a} = {b}\n' for a,b in k.items())+'\t}\n'
def res(n,a,m=None): return f'\tRESOURCE\n\t{{\n\t\tname = {n}\n\t\tamount = {a}\n\t\tmaxAmount = {m or a}\n\t}}\n'
def part(name,model,title,desc,tags,mass,cost,crew,com,body,nodes='',extra='',cat='Pods',vt='Rover',need='',drag='default'):
    return f'''PART{need}
{{
	name = {name}
	module = Part
	author = ELE
	MODEL
	{{
		model = BDArmoryAvionics/Parts/{model}
	}}
	rescaleFactor = 1
{nodes}	CoMOffset = {com}
	attachRules = 1,0,1,1,1
	TechRequired = start
	entryCost = 0
	cost = {cost}
	category = {cat}
	subcategory = 0
	title = {title}
	manufacturer = Enhanced Lethality Edition
	description = {desc}
	tags = {tags}
	mass = {mass}
	dragModelType = {drag}
	maximum_drag = {0 if drag=='none' else .3}
	minimum_drag = {0 if drag=='none' else .3}
	angularDrag = 2
	crashTolerance = {25 if drag=='none' else 60}
	breakingForce = 6000
	breakingTorque = 6000
	maxTemp = 2000
	CrewCapacity = {crew}
	vesselType = {vt}
	bulkheadProfiles = size1
{extra}{body}}}
'''
def wn(ax,x,h): return ''.join(f'\tnode_stack_wheel{n}{s} = {q*(x-.17):.3g}, {y}, {h:.3g}, {q}, 0, 0, 0\n' for n,y in enumerate(ax,1) for s,q in(('L',-1),('R',1)))
drive=mod('ModuleCommand',minimumCrew=1)+mod('ModuleSAS')
TA,FA=(1.72,-1.62),(2.15,-1.24,-2.64)
tug=part('ELE_AircraftTug','Apron/Tug','ELE Aircraft Tug','A low tug that takes any plane by its nose wheel, from a fighter to a 400 t airliner. Back the fork up to the nose wheel and press Take the nose wheel: the arms close round it and lift it. Drive the plane yourself, let the tug push it back 30 m, or send it to a parking place by itself.','tug tow aircraft pushback airport apron ground vehicle rover ele',26,18500,1,'0, 0, 0.15',
 drive+mod('ModuleELERollGuard',maxSideways=2)+mod('ModuleELETruck',chargeRate=120)+mod('ModuleELELamps')+mod('ModuleELETug',cradle='0, -1.55, -0.58',reach=2.6,lift=.16,maxPlane=400,armOpen=-14)+mod('ModuleELEDriver',seat='-0.67, 0.70, 0.50',wheel='-0.67, 1.31, 0.56',wheelSize=.14,wheelTilt=35,levers='-0.27, 1.25, 0.52')+res('ElectricCharge',1500)+res('LiquidFuel',90),wn(TA,1.16,.16))
def wheel(n,base,title,steer): return f'''
+PART[ELE_MilWheelSteer]:FIRST
{{
	@name = {n}
	@title = {title}
	@description = Warhaul wheel on a tug's low gear: slow, and strong enough to move an airliner.
	@cost = 1100
	@mass = 0.35
	@breakingForce = 9000
	@breakingTorque = 9000
	@MODULE[ModuleWheelSuspension]
	{{
		@maximumLoad = 260
	}}
	@MODULE[ModuleWheelBrakes]
	{{
		@maxBrakeTorque = 60
	}}
{'' if steer else '	-MODULE[ModuleWheelSteering] {}'+chr(10)}	@MODULE[ModuleWheelMotor]
	{{
		@wheelSpeedMax = 12
		!torqueCurve {{}}
		torqueCurve
		{{
			key = 0 60 0 0
			key = 3 40 0 0
			key = 8 14 0 0
			key = 12 0 0 0
		}}
	}}
}}
'''
fire=part('ELE_FireTruck','Apron/FireTruck','ELE Airport Fire Truck','Six wheels, 12000 l of water and two water guns: one on a boom that rises over the wreck, one on the bumper. It aims by itself, allowing for the drop of the water. BDArmory fires go out and hot parts cool down. Switch on Answer alarms and it drives to fires up to 2.5 km away. The tank fills up again at the space centre.','fire truck engine rescue crash tender water airport apron ground vehicle rover ele',21,31000,3,'0, -0.4, 0.35',
 drive+mod('ModuleELERollGuard',maxSideways=2)+mod('ModuleELETruck',chargeRate=120)+mod('ModuleELELamps')+mod('ModuleELEFireTruck',tank=12000)+res('ElectricCharge',1500)+res('LiquidFuel',140),wn(FA,1.02,.60),'\tINTERNAL\n\t{\n\t\tname = ELE_TruckIVA\n\t}\n')
def dgun(i,label,lo,hi,yaw): return mod('ModuleTurret',turretID=i,pitchTransformName=f'gunPitch{i}',yawTransformName=f'gunYaw{i}',pitchSpeedDPS=70,yawSpeedDPS=90,minPitch=lo,maxPitch=hi,yawRange=yaw,smoothRotation='true',smoothMultiplier=10)+mod('ModuleWeapon',turretID=i,shortName=label,fireTransformName=f'gunFire{i}',shellEjectTransformName=f'gunEject{i}',hasDeployAnim='false',hasFireAnimation='false',roundsPerMinute=750,maxDeviation=.28,maxEffectiveDistance=2000,maxTargetingRange=3000,engageRangeMin=0,engageRangeMax=1500,ammoName='50CalAmmo',bulletType='12.7mmAPIBullet',requestResourceAmount=1,hasRecoil='false',onlyFireInRange='true',bulletDrop='true',weaponType='ballistic',tracerLength=0,tracerDeltaFactor=2.65,tracerInterval=2,maxHeat=3600,heatPerShot=34,heatLoss=860,fireSoundPath='BDArmory/Parts/50CalTurret/sounds/shot',overheatSoundPath='BDArmory/Parts/50CalTurret/sounds/turretOverheat',oneShotSound='true')
cm=lambda t:mod('CMDropper',ejectTransformName='cmTransform',effectsTransformName='effectsTransform',countermeasureType=t)
helo=part('ELE_HeavyLift','HeavyLift/HeavyLift','ELE Atlas Heavy-Lift Helicopter','A big cargo helicopter in one part, with weapon manager and pilot built in. The hold takes stacked pallets, 16 t: land with the ramp near them and press Load the nearest pallet, and the winch pulls the stack in and the crew ties it down. Another 16 t can hang on the hook. Three gunners at the windows and on the ramp. W/S and A/D lean it, Q/E turn it, throttle up and down to climb and sink.','helicopter heli heavy lift cargo transport sling winch pallet stallion rotorcraft atlas ele',15.5,98000,5,'0, 0.4, -0.35',
 mod('ModuleCommand',minimumCrew=1)+mod('ModuleSAS')+mod('MissileFire')+mod('RadarWarningReceiver',omniDetection='true',fieldOfView=360)
 +mod('ModuleELEGunship',onePart='true',fixedGear='true',bladeCount=7,radius=9.9,maxLift=720,lean=20,climbRate=9,turnRate=38,headSpeed=-1090,fanSpeed=2900,spoolTime=11,mainWheel=.42,thirdWheel=.34,sag=.09,bump=.14,burnIdle=.12,burnFull=.50,chargeRate=90,dragAhead=.0008,dragSide=.004,dragUp=.006)
 +mod('ModuleELEGunshipAI',MaxSpeed=70,transport='true')+mod('ModuleWingCommander')+mod('ModuleELELamps')
 +mod('ModuleELECargoHold',floor=-1.34,front=4.75,back=-4.0,width=2.7,height=3.15,maxLoad=16,winch='0, 5.12, -1.15',hinge='0, -3.55, -1.45',rampLength=4,rampDown=10.5,rampShut=-25)
 +mod('ModuleELESling',hook='0, 0.4, -1.92',maxLoad=16)+mod('ModuleELEGunners',guns=3,firstSeat=2)+dgun(0,'Right window gun',-50,12,100)+dgun(1,'Left window gun',-50,12,100)+dgun(2,'Ramp gun',-40,10,70)
 +cm('flare')+cm('chaff')+mod('HitpointTracker',maxHitPoints=9000,ArmorThickness=12,maxSupportedArmor=80)+mod('ModuleCASE',CASELevel=2)
 +res('ElectricCharge',1500)+res('LiquidFuel',1300)+res('50CalAmmo',3600)+res('CMFlare',90)+res('CMChaff',60),extra='\tINTERNAL\n\t{\n\t\tname = ELE_LiftDeckIVA\n\t}\n',vt='Plane',need=':NEEDS[BDArmory]',drag='none')
w=lambda p,t:open(p,'w',newline='\n',encoding='utf-8').write(t)
w(G+'/Parts/Apron/Apron.cfg','// ELE airfield vehicles. Written by blender/apron/cfg.py.\n'+tug+wheel('ELE_TugWheelSteer','','ELE Tug Steering Wheel',True)+wheel('ELE_TugWheelDrive','','ELE Tug Drive Wheel',False)+'\n'+fire); w(G+'/Parts/HeavyLift/HeavyLift.cfg','// ELE Atlas heavy-lift helicopter, one part. Written by blender/apron/cfg.py.\n'+helo)
def craft(title,desc,part,h,ax,x,hz,kind,size,vt='Rover'):
    c=(0,h,0); cab=part+'_4200000001'; na=[(f'wheel{n}{s}',(q*(x-.17),y,hz)) for n,y in enumerate(ax,1) for s,q in(('L',-1),('R',1))]; W,l,a=wheels(cab,c,na,kind,4200000010)
    w(f'{SPH}/{title}.craft',f'ship = {title}\nversion = 1.12.5\ndescription = {desc}\ntype = SPH\nsize = {size}\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = {vt}\n'+block(4200000001,part,c,CAB,l,a)+''.join(W))
craft('ELE Aircraft Tug','Back the fork up to a nose wheel, then right-click the tug and take it.','ELE.AircraftTug',.66,TA,1.16,.16,lambda n:'ELE.TugWheelSteer' if n[5]=='1' else 'ELE.TugWheelDrive','2.7,2.1,6')
craft('ELE Airport Fire Truck','Drive with WASD, B is the brake. It aims at fires by itself.','ELE.FireTruck',1.1,FA,1.02,.60,lambda n:'ELE.HeavyWheelSteer' if n[5]=='1' else 'ELE.HeavyWheelDrive','2.8,3.2,8.5')
craft('ELE Atlas Heavy-Lift Helicopter','Land with the ramp near the pallets, then load them. Throttle up starts the engines.','ELE.HeavyLift',2.2,(),0,0,None,'20,8,28','Plane'); print('CFG ok')
