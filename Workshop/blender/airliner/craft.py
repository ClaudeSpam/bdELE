"""Writes the four ready-made planes and prints weight and balance. args: folders"""
import sys,os,json,math,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+'/../truck']; from rigs import block,srf; from shape import *
I=json.load(open(H+'/info.json')); OR=json.load(open(H+'/origins.json')); S=math.sqrt(.5); CAB=(S,0,0,S); UPY=-GND; IDQ=(0,0,0,1)
def qm(a,b): x1,y1,z1,w1=a; x2,y2,z2,w2=b; return(w1*x2+x1*w2+y1*z2-z1*y2,w1*y2-x1*z2+y1*w2+z1*x2,w1*z2+x1*y2-y1*x2+z1*w2,w1*w2-x1*x2-y1*y2-z1*z2)
FLIP=qm(CAB,(0,1,0,0)); FIN=(.5,.5,.5,.5)
def rot(q,v): a=qm(qm(q,(*v,0)),(-q[0],-q[1],-q[2],q[3])); return a[:3]
# check: fin part x must point up, y forward
for q in((.5,.5,.5,.5),(-.5,-.5,.5,.5),(.5,-.5,.5,.5),(-.5,.5,.5,.5),(.5,.5,-.5,.5),(-.5,-.5,-.5,.5),(-.5,.5,-.5,.5),(.5,-.5,-.5,.5)):
    if np.allclose(rot(q,(1,0,0)),(0,1,0)) and np.allclose(rot(q,(0,1,0)),(0,0,1)): FIN=q
assert np.allclose(rot(FIN,(1,0,0)),(0,1,0))
VER={'Airliner':('A','A','Air','Civ','Two-engine widebody with three rows of wide seats, economy behind and room for 42 real passengers.'),
 'Freighter':('C','C','Cargo','Civ','Open freight hold with a ramp at the back and a big door on the left. Press 1 for the ramp, set the brakes, drive in and tie down (2). Action group 3 releases, 7 is the side door.'),
 'Tanker':('B','T','Tanker','Mil','Carries fuel for other aircraft. Action group 1 lowers the boom; the other aircraft presses TAKE ON FUEL on its flush port close behind. The operator sits in the tail.'),
 'Sentry':('W','W','Sentry','Mil','Radar watch aircraft with a turning dome that sees all round it, and twelve operator desks. Action group 1 switches the radar.')}
def nosedown(q,deg=1.6):
    """The tailplane sits a little nose down, so the plane cruises with its elevator near the middle."""
    a=math.radians(deg/2); s,k=math.sin(a),math.cos(a); x,y,z,w=q; return (k*x+s*w,k*y-s*z,k*z+s*y,k*w-s*x)
def build(v):
    cb,tl,liv,bt,desc=VER[v]; P={}; N=[4200000000]
    def put(key,name,pos,r=CAB,parent=None,stack=None,mir=None,var=None):
        N[0]+=1; P[key]=dict(id=N[0],name='ELE.'+name,pos=pos,rot=r,links=[],att=[],mir=mir,srf=None,var=var)
        if parent:
            a=P[parent]; me=f'ELE.{name}_{N[0]}'; pn=f"{a['name']}_{a['id']}"; a['links'].append(me)
            if stack: a['att'].append((stack[0],me)); P[key]['att'].append((stack[1],pn))
            else: P[key]['srf']=pn
    put('nose','MerNose',(0,12,0),var=liv); put('cab','MerCabin'+cb,CAB0,CAB,'nose',('bottom','top'),var=liv); put('tail','MerTail'+tl,(0,-8,0),CAB,'cab',('bottom','top'),var=liv)
    for s,r,mir in(('R',CAB,None),('L',FLIP,'1,1,-1')):
        k=1 if s=='R' else -1; o=OR['wingIn']; put('wi'+s,'MerWingIn',(k*o[0],o[1],o[2]),r,'cab',mir=mir,var=bt); o=OR['wingOut']; put('wo'+s,'MerWingOut',(k*o[0],o[1],o[2]),r,'wi'+s,('out','in'),mir,bt)
        put('e'+s,'MerEngine',(k*ENG[0],ENG[2],ENG[1]),CAB,'wi'+s,var=bt); o=OR['stab']; put('st'+s,'MerStab',(k*o[0],o[1],o[2]),nosedown(r,2.8 if v=='Tanker' else 1.6),'tail',mir=mir,var=bt); put('g'+s,'MerGear'+s,tuple(OR['gear'][s]),IDQ,'cab',var=bt)
    put('gn','MerGearN',tuple(OR['gear']['N']),IDQ,'nose',var=bt); put('fin','MerFin',(0,-16.6,1.85),FIN,'tail',var=liv)
    if v=='Tanker': put('boom','MerBoom',tuple(OR['boom']),CAB,'tail',var='Mil')
    if v=='Sentry': put('dome','MerDome',tuple(OR['dome']),CAB,'cab',var=liv); put('kit','MerSentryKit',tuple(OR['sentry']),CAB,'cab',var=liv)
    if v!='Airliner': put('port','MerPort',(0,14.1,fus(14.1)[0]),CAB,'nose',var=liv)
    return P,desc
AG=lambda ev,g:f'\t\tACTIONS\n\t\t{{\n\t\t\t{ev}\n\t\t\t{{\n\t\t\t\tactionGroup = {g}\n\t\t\t}}\n\t\t}}\n'
def mod(n,extra=''): return f'\tMODULE\n\t{{\n\t\tname = {n}\n\t\tisEnabled = True\n{extra}\t}}\n'
def craft(v):
    P,desc=build(v); o=[f'ship = ELE Meridian {v}\nversion = 1.12.5\ndescription = {desc} G is the gear, U the lights, B the brakes; action group 4 is the flaps, 5 reverses thrust, 6 is the spoilers.\ntype = SPH\nsize = 43,13,42\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Plane\n']
    for q in P.values():
        b=block(q['id'],q['name'],(q['pos'][0],q['pos'][2]+UPY,q['pos'][1]),q['rot'],q['links'],q['att'])
        if q['mir']: b=b.replace('mir = 1,1,1','mir = '+q['mir'])
        if q['name']!='ELE.MerNose': b=b.replace('autostrutMode = Off','autostrutMode = Grandparent')
        if q['srf']: b=srf(b,q['srf'])
        b=b if q['var']=='x' else b.replace('\tsymMethod = Mirror',f'\tsymMethod = Mirror\n\tmoduleVariantName = {q["var"]}',1); x='' if q['var']=='x' else mod('ModulePartVariants',f'\t\tselectedVariant = {q["var"]}\n'); n=q['name'][4:]
        if n=='MerWingIn': x=mod('ModuleControlSurface',AG('ActionToggle','Custom04'))*2+mod('ModuleControlSurface')+mod('ModuleControlSurface',AG('ActionToggle','Custom04'))+mod('ModuleAeroSurface',AG('ActionToggle','Custom06'))*2+x
        if n=='MerWingOut': x=mod('ModuleControlSurface')+mod('ModuleControlSurface',AG('ActionToggle','Custom04'))+x
        if n=='MerCabinC': x=mod('ModuleAnimateGeneric',AG('ToggleAction','Custom07'))+x
        if n=='MerBoom': x=mod('FuelBoom',AG('ActionActivate','Custom01'))+x
        if n=='MerDome': x+=mod('ModuleRadar',AG('AGToggle','Custom01'))
        o.append(b.rstrip()[:-1]+x+'}\n')
    return ''.join(o)
def balance(v,fuel=1):
    P,_=build(v); M=0;c=np.zeros(3);L=0;ly=0; off=dict(MerNose=(0,2.6,-.2),MerEngine=(0,-2.2,0),MerWingIn=I['lift']['wingIn'][1],MerWingOut=I['lift']['wingOut'][1],MerStab=I['lift']['stab'][1])
    for q in P.values():
        n=q['name'][4:]; m=I['mass'].get(f'ELE_{n}',.05)+fuel*(13 if n=='MerWingIn' else 20 if n=='MerCabinB' else 0); a=(0,-5.2,.4) if n.startswith('MerTail') else off.get(n,(0,0,0)); M+=m; c+=m*np.array([0,q['pos'][1]+a[1],q['pos'][2]])
        k=n[3].lower()+n[4:]
        if k in I['lift']: l,d=I['lift'][k]; L+=l; ly+=l*(q['pos'][1]+d[1])
    return f'{v:10s} fuel {fuel}: {M:5.1f} t, balance y {c[1]/M:6.2f} z {c[2]/M:5.2f}; lift centre y {ly/L:6.2f} ({L:.1f}); main gear {MG[1]}, nose gear {NG[1]}; {len(P)} parts'
if __name__=='__main__':
    for d in sys.argv[1:]:
        for v in VER: open(f'{d}/ELE Meridian {v}.craft','w',newline='\n').write(craft(v))
    for v in VER: print(balance(v)); print(balance(v,0))
