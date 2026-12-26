# configs and crafts for crates, forklift and crane. args: parts folder, craft folders...
import sys,os,re; H=os.path.dirname(os.path.abspath(__file__)); _a=sys.argv; sys.argv=['x',H+'/tmp_cfg/P']; os.makedirs(H+'/tmp_cfg/P',exist_ok=True)
import shutil; shutil.copytree(_a[1]+'/../Truck',H+'/tmp_cfg/Truck',dirs_exist_ok=True,ignore=lambda d,n:[q for q in n if not q.endswith('.cfg')])
exec(open(H+'/craft.py').read()); sys.argv=_a; out=_a[1]; D3=dims
KIT={'S':('ELE_CrateSmall','ELE Bomb Crate','bahaMk82Bomb',.22,350,2.6,'bombs, Mavericks and other short weapons'),'M':('ELE_CrateMedium','ELE Missile Crate','bahaAim120',.34,520,3.2,'AMRAAMs, Sidewinders, HARMs and most aircraft weapons'),'L':('ELE_CrateLong','ELE Long Missile Crate','bahaPac-3',.55,780,3.6,'PAC-3s, cruise missiles and other long weapons')}
def crate(g):
    n,title,mun,mass,cost,mx,what=KIT[g]; (w,l,h),(W,L,T)=getattr(D3.crates,g)
    return f'''PART
{{
	name = {n}
	module = Part
	author = ELE
	MODEL
	{{
		model = BDArmoryAvionics/Parts/Loaders/Crate{g}
	}}
	rescaleFactor = 1
	node_stack_stackUp = 0, 0, {-(T-.5):.4g}, 0, 0, -1, 1
	node_stack_stackDown = 0, 0, 0.5, 0, 0, 1, 1
	node_attach = 0, 0, 0.5, 0, 0, -1
	attachRules = 1,1,1,1,1
	TechRequired = start
	entryCost = 0
	cost = {cost}
	category = Cargo
	subcategory = 0
	title = {title}
	manufacturer = Enhanced Lethality Edition
	description = A crate on a pallet for {what}. Right-click to choose any BDArmory weapon that fits. The ELE loader trucks take weapons from it, and Refresh fills it up again as often as you like. Crates stack and line themselves up. Lift them with an ELE forklift or the yard crane and tie it down in a cargo aircraft.
	tags = crate pallet munitions weapons cargo missile bomb ammo refresh ele
	mass = {mass}
	dragModelType = default
	maximum_drag = 0.3
	minimum_drag = 0.3
	angularDrag = 2
	crashTolerance = 30
	breakingForce = 2000
	breakingTorque = 2000
	maxTemp = 1400
	fuelCrossFeed = False
	bulkheadProfiles = size1, srf
	MODULE
	{{
		name = ModuleELECrate
		inner = {w}, {l}, {h}
		outer = {W}, {L}, {T}
		deck = 0.2
		under = -0.5
		maxLoad = {mx}
		munition = {mun}
	}}
}}
'''
F,Y=dims.fork,dims.yard
fork=part(F,'ELE_Forklift','Forklift','ELE Forklift','Lifts weapon crates and pallets up to 4.5 t and sets them down on the ground, a truck or the floor of a cargo aircraft, up to 3.2 m high. Drive up to a crate and press 1 to pick it up, press 1 again to put it down. I and K move the forks.','forklift crate pallet cargo loader truck rover ele',5.6,6800,1,'0.0, -0.45, 0.25',wn(F,0),mod(name='ModuleELEDriver',seat='0, -0.36, 0.5',wheel='0, 0.155, 0.67',wheelSize=.17,wheelTilt=0,levers='0.28, 0.2, 0.66')+mod(name='ModuleELELifter',crew=2,crane='False',maxMass=4.5,lowest=round(F.TOP-F.O[2],3),highest=round(F.HIGH-F.O[2],3),liftSpeed=.5,face=F.FACE,pocket=F.TOP),False)
yard=part(Y,'ELE_YardCrane','YardCrane','ELE Yard Crane','A mobile crane for weapon crates up to 8 t, reaching 12.9 m. Park near a crate and press 1: the crane finds it and picks it up. J and L turn, H and N move the hook out and in, I and K raise and lower it, Q and E turn the crate. Press 1 again to put it down; over another crate or a truck bed it lines the load up by itself.','crane mobile crate cargo loader truck rover ele',14.5,15400,2,'0.0, -0.2, 0.40',wn(Y,0),mod(name='ModuleELELifter',crane='True',maxMass=8,lowest=round(.35-Y.O[2],3),highest=9.5,liftSpeed=.5,retracted=Y.L0,extended=Y.EXT,nearest=2.6)+mod(name='ModuleAnimateGeneric',animationName='YardJacks',isOneShot='false',startEventGUIName='Lower jacks',endEventGUIName='Raise jacks',actionGUIName='Toggle jacks',allowManualControl='true'),False)
fork,yard=[_r.sub(r'(name = ModuleELERollGuard\n)',r'\1\t\tmaxSideways = 3\n',t) for t in(fork,yard)]
open(out+'/Crates.cfg','w',newline='\n').write('// ELE weapon crates, forklift and yard crane.\n'+'\n'.join([crate(g) for g in 'SML']+[fork,yard.rstrip()+'\n']))
def veh(D,title,nm,steer,drive,desc,size): D.RACK=[]; return truck(D,title,nm,steer,drive,[],desc,size)
def one(g): n,title,*_=KIT[g]; (_,(W,L,T))=getattr(D3.crates,g); return f'ship = {title}\nversion = 1.12.5\ndescription = Right-click to choose the weapon inside and to refresh it.\ntype = SPH\nsize = {W},{T},{L}\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Base\n'+block(4200000001,n.replace('_','.'),(0,.55,0),CAB,[],[])
for d in _a[2:]:
    w=lambda n,t:open(f'{d}/{n}.craft','w',newline='\n').write(t)
    w('ELE Forklift',veh(F,'ELE Forklift','ELE.Forklift','ELE.TruckWheelDrive','ELE.TruckWheelSteer','Drive with WASD (rover controls), B is the brake. 1 picks up a crate and puts it down, I and K move the forks.','1.6,2.4,4.9'))
    w('ELE Yard Crane',veh(Y,'ELE Yard Crane','ELE.YardCrane','ELE.MilWheelSteer','ELE.MilWheelDrive','Drive with WASD (rover controls), B is the brake. 1 picks up a crate and puts it down. J L turn, H N out and in, I K up and down.','2.4,3,7.9'))
    for g in 'SML': w(KIT[g][1],one(g))
