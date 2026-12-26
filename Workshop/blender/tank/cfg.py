"""Writes the part configs, cabins and the craft from shape.py and the cabin layouts."""
import json,math,os; from shape import *
G='D:/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics'; SH='D:/KSP_Dev/bdELE/BDArmoryAvionics/Ships/SPH'
for t in('Hull','Turret'):
    for c in('Grey','Olive'):
        for k in('NRM','GLOW'):
            p=f'{G}/Parts/Tank/Tank{t}{c}_{k}.dds'; os.path.exists(p) and os.remove(p)
def node(name,*rows):
    """rows: (key,value) or a nested string"""
    out=[name,'{']
    for r in rows: out+=[f'\t{r[0]} = {r[1]}'] if isinstance(r,tuple) else ['\t'+l for l in r.split('\n')]
    return '\n'.join(out+['}'])
mod=lambda n,*r:node('MODULE',('name',n),*r); f=lambda *v:', '.join(f'{x:.4g}' for x in v)
def variants(t):
    U='BDArmoryAvionics/Parts/Tank/Tank'+t; v=lambda n,c,s:node('VARIANT',('name',n),('displayName',n),('primaryColor',c),('secondaryColor','#34363a'),node('TEXTURE',('mainTextureURL',U+s)))
    return mod('ModulePartVariants',('baseVariant','Sand'),('useMultipleDragCubes','false'),v('Sand','#c4b28e',''),v('Grey','#5c6268','Grey'),v('Olive','#687050','Olive'))
common=[('module','Part'),('author','ELE')]
base=lambda:[('rescaleFactor',1)]
phys=[('dragModelType','default'),('maximum_drag',.3),('minimum_drag',.3),('angularDrag',2),('breakingForce',6000),('breakingTorque',6000),('maxTemp',2000)]
hatch=lambda i,l,s,*x:mod('ModuleELEHatch',('id',i),('label',l),('seatIndex',s),*x)
brg=math.degrees(math.atan2(-DX,DY-TY))
hull=node('PART:NEEDS[BDArmory]',('name','ELE_TankHull'),*common,node('MODEL',('model','BDArmoryAvionics/Parts/Tank/TankHull')),*base(),
 ('node_stack_turret',f(0,TY,-(TZ-OZ),0,0,-1)+', 1'),('CoMOffset',f(0,-.10,.22)),('attachRules','1,0,1,1,1'),('TechRequired','start'),('entryCost',0),('cost',38000),('category','Pods'),('subcategory',0),
 ('title','ELE Warhaul Main Battle Tank Hull'),('manufacturer','Enhanced Lethality Edition'),('description','A low, angular tank hull with its tracks built in: twelve sprung road wheels and moving track links, all one part. One driver sits in the nose under a hatch that opens. The ring takes the ELE tank turret. Comes in sand, grey and olive. Two fit side by side in a 7.6 m wide hold.'),
 ('tags','tank mbt tracks armour armor warhaul abrams crawler ele'),('mass',9),*phys,('crashTolerance',80),('CrewCapacity',1),('vesselType','Rover'),('bulkheadProfiles','size1'),
 node('INTERNAL',('name','ELE_TankDriverIVA')),mod('ModuleCommand',('minimumCrew',1)),mod('ModuleSAS'),mod('MissileFire'),mod('RadarWarningReceiver',('omniDetection','true'),('fieldOfView',360)),
 mod('ModuleELETracks',('groundOffset',OZ),('wheelRadius',HUB),('beltRadius',.33)),mod('ModuleELETruck',('chargeRate',150)),mod('ModuleELELamps'),hatch('D','Driver',0,('gunClear',f'{brg:.1f}')),
 mod('HitpointTracker',('maxHitPoints',14000),('ArmorThickness',60),('maxSupportedArmor',500)),variants('Hull'),
 node('RESOURCE',('name','ElectricCharge'),('amount',2000),('maxAmount',2000)),node('RESOURCE',('name','LiquidFuel'),('amount',200),('maxAmount',200)))
turret=node('PART:NEEDS[BDArmory]',('name','ELE_TankTurret'),*common,node('MODEL',('model','BDArmoryAvionics/Parts/Tank/TankTurret')),*base(),
 ('node_stack_bottom',f(0,0,0,0,-1,0)+', 1'),('node_attach',f(0,0,0,0,-1,0)+', 1'),('attachRules','1,1,1,0,1'),('TechRequired','start'),('entryCost',0),('cost',27000),('category','none'),('bdacategory','Gun turrets'),('subcategory',0),
 ('title','ELE Warhaul Main Battle Tank Turret'),('manufacturer','Enhanced Lethality Edition'),('description','120 mm gun with a bustle autoloader, a coaxial 12.7 mm machine gun, stabilised sight, ground radar and smoke. Commander and gunner sit in a basket that turns with the gun, each under a hatch that opens, with the loader working right behind them.'),
 ('tags','tank turret gun cannon 120mm mbt autoloader abrams ele'),('mass',3),*phys,('crashTolerance',60),('CrewCapacity',2),('bulkheadProfiles','size1, srf'),node('INTERNAL',('name','ELE_TankBasketIVA')),
 mod('ModuleTurret',('turretID',0),('pitchTransformName','pitchTransform'),('yawTransformName','yawTransform'),('pitchSpeedDPS',30),('yawSpeedDPS',45),('minPitch',-5),('maxPitch',20),('yawRange',360),('smoothRotation','true'),('smoothMultiplier',10),('audioPath','BDArmory/Sounds/hydraulicLoop'),('maxAudioPitch',.42),('minAudioPitch',.15),('maxVolume',.6)),
 mod('ModuleWeapon',('turretID',0),('shortName','120mm Gun'),('fireTransformName','fireTransform'),('shellEjectTransformName','shellEject'),('hasDeployAnim','false'),('hasFireAnimation','false'),('roundsPerMinute',10),('maxDeviation',.05),('maxEffectiveDistance',5000),('maxTargetingRange',8000),('engageRangeMin',0),('engageRangeMax',5000),('ammoName','CannonShells'),('bulletType','120mmBullet; 120mmBulletSabot; 120mmBulletHE; 120mmBulletCannister'),('requestResourceAmount',1),('canHotSwap','true'),('hasRecoil','true'),('onlyFireInRange','true'),('bulletDrop','true'),('weaponType','ballistic'),('tracerLength',0),('tracerDeltaFactor',3.75),('tracerLuminance',2),('maxHeat',3600),('heatPerShot',60),('heatLoss',740),('shellScale',3),('fireSoundPath','BDArmory/Parts/m1Abrams/sounds/shot'),('overheatSoundPath','BDArmory/Parts/50CalTurret/sounds/turretOverheat'),('oneShotSound','true'),('showReloadMeter','true'),('reloadAudioPath','BDArmory/Parts/m1Abrams/sounds/reload')),
 mod('ModuleWeapon',('turretID',0),('shortName','Coax 12.7mm'),('fireTransformName','coaxTransform'),('hasDeployAnim','false'),('hasFireAnimation','false'),('roundsPerMinute',700),('maxDeviation',.2),('maxEffectiveDistance',2000),('maxTargetingRange',3000),('engageRangeMin',0),('engageRangeMax',1500),('ammoName','50CalAmmo'),('bulletType','12.7mmAPIBullet'),('requestResourceAmount',1),('hasRecoil','true'),('onlyFireInRange','true'),('bulletDrop','true'),('weaponType','ballistic'),('tracerLength',0),('tracerDeltaFactor',2.65),('tracerInterval',2),('maxHeat',3600),('heatPerShot',36),('heatLoss',820),('fireSoundPath','BDArmory/Parts/50CalTurret/sounds/shot'),('overheatSoundPath','BDArmory/Parts/50CalTurret/sounds/turretOverheat'),('oneShotSound','true')),
 mod('ModuleELETank'),mod('ModuleELEMuzzle'),mod('ModuleTargetingCamera',('cameraTransformName','camTransform'),('eyeHolderTransformName','sight'),('zoomFOVs','40,15.6,7.96,4,2,1.001'),('gimbalLimit',120),('rollCameraModel','false'),('traverseRate',180)),
 mod('ModuleRadar',('turretID',1),('radarName','Tank Ground Radar'),('rwrThreatType',0),('rotationTransformName','radarScan'),('resourceDrain',.6),('omnidirectional','true'),('directionalFieldOfView',90),('scanRotationSpeed',180),('showDirectionWhileScan','true'),('maxLocks',1),('canScan','true'),('canLock','true'),('canTrackWhileScan','true'),('canReceiveRadarData','true'),('radarGroundClutterFactor',.1),('radarChaffClutterFactor',.8),node('radarDetectionCurve',('key','0 0'),('key','3 0'),('key','8 5')),node('radarLockTrackCurve',('key','0 0'),('key','3 1'),('key','8 8'))),
 mod('CMDropper',('ejectTransformName','cmTransform'),('effectsTransformName','effectsTransform'),('countermeasureType','smoke')),
 hatch('C','Commander',0),hatch('G','Gunner',1),mod('HitpointTracker',('maxHitPoints',9000),('ArmorThickness',80),('maxSupportedArmor',500)),mod('ModuleCASE',('CASELevel',2)),variants('Turret'),
 node('RESOURCE',('name','CannonShells'),('amount',32),('maxAmount',32)),node('RESOURCE',('name','50CalAmmo'),('amount',1200),('maxAmount',1200)),node('RESOURCE',('name','CMSmoke'),('amount',12),('maxAmount',12)))
open(G+'/Parts/Tank/Tank.cfg','w').write('// ELE Warhaul main battle tank: two parts, hull with built-in tracks and crewed turret with an autoloader. Written by blender/tank/cfg.py.\n'+hull+'\n\n'+turret+'\n')
# --- cabins; screens are given in the cabin's own upright frame (x right, y up, z forward) and turn with the basket
seat=lambda t,n:mod('InternalSeat',('seatTransformName',t),('allowCrewHelmet','true'),('displayseatName',n))
def screen(P,name): return node('PROP',('name',name),('position',f(P[0],P[2]+.378,P[1]+.493)),('rotation','0, 0.7821, -0.6232, 0'),('scale','0.92, 0.92, 0.92'))
D=json.load(open('driver.json')); B=json.load(open('basket.json')); up=lambda p:(p[0],p[1],p[2]-OZ)
iva=lambda n,m,*r:node('INTERNAL',('name',n),node('MODEL',('model','BDArmoryAvionics/Spaces/Tank/'+m)),*r)
C=[(up(D['P']),'ELE_MFD')]; T=[(B['PC'],'ELE_MFD_WALL_RDR'),(B['PG'],'ELE_MFD_WALL_CAM')]
open(G+'/Spaces/Tank/tank_internal.cfg','w').write(iva('ELE_TankDriverIVA','TankDriverIVA',seat('SeatD','Driver'),mod('InternalELETank',('root','cab')),*[screen(*s) for s in C])+'\n'+iva('ELE_TankBasketIVA','TankBasketIVA',seat('SeatC','Commander'),seat('SeatG','Gunner'),mod('InternalELETank',('root','basket')),*[screen(*s) for s in T])+'\n')
rpm=lambda P,n,job,i=0:f'@PROP[{n}],{i}\n'+'\n'.join(['{','\t@name = ELE_RPM_'+job,'\t@position = '+f(P[0],P[2]+.395,P[1]+.493),'\t@rotation = 0, 0.9937, 0.1123, 0','\t@scale = 1.05, 1.05, 1.05','}'])
open(G+'/Patches/ELE_Tank.cfg','w').write('// Raster Prop Monitor for the tank: each seat gets the screen for its job.\n'+node('@INTERNAL[ELE_TankDriverIVA]:NEEDS[RasterPropMonitor&JSI/RPMPodPatches]:AFTER[BDArmoryAvionics]',rpm(*C[0],'DRIVER'))+'\n'+node('@INTERNAL[ELE_TankBasketIVA]:NEEDS[RasterPropMonitor&JSI/RPMPodPatches]:AFTER[BDArmoryAvionics]',rpm(*T[0],'COMMANDER')+'\n'+rpm(*T[1],'GUNNER'))+'\n'+node('@PART[ELE_TankHull|ELE_TankTurret]:HAS[!MODULE[RasterPropMonitorComputer]]:NEEDS[RasterPropMonitor]:FOR[BDArmoryAvionics]',mod('RasterPropMonitorComputer'))+'\n')
# --- craft
def part(n,i,pos,rot,extra): return node('PART',('part',f'{n}_{i}'),('partName','Part'),('pos',pos),('attPos','0,0,0'),('attPos0',pos),('rot',rot),('attRot','0,0,0,1'),('attRot0',rot),('mir','1,1,1'),('symMethod','Mirror'),('autostrutMode','Off'),('rigidAttachment','False'),('istg',0),('resPri',0),('dstg',0),('sidx',-1),('sqor',-1),('sepI',0),('attm',0),('modCost',0),('modMass',0),('modSize','0,0,0'),*extra)
h=OZ+.02; open(SH+'/ELE Warhaul Battle Tank.craft','w').write('ship = ELE Warhaul Battle Tank\nversion = 1.12.5\ndescription = Crew of three, two parts. WASD drives, B brakes. GUN, then click or FIRE. Hatches open from the desk or the right-click menu.\ntype = SPH\nsize = 2.8,3.1,7.2\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Rover\n'+part('ELE.TankHull','4200000101',f'0,{h:.3f},0','0.707107,0,0,0.707107',[('link','ELE.TankTurret_4200000102'),('attN','turret,ELE.TankTurret_4200000102')])+'\n'+part('ELE.TankTurret','4200000102',f'0,{h+TZ-OZ:.3f},{TY}','0,0,0,1',[('attN','bottom,ELE.TankHull_4200000101')])+'\n')
print('ok bearing',round(brg,1))
