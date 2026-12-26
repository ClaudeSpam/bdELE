# config and crafts for the heavy missile loader. args: parts folder, craft folders...
import sys,os,re,math; H=os.path.dirname(os.path.abspath(__file__)); _a=sys.argv; sys.argv=['x',H+'/tmp_cfg/P']; os.makedirs(H+'/tmp_cfg/P',exist_ok=True)
import shutil; shutil.copytree(_a[1]+'/../Truck',H+'/tmp_cfg/Truck',dirs_exist_ok=True,ignore=lambda d,n:[q for q in n if not q.endswith('.cfg')])
exec(open(H+'/craft.py').read()); sys.argv=_a; out=_a[1]; D=dims.heavy; PL={1:[0],2:[-.70,.70],3:[-.86,0,.86],4:[-.96,-.32,.32,.96]}
nd=''.join(f'\tnode_stack_rail{i} = {x}, -10.4, -0.7, 0, 1, 0, 1\n' for i,x in enumerate(PL[4],1))
t=part(D,'ELE_HeavyLoader','HeavyLoader','ELE Heavy Missile Loader','A long six-axle loader for ballistic and other big missiles. Set one to four rails: one carries an ICBM, two carry Scud-size missiles, four carry air-defence missiles. The crane lifts 40 t on up to 40 m of boom, loads tubes raised as far as straight up, fills tubes and open launchers and stands a missile up on its launch table. Attach missiles by their tail, park beside the launcher and open the loading panel.','heavy loader crane reload truck ballistic missile icbm scud tel launcher rails munitions rover ele',17.5,38500,2,'0.0, -5.2, 0.5',wn(D,0)+nd,
 mod(name='ModuleELELoader',crane='True',heavy='True',retracted=D.L0,extended=40,stowYaw=180,stowPitch=0,stowLength=D.L0,rackExit='0, 0, 3.8',speed=2.6,maxMass=40,range=60,railTop=.4,bedTop=.14,railFront=-2.5,railMid=-7.5,bedEnd=-13,barHalf=1.9)+mod(name='ModuleAnimateGeneric',animationName='HeavyJacks',isOneShot='false',startEventGUIName='Lower jacks',endEventGUIName='Raise jacks',actionGUIName='Toggle jacks',allowManualControl='true'),True)
t=re.sub(r'(name = ModuleELERollGuard\n)(?:\t\tmaxSideways = .*\n)?',r'\1\t\tmaxSideways = 1.8\n',t)
wh=''.join(f"""
+PART[ELE_MilWheelSteer]:FIRST
{{
	@name = ELE_HeavyWheel{k}
	@title = ELE Heavy {n} Wheel
	@description = Warhaul wheel on a reinforced hub and springs, for loads that would flatten the normal one.
	@cost = 900
	@mass = 0.3
	@breakingForce = 6000
	@breakingTorque = 6000
	@MODULE[ModuleWheelSuspension]
	{{
		@maximumLoad = 160
	}}
	@MODULE[ModuleWheelBrakes]
	{{
		@maxBrakeTorque = 34
	}}{x}
	@MODULE[ModuleWheelMotor]
	{{
		@wheelSpeedMax = 20
		!torqueCurve {{}}
		torqueCurve
		{{
			key = 0 24 0 0
			key = 6 14 0 0
			key = 14 5 0 0
			key = 20 0 0 0
		}}
	}}
}}
""" for k,n,x in(('Steer','Steering',''),('Drive','Drive','\n	-MODULE[ModuleWheelSteering] {}')))
open(out+'/HeavyLoader.cfg','w',newline='\n').write('// ELE heavy missile loader: adjustable rails for one to four big missiles.\n'+t.rstrip()+'\n'+wh)
def craft(title,rails,load,desc,size):
    c=(0,D.O[2]+.12,0); cab='ELE.HeavyLoader_4200000001'; na=[(f'wheel{n}{s}',(x,y,D.O[2]-D.WR)) for n,y in enumerate(D.AX,1) for s,x in(('L',-.63),('R',.63))]
    w,l,a=wheels(cab,c,na,lambda n:'ELE.HeavyWheelSteer' if n[5] in '1256' else 'ELE.HeavyWheelDrive',4200000010); ms=[]
    if load:
        pn,own,off,(y,z)=load
        for i,x in enumerate(PL[rails],1): id=4200000030+i; q=f'{pn}_{id}'; l.append(q); a.append((f'rail{i}',q)); ms.append(block(id,pn,add(add(c,R((x,y,z))),tuple(-v for v in off)),(0,0,0,1),att=[(own,cab)]))
    b=block(4200000001,'ELE.HeavyLoader',c,CAB,l,a).rstrip()[:-1]+f'\tMODULE\n\t{{\n\t\tname = ModuleELELoader\n\t\trails = {rails}\n\t}}\n}}\n'
    return f'ship = {title}\nversion = 1.12.5\ndescription = {desc}\ntype = SPH\nsize = {size}\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Rover\n'+b+''.join(w+ms)
SEAT=eval(open(os.path.dirname(os.path.abspath(__file__))+'/seats.txt').read())
DO='Right-click the truck to set 1 to 4 rails and to open the loading panel. Park beside the launcher and press Fill empty. Drive with WASD (rover controls), B is the brake.'
for d in _a[2:]:
    w=lambda n,t:open(f'{d}/{n}.craft','w',newline='\n').write(t)
    w('ELE Heavy Missile Loader',craft('ELE Heavy Missile Loader',4,('bahaPac-3','bottom',(0,0,-2.900545),SEAT['bahaPac-3']),DO,'2.4,4.1,15.4'))
    w('ELE Heavy Missile Loader ICBM',craft('ELE Heavy Missile Loader ICBM',1,('ELE.Reckoning','bottom',(0,0,-8.02),SEAT['ELE.Reckoning']),DO,'2.4,4.1,21'))
    w('ELE Heavy Missile Loader empty',craft('ELE Heavy Missile Loader empty',2,None,DO,'2.4,4.1,15.4'))
