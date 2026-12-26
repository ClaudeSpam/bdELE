"""Writes part, interior and patch configs of the airlifter."""
import json,math,sys,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H); from shape import *; import numpy as np
G='D:/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics'; J=json.load(open(H+'/cockpit.json')); OR=json.load(open(H+'/origins.json')); STK='D:/KSP_Dev/KSP_Stock/GameData/Squad/Parts'
def ind(t,n=1): return '\n'.join(('\t'*n+l if l.strip() else l) for l in t.strip('\n').split('\n'))
def node(k,*a,**d):
    o=[k,'{']; [o.append(ind(x)) for x in a]; o+=[f'\t{p} = {v}' for p,v in d.items()]; return '\n'.join(o+['}'])
def mod(n,*a,**d): o=['MODULE','{','\tname = '+n]+[f'\t{p} = {v}' for p,v in d.items()]+[ind(x) for x in a]; return '\n'.join(o+['}'])
f3=lambda v:', '.join(f'{q:.5g}' for q in v); res=lambda n,a:node('RESOURCE',name=n,amount=a,maxAmount=a)
INFO=[]
def part(name,model,title,desc,cat,mass,cost,*body,nodes=(),tags='',rules='1,1,1,1,1',drag='default',crash=40,**k):
    INFO.append((name,mass)); h=['PART','{',f'\tname = {name}','\tmodule = Part','\tauthor = ELE','\tMODEL','\t{',f'\t\tmodel = BDArmoryAvionics/Parts/Airlifter/{model}','\t}','\trescaleFactor = 1']+[f'\t{a} = {b}' for a,b in nodes]
    h+=[f'\tattachRules = {rules}','\tTechRequired = start','\tentryCost = 0',f'\tcost = {cost}',f'\tcategory = {cat}','\tsubcategory = 0',f'\ttitle = {title}','\tmanufacturer = Enhanced Lethality Edition',f'\tdescription = {desc}',f'\ttags = stratohaul airlifter cargo plane transport c17 heavy ele {tags}',f'\tmass = {mass}',f'\tdragModelType = {drag}','\tmaximum_drag = 0.1','\tminimum_drag = 0.1','\tangularDrag = 2',f'\tcrashTolerance = {crash}','\tbreakingForce = 20000','\tbreakingTorque = 20000','\tmaxTemp = 1500','\tfuelCrossFeed = True','\tbulkheadProfiles = '+k.pop('bulk','size4, srf')]+[f'\t{a} = {b}' for a,b in k.items()]
    if 'mirrorRefAxis' in k: body=(*body,mod('ModuleELEHanded'))
    return '\n'.join(h+[ind(b) for b in body]+['}'])+'\n'
area=lambda a,b:float(np.trapezoid([wing(q)[1] for q in np.linspace(a,b,60)],np.linspace(a,b,60)))
def cen(a,b,fr=.36):
    X=np.linspace(a,b,60); c=np.array([wing(q)[1] for q in X]); y=np.array([wing(q)[0]-fr*wing(q)[1] for q in X]); return float((X*c).sum()/c.sum()),float((y*c).sum()/c.sum())
SA=lambda o,d:(('node_attach',f3((*o,*d))+', 2'),)
out=[]
hold_nodes=lambda a,b:tuple((n,v) for n,v in((('node_stack_top',f'0, {a}, 0, 0, 1, 0, 4') if a is not None else (0,0)),(('node_stack_bottom',f'0, {b}, 0, 0, -1, 0, 4') if b is not None else (0,0))) if n)
MIR=dict(mirrorRefAxis='0, 0, -1')
out.append(part('ELE_LiftNose','LiftNose','ELE Stratohaul Flight Deck','Nose of the Stratohaul heavy airlifter. Pilot, copilot, loadmaster and a relief seat upstairs with bunks and a galley; stairs lead down to a lobby with the crew door and a doorway into the hold. All of it can be walked with FreeIva. Lights, gear, flaps, ramp and tie-downs have working buttons.','Pods',7.5,48000,
 node('INTERNAL',name='ELE_LiftDeckIVA'),mod('ModuleCommand',minimumCrew=1),mod('ModuleSAS',SASServiceLevel=3),mod('ModuleELELamps'),mod('ModuleELEAutoTrim'),mod('ModuleDataTransmitter',antennaType='INTERNAL',packetInterval=1,packetSize=2,packetResourceCost=12,requiredResource='ElectricCharge',antennaPower=50000,optimumRange=25000,packetFloor='.1',packetCeiling=5),res('ElectricCharge',2500),
 nodes=hold_nodes(None,-3),tags='cockpit crew command',CrewCapacity=4,vesselType='Plane',CoMOffset='0, -0.6, 0.2',crash=25))
out.append(part('ELE_LiftHold','LiftHold','ELE Stratohaul Hold Section','Five metres of cargo hold, 7.6 m wide and 4.5 m high inside. Stack as many as you like: four take two truck-and-trailer rigs side by side with two more vehicles behind. Vehicles are tied to the floor from the flight deck, the right-click menu, or by themselves.','Structural',3.6,14000,
 mod('ModuleELETiedown',halfWidth=3.85,halfLength=2.5,floor=-2.0,height=4.6),mod('ModuleELEHoldLights'),mod('ModuleELEHoldWalk'),nodes=hold_nodes(2.5,-2.5),tags='hold bay truck vehicle'))
out.append(part('ELE_LiftHump','LiftHump','ELE Stratohaul Roof Fairing','Streamlined blisters and air scoops for the roof above the wing, with a red beacon.','Aero',.3,1200,nodes=SA((0,0,0),(0,0,1)),rules='0,1,0,1,1',bulk='srf'))
out.append(part('ELE_LiftTail','LiftTail','ELE Stratohaul Tail and Ramp','Back end of the hold with a full-width ramp. On the ground the ramp goes down until it rests on the surface; in the air it stops level for airdrops.','Structural',5.2,26000,
 mod('ModuleELERamp',levelAngle=39.5,maxAngle=62),mod('ModuleELELoadmaster'),mod('ModuleELEHoldLights'),mod('ModuleELELamps'),nodes=hold_nodes(0,None),tags='ramp door cargo bay',CoMOffset='0, -2.4, -0.4'))
lift=lambda A,**k:mod('ModuleLiftingSurface',useInternalDragModel=True,deflectionLiftCoeff=round(A/3.52,2),dragAtMaxAoA=.6,dragAtMinAoA=.0,**k)
def ctl(A,frac,tr,rng,**k): return mod('ModuleControlSurface',useInternalDragModel=True,dragCoeff=.5,deflectionLiftCoeff=round(A/3.52,2),ctrlSurfaceRange=rng,ctrlSurfaceArea=frac,actuatorSpeed=22,transformName=tr,**k)
A1=area(BW,14.6); A2=area(14.6,25.5); o=OR['wingIn']; cx,cy=cen(BW,14.6); C1=(cx-o[0],cy-o[1],0); o2=OR['wingOut']; cx,cy=cen(14.6,25.5); C2=(cx-o2[0],cy-o2[1],0); w=lambda c:dict(CoMOffset=f3(c),CoLOffset=f3(c),CoPOffset=f3(c))
out.append(part('ELE_LiftWingIn','LiftWingIn','ELE Stratohaul Inner Wing','Blended inner wing with fuel tanks and a big slotted flap. Two engines hang from each one.','Aero',5.0,21000,ctl(A1,.22,'flap',12,ignorePitch=True,ignoreRoll=True,ignoreYaw=True,deployAngle=28),res('LiquidFuel',2400),nodes=(*SA((0,0,0),(-1,0,0)),('node_stack_out',f3((o2[0]-o[0],o2[1]-o[1],-(o2[2]-o[2]),1,0,0))+', 2')),drag='none',tags='wing fuel flap',bulk='srf',**MIR,**w(C1)))
out.append(part('ELE_LiftWingOut','LiftWingOut','ELE Stratohaul Outer Wing','Outer wing with an aileron and a curled-up tip.','Aero',2.2,12000,ctl(A2,.20,'aileron',20,ignorePitch=True,ignoreYaw=True,ignoreRoll=False),mod('ModuleELELamps'),nodes=(*SA((0,0,0),(-1,0,0)),('node_stack_in','0, 0, 0, -1, 0, 0, 2')),drag='none',tags='wing aileron',bulk='srf',**MIR,**w(C2)))
out.append(part('ELE_LiftBoom','LiftBoom','ELE Stratohaul Tail Boom','One of the twin booms that carry the fins and tailplanes above the ramp.','Aero',1.1,6000,nodes=SA((0,0,.45),(0,0,1)),tags='tail boom',bulk='srf',CoMOffset='0, -3, 0',**MIR))
Af=5.0*(5.2-.56*2.9)+3; out.append(part('ELE_LiftFin','LiftFin','ELE Stratohaul Fin','Outward-leaning fin with a rudder.','Aero',.8,5200,ctl(Af,.28,'rudder',22,ignorePitch=True,ignoreRoll=True,ignoreYaw=False),nodes=SA((0,0,0),(-1,0,0)),drag='none',tags='tail fin rudder',bulk='srf',**MIR,**w((2.6,-.4,0))))
As=7.9*(4.7-.36*3.9); out.append(part('ELE_LiftStab','LiftStab','ELE Stratohaul Tailplane','Swept tailplane with an elevator.','Aero',.9,5600,ctl(As,.34,'elev',24,ignorePitch=False,ignoreRoll=True,ignoreYaw=True),nodes=SA((0,0,0),(-1,0,0)),drag='none',tags='tail elevator',bulk='srf',**MIR,**w((3.4,-1.3,0))))
eng=open(STK+'/Engine/jetEngines/jetEngineBig.cfg',encoding='utf-8-sig').read()
def block(src,start,k=0):
    i=src.index(start,k); j=src.index('{',i); d=0
    for p in range(j,len(src)):
        d+=(src[p]=='{')-(src[p]=='}')
        if d==0: break
    q=src[i:p+1].replace('\r',''); return '\n'.join(l[1:] if l.startswith('\t') else l for l in q.split('\n'))
fx=block(eng,'EFFECTS'); ek=eng.rfind('MODULE',0,eng.index('name = ModuleEnginesFX')); em=block(eng,'MODULE',ek).replace('maxThrust = 360','maxThrust = 265').replace('useEngineResponseTime = True','useEngineResponseTime = True').replace('engineAccelerationSpeed = 0.06','engineAccelerationSpeed = 0.14').replace('exhaustDamage = True','exhaustDamage = False')
out.append(part('ELE_LiftEngine','LiftEngine','ELE Stratohaul Turbofan','High-bypass turbofan on its own pylon with a thrust reverser. 265 kN and very little fuel.','Engine',2.9,24000,fx,mod('ModuleResourceIntake',node('machCurve',**{'key':'0 1 0 0'}).replace('}','\tkey = 1.5 0.8 0 0\n\tkey = 2.5 0.3 0 0\n}'),resourceName='IntakeAir',checkForOxygen='true',area=.03,intakeSpeed=30,intakeTransformName='Intake'),em,res('IntakeAir',3.4),
 mod('ModuleAnimateGeneric',animationName='Reverser',startEventGUIName='Reverse thrust',endEventGUIName='Forward thrust',actionGUIName='Toggle reverse thrust',defaultActionGroup='Custom05',layer=1),mod('FXModuleAnimateThrottle',animationName='FanSpin',responseSpeed=.05,layer=2,dependOnEngineState=True,dependOnThrottle=True,weightOnOperational=True,affectTime='false',baseAnimSpeed=.6,baseAnimSpeedMult=6,playInEditor=False,animWrapMode=2),mod('ModuleAlternator',node('RESOURCE',name='ElectricCharge',rate=14)),
 nodes=SA((0,-1.2,-1.9),(0,0,-1)),tags='jet engine turbofan propulsion reverse',bulk='srf'))
out.append(part('ELE_LiftSponson','LiftSponson','ELE Stratohaul Gear Pod','Pod along the lower edge of the hold that houses the main landing gear and an auxiliary power unit.','Aero',1.3,5200,res('ElectricCharge',800),mod('ModuleGenerator',node('OUTPUT_RESOURCE',name='ElectricCharge',rate=3),isAlwaysActive='true'),nodes=SA((-1.0+.3,0,0),(-1,0,0)),tags='gear pod sponson',bulk='srf',**MIR))
gear0=open(STK+'/Wheel/LandingGear/GearLarge.cfg',encoding='utf-8-sig').read(); gfx=block(gear0,'EFFECTS')
def gear(n,m,t,d,mass,cost,load,dist,brake,up,steer,lamp):
    b=[gfx,mod('ModuleWheelBase',wheelColliderTransformName='WheelCollider',wheelTransformName='WheelPivot',wheelType='FREE',useNewFrictionModel='true',FitWheelColliderToMesh=False,radius=.55,center='0,0,0',mass=.3,groundHeightOffset=0,TooltipTitle='Landing gear',TooltipPrimaryField='Retractable'),
     mod('ModuleWheelSuspension',baseModuleIndex=0,suspensionTransformName='suspensionPivot',maximumLoad=load,suspensionDistance=dist,targetPosition=.5,springRatio=22,damperRatio=1.4,useDistributedMass='true')]
    if brake: b.append(mod('ModuleWheelBrakes',baseModuleIndex=0,maxBrakeTorque=brake,brakeResponse=2))
    if steer: b.append(mod('ModuleWheelSteering',node('steeringCurve',key='0 42').replace('}','\tkey = 10 20\n\tkey = 30 5\n\tkey = 80 1\n}'),node('steeringMaxAngleCurve',key='0 1').replace('}','\tkey = 10 0.5\n\tkey = 30 0.12\n\tkey = 80 0.03\n}'),baseModuleIndex=0,caliperTransformName='SteeringPivot',autoSteeringAdjust='true',steeringResponse=1.5,steeringRange=42))
    b+=[mod('ModuleWheelDeployment',shieldedCanDeploy=True,baseModuleIndex=0,animationTrfName='gearAnim',animationStateName='GearMove',deployedPosition=1,deployTargetTransformName='deployTgt',TsubSys=1.0,useStandInCollider=False,fxDeploy='deploy',fxRetract='retract',fxDeployed='deployed',fxRetracted='retracted'),mod('ModuleWheelDamage',baseModuleIndex=0,stressTolerance=200000,impactTolerance=60000,deflectionMagnitude=10,deflectionSharpness=2.0,slipMagnitude=60,slipSharpness=2.0,explodeMultiplier=1.0)]
    if lamp: b.append(mod('ModuleELELamps'))
    return part(n,m,t,d,'Ground',mass,cost,*b,nodes=SA((0,up,0),(0,1,0)),tags='wheel landing gear retract',bulk='srf',crash=120,PhysicsSignificance=0)
out.append(gear('ELE_LiftGearMain','LiftGearMain','ELE Stratohaul Main Gear','Heavy retractable leg with three wide tyres and strong brakes, made for rough strips. Place it under the gear pods.',.9,7000,500,.30,75,1.12,False,False))
out.append(gear('ELE_LiftGearNose','LiftGearNose','ELE Stratohaul Nose Gear','Retractable twin nosewheel with steering and a taxi light.',.6,5000,350,.30,15,1.0,True,True))
os.makedirs(G+'/Parts/Airlifter',exist_ok=True); os.makedirs(G+'/Spaces/Airlifter',exist_ok=True)
open(G+'/Parts/Airlifter/Airlifter.cfg','w',newline='\n').write('// ELE Stratohaul: heavy airlifter in separate parts. Written by blender/airlifter/gen_cfg.py.\n'+'\n'.join(out))
# ---------------- interiors
def qm(a,b): x1,y1,z1,w1=a; x2,y2,z2,w2=b; return(w1*x2+x1*w2+y1*z2-z1*y2,w1*y2-x1*z2+y1*w2+z1*x2,w1*z2+x1*y2-y1*x2+z1*w2,w1*w2-x1*x2-y1*y2-z1*z2)
ax=lambda k,d:tuple(math.sin(math.radians(d)/2) if i==k else 0 for i in range(3))+(math.cos(math.radians(d)/2),)
iv=lambda v,oy=3:(-v[0],v[2],-(v[1]-oy)); prop=lambda n,p,q,s=1,*a:node('PROP',*a,name=n,position=f3(p),rotation=f3(q),scale=f3(s if isinstance(s,tuple) else (s,)*3))
z0=FD+.50; S0=[('ELE_MFD_WALL_CAM',(-1.47,5.83,z0),0,.95),('ELE_MFD',(-1.06,5.83,z0),0,.95),('ELE_MFD',(-.60,5.83,z0),0,.95),('ELE_MFD',(.60,5.83,z0),0,.95),('ELE_MFD',(1.06,5.83,z0),0,.95),('ELE_MFD_WALL_RDR',(1.47,5.83,z0),0,.95),('ELE_MFD_WALL_CAM',(-2.17,2.62,FD+.59),-90,.92),('ELE_MFD',(-2.17,3.05,FD+.59),-90,.92),('ELE_MFD_WALL_RDR',(-2.17,3.48,FD+.59),-90,.92)]
P=[prop(n,iv(p),qm(ax(1,yw),ax(0,75)),s) for n,p,yw,s in S0]; seats=dict(SeatPilot='Pilot',SeatCopilot='Copilot',SeatLoad='Loadmaster',SeatRelief='Relief crew')
I=node('INTERNAL',node('MODEL',model='BDArmoryAvionics/Spaces/Airlifter/LiftDeckIVA'),*[mod('InternalSeat',seatTransformName=s[0],allowCrewHelmet='true',displayseatName=seats[s[0]]) for s in J['seats']],mod('InternalELEAirlifter'),*P,name='ELE_LiftDeckIVA')
for n in('Hold','Tail'): I+='\n'+node('INTERNAL',node('MODEL',model=f'BDArmoryAvionics/Spaces/Airlifter/Lift{n}IVA'),name=f'ELE_Lift{n}IVA')
open(G+'/Spaces/Airlifter/airlifter_internal.cfg','w',newline='\n').write(I+'\n')
def swap(n,i,to,p,yw,tilt,s): return node(f'@PROP[{n}],{i}',**{'@name':to,'@position':f3(iv(p)),'@rotation':f3(qm(ax(1,yw),ax(0,tilt))),'@scale':f3((s,)*3)})
# the numbers count what is still called that name, so go from the last one back
rpm=[swap('ELE_MFD',4,'ELE_RPM_LOADMASTER',(-2.17,3.05,FD+.59),-90,-15,.74),swap('ELE_MFD',3,'ELE_RPM_PILOT',(1.06,5.83,z0),0,-15,.74),swap('ELE_MFD',1,'ELE_RPM_PILOT',(-1.06+.46,5.83,z0),0,-15,.74)]
alc=[swap('ELE_MFD',1,'ELE_ALCOR_MFD',(.60,5.83,z0),0,-15,.92)]
crewx=O((CREWD[0]+CREWD[1])/2,264)[0]; hatch=lambda p,q,a,s=(.8,.05,.8):prop('FreeIva_Hatch_Invisible_Handle',p,q,s,mod('HatchConfig',airlockName=a))
fi=lambda n,*a:f'@INTERNAL[{n}]:NEEDS[FreeIva]:FOR[BDArmoryAvionics]\n'+node('X',mod('InternalModuleFreeIva',shellColliderName='shellCollider'),*a)[2:]
T='// ELE Stratohaul airlifter: screens from other mods, and walking with FreeIva. Written by blender/airlifter/gen_cfg.py.\n@INTERNAL[ELE_LiftDeckIVA]:NEEDS[RasterPropMonitor]:AFTER[BDArmoryAvionics]\n'+node('X',*rpm)[2:]+'\n@INTERNAL[ELE_LiftDeckIVA]:NEEDS[RasterPropMonitor&ASET]:FOR[zzELE]\n'+node('X',*alc)[2:]
T+='\n@PART[ELE_LiftNose]:HAS[!MODULE[RasterPropMonitorComputer]]:NEEDS[RasterPropMonitor]:FOR[BDArmoryAvionics]\n'+node('X',mod('RasterPropMonitorComputer'))[2:]+'\n@PART[ELE_LiftNose|ELE_LiftHold|ELE_LiftTail]:NEEDS[FreeIva]:FOR[BDArmoryAvionics]\n'+node('X',mod('ModuleFreeIva'))[2:]
for n in('Hold','Tail'): T+=f'\n@PART[ELE_Lift{n}]:NEEDS[FreeIva]:FOR[BDArmoryAvionics]\n'+node('X',node('INTERNAL',name=f'ELE_Lift{n}IVA'))[2:]
T+='\n'+fi('ELE_LiftDeckIVA',hatch((-crewx-.14,-1.35,-(2.38-3)),(0,0,.7071068,.7071068),'airlockCrew'))+'\n'+fi('ELE_LiftHoldIVA')+'\n'+fi('ELE_LiftTailIVA',hatch((0,-1.3,.68),(-.7071068,0,0,.7071068),'airlockRamp',(2.4,.05,1.4)))+'\n'
T+='''
// the tall truck radar folds flat so the rig fits in the hold
@PART[scanLockRadar1]:NEEDS[BDArmory]:FOR[BDArmoryAvionics]
{
	MODULE
	{
		name = ModuleELEFoldRadar
	}
}
'''
open(G+'/Patches/ELE_Airlifter.cfg','w',newline='\n').write(T.replace('\nX\n','\n'))
json.dump(dict(mass=dict(INFO),lift=dict(wingIn=[A1/3.52,C1],wingOut=[A2/3.52,C2],stab=[As/3.52,(3.4,-1.3,0)])),open(H+'/info.json','w')); print('areas',round(A1,1),round(A2,1),round(Af,1),round(As,1),'crew door x',round(crewx,2))
