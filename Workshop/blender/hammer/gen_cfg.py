"""Part, interior and patch configs of the Stormhammer."""
import json,os,sys,re; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H); from shape import *
G='D:/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics'; OR=json.load(open(H+'/origins.json')); STK='D:/KSP_Dev/KSP_Stock/GameData/Squad/Parts'
F_=open(H+'/../fighter/gen_cfg.py').read(); A=open(H+'/../airlifter/gen_cfg.py').read(); exec(A[A.index('def ind('):A.index('INFO=[]')]); exec(A[A.index('def block('):A.index('fx=block')])
INFO={}; TAGS='ele strike attack fighter stormhammer swing wing jet'
p_=F_[F_.index('def part('):F_.index('SA=lambda')].replace('Parts/Fighter','Parts/Hammer').replace('ELE.FtrNose,ELE.FtrBody,ELE.FtrTail','ELE.HamBody'); exec(p_)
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
Aw,YW=area(WP); As,YS=area(SP); Af,YF=area(FP); YL=-1.18; COM=YL+.38; Ab=9; Lw,Ls=2*Aw,2*As; YB=(YL*(Lw+Ls+Ab)-Lw*YW-Ls*YS)/Ab
eng=open(STK+'/Engine/jetEngines/jetEngineAfterBurning.cfg',encoding='utf-8-sig').read().replace('\r',''); fx=block(eng,'EFFECTS'); mm=block(eng,'MODULE',eng.rindex('MODULE',0,eng.index('name = MultiModeEngine')))
i1=eng.index('engineID = Dry'); i2=eng.index('engineID = Wet'); q=lambda t:t.replace('exhaustDamage = True','exhaustDamage = False'); dry=q(block(eng,'MODULE',eng.rindex('MODULE',0,i1)).replace('maxThrust = 85','maxThrust = 150')); wet=q(block(eng,'MODULE',eng.rindex('MODULE',0,i2)).replace('maxThrust = 130','maxThrust = 250'))
alt=[mod('ModuleAlternator',node('RESOURCE',name='ElectricCharge',rate=r),engineName=n) for n,r in(('Wet',9),('Dry',8))]
AI=mod('ModuleResourceIntake',node('machCurve',key='0 1 0 0').replace('}','\tkey = 1.5 0.95 0 0\n\tkey = 2.5 0.79 0 0\n}'),resourceName='IntakeAir',checkForOxygen='true',area=.055,intakeSpeed=15,intakeTransformName='Intake')
out.append(part('ELE_HamBody','ELE Stormhammer Body','Body of the Stormhammer strike jet: cockpit, two afterburning engines, fuel and seven weapon mounts. The computer does the job of the second crew member.','Pods',5.6,68000,fx,mm,dry,wet,mod('ModuleGimbal',gimbalTransformName='Gimbal',gimbalRange=4,gimbalResponseSpeed=8,useGimbalResponseSpeed='true'),*alt,AI,
 node('INTERNAL',name='ELE_FtrIVA'),mod('ModuleCommand',minimumCrew=1),mod('ModuleSAS',SASServiceLevel=3),mod('ModuleReactionWheel',node('RESOURCE',name='ElectricCharge',rate=.6),PitchTorque=18,YawTorque=18,RollTorque=18),
 mod('ModuleDataTransmitter',antennaType='INTERNAL',packetInterval=1,packetSize=2,packetResourceCost=12,requiredResource='ElectricCharge',antennaPower=50000,optimumRange=25000,packetFloor='.1',packetCeiling=5),
 mod('ModuleELEAutoTrim'),mod('ModuleELELimiter',range=7.5,slow=235),mod('ModuleLiftingSurface',useInternalDragModel=False,deflectionLiftCoeff=round(Ab/3.52,2),dragAtMaxAoA=.3,dragAtMinAoA=.0),
 res('ElectricCharge',600),res('IntakeAir',8),res('LiquidFuel',820),
 nodes=[st(f'mount{i+1}',(x,y-o[1],-(z-o[2])),(0,0,1),0) for i,(x,y,z) in enumerate(MNT)],tags='cockpit crew command engine intake fuel fuselage',CrewCapacity=1,vesselType='Plane',bulk='srf',crash=30,com=(0,round(-.55-o[1],3),round(o[2]-.02,3)),CoLOffset=f3((0,YB-o[1],o[2])),CoPOffset=f3((0,YL-.9-o[1],o[2]))))
def ctl(A,frac,tr,rng,**k): return mod('ModuleControlSurface',useInternalDragModel=True,dragCoeff=.5,deflectionLiftCoeff=round(A/3.52,3),ctrlSurfaceRange=rng,ctrlSurfaceArea=frac,actuatorSpeed=40,transformName=tr,**k)
w=lambda c:dict(com=c,CoLOffset=f3(c),CoPOffset=f3(c)); q=OR['wing']
out.append(part('ELE_HamWing','ELE Stormhammer Swing Wing','Moving wing with fuel and a flap that also rolls the jet. It swings back by itself as the speed goes up, or as you tell it.','Aero',.65,9000,ctl(Aw,.24,'Flap',16,ignorePitch=True,ignoreYaw=True,ignoreRoll=False,deployAngle=22),mod('ModuleELESweep',maxAngle=SWEEP),res('LiquidFuel',90),nodes=SA((0,0,0),(-1,0,0)),drag='none',tags='wing swing sweep flap fuel',bulk='srf',handed=True,**w((2.25,round(YW-q[1],3),0))))
q=OR['fin']; out.append(part('ELE_HamFin','ELE Stormhammer Fin','Tall tail fin with a rudder.','Aero',.16,3000,ctl(Af,.30,'Rudder',24,ignorePitch=True,ignoreRoll=True,ignoreYaw=False),nodes=SA((0,0,0),(-1,0,0)),drag='none',tags='fin rudder tail',bulk='srf',handed=True,**w((.95,round(YF-q[1],3),0))))
q=OR['stab']; out.append(part('ELE_HamStab','ELE Stormhammer Tailplane','All-moving tailplane for pitch and roll.','Aero',.2,3200,ctl(As,1,'Stab',10,ignorePitch=False,ignoreRoll=False,ignoreYaw=True),nodes=SA((0,0,0),(-1,0,0)),drag='none',tags='tailplane elevator',bulk='srf',handed=True,**w((.9,round(YS-q[1],3),0))))
gfx=block(open(STK+'/Wheel/LandingGear/GearLarge.cfg',encoding='utf-8-sig').read().replace('\r',''),'EFFECTS')
exec(F_[F_.index('def gear('):F_.index('up=lambda')]); u_=.02
out+=[gear('ELE_HamGearR','ELE Stormhammer Main Gear, Right','Folds forward into the right side of the body.',.17,MR,240,22,False,u_,0),gear('ELE_HamGearL','ELE Stormhammer Main Gear, Left','Folds forward into the left side of the body.',.17,MR,240,22,False,u_,0),gear('ELE_HamGearN','ELE Stormhammer Nose Gear','Steerable twin nosewheel with a taxi light.',.13,NR,150,0,True,u_,0)]
os.makedirs(G+'/Parts/Hammer',exist_ok=True); open(G+'/Parts/Hammer/Hammer.cfg','w',newline='\n').write('// ELE Stormhammer: swing-wing strike jet. Written by blender/hammer/gen_cfg.py.\n'+'\n'.join(out))
pt=open(G+'/Patches/ELE_Fighter.cfg').read().replace('ELE_FtrNose','ELE_HamBody').replace('ELE Kestrel fighter','ELE Stormhammer strike jet').replace('copied into the nose','copied into the body'); open(G+'/Patches/ELE_Hammer.cfg','w',newline='\n').write(pt)
json.dump(dict(info=INFO,YL=YL,COM=COM),open(H+'/info.json','w')); print(f'wing {Aw:.1f} m2 at {YW:.2f}, tail {As:.1f} at {YS:.2f}, body share {YB:.2f}, lift {YL}, wanted balance {COM:.2f}')
