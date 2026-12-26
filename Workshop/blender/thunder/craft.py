import sys,os,json,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/../truck']; from rigs import block,srf; from shape import *
I=json.load(open(H+'/info.json')); OR=json.load(open(H+'/origins.json')); r2=math.sqrt(.5); CAB=(r2,0,0,r2); UPY=-GND
A=open(H+'/../airlifter/craft.py').read(); exec(A[A.index('def qm('):A.index("put('nose'")]); FIN=(.5,.5,.5,.5); import numpy as np
def rot(q,v): a=qm(qm(q,(*v,0)),(-q[0],-q[1],-q[2],q[3])); return a[:3]
# check: fin part x must point up, y forward
for q in((.5,.5,.5,.5),(-.5,-.5,.5,.5),(.5,-.5,.5,.5),(-.5,.5,.5,.5),(.5,.5,-.5,.5),(-.5,-.5,-.5,.5),(-.5,.5,-.5,.5),(.5,-.5,-.5,.5)):
    if np.allclose(rot(q,(1,0,0)),(0,1,0)) and np.allclose(rot(q,(0,1,0)),(0,0,1)): FIN=q
put('body','ThuBody',OR['body']); pair('w','ThuWing',OR['wing'],('body','body')); put('fin','ThuFin',OR['fin'],FIN,'body'); pair('st','ThuStab',OR['stab'],('body','body'))
for k in 'RLN': put('g'+k,'ThuGear'+k,OR['gear'][k],(0,0,0,1),'body')
for s,k in(('R',1),('L',-1)): put('gT'+s,'ThuGearT',(k*OR['gear']['T'][0],*OR['gear']['T'][1:]),(0,0,0,1),'w'+s)
def stock(key,full,pos,rot,parent): put(key,'x',pos,rot,parent); o=P[key]; old=f"ELE.x_{o['id']}"; o['name']=full; l=P[parent]['links']; l[l.index(old)]=f"{full}_{o['id']}"
stock('wm','missileController',(0,8.6,.3),(0,0,0,1),'body'); stock('ai','bdPilotAI',(0,8.2,.3),(0,0,0,1),'body'); stock('port','ELE.MerPort',(0,8.9,up(0,8.9)+.045),CAB,'body')
rails=[(x,y) for y in RYS for x in RX]; ZR=BZ-.19; WNODE=1+PYL
def craft(name,text,arm=()):
    save={k:(list(v['links']),list(v['att'])) for k,v in P.items()}; extra=[]
    for i,(rail,full,nd) in enumerate(arm):
        if isinstance(rail,str):
            sd,k=rail[0],int(rail[1]); s=1 if sd=='R' else -1; id=4200000700+i; b=P['w'+sd]; b['links'].append(f'{full}_{id}'); b['att'].append((f'mount{k}',f'{full}_{id}')); p=(s*WNODE-nd[0],WR[k-1]-nd[2],WZ-.03-nd[1]); extra.append(block(id,full,(p[0],p[2]+UPY,p[1]),(0,0,0,1),att=[('top',f"{b['name']}_{b['id']}")])); continue
        x,y=rails[rail-1]; id=4200000500+i; b=P['body']; b['links'].append(f'{full}_{id}'); b['att'].append((f'mount{rail}',f'{full}_{id}')); p=(x-nd[0],y-nd[2],ZR-nd[1]); extra.append(block(id,full,(p[0],p[2]+UPY,p[1]),(0,0,0,1),att=[('top',f"{b['name']}_{b['id']}")]))
    o=[f'ship = {name}\nversion = 1.12.5\ndescription = {text}\ntype = SPH\nsize = 34,10.5,31.5\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Plane\n']
    for q in P.values():
        w=(q['pos'][0],q['pos'][2]+UPY,q['pos'][1]); b=block(q['id'],q['name'],w,q['rot'],q['links'],q['att']); b=b.replace('mir = 1,1,1','mir = '+q['mir']) if q['mir'] else b
        b=b.replace('autostrutMode = Off','autostrutMode = Grandparent') if q['name']!='ELE.ThuBody' else b; b=srf(b,q['srf']) if q['srf'] else b
        if q['name']=='ELE.MerPort': b=b.replace('\tautostrutMode','\tmoduleVariantName = Tanker\n\tautostrutMode',1)
        o.append(b)
    for k,(l,a) in save.items(): P[k]['links'],P[k]['att']=l,a
    return ''.join(o+extra)
T='Eight-engine heavy bomber, crew of four. G is the gear, U the lights, B the brakes, action group 1 the bay doors. Nine mounts in the bay and three under each wing. To refuel in the air, fly close behind a tanker with its boom down and press TAKE ON FUEL on the port on the roof.'
if __name__=='__main__':
    nd=json.load(open(H+'/../umbra/bombs.json'))['bahaJdamMk83']; cm=(0,.25582,0)
    for d in sys.argv[1:]:
        for n,t,a in (('ELE Thunderhead Bomber',T,()),('ELE Thunderhead Bomber Armed',T+' Loaded with nine GPS guided bombs and six cruise missiles.',[(i,'bahaJdamMk83',nd) for i in range(1,10)]+[(s+k,'bahaAgm86B',cm) for k in '123' for s in 'RL'])): open(f'{d}/{n}.craft','w',newline='\n').write(craft(n,t,a))
    F={'ELE_ThuBody':14.0,'ELE_ThuWing':8.0}
    for k in(1,0):
        M=c=z=0
        for q in P.values():
            n=q['name'].replace('.','_')
            if n not in I['info']: continue
            m,co=I['info'][n]; m+=k*F.get(n,0); M+=m; c+=m*(q['pos'][1]+co[1])
        print('full' if k else 'dry',f'{M:.1f} t, balance {c/M:.2f}, lift {I["YL"]:.2f}, main wheels {MW[1]}')
