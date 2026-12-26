"""Writes both submarines' parts, interiors, weapons and FreeIva patch."""
import json,math,sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from slines import *
G='D:/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics'
ind=lambda t,n=1:'\n'.join(('\t'*n+l if l.strip() else l) for l in t.strip('\n').split('\n'))
def node(k,*a,**d): return '\n'.join([k,'{']+[f'\t{p} = {v}' for p,v in d.items()]+[ind(x) for x in a if x]+['}'])
mod=lambda n,*a,**d:node('MODULE',*a,**{'name':n,**d}); f3=lambda v:', '.join(f'{q:.5g}' for q in v); res=lambda n,a:node('RESOURCE',name=n,amount=a,maxAmount=a)
curve=lambda n,*k:'\n'.join([n,'{']+[f'\tkey = {a} {b}' for a,b in k]+['}'])
MT,MM=1.45,19.; LOAD={'Sail':dict(A=26.,B=48.)}; SHARE=.86
def masses(K):
    """Each section weighs what floats the boat level at her waterline, minus what is carried in it."""
    s=Sub(K); o={}
    for n,(a,b) in zip(('Bow','Hull','Stern'),zip(s.cut,s.cut[1:])): V,y,z=s.vol(b,a); o[n]=[V*SHARE,y,V]
    cell=len(s.cells)*(1.25 if K=='A' else MM); o[s.cell_part][0]-=cell; o['Bow'][0]-=4*MT+12*0; o['Hull'][0]-=LOAD['Sail'][K]; return s,o
def part(K,name,title,desc,mass,cost,*body,nodes=(),tags='',rules='1,1,1,1,1',cat='none',bda=None,crash=80,model=None,**k):
    h=dict(name=f'ELE_Sub{K}{name}',module='Part',author='ELE',rescaleFactor=1,**dict(nodes),attachRules=rules,TechRequired='start',entryCost=0,cost=cost,category=cat,subcategory=0,title=title,manufacturer='Enhanced Lethality Edition',description=desc,tags='submarine sub navy boat ele '+tags,mass=round(float(mass),2),dragModelType='default',maximum_drag=.1,minimum_drag=.1,angularDrag=1,crashTolerance=crash,breakingForce=900000,breakingTorque=900000,maxTemp=2600,maxPressure=40000,buoyancy=0,bulkheadProfiles='size4, srf')
    if bda: h['bdacategory']=bda
    h.update(k); return node('PART:NEEDS[BDArmory]',node('MODEL',model='BDArmoryAvionics/Parts/Submarine/'+(model or f'Sub{K}{name}')),*[b for b in body if b],**h)
son=dict(rwrThreatType=6,showDirectionWhileScan='true',canScan='true',canReceiveRadarData='true',radarGroundClutterFactor=1,rotationTransformName='shaft',omnidirectional='true')
out=[]; INT=[]; FI=[]
for K in 'AB':
    s,m=masses(K); k=s.R/4.6; N='Stiletto' if K=='A' else 'Leviathan'; kind='attack' if K=='A' else 'ballistic missile'; J=json.load(open(f'{H}/int_{K}.json')); E=json.load(open(f'{H}/ext_{K}.json')); zcm=-.52*k; wl=s.float_(SHARE)[0]
    for n,(a,b) in zip(('Bow','Hull','Stern'),zip(s.cut,s.cut[1:])):
        o=s.org[n]; ys=np.linspace(a,b,13 if n!='Hull' else 9); fr='|'.join(f'{y-o[1]:.3f}:'+';'.join(f'{x:.2f},{z:.2f}' for x,z in s.half(y-(1e-3 if y==s.cut[0] else 0))) for y in ys)
        nd=([] if n=='Bow' else [('node_stack_top',f'0, {a-o[1]:g}, 0, 0, 1, 0, 6')])+([] if n=='Stern' else [('node_stack_bottom',f'0, {b-o[1]:g}, 0, 0, -1, 0, 6')]); ex=[mod('ModuleELEShipHull',frames=fr),mod('ModuleELEBallast')]
        if s.cell_part==n: d=4.3 if K=='A' else s.cell_d; nd+=[(f'node_stack_cell{i+1}',f'{x:g}, {y-o[1]:g}, {-(s.ztop(y)-d):.4g}, 0, 0, -1, 0') for i,(x,y) in enumerate(s.cells)]; ex+=[mod('ModuleELEVLS',cells=len(s.cells),sideways='true',openAngle=100,openTime=.9 if K=='A' else 1.8,clearTime=7,gasSpeed=26)]
        if n=='Bow':
            nd+=[(f'node_stack_tube{i+1}',f'{x:g}, {tuby(s,x,z)-o[1]:.4g}, {-z:g}, 0, 1, 0, 0') for i,(x,z) in enumerate(s.tubes())]
            ex+=[mod('ModuleELESubTubes',reload=34),mod('ModuleMissileMagazine',MissileName='ELE.SubTorpedo',loadedMissileName='Riptide',ammoCount=sum(m[1]=='mTorp' for m in J['mov']),maxAmmo=20,AccountForAmmo='false'),
             mod('ModuleRadar',curve('radarDetectionCurve',(0,0),(6,0),(14,8),(28,40)),curve('radarLockTrackCurve',(0,0),(5,3),(14,14),(28,60)),radarName=f'{N} Active Sonar',resourceDrain=1.5,sonarType=1,directionalFieldOfView=300,scanRotationSpeed=120,multiLockFOV=30,maxLocks=4,canLock='true',canTrackWhileScan='true',**son)]
            t,dd='Bow',f'Bow of the {N}: active sonar behind the nose, four tubes for Riptide heavy torpedoes with {sum(m[1]=='mTorp' for m in J['mov'])} more on the racks'+(', and eight upright cells for Longbow cruise missiles.' if K=='A' else '.')
        if n=='Hull':
            seats={'SeatHelm':'Helm','SeatDive':'Diving officer, helm','SeatCaptain':'Captain','SeatSonar1':'Sonar 1','SeatSonar2':'Sonar 2','SeatWeapon1':'Weapons 1','SeatWeapon2':'Weapons 2','SeatEngine1':'Engine room 1','SeatEngine2':'Engine room 2'}
            ex+=[node('INTERNAL',name=f'ELE_Sub{K}IVA'),mod('ModuleCommand',minimumCrew=1),mod('ModuleSAS',SASServiceLevel=3),mod('ModuleELESubControl',deckDepth=round(wl,2),periscopeDepth=12 if K=='A' else 15.5,testDepth=350,crushDepth=480,planeArea=16 if K=='A' else 42,planeArm=26 if K=='A' else 40,quiet=1 if K=='A' else .8),mod('ModuleELEBattleStations'),mod('ModuleELESubInside'),mod('ModuleELESubSpray',bow=round(s.cut[0]-o[1]-2,1),stern=round(s.cut[3]-o[1]+2,1),half=round(s.R*.9,2),top=round(s.R*s.top if False else s.ztop(o[1]),2)),mod('ModuleELEShipyard',aboveWater=round(-wl,2),minDepth=260),
             mod('ModuleDataTransmitter',antennaType='INTERNAL',packetInterval=.6,packetSize=2,packetResourceCost=12,antennaPower=50000,optimumRange=25000),res('ElectricCharge',30000),mod('ModuleGenerator',node('OUTPUT_RESOURCE',name='ElectricCharge',rate=90),isAlwaysActive='true')]
            t,dd='Pressure Hull',f'The {N}\'s whole inside in one piece, three decks to walk through: control room with periscopes and seven posts, torpedo room, bunks, mess, wardroom, '+('' if K=='A' else 'a hall with sixteen missile tubes, ')+'reactor passage and engine room. Order a depth from its menu, or push and pull the nose with W and S.'
        if n=='Stern':
            ex+=[mod('ModuleELEShipDrive',shaft=f3((0,s.cut[3]+1.2-o[1],0)),rudderAt=f3((0,E['tail'][1]-o[1],0)),rudderArea=20 if K=='A' else 46,maxThrust=1500 if K=='A' else 3000,powerMW=26 if K=='A' else 40,fuelPerMWh=0),
             mod('CMDropper',countermeasureType='decoy',ejectVelocity=14),mod('CMDropper',countermeasureType='bubble',ejectVelocity=10),res('CMDecoy',24),res('CMBubbleCurtain',24),
             mod('ModuleRadar',curve('radarDetectionCurve',(0,0),(10,0),(25,14),(42,60)),radarName=f'{N} Listening Array',resourceDrain=.6,sonarType=2,directionalFieldOfView=360,scanRotationSpeed=90,canLock='false',**son)]
            t,dd='Stern',f'Stern of the {N}: ducted propeller, four planes in an X, a listening array along both sides, and launchers for decoys and bubble screens.'
        M_,yc,V=m[n]; out.append(part(K,n,f'ELE {N} {t}',dd,M_,90000,*ex,nodes=nd,tags='hull sonar torpedo',cat='Pods' if n=='Hull' else 'Structural',CoMOffset=f3((0,yc-o[1],-zcm)),**(dict(CrewCapacity=9,vesselType='Ship') if n=='Hull' else {})))
    t=4.6*k
    out.append(part(K,'Sail',f'ELE {N} Sail','Low sail with an open bridge, a periscope you can look through and aim with, a surface radar and a snorkel. They only work with their heads above the water.',LOAD['Sail'][K],40000,mod('ModuleELEMasts',travel=round(t,2)),
     mod('ModuleTargetingCamera',cameraTransformName='scopeCam',eyeHolderTransformName='scopeCam',zoomFOVs='40,15,5,2',gimbalLimit=180,maxRayDistance=30000,rollCameraModel='false'),
     mod('ModuleRadar',curve('radarDetectionCurve',(0,0),(12,2),(25,8),(40,16)),curve('radarLockTrackCurve',(0,0),(10,2),(20,8),(30,20)),radarName=f'{N} Surface Radar',rwrThreatType=5,rotationTransformName='radarSpin',resourceDrain=1,omnidirectional='true',directionalFieldOfView=90,scanRotationSpeed=150,multiLockFOV=40,lockAttemptFOV=5,maxLocks=4,canScan='true',canLock='true',canTrackWhileScan='true',canReceiveRadarData='true',radarGroundClutterFactor=.7),
     nodes=(('node_attach','0, 0, 0, 0, 0, 1, 2'),),tags='sail conning tower periscope',cat='Structural',CoMOffset=f3((0,0,-1.2*k))))
    o=s.org['Hull']; iv=lambda p:(-(p[0]-o[0]),p[2]-o[2],-(p[1]-o[1]))
    def qm(a,b): x1,y1,z1,w1=a; x2,y2,z2,w2=b; return(w1*x2+x1*w2+y1*z2-z1*y2,w1*y2-x1*z2+y1*w2+z1*x2,w1*z2+x1*y2-y1*x2+z1*w2,w1*w2-x1*x2-y1*y2-z1*z2)
    ax=lambda i_,d:tuple(math.sin(math.radians(d)/2) if i==i_ else 0 for i in range(3))+(math.cos(math.radians(d)/2),); prop=lambda n,p,q,sc,*a:node('PROP',*a,name=n,position=f3(p),rotation=f3(q),scale=f3((sc,)*3 if not isinstance(sc,tuple) else sc))
    INT.append(node('INTERNAL',node('MODEL',model=f'BDArmoryAvionics/Spaces/Submarine/Sub{K}IVA'),*[mod('InternalSeat',seatTransformName=q[0],allowCrewHelmet='true',displayseatName=seats[q[0]]) for q in J['seats']],*[prop(n,iv(p),qm(ax(1,a),ax(0,t_)),z*(1.55 if z<=1 else 1.35)) for n,p,a,z,t_ in J['props']],name=f'ELE_Sub{K}IVA'))
    hs=[prop('FreeIva_Hatch_Invisible_Handle',iv(p),(0,0,0,1),(.9,.05,.9),mod('HatchConfig',airlockName='airlock'+n)) for n,p in J['hatch']]
    FI.append(f'@PART[ELE_Sub{K}Hull]:NEEDS[FreeIva]:FOR[BDArmoryAvionics]\n'+node('X',mod('ModuleFreeIva'))[2:]+f'\n@INTERNAL[ELE_Sub{K}IVA]:NEEDS[FreeIva]:FOR[BDArmoryAvionics]\n'+node('X',mod('InternalModuleFreeIva',shellColliderName='shellCollider'),*hs)[2:])
wh=lambda **k:mod('BDExplosivePart',**k)
out.append(part('','Torpedo','Riptide Heavy Torpedo','Heavy homing torpedo for submarine tubes. Fast, long-legged, and it goes off under the keel. Needs a target from sonar. Works against ships and submarines.',MT,14000,
 mod('MissileLauncher',shortName='Riptide',thrust=120,cruiseThrust=48,dropTime=.6,boostTime=2,cruiseTime=420,guidanceActive='true',maxTurnRateDPS=24,decoupleSpeed=3,decoupleForward='true',missileType='torpedo',torpedo='true',homingType='SLW',targetingType='radar',activeRadarRange=10000,radarLOAL='true',seekerTimeout=20,maxOffBoresight=360,lockedSensorFOV=8,DetonationDistance=9,optimumAirspeed=38,waterImpactTolerance=140,maxAoA=30,aero='true',liftArea=.011,steerMult=3,maxTorque=120,aeroSteerDamping=30,minStaticLaunchRange=250,maxStaticLaunchRange=18000,audioClipPath='BDArmory/Sounds/TorpPropFX',exhaustPrefabPath='BDArmory/FX/TorpWake',boostExhaustPrefabPath='BDArmory/FX/jetdriveWake',boostTransformName='boostTransform',boostExhaustTransformName='boostTransform',engageAir='false',engageMissile='false',engageGround='true',engageSLW='true'),
 wh(tntMass=1500),mod('ModuleMissileRearm',railAmmo=1,maxAmmo=1,reloadTime=34,AccountForAmmo='false'),nodes=(('node_stack_bottom','0, 0, -2.3, 0, 0, -1, 0'),),tags='torpedo riptide',bda='Torpedoes',rules='1,0,0,0,1',crash=30,model='SubTorpedo'))
out.append(part('','SLBM','Judgement Ballistic Missile','Submarine-launched ballistic missile. Gas lifts it out of the water, then two stages throw it over the horizon at a GPS target. Conventional 4 tonne warhead, 30 to 400 km.',MM,120000,
 mod('MissileLauncher',shortName='Judgement',thrust=900,cruiseThrust=520,dropTime=0,boostTime=14,cruiseTime=30,guidanceActive='true',maxTurnRateDPS=12,decoupleSpeed=16,decoupleForward='true',audioClipPath='BDArmory/Sounds/rocketLoop',exhaustPrefabPath='BDArmory/Models/exhaust/largeExhaust',boostTransformName='boostTransform',boostExhaustTransformName='boostTransform',boostExhaustPrefabPath='BDArmory/Models/exhaust/largeExhaust',optimumAirspeed=2200,aero='true',liftArea=.05,steerMult=6,maxTorque=2600,torqueRampUp=400,vacuumSteerable='true',missileType='missile',homingType='agmballistic',BallisticOverShootFactor=.6,BallisticAngle=50,targetingType='gps',maxOffBoresight=360,lockedSensorFOV=6,minStaticLaunchRange=10000,maxStaticLaunchRange=400000,DetonationDistance=0,engageAir='false',engageMissile='false',engageGround='true',engageSLW='false'),
 wh(tntMass=4000),nodes=(('node_stack_bottom','0, 0, -4.8, 0, 0, -1, 1'),),tags='ballistic missile slbm judgement',bda='Missiles',rules='1,0,0,0,1',crash=30,model='SubSLBM'))
if __name__=='__main__':
    for d in('Parts','Spaces'): os.makedirs(f'{G}/{d}/Submarine',exist_ok=True)
    w=lambda p,t:open(f'{G}/{p}','w',newline='\n').write(t.replace('\nX\n','\n')+'\n'); w('Parts/Submarine/Submarine.cfg','// ELE Stiletto and Leviathan submarines. Written by blender/sub/gen_cfg.py.\n'+'\n'.join(out)); w('Spaces/Submarine/submarine_internal.cfg','\n'.join(INT))
    HP=dict(A=dict(Hull=30000,Bow=18000,Stern=18000,Sail=7000),B=dict(Hull=55000,Bow=26000,Stern=28000,Sail=9000))
    FI.extend(f'@PART[ELE_Sub{K}{n}]:AFTER[BDArmory]\n{{\n\t@MODULE[HitpointTracker]\n\t{{\n\t\t%maxHitPoints = {v}\n\t}}\n}}' for K in HP for n,v in HP[K].items())
    w('Patches/ELE_Submarine.cfg','// ELE submarines: walking with FreeIva. Written by blender/sub/gen_cfg.py.\n'+'\n'.join(FI)); print('CFG',len(out),'parts')
