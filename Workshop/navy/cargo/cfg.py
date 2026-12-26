"""Writes the part configs, the hull strength patch and the fleet nodes."""
import math,os; from assemble import *; import ships; G='D:/KSP_Dev/navy/cargo/mod/GameData/ELECargoShips'
ind=lambda t:'\n'.join('\t'+l if l else l for l in t.strip('\n').split('\n'))
def node(k,*a,**d): return '\n'.join([k,'{']+[f'\t{p} = {v}' for p,v in d.items()]+[ind(x) for x in a if x]+['}'])
mod=lambda n,*a,**d:node('MODULE',*a,**{'name':n,**d}); f3=lambda v:', '.join(f'{q:.5g}' for q in v); K=lambda v:(v[0],v[1],-v[2]); res=lambda n,a:node('RESOURCE',name=n,amount=a,maxAmount=a)
def part(p,title,desc,mass,cost,*body,rules='1,1,1,1,0',cat='Structural',crash=100,**k):
    nd={f'node_stack_{n}':', '.join(f'{q+0:.5g}' for q in(*K(v[:3]),*K(v[3]),v[4])) for n,v in NODE[p].items()}
    return node('PART',node('MODEL',model='ELECargoShips/Parts/Cargo'+p),*body,name='ELE_Cargo'+p,module='Part',author='ELE',rescaleFactor=1,**nd,attachRules=rules,TechRequired='start',entryCost=0,cost=cost,category=cat,subcategory=0,title='ELE '+title,manufacturer='Enhanced Lethality Edition',description=desc,tags='ship cargo civil merchant navy boat ele',mass=round(mass,2),dragModelType='default',maximum_drag=.1,minimum_drag=.1,angularDrag=1,crashTolerance=crash,breakingForce=3000000 if crash>50 else 4000,breakingTorque=3000000 if crash>50 else 4000,maxTemp=2600,buoyancy=0 if p!='Container' else 1,bulkheadProfiles='size4',**k)
TXT=dict(C=('170 m container ship',300),T=('150 m oil tanker',900),TB=('150 m bulk carrier',250),TG=('150 m gas carrier',900),S=('70 m coaster',150)); HP=dict(C=45000,T=40000,TB=42000,TG=36000,S=16000)
R=dict(C=('Container Ship','Container',10,14,3),T=('Oil Tanker','Tanker',8,12,2),TB=('Bulk Carrier','Bulk',8,12,2),TG=('Gas Carrier','Tanker',8,12,2),S=('Coaster','Coaster',7,9,1)); out=[]
for s,(d,tnt) in TXT.items():
    f=float_(s); F=FORMS[s[0]]; o=ships.one(s); hi=max(p[2] for _,q in o['col'] for p in q)
    out.append(node('PART',node('MODEL',model='ELECargoShips/Parts/CargoShip'+s),
        mod('ModuleELEShipyard',aboveWater=round(F.T-f['draught'],2),minDepth=25),mod('ModuleELECivilShip',length=F.L,beam=2*F.B,draught=round(f['draught'],2),rise=round(F.T-f['draught'],2),depth=F.D,height=round(hi+2,1),rightingArm=round(min(f['GM'],.13*F.B*2),2),cruise=R[s][2],tnt=tnt,fireAt=f3(K(o['fire']))),
        mod('ModuleELECivilHelm',SurfaceTypeName='Water',CruiseSpeed=R[s][2],MaxSpeed=R[s][3]),
        name='ELE_CargoShip'+s,module='Part',author='ELE',rescaleFactor=1,TechRequired='start',entryCost=0,cost=40000 if s!='S' else 12000,category='none',subcategory=0,title=SHIPS[s],manufacturer='Enhanced Lethality Edition',description=d+'. Merchant traffic: sails by herself and cannot be steered.',
        attachRules='0,0,0,0,0',vesselType='Ship',mass=round(f['mass'],1),CoMOffset=f3((0,0,-f['kg'])),buoyancy=0,dragModelType='none',maximum_drag=0,minimum_drag=0,angularDrag=0,crashTolerance=60,breakingForce=1e7,breakingTorque=1e7,maxTemp=3000,fuelCrossFeed='False'))
out.append(part('Container','Container','Fits the ELE flatbed trailer. Choose what is in it in the editor; up to 15 tonnes.',DRY['Container'][0],1500,mod('ModuleELEContainer'),mod('ModuleInventoryPart',InventorySlots=9,packedVolumeLimit=8000),cat='Cargo',crash=25))
open(G+'/Parts/Cargo.cfg','w',newline='\n').write('// Written by navy/cargo/cfg.py\n'+'\n'.join(out)+'\n')
hp=''.join(f'@PART[ELE_CargoShip{s}]:NEEDS[BDArmory]:FINAL\n{{\n\t@MODULE[HitpointTracker]\n\t{{\n\t\t%maxHitPoints = {HP[s]}\n\t\t%ArmorThickness = 12\n\t\t%SelectedArmorType = Mild Steel\n\t}}\n}}\n' for s in SHIPS)
open(G+'/Patches/ELE_CargoShips.cfg','w',newline='\n').write('// Hull strength for BDArmory. Written by navy/cargo/cfg.py\n'+hp)
open(G+'/ELE_CargoFleet.cfg','w',newline='\n').write('\n'.join(node('ELE_NAVAL_SHIP',craft=SHIPS[s],**{'class':c},role=ro,civil='true',length=FORMS[s[0]].L,beam=2*FORMS[s[0]].B,draught=round(float_(s)['draught'],1),cruise=cr,flank=fl,strength=st,airDefence=0,antiShip=0) for s,(c,ro,cr,fl,st) in R.items())+'\n'); print('CFG',len(out))
