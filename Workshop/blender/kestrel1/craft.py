import sys,os,json,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/../truck']; from rigs import block,srf; from shape import *
I=json.load(open(H+'/info.json')); OR=json.load(open(H+'/origins.json')); r2=math.sqrt(.5); CAB=(r2,0,0,r2); UPY=-GND
A_c=open(H+'/../airlifter/craft.py').read(); exec(A_c[A_c.index('def qm('):A_c.index("put('nose'")])
put('body','Kestrel',OR['body'])
def craft(name,text,arm=()):
    save={k:(list(v['links']),list(v['att'])) for k,v in P.items()}; extra=[]
    for i,(rail,full,nd) in enumerate(arm):
        x,y=RAILS[rail-1]; id=4200000500+i; b=P['body']; b['links'].append(f'{full}_{id}'); b['att'].append((f'mount{rail}',f'{full}_{id}')); p=(x-nd[0],y-nd[2],BZ*S-.080-nd[1]); extra.append(block(id,full,(p[0],p[2]+UPY,p[1]),(0,0,0,1),att=[('top',f"{b['name']}_{b['id']}")]))
    o=[f'ship = {name}\nversion = 1.12.5\ndescription = {text}\ntype = SPH\nsize = 8.2,3.2,12.2\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Plane\n']
    for q in P.values():
        w=(q['pos'][0],q['pos'][2]+UPY,q['pos'][1]); b=block(q['id'],q['name'],w,q['rot'],q['links'],q['att']); b=b.replace('mir = 1,1,1','mir = '+q['mir']) if q['mir'] else b
        b=b.replace('autostrutMode = Off','autostrutMode = Grandparent') if q['name']!='ELE.Kestrel' else b; b=srf(b,q['srf']) if q['srf'] else b; o.append(b)
    for k,(l,a) in save.items(): P[k]['links'],P[k]['att']=l,a
    return ''.join(o+extra)
T='Single-seat stealth fighter. The whole plane is one part with weapons manager, AI pilot, radar, targeting camera and refuelling port built in. G is the gear, U the lights, B the brakes, action group 1 the bay doors, 2 the afterburners, 4 the flaps and slats. To refuel in the air, fly close behind a tanker with its boom down and press TAKE ON FUEL on the port behind the canopy. Weapons go on the four rails in the bay or under the wings.'
if __name__=='__main__':
    AIM=(0,.09,-.175)
    for d in sys.argv[1:]:
        for n,t,a in(('ELE Kestrel',T,()),('ELE Kestrel Armed',T+' Loaded with four radar guided missiles inside.',[(i,'bahaAim120',AIM) for i in(1,2,3,4)])): open(f'{d}/{n}.craft','w',newline='\n').write(craft(n,t,a))
    print('craft ok, parts',len(P))
