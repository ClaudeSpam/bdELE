import sys,os,json,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/../truck']; from rigs import block,srf; from shape import *
I=json.load(open(H+'/info.json')); OR=json.load(open(H+'/origins.json')); r2=math.sqrt(.5); CAB=(r2,0,0,r2); UPY=-GND
A=open(H+'/../airlifter/craft.py').read(); exec(A[A.index('def qm('):A.index("put('nose'")])
put('body','UmbBody',OR['body']); pair('w','UmbWing',OR['wing'],('body','body'))
for k in 'RLN': put('g'+k,'UmbGear'+k,OR['gear'][k],(0,0,0,1),'body')
def stock(key,full,pos,rot,parent): put(key,'x',pos,rot,parent); o=P[key]; old=f"ELE.x_{o['id']}"; o['name']=full; l=P[parent]['links']; l[l.index(old)]=f"{full}_{o['id']}"
stock('wm','missileController',(0,4.6,.15),(0,0,0,1),'body'); stock('ai','bdPilotAI',(0,4.3,.15),(0,0,0,1),'body'); stock('port','ELE.MerPort',(0,-1.75,up(0,-1.75)+.045),CAB,'body')
rails=[(x,y) for y in RYS for x in(-RX[1],-RX[0],RX[0],RX[1])]
def craft(name,text,arm=()):
    save={k:(list(v['links']),list(v['att'])) for k,v in P.items()}; extra=[]
    for i,(rail,full,nd) in enumerate(arm):
        x,y=rails[rail-1]; id=4200000500+i; b=P['body']; b['links'].append(f'{full}_{id}'); b['att'].append((f'mount{rail}',f'{full}_{id}')); p=(x-nd[0],y-nd[2],BZ-.155-nd[1]); extra.append(block(id,full,(p[0],p[2]+UPY,p[1]),(0,0,0,1),att=[('top',f"{b['name']}_{b['id']}")]))
    o=[f'ship = {name}\nversion = 1.12.5\ndescription = {text}\ntype = SPH\nsize = 28,3.2,13\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Plane\n']
    for q in P.values():
        w=(q['pos'][0],q['pos'][2]+UPY,q['pos'][1]); b=block(q['id'],q['name'],w,q['rot'],q['links'],q['att']); b=b.replace('mir = 1,1,1','mir = '+q['mir']) if q['mir'] else b
        b=b.replace('autostrutMode = Off','autostrutMode = Grandparent') if q['name']!='ELE.UmbBody' else b; b=srf(b,q['srf']) if q['srf'] else b
        if q['name']=='ELE.MerPort': b=b.replace('\tautostrutMode','\tmoduleVariantName = Tanker\n\tautostrutMode',1)
        o.append(b)
    for k,(l,a) in save.items(): P[k]['links'],P[k]['att']=l,a
    return ''.join(o+extra)
T='Stealth flying-wing bomber, one pilot. G is the gear, U the lights, B the brakes and air brake, action group 1 the bay doors. Eight mounts in two bays. To refuel in the air, fly close behind a tanker with its boom down and press TAKE ON FUEL on the port on the back.'
if __name__=='__main__':
    nd=json.load(open(H+'/bombs.json'))
    for d in sys.argv[1:]:
        for n,t,a in (('ELE Umbra Bomber',T,()),('ELE Umbra Bomber Armed',T+' Loaded with eight GPS guided bombs.',[(i,'bahaJdamMk83',nd['bahaJdamMk83']) for i in range(1,9)])): open(f'{d}/{n}.craft','w',newline='\n').write(craft(n,t,a))
    F={'ELE_UmbBody':13.0,'ELE_UmbWing':3.5}
    for k in(1,0):
        M=c=z=0
        for q in P.values():
            n=q['name'].replace('.','_')
            if n not in I['info']: continue
            m,co=I['info'][n]; m+=k*F.get(n,0); M+=m; c+=m*(q['pos'][1]+co[1])
        print('full' if k else 'dry',f'{M:.1f} t, balance {c/M:.2f}, lift {I["YL"]:.2f}, main wheels {MW[1]}')
