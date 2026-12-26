"""Part, interior, patch and fleet configs of the stealth destroyer."""
import os; H=os.path.dirname(os.path.abspath(__file__)); from cfgkit import *; from plan import *; import numpy as np
G=H.replace('\\','/')+'/mod/ELEStealthDestroyer'; MD=lambda n:'ELEStealthDestroyer/Parts/Stl'+n; out=[]
_t=open('D:/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Destroyer/Destroyer.cfg',encoding='utf-8-sig').read(); _i=_t.rindex('MODULE',0,_t.index('radarName = Echo Bow Sonar')); _j=_i; _d=0
while True:
    _d+={'{':1,'}':-1}.get(_t[_j],0); _j+=1
    if _d==0 and _t[_j-1]=='}': break
SONAR='\n'.join(l[1:] if l[:1]=='\t' else l for l in _t[_i:_j].split('\n'))
DESC=dict(Bow='Knife bow that cuts through the waves instead of riding over them.',Fore='Fore body. Carries the two hidden guns.',Mid='Widest section, under the deckhouse, with a launcher well in its deck. Holds the fuel.',Waist='Section behind the deckhouse with the second launcher well.',Aft='After body, under the hangar.',Stern='Flight deck, two shafts, rudder and the opening for the boat bay. The throttle drives the propellers, yaw steers, the brake key puts the engines astern.')
# ---- the whole ship as one part. Its origin is the foot of the bridge, (0, 0, Z0) in the ship's frame
O=(0,0,Z0); at=lambda p:(p[0]-O[0],p[1]-O[1],-(p[2]-O[2])); S_='ELEStealthDestroyer/Parts/Stl'; DOME='BDArmoryAvionics/Parts/Destroyer/ShipDome'
UPRIGHT='-90, 0, 0'                                    # gun models are built standing on y; turned so that y points to minus z
MODELS={'Bow':[('StlBow',ORG['Bow'],0),('ShipDome',ORG['Dome'],0)],'Fore':[('StlFore',ORG['Fore'],0),('StlGunA',(0,GY[0],ZD),UPRIGHT),('StlGunB',(0,GY[1],ZD),UPRIGHT)],'Mid':[('StlMid',ORG['Mid'],0),('StlVLSA',(0,VY[0],ZD),0),('StlHouse',ORG['House'],0),('StlMast',ORG['Mast'],0)],
 'Waist':[('StlWaist',ORG['Waist'],0),('StlVLSB',(0,VY[1],ZD),0)],'Aft':[('StlAft',ORG['Aft'],0),('StlHangar',ORG['Hangar'],0)],'Stern':[('StlStern',ORG['Stern'],0),('StlBay',ORG['Bay'],0),('StlBoat',ORG['Bay'],'-5, 0, 0')]}
models=[node('MODEL',model=DOME if m=='ShipDome' else S_+m[3:],position=f3(at(p)),**({'rotation':r} if r else {})) for n in NAMES for m,p,r in MODELS[n]]
def lump(n):
    M,c=whole(n); L=[(M,[c[i]+ORG[n][i] for i in range(3)])]+([(2*MG,(0,sum(GY)/2,ZD+.8))] if n=='Fore' else [])+([(BOATMASS,(0,-50,1.2))] if n=='Stern' else [])
    if n=='Mid': m,c=whole('House'); L.append((m,[c[i]+ORG['House'][i] for i in range(3)]))
    M=sum(m for m,_ in L); return M,at([sum(m*c[i] for m,c in L)/M for i in range(3)])
LUMP={n:lump(n) for n in NAMES}; MASS=sum(m for m,_ in LUMP.values()); COM=[sum(m*c[i] for m,c in LUMP.values())/MASS for i in range(3)]
SECT='|'.join(f"{n},{CUT[k]:g},{CUT[k+1]:g},{LUMP[n][0]:.1f},"+','.join(f'{q:.2f}' for q in LUMP[n][1])+','+'+'.join(m for m,_,_ in MODELS[n]) for k,n in enumerate(NAMES))
# name, kind, index, section, middle (ship's frame), half size
SYSTEMS=[('Forward engine room','engine',0,'Mid',(0,6,-1),(4,4.5,2.5)),('After engine room','engine',1,'Aft',(0,-24,-1),(4,5,2.5)),('Generators','power',0,'Waist',(0,-6,-1),(4,4,2.5)),('Steering gear','steering',0,'Stern',(0,-52,-1),(2.5,2,1.2)),('Operations room','control',0,'Mid',(0,4,5.8),(3,5,1.2)),('Mast radar','radar',0,'Mid',(0,-2.5,12.5),(1.2,3,2)),('Bow sonar','radar',1,'Bow',(0,42,-3.6),(.8,2.5,.8)),
 ('Forward missile magazine','magazine',0,'Mid',(0,VY[0],2),(1.6,1.1,2.2)),('After missile magazine','magazine',1,'Waist',(0,VY[1],2),(1.6,1.1,2.2)),('Forward gun','gun',0,'Fore',(0,GY[0],ZD+.9),(1.4,1.6,1)),('After gun','gun',1,'Fore',(0,GY[1],ZD+.9),(1.4,1.6,1))]
SYST='|'.join(f'{a},{k},{i},{s},'+','.join(f'{q:g}' for q in(*at(c),*h_)) for a,k,i,s,c,h_ in SYSTEMS)
ys=stations(55,-55); ys=sorted({*ys,*CUT,*[(p+q)/2 for p,q in zip(ys,ys[1:])]},reverse=True); FR=frames(lambda y:[(x,z-Z0) for x,z in half(y)],ys,0)
base=dict(pos=at(ORG['Bow']),nodes=(('node_attach','0, 0, 0, 0, 0, 1, 2'),),crash=120,CoMOffset=f3(COM)); HP=mod('HitpointTracker',ArmorThickness=15,maxHitPoints=2500000,ExplodeMode='Never')
hull_=lambda **k:[mod('ModuleELEShipHull',frames=FR),mod('ModuleELEOneHull',sections=SECT,systems=SYST,**k),HP]
turret=lambda i,q:[TURRET(i,q),WEAPON(i,q)]
TURRET=lambda i,q:mod('ModuleTurret',yawTransformName='aimRotate',pitchTransformName='aimPitch',pitchSpeedDPS=40,yawSpeedDPS=45,minPitch=-5,maxPitch=55,yawRange=300,smoothRotation='true',smoothMultiplier=10,audioPath='BDArmory/Sounds/hydraulicLoop',maxAudioPitch=.42,minAudioPitch=.15,maxVolume=.6).replace('aimRotate','aimRotate'+q).replace('aimPitch','aimPitch'+q).replace('name = ModuleTurret','name = ModuleTurret\n\tturretID = '+str(i))
WEAPON=lambda i,q:mod('ModuleWeapon',shortName='127 mm',fireTransformName='fireTransform',hasDeployAnim='true',deployAnimName='GunUnmask',hasFireAnimation='false',roundsPerMinute=40,maxDeviation=.06,maxTargetingRange=16000,maxEffectiveDistance=14000,ammoName='CannonShells',bulletType='ELE127HE; ELE127Air; ELE127AP',requestResourceAmount=1,canHotSwap='true',hasRecoil='true',onlyFireInRange='true',bulletDrop='true',weaponType='ballistic',tracerLength=0,tracerDeltaFactor=3.75,tracerLuminance=2,maxHeat=3600,heatPerShot=50,heatLoss=900,fireSoundPath='BDArmory/Parts/m1Abrams/sounds/shot',overheatSoundPath='BDArmory/Parts/50CalTurret/sounds/turretOverheat',oneShotSound='true',engageAir='true',engageMissile='true',engageGround='true').replace('fireTransformName = fireTransform','fireTransformName = fireTransform'+q).replace('deployAnimName = GunUnmask','deployAnimName = GunUnmask'+q).replace('name = ModuleWeapon','name = ModuleWeapon\n\tturretID = '+str(i))
cell=[]; ids=((1,2,3,4,9,10,11,12),(5,6,7,8,13,14,15,16))
for k,y in enumerate(VY):
    for j,(cx,cy) in enumerate(CELLS): cell.append((ids[k][j],(cx,y+cy,ZD-4.22)))
cells_=tuple((f'node_stack_cell{i}',f3(at(p))+', 0, 0, -1, 0') for i,p in sorted(cell)); use=lambda k:','.join(map(str,ids[k])); so=lambda p:f3(at(p)); bay=at(ORG['Bay'])
body=[*models[1:],node('INTERNAL',name='ELE_StlHouseIVA'),mod('ModuleCommand',minimumCrew=1),mod('ModuleSAS',SASServiceLevel=3),mod('ModuleELEShipyard',aboveWater=Z0),*hull_(),
 mod('ModuleELEShipDrive',powerMW=36,maxThrust=2800,rudderArea=24,shaft=so((SHAFT[0],SHAFT[1],-SHAFT[2])),rudderAt=so((0,RUD[1],-RUD[2]))),mod('ModuleELEHoldLights'),mod('ModuleELEQuiet'),
 radar('Nocturne Array',100,70,rwrThreatType=5,rotationTransformName='radarSpin',resourceDrain=3,omnidirectional='true',directionalFieldOfView=120,scanRotationSpeed=240,showDirectionWhileScan='true',multiLockFOV=90,lockAttemptFOV=6,maxLocks=16,canScan='true',canLock='true',canTrackWhileScan='true',canReceiveRadarData='true',radarGroundClutterFactor=.85),SONAR,*turret(0,''),*turret(1,'B'),mod('ModuleELEVLS',cells=16),mod('ModuleELEMagazine',use=use(0),label='Forward',missile='ELE.ShipZenith'),mod('ModuleELEMagazine',use=use(1),label='After',missile='ELE.ShipCruise'),
 mod('MissileFire'),mod('RadarWarningReceiver',omniDetection='true',fieldOfView=360),mod('ModuleWingCommander'),mod('BDModuleSurfaceAI'),
 anim('DeckDoors','Open deck doors','Shut deck doors','Deck doors','Custom07'),anim('HangarDoor','Open hangar door','Shut hangar door','Hangar door','Custom06'),anim('ForwardDoor','Open forward door','Shut forward door','Hangar forward door'),anim('SternGate','Open stern gate','Shut stern gate','Stern gate','Custom08'),
 mod('ModuleELEBoatBay',cradle=f3(bay),gateY=-55,slope=5),mod('ModuleGenerator',node('OUTPUT_RESOURCE',name='ElectricCharge',rate=90),isAlwaysActive='true'),mod('ModuleDataTransmitter',antennaType='INTERNAL',packetInterval=.6,packetSize=2,packetResourceCost=12,antennaPower=50000,optimumRange=25000),
 res('LiquidFuel',FUEL),res('ElectricCharge',30000),res('CannonShells',600)]
b1=dict(base,nodes=base['nodes']+cells_)
out.append(part('ELE_StlShip',S_+'Bow','ELE Nocturne Stealth Destroyer','A whole 110 m stealth destroyer in one part: guns, launchers with their missiles inside, radar, sonar, hangar, boat bay, bridge you can walk through, weapon manager and ship pilot. Hits open holes, flood compartments and knock out what stands behind them; she can lose her bow or stern and stay afloat. Right-click, Damage board.',MASS,1200000,*body,tags='destroyer stealth ship hull bridge',cat='Pods',CrewCapacity=6,vesselType='Ship',**b1))
out.append(part('ELE_StlWreck',S_+'Bow','ELE Nocturne Wreckage','A broken-off half of a ship.',MASS,0,*models[1:],*hull_(wreck='true'),tags='',rules='0,0,0,0,0',**base))
out.append(part('ELE_StlBoat',MD('Boat'),'ELE Ship\'s Boat','Fast 7 m boat for the stern bay. Two seats at the console.',BOATMASS-.3,9000,mod('ModuleCommand',minimumCrew=0),mod('ModuleELEBoat'),mod('ModuleELEShipHull',frames='|'.join(f'{y}:'+';'.join(f'{a},{b}' for a,b in v) for y,v in __import__('boat').BH.items())),mod('ModuleELEShipDrive',powerMW=2,maxThrust=14,rudderArea=.35,rudderAngle=30,shaft='0.4, -3.2, 0.45',rudderAt='0, -3.4, 0.35'),res('LiquidFuel',60,flowState='false'),res('ElectricCharge',200),mod('ModuleGenerator',node('OUTPUT_RESOURCE',name='ElectricCharge',rate=.5),isAlwaysActive='true'),nodes=(('node_stack_keel','0, 0, 0, 0, 0, 1, 1'),),tags='boat rhib',cat='Pods',CrewCapacity=2,vesselType='Ship',crash=30,rules='1,1,1,1,1',CoMOffset='0, -0.79, 0.05'))
write(G+'/Parts/StealthDestroyer.cfg','// ELE Nocturne-class stealth destroyer. Written by navy/stealth/gen_cfg.py.\n'+'\n'.join(out)+'\n')
o=ORG['House']; iv=lambda p:(-(p[0]-o[0]),p[2]-o[2],-(p[1]-o[1])); S0=[('ELE_MFD' if i in(1,3) else 'ELE_MFD_WALL_RDR' if i==2 else 'ELE_MFD_WALL_CAM',(-1.4+.7*i,6.15,D1+.90),0,1.05) for i in range(5)]
for x,y,a in CONS:
    for k,nm in((-.26,'ELE_MFD'),(.26,'ELE_MFD_WALL_RDR')): c,s=math.cos(math.radians(a)),math.sin(math.radians(a)); S0.append((nm,(x+k*c-.04*s,y+k*s+.04*c,F1+.90),-a,1.0))
nm=dict(SeatHelm='Helm',SeatCaptain='Captain',SeatOps1='Air warfare',SeatOps2='Surface warfare',SeatOps3='Sonar',SeatOps4='Gunnery')
write(G+'/Spaces/internal.cfg',node('INTERNAL',node('MODEL',model='ELEStealthDestroyer/Spaces/StlHouseIVA'),*[mod('InternalSeat',seatTransformName=s[0],allowCrewHelmet='true',displayseatName=nm[s[0]]) for s in SEATS],*[prop(n,iv(p),qm(ax(1,yw),ax(0,75)),s) for n,p,yw,s in S0],name='ELE_StlHouseIVA')+'\n')
r=math.sqrt(.5); HA=[hatch(iv((s*3.72,1.6,F1+.85)),(0,0,r*(1 if s<0 else -1),r),'airlockSide'+n) for s,n in((1,'R'),(-1,'L'))]+[hatch(iv((s*2.5,-11.85,F1+.84)),(r,0,0,r),'airlockAft'+n) for s,n in((1,'R'),(-1,'L'))]
write(G+'/Patches/FreeIva.cfg',freeiva('ELE_StlShip','ELE_StlHouseIVA',HA))
write(G+'/Fleet.cfg',node('ELE_NAVAL_SHIP',craft='ELE Nocturne Stealth Destroyer',**{'class':'Nocturne'},role='Destroyer',civil='false',length=110,beam=15,draught=4.5,cruise=10,flank=17,strength=14,airDefence=9,antiShip=9)+'\n'); print('CFG',len(out),'parts')
