"""Do the configs only use fields the plugin has, and do the models hold every node the plugin looks for?"""
import re,glob,sys; H='D:/KSP_Dev/navy/carrier'; bad=[]; mu=sys.argv[1] if len(sys.argv)>1 else H+'/mod/GameData/ELESupercarrier/Parts'
src=''.join(open(f,encoding='utf-8').read() for f in glob.glob(H+'/src/*.cs')); cls={}
for m in re.finditer(r'class (ModuleELE\w+)[^\n]*',src): e=src.find('\n    class ',m.end()); e2=src.find('\n    public class ',m.end()); q=[v for v in(e,e2) if v>0]; cls[m[1]]=src[m.start():min(q) if q else None]
fields={k:set(sum([[w.split('=')[0].strip() for w in re.sub(r'\([^)]*\)|"[^"]*"','',x).split(',')] for x in re.findall(r'\[KSPField[^\]]*\][^;\n]*?public \w+ ([^;]+);',v)],[])) for k,v in cls.items()}
BS=''.join(open(f,encoding='utf-8-sig').read() for f in glob.glob('D:/KSP_Dev/bdELE/BDArmoryAvionics/Source/**/*.cs',recursive=True) if 'class ModuleELEShipDrive' in (t_:=open(f,encoding='utf-8-sig').read()) or 'class ModuleELETiedown' in t_)
for k,b in(('ModuleELECarrierDrive','ModuleELEShipDrive'),('ModuleELEDeckChains','ModuleELETiedown')): v=BS[BS.index('class '+b):]; fields[k]|=set(re.findall(r'\[KSPField[^\n]*?public \w+ (\w+)',v[:v.index(' OnStart(')]))
s=open(H+'/mod/GameData/ELESupercarrier/Parts/Supercarrier.cfg').read(); n=0
for b in re.findall(r'\tMODULE\n\t\{\n(.*?)\n\t\}',s,re.S):
    d=dict(re.findall(r'(?m)^\t\t(\w+) = (.*)$',b)); k=d.pop('name')
    if k in fields: n+=1; bad+=[f'{k}: no field {f}' for f in d if f not in fields[k]]
if s.count('{')!=s.count('}'): bad.append('braces')
BD=''.join(open(f,encoding='utf-8-sig',errors='replace').read() for d in('BDArmory','BDArmoryAvionics/Source') for f in glob.glob(f'D:/KSP_Dev/bdELE/{d}/**/*.cs',recursive=True) if re.search(r'class (ModuleTurret|ModuleWeapon|MissileFire|BDModuleSurfaceAI|HitpointTracker|ModuleRadar|RadarWarningReceiver|EngageableWeapon|ModuleELEVLS|ModuleELEShipHull|ModuleELEShipyard)\b',open(f,encoding='utf-8-sig',errors='replace').read()))
for b in re.findall(r'\tMODULE\n\t\{\n(.*?)\n\t\}',s,re.S):
    d=dict(re.findall(r'(?m)^\t\t(\w+) = (.*)$',b)); k=d.pop('name')
    if k in('ModuleTurret','ModuleWeapon','MissileFire','BDModuleSurfaceAI','HitpointTracker','ModuleRadar','RadarWarningReceiver','ModuleELEVLS','ModuleELEShipHull','ModuleELEShipyard'): n+=1; bad+=[f'{k}: no field {f}' for f in d if not re.search(rf'\b{f}\b',BD)]
need={'CarTug':['wheel1','wheel4'],'CarFire':['wheel4','nozzle1','nozzle2'],'CarCrane':['wheel4','boom','hook','cable'],'CarTrolley':['wheel4'],'CarPower':['wheel4'],'CarDeck*':[f'{p}{i}' for p in('lift','shuttle','jbd') for i in(1,2,3)]+[f'wire{q}{i}' for q in'LR' for i in(1,2,3,4)]+['ball'],'CarHullStern':['propR','propL','propR2','propL2','rudder','rudder2'],'CarIsland':['airlockDeck','airlockAft','radarSpin'],'CarHullMid':['hdoorA','hdoorB','CarDoorMid'],'CarHullAft':['hdoorA','hdoorB','CarDoorAft'],'CarVLS*':[f'lid{i}' for i in range(1,17)],'CarCIWS*':[f'{p}{i}' for p in('gunYaw','gunPitch','gunSpin','gunFire','CarSpin') for i in(1,2,3)],'CarCrew':['body','vest','armL','armR','legL','legR']}
import os
used=set(re.findall(r'model = ELESupercarrier/Parts/(\w+)',s)); have={os.path.basename(f)[:-3] for f in glob.glob(mu+'/*.mu')}; bad+=[f'no model {x}' for x in used-have]+[f'model not used {x}' for x in have-used-{'CarCrew','CarTug','CarFire','CarCrane','CarTrolley','CarPower'}]
sec=re.search(r'sections = (.+)',s)[1]; listed=[m for q in sec.split('|') for m in q.split(',')[7].split('+')]; bad+=[f'section list wrong for {x}' for x in used if listed.count(x)!=1]
for f,l in need.items():
    b=b''.join(open(g,'rb').read() for g in glob.glob(f'{mu}/{f}.mu')); bad+=[f'{f}: node {x} found {b.count(bytes([len(x)])+x.encode())} times' for x in l if '*' in f and b.count(bytes([len(x)])+x.encode())!=1 and x[:7]!='CarSpin' and x[:7]!='gunSpin' and x[:8]!='gunPitch' and x[:6]!='gunYaw']
    bad+=[f'{f}: no node {x}' for x in l if bytes([len(x)])+x.encode() not in b]
print('modules checked',n,'own classes',sorted(cls)); print('CFG CHECK',bad or 'all good')
