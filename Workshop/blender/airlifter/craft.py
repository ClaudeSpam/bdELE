"""Writes the ready-made plane. Also prints weight and balance."""
import sys,os,json,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/../truck']; from rigs import block,srf; from shape import *
I=json.load(open(H+'/info.json')); OR=json.load(open(H+'/origins.json')); S=math.sqrt(.5); CAB=(S,0,0,S); UPY=-GND
def qm(a,b): x1,y1,z1,w1=a; x2,y2,z2,w2=b; return(w1*x2+x1*w2+y1*z2-z1*y2,w1*y2-x1*z2+y1*w2+z1*x2,w1*z2+x1*y2-y1*x2+z1*w2,w1*w2-x1*x2-y1*y2-z1*z2)
FLIP=qm(CAB,(0,1,0,0)); P={}; N=[4200000000]
def put(key,name,pos,rot=CAB,parent=None,stack=None,mir=None):
    N[0]+=1; P[key]=dict(id=N[0],name='ELE.'+name,pos=pos,rot=rot,links=[],att=[],parent=parent,mir=mir,srf=stack is None and parent is not None)
    if parent:
        a=P[parent]; me=f'ELE.{name}_{N[0]}'; pn=f"{a['name']}_{a['id']}"; a['links'].append(me)
        if stack: a['att'].append((stack[0],me)); P[key]['att'].append((stack[1],pn))
        else: P[key]['srf']=pn
def pair(key,name,p,parent,rot=CAB,lrot=FLIP,mir='1,1,-1'):
    put(key+'R',name,p,rot,parent[0]); put(key+'L',name,(-p[0],p[1],p[2]),lrot,parent[1],mir=mir)
put('nose','LiftNose',(0,3,0)); prev='nose'; n=int(HOLD/5)
for i in range(n): put(f'h{i}','LiftHold',(0,-2.5-5*i,0),CAB,prev,('bottom','top')); prev=f'h{i}'
put('tail','LiftTail',(0,-HOLD,0),CAB,prev,('bottom','top')); put('hump','LiftHump',(0,-8,BT),CAB,'h1')
pair('wi','LiftWingIn',OR['wingIn'],('h1','h1'))
for s,rot,mir in(('R',CAB,None),('L',FLIP,'1,1,-1')): o=OR['wingOut']; put('wo'+s,'LiftWingOut',(o[0]*(1 if s=='R' else -1),o[1],o[2]),rot,'wi'+s,('out','in'),mir)
for k,(x,) in enumerate(ENG): le,c,z=wing(x); pair(f'e{k}','LiftEngine',(x,le+.5,z-2.02),('wiR','wiL'),lrot=CAB,mir=None)
pair('sp','LiftSponson',(4.5,-13.6,-2.0),('h2','h2'))
for k,y in enumerate((-12.1,-15.1)): pair(f'g{k}','LiftGearMain',(4.5,y,GND+.55),('spR','spL'),(0,0,0,1),(0,0,0,1),None)
put('gn','LiftGearNose',(0,4.2,GND+.55),(0,0,0,1),'nose')
t=lambda o:(o[0],o[1]-HOLD,o[2]); pair('bm','LiftBoom',t(OR['boom']),('tail','tail')); tr=math.radians(3.02)/2; tq=(math.sin(tr),0,0,math.cos(tr)); TR=qm(tq,CAB); pair('st','LiftStab',t(OR['stab']),('bmR','bmL'),TR,qm(TR,(0,1,0,0)))
r=math.radians(90-22)/2; roll=(0,math.sin(r),0,math.cos(r)); rf=qm(CAB,roll); r2=(0,math.sin(-r),0,math.cos(-r)); pair('fn','LiftFin',t(OR['fin']),('bmR','bmL'),rf,qm(qm(CAB,r2),(0,1,0,0)))
def rotv(q,v): x,y,z,w=q; a=qm(qm(q,(*v,0)),(-x,-y,-z,w)); return a[:3]
def craft(fuel=1.0):
    o=['ship = ELE Stratohaul\nversion = 1.12.5\ndescription = Heavy airlifter. Two truck-and-trailer rigs fit side by side with room behind them. Open the ramp, drive in, set the brakes, then press TIE DOWN. G is the gear, U the lights, B the brakes; action group 1 is the ramp, 2 ties down, 3 releases, 4 is the flaps, 5 reverses thrust.\ntype = SPH\nsize = 52,11,42\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Plane\n']
    for q in P.values():
        w=(q["pos"][0],q['pos'][2]+UPY,q['pos'][1]); b=block(q['id'],q['name'],w,q['rot'],q['links'],q['att'])
        if q['mir']: b=b.replace('mir = 1,1,1','mir = '+q['mir'])
        b=b.replace('autostrutMode = Off','autostrutMode = Grandparent') if q['name'] not in('ELE.LiftNose',) else b
        b=srf(b,q['srf']) if q['srf'] else b
        if q['name']=='ELE.LiftWingIn': b=b.rstrip()[:-1]+'\tMODULE\n\t{\n\t\tname = ModuleControlSurface\n\t\tisEnabled = True\n\t\tACTIONS\n\t\t{\n\t\t\tActionToggle\n\t\t\t{\n\t\t\t\tactionGroup = Custom04\n\t\t\t}\n\t\t}\n\t}\n}\n'
        o.append(b)
    return ''.join(o)
if __name__=='__main__':
    for d in sys.argv[1:]: open(f'{d}/ELE Stratohaul.craft','w',newline='\n').write(craft())
    M=0;c=[0,0,0]; L=0; ly=0; F=2400*.005
    off={'ELE.LiftWingIn':I['lift']['wingIn'][1],'ELE.LiftWingOut':I['lift']['wingOut'][1],'ELE.LiftTail':(0,-2.4,0),'ELE.LiftBoom':(0,-3,0)}
    for q in P.values():
        m=I['mass'][q['name'].replace('.','_')]+(F if 'WingIn' in q['name'] else 0); a=off.get(q['name'],(0,0,0)); M+=m; c[1]+=m*(q['pos'][1]+a[1]); c[2]+=m*q['pos'][2]
        for k in('wingIn','wingOut','stab'):
            if q['name'].lower().endswith('lift'+k.lower()): v,d=I['lift'][k]; L+=v; ly+=v*(q['pos'][1]+d[1])
    print(f'mass with fuel {M:.1f} t, centre of mass y {c[1]/M:.2f} z {c[2]/M:.2f}; lift {L:.1f} at y {ly/L:.2f}; main gear -13.6, nose gear 4.2; parts {len(P)}')
