"""Second copies of two existing models with their own transform names, so two of each can live in one part. Materials are borrowed in the game (ModuleELETwin)."""
import os; H=os.path.dirname(os.path.abspath(__file__)); R='D:/KSP_Dev/bdELE/'
def s(t): return bytes([len(t)])+t.encode()
b=open(R+'BDArmory/Distribution/GameData/BDArmory/Parts/goalkeeper/model.mu','rb').read(); n=len(b)
for a,c in(('gunYaw','gunYbw'),('gunPitch','gunPbtch'),('fireTransform','fireTrbnsform'),('fireAnimation2','fireAnimbtion2'),('muzzleTransform','muzzleTrbnsform'),('radarYaw','radarYbw'),('radarPitch','radarPbtch'),('scanRotation','scanRotbtion'),('shellEject','shellEjbct')):
    assert a.encode() in b and c.encode() not in b,a; b=b.replace(a.encode(),c.encode())
assert len(b)==n; open(H+'/out/mu/AmpCiwsB.mu','wb').write(b)
b=open(R+'BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Destroyer/ShipVLS.mu','rb').read()
for i in range(8,0,-1): assert b.count(s(f'lid{i}'))==1; b=b.replace(s(f'lid{i}'),s(f'lid{i+8}'))
open(H+'/out/mu/AmpVLSB.mu','wb').write(b); print('TWINS written')
