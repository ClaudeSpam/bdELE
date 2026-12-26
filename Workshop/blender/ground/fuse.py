"""Fuses the older many-part launchers into one part each, from their own models and part files. The old parts stay for old saves."""
import re,os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); src=open(os.path.dirname(os.path.abspath(__file__))+'/cfg.py').read(); exec(src[:src.index('P=[]; tk=')])
GD='D:/KSP_Dev/KSP_Retooled/GameData/BDArmory'
def parts(f): return {re.search(r'\n\tname = (\S+)',b)[1]:b for b in re.findall(r'\n(?:PART[^\n]*\n\{.*?\n\})','\n'+open(f,encoding='utf-8-sig').read().replace('\r',''),re.S)}
def blocks(b,kind):
    "the MODULE or RESOURCE blocks of one part, tidied"
    o=[]; L=[re.sub(r'\s*//.*','',l).strip() for l in b.split('\n')]; L=[l for l in L if l]; i=0
    while i<len(L):
        if L[i]==kind and L[i+1]=='{':
            d=0; k=i+1; r=[kind]
            while True:
                if L[k]=='}': d-=1
                r.append('\t'*d+L[k])
                if L[k]=='{': d+=1
                k+=1
                if d==0: break
            o.append('\n'.join(r)); i=k
        else: i+=1
    return o
nm=lambda b:re.search(r'name = (\S+)',b)[1]
def mods(b,*names): return [m for m in blocks(b,'MODULE') if nm(m) in names]
val=lambda b,k:re.search(r'\n\t'+k+r' = ([^\n]*)',b)[1].strip()
W=parts(G+'/Parts/Truck/Warhaul.cfg'); L=parts(G+'/Parts/Truck/Launchers.cfg'); A=parts(G+'/Parts/Truck/Pantsir.cfg'); C=parts(G+'/Parts/Carrier/MissileCarrier.cfg'); R=open(GD+'/Parts/groundRadar/radar1.cfg').read().replace('\r','')
def model(p,at=None,rot=None): return node('MODEL',('model',p),*([('position',at)] if at else []),*([('rotation',rot)] if rot else []))
def nodes(b,key,dy,dz): return [(k,', '.join(f'{v:g}' for v in(q[0],q[1]+dy,q[2]+dz,*q[3:]))) for k,q in((k,[float(x) for x in v.split(',')]) for k,v in re.findall(r'\n\t(node_stack_'+key+r'\d+) = ([^\n]*)',b))]
def make(name,title,desc,mass,cost,crew,iva,hp,models,nd,rows,com,fuel=160,ec=2000,tags=''):
    return node('PART:NEEDS[BDArmory]',('name',name),('module','Part'),('author','ELE'),*models,('rescaleFactor',1),*nd,('CoMOffset',com),('attachRules','1,0,1,1,1'),('TechRequired','start'),('entryCost',0),('cost',cost),('category','Pods'),('subcategory',0),('title',title),('manufacturer','Enhanced Lethality Edition'),('description',desc),('tags',tags+' missile launcher truck sam ground army warhaul ele'),('mass',mass),('dragModelType','default'),('maximum_drag',.3),('minimum_drag',.3),('angularDrag',2),('breakingForce',30000),('breakingTorque',30000),('maxTemp',2000),('crashTolerance',120),('CrewCapacity',crew),('vesselType','Rover'),('bulkheadProfiles','size1'),node('INTERNAL',('name',iva)),
     mod('ModuleCommand',('minimumCrew',1)),mod('ModuleSAS'),mod('MissileFire'),mod('RadarWarningReceiver',('omniDetection',T),('fieldOfView',360)),*rows,mod('ModuleELETruck',('chargeRate',150)),mod('ModuleELELamps'),mod('HitpointTracker',('maxHitPoints',hp),('ArmorThickness',12),('maxSupportedArmor',400)),res('ElectricCharge',ec),res('LiquidFuel',fuel))
tr=lambda *x:mod('ModuleELETracks',('groundOffset',1.10),('wheelRadius',.5),('beltRadius',.5),('wheeled',T),('maxSpeed',20),('maxReverse',6),('accel',3),('turnRate',40),('sideLimit',4),('limit',55),('steerFrom',0),('steerMax',32),*x)
def store(kinds,pre,use,ready,n,label,every,*x): return mod('ModuleELEStore',('kinds',kinds),('prefix',pre),('use',use),('ready',ready),('maxRounds',n),('rounds',n),('interval',every),('label',label),*x)
TM='BDArmoryAvionics/Parts/Truck/TruckMil'; tq=L['ELE_TrailerSAM']; rq=L['ELE_TrailerRail']; dy,dz=-3.95,-.05; ax='1.5,0.3,-1.25,-2.3,-5.25,-6.17'
rad='-0.42, 0.62, -1.9'; radm=[re.sub(r'(?m)^\t','',m,0) if 0 else m for m in blocks(R,'MODULE') if nm(m)=='ModuleRadar']; assert len(radm)==1
lift=lambda b:mods(b,'ModuleTurret','MissileTurret','ModuleELEErector','FXModuleLookAtConstraint'); wh=lambda *x:mod('ModuleELERoadWheels',('axles',ax),('pose','TrailerLegs'),*x)
O2=[]
base=lambda n:[model(TM),model('BDArmoryAvionics/Parts/Truck/'+n,f'0, {dy}, {dz}')]
O2.append(make('ELE_SAMTruck','ELE Warhaul SAM Launcher','Truck, lifting launcher and radar in a single part. Four PAC-3 missiles are kept inside the tubes; each becomes real only when it is made ready to fire.',12.2,64000,2,'ELE_TruckIVA',9000,base('TrailerSAM')+[model('BDArmory/Parts/groundRadar/radar1',rad,'-90, 0, 0')],nodes(tq,'tube',dy,dz),[wh(),tr(),*lift(tq),store('bahaPac-3,bahaAim120','tube','1,2,3,4',1,4,'SAMs',1.5),*radm],'0, -2.2, 0.35'))
lr=mod('ModuleRadar',*[(k,v) for k,v in re.findall(r'\n\t(\w+) = ([^\n/]*)',radm[0]) if k not in('name','radarName','resourceDrain','multiLockFOV','maxLocks')],('radarName','LR Fire Control Radar'),('resourceDrain',1.2),('multiLockFOV',60),('maxLocks',4),node('radarDetectionCurve',*[('key',k) for k in('0 0','20 0','60 0.6','120 2','240 6')]),node('radarLockTrackCurve',*[('key',k) for k in('0 0','20 0.3','60 0.9','120 3','240 9')]))
O2.append(make('ELE_LRTruck','ELE Warhaul LR-240 Launcher','Truck, lifting launcher and long-range fire control radar in a single part. Four LR-240 missiles are kept inside the tubes; each becomes real only when it is made ready to fire.',13.4,98000,2,'ELE_TruckIVA',9000,base('TrailerSAM')+[model('BDArmory/Parts/groundRadar/radar1',rad,'-90, 0, 0')],nodes(tq,'tube',dy,dz),[wh(),tr(),*lift(tq),store('ELE.LRSam','tube','1,2,3,4',1,4,'LR-240',2),lr],'0, -2.2, 0.35'))
O2.append(make('ELE_StrikeTruck','ELE Warhaul Storm Shadow Launcher','Truck and lifting rails in a single part, with two Storm Shadow cruise missiles kept as stock. Each becomes real only when it is made ready to fire.',11.8,71000,2,'ELE_TruckIVA',9000,base('TrailerRail'),nodes(rq,'rail',dy,dz),[wh(),tr(),*lift(rq),store('ELE.StormShadow','rail','1,2',1,2,'Cruise missiles',3,('hang',T))],'0, -2.2, 0.35'))
pb,pt=A['ELE_Pantsir'],A['ELE_PantsirTurret']; tn=[(k,f'{q[0]:g}, {q[2]-3.2:g}, {-q[1]-.15:g}, 0, 1, 0, 0') for k,q in((k,[float(x) for x in v.split(',')]) for k,v in re.findall(r'\n\t(node_stack_tube\d+) = ([^\n]*)',pt))]
O2.append(make('ELE_AirDefence','ELE Warhaul Air Defence','Truck, gun and missile turret and radar in a single part. Twelve missiles are kept inside the tubes; the next two are always ready.',11.5,52000,4,'ELE_PantsirIVA',10000,[model('BDArmoryAvionics/Parts/Truck/Pantsir'),model('BDArmoryAvionics/Parts/Truck/PantsirTurret','0, -3.2, -0.15','-90, 0, 0')],tn,[mod('ModuleELERoadWheels',('axles','1.5,0.3,-2.3,-3.35')),tr(),*mods(pb,'ModuleAnimateGeneric'),*mods(pt,'ModuleTurret','ModuleELEMuzzle','ModuleWeapon','MissileTurret','ModuleELEMount','ModuleRadar'),store('ELE.PantsirMissile','tube','1,7,2,8,3,9,4,10,5,11,6,12',2,12,'SAMs',.8),*blocks(pt,'RESOURCE')],'0, -0.9, 0.55',ec=2400))
mc=C['ELE_MissileCarrier']; FITS=(('ELE.Firebrand','1.35','7',2,'hatch',0),('ELE.Reckoning','3.55','16.75',1,'blast',0),('ELE.Nightfall','1.4','6',2,'blast',0),('harpScud','1.45','10',1,'hatch',0),('harpTomahawkConv','1.85','4.25',1,'hatch',1))
mn=[(k,v) for k,v in re.findall(r'\n\t(node_stack_\w+) = ([^\n]*)',mc)]
O2.append(make('ELE_MissileTruck','ELE Warhaul Missile Carrier',val(mc,'description').split('Right-click')[0].strip()+' All one part, wheels included. Pick the missile with a right click in the hangar: the tubes and the number of axles follow. The missile is kept as stock and becomes real only when it is made ready.',15.5,33000,2,'ELE_TruckIVA',14000,[model('BDArmoryAvionics/Parts/Carrier/MissileCarrier')],mn,[mod('ModuleELERollGuard',('maxSideways',3)),*mods(mc,'ModuleELECarrier','ModuleTurret','MissileTurret','ModuleELEErector'),mod('ModuleELERoadWheels'),tr().replace('accel = 3','accel = 2.4'),
 mod('ModuleELEStore',('fits',';'.join(','.join(map(str,f)) for f in FITS)),('prefix','tube'),('use','1'),('ready',1),('maxRounds',2),('rounds',1),('interval',3),('label','Missile'))],val(mc,'CoMOffset'),fuel=110,ec=1200))
open(O+'/Launchers.cfg','w').write('// ELE launchers, each a single part made of the older models. Written by blender/ground/fuse.py\n'+'\n'.join(O2)+'\n')
for k,(n,t,d) in enumerate((('ELE.SAMTruck','ELE Warhaul SAM Launcher','One part. Four PAC-3 inside, radar on the cab.'),('ELE.LRTruck','ELE Warhaul LR-240 Launcher','One part. Four LR-240 inside, long-range radar on the cab.'),('ELE.StrikeTruck','ELE Warhaul Storm Shadow Launcher','One part. Two Storm Shadows inside.'),('ELE.AirDefence','ELE Warhaul Air Defence','One part. Twin 30 mm guns, twelve missiles inside, radar.'))):
    p='0,1.120,0'; r='0.707107,0,0,0.707107'; open(f'{SH}/{t}.craft','w').write(f'ship = {t}\nversion = 1.12.5\ndescription = {d}\ntype = SPH\nsize = 2.8,4.2,10\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Rover\n'+node('PART',('part',f'{n}_{4200000321+k}'),('partName','Part'),('pos',p),('attPos','0,0,0'),('attPos0',p),('rot',r),('attRot','0,0,0,1'),('attRot0',r),('mir','1,1,1'),('symMethod','Mirror'),('autostrutMode','Off'),('rigidAttachment','False'),('istg',0),('resPri',0),('dstg',0),('sidx',-1),('sqor',-1),('sepI',0),('attm',0),('modCost',0),('modMass',0),('modSize','0,0,0'))+'\n')
for k,(t,m,n) in enumerate((('Firebrand','ELE.Firebrand',2),('ICBM','ELE.Reckoning',1),('Nightfall','ELE.Nightfall',2),('Scud','harpScud',1),('Tomahawk','harpTomahawkConv',1),('empty','harpScud',0))):
    F={f[0]:f for f in FITS}[m]; p='0,1.120,0'; r='0.707107,0,0,0.707107'; md=mod('ModuleELECarrier',('isEnabled','True'),('diameter',F[1]),('length',F[2]),('tubes',F[3]),('cap',F[4]))+'\n'+mod('ModuleELEStore',('isEnabled','True'),('missile',m),('rounds',n))
    open(f'{SH}/ELE Missile Carrier {t}.craft','w').write(f'ship = ELE Missile Carrier {t}\nversion = 1.12.5\ndescription = One part. The missile is inside.\ntype = SPH\nsize = 3,4,16\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Rover\n'+node('PART',('part',f'ELE.MissileTruck_{4200000340+k}'),('partName','Part'),('pos',p),('attPos','0,0,0'),('attPos0',p),('rot',r),('attRot','0,0,0,1'),('attRot0',r),('mir','1,1,1'),('symMethod','Mirror'),('autostrutMode','Off'),('rigidAttachment','False'),('istg',0),('resPri',0),('dstg',0),('sidx',-1),('sqor',-1),('sepI',0),('attm',0),('modCost',0),('modMass',0),('modSize','0,0,0'),md)+'\n')
print('fused',len(O2),[len(re.findall('MODULE',x)) for x in O2])
