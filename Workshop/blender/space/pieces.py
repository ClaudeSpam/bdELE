"""Runs the approved shape files unchanged and sorts what they build into fixed and moving pieces. args: -- Lifter|Eye|Radar|Relay|Nav|Watch|Scout [quick]"""
import sys,json,re; H='D:/KSP_Dev/blender/space'; sys.path[:0]=[H,'D:/KSP_Dev/blender']; W=sys.argv[sys.argv.index('--')+1]; Q='quick' in sys.argv; argv=sys.argv[:]
import bpy,math; from mathutils import Matrix,Vector
M2=lambda M:[list(r) for r in M]
P={}      # piece -> objects
INFO={'inst':{},'wing':[],'move':{}}
def moved(objs,M):
    for o in objs: o.data.transform(M@o.matrix_world); o.matrix_world=Matrix.Identity(4)
if W=='Lifter':
    sys.argv=['x','--','land']; t=open('D:/KSP_Dev/blender/lifter/build.py').read(); t=t[:t.index("if 'cut' in COL")]; t=t.replace('def engine(c):','def engine(c=0):').replace('lambda:engine(1)','engine').replace('lambda:engine(0)','engine')
    t=re.sub(r"^grp\(sat,.*$","",t,flags=re.M); t=re.sub(r"^def grp\(f,M\):.*$","from __main__ import grp",t,flags=re.M)
    def grp(f,M):
        k=f.__name__; a=set(bpy.data.objects); 
        if k in('gridfin','leg','engine','rcs'):
            INFO['inst'].setdefault(k,[]).append(M2(M))
            if k in P: return
            f(); bpy.context.view_layer.update(); P[k]=list(set(bpy.data.objects)-a); return
        f(); bpy.context.view_layer.update(); [setattr(o,'matrix_world',M@o.matrix_world) for o in set(bpy.data.objects)-a]
    sys.modules['__main__'].grp=grp; g={}; exec(compile(t,'lifter','exec'),g)
    if 'cut' in g['COL']: [bpy.data.objects.remove(o) for o in list(g['COL']['cut'].objects)]
    bpy.context.view_layer.update(); got={o for l in P.values() for o in l}; ST=[o for o in P['leg'] if o.name.startswith('Strut') and 'hinge' not in o.name]; FT=[o for o in P['leg'] if o.name.startswith('Foot')]; SH=[o for o in P['leg'] if o.name.startswith('Strut hinge')]
    P['strut']=ST; P['foot']=FT; P['knee']=SH; P['leg']=[o for o in P['leg'] if o not in ST+FT+SH]
    P['doorR']=[bpy.data.objects['Bay door R']]; P['doorL']=[bpy.data.objects['Bay door L']]; got|=set(P['doorR']+P['doorL']); P['skin']=[o for o in bpy.data.objects if o.type=='MESH' and o not in got]
else:
    sys.argv=['x','--','open']; t=open('D:/KSP_Dev/blender/sats/build.py').read(); t=t[:t.index("if __name__=='__main__'")]; g={}; exec(compile(t,'sats','exec'),g); depth=[0]; ogrp=g['grp']; calls=[]; Tr,Rot,rod,box=g['Tr'],g['Rot'],g['rod'],g['box']; S,panel=g['S'],g['panel']
    def grp(M,f,*a,**k):
        depth[0]+=1; old=set(bpy.data.objects); f(*a,**k); depth[0]-=1; new=[o for o in bpy.data.objects if o not in old]
        if depth[0]: moved(new,M); return
        moved(new,Matrix.Identity(4)); calls.append((f.__name__,repr(a),M.copy(),new))
    def wing(s,y,z,w,l,n,nx=6,ny=8,yoke=.7,tilt=0,zs=None):
        INFO['wing'].append(dict(s=s,y=y,z=z,w=w,l=l,n=n,yoke=yoke,tilt=tilt)) if g['op'] else INFO['wing'][0 if s==INFO['wing'][0]['s'] else 1].update(zs=zs)
        if g['op'] and 'yoke' not in P:
            def mk(f): old=set(bpy.data.objects); f(); return [o for o in bpy.data.objects if o not in old]
            C=g['C']; P['yoke']=mk(lambda:(rod('Array drive',(0,-.02,0),(0,.13,0),.075,S,C,24),rod('Yoke',(0,.1,0),(0,.3,0),.028,S,C,12),[rod('Yoke',(0,.28,0),(q*w*.32,yoke,0),.022,S,C,12) for q in(1,-1)],rod('Yoke bar',(-w*.36,yoke,0),(w*.36,yoke,0),.02,S,C,12)))
            depth[0]+=1; P['panel']=mk(lambda:panel(w,l,nx,ny)); depth[0]-=1; P['hold']=mk(lambda:[rod('Hold down',(q*w*.36,0,l*h),(q*w*.36,.09+n*.062,l*h),.03,S,C,12) for q in(1,-1) for h in(.18,.82)])
    g['grp']=grp; g['wing']=wing; f=g[W.lower()]; g['C']=W; res={}
    for m in(True,False):
        g['op']=m; calls.clear(); old=set(bpy.data.objects); f(); res[m]=(list(calls),[o for o in bpy.data.objects if o not in old])
    A,B=res[True][0],res[False][0]; assert [c[0] for c in A]==[c[0] for c in B],([c[0] for c in A],[c[0] for c in B])
    inP={o for l in P.values() for o in l}; ing={o for c in A for o in c[3]}; loose=[o for o in res[True][1] if o not in inP and o not in ing]; P['arm']=[o for o in loose if o.name.split('.')[0] in('Dish arm','Strut','Mount')]; P['skin']=[o for o in loose if o not in P['arm']]; cnt={}
    def drop(l): [bpy.data.objects.remove(o) for o in l]
    for a,b in zip(A,B):
        k={'<lambda>':'lid','eyeb':'scope'}.get(a[0],a[0]); same=max(abs(x) for r in(a[2]-b[2]) for x in r)<1e-4; mov=not same or k in('umbrella',)
        if k=='helix': 
            INFO['inst'].setdefault(k,[]).append(M2(a[2])); P.setdefault(k,a[3]); P[k] is a[3] or drop(a[3])
        elif not mov: moved(a[3],a[2]); P['skin']+=a[3]
        elif k=='face': INFO['move'].setdefault(k,[]).append((M2(a[2]),M2(b[2]))); P.setdefault(k,a[3]); P[k] is a[3] or drop(a[3])
        else:
            n=k if k not in P else k+'2'; P[n]=a[3]; INFO['move'][n]=[(M2(a[2]),M2(b[2]))]
            if k=='umbrella': SHUT=b[3]
    keep={o for l in P.values() for o in l}|(set(SHUT) if W=='Relay' else set()); drop([o for o in list(bpy.data.objects) if o not in keep]); P={k:v for k,v in P.items() if v}
bpy.context.view_layer.update()
for l in P.values(): moved(l,Matrix.Identity(4))
if W=='Relay':      # the folded reflector has the same corners in the same order; only their places are kept
    import numpy as np; assert [len(o.data.vertices) for o in SHUT]==[len(o.data.vertices) for o in P['umbrella']]; k_=0
    for o in P['umbrella']:
        a=o.data.attributes.new('sid','INT','POINT'); [setattr(d,'value',k_+i) for i,d in enumerate(a.data)]; k_+=len(o.data.vertices)
    np.save(H+'/umbrella_shut.npy',np.array([v.co[:] for o in SHUT for v in o.data.vertices])); [bpy.data.objects.remove(o) for o in SHUT]
print('PIECES',W,{k:sum(len(o.data.polygons) for o in v) for k,v in P.items()},{k:len(v) for k,v in INFO['inst'].items()},{k:len(v) for k,v in INFO['move'].items()},len(INFO['wing']))
json.dump(INFO,open(f'{H}/{W}.json','w'))
import kit
PLAIN={m.name:m for m in bpy.data.materials}; [setattr(m,'name','plain '+n) for n,m in PLAIN.items()]; NAME={m:n for n,m in PLAIN.items()}     # the kit makes its own materials with these names
for k,l in P.items():
    for o in l:
        for i,s in enumerate(o.data.materials):
            if s in NAME: o.data.materials[i]=kit.mat(NAME[s])
    kit.OBJ[k]=l
for c in list(bpy.data.collections): [bpy.context.scene.collection.objects.link(o) for o in c.objects if o.name not in bpy.context.scene.collection.objects]
away={k:(14*(i),0,0) for i,k in enumerate(P)}; away['skin']=(0,0,0); sys.argv=argv
bpy.context.scene.render.threads_mode='FIXED'; bpy.context.scene.render.threads=3
kit.finish(W,(4096 if W=='Lifter' else 2048)//(8 if Q else 1),H,2 if Q else 16,.6 if W=='Lifter' else .3,.008 if W=='Lifter' else .004,None,.0012 if W=='Lifter' else .002,away,2)
