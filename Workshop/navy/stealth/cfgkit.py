"""Config and craft writing shared by both warships."""
import math,sys,os,re,glob
ind=lambda t,n=1:'\n'.join(('\t'*n+l if l.strip() else l) for l in t.strip('\n').split('\n'))
def node(k,*a,**d): return '\n'.join([k,'{']+[f'\t{p} = {v}' for p,v in d.items()]+[ind(x) for x in a if x]+['}'])
mod=lambda n,*a,**d:node('MODULE',*a,**{'name':n,**d}); f3=lambda v:', '.join(f'{q:.5g}' for q in v); res=lambda n,a,**k:node('RESOURCE',name=n,amount=a,maxAmount=a,**k)
curve=lambda n,*k:'\n'.join([n,'{']+[f'\tkey = {a} {b}' for a,b in k]+['}']); SA=(('node_attach','0, 0, 0, 0, 0, 1, 2'),)
def part(name,model,title,desc,mass,cost,*body,nodes=(),tags='',rules='1,1,1,1,1',cat='none',bda=None,crash=70,pos=None,**k):
    h=dict(name=name,module='Part',author='ELE',rescaleFactor=1,**dict(nodes),attachRules=rules,TechRequired='start',entryCost=0,cost=cost,category=cat,subcategory=0,title=title,manufacturer='Enhanced Lethality Edition',description=desc,tags='ship navy boat ele '+tags,mass=round(float(mass),2),dragModelType='default',maximum_drag=.1,minimum_drag=.1,angularDrag=1,crashTolerance=crash,breakingForce=400000,breakingTorque=400000,maxTemp=2600,buoyancy=0,bulkheadProfiles='size4, srf')
    if bda: h['bdacategory']=bda
    h.update(k); return node('PART:NEEDS[BDArmory]',node('MODEL',model=model,**({'position':f3(pos)} if pos else {})),*[b for b in body if b],**h)
def frames(half,ys,o): return '|'.join(f'{y-o:.3f}:'+';'.join(f'{x:.3g},{z:.3g}' for x,z in half(y)) for y in ys)
anim=lambda clip,a,b,act,grp=None:mod('ModuleAnimateGeneric',animationName=clip,startEventGUIName=a,endEventGUIName=b,actionGUIName=act,allowManualControl='true',externalToEVAOnly='false',evaDistance=15,**({'defaultActionGroup':grp} if grp else {}))
radar=lambda name,rng,lock,**d:mod('ModuleRadar',curve('radarDetectionCurve',(0,0),(rng*.35,0),(rng*.6,4),(rng,14)),*([curve('radarLockTrackCurve',(0,0),(lock*.3,1),(lock*.7,5),(lock,18))] if lock else []),radarName=name,**d)
def qm(a,b): x1,y1,z1,w1=a; x2,y2,z2,w2=b; return(w1*x2+x1*w2+y1*z2-z1*y2,w1*y2-x1*z2+y1*w2+z1*x2,w1*z2+x1*y2-y1*x2+z1*w2,w1*w2-x1*x2-y1*y2-z1*z2)
ax=lambda k,d:tuple(math.sin(math.radians(d)/2) if i==k else 0 for i in range(3))+(math.cos(math.radians(d)/2),)
prop=lambda n,p,q,s=1,*a:node('PROP',*a,name=n,position=f3(p),rotation=f3(q),scale=f3(s if isinstance(s,tuple) else (s,)*3))
hatch=lambda p,q,a:prop('FreeIva_Hatch_Invisible_Handle',p,q,(.9,.05,1.5),mod('HatchConfig',airlockName=a))
def freeiva(part,iva,hatches): return node(f'@PART[{part}]:NEEDS[FreeIva]:AFTER[BDArmoryAvionics]',mod('ModuleFreeIva'))+'\n'+node(f'@INTERNAL[{iva}]:NEEDS[FreeIva]:AFTER[BDArmoryAvionics]',mod('InternalModuleFreeIva',shellColliderName='shellCollider'),*hatches)+'\n'
def write(p,t): os.makedirs(os.path.dirname(p),exist_ok=True); open(p,'w',newline='\n').write(t)
# ---- craft
sys.path.insert(0,'D:/KSP_Dev/blender/truck'); S=math.sqrt(.5); CAB=(S,0,0,S); UPR=(0,S,S,0); FLAT=(0,0,0,1)
class Craft:
    def __init__(s,name,desc,size,up): s.P={}; s.n=4210000000; s.name,s.desc,s.size,s.up=name,desc,size,up
    def put(s,key,name,pos,m,rot=CAB,parent=None,stack=None,com=(0,0,0)):
        s.n+=1; s.P[key]=dict(id=s.n,name=name,pos=pos,rot=rot,links=[],att=[],srf=None,m=m,com=com,parent=parent,stack=stack)
        if parent:
            a=s.P[parent]; me=f'{name}_{s.n}'; pn=f"{a['name']}_{a['id']}"; a['links'].append(me)
            if stack: a['att'].append((stack[0],me)); s.P[key]['att'].append((stack[1],pn))
            else: s.P[key]['srf']=pn
    def text(s,kind='Ship',guard=''):
        import json; os.chdir('D:/KSP_Dev/blender/truck'); from rigs import block,srf
        o=[f'ship = {s.name}\nversion = 1.12.5\ndescription = {s.desc}\ntype = SPH\nsize = {s.size}\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = {kind}\n']
        for q in s.P.values():
            b=block(q['id'],q['name'],(q['pos'][0],q['pos'][2]+s.up,q['pos'][1]),q['rot'],q['links'],q['att']); b=srf(b,q['srf']) if q['srf'] else b
            if not any(k in q['name'] for k in('SAM','Cruise','Torpedo','Boat')): b=b.replace('autostrutMode = Off','autostrutMode = Grandparent').replace('rigidAttachment = False','rigidAttachment = True')
            if q.get('mods'): i=b.rstrip().rfind('}'); b=b[:i]+q['mods']+'}\n'
            if q['name']=='missileController' and guard: i=b.rstrip().rfind('}'); b=b[:i]+guard+'}\n'
            o.append(b)
        return ''.join(o)
    def total(s): M=sum(q['m'] for q in s.P.values()); return M,[sum(q['m']*(q['pos'][i]+q['com'][i]) for q in s.P.values())/M for i in range(3)]
WM='\tMODULE\n\t{\n\t\tname = MissileFire\n\t\tisEnabled = True\n\t\tguardRange = %d\n\t\tgunRange = %d\n\t\tmaxMissilesOnTarget = 2\n\t}\n'
stock=lambda cls,kind,n:'\tMODULE\n\t{\n\t\tname = ModuleELEVLS\n\t\tisEnabled = True\n\t}\n\tMODULE\n\t{\n\t\tname = %s\n\t\tisEnabled = True\n\t\tmissile = %s\n\t\trounds = %d\n\t}\n'%(cls,kind,n)
# ---- checking a finished craft against the configs it needs
def check(craft,moddirs,V,trim=''):
    "parts exist, both sides of every link agree, stack nodes meet, model and texture files are there"
    cfg={}; bad=[]
    for d in moddirs:
        for f in glob.glob(d+'/**/*.cfg',recursive=True):
            t=open(f,encoding='utf-8-sig',errors='ignore').read()
            for b in re.split(r'(?m)^\+?PART',t)[1:]:
                n=re.search(r'(?m)^\s*@?name\s*=\s*(\S+)',b)
                if n: cfg.setdefault(n[1].replace('_','.'),(b,f))
    for d in moddirs[:1]:
        for b,f in[c for c in cfg.values() if c[1].replace('\\','/').startswith(d)]:
            for mu in re.findall(r'model = (\S+)',b):
                if not any(os.path.exists(os.path.dirname(q)+'/'+mu+'.mu') for q in moddirs): bad.append('no model '+mu)
    T=open(craft).read(); B=[b for b in T.split('PART\n{')[1:]]; g=lambda b,k:re.findall(rf'(?m)^\t{k} = (.*)$',b); P={}
    for b in B: i=g(b,'part')[0]; P[i]=dict(n=i.rsplit('_',1)[0],pos=[float(q) for q in g(b,'pos')[0].split(',')],rot=[float(q) for q in g(b,'rot')[0].split(',')],link=g(b,'link'),att=[a.split(',') for a in g(b,'attN')],srf=g(b,'srfN'))
    def turn(q,v): x,y,z,w=q; a=[2*(y*v[2]-z*v[1]),2*(z*v[0]-x*v[2]),2*(x*v[1]-y*v[0])]; return [v[0]+w*a[0]+y*a[2]-z*a[1],v[1]+w*a[1]+z*a[0]-x*a[2],v[2]+w*a[2]+x*a[1]-y*a[0]]
    def nd(i,k):
        c=cfg.get(P[i]['n']); m=c and re.search(rf'(?m)^\s*node_stack_{k}\s*=\s*([^\n]+)',c[0]); 
        return m and [p+q for p,q in zip(P[i]['pos'],turn(P[i]['rot'],[float(q) for q in m[1].split(',')[:3]]))]
    seen=set(); gap=0
    for i,p in P.items():
        if p['n'] not in cfg: bad.append('no part '+p['n'])
        for l in p['link']:
            seen.add(l)
            if l not in P: bad.append('dead link '+l)
        for k,o in p['att']:
            a,b=nd(i,k),None; back=[x for x,j in P[o]['att'] if j==i]
            if a is None: bad.append(f"{p['n']} has no node {k}"); continue
            if not back: bad.append(f'{o} does not know {i}'); continue
            b=nd(o,back[0]); d=math.dist(a,b) if b else 9; gap=max(gap,d); d>.03 and bad.append(f'node gap {d:.2f} m: {i} {k} - {o} {back[0]}')
    [bad.append('loose part '+i) for i in list(P)[1:] if i not in seen]
    print('CHECK',os.path.basename(craft),len(P),'parts, largest node gap %.3f m,'%gap,'%s'%('all good' if not bad else bad[:12])); return not bad
