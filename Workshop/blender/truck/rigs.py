# Writes ready-to-drive craft files. World: x right, y up, z forward (SPH).
import sys
R=lambda p:(p[0],-p[2],p[1])                       # part space (nose +Y, top -Z) -> world for a part lying nose forward
S=.7071068; H=1.02; CAB=(S,0,0,S)
def block(id,name,pos,rot,links=(),att=(),parent=None,root=(0,H,0)):
    f=lambda v:','.join(f'{a:.6g}' for a in v); o=['PART','{',f'\tpart = {name}_{id}','\tpartName = Part',f'\tpos = {f(pos)}','\tattPos = 0,0,0',f'\tattPos0 = {f(pos)}',f'\trot = {f(rot)}','\tattRot = 0,0,0,1',f'\tattRot0 = {f(rot)}','\tmir = 1,1,1','\tsymMethod = Mirror','\tautostrutMode = Off','\trigidAttachment = False','\tistg = 0','\tresPri = 0','\tdstg = 0','\tsidx = -1','\tsqor = -1','\tsepI = 0','\tattm = 0','\tmodCost = 0','\tmodMass = 0','\tmodSize = 0,0,0']
    return '\n'.join(o+[f'\tlink = {l}' for l in links]+[f'\tattN = {n},{p}' for n,p in att]+['}'])+'\n'
add=lambda a,b:tuple(x+y for x,y in zip(a,b))
def wheels(parent,at,nodes,kind,n):
    out=[];links=[];att=[]
    for i,(nd,(x,y,z)) in enumerate(nodes):
        k=kind(nd); id=n+i; nm=f'{k}_{id}'; links.append(nm); att.append((nd,nm)); w=add(at,R((x+(-.17 if x<0 else .17),y,z))); out.append(block(id,k,w,(0,0,0,1) if x<0 else (0,1,0,0),att=[('hub',parent)]))
    return out,links,att
def nodes(y1,y2,z): return [('wheelFL',(-.63,y1,z)),('wheelFR',(.63,y1,z)),('wheelRL',(-.63,y2,z)),('wheelRR',(.63,y2,z))]
def srf(b,parent): return b.replace('\tattm = 0','\tattm = 1').rstrip()[:-1]+f'\tsrfN = srfAttach,{parent}\n}}\n'
WM='missileController'
LOAD={'ELE.TrailerSAM':[('tube%d'%n,(x,-2.63,z),'bahaPac-3','bottom',(0,0,-2.900545)) for n,(x,z) in enumerate(((-.4,-.72),(.4,-.72),(-.4,-1.51),(.4,-1.51)),1)],
 'ELE.TrailerRail':[('rail%d'%n,(x,.45,-.824),'ELE.StormShadow','top',(0,.2,0)) for n,x in enumerate((-.68,.68),1)]}
CABS={'civ':('ELE.TruckCab',1.02,(0,-1.62,-.16),nodes(1.2,-1.85,.48),lambda n:'ELE.TruckWheelSteer' if n[5]=='F' else 'ELE.TruckWheelDrive',(.55,-.12,-.5)),
 'mil':('ELE.TruckMil',1.22,(0,-1.75,.04),[(f'wheel{n}{s}',(x,y,.6)) for n,y in((1,1.5),(2,.3),(3,-1.25),(4,-2.3)) for s,x in(('L',-.63),('R',.63))],lambda n:'ELE.MilWheelSteer' if n[5] in '12' else 'ELE.MilWheelDrive',(.30,-.27,-.35))}
def rig(title,cabk,trailer):
    nm0,h,hp,wn,kind,wmp=CABS[cabk]; c=(0,h,0); cab=nm0+'_4200000001'; w,l,a=wheels(cab,c,wn,kind,4200000010); extra=[]
    if trailer:
        t=add(add(c,R(hp)),tuple(-q for q in R((0,2.2,.09)))); tr=trailer+'_4200000002'; w2,l2,a2=wheels(tr,t,nodes(-1.3,-2.22,.73),lambda n:'ELE.TrailerWheel',4200000020); ms=[]
        for i,(nd,p,nm,mn,mo) in enumerate(LOAD.get(trailer,[])):
            id=4200000030+i; l2.append(f'{nm}_{id}'); a2.append((nd,f'{nm}_{id}')); ms.append(block(id,nm,add(add(t,R(p)),tuple(-q for q in mo)),(0,0,0,1),att=[(mn,tr)]))
        if ms: wm=f'{WM}_4200000040'; l.append(wm); ms.append(srf(block(4200000040,WM,add(c,R(wmp)),(-S,0,0,S)),cab))
        if 'SAM' in trailer: l.append('scanLockRadar1_4200000041'); ms.append(srf(block(4200000041,'scanLockRadar1',add(c,R((-.42,.62,-1.9))),(0,0,0,1)),cab))
        l.append(tr); a.append(('hitch',tr)); extra=[block(4200000002,trailer,t,CAB,l2,[('hitch',cab)]+a2)]+w2+ms
    head=f'ship = {title}\nversion = 1.12.5\ndescription = Drive with WASD (rover controls). B is the brake, U the lamps. The dash buttons work too.\ntype = SPH\nsize = 2.4,3,{9 if trailer else 4.8}\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Rover\n'
    return head+block(4200000001,nm0,c,CAB,l,a)+''.join(w+extra)
def pantsir():
    import json,os; T=json.load(open(os.path.dirname(os.path.abspath(__file__))+'/tubes.json')); c=(0,1.22,0); cab='ELE.Pantsir_4200000001'; tn='ELE.PantsirTurret_4200000002'
    wn=[(f'wheel{n}{s}',(x,y,.6)) for n,y in((1,1.5),(2,.3),(3,-2.3),(4,-3.35)) for s,x in(('L',-.63),('R',.63))]; w,l,a=wheels(cab,c,wn,lambda n:'ELE.MilWheelSteer' if n[5] in '12' else 'ELE.MilWheelDrive',4200000010)
    t=add(c,R((0,-3.2,-.15))); I=(0,0,0,1); ms=[]; l2=[]; a2=[]
    for i,(x,z) in enumerate(T): id=4200000030+i; nm=f'ELE.PantsirMissile_{id}'; l2.append(nm); a2.append((f'tube{i+1}',nm)); ms.append(block(id,'ELE.PantsirMissile',add(t,(x,z,-.84+1.2)),I,att=[('bottom',tn)]))
    l.append(tn); a.append(('turret',tn)); head='ship = ELE Warhaul Air Defence\nversion = 1.12.5\ndescription = Crew of four. Drive with WASD (rover controls), B is the brake. Sit at the desks for radar, guns and missiles, or switch GUARD on and the crew fights by itself.\ntype = SPH\nsize = 2.4,4.6,6.6\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Rover\n'
    return head+block(4200000001,'ELE.Pantsir',c,CAB,l,a)+''.join(w)+block(4200000002,'ELE.PantsirTurret',t,I,l2,[('bottom',cab)]+a2)+''.join(ms)
def radar(): return rig('ELE Warhaul Radar','mil','ELE.TrailerRadar')      # the trailer has its own weapon manager
def station():
    t=(0,1.22,0); tr='ELE.TrailerRadar_4200000002'; w,l,a=wheels(tr,t,nodes(-1.3,-2.22,.73),lambda n:'ELE.TrailerWheel',4200000020)
    head='ship = ELE Radar Station\nversion = 1.12.5\ndescription = The radar trailer on its own, run as a probe. Switch a radar on and it raises itself. Every launcher on its team gets its picture and its locks.\ntype = SPH\nsize = 2.4,3,5\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Probe\n'
    return head+block(4200000002,'ELE.TrailerRadar',t,CAB,l,a)+''.join(w)
def lr():
    LOAD['ELE.TrailerSAM']=[(n,p,'ELE.LRSam',mn,(0,0,-2.95)) for n,p,_,mn,_ in LOAD['ELE.TrailerSAM']]
    return rig('ELE Warhaul LR-240 Launcher','mil','ELE.TrailerSAM').replace('scanLockRadar1_','ELE.LRRadar_')
if __name__=='__main__':
    for d in sys.argv[1:]: open(f'{d}/ELE Warhaul Air Defence.craft','w',newline='\n').write(pantsir())
    for t,k,b in(('ELE Longhaul Truck','civ',''),('ELE Longhaul with Flatbed','civ','ELE.TrailerFlat'),('ELE Warhaul 8x8','mil',''),('ELE Warhaul SAM Launcher','mil','ELE.TrailerSAM'),('ELE Warhaul Storm Shadow Launcher','mil','ELE.TrailerRail')):
        for d in sys.argv[1:]: open(f'{d}/{t}.craft','w',newline='\n').write(rig(t,k,b))
    for d in sys.argv[1:]: open(f'{d}/ELE Warhaul Radar.craft','w',newline='\n').write(radar())
    for d in sys.argv[1:]: open(f'{d}/ELE Warhaul LR-240 Launcher.craft','w',newline='\n').write(lr())
    for d in sys.argv[1:]: open(f'{d}/ELE Radar Station.craft','w',newline='\n').write(station())
