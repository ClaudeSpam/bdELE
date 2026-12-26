# configs and crafts for the flat pallets and the munitions truck. args: parts folder, craft folders...
import sys,os,re; H=os.path.dirname(os.path.abspath(__file__)); _a=sys.argv; src=open(H+'/craft2.py').read(); exec(src[:src.index("F,Y=dims.fork")])
PK={'S':('ELE_PalletSmall','ELE Bomb Pallet','bahaMk82Bomb',.18,240,2.6,'bombs, Mavericks and other short weapons'),'M':('ELE_PalletMedium','ELE Missile Pallet','bahaAim120',.28,360,3.4,'AMRAAMs, Sidewinders, HARMs and most aircraft weapons'),'L':('ELE_PalletLong','ELE Long Missile Pallet','bahaPac-3',.45,560,3.9,'PAC-3s, cruise missiles and other long weapons'),'B':('ELE_PalletBallistic','ELE Ballistic Missile Pallet','ELE.LRSam',.9,980,7,'Scuds and other ballistic missiles up to 10 m and 7 t')}
KIT.update({'p'+k:v for k,v in PK.items()}); [setattr(D3.crates,'p'+k,getattr(D3.pallets,k)) for k in PK]
def pallet(k):
    t=crate('p'+k).replace(f'Loaders/Cratep{k}',f'Loaders/Pallet{k}'); (w,l,h),(W,L,T)=getattr(D3.pallets,k); t=re.sub(r'(\tnode_stack_stackUp = 0, 0, )[^,]*',lambda m:m[1]+f'{-(.2+h+.2-.5):.4g}',t); t=t.replace('\t\tmaxLoad','\t\topen = True\n\t\tmaxLoad')
    lift='Lift it with the ELE heavy forklift or yard crane. Pallets stack in a steel frame.' if k=='B' else 'Pallets stack in a steel frame and line themselves up. Lift them with an ELE forklift or the yard crane, and tie it down on the ELE Munitions Truck or in a cargo aircraft.'
    return re.sub(r'\tdescription = .*',f'\tdescription = A flat pallet with the load strapped down on it, for {PK[k][6]}. Right-click to choose any BDArmory weapon that fits. The ELE loaders take weapons from it, and Refresh fills it up again as often as you like. {lift}',t).replace('tags = crate pallet','tags = flat pallet crate')
D=dims.flat; D.RACK=[]
t=part(D,'ELE_MunitionsTruck','MunitionsTruck','ELE Munitions Truck','A five-axle flatbed on the Warhaul cab for munitions pallets and crates. The 10.5 m bed takes three bomb pallets, two missile pallets, or one long or ballistic pallet, stacked as you like. Set pallets on it with the forklift or yard crane and they are tied down by themselves; 3 lets everything go. A forklift or crane that lifts one off unties it. Loaders can take weapons straight from the bed.','munitions truck flatbed pallet crate cargo weapons ammo rover ele',11.5,14500,2,'0.0, -4.0, 0.5',wn(D,0),mod(name='ModuleELEPalletBed',halfWidth=1.4,halfLength=11.3,floor=.14,height=3.0,auto='True'),True)
t=re.sub(r'(name = ModuleELERollGuard\n)(?:\t\tmaxSideways = .*\n)?',r'\1\t\tmaxSideways = 1.8\n',t)
open(out+'/Pallets.cfg','w',newline='\n').write('// ELE flat munitions pallets and the truck that carries them.\n'+'\n'.join(pallet(k) for k in PK)+'\n'+t.rstrip()+'\n')
tr=truck(D,'ELE Munitions Truck','ELE.MunitionsTruck','S','S',[],'Drive with WASD (rover controls), B is the brake. Set pallets on the bed with the forklift or yard crane, then 2 ties them down and 3 releases them.','2.4,4,13.5')
tr=re.sub(r'\bS_(42000000\d\d)',lambda m:('ELE.HeavyWheelSteer_' if (int(m[1])-4200000010)//2 in(0,1,4) else 'ELE.HeavyWheelDrive_')+m[1],tr)
i=src.index("def one(g)"); exec(src[i:src.index("\n",i)])
for d in _a[2:]:
    w=lambda n,x:open(f'{d}/{n}.craft','w',newline='\n').write(x); w('ELE Munitions Truck',tr)
    for k in PK: w(PK[k][1],one('p'+k))
