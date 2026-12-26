"""Checks models, pose tables, configs and craft files without the game."""
import re,os; src=open('D:/KSP_Dev/navy/cargo/check.py').read(); H={}; exec('import re,sys,os,math,struct\nimport numpy as np\nbad=[]\ndef ok(c,t): bad.append(t) if not c else None\n'+src[src.index('def parse'):src.index('cf=parse')],globals())
M='D:/KSP_Dev/bdELE/BDArmoryAvionics'; P=M+'/GameData/BDArmoryAvionics/Parts/Space'; S=M+'/Source/Space/'; av=open('D:/KSP_Dev/out/stock/BDArmoryAvionics.dll','rb').read(); FX='D:/KSP_Dev/KSP_PlayCheck/GameData/Squad/'
parts={}
for f in sorted(os.listdir(P)):
    if not f.endswith('.cfg') or 'poses' in f: continue
    c=parse(open(f'{P}/{f}').read())[2][0]; name=c[1]['name'][0]; parts[name.replace('_','.')]=c; model=[q for q in c[2] if q[0]=='MODEL'][0][1]['model'][0].split('/')[-1]; nm,tri,col,tex,mats=mu(f'{P}/{model}.mu')
    for t in tex: ok(os.path.exists(f'{P}/{t[:-4]}.dds'),f'{name}: texture {t}')
    ps=parse(open(f'{P}/{model}_poses.cfg').read())[2][0]; ok(ps[1]['name']==[model],name+' pose name'); nn=0
    for g in ps[2]:
        for m in g[2]: nn+=1; ok(m[1]['node'][0] in nm,f'{name}: mover {m[1]["node"]}'); ks=[[float(x) for x in k.split(',')] for k in m[1]['key']]; ok(all(len(k)==11 for k in ks) and ks[0][0]==0 and ks[-1][0]==1 and all(a[0]<b[0] for a,b in zip(ks,ks[1:])),f'{name}: keys of {m[1]["node"][0]} {[k[0] for k in ks]}'); ok(all(abs(sum(q*q for q in k[4:8])-1)<1e-3 for k in ks),name+' rotation')
    for m in [q for q in c[2] if q[0]=='MODULE']:
        a=m[1]; k=a['name'][0]; [ok(a[t][0] in nm,f'{name}: {k} wants {a[t][0]}') for t in('thrustVectorTransformName','gimbalTransformName','thrusterTransformName') if t in a]
        if 'ELE' in k: ok(k.encode() in av,name+' '+k); s=open(S+k+'.cs').read(); [ok(re.search(r'KSPField[^;]*\b'+x+r'\b',s),f'{name}: field {x}') for x in a if x!='name']; [ok(w in nm,f'{name}: {w}') for w in a.get('sunNodes',[''])[0].split(',') if w]
        for e in('runningEffectName',): ok(e not in a or any(a[e][0]==q[0] for x in c[2] if x[0]=='EFFECTS' for q in x[2]),f'{name}: effect {a.get(e)}')
    t=open(f'{P}/{f}').read(); [ok(os.path.exists(FX+'FX/'+x+'.mu'),f'{name}: {x}') for x in re.findall(r'Squad/FX/(\S+)',t)]; [ok(x=='sound_rocket_hard' or any(q.startswith(x+'.') for q in os.listdir(FX+'Sounds')),f'{name}: {x}') for x in re.findall(r'clip = (\S+)',t)]
    dens=dict(LiquidFuel=.005,Oxidizer=.005,MonoPropellant=.004,ElectricCharge=0); wet=float(c[1]['mass'][0])+sum(float(q[1]['amount'][0])*dens[q[1]['name'][0]] for q in c[2] if q[0]=='RESOURCE'); print(f'{name}: {tri} triangles, {col} colliders, {nn} movers, {wet:.1f} t')
for d in(M+'/Ships/VAB','D:/KSP_Dev/warm/craft'):
    for f in sorted(os.listdir(d)):
        c=parse(open(f'{d}/{f}').read()); ids=[q[1]['part'][0] for q in c[2] if q[0]=='PART']; ok(all(i.rsplit('_',1)[0] in parts for i in ids),f+' part names'); [ok(l in ids,f+' link') for q in c[2] for l in q[1].get('link',[])]
        for q in c[2]:
            for a in q[1].get('attN',[]): n,r=a.split(','); ok('node_stack_'+n in parts[q[1]['part'][0].rsplit('_',1)[0]][1] and r.rsplit('_',1)[0] in ids,f+' node '+a)
print('PROBLEMS' if bad else 'ALL CHECKS OK',bad[:20])
