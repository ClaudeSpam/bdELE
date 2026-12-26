import sys,os,json,math; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/../truck']; from rigs import block,srf; from shape import *
I=json.load(open(H+'/info.json')); OR=json.load(open(H+'/origins.json')); r2=math.sqrt(.5); CAB=(r2,0,0,r2); UPY=-GND
A=open(H+'/../airlifter/craft.py').read(); exec(A[A.index('def qm('):A.index("put('nose'")])
put('nose','FtrNose',OR['nose']); put('body','FtrBody',OR['body'],CAB,'nose',('bottom','top')); put('tail','FtrTail',OR['tail'],CAB,'body',('bottom','top')); e=OR['engine']
put('eR','FtrEngine',e,CAB,'tail',('engineR','top')); put('eL','FtrEngine',(-e[0],e[1],e[2]),CAB,'tail',('engineL','top'))
d=math.radians(DIH)/2; roll=lambda a:(0,math.sin(a),0,math.cos(a))
pair('w','FtrWing',OR['wing'],('body','body')); pair('st','FtrStab',OR['stab'],('tail','tail'))
r=math.radians(90-CANT)/2; pair('fn','FtrFin',OR['fin'],('tail','tail'),qm(CAB,roll(r)),qm(qm(CAB,roll(-r)),(0,1,0,0)))
for k,n in(('R','FtrGearR'),('L','FtrGearL'),('N','FtrGearN')): put('g'+k,n,OR['gear'][k],(0,0,0,1),'nose' if k=='N' else 'body')
def stock(key,full,pos,rot,parent): put(key,'x',pos,rot,parent); o=P[key]; old=f"ELE.x_{o['id']}"; o['name']=full; l=P[parent]['links']; l[l.index(old)]=f"{full}_{o['id']}"
stock('wm','missileController',(0,4.75,-.05),(0,0,0,1),'nose'); stock('ai','bdPilotAI',(0,4.45,-.05),(0,0,0,1),'nose')
PORT=(0,.55,(section(FORE,.55/S,0)[1]+.035)*S)      # refuelling port on the spine, door just behind the canopy
stock('port','ELE.MerPort',PORT,CAB,'body')
def craft(name,arm=()):
    save={k:(list(v['links']),list(v['att'])) for k,v in P.items()}; extra=[]
    for i,(rail,full,nd) in enumerate(arm):
        x=(-.56,-.19,.19,.56)[rail-1]*S; id=4200000500+i; b=P['body']; b['links'].append(f'{full}_{id}'); b['att'].append((f'rail{rail}',f'{full}_{id}')); p=(x-nd[0],RY-nd[2],BZ*S-.075-nd[1]); extra.append(block(id,full,(p[0],p[2]+UPY,p[1]),(0,0,0,1),att=[('top',f"{b['name']}_{b['id']}")]))
    o=[f'ship = {name}\nversion = 1.12.5\ndescription = Single-seat stealth fighter. G is the gear, U the lights, B the brakes. To refuel in the air, fly close behind a tanker with its boom down and press TAKE ON FUEL on the port behind the canopy. Action group 1 opens the weapons bay, 2 is the afterburner, 4 the flaps and slats. Hang BDArmory missiles on the four rails in the bay or under the wings.\ntype = SPH\nsize = 8.2,3.2,11.8\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Plane\n']
    for q in P.values():
        w=(q['pos'][0],q['pos'][2]+UPY,q['pos'][1]); b=block(q['id'],q['name'],w,q['rot'],q['links'],q['att']); b=b.replace('mir = 1,1,1','mir = '+q['mir']) if q['mir'] else b
        b=b.replace('autostrutMode = Off','autostrutMode = Grandparent') if q['name']!='ELE.FtrNose' else b; b=srf(b,q['srf']) if q['srf'] else b
        if q['name']=='ELE.MerPort': b=b.replace('\tautostrutMode','\tmoduleVariantName = Tanker\n\tautostrutMode',1)
        ag=lambda mods:''.join(f'\tMODULE\n\t{{\n\t\tname = {m}\n\t\tisEnabled = True\n'+(f'\t\tACTIONS\n\t\t{{\n\t\t\t{a}\n\t\t\t{{\n\t\t\t\tactionGroup = {g}\n\t\t\t}}\n\t\t}}\n' if a else '')+'\t}\n' for m,a,g in mods)
        X=None
        if q['name']=='ELE.FtrWing': X=ag([('ModuleControlSurface','ActionToggle','Custom04'),('ModuleControlSurface',None,None),('ModuleControlSurface','ActionToggle','Custom04')])
        if q['name']=='ELE.FtrEngine': X=ag([('MultiModeEngine','ModeAction','Custom02')])
        if X: b=b.rstrip()[:-1]+X+'}\n'
        o.append(b)
    for k,(l,a) in save.items(): P[k]['links'],P[k]['att']=l,a
    return ''.join(o+extra)
if __name__=='__main__':
    for d in sys.argv[1:]:
        open(f'{d}/ELE Kestrel.craft','w',newline='\n').write(craft('ELE Kestrel'))
        if 'Retooled2' in d: open(f'{d}/ELE Kestrel Armed.craft','w',newline='\n').write(craft('ELE Kestrel Armed',[(i,'bahaAim120',(0,.09,-.175)) for i in(1,2,3,4)]))
    M=c=0; F={'ELE_FtrBody':2.6,'ELE_FtrTail':.4,'ELE_FtrWing':.55}
    for dry in(0,1):
        M=c=0
        for q in P.values():
            n=q['name'].replace('.','_')
            if n not in I['info']: continue
            m,co=I['info'][n]; y=q['pos'][1]+co[1]; m+=0 if dry else F.get(n,0); M+=m; c+=m*y
        print('dry' if dry else 'full',f'{M:.2f} t, balance y {c/M:.2f}')
    La,Ls=2*I['Aw'],2*I['As']; print(f"lift y {(La*I['yw']+Ls*I['ys']+2*3.9*.0-1.1*3.52*.4)/(La+Ls+1.1*3.52):.2f}, main gear {MW[1]}, parts {len(P)}")
