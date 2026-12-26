"""Part, interior and patch configs of the Umbra."""
import json,os,sys,re; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H); from shape import *
G='D:/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics'; OR=json.load(open(H+'/origins.json')); STK='D:/KSP_Dev/KSP_Stock/GameData/Squad/Parts'
F_=open(H+'/../fighter/gen_cfg.py').read(); A=open(H+'/../airlifter/gen_cfg.py').read(); exec(A[A.index('def ind('):A.index('INFO=[]')]); exec(A[A.index('def block('):A.index('fx=block')])
INFO={}; TAGS='ele bomber heavy thunderhead strategic b52 jet'
p_=F_[F_.index('def part('):F_.index('SA=lambda')].replace('Parts/Fighter','Parts/Thunder').replace('ELE.FtrNose,ELE.FtrBody,ELE.FtrTail','ELE.ThuBody'); exec(p_)
SA=lambda o,d:(('node_attach',f3((*o,*d))+', 1'),); st=lambda n,p,d,z=2:('node_stack_'+n,f3((*p,*d))+f', {z}'); out=[]; o=ORG
# lift: whole planform; the wings' share acts at the elevons, the body's share is moved forward so the total stays where it belongs
N=400
def area(P_): 
    b=P_[-1][0]; h=b/N; A_=Y_=0
    for i in range(N):
        s=(i+.5)*h
        for p,q in zip(P_,P_[1:]):
            if p[0]<=s<=q[0]: t=(s-p[0])/(q[0]-p[0]); a=p[1]+(q[1]-p[1])*t; c=p[2]+(q[2]-p[2])*t
        A_+=(a-c)*h; Y_+=(a-c)*h*(a-.30*(a-c))
    return A_,Y_/A_
Aw,YW=area(WP); As,YS=area(SP); Af,YF=area([(0,*FP[0][1:]),(6,*FP[1][1:])]); FIXS=.55; YL=-2.0; COM=YL+.45; Ab=22; Lw,Ls=2*Aw,2*As*FIXS; YB=(YL*(Lw+Ls+Ab)-Lw*YW-Ls*YS)/Ab
eng=open(STK+'/Engine/jetEngines/jetEngineBasic.cfg',encoding='utf-8-sig').read().replace('\r',''); fx=block(eng,'EFFECTS'); me=block(eng,'MODULE',eng.rindex('MODULE',0,eng.index('name = ModuleEnginesFX'))); me=re.sub(r'maxThrust = \d+','maxThrust = 250',me).replace('exhaustDamage = True','exhaustDamage = False')
AI=mod('ModuleResourceIntake',node('machCurve',key='0 1 0 0').replace('}','\tkey = 1.5 0.95 0 0\n\tkey = 2.5 0.79 0 0\n}'),resourceName='IntakeAir',checkForOxygen='true',area=.05,intakeSpeed=15,intakeTransformName='Intake')
rails=[(x,y) for y in RYS for x in RX]
out.append(part('ELE_ThuBody','ELE Thunderhead Bomber Body','Fuselage of the Thunderhead heavy bomber: a flight deck for four, fuel to cross the planet and a long weapons bay with nine mounts. BDArmory opens the doors by itself before a drop.','Pods',20.5,120000,
 mod('ModuleAnimateGeneric',animationName='BayDoors',startEventGUIName='Open bay',endEventGUIName='Close bay',actionGUIName='Toggle weapons bay',defaultActionGroup='Custom01',layer=1,allowDeployLimit='false'),
 mod('ModuleCargoBay',DeployModuleIndex=0,closedPosition=0,lookupRadius=4.1,lookupCenter=f3((0,(BY0+BY1)/2-o[1],-(-.40-o[2])))),
 node('INTERNAL',name='ELE_LiftDeckIVA'),mod('ModuleCommand',minimumCrew=1),mod('ModuleSAS',SASServiceLevel=3),mod('ModuleReactionWheel',node('RESOURCE',name='ElectricCharge',rate=1.5),PitchTorque=90,YawTorque=90,RollTorque=90),
 mod('ModuleDataTransmitter',antennaType='INTERNAL',packetInterval=1,packetSize=2,packetResourceCost=12,requiredResource='ElectricCharge',antennaPower=50000,optimumRange=25000,packetFloor='.1',packetCeiling=5),
 mod('ModuleELEBay'),mod('ModuleELEAutoTrim'),mod('ModuleLiftingSurface',useInternalDragModel=False,deflectionLiftCoeff=round(Ab/3.52,2),dragAtMaxAoA=.3,dragAtMinAoA=.0),
 res('ElectricCharge',2500),res('LiquidFuel',2800),
 nodes=[st(f'mount{i+1}',(x,y-o[1],-(BZ-.19-o[2])),(0,0,1),0) for i,(x,y) in enumerate(rails)],tags='cockpit crew command weapons bay fuel fuselage',CrewCapacity=4,vesselType='Plane',bulk='srf',crash=30,com=(0,round(-1.05-o[1],3),round(o[2]-.05,3)),CoLOffset=f3((0,YB-o[1],o[2])),CoPOffset=f3((0,YL-.8-o[1],o[2]))))
def ctl(A,frac,tr,rng,**k): return mod('ModuleControlSurface',useInternalDragModel=True,dragCoeff=.5,deflectionLiftCoeff=round(A/3.52,3),ctrlSurfaceRange=rng,ctrlSurfaceArea=frac,actuatorSpeed=26,transformName=tr,**k)
w=lambda c:dict(com=c,CoLOffset=f3(c),CoPOffset=f3(c)); q=OR['wing']; C1=(6.3,round(YW-q[1],3),0)
K=w(C1); K['com']=(5.2,round(-1.55-q[1],3),.35)
out.append(part('ELE_ThuWing','ELE Thunderhead Wing','Long swept wing with four engines in two pods, fuel, an aileron, three weapon mounts and a tip tank that stows the outrigger wheel.','Aero',5.2,74000,
 AI,fx,me,ctl(Aw,.12,'Aileron',20,ignorePitch=True,ignoreYaw=True,ignoreRoll=False),mod('ModuleAlternator',node('RESOURCE',name='ElectricCharge',rate=9)),res('IntakeAir',14),res('LiquidFuel',1600),
 nodes=SA((0,0,0),(-1,0,0))+tuple(st(f'mount{i+1}',(1+PYL-q[0],y-q[1],-(WZ-.03-q[2])),(0,0,1),0) for i,y in enumerate(WR)),drag='none',tags='wing engine pylon aileron fuel',bulk='srf',handed=True,**K))
q=OR['fin']; out.append(part('ELE_ThuFin','ELE Thunderhead Fin','Tall tail fin with a rudder.','Aero',.9,6000,ctl(Af,.28,'Rudder',24,ignorePitch=True,ignoreRoll=True,ignoreYaw=False),nodes=SA((0,0,0),(-1,0,0)),drag='none',tags='fin rudder tail',bulk='srf',**w((2.6,round(YF-q[1],3),0))))
q=OR['stab']; out.append(part('ELE_ThuStab','ELE Thunderhead Tailplane','Swept tailplane with an elevator.','Aero',.6,5200,ctl(As*FIXS,.42,'Elevator',26,ignorePitch=False,ignoreRoll=True,ignoreYaw=True),nodes=SA((0,0,0),(-1,0,0)),drag='none',tags='tailplane elevator',bulk='srf',handed=True,**w((2.3,round(YS-q[1],3),0))))
gfx=block(open(STK+'/Wheel/LandingGear/GearLarge.cfg',encoding='utf-8-sig').read().replace('\r',''),'EFFECTS')
exec(F_[F_.index('def gear('):F_.index('up=lambda')])
u_=.10
out+=[gear('ELE_ThuGearR','ELE Thunderhead Main Gear, Right','Heavy twin wheels that fold forward into the right body fairing.',.6,MR,900,80,False,u_,-.3),gear('ELE_ThuGearL','ELE Thunderhead Main Gear, Left','Heavy twin wheels that fold forward into the left body fairing.',.6,MR,900,80,False,u_,.3),gear('ELE_ThuGearN','ELE Thunderhead Nose Gear','Steerable twin nosewheel with a taxi light.',.45,NR,620,0,True,u_,0),gear('ELE_ThuGearT','ELE Thunderhead Outrigger','Small wheel that folds into the tip tank and keeps the wing level on the ground.',.08,TR,120,0,False,.05,0)]
os.makedirs(G+'/Parts/Thunder',exist_ok=True); open(G+'/Parts/Thunder/Thunder.cfg','w',newline='\n').write('// ELE Thunderhead: eight-engine heavy bomber. Written by blender/thunder/gen_cfg.py.\n'+'\n'.join(out))
pt=open(G+'/Patches/ELE_Fighter.cfg').read().replace('ELE_FtrNose','ELE_ThuBody').replace('ELE Kestrel fighter','ELE Thunderhead bomber').replace('copied into the nose','copied into the body'); open(G+'/Patches/ELE_Thunder.cfg','w',newline='\n').write(pt)
json.dump(dict(info=INFO,YL=YL,COM=COM),open(H+'/info.json','w')); print(f'wing {Aw:.0f} m2 at {YW:.2f}, tail {As:.1f} at {YS:.2f}, lift centre {YL:.2f}, body share {YB:.2f}, wanted balance {COM:.2f}')
