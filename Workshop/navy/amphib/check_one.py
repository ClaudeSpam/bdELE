"""Looks inside a one-part ship: reads the .mu files, puts all models of the part together and checks names, places and colliders. args: cfg partname moddir Z0"""
import sys,re,os,struct,math
cfg,pn,mod,Z0=sys.argv[1:5]; Z0=float(Z0); GD=[mod+'/..','D:/KSP_Dev/bdELE/BDArmoryAvionics/GameData','D:/KSP_Dev/bdELE/BDArmory/Distribution/GameData']
sys.path.insert(0,'D:/KSP_Dev/blender'); T=open(cfg).read(); P=next(q for q in re.split(r'(?m)^PART',T)[1:] if re.search(rf'name = {pn}\b',q)); bad=[]
def names(f):
    b=open(f,'rb').read(); return b
M=[]
for m in re.findall(r'MODEL\s*\{(.*?)\}',P,re.S):
    q=dict(re.findall(r'(\w+) = (.*)',m)); f=[g+'/'+q['model']+'.mu' for g in GD if os.path.exists(g+'/'+q['model']+'.mu')]
    if not f: bad.append('no '+q['model']); continue
    M.append((q['model'],[float(a) for a in q.get('position','0,0,0').split(',')],open(f[0],'rb').read()))
s=lambda t:bytes([len(t)])+t.encode()
def count(t): return [m for m,_,b in M for _ in range(len(re.findall(re.escape(s(t))+rb'(?=\x00|.)',b,re.S)))]
keys='yawTransformName|pitchTransformName|fireTransformName|rotationTransformName|muzzleTransformName|shellEjectTransformName|deckName|animationName|fireAnimName|deployAnimName'
want=re.findall(rf'(?:{keys}) = (\S+)',P)+['platform','gate','rudder','propR','propL']*('ModuleELEWellDock' in P)
n16=16 if 'cells = 16' in P else 0; want+=[f'lid{i}' for i in range(1,n16+1)]
for t in dict.fromkeys(want):
    w=count(t); u=sorted(set(w))
    if len(u)!=1: bad.append(f'{t} in {u}')
print(len(M),'models,',len(set(want)),'names looked up')
# every cell lies in the launcher whose lid opens over it
for i in range(1,n16+1):
    c=re.search(rf'node_stack_cell{i} = (.*)',P); u=count(f'lid{i}')
    if not c: bad.append(f'no cell {i}'); continue
    p=[float(a) for a in c[1].split(',')[:3]]; o=next((a for m,a,_ in M if u and m==u[0]),None)
    if o is None or max(abs(p[0]-o[0]),abs(p[1]-o[1]))>2: bad.append(f'cell {i} not at its lid')
# frames, sections, systems
F=re.search(r'frames = (.*)',P)[1].split('|'); ys=[float(f.split(':')[0]) for f in F]; S=[q.split(',') for q in re.search(r'sections = (.*)',P)[1].split('|')]
V=0
for a,b in zip(F,F[1:]):
    A=[]
    for f in(a,b): p=[tuple(map(float,q.split(','))) for q in f.split(':')[1].split(';')]; A.append(sum((x1+x0)*max(0,min(z1,-Z0)-min(z0,-Z0))*(1 if z1<=-Z0 else ((x0+(x1-x0)*0)+(x0+(x1-x0)*(-Z0-z0)/(z1-z0)))/(x0+x1) if z0<-Z0 and x0+x1 else 0) for (x0,z0),(x1,z1) in zip(p,p[1:])))
    V+=(A[0]+A[1])/2*abs(float(a.split(':')[0])-float(b.split(':')[0]))
print(f'frames y {min(ys):g}..{max(ys):g}; volume under the waterline {V:.0f} m3')
if abs(sum(float(q[3]) for q in S)-float(re.search(r'\tmass = (.*)',P)[1]))>1: bad.append('section weights')
tails=[m for m,_,_ in M]; [bad.append(f'section {q[0]}: no {k}') for q in S for k in q[7].split('+') if sum(t.endswith('/'+k) for t in tails)!=1]
used=[k for q in S for k in q[7].split('+')]; len(used)!=len(M) and bad.append(f'{len(M)-len(used)} models in no section')
for q in re.search(r'systems = (.*)',P)[1].split('|'):
    q=q.split(','); y=float(q[5]); r=next((r for r in S if r[0]==q[3]),None)
    if not r or not float(r[2])-5<=y<=float(r[1])+5: bad.append('system '+q[0]+' outside '+q[3])
print('INSIDE',pn,bad or 'all good')
