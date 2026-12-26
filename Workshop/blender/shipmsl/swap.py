# puts Zenith and Pike in place of the Kestrel in every ship's files; safe to run again
import re; R='D:/KSP_Dev/'
def ed(f,L):
    s=open(R+f,encoding='utf-8',newline='').read(); o=s
    for a,b,n in L:
        if b in s and a not in s.replace(b,''): continue
        assert s.count(a)==n,(f,a,s.count(a)); s=s.replace(a,b)
    if s!=o: open(R+f,'w',encoding='utf-8',newline='').write(s)
    print('changed' if s!=o else 'already',f)
for d in('stealth','amphib'):
    ed(f'navy/{d}/src/Magazine.cs',[('kinds = "ELE.ShipSAM,ELE.ShipCruise"','kinds = "ELE.ShipZenith,ELE.ShipPike,ELE.ShipCruise"',1),('public string missile = "ELE.ShipSAM"','public string missile = "ELE.ShipZenith"',1),
     ('OnStart(StartState s) {','OnStart(StartState s) { if (missile == "ELE.ShipSAM") missile = kinds.Split(\',\')[0];   /* ships saved with the old Kestrel */',1)])
ed('navy/stealth/gen_cfg.py',[("label='Forward',missile='ELE.ShipSAM'","label='Forward',missile='ELE.ShipZenith'",1)])
ed('navy/stealth/mod/ELEStealthDestroyer/Parts/StealthDestroyer.cfg',[('missile = ELE.ShipSAM','missile = ELE.ShipZenith',1)])
m="'ELE.ShipSAM') for c,t"; ed('navy/carrier/gen_cfg.py',[("missile='ELE.ShipSAM') for c,t in","missile='ELE.Ship'+q,model='BDArmoryAvionics/Parts/ShipMissiles/Ship'+q) for q,c,t in",1),("zip(CIDX,('Forward','After'))],","zip(('Zenith','Pike'),CIDX,('Forward','After'))],",1)])
f='navy/carrier/mod/GameData/ELESupercarrier/Parts/Supercarrier.cfg'; s=open(R+f,encoding='utf-8',newline='').read()
if 'ELE.ShipSAM' in s:
    q=iter(('Zenith','Pike')); assert s.count('missile = ELE.ShipSAM')==2
    def r(m): n=next(q); return f'{m[1]}missile = ELE.Ship{n}{m[2]}{m[1]}model = BDArmoryAvionics/Parts/ShipMissiles/Ship{n}{m[2]}'
    open(R+f,'w',encoding='utf-8',newline='').write(re.sub(r'([ \t]*)missile = ELE\.ShipSAM(\r?\n)',r,s)); print('changed',f)
# Halberd: 24 cells; launcher 0 = 4 Zenith + 4 Pike, launcher 1 = its 4 Kestrels become Pike
ed('blender/ship/craft.py',[("E+('Cruise' if cr else 'SAM')","E+('Cruise' if cr else 'Zenith' if k==0 and i<4 else 'Pike')",1),("('SAM','Cruise','Torpedo')","('Zenith','Pike','Cruise','Torpedo')",1)])
for f in('bdELE/BDArmoryAvionics/Ships/SPH/ELE Halberd Destroyer.craft','blender/ship/ELE Halberd Destroyer.craft'):
    s=open(R+f,encoding='utf-8',newline='').read(); ids=list(dict.fromkeys(re.findall(r'part = ELE\.ShipSAM_(\d+)',s)))
    if not ids: print('already',f); continue
    assert len(ids)==12,ids
    for i,k in enumerate(ids): s=s.replace('ELE.ShipSAM_'+k,('ELE.ShipZenith_' if i<4 else 'ELE.ShipPike_')+k)
    assert 'ShipSAM' not in s; open(R+f,'w',encoding='utf-8',newline='').write(s); print('changed',f)
