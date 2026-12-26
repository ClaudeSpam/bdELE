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
	description = A crate on a pallet for {what}. Right-click to choose any BDArmory weapon that fits. The ELE loader trucks take weapons from it, and Refresh fills it up again as often as you like. Lift it with the ELE forklift or yard crane and tie it down in a cargo aircraft.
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
F=dims.bigfork; F.RACK=[]
t=part(F,'ELE_HeavyForklift','HeavyForklift','ELE Heavy Forklift','A six-wheel forklift for the biggest pallets: 18 t, enough for two ballistic missile pallets on top of each other, up to 5.2 m high. Drive up to a pallet and press 1 to pick it up, press 1 again to put it down. Over another pallet or a truck bed it lines the load up by itself. Forks down take the whole stack, forks raised to an upper pallet take that one. I and K move the forks.','forklift heavy pallet crate stack cargo loader ballistic missile rover ele',24,21500,1,'0.0, -0.95, 0.35',wn(F,0),mod(name='ModuleELELifter',crane='False',crew=3,maxMass=18,lowest=round(F.TOP-F.O[2],3),highest=round(F.HIGH-F.O[2],3),liftSpeed=.55,face=F.FACE,pocket=F.TOP)+mod(name='ModuleELEDriver',seat=f'{F.SEAT[0]}, {F.SEAT[1]+.03:.3g}, {F.SEAT[2]-F.O[2]:.3g}',wheel=f'{F.WHEEL[0]}, {F.WHEEL[1]}, {F.WHEEL[2]-F.O[2]:.3g}',wheelSize=.15,wheelTilt=28,levers='0.41, -0.13, 0.95'),False)
t=re.sub(r'(name = ModuleELERollGuard\n)(?:\t\tmaxSideways = .*\n)?',r'\1\t\tmaxSideways = 2\n',t)
open(out+'/HeavyForklift.cfg','w',newline='\n').write('// ELE heavy forklift.\n'+t.rstrip()+'\n')
tr=truck(F,'ELE Heavy Forklift','ELE.HeavyForklift','S','S',[],'Drive with WASD (rover controls), B is the brake. 1 picks up a pallet or a stack and puts it down, I and K move the forks.','2.4,3.3,7.7')
tr=re.sub(r'\bS_(42000000\d\d)',lambda m:('ELE.HeavyWheelDrive_' if (int(m[1])-4200000010)//2 in(0,1) else 'ELE.HeavyWheelSteer_')+m[1],tr)
for d in _a[2:]: open(d+'/ELE Heavy Forklift.craft','w',newline='\n').write(tr)
