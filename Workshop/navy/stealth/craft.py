"""Writes the ready-made ship, prints weight, trim and stability, and checks the result."""
import os; H=os.path.dirname(os.path.abspath(__file__)).replace('\\','/'); from cfgkit import *; from plan import *
c=Craft('ELE Nocturne Stealth Destroyer','Stealth destroyer, 110 m. She moves herself from the runway to deep water when you launch. Throttle drives the propellers, A and D steer, B puts the engines astern. Action groups: 5 quiet running, 6 hangar door, 7 deck doors, 8 stern gate.','15,20,110',5.6); E='ELE.Stl'; h=lambda n:dict(m=whole(n)[0],com=whole(n)[1])
COM=re.search(r'CoMOffset = (.*)',open(H+'/mod/ELEStealthDestroyer/Parts/StealthDestroyer.cfg').read())[1].split(','); COM=[float(q) for q in COM]; MASS=float(re.search(r'\tmass = (.*)',open(H+'/mod/ELEStealthDestroyer/Parts/StealthDestroyer.cfg').read())[1])
c.put('Ship',E+'Ship',(0,0,Z0),MASS+FUEL*.005+8*MS+8*MC,com=(COM[0],COM[1],-COM[2])); c.P['Ship']['mods']=WM%(20000,6000)
write(H+'/mod/Craft/ELE Nocturne Stealth Destroyer.craft',c.text()); M,g=c.total(); V,by,bz,bm=displacement(0)
print(f'SHIP {len(c.P)} parts, {M:.0f} t; water moved at the planned waterline {V:.0f} t; weight centre y {g[1]:.2f} z {g[2]:.2f}; lift centre y {by:.2f}; righting height {bz+bm-g[2]:.2f} m')
R='D:/KSP_Dev/bdELE'; check(H+'/mod/Craft/ELE Nocturne Stealth Destroyer.craft',[H+'/mod/ELEStealthDestroyer',R+'/BDArmoryAvionics/GameData/BDArmoryAvionics',R+'/BDArmory/Distribution/GameData/BDArmory'],V)

t=open(H+'/mod/ELEStealthDestroyer/Parts/StealthDestroyer.cfg').read(); bad=[]
for q in re.split(r'(?m)^PART',t)[1:3]:
    pos={os.path.basename(a.strip()):tuple(map(float,(b or '0,0,0').split(','))) for a,b in re.findall(r'MODEL\s*\{\s*model = (.*)(?:\s*position = (.*))?',q)}
    for n in ORG:
        k={'Dome':'ShipDome'}.get(n,'Stl'+n)
        if k in pos and max(abs(u-v) for u,v in zip(pos[k],(ORG[n][0],ORG[n][1],-(ORG[n][2]-Z0))))>.01: bad.append((k,pos[k]))
    mods=re.findall(r'MODULE\s*\{\s*name = (\S+)',q)
    if 'ModuleCommand' in mods and mods.count('ModuleRadar')!=2: bad.append('radars %d'%mods.count('ModuleRadar'))
print('MODEL PLACES',bad or 'all good')
