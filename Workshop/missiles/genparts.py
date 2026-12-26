# Writes the part files. Original configs; they use the shapes and models of the installed ProceduralParts mod.
shape='''	MODULE
	{{
		name = ProceduralPart
		textureSet = {tex}
		TECHLIMIT
		{{
			name = start
			diameterMin = 0.05
			diameterMax = 3
			lengthMin = 0.05
			lengthMax = 12
			volumeMin = 0
			volumeMax = Infinity
		}}
	}}
'''
def cyl(d,l): return f'''	MODULE
	{{
		name = ProceduralShapeCylinder
		displayName = Cylinder
		techRequired = start
		length = {l}
		diameter = {d}
	}}
'''
def cone(d,l): return f'''	MODULE
	{{
		name = ProceduralShapeBezierCone
		displayName = Nose cone
		techRequired = start
		selectedShape = Round #1
		length = {l}
		topDiameter = 0
		bottomDiameter = {d}
	}}
'''
def tank(name,dry,res,per): return f'''	MODULE
	{{
		name = TankContentSwitcher
		useVolume = true
		TANK_TYPE_OPTION
		{{
			name = {name}
			dryDensity = {dry}
			RESOURCE
			{{
				name = {res}
				unitsPerT = {per}
			}}
		}}
	}}
'''
def part(name,title,desc,cat,cost,extra,mods,models='',tags=''):
    open(f'GameData/ELEMissiles/Parts/{name}.cfg','w',newline='\n').write(f'''PART
{{
	name = {name}
	module = Part
	author = ELE
	MODEL
	{{
		model = ProceduralParts/Parts/cylinderTank
	}}
{models}	scale = 1
	rescaleFactor = 1
	node_stack_top = 0, 0.5, 0, 0, 1, 0, 0
	node_stack_bottom = 0, -0.5, 0, 0, -1, 0, 0
	node_attach = 0, 0, 0.5, 0, 0, -1, 1
	attachRules = 1,1,1,1,0
	TechRequired = advConstruction
	entryCost = 0
	cost = {cost}
	category = {cat}
	subcategory = 0
	title = {title}
	manufacturer = ELE Missile Works
	description = {desc}
	tags = ele missile modular procedural bda bdarmory {tags}
	mass = 0.1
	dragModelType = default
	maximum_drag = 0.2
	minimum_drag = 0.2
	angularDrag = 2
	crashTolerance = 12
	breakingForce = 2000
	breakingTorque = 2000
	maxTemp = 2600
	bulkheadProfiles = size0, srf
{extra}{mods}}}
''')
S=lambda t='Metal-Default': shape.format(tex=t)
part('eleMissileGuidance','ELE Guidance Section','The brain of a missile. Put it anywhere in the stack, add motors and a warhead, pick a seeker and an agility. It flies the missile itself, so fins are optional, and stages fire bottom first without action groups.','Control',800,'	vesselType = Probe\n	CrewCapacity = 0\n',
 S()+cone(.25,.4)+cyl(.25,.3)+tank('Battery',0.19,'ElectricCharge',20000)+'''	MODULE
	{
		name = ModuleCommand
		minimumCrew = 0
		hasHibernation = False
		RESOURCE
		{
			name = ElectricCharge
			rate = 0.01
		}
	}
	MODULE
	{
		name = ModuleSAS
		SASServiceLevel = 3
		standalone = True
	}
	MODULE
	{
		name = BDModularGuidance
		ForwardTransform = UpPositive
		UpTransform = ForwardNegative
	}
	MODULE
	{
		name = ModuleMissileBrain
	}
''',tags='guidance seeker radar heat')
bells=''.join(f'''	MODEL
	{{
		model = ProceduralParts/Parts/{m}
		position = 0, -1.25, 0
	}}
''' for m in('SRBBell','LowRatio','HighRatio'))
part('eleMissileMotor','ELE Missile Motor','Solid motor for missiles in any size. Stack several with decouplers between them for a multi-stage missile.','Propulsion',200,'''	stagingIcon = SOLID_BOOSTER
	fx_exhaustFlame_yellow = 0, 0, 0, 0, 1, 0, running
	fx_smokeTrail_medium = 0, 0, 0, 0, 1, 0, running
	sound_rocket_hard = running
	sound_vent_medium = engage
''',S()+cyl(.25,2.5)+tank('SolidFuel',0.174,'SolidFuel',800)+'''	MODULE
	{
		name = ModuleEngines
		thrustVectorTransformName = thrustTransform
		throttleLocked = True
		exhaustDamage = True
		allowShutdown = False
		ignitionThreshold = 0.1
		minThrust = 0
		maxThrust = 40
		heatProduction = 60
		PROPELLANT
		{
			name = SolidFuel
			ratio = 1
			DrawGauge = True
		}
		atmosphereCurve
		{
			key = 0 260
			key = 1 240
		}
	}
	MODULE
	{
		name = ProceduralSRB
		srbBellName = SRBBell
		thrustVectorTransformName = thrustTransform
		bottomAttachNodeName = bottom
		selectedBellName = Surface
		thrust = 40
		thrust1m = 800
		heatPerThrust = 10
		SRB_BELL
		{
			name = Surface
			gimbalRange = 0
			modelName = LowRatioBell
			bellChokeDiameter = 0.55
			chokeEndRatio = 0.55
			atmosphereCurve
			{
				key = 0 260
				key = 1 240
			}
		}
		SRB_BELL
		{
			name = Vacuum
			gimbalRange = 0
			modelName = HighRatioBell
			bellChokeDiameter = 0.32
			chokeEndRatio = 0.32
			atmosphereCurve
			{
				key = 0 285
				key = 1 215
			}
		}
	}
''',models=bells,tags='motor booster solid srb')
part('eleMissileWarhead','ELE Warhead','High explosive section. Bigger sections make a bigger blast.','Utility',300,'',S()+cyl(.25,.5)+cone(.25,.5)+tank('High Explosive',0.174,'HighExplosive',20000)+'''	MODULE
	{
		name = BDExplosivePart
		tntMass = 30
	}
''',tags='warhead explosive')
