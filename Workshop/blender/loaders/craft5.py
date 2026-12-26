# config and craft for the fuel tanker. args: parts folder, craft folders...
import sys,os,re; H=os.path.dirname(os.path.abspath(__file__)); _a=sys.argv; src=open(H+'/craft2.py').read(); exec(src[:src.index("F,Y=dims.fork")])
D=dims.fuel; D.RACK=[]
t=part(D,'ELE_FuelTruck','FuelTruck','ELE Fuel Tanker','A four-axle fuel tanker on the Warhaul cab. Park it within 25 m of a parked aircraft, ship or vehicle and press Refuel: the crew run the hose out, plug it in and pump until the tanks are full. With Automatic on they do it by themselves for every friendly craft that stops close by. Carries 2400 fuel and 800 oxidizer; it fills up again at a friendly base.','fuel tanker bowser refuel hose truck airfield base rover ele',11.0,16800,2,'0.0, -1.6, 0.45',wn(D,0),mod(name='ModuleELEFueler',rate=45,hose=25),True)
t=re.sub(r'(name = ModuleELERollGuard\n)(?:\t\tmaxSideways = .*\n)?',r'\1\t\tmaxSideways = 1.8\n',t)
i=t.rindex('\tRESOURCE'); t=t[:i]+'\tRESOURCE\n\t{\n\t\tname = LiquidFuel\n\t\tamount = 2400\n\t\tmaxAmount = 2400\n\t}\n\tRESOURCE\n\t{\n\t\tname = Oxidizer\n\t\tamount = 800\n\t\tmaxAmount = 800\n\t}\n}\n'
open(out+'/FuelTruck.cfg','w',newline='\n').write('// ELE fuel tanker\n'+t.rstrip()+'\n')
tr=truck(D,'ELE Fuel Tanker','ELE.FuelTruck','S','S',[],'Drive with WASD (rover controls), B is the brake. Park near an aircraft, right-click the tanker and press Refuel.','2.4,4,8.6')
tr=re.sub(r'\bS_(42000000\d\d)',lambda m:('ELE.HeavyWheelSteer_' if (int(m[1])-4200000010)//2 in(0,1) else 'ELE.HeavyWheelDrive_')+m[1],tr)
for d in _a[2:]: open(d+'/ELE Fuel Tanker.craft','w',newline='\n').write(tr)
