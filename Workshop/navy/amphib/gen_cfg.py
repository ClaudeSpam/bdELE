"""Part, interior, patch and fleet configs of the assault ship and her landing craft."""
import os,re; H=os.path.dirname(os.path.abspath(__file__)); from cfgkit import *; from plan import *
G=H.replace('\\','/')+'/mod/ELEAmphib'; MD=lambda n:'ELEAmphib/Parts/Amp'+n; out=[]
# ---- the whole ship as one part; origin amidships at the height of the flight deck
O=(0,0,ZD); at=lambda p:(p[0]-O[0],p[1]-O[1],-(p[2]-O[2])); up=lambda z:round(z-ZD,3); VLSM='BDArmoryAvionics/Parts/Destroyer/ShipVLS'; GK='BDArmory/Parts/goalkeeper/model'; UPRIGHT='-90, 0, 0'
MODELS={'Bow':[(MD('Bow'),ORG['Bow'],0,0),(MD('VLSB'),VLS['V1'][0],0,0),(MD('CiwsB'),CIWS['G1'][0],UPRIGHT,1.134)],'Fore':[(MD('Fore'),ORG['Fore'],0,0),(MD('Lift'),ORG['Lift0'],0,0)],'Mid':[(MD('Mid'),ORG['Mid'],0,0),(MD('LiftB'),ORG['Lift1'],0,0),(MD('House'),ORG['House'],0,0)],
 'Waist':[(MD('Waist'),ORG['Waist'],0,0)],'Dock':[(MD('Dock'),ORG['Dock'],0,0)],'Stern':[(MD('Stern'),ORG['Stern'],0,0),(VLSM,VLS['V0'][0],0,0),(GK,CIWS['G0'][0],UPRIGHT,1.134)]}
models=[node('MODEL',model=m,position=f3(at(p)),**({'rotation':r} if r else {}),**({'scale':f3((s,)*3)} if s else {})) for n in NAMES for m,p,r,s in MODELS[n]]
def lump(n,full=False):
    M,c=whole(n,full); L=[(M,[c[i]+ORG[n][i] for i in range(3)])]
    if n=='Mid': L.append((MHOUSE,(ISL[0],ISL[1],ZD+2.6)))
    L+=[(MG,p) for p,q in CIWS.values() if q==n]; M=sum(m for m,_ in L); return M,at([sum(m*c[i] for m,c in L)/M for i in range(3)])
def ship(full=False): L=[lump(n,full) for n in NAMES]; M=sum(m for m,_ in L); return M,[sum(m*c[i] for m,c in L)/M for i in range(3)]
MASS,COM=ship(); LUMP={n:lump(n) for n in NAMES}
SECT='|'.join(f"{n},{CUT[k]:g},{CUT[k+1]:g},{LUMP[n][0]:.1f},"+','.join(f'{q:.2f}' for q in LUMP[n][1])+','+'+'.join('goalkeeper/model' if m==GK else m.split('/')[-1] for m,*_ in MODELS[n]) for k,n in enumerate(NAMES))
# name, kind, index, section, middle (ship's frame), half size
SYSTEMS=[('Starboard engine room','engine',0,'Dock',(8.6,-42,0),(2,6,2.5)),('Port engine room','engine',1,'Dock',(-8.6,-42,0),(2,6,2.5)),('Generators','power',0,'Waist',(0,-10,-1.5),(6,5,2)),('Steering gear','steering',0,'Stern',(0,-77,-1),(8,2,1)),('Plot room and bridge','control',0,'Mid',(ISL[0],ISL[1]+4,ZD+3),(2,6,2.5)),
 ('Air search radar','radar',0,'Mid',(ISL[0],ISL[1]+1,ZD+13),(1.5,1.5,1)),('Forward missile magazine','magazine',1,'Bow',(6,58,ZD-1.5),(1.6,1.1,2)),('After missile magazine','magazine',0,'Stern',(9.9,-65,ZD-1.5),(1.6,1.1,2)),
 ('After close-in gun','gun',0,'Stern',(11.5,-75,ZD+1.2),(1,1,1.4)),('Forward close-in gun','gun',2,'Bow',(-9.5,71,ZD+1.2),(1,1,1.4)),('Well dock','dock',0,'Stern',(0,-78,3),(7,2,2)),('Forward deck lift','lift',0,'Fore',(*LIFT[0],ZD-3),(LX,LY,3)),('After deck lift','lift',1,'Mid',(*LIFT[1],ZD-3),(LX,LY,3))]
SYST='|'.join(f'{a},{k},{i},{s},'+','.join(f'{q:g}' for q in(*at(c),*h_)) for a,k,i,s,c,h_ in SYSTEMS)
ys=stations(80,-80); ys=sorted({*ys,*CUT,*[(p+q)/2 for p,q in zip(ys,ys[1:])]},reverse=True); FR=frames(lambda y:[(x,z-ZD) for x,z in half(y)],ys,0)
base=dict(crash=120,CoMOffset=f3(COM)); hull_=lambda **k:[mod('ModuleELEShipHull',frames=FR),mod('ModuleELEAmphibHull',sections=SECT,systems=SYST,tough=24,pumpShare=.0003,wreckPart='ELE.AmpWreck',**k),mod('HitpointTracker',ArmorThickness=15,maxHitPoints=6000000,ExplodeMode='Never')]
# the close-in guns' own modules, as BDArmory has them, with this part's names and numbers
_t=re.sub(r'//[^\n]*','',open('D:/KSP_Dev/bdELE/BDArmory/Distribution/GameData/BDArmory/Parts/goalkeeper/goalkeeper.cfg',encoding='utf-8-sig').read())
def blocks(t):
    out=[]
    for m in re.finditer(r'MODULE\s*\{',t):
        i=m.end(); d=1
        while d: d+={'{':1,'}':-1}.get(t[i],0); i+=1
        out.append('\n'.join(l[1:] if l[:1]=='\t' else l for l in t[m.start():i].split('\n') if l.strip()))
    return out
GKM=blocks(_t); assert len(GKM)==4
def ciws(k,where):
    L=[]
    for b in GKM:
        b=re.sub(r'turretID = (\d)',lambda m:f'turretID = {int(m[1])+2*k}',b)
        if 'name = ModuleWeapon' in b: b=b.replace('fireTransformName = fireTransform','fireTransformName = fireTransform\n\tmuzzleTransformName = muzzleTransform\n\tshellEjectTransformName = shellEject\n\tshortName = CIWS '+where)
        b=b.replace('Goalkeeper CIWS Radar','CIWS Radar '+where)
        if k:
            for a,c in(('= gunYaw','= gunYbw'),('= gunPitch','= gunPbtch'),('= fireTransform','= fireTrbnsform'),('= fireAnimation2','= fireAnimbtion2'),('= muzzleTransform','= muzzleTrbnsform'),('= radarYaw','= radarYbw'),('= radarPitch','= radarPbtch'),('= scanRotation','= scanRotbtion'),('= shellEject','= shellEjbct')): b=b.replace(a,c)
        L.append(b)
    return L
nd=[('node_attach','0, 0, 0, 0, 0, 1, 2')]+[(f'node_stack_cell{8*k+i+1}',f3(at((x+p[0],y+p[1],p[2]-3.85)))+', 0, 0, -1, 0') for k,p in enumerate((VLS['V0'][0],VLS['V1'][0])) for i,(x,y) in enumerate(CELLS)]
tie=lambda cls,label,w,y0,y1,z,h,**k:mod(cls,label=label,halfWidth=w,halfLength=(y1-y0)/2,middle=(y0+y1)/2,floor=up(z),height=h,auto='true',**k)
out.append(part('ELE_AmpShip',MD('Bow'),'ELE Sirocco Assault Ship','A whole 160 m amphibious assault ship in one part: flight deck, vehicle deck with two lifts, flooding well deck with stern gate, island you can walk through, two close-in guns, two launchers with their missiles inside, radar, weapon manager and ship pilot. Craft standing still on a deck with brakes on are tied down by themselves. Hits open holes, flood compartments and knock out what stands behind them. Right-click, Damage board.',MASS,900000,*models[1:],
 mod('ModuleELETwin',**{'from':VLSM,'to':MD('VLSB')}),mod('ModuleELETwin',**{'from':GK,'to':MD('CiwsB')}),
 node('INTERNAL',name='ELE_AmpHouseIVA'),mod('ModuleCommand',minimumCrew=1),mod('ModuleSAS',SASServiceLevel=3),mod('ModuleELEShipyard',aboveWater=ZD),*hull_(),
 mod('ModuleELEShipDrive',powerMW=40,maxThrust=4500,rudderArea=48,shaft=f3((SHAFT[0],SHAFT[1],SHAFT[2]+ZD)),rudderAt=f3((0,RUD[1],3.6+ZD))),mod('ModuleELEHoldLights'),
 radar('Sirocco Air Search',110,60,rwrThreatType=5,rotationTransformName='radarSpin',resourceDrain=3,omnidirectional='true',directionalFieldOfView=90,scanRotationSpeed=120,showDirectionWhileScan='true',multiLockFOV=60,lockAttemptFOV=6,maxLocks=8,canScan='true',canLock='true',canTrackWhileScan='true',canReceiveRadarData='true',radarGroundClutterFactor=.8),*ciws(0,'aft'),*ciws(1,'forward'),mod('ModuleELEVLS',cells=16),mod('ModuleELEAmphibMagazine',use='1,2,3,4,5,6,7,8',label='After',missile='ELE.ShipPike'),mod('ModuleELEAmphibMagazine',use='9,10,11,12,13,14,15,16',label='Forward'),
 mod('MissileFire'),mod('RadarWarningReceiver',omniDetection='true',fieldOfView=360),mod('ModuleWingCommander'),mod('BDModuleSurfaceAI'),anim('DeckDoors','Open deck doors','Shut deck doors','Deck doors','Custom08'),
 *[mod('ModuleELETrimTank',room=1600,y=ORG[n][1]) for n in NAMES],*[mod('ModuleELEWellWater',width=2*XW,y0=a,y1=b,floor=up(FW),rate=120) for a,b in((-55,-30),(-80,-55))],mod('ModuleELEWellDock',sillY=-80,floor=up(FW)),
 mod('ModuleELEAmphibLift',label='Forward lift',center=f3(at(ORG['Lift0']))),mod('ModuleELEAmphibLift',label='After lift',deckName='platformB',center=f3(at(ORG['Lift1']))),
 tie('ModuleELEDeckMooring','Flight deck',15,-80,80,ZD,9),tie('ModuleELEDeckMooring','Vehicle deck',XV,-30,53,FV,5,master='false'),tie('ModuleELEWellMooring','Well deck',XW,-80,-30,FW,7,master='false'),
 mod('ModuleGenerator',node('OUTPUT_RESOURCE',name='ElectricCharge',rate=100),isAlwaysActive='true'),mod('ModuleDataTransmitter',antennaType='INTERNAL',packetInterval=.6,packetSize=2,packetResourceCost=12,antennaPower=50000,optimumRange=25000),
 res('LiquidFuel',FUEL),res('ElectricCharge',40000),res('30x173Ammo',4000),pos=at(ORG['Bow']),nodes=nd,tags='amphibious assault ship hull bridge well dock carrier',cat='Pods',CrewCapacity=5,vesselType='Ship',**base))
out.append(part('ELE_AmpWreck',MD('Bow'),'ELE Sirocco Wreckage','A broken-off half of a ship.',MASS,0,*models[1:],mod('ModuleELETwin',**{'from':VLSM,'to':MD('VLSB')}),mod('ModuleELETwin',**{'from':GK,'to':MD('CiwsB')}),*hull_(wreck='true'),pos=at(ORG['Bow']),nodes=SA,tags='',rules='0,0,0,0,0',**base))
import lines; ok=sorted(BH)
out.append(part('ELE_AmpCraft',MD('Craft'),'ELE Sirocco Landing Craft','24 m landing craft. Carries one tank of up to 60 t on a deck 5.5 m wide. The bow ramp comes to rest on beach, quay or deck. Vehicles on her deck are tied down by themselves when they stand still with brakes on. "Cast off" leaves the ship.',LCM-2,45000,
 mod('ModuleCommand',minimumCrew=0),mod('ModuleELELandingCraft'),mod('ModuleELEShipHull',frames='|'.join(f'{y}:'+';'.join(f'{a},{b}' for a,b in BH[y]) for y in ok)),mod('ModuleELEShipDrive',powerMW=2,maxThrust=70,rudderArea=2.2,shaft='2, -11, 0.85',rudderAt='0, -11.4, 0.7'),
 mod('ModuleELETiedown',halfWidth=2.75,halfLength=9.5,floor=.3,height=4.5,auto='true'),mod('ModuleELEHoldLights'),mod('ModuleELEShipyard',aboveWater=.4,minDepth=12),res('LiquidFuel',400),res('ElectricCharge',400),mod('ModuleGenerator',node('OUTPUT_RESOURCE',name='ElectricCharge',rate=1),isAlwaysActive='true'),nodes=SA,tags='landing craft boat ramp tank transport',cat='Pods',CrewCapacity=2,vesselType='Ship',crash=50,CoMOffset='0, -1.9, -0.2'))
write(G+'/Parts/Amphib.cfg','// ELE Sirocco-class assault ship. Written by navy/amphib/gen_cfg.py.\n'+'\n'.join(out)+'\n')
iv=lambda p:(-p[0]-ISL[0],p[2],-p[1]-ISL[1]); S0=[('ELE_MFD' if i%2 else 'ELE_MFD_WALL_RDR',(-.7+.7*i,9.32,D1+.90),0,1.0) for i in range(3)]
for x,y,a in CONS:
    for k,nm in((-.26,'ELE_MFD'),(.26,'ELE_MFD_WALL_RDR')): c,s=math.cos(math.radians(a)),math.sin(math.radians(a)); S0.append((nm,(x+k*c-.04*s,y+k*s+.04*c,F1+.90),-a,1.0))
nm=dict(SeatHelm='Helm',SeatCaptain='Captain',SeatOps1='Air control',SeatOps2='Landing force',SeatOps3='Dock control')
write(G+'/Spaces/internal.cfg',node('INTERNAL',node('MODEL',model='ELEAmphib/Spaces/AmpHouseIVA'),*[mod('InternalSeat',seatTransformName=s[0],allowCrewHelmet='true',displayseatName=nm[s[0]]) for s in SEATS],*[prop(n,iv(p),qm(ax(1,yw),ax(0,75)),s) for n,p,yw,s in S0],name='ELE_AmpHouseIVA')+'\n')
r=math.sqrt(.5); HA=[hatch(iv((-2.42,y,F1+.85)),(0,0,r,r),n) for y,n in((1,'airlockSideF'),(-9,'airlockSideA'))]+[hatch(iv((0,-11.95,F1+.84)),(r,0,0,r),'airlockAft')]
write(G+'/Patches/FreeIva.cfg',freeiva('ELE_AmpShip','ELE_AmpHouseIVA',HA))
write(G+'/Fleet.cfg',node('ELE_NAVAL_SHIP',craft='ELE Sirocco Assault Ship',**{'class':'Sirocco'},role='Amphib',civil='false',length=160,beam=22,draught=4.7,cruise=9,flank=14,strength=9,airDefence=7,antiShip=2)+'\n'); print('CFG',len(out),'parts')
