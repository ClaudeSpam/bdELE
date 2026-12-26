"""Part, interior and patch configs of the fighter."""
import json,math,os,sys; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H); from shape import *
G='D:/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics'; OR=json.load(open(H+'/origins.json')); STK='D:/KSP_Dev/KSP_Stock/GameData/Squad/Parts'
A=open(H+'/../airlifter/gen_cfg.py').read(); exec(A[A.index('def ind('):A.index('INFO=[]')]); exec(A[A.index('def block('):A.index('fx=block')]); exec(A[A.index('def qm('):A.index('z0=FD')].replace('oy=3','oy=JN*S'))
INFO={}; TAGS='ele fighter jet stealth multirole raptor'
def part(name,title,desc,cat,mass,cost,*body,nodes=(),tags='',rules='1,1,1,1,1',drag='default',crash=25,bulk='size2, srf',com=(0,0,0),handed=False,**k):
    INFO[name]=(mass,com); d=dict(rescaleFactor=1,**dict(nodes),attachRules=rules,TechRequired='start',entryCost=0,cost=cost,category=cat,subcategory=0,title=title,manufacturer='Enhanced Lethality Edition',description=desc,tags=f'{TAGS} {tags}',mass=mass,dragModelType=drag,maximum_drag=.1,minimum_drag=.1,angularDrag=2,crashTolerance=crash,breakingForce=20000,breakingTorque=20000,maxTemp=2200,skinMaxTemp=2600,fuelCrossFeed=True,bulkheadProfiles=bulk,**k)
    if any(com): d['CoMOffset']=f3(com)
    if handed: d['mirrorRefAxis']='0, 0, -1'; body=(*body,mod('ModuleELEHanded',body='ELE.FtrNose,ELE.FtrBody,ELE.FtrTail'))
    return node('PART',node('MODEL',model='BDArmoryAvionics/Parts/Fighter/'+name[4:]),*body,name=name,module='Part',author='ELE',**d)+'\n'
SA=lambda o,d:(('node_attach',f3((*o,*d))+', 1'),); st=lambda n,p,d,z=2:('node_stack_'+n,f3((*p,*d))+f', {z}'); out=[]
o=OR['body']; yb=JN*S-o[1]; yt=JT*S-o[1]
out.append(part('ELE_FtrNose','ELE Kestrel Cockpit','Nose of the Kestrel stealth fighter: one pilot under a gold canopy, working cockpit screens and switches, radar in the nose and a sensor window underneath.','Pods',1.6,18000,
 node('INTERNAL',name='ELE_FtrIVA'),mod('ModuleCommand',minimumCrew=1),mod('ModuleSAS',SASServiceLevel=3),mod('ModuleReactionWheel',node('RESOURCE',name='ElectricCharge',rate=.4),PitchTorque=8,YawTorque=8,RollTorque=8),
 mod('ModuleDataTransmitter',antennaType='INTERNAL',packetInterval=1,packetSize=2,packetResourceCost=12,requiredResource='ElectricCharge',antennaPower=50000,optimumRange=25000,packetFloor='.1',packetCeiling=5),res('ElectricCharge',600),
 nodes=(st('bottom',(0,0,0),(0,-1,0)),),tags='cockpit crew command radar',CrewCapacity=1,vesselType='Plane',com=(0,1.5,0)))
xs=[-.56,-.19,.19,.56]; rz=-(BZ*S-.075)
AI=lambda area,k='1':mod('ModuleResourceIntake',node('machCurve',key='0 1 0 0').replace('}','\tkey = 1.5 0.95 0 0\n\tkey = 2.5 0.79 0 0\n\tkey = 4 0.5 0 0\n}'),resourceName='IntakeAir',checkForOxygen='true',area=area,intakeSpeed=15,intakeTransformName='Intake')
out.append(part('ELE_FtrBody','ELE Kestrel Centre Section','Middle of the Kestrel: both air intakes, fuel, and a weapons bay with four rails. BDArmory opens the bay doors by itself before it fires from inside.','Aero',2.3,22000,
 AI(.024),res('IntakeAir',4),res('LiquidFuel',520),mod('ModuleAnimateGeneric',animationName='BayDoors',startEventGUIName='Open',endEventGUIName='Close',actionGUIName='Toggle weapons bay',defaultActionGroup='Custom01',layer=1,allowDeployLimit='false'),
 mod('ModuleCargoBay',DeployModuleIndex=1,closedPosition=0,lookupRadius=1.95,lookupCenter=f3((0,RY-o[1],.24)),nodeOuterForeID='top',nodeOuterAftID='bottom'),
 mod('ModuleELEBay'),mod('ModuleELELimiter',range=7.5,slow=235),
 mod('ModuleLiftingSurface',useInternalDragModel=False,deflectionLiftCoeff=1.1,dragAtMaxAoA=.1,dragAtMinAoA=.0),
 nodes=(st('top',(0,yb,0),(0,1,0)),st('bottom',(0,yt,0),(0,-1,0)),*[st(f'rail{i+1}',(x*S,RY-o[1],rz),(0,0,1),0) for i,x in enumerate(xs)]),tags='intake fuel weapons bay cargo',CoLOffset='0, 0.3, 0',CoPOffset='0, 0, 0'))
o=OR['tail']; e=OR['engine']
out.append(part('ELE_FtrTail','ELE Kestrel Tail','Back of the Kestrel with sockets for two engines and the booms that carry the tailplanes.','Aero',.7,9000,res('LiquidFuel',80),nodes=(st('top',(0,0,0),(0,1,0)),*[st(n,(q*e[0],e[1]-o[1],0),(0,-1,0),1) for n,q in(('engineR',1),('engineL',-1))]),tags='tail engine mount',com=(0,-.7,0)))
eng=open(STK+'/Engine/jetEngines/jetEngineAfterBurning.cfg',encoding='utf-8-sig').read().replace('\r',''); fx=block(eng,'EFFECTS'); mm=block(eng,'MODULE',eng.rindex('MODULE',0,eng.index('name = MultiModeEngine')))
i1=eng.index('engineID = Dry'); i2=eng.index('engineID = Wet'); dry=block(eng,'MODULE',eng.rindex('MODULE',0,i1)).replace('maxThrust = 85','maxThrust = 58'); wet=block(eng,'MODULE',eng.rindex('MODULE',0,i2)).replace('maxThrust = 130','maxThrust = 98')
alt=[mod('ModuleAlternator',node('RESOURCE',name='ElectricCharge',rate=r),engineName=n) for n,r in(('Wet',5),('Dry',4))]
q=lambda t:t.replace('exhaustDamage = True','exhaustDamage = False')
out.append(part('ELE_FtrEngine','ELE Kestrel Vectoring Engine','Afterburning turbofan with a flat stealth nozzle that swivels. 58 kN dry, 98 kN with the burner lit.','Engine',.85,14000,fx,mm,q(dry),q(wet),mod('ModuleGimbal',gimbalTransformName='Gimbal',gimbalRange=5,gimbalResponseSpeed=8,useGimbalResponseSpeed='true'),*alt,nodes=(st('top',(0,0,0),(0,1,0),1),),tags='engine afterburner vector turbofan',bulk='size1',com=(0,.5,0)))
def ctl(L,frac,tr,rng,**k): return mod('ModuleControlSurface',useInternalDragModel=True,dragCoeff=.6,deflectionLiftCoeff=round(L,3),ctrlSurfaceRange=rng,ctrlSurfaceArea=frac,actuatorSpeed=60,transformName=tr,**k)
def geo(plan,at,cant=None,dih=0,fr=.36):
    A_=X=Y=0; n=200; top=plan[-1][0]
    for i in range(n): s=(i+.5)/n*top; a,b=on(plan,at,s,0,cant,dih),on(plan,at,s,1,cant,dih); c=a[1]-b[1]; A_+=c*top/n*S; X+=c*top/n*S*s*S; Y+=c*top/n*S*(a[1]-fr*c)
    return A_,X/A_,Y/A_
Aw,xw,yw=geo(WP,WA,None,DIH); As,xs_,ys_=geo(SP,SA_); Af,xf,yf=geo(FP,FA,CANT); no=dict(ignorePitch=True,ignoreYaw=True,ignoreRoll=True)
w=lambda c:dict(com=c,CoLOffset=f3(c),CoPOffset=f3(c)); L=Aw/3.52
out.append(part('ELE_FtrWing','ELE Kestrel Wing','Trapezoid stealth wing with fuel, a droop slat, a flap and an aileron. Room for weapons underneath.','Aero',.6,8000,ctl(L*.62,.22,'Flap',10,deployAngle=26,**no),ctl(L*.30,.40,'Aileron',15,ignorePitch=True,ignoreYaw=True,ignoreRoll=False),ctl(L*.08,.3,'Slat',8,deployAngle=18,**no),res('LiquidFuel',110),nodes=SA((0,0,0),(-1,0,0)),drag='none',tags='wing flap aileron slat fuel',bulk='srf',handed=True,**w((xw,yw-OR['wing'][1]-.09,0))))
out.append(part('ELE_FtrFin','ELE Kestrel Fin','Leaning tail fin with a rudder.','Aero',.18,3000,ctl(Af/3.52,.30,'Rudder',22,ignorePitch=True,ignoreRoll=True,ignoreYaw=False),nodes=SA((0,0,0),(-1,0,0)),drag='none',tags='fin rudder tail',bulk='srf',handed=True,**w((xf,yf-OR['fin'][1],0))))
out.append(part('ELE_FtrStab','ELE Kestrel Tailplane','All-moving tailplane for pitch.','Aero',.2,3200,ctl(As/3.52,1,'Stab',7.5,ignorePitch=False,ignoreRoll=True,ignoreYaw=True),nodes=SA((0,0,0),(-1,0,0)),drag='none',tags='tailplane elevator',bulk='srf',handed=True,**w((xs_,ys_-OR['stab'][1],0))))
gfx=block(open(STK+'/Wheel/LandingGear/GearLarge.cfg',encoding='utf-8-sig').read().replace('\r',''),'EFFECTS')
def gear(n,t,d,mass,rad,load,brake,steer,up,side):
    b=[gfx,mod('ModuleWheelBase',wheelColliderTransformName='WheelCollider',wheelTransformName='WheelPivot',wheelType='FREE',useNewFrictionModel='true',FitWheelColliderToMesh=False,radius=rad,center='0,0,0',mass=.05,groundHeightOffset=0,TooltipTitle='Landing gear',TooltipPrimaryField='Retractable'),mod('ModuleWheelSuspension',baseModuleIndex=0,suspensionTransformName='suspensionPivot',maximumLoad=load,suspensionDistance=.34,targetPosition=.4,springRatio=20,damperRatio=6.0,useDistributedMass='true')]
    if brake: b.append(mod('ModuleWheelBrakes',baseModuleIndex=0,maxBrakeTorque=brake,brakeResponse=2))
    if steer: b.append(mod('ModuleWheelSteering',node('steeringCurve',key='0 35').replace('}','\tkey = 10 16\n\tkey = 30 4\n\tkey = 80 0.8\n}'),node('steeringMaxAngleCurve',key='0 1').replace('}','\tkey = 10 0.5\n\tkey = 30 0.12\n\tkey = 80 0.03\n}'),baseModuleIndex=0,caliperTransformName='SteeringPivot',autoSteeringAdjust='true',steeringResponse=1.5,steeringRange=35))
    b+=[mod('ModuleWheelDeployment',shieldedCanDeploy=True,baseModuleIndex=0,animationTrfName='gearAnim',animationStateName='GearMove',deployedPosition=1,deployTargetTransformName='deployTgt',TsubSys=1.0,useStandInCollider=False,fxDeploy='deploy',fxRetract='retract',fxDeployed='deployed',fxRetracted='retracted'),mod('ModuleWheelDamage',baseModuleIndex=0,stressTolerance=150000,impactTolerance=60000,deflectionMagnitude=10,deflectionSharpness=2,slipMagnitude=60,slipSharpness=2,explodeMultiplier=1,damagedTransformName='none',undamagedTransformName='none')]
    if steer: b.append(mod('ModuleELELamps'))
    return part(n,t,d,'Ground',mass,2600,*b,nodes=SA((side,up,0),(0,1,0)),tags='landing gear wheel retract',bulk='srf',crash=80,PhysicsSignificance=0)
up=lambda a,p:belly(p[0],p[1])-GZ
out+=[gear('ELE_FtrGearR','ELE Kestrel Main Gear, Right','Folds forward into the right side of the body behind its own door.',.14,MR,140,10.5,False,up(MW,MP),MP[0]-MW[0]),gear('ELE_FtrGearL','ELE Kestrel Main Gear, Left','Folds forward into the left side of the body behind its own door.',.14,MR,140,10.5,False,up(MW,MP),MW[0]-MP[0]),gear('ELE_FtrGearN','ELE Kestrel Nose Gear','Steerable twin nosewheel with a taxi light. Folds forward.',.11,NR,80,0,True,up(NW,NP),0)]
os.makedirs(G+'/Parts/Fighter',exist_ok=True); os.makedirs(G+'/Spaces/Fighter',exist_ok=True)
open(G+'/Parts/Fighter/Fighter.cfg','w',newline='\n').write('// ELE Kestrel: stealth multirole fighter. Written by blender/fighter/gen_cfg.py.\n'+'\n'.join(out))
X_,Y_,Z_=SEAT; q75=qm(ax(1,0),ax(0,75)); p0=(0,Y_+.524,Z_+.447); P=[prop('ELE_MFD',iv(p0),q75,.90)]
open(G+'/Spaces/Fighter/fighter_internal.cfg','w',newline='\n').write(node('INTERNAL',node('MODEL',model='BDArmoryAvionics/Spaces/Fighter/FtrIVA'),mod('InternalSeat',seatTransformName='SeatP',allowCrewHelmet='true',displayseatName='Pilot'),mod('InternalELEFighter'),*P,name='ELE_FtrIVA')+'\n')
T='''// ELE Kestrel fighter: BDArmory's own nose radar, copied into the nose so the plane needs no extra part.
@PART[ELE_FtrNose]:NEEDS[BDArmory]:FOR[BDArmoryAvionics]
{
	#@PART[bdRadome1]/MODULE[ModuleRadar] {}
}
@PART[ELE_FtrNose]:HAS[!MODULE[RasterPropMonitorComputer]]:NEEDS[RasterPropMonitor]:FOR[BDArmoryAvionics]
{
	MODULE
	{
		name = RasterPropMonitorComputer
	}
}
'''
open(G+'/Patches/ELE_Fighter.cfg','w',newline='\n').write(T); json.dump(dict(info=INFO,Aw=Aw,As=As,yw=yw,ys=ys_),open(H+'/info.json','w')); print('wing',round(Aw,1),'stab',round(As,1),'fin',round(Af,1),'lift y',round(yw,2),round(ys_,2))
