"""Writes both ready-made submarines and prints weight and trim. args: output folders"""
import sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/../truck']; from rigs import block,srf; from gen_cfg import *; import re
S_=math.sqrt(.5); CAB=(S_,0,0,S_); I=(0,0,0,1); UPR=(0,S_,S_,0); base=json.load(open(H+'/ids.json')) if 0 else None
for K,T0 in(('A','ELE Stiletto Attack Sub'),('B','ELE Leviathan Missile Sub')):
    s,m=masses(K); k=s.R/4.6; UPY=s.R+1.5; P={}; N=[4220000000 if K=='A' else 4230000000]; E=json.load(open(f'{H}/ext_{K}.json'))
    def put(key,name,pos,m_,rot=CAB,parent=None,stack=None,cy=None):
        N[0]+=1; P[key]=dict(id=N[0],name=name,pos=pos,rot=rot,links=[],att=[],srf=None,m=m_,cy=cy if cy is not None else pos[1])
        if parent:
            a=P[parent]; me=f'{name}_{N[0]}'; pn=f"{a['name']}_{a['id']}"; a['links'].append(me)
            if stack: a['att'].append((stack[0],me)); P[key]['att'].append((stack[1],pn))
            else: P[key]['srf']=pn
    e=f'ELE.Sub{K}'; put('Hull',e+'Hull',s.org['Hull'],m['Hull'][0],cy=m['Hull'][1]); put('Bow',e+'Bow',s.org['Bow'],m['Bow'][0],parent='Hull',stack=('top','bottom'),cy=m['Bow'][1]); put('Stern',e+'Stern',s.org['Stern'],m['Stern'][0],parent='Hull',stack=('bottom','top'),cy=m['Stern'][1]); put('Sail',e+'Sail',s.org['Sail'],LOAD['Sail'][K],parent='Hull')
    for i,(x,z) in enumerate(s.tubes()): put(f'T{i}','ELE.SubTorpedo',(x,tuby(s,x,z)+2.3,z),MT,rot=I,parent='Bow',stack=(f'tube{i+1}','bottom'))
    d=4.3 if K=='A' else s.cell_d
    for i,(x,y) in enumerate(s.cells): put(f'M{i}','ELE.ShipCruise' if K=='A' else 'ELE.SubSLBM',(x,y,s.ztop(y)-d+(1.98 if K=='A' else 4.8)),1.25 if K=='A' else MM,rot=UPR,parent=s.cell_part,stack=(f'cell{i+1}','bottom'))
    y=(s.sail[0]+s.sail[1])/2-1.2*k; put('WM','missileController',(0,y,s.R*s.top+1.2),.05,rot=I,parent='Sail'); put('AI','bdShipAI',(0,y+.8,s.R*s.top+1.2),.05,rot=I,parent='Sail')
    o=[f'ship = {T0}\nversion = 1.12.5\ndescription = Walkable submarine. She moves herself from the runway to deep water when you launch. Throttle drives her, A and D steer, W and S push the nose down and up, or order a depth in the hull menu. Battle stations: action group 1. Masts: action group 2.\ntype = SPH\nsize = {2*s.R+2:.0f},{2*s.R+6:.0f},{s.L+1:.0f}\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Ship\n']
    for q in P.values():
        b=block(q['id'],q['name'],(q['pos'][0],q['pos'][2]+UPY,q['pos'][1]),q['rot'],q['links'],q['att']); b=srf(b,q['srf']) if q['srf'] else b
        if not any(t in q['name'] for t in('SLBM','Cruise','Torpedo')): b=b.replace('autostrutMode = Off','autostrutMode = Grandparent').replace('rigidAttachment = False','rigidAttachment = True')
        x=None
        if q['name']=='missileController': x='MissileFire\n\t\tisEnabled = True\n\t\tguardRange = 25000\n\t\tgunRange = 500\n\t\tmaxMissilesOnTarget = 2'
        if q['name']=='bdShipAI': x='BDModuleSurfaceAI\n\t\tisEnabled = True\n\t\tSurfaceTypeName = Submarine\n\t\tCombatAltitude = -60'
        if x: i=b.rstrip().rfind('}'); b=b[:i]+'\tMODULE\n\t{\n\t\tname = '+x+'\n\t}\n}\n'
        o.append(b)
    for f in sys.argv[1:]: open(f'{f}/{T0}.craft','w',newline='\n').write(''.join(o))
    M=sum(q['m'] for q in P.values()); V,vy,vz=s.vol(s.cut[3],s.cut[0]); print(f"SUB {T0}: {len(P)} parts, {M:.0f} t, closed volume {V:.0f} t, weight centre y {sum(q['m']*q['cy'] for q in P.values())/M:.2f}, lift centre y {vy:.2f}")
