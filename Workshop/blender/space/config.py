"""Part configs and ready craft files."""
import os,sys; sys.path.insert(0,'D:/KSP_Dev/blender/truck'); from rigs import block
M='D:/KSP_Dev/bdELE/BDArmoryAvionics'; O=M+'/GameData/BDArmoryAvionics/Parts/Space'; V=M+'/Ships/VAB'; T='D:/KSP_Dev/warm/craft'; [os.makedirs(d,exist_ok=True) for d in(O,V,T)]
def node(n,*l,ind=1):
    t='\t'*ind; o=f'{t}{n}\n{t}{{\n'
    for x in l: o+=x if isinstance(x,str) and '\n' in x else f'{t}\t{x}\n'
    return o+f'{t}}}\n'
mod=lambda n,*l:node('MODULE','name = '+n,*l)
res=lambda n,a:node('RESOURCE','name = '+n,f'amount = {a}',f'maxAmount = {a}')
prop=lambda n,r,flow=None,g=True,ind=2:node('PROPELLANT','name = '+n,f'ratio = {r}',*(['DrawGauge = True'] if g else []),*([f'resourceFlowMode = {flow}'] if flow else []),ind=ind)
curve=lambda n,*k:node(n,*['key = '+x for x in k],ind=2)
def head(name,title,desc,mass,cost,cat,extra,tags): return ['module = Part','name = '+name,'author = Enhanced Lethality Edition','rescaleFactor = 1','TechRequired = start','entryCost = 0',f'cost = {cost}',f'category = {cat}','subcategory = 0','title = '+title,'manufacturer = Enhanced Lethality Edition','description = '+desc,'attachRules = 1,0,1,0,0',f'mass = {mass}','dragModelType = default','maximum_drag = 0.2','minimum_drag = 0.2','angularDrag = 2','breakingForce = 20000','breakingTorque = 20000','fuelCrossFeed = False','vesselType = Probe','tags = '+tags]+extra
def rcs(p,isp): return mod('ModuleRCSFX','stagingEnabled = False','thrusterTransformName = coldgas',f'thrusterPower = {p}','resourceFlowMode = NO_FLOW','runningEffectName = jets',prop('MonoPropellant',1,'NO_FLOW',False),curve('atmosphereCurve',f'0 {isp}',f'1 {isp*.4:.0f}','4 0.001'))
JETS=node('jets',node('AUDIO_MULTI_POOL','channel = Ship','transformName = coldgas','clip = sound_rocket_mini','volume = 0.0 0.0','volume = 0.1 0.0','volume = 0.5 0.05','volume = 1.0 0.1','pitch = 0.0 0.75','pitch = 1.0 1.5','loop = true',ind=3),node('MODEL_MULTI_PARTICLE','modelName = Squad/FX/Monoprop_small','transformName = coldgas','emission = 0.0 0.0','emission = 0.1 0.0','emission = 1.0 1.0','speed = 0.0 0.8','speed = 1.0 1.0','localRotation = -90, 0, 0',ind=3),ind=2)
def flame(n,tr,vol): return node(n,node('AUDIO','channel = Ship','clip = sound_rocket_hard','volume = 0.0 0.0',f'volume = 1.0 {vol}','pitch = 0.0 0.4','pitch = 1.0 1.0','loop = true',ind=3),node('MODEL_MULTI_PARTICLE','modelName = Squad/FX/ks25_Exhaust','transformName = '+tr,'emission = 0.0 0.0','emission = 0.05 0.0','emission = 0.075 0.25','emission = 1.0 1.0','speed = 0.0 0.5','speed = 1.0 1.2','localPosition = 0, 0, 0.05',ind=3),ind=2)
def engine(g,n,first): return mod('ModuleEnginesFX','engineID = '+g.lower(),'thrustVectorTransformName = thrust'+g,'runningEffectName = burn'+g,'exhaustDamage = True','ignitionThreshold = 0.1','minThrust = 0',f'maxThrust = {330*n}','heatProduction = 60','fxOffset = 0, 0, 0','EngineType = LiquidFuel','useEngineResponseTime = False','stagingEnabled = False',prop('LiquidFuel',.9),prop('Oxidizer',1.1),curve('atmosphereCurve','0 320','1 292','6 0.001'))+mod('ModuleGimbal','gimbalTransformName = gimbal'+g,'gimbalRange = 6','useGimbalResponseSpeed = true','gimbalResponseSpeed = 12')
def command(sas,ec): return mod('ModuleCommand','minimumCrew = 0','defaultControlPointDisplayName = Up',node('RESOURCE','name = ElectricCharge',f'rate = {ec}',ind=2))+mod('ModuleSAS',f'SASServiceLevel = {sas}')
def antenna(kind,power): return mod('ModuleDataTransmitter','antennaType = '+kind,'packetInterval = 0.6','packetSize = 2','packetResourceCost = 12','requiredResource = ElectricCharge',f'antennaPower = {power}','antennaCombinable = '+('True' if kind=='RELAY' else 'False'))
def wheel(t): return mod('ModuleReactionWheel',f'PitchTorque = {t}',f'YawTorque = {t}',f'RollTorque = {t}',node('RESOURCE','name = ElectricCharge',f'rate = {max(.05,t*.012):.3f}',ind=2))
def write(name,body): open(f'{O}/{name}.cfg','w',newline='\n').write(node('PART',*body,ind=0))
mdl=lambda m:node('MODEL','model = BDArmoryAvionics/Parts/Space/'+m)
z=13.0; cg='0, -3.5, 0'
write('SatLifter',head('ELE_SatLifter','ELE Satellite Lifter','Carries one satellite to the orbit you choose, lets it go, comes back and lands on its own legs where it started. Set the orbit height and tilt, then press Launch and come back.',16.4,68000,'Pods',['maxTemp = 2900','skinMaxTemp = 3000','emissiveConstant = 0.9','crashTolerance = 14',f'CoMOffset = {cg}',f'CoPOffset = {cg}',f'CoLOffset = {cg}',f'CenterOfBuoyancy = {cg}','bulkheadProfiles = size3','node_stack_payload = 0, 4.56, 0, 0, 1, 0, 2','stackSymmetry = 0',mdl('SpaceLifter')],'rocket launch satellite reusable lander booster ele')
 +[node('EFFECTS',flame('burnCentre','thrustCentre',.7),flame('burnPair','thrustPair',.8),flame('burnFour','thrustFour',1),JETS)]
 +[command(3,.03),wheel(60),engine('Centre',1,1),engine('Pair',2,0),engine('Four',4,0),rcs(6,220),antenna('DIRECT',50000000),mod('ModuleELESatLifter'),res('LiquidFuel',11700),res('Oxidizer',14300),res('MonoPropellant',150),res('ElectricCharge',3000)])
S={ # origin height, dry mass, fuel units, thrust, arrays, needs, title, text
'Eye':(1,1.7,150,4,7,2.4,'Picture','A telescope that looks down. Sees craft and bases below it, by daylight only and close to straight down, so low orbits with a high tilt suit it.'),
'Radar':(1,2.4,200,4,16,7,'Radar','Finds vehicles and ships by day and night, off to both sides of its track. Not straight below.'),
'Relay':(1,1.8,220,4,11,4,'Relay','Joins units beyond the horizon to the data link while it sees both ends. Best high up over one place.'),
'Nav':(1,1.2,150,3,6,2,'Navigation','Four at work open the service. From then on GPS weapons need four in view to be fully accurate.'),
'Watch':(1,1.4,190,3,5,1.6,'Launch Warning','Sees the heat of burning missiles over the whole half of the planet below it. Best high up.'),
'Scout':(.7,.45,110,1.5,2.5,.7,'Inspector','Reports on craft in orbit around it, and holds its place 40 m beside one.')}
K={'Eye':'Wing0,Wing1','Radar':'','Relay':'','Nav':'','Watch':'','Scout':''}
import json
for k,(o,m,f,th,p,need,ti,tx) in S.items():
    n=len(json.load(open(f'D:/KSP_Dev/blender/space/{k}.json'))['wing']); sun=','.join(f'Wing{i}' for i in range(n))
    write('Sat'+k,head('ELE_Sat'+k,f'ELE {ti} Satellite',tx+' Goes in the bay of the Satellite Lifter and unfolds itself once it is free.',m,int(9000+m*9000),'Pods',['maxTemp = 1600','crashTolerance = 8','CoMOffset = 0, 0, 0',f'node_stack_bottom = 0, {-o}, 0, 0, -1, 0, 1','stackSymmetry = 0','bulkheadProfiles = size1',mdl('Space'+k)],'satellite orbit probe ele '+k.lower())
     +[node('EFFECTS',flame('burn','motor',.15).replace('ks25_Exhaust','Monoprop_big'),JETS)]
     +[command(3,.02),wheel(3 if k!='Scout' else .8),mod('ModuleEnginesFX','thrustVectorTransformName = motor','runningEffectName = burn','exhaustDamage = False','ignitionThreshold = 0.1','minThrust = 0',f'maxThrust = {th}','heatProduction = 20','fxOffset = 0, 0, 0','EngineType = MonoProp','useEngineResponseTime = False','stagingEnabled = False',prop('MonoPropellant',1,'NO_FLOW'),curve('atmosphereCurve','0 290','1 90','4 0.001')),
       rcs(.25 if k!='Scout' else .08,240),antenna('RELAY' if k=='Relay' else 'DIRECT',{'Relay':2000000000}.get(k,100000000)),mod('ModuleELESatellite',f'kind = {k}',f'poses = Space{k}',f'sunNodes = {sun}',f'power = {p}',f'needs = {need}',*(['clothFile = BDArmoryAvionics/Parts/Space/PluginData/umbrella.bin'] if k=='Relay' else [])),res('MonoPropellant',f),res('ElectricCharge',int(need*700+200))])
def craft(path,name,desc,blocks,size): open(f'{path}/{name}.craft','w',newline='\n').write('\n'.join([f'ship = {name}','version = 1.12.5','description = '+desc,'type = VAB',f'size = {size}','steamPublishedFileId = 0','persistentId = 0','rot = 0,0,0,1','missionFlag = Squad/Flags/default','vesselType = Probe'])+'\n'+''.join(blocks))
Q=(0,0,0,1); L='ELE.SatLifter'; Y=13.2
craft(V,'ELE Satellite Lifter','Comes back and lands by itself. Set orbit height and tilt on the part, then press Launch and come back.',[block(4294000001,L,(0,Y,0),Q)],'10.7,26,10.7')
for i,(k,v) in enumerate(S.items()):
    s='ELE.Sat'+k; sid=4294000010+i; craft(V,f'ELE Lifter with {v[6]} Satellite',v[7],[block(4294000001,L,(0,Y,0),Q,[f'{s}_{sid}'],[('payload',f'{s}_{sid}_0|4.56|0')]),block(sid,s,(0,Y+4.56+v[0],0),Q,(),[('bottom',f'{L}_4294000001_0|{-v[0]}|0')])],'10.7,26,10.7')
    craft(T,f'Sat {k}','for the test',[block(sid,s,(0,2,0),Q)],'3,4,3')
print('configs and craft written')
