"""Writes the craft and checks it: parts exist, nodes line up, weight equals the water she pushes aside, trim is level."""
import sys,re,math,glob; HM_='D:/KSP_Dev/navy/carrier'; sys.path.insert(0,HM_); import lines,plan; from plan import *
S_='D:/KSP_Dev/blender/ship'; __file__=S_+'/craft.py'; exec(open(S_+'/craft.py').read().split("E='ELE.Ship'")[0]); from plan import *
UPY=8.0; E='ELE.Car'; _c=(0,YB,ZG-FD); CONS=V0-DRY; put('Ship',E+'Ship',(0,0,FD),DRY+CONS,com=_c)      # KSP puts what the tanks and cells hold at the part's own weight centre
o=['ship = ELE Colossus Supercarrier\nversion = 1.12.5\ndescription = Supercarrier you can walk through. She moves herself from the runway to deep water when you launch. Throttle drives the propellers, A and D steer, B puts the engines astern. Right-click the flight deck for lifts, catapults, wires and the deck crew.\ntype = SPH\nsize = 52,48,221\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Ship\n']
q=P['Ship']; o.append(block(q['id'],q['name'],(q['pos'][0],q['pos'][2]+UPY,q['pos'][1]),q['rot'],[],[]))
t=''.join(o); open(HM_+'/mod/Craft/ELE Colossus Supercarrier.craft','w',newline='\n').write(t)
# ---------------- checks, read back from the files
bad=[]; cfg={}
for d in(HM_+'/mod/GameData/ELESupercarrier','D:/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Destroyer','D:/KSP_Dev/KSP_Stock2/GameData/BDArmory/Parts'):
    for fn in glob.glob(d+'/**/*.cfg',recursive=True):
        s=open(fn,encoding='utf-8-sig',errors='replace').read()
        for c in re.split(r'(?m)^\s*\+?PART\b[^\n]*\n',s)[1:]:
            n=re.search(r'(?m)^\s*name\s*=\s*(\S+)',c)
            if n: cfg[n[1].replace('_','.')]=c
def nodepos(name,nd):
    c=cfg[name]; m=re.search(rf'(?m)^\s*node_stack_{nd}\s*=\s*([^\n/]+)',c); k=float((re.search(r'(?m)^\s*rescaleFactor\s*=\s*([\d.]+)',c) or [0,1.25])[1]); return [float(v)*k for v in m[1].split(',')[:3]]
def rot(q,v): x,y,z,w=q; u=np.array((x,y,z)); v=np.array(v,float); return v+2*np.cross(u,np.cross(u,v)+w*v)
prt={}
if t.count('PART\n{')!=1: bad.append('not one part')
c_=cfg.get('ELE.CarShip',''); fm=float(re.search(r'(?m)^\s*mass = ([\d.]+)',c_)[1]); cm=[float(v) for v in re.search(r'CoMOffset = (.+)',c_)[1].split(',')]; sm=[q.split(',') for q in re.search(r'sections = (.+)',c_)[1].split('|')]
if abs(fm-sum(float(q[3]) for q in sm))>2: bad.append('sections do not add up to the ship')
if abs(sum(float(q[3])*float(q[5]) for q in sm)/fm-cm[1])>.05: bad.append('sections off balance')
for b in t.split('PART\n{')[1:]:
    g=lambda k:re.findall(rf'(?m)^\t{k} = (.+)$',b); prt[g('part')[0]]=dict(name=g('part')[0].rsplit('_',1)[0],pos=np.array([float(v) for v in g('pos')[0].split(',')]),rot=[float(v) for v in g('rot')[0].split(',')],link=g('link'),att=g('attN'),srf=g('srfN'))
for n,q in prt.items():
    if q['name'].replace('_','.') not in cfg: bad.append('no such part '+q['name']); continue
    for l in q['link']:
        if l not in prt: bad.append('missing link '+l)
    for a in q['att']:
        nd,other=a.split(','); c=prt[other]; back=[x.split(',')[0] for x in c['att'] if x.endswith(','+n)]
        if not back: bad.append(f'{n} {nd} not answered'); continue
        gap=np.linalg.norm(q['pos']+rot(q['rot'],nodepos(q['name'],nd))-c['pos']-rot(c['rot'],nodepos(c['name'],back[0])))
        if gap>.03: bad.append(f'{n}.{nd} to {other}.{back[0]} gap {gap:.2f} m')
seen=set(); todo=[next(iter(prt))]
while todo: k=todo.pop(); seen.add(k); todo+=[l for l in prt[k]['link'] if l not in seen]
if len(seen)!=len(prt): bad.append('parts not connected')
M=sum(q['m'] for q in P.values()); c=[sum(q['m']*(q['pos'][i]+q['com'][i]) for q in P.values())/M for i in range(3)]; tpm=2*sum(side(y,0) for y in np.linspace(-110,110,200))*1.1
print(f'CRAFT {len(prt)} parts, {M:.0f} t against {V0:.0f} t of water at 6.5 m ({(M-V0)/tpm*100:+.1f} cm); weight y {c[1]:.2f}, lift y {YB:.2f}; weight side {c[0]:+.3f} m; righting height {ZB+waterplane()/V0-c[2]:.2f} m, list {math.degrees(math.atan(c[0]/(ZB+waterplane()/V0-c[2]))):.2f} deg'); print('CHECK',bad or 'all good')
