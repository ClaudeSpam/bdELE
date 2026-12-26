"""Where every moving piece stands at every moment (Blender axes, z up). Used by the game export and by the preview, so they cannot disagree."""
import json,math; from mathutils import Matrix,Vector,Quaternion; H='D:/KSP_Dev/blender/space'
Tr=lambda *p:Matrix.Translation(p); Rot=lambda a,ax:Matrix.Rotation(math.radians(a),4,ax); I4=Matrix.Identity(4); M=lambda m:Matrix(m); sm=lambda x:max(0,min(1,x))**2*(3-2*max(0,min(1,x)))
R0,B0,B1=1.875,17.2,22.6; HIP=Vector((1.86,0,3.35)); KN=Vector((1.86,0,8.6)); FOOT=Vector((5.35,0,.22)); KEYS=[i/16 for i in range(17)]
def lifter():
    """fixed: [(piece, matrix)], movers: name -> (group, piece, [(t, matrix, scale)], pre) ; pre moves the piece into the node's own axes first"""
    inf=json.load(open(H+'/Lifter.json')); fix=[('skin',I4)]; mv={}
    fix+=[('rcs',M(m)) for m in inf['inst']['rcs']]
    d=(FOOT-HIP).normalized(); up=d.cross(Vector((0,1,0))); m0=HIP+(FOOT-HIP)*.86+up*.05; a0=math.degrees(math.atan2(d.z,d.x)); L0=(m0-KN).length
    aim=lambda v:Vector((0,1,0)).rotation_difference(v).to_matrix().to_4x4()
    for i,g in enumerate(inf['inst']['leg']):
        g=M(g); fix.append(('knee',g)); K=[];F=[];S=[]
        for t in KEYS:
            th=-(88.8-a0)*(1-sm(t)); R=Rot(th,'Y'); f=HIP+R@(FOOT-HIP); mm=HIP+R@(m0-HIP); K.append((t,g@Tr(*HIP)@R,(1,1,1))); F.append((t,g@Tr(*f)@Rot(-90*(1-sm(t)),'Y'),(1,1,1))); v=mm-KN; S.append((t,g@Tr(*KN)@aim(v),(1,max(.02,v.length/L0),1)))
        mv[f'Leg{i}']=('legs','leg',K,Tr(*-HIP)); mv[f'Foot{i}']=('legs','foot',F,Tr(*-FOOT)); mv[f'Strut{i}']=('legs','strut',S,aim(m0-KN).inverted()@Tr(*-KN))
    for i in range(4): mv[f'Fin{i}']=('fins','gridfin',[(t,Rot(90*i,'Z')@Tr(R0,0,15.15)@Rot(-90*(1-sm(t)),'Y'),(1,1,1)) for t in KEYS[::2]],I4)
    for n,p,s in(('DoorR','doorR',1),('DoorL','doorL',-1)): h=Vector((s*R0*math.cos(math.radians(68)),-R0*math.sin(math.radians(68)),0)); mv[n]=('doors',p,[(t,Tr(*h)@Rot(-s*112*sm(t),'Z'),(1,1,1)) for t in KEYS[::2]],Tr(*-h))
    return fix,mv,[M(m) for m in inf['inst']['engine']]
def sat(W):
    inf=json.load(open(f'{H}/{W}.json')); fix=[('skin',I4)]+[('helix',M(m)) for m in inf['inst'].get('helix',[])]; mv={}; g='unfold'
    for j,w in enumerate(inf['wing']):
        s=w['s']; hinge=lambda e,t:Tr(0,s*w['y'],w['z'])@(Rot(180,'Z') if s<0 else I4)@Rot(w['tilt']*s*t,'Y'); P=[[] for _ in range(w['n'])]; Y=[]; W0=[]; out=w['yoke']+.02
        for t in KEYS+[1.0001]:
            e=sm((t-.08)/.52); q=sm((t-.60)/.14); lift=sm(t/.25); W0.append((min(t,1),hinge(e,q),(1,1,1))); y=.06+(out-.06)*e; z=(w['zs']-w['z'])*(1-lift)*(1-e)
            p=Vector((0,y,z)); Y.append((min(t,1),I4,(1,max(.03,y/out),1)))
            for i in range(w['n']): f=90*(1-e)*(1 if i%2==0 else -1); P[i].append((min(t,1),Tr(0,p.y+i*.062*(1-e),p.z)@Rot(f,'X'),(1,1,1))); p=p+(Rot(f,'X')@Vector((0,w['l']+.035*e,0)))
        mv[f'Wing{j}']=(g,None,W0[:-1],I4); mv[f'Yoke{j}']=(g,'yoke',Y[:-1],I4,f'Wing{j}')
        for i in range(w['n']): mv[f'Panel{j}{i}']=(g,'panel',P[i][:-1],I4,f'Wing{j}')
        fix_=Tr(0,s*w['y'],w['zs'])@(Rot(180,'Z') if s<0 else I4); mv[f'Hold{j}']=(g,'hold',[(0,fix_,(1,1,1)),(.06,fix_,(1,.12,1)),(1,fix_,(1,.12,1))],I4)
    for k,l in inf['move'].items():
        if k=='face':       # the radar face: a stack on the front that turns level, slides out to both sides and closes up
            c=Tr(0,-.775,0); n=0
            for a in(0,3,1,4,2,5):
                o=M(l[a][0]); ctr=o@Vector((0,.775,0)); R=o.to_3x3().to_4x4(); st=Rot(90 if a<3 else -90,'X')@R; x=.80+.115*n; mv[f'Face{a}']=(g,'face',[(0,Tr(x,0,1.525)@st,(1,1,1)),(.12,Tr(x,0,1.75)@st,(1,1,1)),(.30,Tr(x,0,1.75)@R,(1,1,1)),(.80,Tr(x,ctr.y,1.75)@R,(1,1,1)),(.96,Tr(*ctr)@R,(1,1,1)),(1,Tr(*ctr)@R,(1,1,1))],c); n+=1
        elif k=='umbrella': mv['Umbrella']=(g,'umbrella',[(0,M(l[0][0]),(1,1,1)),(1,M(l[0][0]),(1,1,1))],I4)
        else:
            a,b=M(l[0][0]),M(l[0][1]); t0,t1=(.30,.75) if k!='scope' else(.55,.95); K=[]
            if k=='lid':    # hinged at the rim
                h=Vector((-.73,0,3.98)); K=[(t,Tr(*h)@Rot(-118*sm(t),'Y')@Tr(*-h)@b,(1,1,1)) for t in KEYS]
            else:
                qa,qb=a.to_quaternion(),b.to_quaternion(); pa,pb=a.translation,b.translation
                for t in KEYS: e=sm((t-t0)/(t1-t0)); K.append((t,Tr(*pb.lerp(pa,e))@qb.slerp(qa,e).to_matrix().to_4x4(),(1,1,1)))
            mv[k.capitalize()]=(g,k,K,I4)
    if W in('Eye','Radar','Relay','Watch'):
        at=(0,0,1.2) if W=='Relay' else(.62,0,1.75) if W=='Radar' else(.74,0,.6) if W=='Eye' else(-.7,0,1.15); mv['Arm']=(g,'arm',[(0,Tr(*at),(.03,.03,.03) if W!='Relay' else(.6,1,1)),(.35,Tr(*at),(.03,.03,.03) if W!='Relay' else(.6,1,1)),(.8,Tr(*at),(1,1,1)),(1,Tr(*at),(1,1,1))],Tr(*[-x for x in at]))
    return fix,mv
