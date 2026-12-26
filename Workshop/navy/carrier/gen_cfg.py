"""Writes parts, interior, FreeIva patch and the fleet node."""
import json
import math,os; from plan import *
G='D:/KSP_Dev/navy/carrier/mod/GameData/ELESupercarrier'; r2=math.sqrt(.5)
ind=lambda t:'\n'.join(('\t'+l if l.strip() else l) for l in t.strip('\n').split('\n'))
def node(k,*a,**d): return '\n'.join([k,'{']+[f'\t{p} = {v}' for p,v in d.items()]+[ind(x) for x in a if x]+['}'])
mod=lambda n,*a,**d:node('MODULE',*a,**{'name':n,**d}); f3=lambda v:', '.join(f'{q:.5g}' for q in v); res=lambda n,a:node('RESOURCE',name=n,amount=a,maxAmount=a); curve=lambda n,*k:'\n'.join([n,'{']+[f'\tkey = {a} {b}' for a,b in k]+['}'])
import subprocess
P_='ELESupercarrier/Parts/'; pp=lambda o:(o[0],o[1],-(o[2]-FD))
def model(n,p,*rot): return node('MODEL',model=P_+n,position=f3(pp(p)),**({'rotation':f3(rot)} if rot else {}))
def part(name,title,desc,mass,cost,*body,nodes=(),cat='Structural',rules='1,1,1,1,1',**k):
    h=dict(name='ELE_Car'+name,module='Part',author='ELE',rescaleFactor=1,**dict(nodes),attachRules=rules,TechRequired='start',entryCost=0,cost=cost,category=cat,subcategory=0,title=title,manufacturer='Enhanced Lethality Edition',description=desc,tags='ship carrier navy boat ele aircraft',mass=round(float(mass),2),dragModelType='default',maximum_drag=.1,minimum_drag=.1,angularDrag=1,crashTolerance=150,breakingForce=4000000,breakingTorque=4000000,maxTemp=2600,buoyancy=0,bulkheadProfiles='size4, srf'); h.update(k)
    return node('PART:NEEDS[BDArmory]',*body,**h)
MD={n:[('CarHull'+n,ORG[n]),('CarDeck'+n,(0,0,FD))] for n in NAMES}; MD['Mid'].append(('CarIsland',ORG['Island']))
for t,(x,y) in zip('AB',VLS): MD[sect(y)].append(('CarVLS'+t,(x,y,VZ)))
for t,q in enumerate(CWP): MD[sect(q[1])].append((f'CarCIWS{t+1}',q,-90,0,0))
[MD[n].append(('CarEdge'+n,(0,0,FD))) for n in NAMES if any(sect(e[1])==n for e in EDGES)]
models=[model(*q) for n in NAMES for q in MD[n]]
fr='|'.join(f'{y:.3f}:'+';'.join(f'{x:.2f},{z-FD:.2f}' for x,z in half(y,10,2)) for y in sorted({round(float(q),3) for i in range(6) for q in np.linspace(CUT[i+1],CUT[i],9)},reverse=True))
cg=lambda y:f3((0,y,-(ZG-FD)))
sections='|'.join(f'{n},{CUT[i]},{CUT[i+1]},{SEC[n][0]:.1f},0,{SEC[n][1]:.3f},{-(ZG-FD):.3f},'+'+'.join(q[0] for q in MD[n]) for i,n in enumerate(NAMES))
def sy(name,kind,i,p,h): q=pp(p); return f'{name},{kind},{i},{sect(p[1])},'+','.join(f'{v:.4g}' for v in(*q,*h))
systems='|'.join([sy('Forward engine room','engine',0,(0,-24,-1),(6,7,2.5)),sy('After engine room','engine',1,(0,-58,-1),(6,7,2.5)),sy('Generators','power',0,(0,10,-1),(6,6,2.5)),sy('Steering gear','steering',0,(0,-97,1),(4,3,1.5)),sy('Bridge','control',0,(19.25,-24,L3+1),(2.8,3.5,1.6)),sy('Air search radar','radar',0,RAD,(1.6,2,1.8)),
 sy('Forward missile magazine','magazine',0,(*VLS[0],FD-2),(1.6,1.1,2.2)),sy('After missile magazine','magazine',1,(*VLS[1],FD-2),(1.6,1.1,2.2))]+[sy(f'Close-in gun {i+1}','gun',i,(x,y,z+1.6),(.9,1,1.1)) for i,(x,y,z) in enumerate(CWP)]
 +[sy(f'Catapult {k+1}','catapult',k,((x0+x1)/2,(y0+y1)/2 if k!=2 else 3,FD-1),(1,14,.7)) for k,((x0,y0),(x1,y1)) in enumerate(CAT)]+[sy(f'{t} lift gear','lift',k,((LIFT[k][0]+LIFT[k][1])/2,(LIFT[k][2]+LIFT[k][3])/2,F-.8),(4,6,.8)) for k,t in enumerate(('Centre','After','Forward'))])
base=[mod('ModuleELEShipHull',frames=fr)]; hp=mod('HitpointTracker',ArmorThickness=15,maxHitPoints=2500000,ExplodeMode='Never')
V=lambda x,y,z=0:f'{x:.5g}, {y:.5g}, {z:.5g}'; dr=V(*DIR)
lifts=[mod('ModuleELEDeckLift',platform=f'lift{k+1}',title=('Centre lift','After lift','Forward lift')[k],width=l[1]-l[0],length=l[3]-l[2],travel=FD-F) for k,l in enumerate(LIFT)]
cats=[mod('ModuleELECatapult',title=('Catapult 1','Catapult 2','Catapult 3')[k],shuttle=f'shuttle{k+1}',deflector=f'jbd{k+1}',start=V(x0,y0),along=V((x1-x0)/math.hypot(x1-x0,y1-y0),(y1-y0)/math.hypot(x1-x0,y1-y0)),stroke=round(math.hypot(x1-x0,y1-y0)-1,1)) for k,((x0,y0),(x1,y1)) in enumerate(CAT)]
radar=mod('ModuleRadar',curve('radarDetectionCurve',(0,0),(45,0),(80,4),(130,14)),curve('radarLockTrackCurve',(0,0),(25,1),(60,5),(85,18)),radarName='Colossus Air Search',rwrThreatType=5,rotationTransformName='radarSpin',resourceDrain=3,omnidirectional='true',directionalFieldOfView=90,scanRotationSpeed=120,showDirectionWhileScan='true',multiLockFOV=60,lockAttemptFOV=6,maxLocks=12,canScan='true',canLock='true',canTrackWhileScan='true',canReceiveRadarData='true',radarGroundClutterFactor=.85)

gun=lambda i:[mod('ModuleTurret',turretID=i,yawTransformName=f'gunYaw{i+1}',pitchTransformName=f'gunPitch{i+1}',pitchSpeedDPS=85,yawSpeedDPS=85,maxPitch=85,minPitch=-12,yawRange=360,smoothRotation='true',smoothMultiplier=10,audioPath='BDArmory/Sounds/hydraulicLoop',maxAudioPitch=.365,minAudioPitch=.255,maxVolume=.55),
 mod('ModuleWeapon',turretID=i,shortName='Warden 30 mm',fireTransformName=f'gunFire{i+1}',hasDeployAnim='false',hasFireAnimation='true',fireAnimName=f'CarSpin{i+1}',spinDownAnimation='true',SpoolUpTime=.3,roundsPerMinute=4200,maxDeviation=.262,maxEffectiveDistance=4000,maxTargetingRange=5000,ammoName='30x173Ammo',bulletType='30x173HEBullet',requestResourceAmount=1,hasRecoil='true',onlyFireInRange='true',bulletDrop='true',weaponType='ballistic',isAPS='true',APSType='missile',dualModeAPS='true',tracerLength=0,tracerDeltaFactor=2.75,tracerInterval=2,maxHeat=3600,heatPerShot=36,heatLoss=900,shellScale=.76,fireSoundPath='BDArmory/Parts/gau-8/sounds/GAU8Cannon',overheatSoundPath='BDArmory/Parts/gau-8/sounds/GAU8End',oneShotSound='false',explModelPath='BDArmory/Models/explosion/30mmExplosion',explSoundPath='BDArmory/Sounds/subExplode')]
door=lambda n,t,g:mod('ModuleAnimateGeneric',animationName='CarDoor'+n,startEventGUIName=f'Open {t} hangar door',endEventGUIName=f'Shut {t} hangar door',actionGUIName=f'{t.capitalize()} hangar door',allowManualControl='true',externalToEVAOnly='false',evaDistance=25,defaultActionGroup=g)
nodes=[(f'node_stack_cell{CIDX[t][i]}',f3((x+cx,y+cy,-(VZ-3.85-FD)))+', 0, 0, -1, 0') for t,(x,y) in enumerate(VLS) for i,(cx,cy) in enumerate(CELL)]
out=[part('Ship','ELE Colossus Supercarrier','A whole 220 m supercarrier in one part. Hull with a hangar, angled deck with three catapults, four arresting wires and three lifts, an island you can walk through, sixteen air defence missiles, three Warden close-in guns of her own make, search radar, weapon manager and ship pilot. Parked craft are held still while she moves; chain them down before you save or leave. The deck crew signals, refuels and rearms. Hits open holes and flood her; she can lose her bow or stern and stay afloat.',DRY,3200000,
 *models,node('INTERNAL',name='ELE_CarIslandIVA'),mod('ModuleCommand',minimumCrew=1),mod('ModuleSAS',SASServiceLevel=3),mod('ModuleELEShipyard',aboveWater=FD,minDepth=40),*base,mod('ModuleELECarrierHull',sections=sections,systems=systems),hp,
 mod('ModuleELECarrierDrive',powerMW=80,maxThrust=8500,rudderArea=75,rudderAngle=35,fuelPerMWh=0,shaft=f3((5.4,-89.5,4.25+FD)),rudderAt=f3((0,RUD[0][1],3.6+FD))),
 mod('ModuleELEFlightDeck'),*lifts,*cats,mod('ModuleELEArrestor',stations=';'.join(f'{AX(y):.4g},{y:g}' for y in WIRE),along=dr,half=WW),mod('ModuleELELandingAid',touchdown=V(AX(-74),-74),along=dr),mod('ModuleELEDeckCrew'),
 mod('ModuleELEDeckHands',hands='|'.join(','.join(str(v) for v in h) for h in HANDS),poses='|'.join(k+':'+','.join(str(v) for v in q) for k,q in POSES.items())),mod('ModuleELECarrierGear',gear='|'.join(','.join(str(v) for v in g) for g in GEARS),wheels='|'.join(f"{k_}:{json.load(open('D:/KSP_Dev/navy/carrier/gear.json'))[c]['wheels'][0][3]:.3f}" for k_,c in(('tug','Tug'),('fire','Fire'),('crane','Crane'),('trolley','Cart'),('power','Power'))),blocks='|'.join(','.join(str(v) for v in b) for b in GBLOCK),edgeL='|'.join(f'{y},{eL(y):.2f}' for y in range(-110,113,6)),edgeR='|'.join(f'{y},{eR(y):.2f}' for y in range(-110,113,6))),mod('ModuleELECarrierFlash'),mod('ModuleELEDeckChains',halfWidth=30,halfLength=112,floor=-8,height=22),
 door('Mid','forward','Custom06'),door('Aft','after','Custom07'),mod('ModuleELENearLights'),radar,*sum((gun(i) for i in range(3)),[]),mod('ModuleELEVLS',cells=16),*[mod('ModuleELECarrierMagazine',use=','.join(map(str,c)),label=t,missile='ELE.Ship'+q,model='BDArmoryAvionics/Parts/ShipMissiles/Ship'+q) for q,c,t in zip(('Zenith','Pike'),CIDX,('Forward','After'))],
 mod('MissileFire',guardRange=25000,gunRange=3500,maxMissilesOnTarget=2),mod('RadarWarningReceiver',omniDetection='true',fieldOfView=360),mod('ModuleWingCommander'),mod('BDModuleSurfaceAI',SurfaceTypeName='Water'),
 mod('ModuleGenerator',node('OUTPUT_RESOURCE',name='ElectricCharge',rate=400),isAlwaysActive='true'),mod('ModuleDataTransmitter',antennaType='INTERNAL',packetInterval=.6,packetSize=2,packetResourceCost=12,antennaPower=500000,optimumRange=25000),
 res('LiquidFuel',STORES['LiquidFuel']),res('MonoPropellant',STORES['MonoPropellant']),res('ElectricCharge',60000),res('30x173Ammo',AMMO),
 nodes=[('node_attach','0, 0, 0, 0, 0, 1, 2')]+nodes,cat='Pods',CrewCapacity=len(SEATS),vesselType='Ship',CoMOffset=cg(YB),bdacategory='Radars'),
 part('Wreck','ELE Colossus Wreckage','A broken-off half of a carrier.',DRY,0,*models,*base,mod('ModuleELECarrierHull',sections=sections,systems=systems,wreck='true'),hp,nodes=[('node_attach','0, 0, 0, 0, 0, 1, 2')],cat='none',rules='0,0,0,0,0',CoMOffset=cg(YB))]
open(G+'/Parts/Supercarrier.cfg','w',newline='\n').write('// ELE Colossus supercarrier, one part. Written by navy/carrier/gen_cfg.py.\n'+'\n'.join(out)+'\n')
# ---- interior
def qm(a,b): x1,y1,z1,w1=a; x2,y2,z2,w2=b; return(w1*x2+x1*w2+y1*z2-z1*y2,w1*y2-x1*z2+y1*w2+z1*x2,w1*z2+x1*y2-y1*x2+z1*w2,w1*w2-x1*x2-y1*y2-z1*z2)
ax=lambda k,d:tuple(math.sin(math.radians(d)/2) if i==k else 0 for i in range(3))+(math.cos(math.radians(d)/2),); o=(0,0,FD); iv=lambda p:(-(p[0]-o[0]),p[2]-o[2],-(p[1]-o[1])); prop=lambda n,p,q,s,*a:node('PROP',*a,name=n,position=f3(p),rotation=f3(q),scale=f3(s if isinstance(s,tuple) else (s,)*3))
S=[(('ELE_MFD','ELE_MFD_WALL_RDR','ELE_MFD','ELE_MFD_WALL_CAM')[i],(17.85+.93*i,-21.02,L3+.90),0) for i in range(4)]+[(n,(x+u,-21.68,L2+.88),0) for x in(17.6,18.9,20.2) for u,n in((-.26,'ELE_MFD'),(.26,'ELE_MFD_WALL_RDR'))]
seat=[mod('InternalSeat',seatTransformName=t,allowCrewHelmet='true',displayseatName=n) for t,n,_,_ in SEATS]
open(G+'/Spaces/island_internal.cfg','w',newline='\n').write(node('INTERNAL',node('MODEL',model='ELESupercarrier/Spaces/CarIslandIVA'),*seat,*[prop(n,iv(p),qm(ax(1,-a),ax(0,75)),1.0) for n,p,a in S],name='ELE_CarIslandIVA')+'\n')
hatch=lambda p,q,a:prop('FreeIva_Hatch_Invisible_Handle',iv(p),q,(.9,.05,1.5),mod('HatchConfig',airlockName=a))
fi=node('@INTERNAL[ELE_CarIslandIVA]:NEEDS[FreeIva]:FOR[ELESupercarrier]',mod('InternalModuleFreeIva',shellColliderName='shellCollider'),hatch((15.6,-23.7,L1+.85),(0,0,r2,r2),'airlockDeck'),hatch((21.6,-39.9,L1+.85),(r2,0,0,r2),'airlockAft'))
open(G+'/FreeIva.cfg','w',newline='\n').write('@PART[ELE_CarShip]:NEEDS[FreeIva]:FOR[ELESupercarrier]\n{\n\tMODULE\n\t{\n\t\tname = ModuleFreeIva\n\t}\n}\n'+fi+'\n')
open(G+'/Fleet.cfg','w',newline='\n').write(node('ELE_NAVAL_SHIP',**{'craft':'ELE Colossus Supercarrier','class':'Colossus','role':'Carrier','civil':'false','length':220,'beam':26,'draught':6.5,'cruise':9,'flank':16,'strength':40,'airDefence':14,'antiShip':30})+'\n'); print('CFG',len(out),'parts')
