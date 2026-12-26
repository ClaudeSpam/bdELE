"""Writes the ready-made destroyer and prints her weight, trim and stability."""
import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/../truck']; from rigs import block,srf; from plan import *
S=math.sqrt(.5); CAB=(S,0,0,S); I=(0,0,0,1); UPY=4.6; P={}; N=[4210000000]
def qm(a,b): x1,y1,z1,w1=a; x2,y2,z2,w2=b; return(w1*x2+x1*w2+y1*z2-z1*y2,w1*y2-x1*z2+y1*w2+z1*x2,w1*z2+x1*y2-y1*x2+z1*w2,w1*w2-x1*x2-y1*y2-z1*z2)
def put(key,name,pos,m,rot=CAB,parent=None,stack=None,com=(0,0,0)):
    N[0]+=1; P[key]=dict(id=N[0],name=name,pos=pos,rot=rot,links=[],att=[],srf=None,m=m,com=com)
    if parent:
        a=P[parent]; me=f'{name}_{N[0]}'; pn=f"{a['name']}_{a['id']}"; a['links'].append(me)
        if stack: a['att'].append((stack[0],me)); P[key]['att'].append((stack[1],pn))
        else: P[key]['srf']=pn
E='ELE.Ship'; h=lambda n:dict(m=HULL[n]['mass'],com=(0,HULL[n]['com'],-.35))
put('Mid',E+'HullMid',ORG['Mid'],**h('Mid')); P['Mid']['m']+=20.; put('Fore',E+'HullFore',ORG['Fore'],parent='Mid',stack=('top','bottom'),**h('Fore')); put('Bow',E+'HullBow',ORG['Bow'],parent='Fore',stack=('top','bottom'),**h('Bow')); put('Aft',E+'HullAft',ORG['Aft'],parent='Mid',stack=('bottom','top'),**h('Aft')); put('Stern',E+'HullStern',ORG['Stern'],parent='Aft',stack=('bottom','top'),**h('Stern'))
put('House',E+'House',ORG['House'],LOAD_['House'],parent='Mid',com=(0,0,2)); put('Mast',E+'Mast',ORG['Mast'],LOAD_['Mast'],parent='House',com=(0,0,3)); put('Stack',E+'Stack',ORG['Stack'],LOAD_['Stack'],parent='House',com=(0,0,1.7)); put('Hangar',E+'Hangar',ORG['Hangar'],LOAD_['Hangar'],parent='Aft',com=(0,0,2)); put('Dome',E+'Sonar',ORG['Dome'],LOAD_['Dome'],parent='Bow')
put('Gun',E+'Gun',(0,GUNY,deck(GUNY)-.06),MG,rot=I,parent='Bow',com=(0,0,.9)); put('Array',E+'Array',(0,-41.75,3.78),1.6,parent='Stern')
UPR=(0,S,S,0); cells=[(x*.78,y) for y in(-.62,.62) for x in(-1.5,-.5,.5,1.5)]
for k,(y,z) in enumerate(VLS):
    put(f'V{k}',E+'VLS',(0,y,z),MV,parent='Aft' if k==2 else 'Fore',com=(0,0,-1))
    for i,(cx,cy) in enumerate(cells): cr=k==2 or(k==1 and i<4); put(f'M{k}{i}',E+('Cruise' if cr else 'Zenith' if k==0 and i<4 else 'Pike'),(cx,y+cy,z-3.85+(1.98 if cr else 2.05)),MC if cr else MS,rot=UPR,parent=f'V{k}',stack=(f'cell{i+1}','bottom'))
for s in(1,-1):
    a=math.radians(s*70)/2; yaw=(0,math.sin(a),0,math.cos(a)); X,Y=s*4.35,-11.4; n='R' if s>0 else 'L'; put('T'+n,E+'Tubes',(X,Y,deck(Y)),MT-.8,rot=qm(yaw,CAB),parent='Aft')
    for i,(x,zz) in enumerate(((-.27,.66),(.27,.66),(0,1.11))): t=math.radians(s*70); fy=-1.08+1.5; put(f'T{n}{i}',E+'Torpedo',(X+x*math.cos(t)+fy*math.sin(t),Y-x*math.sin(t)+fy*math.cos(t),deck(Y)+zz),.2655,rot=yaw,parent='T'+n,stack=(f'tube{i+1}','bottom'))
put('WM','missileController',(0,-1.9,15.32),.05,rot=I,parent='Mast'); put('AI','bdShipAI',(0,-.85,15.32),.05,rot=I,parent='Mast')
o=['ship = ELE Halberd Destroyer\nversion = 1.12.5\ndescription = Walkable destroyer. She moves herself from the runway to deep water when you launch. Throttle drives the propellers, A and D steer, B puts the engines astern. 24 vertical launch cells, 127 mm gun, torpedoes, bow and towed sonar.\ntype = SPH\nsize = 14,30,86\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Ship\n']
for q in P.values():
    b=block(q['id'],q['name'],(q['pos'][0],q['pos'][2]+UPY,q['pos'][1]),q['rot'],q['links'],q['att']); b=srf(b,q['srf']) if q['srf'] else b
    if not any(k in q['name'] for k in('Zenith','Pike','Cruise','Torpedo')): b=b.replace('autostrutMode = Off','autostrutMode = Grandparent').replace('rigidAttachment = False','rigidAttachment = True')
    if q['name']=='missileController':      # guns inside 6 km, missiles beyond
        i=b.rstrip().rfind('}'); b=b[:i]+'\tMODULE\n\t{\n\t\tname = MissileFire\n\t\tisEnabled = True\n\t\tguardRange = 20000\n\t\tgunRange = 6000\n\t\tmaxMissilesOnTarget = 2\n\t}\n}\n'
    o.append(b)
if __name__=='__main__':
    for d in sys.argv[1:]: open(f'{d}/ELE Halberd Destroyer.craft','w',newline='\n').write(''.join(o))
    M=sum(q['m'] for q in P.values()); c=[sum(q['m']*(q['pos'][i]+q['com'][i]) for q in P.values())/M for i in range(3)]; V,by,bz,bm=displacement(0); print(f'SHIP {len(P)} parts, {M:.0f} t; water moved at the waterline {V:.0f} t; weight centre y {c[1]:.2f} z {c[2]:.2f}; lift centre y {by:.2f}; righting height {bz+bm-c[2]:.2f} m')
