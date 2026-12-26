import sys,os,json,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/../truck']; from rigs import block,srf; from shape import *
I=json.load(open(H+'/info.json')); OR=json.load(open(H+'/origins.json')); r2=math.sqrt(.5); CAB=(r2,0,0,r2); UPY=-GND
A_c=open(H+'/../airlifter/craft.py').read(); exec(A_c[A_c.index('def qm('):A_c.index("put('nose'")])
put('body','ShardBody',OR['body']); pair('w','ShardWing',OR['wing'],('body','body')); pair('f','ShardFin',OR['fin'],('body','body')); put('port','ShardPort',OR['port'],CAB,'body')
for k in 'RLN': put('g'+k,'ShardGear'+k,OR['gear'][k],(0,0,0,1),'body')
def craft(name,text,arm=()):
    save={k:(list(v['links']),list(v['att'])) for k,v in P.items()}; extra=[]
    for i,(rail,full,nd) in enumerate(arm):
        x,y=RAIL[rail-1]; id=4200000500+i; b=P['body']; b['links'].append(f'{full}_{id}'); b['att'].append((f'mount{rail}',f'{full}_{id}')); p=(x-nd[0],y-nd[2],RZ-nd[1]); extra.append(block(id,full,(p[0],p[2]+UPY,p[1]),(0,0,0,1),att=[('top',f"{b['name']}_{b['id']}")]))
    o=[f'ship = {name}\nversion = 1.12.5\ndescription = {text}\ntype = SPH\nsize = 8.8,2.9,11.5\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Plane\n']
    for q in P.values():
        w=(q['pos'][0],q['pos'][2]+UPY,q['pos'][1]); b=block(q['id'],q['name'],w,q['rot'],q['links'],q['att']); b=b.replace('mir = 1,1,1','mir = '+q['mir']) if q['mir'] else b
        b=b.replace('autostrutMode = Off','autostrutMode = Grandparent') if q['name']!='ELE.ShardBody' else b; b=srf(b,q['srf']) if q['srf'] else b; o.append(b)
    for k,(l,a) in save.items(): P[k]['links'],P[k]['att']=l,a
    return ''.join(o+extra)
T='Faceted stealth jet, one pilot. Weapons manager and AI pilot are built in. G is the gear, U the lights, B the brakes, action group 1 the bay doors, action group 2 the canopy and the steps. To refuel in the air, fly close behind a tanker with its boom down and press TAKE ON FUEL on the port on the back. A fuel truck plugs in under the flap on the right.'
if __name__=='__main__':
    AIM=(0,.09,-.175)
    for d in sys.argv[1:]:
        for n,t,a in(('ELE Shard',T,()),('ELE Shard Armed',T+' Loaded with four radar guided missiles inside.',[(i,'bahaAim120',AIM) for i in(1,2,3,4)])): open(f'{d}/{n}.craft','w',newline='\n').write(craft(n,t,a))
    F={'ELE_ShardBody':3.2+.2,'ELE_ShardWing':.2}
    for k in(1,0):
        M=c=0
        for q in P.values(): m,co=I['info'][q['name'].replace('.','_')]; m+=k*F.get(q['name'].replace('.','_'),0); M+=m; c+=m*(q['pos'][1]+co[1])
        print('full' if k else 'dry',f'{M:.2f} t, balance {c/M:.2f}, lift {I["YL"]:.2f}, main wheels {MW[1]}, nose load {(c/M-MW[1])/(NW[1]-MW[1])*100:.0f} %')
