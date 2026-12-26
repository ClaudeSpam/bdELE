"""Part files and the ready-to-launch crafts. args: craft output folders"""
import sys,os,math,re; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H+'/../truck']; from rigs import block,srf
G=H+'/../../bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Strategic'
def part(name,model,title,desc,tags,mass,cost,nodes,mods,rules='1,1,1,0,1',cat='bdacategory = Missiles',temp=2600,tol=12,extra=''):
    m=''.join('\tMODULE\n\t{\n'+''.join(f'\t\t{k} = {v}\n' for k,v in q)+'\t}\n' for q in mods)
    return f'''PART
{{
	name = {name}
	module = Part
	author = ELE
	rescaleFactor = 1
{''.join(chr(9)+n+chr(10) for n in nodes)}	attachRules = {rules}
	TechRequired = start
	entryCost = 0
	cost = {cost}
	category = none
	subcategory = 0
	title = {title}
	manufacturer = Enhanced Lethality Edition
	description = {desc}
	tags = {tags} nuclear nuke atomic strategic weapon ele
	mass = {mass}
	dragModelType = default
	maximum_drag = 0.1
	minimum_drag = 0.1
	angularDrag = 1
	crashTolerance = {tol}
	breakingForce = 900000
	breakingTorque = 900000
	maxTemp = {temp}
	maxPressure = 40000
	bulkheadProfiles = size1, srf
	{cat}
{extra}	MODEL
	{{
		model = BDArmoryAvionics/Parts/Strategic/{model}
	}}
{m}}}
'''
def nuke(kt,r,name): return [('name','BDModuleNuke'),('yield',kt),('thermalRadius',r),('fluence',1),('isEMP','false'),('reportingName',name)]
def ml(short,**k): return [('name','MissileLauncher'),('shortName',short)]+[(a,(str(b).lower() if isinstance(b,bool) else b)) for a,b in k.items()]
GROUND=dict(engageAir=False,engageMissile=False,engageGround=True,engageSLW=False)
SND=dict(audioClipPath='BDArmory/Sounds/rocketLoop',boostClipPath='BDArmory/Sounds/rocketLoop')
X='BDArmory/Models/exhaust/'
P=[]
P.append(part('ELE_Reckoning','Reckoning','Reckoning ICBM','Two-stage intercontinental missile, 800 kilotons. Stand it on its launch table, give it a GPS target and stay a long way back. The first stage drops off after 20 seconds. Everything within about 3 km of the target is hit.','icbm ballistic missile rocket reckoning silo',34,480000,
 ['node_stack_bottom = 0, 0, -8.02, 0, 0, -1, 1'],[ml('Reckoning',thrust=1150,cruiseThrust=380,dropTime=0,boostTime=20,cruiseTime=60,cruiseDelay=.6,boosterMass=13.5,decoupleBoosters=True,boosterDecoupleSpeed=-9,guidanceActive=True,maxTurnRateDPS=9,decoupleSpeed=3,decoupleForward=True,**SND,exhaustPrefabPath=X+'largeExhaust',boostTransformName='Stage1',boostExhaustTransformName='boostExhaust',boostExhaustPrefabPath=X+'largeExhaust',optimumAirspeed=2600,aero=True,liftArea=.06,steerMult=6,maxTorque=5200,torqueRampUp=600,vacuumSteerable=True,missileType='missile',homingType='agmballistic',BallisticOverShootFactor=.6,BallisticAngle=55,targetingType='gps',maxOffBoresight=360,lockedSensorFOV=6,minStaticLaunchRange=20000,maxStaticLaunchRange=400000,DetonationDistance=0,**GROUND),nuke(800,3000,'Reckoning Warhead')],'1,0,0,0,1'))
P.append(part('ELE_ReckoningStand','ReckoningStand','Reckoning Launch Table','Launch table and cable mast for the Reckoning missile. Has its own computer and batteries, so a table, a weapon manager and a missile make a complete launch site. It stays standing when the missile goes.','icbm launch pad table stand',14,18000,
 ['node_stack_top = 0, 1.9, 0, 0, 1, 0, 1','node_stack_bottom = 0, 0, 0, 0, -1, 0, 2','node_attach = 0, 0, 0, 0, -1, 0'],[[('name','ModuleCommand'),('minimumCrew',0)],[('name','ModuleSAS')]],'1,1,1,1,0','bdacategory = Misc',4000,60,'\tCoMOffset = 0, 0.6, 0\n\tvesselType = Base\n\tRESOURCE\n\t{\n\t\tname = ElectricCharge\n\t\tamount = 2000\n\t\tmaxAmount = 2000\n\t}\n'))
cr=dict(dropTime=.3,guidanceActive=True,DetonationDistance=0,decoupleForward=False,targetingType='gps',homingType='Cruise',terminalGuidanceShouldActivate=False,maxOffBoresight=360,lockedSensorFOV=6,vacuumSteerable=True,aero=True,minLaunchSpeed=0)
P.append(part('ELE_Nightfall','Nightfall','Nightfall Nuclear Cruise Missile','Stealth-shaped cruise missile, 150 kilotons. The wings swing out after release, then it flies low and quiet to a GPS target up to 250 km away. Fits aircraft pylons and, with wings folded, the Leviathan submarine\'s missile tubes.','cruise missile stealth nightfall air launched vls',1.5,95000,
 ['node_stack_top = 0, 0.26, -0.7, 0, 1, 0, 0','node_stack_bottom = 0, 0, -2.80, 0, 0, -1, 1','node_attach = 0, 0.26, -0.7, 0, 1, 0'],[ml('Nightfall',thrust=60,cruiseThrust=14,boostTime=5,cruiseTime=1100,decoupleSpeed=7,maxTurnRateDPS=25,CruiseSpeed=260,CruiseAltitude=70,CruisePredictionTime=14,optimumAirspeed=260,audioClipPath='BDArmory/Sounds/jet',boostClipPath='BDArmory/Sounds/rocketLoop',boostTransformName='boostTransform',boostExhaustTransformName='boostTransform',boostExhaustPrefabPath=X+'mediumExhaust',exhaustPrefabPath=X+'smallExhaust',agmDescentRatio=1.2,maxAoA=32,deployAnimationName='NightfallWings',deployedDrag=.011,deployTime=.8,liftArea=.0090,steerMult=8,maxTorque=110,torqueRampUp=50,minStaticLaunchRange=6000,maxStaticLaunchRange=250000,**cr,**GROUND),nuke(150,1500,'Nightfall Warhead')]))
P.append(part('ELE_Firebrand','Firebrand','Firebrand Ramjet Nuclear Missile','Ramjet missile, 300 kilotons. A rocket kick, then the side intakes light and it runs to a GPS target at about Mach 3. Very hard to shoot down. Release it with 20 km or more to go.','cruise missile ramjet supersonic firebrand air launched',2.6,140000,
 ['node_stack_top = 0, 0.32, -0.3, 0, 1, 0, 0','node_stack_bottom = 0, 0, -3.32, 0, 0, -1, 1','node_attach = 0, 0.32, -0.3, 0, 1, 0'],[ml('Firebrand',thrust=230,cruiseThrust=78,boostTime=8,cruiseTime=160,decoupleSpeed=7,maxTurnRateDPS=20,CruiseSpeed=1000,CruiseAltitude=2500,CruisePredictionTime=14,optimumAirspeed=1000,**SND,boostTransformName='boostTransform',boostExhaustTransformName='boostTransform',boostExhaustPrefabPath=X+'largeExhaust',exhaustPrefabPath=X+'mediumExhaust',agmDescentRatio=1.4,maxAoA=20,liftArea=.0045,dragArea=.0028,steerMult=8,maxTorque=220,torqueRampUp=80,minStaticLaunchRange=15000,maxStaticLaunchRange=150000,**cr,**GROUND),nuke(300,2000,'Firebrand Warhead')]))
bomb=dict(thrust=0,cruiseThrust=0,boostTime=0,missileType='bomb',DetonationDistance=0)
P.append(part('ELE_Ember','Ember','Ember Guided Nuclear Bomb','Slim guided bomb for fighters, 50 kilotons. Drop it high and it steers itself to a GPS target.','bomb gravity guided ember air dropped',.35,42000,
 ['node_stack_top = 0, 0.19, 0, 0, 1, 0, 0','node_attach = 0, 0.19, 0, 0, 1, 0'],[ml('Ember',**bomb,dropTime=1,cruiseTime=180,decoupleSpeed=3,guidanceActive=True,maxTurnRateDPS=20,targetingType='gps',gpsUpdates=.5,homingType='AGMBallistic',optimumAirspeed=300,aero=True,liftArea=.0028,steerMult=4,maxTorque=7,maxOffBoresight=360,minStaticLaunchRange=500,maxStaticLaunchRange=30000,**GROUND),nuke(50,1100,'Ember Warhead')]))
brake=dict(guidanceActive=False,homingType='none',targetingType='none',useSimpleDrag=True,simpleStableTorque=5,simpleDrag=.01,simpleCoD='0,0,-2',liftArea=0)
P.append(part('ELE_Anvil','Anvil','Anvil Retarded Nuclear Bomb','Heavy bomb, 340 kilotons. Four brake panels snap open after release and slow it down so the aircraft that dropped it can get away. Drop it from 3 km or higher.','bomb gravity anvil air dropped retarded brake',1.1,60000,
 ['node_stack_top = 0, 0.37, 0.4, 0, 1, 0, 0','node_attach = 0, 0.37, 0.4, 0, 1, 0'],[ml('Anvil',**bomb,**brake,decoupleSpeed=3,rndAngVel=1,deployAnimationName='AnvilBrakes',deployedDrag=.20,deployTime=.45,**GROUND),nuke(340,2100,'Anvil Warhead')]))
P.append(part('ELE_OldKing','OldKing','Old King Superbomb','Nine tonnes, nine megatons. It opens four huge brake panels and falls slowly, which is the only reason anyone ever flew home. Drop it from as high as the aircraft will go, then leave at full power.','bomb gravity superbomb megaton old king air dropped',9,350000,
 ['node_stack_top = 0, 1.2, 0, 0, 1, 0, 1','node_attach = 0, 1.2, 0, 0, 1, 0'],[ml('Old King',**bomb,**brake,decoupleSpeed=4,rndAngVel=.4,deployAnimationName='OldKingBrakes',deployedDrag=.32,deployTime=1.2,**GROUND),nuke(9000,5500,'Old King Warhead')]))
open(G+'/Strategic.cfg','w',newline='\n').write('// ELE strategic weapons. The blasts are BDArmory\'s own nuclear module and effects.\n'+''.join(P).replace('PART\n{','PART:NEEDS[BDArmory]\n{') if 0 else '// ELE strategic weapons. The blasts are BDArmory\'s own nuclear module and effects.\n'+''.join(P))
S=math.sqrt(.5); UPQ=(-S,0,0,S)        # nose (+z) up
def site():
    st='ELE.ReckoningStand_4240000001'; mi='ELE.Reckoning_4240000002'; wm='missileController_4240000003'
    h='ship = ELE Reckoning Launch Site\nversion = 1.12.5\ndescription = ICBM on its launch table. Pick a GPS target in the BDArmory window, select Reckoning, fire, and be a long way from wherever it lands.\ntype = SPH\nsize = 6,20,6\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Base\n'
    w=block(4240000003,'missileController',(2.53,1.75,-.62),(0,0,0,1)); w=srf(w,st); i=w.rstrip().rfind('}'); w=w[:i]+'\tMODULE\n\t{\n\t\tname = MissileFire\n\t\tisEnabled = True\n\t\tguardRange = 200000\n\t}\n}\n'
    return h+block(4240000001,'ELE.ReckoningStand',(0,0,0),(0,0,0,1),[mi,wm],[('top',mi)])+block(4240000002,'ELE.Reckoning',(0,9.92,0),UPQ,(),[('bottom',st)])+w
def bomber():
    """The airlifter with two superbombs inboard, two cruise missiles and two ramjets outboard."""
    a=os.path.abspath(H+'/../airlifter'); sys.path[:0]=[a]; import importlib.util as u; q=u.spec_from_file_location('lift',a+'/craft.py'); v=sys.argv; sys.argv=['x']; c=u.module_from_spec(q); q.loader.exec_module(c); sys.argv=v; t=c.craft().replace('ship = ELE Stratohaul\n','ship = ELE Stratohaul Bomber\n').replace('Heavy airlifter. Two truck-and-trailer rigs fit side by side with room behind them.','Heavy bomber conversion of the airlifter: two Old King superbombs, two Firebrands and two Nightfalls under the wings.')
    wing=c.wing; blocks=[]; ids={'R':re.search(r'part = (ELE\.LiftWingIn_\d+)',t).group(1)}; allw=re.findall(r'part = (ELE\.LiftWingIn_\d+)',t); ow=re.findall(r'part = (ELE\.LiftWingOut_\d+)',t); n=4250000000
    for x,nm,top,dy in((6.6,'OldKing',(1.2,0),0),(16.3,'Firebrand',(.32,-.3),0),(19.2,'Nightfall',(.26,-.7),0)):
        for s,e in((0,1),(1,-1)):
            n+=1; le,ch,z=wing(x); y=le-ch*.42; par=(allw if x<14.6 else ow)[s]; ly=.055*ch   # hang just under the skin
            py='ELE.LiftWing' and par; b=srf(block(n,'ELE.'+nm,(x*e,z-ly-top[0]+c.UPY+.02,y-top[1]),(0,0,0,1)),par); blocks.append(b); t=t.replace(f'part = {par}\n',f'part = {par}\n@@{par}@@ELE.{nm}_{n}\n',1)
    for m in re.findall(r'@@(.+?)@@(.+?)\n',t): pass
    out=[]; pend=[]
    for l in t.split('\n'):
        if l.startswith('@@'): pend.append(l.split('@@')[2]); continue
        out.append(l)
        if l.strip().startswith('modSize') and pend: out+= [f'\tlink = {p}' for p in pend]; pend=[]
    t='\n'.join(out); no=re.search(r'part = (ELE\.LiftNose_\d+)',t).group(1); wm=srf(block(4250000090,'missileController',(0,c.UPY+3.05,1.0),(0,0,0,1)),no); i=wm.rstrip().rfind('}'); wm=wm[:i]+'\tMODULE\n\t{\n\t\tname = MissileFire\n\t\tisEnabled = True\n\t}\n}\n'
    j=t.index('modSize'); j=t.index('\n',j)+1; t=t[:j]+'\tlink = missileController_4250000090\n'+t[j:]; return t+''.join(blocks)+wm
for d in sys.argv[1:]:
    open(d+'/ELE Reckoning Launch Site.craft','w',newline='\n').write(site()); open(d+'/ELE Stratohaul Bomber.craft','w',newline='\n').write(bomber())
print('CFG ok',len(P),'parts')
