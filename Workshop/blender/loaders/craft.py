# configs and ready-to-drive crafts. args: parts folder, craft folders...
import sys,os,re; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/../truck']; import dims; from rigs import *
out=sys.argv[1]; W=open(out+'/../Truck/Warhaul.cfg').read(); cab=W[W.index('PART\n'):W.index('\nPART\n',W.index('PART\n')+5)]
def hitchless(t): return re.sub(r'\t// ModuleELEHitch goes.*?(?=\tMODULE\n\t\{\n\t\tname = ModuleELETruck)','',t,flags=re.S)
def part(D,name,model,title,desc,tags,mass,cost,crew,com,nodes,mods,iva):
    t=hitchless(cab); t=re.sub(r'\tnode_stack_.*\n','',t); g=lambda k,v:re.sub(rf'\t{k} = .*',lambda _:f'\t{k} = {v}',t,count=1)
    for k,v in(('name',name),('model',None),('title',title),('description',desc),('tags',tags),('mass',mass),('cost',cost),('CrewCapacity',crew),('CoMOffset',com)):
        if v is not None: t=g(k,v)
    t=t.replace('Parts/Truck/TruckMil','Parts/Loaders/'+model).replace('\trescaleFactor = 1\n','\trescaleFactor = 1\n'+nodes)
    if not iva: t=re.sub(r'\tINTERNAL\n\t\{\n.*?\n\t\}\n','',t,flags=re.S)
    i=t.index('\tRESOURCE\n'); return t[:i]+mods+t[i:]
def wn(D,r): 
    o=''; 
    for n,y in enumerate(D.AX,1):
        for s,x in(('L',-.63),('R',.63)): o+=f'\tnode_stack_wheel{n}{s} = {x}, {y}, {D.O[2]-D.WR:.3g}, {-1 if x<0 else 1}, 0, 0, 0\n'
    return o
def rk(D,o): return ''.join(f'\tnode_stack_rack{i} = {x}, {D.RY}, {-(z-D.O[2]):.4g}, {o}, 0\n' for i,(x,z) in enumerate(D.RACK,1))
def mod(**k): return '\tMODULE\n\t{\n'+''.join(f'\t\t{a} = {b}\n' for a,b in k.items())+'\t}\n'
C,L=dims.crane,dims.lift
crane=part(C,'ELE_CraneTruck','CraneTruck','ELE Warhaul Reload Crane','The Warhaul cab on a long frame with a telescopic crane and a rack for four launcher munitions. Attach PAC-3s by their tail to the rack. Park beside a launcher, open the loading panel and it fills the empty tubes. It lifts up to 3 t and reaches 10 m.','crane reload truck sam missile tel launcher munitions loader rover ele',8.4,16500,2,'0.0, -1.9, 0.45',wn(C,0)+rk(C,'0, 1, 0'),
 mod(name='ModuleELELoader',crane='True',retracted=C.L0,extended=C.EXT,stowYaw=180,stowPitch=0,stowLength=C.L0,rackExit='0.95, 0, 2.6',topRow=.9,speed=2.0,maxMass=3)+mod(name='ModuleAnimateGeneric',animationName='CraneJacks',isOneShot='false',startEventGUIName='Lower jacks',endEventGUIName='Raise jacks',actionGUIName='Toggle jacks',allowManualControl='true'),True)
lift=part(L,'ELE_LoaderTruck','LoaderTruck','ELE Munitions Loader','A low flight-line loader with a rack for six munitions and a telescopic lift arm. Attach any BDArmory missile or bomb to the rack by its top. Park next to an aircraft, open the loading panel and it loads pylons, rails and bays, swaps loadouts and takes munitions off again. Lifts up to 1.6 t and reaches 5 m.','loader munitions weapons aircraft pylon rearm truck rover ele',4.4,7400,2,'0.0, 0.0, 0.52',wn(L,0)+rk(L,'0, 0, 1'),
 mod(name='ModuleELELoader',crane='False',retracted=L.L0,extended=L.EXT,stowYaw=180,stowPitch=0,stowLength=L.L0,rackExit='1, 1, 1.85',speed=1.3,maxMass=1.6),False)
import re as _r; lift=_r.sub(r'(name = ModuleELERollGuard\n)(?:\t\tmaxSideways = .*\n)?',r'\1\t\tmaxSideways = 3\n',lift); assert 'maxSideways = 3' in lift
if not os.path.isdir(out): os.makedirs(out)
open(out+'/Loaders.cfg','w',newline='\n').write('// ELE loading vehicles. They carry BDArmory munitions as real parts on the rack nodes; ModuleELELoader moves them to other craft.\n'+crane+'\n'+lift.rstrip()+'\n')
def truck(D,title,nm,steer,drive,load,desc,size):
    c=(0,D.O[2]+.12,0); cab=nm+'_4200000001'; na=[(f'wheel{n}{s}',(x,y,D.O[2]-D.WR)) for n,y in enumerate(D.AX,1) for s,x in(('L',-.63),('R',.63))]; half=len(D.AX)//2
    w,l,a=wheels(cab,c,na,lambda n:steer if int(n[5])<=half else drive,4200000010); ms=[]
    for i,((x,z),(pn,own,off)) in enumerate(zip(D.RACK,load)):
        if pn is None: continue
        id=4200000030+i; q=f'{pn}_{id}'; l.append(q); a.append((f'rack{i+1}',q)); ms.append(block(id,pn,add(add(c,R((x,D.RY,-(z-D.O[2])))),tuple(-v for v in off)),(0,0,0,1),att=[(own,cab)]))
    return f'ship = {title}\nversion = 1.12.5\ndescription = {desc}\ntype = SPH\nsize = {size}\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Rover\n'+block(4200000001,nm,c,CAB,l,a)+''.join(w+ms)
A=('bahaAim120','top',(0,.09,-.175)); S=('bahaAim9','top',(0,.06188124,0)); P3=('bahaPac-3','bottom',(0,0,-2.900545)); G=('bahaMk82Bomb','top',(0,.1365,.15))
for d in sys.argv[2:]:
    open(d+'/ELE Munitions Loader.craft','w',newline='\n').write(truck(L,'ELE Munitions Loader','ELE.LoaderTruck','ELE.TruckWheelSteer','ELE.TruckWheelDrive',[G,G,A,A,S,S],'Park next to a plane, right-click the truck and open the loading panel. Drive with WASD (rover controls), B is the brake.','2.3,2.4,6'))
    open(d+'/ELE Warhaul Reload Crane.craft','w',newline='\n').write(truck(C,'ELE Warhaul Reload Crane','ELE.CraneTruck','ELE.MilWheelSteer','ELE.MilWheelDrive',[P3]*4,'Park beside a SAM launcher, right-click the truck and open the loading panel. Drive with WASD (rover controls), B is the brake.','2.4,3.6,9.8'))
