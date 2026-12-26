"""Shared part, patch, interior and craft writer for the two fighters. Each plane passes one settings dict."""
import json,math,os; from types import SimpleNamespace as NS
BL='D:/KSP_Dev/blender/'; S_='D:/KSP_Dev/bdELE/BDArmoryAvionics'; G=S_+'/GameData/BDArmoryAvionics'; STK='D:/KSP_Dev/KSP_Stock/GameData/Squad/Parts'
A=open(BL+'airlifter/gen_cfg.py').read(); g_=dict(math=math,json=json,os=os); exec(A[A.index('def ind('):A.index('INFO=[]')],g_); exec(A[A.index('def block('):A.index('fx=block')],g_); exec(A[A.index('def qm('):A.index('z0=FD')].replace('oy=3','oy=0'),g_)
ind,node,mod,f3,res,block,qm,ax,iv,prop=[g_[k] for k in('ind','node','mod','f3','res','block','qm','ax','iv','prop')]
def plan(rows,k=.36):
    """area of one side, and where its push acts: span station and y"""
    n=200; s0,s1=rows[0][0],rows[-1][0]; a=x=y=0; L=lambda s,i:next(p[i]+(q[i]-p[i])*(s-p[0])/(q[0]-p[0]) for p,q in zip(rows,rows[1:]) if s<=q[0]+1e-9)
    for i in range(n): s=s0+(i+.5)/n*(s1-s0); c=L(s,1)-L(s,2); a+=c; x+=c*s; y+=c*(L(s,1)-k*c)
    return a*(s1-s0)/n,x/a,y/a
def inner(b): return b[b.index('{')+1:b.rindex('}')]
def engines(dry,wet,T):
    if T['twin'] or T.get('ab',1):
        e=open(STK+'/Engine/jetEngines/jetEngineAfterBurning.cfg',encoding='utf-8-sig').read().replace('\r',''); fx=block(e,'EFFECTS'); mm=block(e,'MODULE',e.rindex('MODULE',0,e.index('name = MultiModeEngine')))
        d=block(e,'MODULE',e.rindex('MODULE',0,e.index('engineID = Dry'))); w=block(e,'MODULE',e.rindex('MODULE',0,e.index('engineID = Wet'))); assert 'maxThrust = 85' in d and 'maxThrust = 130' in w
        return fx,[mm]+[t.replace('exhaustDamage = True','exhaustDamage = False') for t in(d.replace('maxThrust = 85',f'maxThrust = {dry}'),w.replace('maxThrust = 130',f'maxThrust = {wet}'))]
def flap(L,frac,tr,rng,at,tilt=0,**k): return mod('ModuleELEFlap',useInternalDragModel=True,dragCoeff=.6,deflectionLiftCoeff=round(L,3),ctrlSurfaceRange=rng,ctrlSurfaceArea=frac,actuatorSpeed=60,transformName=tr,seat='seat'+tr,at=f3(at),tilt=tilt,**k)
def wheel(g,rad,load,brake,steer):
    I='@@'+g; b=[mod('ModuleWheelBase',wheelColliderTransformName='WheelCollider'+g,wheelTransformName='WheelPivot'+g,wheelType='FREE',useNewFrictionModel='true',FitWheelColliderToMesh=False,radius=rad,center='0,0,0',mass=.05,groundHeightOffset=0,TooltipTitle='Landing gear',TooltipPrimaryField='Retractable'),
     mod('ModuleWheelSuspension',baseModuleIndex=I,suspensionTransformName='suspensionPivot'+g,maximumLoad=load,suspensionDistance=.20,targetPosition=.4,springRatio=20,damperRatio=6.0,useDistributedMass='true')]
    if brake: b.append(mod('ModuleWheelBrakes',baseModuleIndex=I,maxBrakeTorque=brake,brakeResponse=2))
    if steer: b.append(mod('ModuleWheelSteering',node('steeringCurve',key='0 35').replace('}','\tkey = 10 16\n\tkey = 30 4\n\tkey = 80 0.8\n}'),node('steeringMaxAngleCurve',key='0 1').replace('}','\tkey = 10 0.5\n\tkey = 30 0.12\n\tkey = 80 0.03\n}'),baseModuleIndex=I,caliperTransformName='SteeringPivot'+g,autoSteeringAdjust='true',steeringResponse=1.5,steeringRange=35))
    return b+[mod('ModuleWheelDeployment',shieldedCanDeploy=True,baseModuleIndex=I,animationTrfName='gearAnim'+g,animationStateName='GearMove'+g,deployedPosition=1,deployTargetTransformName='deployTgt'+g,TsubSys=1.0,useStandInCollider=False,fxDeploy='deploy',fxRetract='retract',fxDeployed='deployed',fxRetracted='retracted'),
     mod('ModuleWheelDamage',baseModuleIndex=I,stressTolerance=150000,impactTolerance=60000,deflectionMagnitude=10,deflectionSharpness=2,slipMagnitude=60,slipSharpness=2,explodeMultiplier=1,damagedTransformName='none',undamagedTransformName='none')]
an=lambda n,a,b,c,**k:mod('ModuleAnimateGeneric',animationName=n,startEventGUIName=a,endEventGUIName=b,actionGUIName=c,**{'allowDeployLimit':'false',**k})
def number(t):
    n=-1; at={}
    for l in t.split('\n'):
        if l=='\tMODULE': n+=1
        if l.strip().startswith('wheelColliderTransformName'): at[l.split('WheelCollider')[-1].strip()]=n
    for g,k in at.items(): t=t.replace('@@'+g+'\n',f'{k}\n')
    assert '@@' not in t; print('wheels at',at,'modules',n+1); return t
def make(T):
    R=json.load(open(BL+T['src']+'/rig.json')); N=T['name']; P_='ELE_'+N; pl=R['plan']; Aw,xw,yw=plan(pl['wing']); As,xs,ys=plan(pl['stab']); Af,xf,yf=plan(pl['fin']); nf=2 if pl['cant'] else 1; LW=Aw/3.52*T.get('lift',1); ca=math.radians(pl['cant']); p=lambda x,y,z,q:(q*x,y,-z); ALL=dict(ignorePitch=True,ignoreYaw=True,ignoreRoll=True); SURF=[]; hm=lambda g:[(a+b)/2 for a,b in zip(*R['hinge'][g][:2])]
    for q,sd in((1,'R'),(-1,'L')):
        c=p(xw,yw-.09,pl['wingz'],q); a=hm('AileronR')
        SURF+=[flap(LW*.62,.22,'Flap'+sd,10,c,deployAngle=26,**ALL),flap(LW*.30,.40,'Aileron'+sd,T.get('ail',15),p(a[0],yw-.09,a[2],q),ignorePitch=True,ignoreYaw=True,ignoreRoll=False),flap(LW*.08,.3,'Slat'+sd,8,c,deployAngle=18,**ALL),flap(As/3.52,1,'Stab'+sd,T.get('stab',7.5),p(xs,ys,pl['stabz'],q),ignorePitch=False,ignoreRoll=True,ignoreYaw=True)]
        if nf==2: SURF.append(flap(Af/3.52,.30,'Rudder'+sd,22,p(pl['finroot'][0]+xf*math.sin(ca),yf,pl['finroot'][1]+xf*math.cos(ca),q),90-pl['cant'],ignorePitch=True,ignoreRoll=True,ignoreYaw=False))
    if nf==1: SURF.append(flap(Af/3.52,.28,'Rudder',22,p(0,yf,pl['finroot'][1]+xf,1),90,ignorePitch=True,ignoreRoll=True,ignoreYaw=False))
    body=T['bodylift']; Lt=2*LW+body[0]+2*As/3.52; YL=(2*LW*(yw-.09)+body[0]*body[1]+2*As/3.52*ys)/Lt; CM=T['com']; wm=R['gear']; W,Nw=wm['MR']['W'],wm['N']['W']
    fx,eng=engines(T['dry'],T['wet'],T); gfx=block(open(STK+'/Wheel/LandingGear/GearLarge.cfg',encoding='utf-8-sig').read().replace('\r',''),'EFFECTS'); EFX='EFFECTS\n{'+inner(fx).rstrip()+'\n'+inner(gfx).strip('\n')+'\n}\n'
    intake=mod('ModuleResourceIntake',node('machCurve',key='0 1 0 0').replace('}','\tkey = 1.5 0.95 0 0\n\tkey = 2.5 0.79 0 0\n\tkey = 4 0.5 0 0\n}'),resourceName='IntakeAir',checkForOxygen='true',area=T['air'],intakeSpeed=15,intakeTransformName='Intake')
    pilot=mod('BDModulePilotAI',**{**dict(steerMult=9,steerKiAdjust=.3,steerDamping=5,defaultAltitude=2500,minAltitude=500,maxSpeed=430,takeOffSpeed=75,minSpeed=95,strafingSpeed=150,idleSpeed=230,cornerSpeed=165,maxSteer=1,lowSpeedSwitch=120,maxSteerAtMaxSpeed=.7,maxBank=180,maxAllowedGForce=9,maxAllowedAoA=22,postStallAoA=22,ImmelmannTurnAngle=30,controlSurfaceDeploymentTime=2,vesselCollisionAvoidanceLookAheadPeriod=3,extendDistanceAirToAir=2000,turnRadiusTwiddleFactorMin=2,turnRadiusTwiddleFactorMax=3,allowRamming=False,allowRammingGroundTargets=False,canExtend=True,evasionThreshold=60),**T.get('ai',{})})
    M=T['mass']
    B=[intake,an('CanopyOpen','Open canopy','Close canopy','Toggle canopy',defaultActionGroup='Custom01',layer=1),an('PortDoor','Open tanker port','Close tanker port','Toggle tanker port',allowManualControl='true',layer=2),*([an('NoseOpen','Open nose','Close nose','Toggle nose',defaultActionGroup='Custom03',layer=3)] if 'Nose' in R['hinge'] else []),mod('ModuleELECrewView',seatA=f3((0,R['cab']['sy'],R['cab']['sz'])),seatB=f3((0,*(R['cab'].get('seat2') or (0,0)))),tint=f3(T.get('tint',(.16,.21,.24))),sheet=T.get('sheet',.20)),node('INTERNAL',name=f'ELE_{N}IVA'),mod('ModuleCommand',minimumCrew=1),mod('ModuleSAS',SASServiceLevel=3),mod('ModuleReactionWheel',node('RESOURCE',name='ElectricCharge',rate=.4),PitchTorque=8,YawTorque=8,RollTorque=8),
     mod('ModuleDataTransmitter',antennaType='INTERNAL',packetInterval=1,packetSize=2,packetResourceCost=12,requiredResource='ElectricCharge',antennaPower=50000,optimumRange=25000,packetFloor='.1',packetCeiling=5),
     mod('ModuleELELimiter',range=T.get('stab',7.5),slow=235),mod('ModuleELEGroups',set='ModuleELEFlap:ActionToggle:Custom04:Flap;ModuleELEFlap:ActionToggle:Custom04:Slat;MultiModeEngine:ModeAction:Custom02'),
     mod('ModuleLiftingSurface',useInternalDragModel=False,deflectionLiftCoeff=body[0],dragAtMaxAoA=.1,dragAtMinAoA=.0),*SURF,EFX,*eng,mod('ModuleGimbal',gimbalTransformName='Gimbal',gimbalRange=T.get('gimbal',3),gimbalResponseSpeed=8,useGimbalResponseSpeed='true'),*[mod('ModuleAlternator',node('RESOURCE',name='ElectricCharge',rate=r),engineName=n) for n,r in(('Wet',10),('Dry',8))],
     *wheel('MR',wm['MR']['R'],T['load'],10.5,False),*wheel('ML',wm['ML']['R'],T['load'],10.5,False),*wheel('N',wm['N']['R'],T['load']*.6,0,True),mod('ModuleELELamps'),
     mod('MissileFire'),mod('RadarWarningReceiver',omniDetection='true',fieldOfView=360),mod('ModuleWingCommander'),pilot,mod('ModuleTargetingCamera',cameraTransformName='camTransform',eyeHolderTransformName='eyeHolderTransform',zoomFOVs='40,15.6,7.96,4,2,1.001,0.751,0.3756',gimbalLimit=130,rollCameraModel='false',traverseRate=180),
     mod('ModuleECMJammer',alwaysOn='false',resourceDrain=5,resourceName='ElectricCharge',jammerStrength=T.get('jam',500),lockBreaker='true',lockBreakerStrength=T.get('jam',500)*.7,rcsReduction='false',rcsReductionFactor=0,cooldownInterval=-1),
     mod('CMDropper',countermeasureType='flare',ejectTransformName='cmTransform',ejectVelocity=40),mod('CMDropper',countermeasureType='chaff',ejectTransformName='cmTransform',ejectVelocity=5),
     mod('FuelProbe',fuelType='LiquidFuel',DrainSpeed=70),mod('IsAARSpart',ShowLog='false',Broken='false'),mod('ModuleELEReceiver'),mod('HitpointTracker',maxHitPoints=T['hp'],ArmorThickness=10,maxSupportedArmor=50),
     node('DRAG_CUBE',procedural=False,cube=T['cube']),res('ElectricCharge',800),res('IntakeAir',8),res('LiquidFuel',T['fuel']),res('CMFlare',60),res('CMChaff',60),res('20x102Ammo',T['ammo'])]
    kw=dict(rescaleFactor=1,**{f'node_stack_pylon{i+1}':f3((x,y,-z,0,0,1))+', 0' for i,(x,y,z) in enumerate(R['nodes'])},attachRules='1,1,1,1,1',TechRequired='start',entryCost=0,cost=T['cost'],category='Pods',subcategory=0,title='ELE '+N,manufacturer='Enhanced Lethality Edition',description=T['desc'],tags='ele fighter jet multirole cockpit crew command engine afterburner weapons intake fuel ai manager radar gun gear wing camera one piece '+T['tags'],mass=M,dragModelType='default',maximum_drag=.1,minimum_drag=.1,angularDrag=2,crashTolerance=25,breakingForce=20000,breakingTorque=20000,maxTemp=2200,skinMaxTemp=2600,fuelCrossFeed=True,bulkheadProfiles='srf',CrewCapacity=2 if R['cab'].get('seat2') else 1,vesselType='Plane',CoMOffset=f3((0,CM,0)),CoLOffset=f3((0,body[1],0)),CoPOffset=f3((0,T['cop'],0)))
    txt=node('PART',node('MODEL',model=f'BDArmoryAvionics/Parts/{N}/{N}'),*B,name=P_,module='Part',author='ELE',**kw)+'\n'
    os.makedirs(f'{G}/Parts/{N}',exist_ok=True); os.makedirs(f'{G}/Spaces/{N}',exist_ok=True); open(f'{G}/Parts/{N}/{N}.cfg','w',newline='\n').write(f'// ELE {N}, the whole plane in one part. Written by blender/{T["src"]}/gen_cfg.py.\n'+number(txt))
    J=json.load(open(BL+T['src']+'/cockpit.json')) if os.path.exists(BL+T['src']+'/cockpit.json') else dict(scr=[])
    MF=[prop(n,iv(c),q,s) for n,c,q,s in J['scr']]
    open(f'{G}/Spaces/{N}/{N}_internal.cfg','w',newline='\n').write(node('INTERNAL',node('MODEL',model=f'BDArmoryAvionics/Spaces/{N}/{N}IVA'),mod('InternalSeat',seatTransformName='SeatP',allowCrewHelmet='true',displayseatName='Pilot'),*([mod('InternalSeat',seatTransformName='SeatB',allowCrewHelmet='true',displayseatName='Weapons officer')] if J.get('seat2') else []),mod('InternalELEFighter',stickTurn=12,throttleTravel=.10),*MF,name=f'ELE_{N}IVA')+'\n')
    open(f'{G}/Patches/ELE_{N}.cfg','w',newline='\n').write('''// ELE @N@ in one part. The radar, the infrared search, the gun and the refuelling come from BDArmory and AARS, so the plane needs no extra parts.
@PART[ELE_@N@]:NEEDS[BDArmory]:FOR[BDArmoryAvionics]
{
	#@PART[bdRadome1]/MODULE[ModuleRadar] {}
	#@PART[bahaIRSTpod]/MODULE[ModuleIRST] {}
	#@PART[bahaHiddenVulcan]/MODULE[ModuleWeapon] {}
	@MODULE[ModuleRadar]
	{
		@radarName = @N@ radar
		!rotationTransformName = delete
		%multiLockFOV = 110
		%maxLocks = @K@
		%canTrackWhileScan = true
		%resourceDrain = 1.6
	}
	@MODULE[ModuleIRST]
	{
		@IRSTName = @N@ nose sensor
	}
}
@PART[ELE_@N@]:HAS[!MODULE[RasterPropMonitorComputer]]:NEEDS[RasterPropMonitor]:FOR[BDArmoryAvionics]
{
	MODULE
	{
		name = RasterPropMonitorComputer
	}
}
@PART[ELE_@N@]:NEEDS[!AARS]:FOR[BDArmoryAvionics]
{
	!MODULE[FuelProbe] {}
	!MODULE[IsAARSpart] {}
}
'''.replace('@N@',N).replace('@K@',str(T.get('locks',4))))
    print(f'{N}: mass {M} t + fuel {T["fuel"]*.005:.1f} t, balance {CM}, lift centre {YL:.2f}, margin {CM-YL:.2f} m, nose load {(CM-W[1])/(Nw[1]-W[1])*100:.0f} %, wing 2x{Aw:.1f} at {yw:.2f} stab 2x{As:.1f} at {ys:.2f} fin {nf}x{Af:.1f} at {yf:.2f}')
    craft(T,R)
def craft(T,R):
    """the bare plane and an armed one: missiles hang by their own top nodes under the rails"""
    import sys; sys.path.insert(0,BL+'truck'); from rigs import block as cb; N=T['name']; full='ELE.'+N; UPY=-R['gnd']; r2=math.sqrt(.5); Id=T['id']
    for title,text,arm in((f'ELE {N}',T['ctext'],()),(f'ELE {N} Armed',T['ctext']+' '+T['atext'],T['arm'])):
        links=[]; att=[]; extra=[]
        for i,(k,part,nd) in enumerate(arm):
            x,y,z=R['nodes'][k-1]; pid=Id+500+i; links.append(f'{part}_{pid}'); att.append((f'pylon{k}',f'{part}_{pid}')); p=(x-nd[0],y-nd[2],z-nd[1]); extra.append(cb(pid,part,(p[0],p[2]+UPY,p[1]),(0,0,0,1),att=[('top',f'{full}_{Id}')]))
        head=f'ship = {title}\nversion = 1.12.5\ndescription = {text}\ntype = SPH\nsize = {T["size"]}\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Plane\n'
        open(f'{S_}/Ships/SPH/{title}.craft','w',newline='\n').write(head+cb(Id,full,(0,UPY,0),(r2,0,0,r2),links,att)+''.join(extra))
    print('craft ok')
