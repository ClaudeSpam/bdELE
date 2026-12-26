"""Rough loading-crew animation. blender -b -P anim.py -- build | frames a b step"""
import sys,bpy,math,os
B='D:/KSP_Dev/blender'; sys.path[:0]=[B+'/uniforms',B+'/fighter']
import numpy as np, json
from mathutils import Vector as V, Matrix as M, Quaternion
from load import load,texmat,flat,H as UH
FPS=20; END=20*FPS; X0,S=6.6,-.4; TY=S-.42; WX=1.9; GP=1.28
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; col=sc.collection
def paint(d,tx):
    m=bpy.data.materials.new(tx); m.use_nodes=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
    t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(f'{B}/{d}/{tx}.png'); t.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(t.outputs[0],b.inputs['Base Color'])
    n=nt.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(f'{B}/{d}/{tx}_NRM.png'); n.image.colorspace_settings.name='Non-Color'; k=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0],k.inputs['Color']); nt.links.new(k.outputs[0],b.inputs['Normal']); b.inputs['Roughness'].default_value=.55; return m
def lib(f):
    with bpy.data.libraries.load(f'{B}/{f}.blend') as(s,d): d.objects=list(s.objects)
    r={}
    for o in d.objects:
        if o and o.type=='MESH': col.objects.link(o); o.location=(0,0,0); r[o.name.split('.')[0]]=o
    return r
def empty(n,p=None): e=bpy.data.objects.new(n,None); col.objects.link(e); e.parent=p; return e
def key(o,f,loc=None,rot=None):
    if loc is not None: o.location=loc; o.keyframe_insert('location',frame=f)
    if rot is not None: o.rotation_euler=rot; o.keyframe_insert('rotation_euler',frame=f)
def prim(kind,mat,par=None,loc=(0,0,0),rot=(0,0,0),**k):
    getattr(bpy.ops.mesh,f'primitive_{kind}_add')(location=loc,rotation=rot,**k); o=bpy.context.object; o.data.materials.append(mat); o.parent=par; return o
def box(mat,size,loc,par=None): o=prim('cube',mat,par,loc,size=1); o.scale=size; return o
sm=lambda u:(lambda u:u*u*(3-2*u))(min(1,max(0,u)))
def track(keys,t):
    """eased path through (time,value...) keys"""
    if t<=keys[0][0]: return np.array(keys[0][1],float)
    for (a,p),(b,q) in zip(keys,keys[1:]):
        if t<=b: return np.array(p,float)+(np.array(q,float)-np.array(p,float))*sm((t-a)/(b-a))
    return np.array(keys[-1][1],float)
# ---- plane
P=lib('fighter/fighter_p'); pm=paint('fighter','Prev_light'); plane=empty('Kestrel'); plane.location=(0,0,GP)
from shape import belly
for n,o in list(P.items()):
    o.data.materials.clear(); o.data.materials.append(pm); o.parent=plane
    if n in('Wing','Slat','Flap','Aileron','Stab','Fin','Rudder'): q=o.copy(); q.scale=(-1,1,1); col.objects.link(q)
for g,x,q in(('MRDoor',1.03,1),('MLDoor',-1.03,-1),('NDoorR',.18,1),('NDoorL',-.18,-1)):
    p=V((x,0,belly(x,-1 if g[0]=='M' else 2.8))); P[g].matrix_basis=M.Translation(p)@M.Rotation(math.radians(q*95),4,'Y')@M.Translation(-p)
grey,white,yel,blk,org,red=[flat(c) for c in((.16,.17,.18),(.75,.76,.76),(.8,.5,.05),(.02,.02,.02),(.85,.25,.03),(.7,.05,.03))]
box(grey,(.10,1.5,.16),(WX,S,1.11))
# ---- truck
L=lib('loaders/lift'); lm=paint('loaders','Lift'); truck=empty('Truck')
for o in L.values(): o.data.materials.clear(); o.data.materials.append(lm)
for n in('Cab','LampF','LampR'): L[n].parent=truck
import bmesh
def door():   # cut the left cab door loose and hang it on its front edge
    c=L['Cab']; d=c.copy(); d.data=c.data.copy(); d.name='Door'; col.objects.link(d)
    def inside(f): return all(v.co.x<-.74 and .88<v.co.y<2.36 and .93<v.co.z<1.83 for v in f.verts)
    for o,keep in((c,False),(d,True)):
        b=bmesh.new(); b.from_mesh(o.data); bmesh.ops.delete(b,geom=[f for f in b.faces if inside(f)!=keep],context='FACES'); b.to_mesh(o.data); b.free()
    h=empty('Hinge',truck); h.location=(-.98,2.1,0); d.parent=h; d.location=(.98,-2.1,0); return h
hinge=door(); box(blk,(.04,1.1,.80),(-.66,1.50,1.33),truck)
wheels=[]
for y in(1.45,-1.70):
    for s in(-1,1): w=empty('w',truck); w.location=(s*.86,y,.42); prim('cylinder',blk,w,rot=(0,math.pi/2,0),radius=.42,depth=.30,vertices=40); prim('cylinder',grey,w,rot=(0,math.pi/2,0),radius=.22,depth=.32,vertices=8); wheels.append(w)
PV=V((0,.42,1.30)); yaw=empty('ArmYaw',truck); yaw.location=PV; pit=empty('ArmPitch',yaw); e1=empty('Ext1',pit); e2=empty('Ext2',pit); L['turn'].parent=yaw; L['boom'].parent=pit; L['ext1'].parent=e1; L['ext2'].parent=e2
for n in('turn','boom','ext1','ext2'): L[n].location=-PV
head=empty('Cradle',truck); L['head'].parent=head
def missile(name,par=None):
    e=empty(name,par); c=lambda r,d,y,m,**k: prim('cylinder',m,e,(0,y,0),(math.pi/2,0,0),radius=r,depth=d,vertices=28)
    c(.09,2.5,-.15,white); prim('cone',grey,e,(0,1.35,0),(-math.pi/2,0,0),radius1=.09,radius2=.012,depth=.5,vertices=28); c(.091,.05,.95,yel); c(.091,.05,.2,org); c(.07,.03,-1.41,blk)
    for y,s in((.05,.20),(-1.22,.17)):
        for a in(45,135,225,315):
            o=prim('cube',grey,e,size=1); o.scale=(s,.24,.012); r=math.radians(a); o.location=(math.cos(r)*(.08+s/2),y,math.sin(r)*(.08+s/2)); o.rotation_euler=(0,-r,0)
    return e
RY=-1.45
for x,z in((-.62,1.24),(.62,1.24),(.62,1.71),(.62,2.18)): missile('Rack missile',truck).location=(x,RY,z+.11)
mis=missile('Missile')
TR=lambda t:V((X0,TY-9*(1-sm(t/2.2)) if t<2.2 else TY,0))
STN=S+.0; pick=(X0-.62,TY+RY,2.29); CA=.29
MK=[(7.0,pick),(8.0,(pick[0],pick[1],2.75)),(9.8,(4.75,STN,2.5)),(11.2,(4.55,STN,.95)),(12.0,(3.6,STN,.60)),(14.0,(WX,STN,.60)),(14.9,(WX,STN,.60)),(16.6,(WX,STN,.93)),(99,(WX,STN,.93))]
off=lambda x,y,z:(X0+x,TY+y,z)
HK=[(5.0,off(0,-1.48,1.30)),(5.9,off(0,-1.52,1.86)),(7.0,(pick[0],pick[1],pick[2]-CA))]
HK2=[(17.2,(WX,STN,.93-CA)),(18.0,(WX,STN,.35)),(20.0,(4.4,STN,1.0))]
mpos=lambda t:V(track(MK,t))
hpos=lambda t:V(track(HK,t)) if t<7 else (V(track(HK2,t)) if t>17.2 else mpos(t)-V((0,0,CA)))
# ---- crew
crewM=flat((.03,.03,.03),.3); eyeW=flat((.85,.85,.85),.3); D=UH+'/dump/tex_'; tm={}
def tex(f): tm.setdefault(f,None); tm[f]=tm[f] or texmat(f); return tm[f]
GRP={'pelvis':('spA01',),'torso':('spB','spc','spD','shld','helmet','neck')}
def bone(b):
    for s in 'lr':
        if b.startswith(f'bn_{s}_'):
            k=b[5:]
            if k.startswith('hip'): return 'thigh_'+s
            if k.startswith('knee'): return 'shin_'+s
            if k.startswith(('foot','ball')): return 'foot_'+s
            if k.startswith('arm'): return 'arm_'+s
            if k.startswith(('elbow','wrist','thumb','mid')): return 'fore_'+s
    return 'pelvis' if 'spA' in b else 'torso'
class Kerbal:
    def __init__(k,name,src,vest):
        d,o=load(src); k.J={}
        for n in d['nodes']:
            b=n['p'].split('/')[-1]; m=n['m']
            if 'jetpack' not in n['p']: k.J.setdefault(b,V((m[3],m[11],m[7])))
        a=bpy.data.armatures.new(name); k.o=bpy.data.objects.new(name,a); col.objects.link(k.o); bpy.context.view_layer.objects.active=k.o; bpy.ops.object.mode_set(mode='EDIT'); J=k.J
        pts={'pelvis':'bn_spA01','torso':'bn_spB01','head':'bn_neck01'}; [pts.update({f'thigh_{s}':f'bn_{s}_hip01',f'shin_{s}':f'bn_{s}_knee_a01',f'foot_{s}':f'bn_{s}_foot01',f'arm_{s}':f'bn_{s}_arm01 1',f'fore_{s}':f'bn_{s}_elbow_a01'}) for s in 'lr']; k.b=list(pts)
        for b,j in pts.items(): e=a.edit_bones.new(b); e.head=J[j]; e.tail=J[j]+V((0,0,.05))
        bpy.ops.object.mode_set(mode='OBJECT')
        ms={m['p']:m for m in d['meshes']}
        def bind(ob,b): ob.parent=k.o; ob.modifiers.new('a','ARMATURE').object=k.o; g=ob.vertex_groups.new(name=b); g.add(range(len(ob.data.vertices)),1,'REPLACE')
        for p,ob in o.items():
            q=p.lower()
            if any(x in q for x in('jetpack','chute','cargo','backpack','storage','visor','flare','/helmet')) or 'pcube1' in q: bpy.data.objects.remove(ob); continue
            t=ob['tex'] or ''; s=f'{UH}/crewSuit.png' if 'slimSuit' in t else f'{D}{t}.png'; ob.data.materials.append(tex(s) if t and os.path.exists(s) else (crewM if 'pupil' in q else eyeW)); m=ms[p]
            if 'body' in q.split('/')[-1]:
                ob.parent=k.o; ob.modifiers.new('a','ARMATURE').object=k.o; g={b:ob.vertex_groups.new(name=b) for b in k.b}; st=lambda v,c,h:sm((v-c)/(2*h)+.5)
                sx,ex=abs(J['bn_l_arm01 1'].x),abs(J['bn_l_elbow_a01'].x)
                for i,v in enumerate(ob.data.vertices):
                    x,z=abs(v.co.x),v.co.z; sd='l' if v.co.x<0 else 'r'; W={}
                    if z>-.02:
                        A=st(x,sx+.004,.016); F=st(x,ex,.02); W={'torso':1-A,'arm_'+sd:A*(1-F),'fore_'+sd:A*F}
                    else:
                        lo=st(-z,.075,.02); kn=st(-z,.126,.016); an=st(-z,.198,.012); up=st(z,-.035,.02); W={'torso':(1-lo)*up,'pelvis':(1-lo)*(1-up),'thigh_'+sd:lo*(1-kn),'shin_'+sd:lo*kn*(1-an),'foot_'+sd:lo*kn*an}
                    for b,w in W.items(): w>.001 and g[b].add([i],w,'REPLACE')
            else: bind(ob,'head')
        for n,g in lib('uniforms/crew').items():
            g.data.materials.clear(); g.data.materials.append(tex(f'{UH}/crewGear.png')); bind(g,'torso' if n=='Vest' else 'head')
        for b in k.o.pose.bones: b.rotation_mode='QUATERNION'
    def pose(k,f,pos,yaw,hands,feet,lean=0,look=0,drop=0):
        """pos: ground point; hands: world targets or None; feet: (forward,up) for l and r"""
        J=k.J; base=M.Translation(V(pos)+V((0,0,.285-drop)))@M.Rotation(yaw,4,'Z'); inv=base.inverted(); sp=J['bn_spB01']; T=lambda v:M.Translation(v)
        tor=T(sp)@M.Rotation(-lean,4,'X')@T(-sp); nk=J['bn_neck01']; W={'pelvis':M.Identity(4),'torso':tor,'head':tor@T(nk)@M.Rotation(look,4,'X')@T(-nk)}
        def limb(a,b,c,A,C,pole):   # two-bone reach
            l1,l2=(b-a).length,(c-b).length; d=C-A; n=min(max(d.length,abs(l1-l2)+.01),(l1+l2)*.995); u=d.normalized(); x=(l1*l1-l2*l2+n*n)/(2*n); h=math.sqrt(max(0,l1*l1-x*x)); p=pole-u*pole.dot(u); p.normalize(); E=A+u*x+p*h; C2=A+u*n
            r=lambda v,w:v.rotation_difference(w).to_matrix().to_4x4(); return T(A)@r(b-a,E-A)@T(-a),T(E)@r(c-b,C2-E)@T(-b)
        for i,s in enumerate('lr'):
            sg=-1 if s=='l' else 1; a,b,c=J[f'bn_{s}_arm01 1'],J[f'bn_{s}_elbow_a01'],J[f'bn_{s}_mid_a01']; t=hands[i] if hands else None
            C=inv@V(t) if t is not None else V((sg*.17,.05+.05*(feet[i][0]*-6),-.13)); W['arm_'+s],W['fore_'+s]=limb(a,b,c,tor@a,C,V((sg*.6,-.5,-.6)))
            a,b,c=J[f'bn_{s}_hip01'],J[f'bn_{s}_knee_a01'],J[f'bn_{s}_foot01']; C=c+V((0,feet[i][0],feet[i][1]+drop)); W['thigh_'+s],W['shin_'+s]=limb(a,b,c,a,C,V((0,1,0))); W['foot_'+s]=T(C-c)
        k.o.matrix_basis=base; k.o.rotation_mode='XYZ'; k.o.keyframe_insert('location',frame=f); 
        e=k.o.rotation_euler; e.z=yaw; k.o.keyframe_insert('rotation_euler',frame=f)
        for n,Dm in W.items(): b=k.o.pose.bones[n]; R=b.bone.matrix_local; b.matrix_basis=R.inverted()@Dm@R; b.keyframe_insert('location',frame=f); b.keyframe_insert('rotation_quaternion',frame=f)
crew=[Kerbal('Nose crew','kerbalEVASlimSuit',0),Kerbal('Tail crew','kerbalEVASlimSuitFemale',0),Kerbal('Crane operator','kerbalEVASlimSuit',0)]
stools=[]
for i in range(2):
    e=empty('Stool'); box(yel,(.44,.30,.03),(0,0,.235),e); [box(blk,(.03,.26,.22),(x,0,.11),e) for x in(-.18,.18)]; stools.append(e)
rem=empty('Remote'); box(yel,(.16,.09,.05),(0,0,0),rem); box(blk,(.03,.03,.05),(-.04,0,.04),rem); box(red,(.03,.03,.03),(.04,0,.03),rem)
NOSE,TAIL=STN+1.60+.19,STN-1.42-.21      # where the two stand, off each end
OP=(4.75,STN+2.5)
SILL=(X0-.75,TY+1.55); OUT=(X0-1.55,TY+1.55)
# ground path of each kerbal: time, x, y, height
def path(i,t0,spot):
    y=NOSE if i==0 else TAIL
    return [(t0,(*SILL,.95)),(t0+.35,(X0-1.2,SILL[1],1.12)),(t0+.75,(*OUT,0))]+([(t0+1.0,(*OUT,0)),(t0+2.5,(4.4,(spot[1]+OUT[1])/2 if i else y+.2,0)),(t0+4.3,(*spot,0))])
W=[path(0,2.7,(WX+.02,NOSE)),path(1,3.6,(WX+.02,TAIL)),path(2,4.5,OP)]
W[1][4]=(6.0,(4.45,TAIL+.3,0)); W[1][5]=(7.9,(WX,TAIL,0)); W[2]=W[2][:4]+[(6.3,(*OP,0))]
for i,y in((0,NOSE),(1,TAIL)): W[i]+=[(9.2,(WX,y,0)),(11.0,(3.6,y,0)),(12.0,(3.6,y,0)),(13.7,(2.28,y,0)),(14.0,(2.28,y,0)),(14.25,(2.08,y,.38)),(14.5,(WX,y,.25)),(17.6,(WX,y,.25)),(17.85,(WX+.25,y,.42)),(18.1,(WX+.5,y,0)),(99,(WX+.5,y,0))]
W[2]+=[(99,(*OP,0))]
SET=[W[0][5][0],W[1][5][0]]
def lin(keys,t):
    for (a,p),(b,q) in zip(keys,keys[1:]):
        if t<=b: u=max(0,(t-a)/(b-a)); return np.array(p,float)+(np.array(q,float)-np.array(p,float))*(sm(u) if (b-a)>.5 else u)
    return np.array(keys[-1][1],float)
def ang(a,b,k): d=(b-a+math.pi)%(2*math.pi)-math.pi; return a+d*k
def build():
    yaws=[math.pi/2]*3; ph=[0.]*3; last=[None]*3
    for f in range(0,END+1):
        t=f/FPS; key(truck,f,TR(t)); d=(TR(t).y-TY)/.42; [key(w,f,rot=(-d,0,0)) for w in wheels]; key(hinge,f,rot=(0,0,math.radians(-78)*sm((t-2.2)/.45)*(1-sm((t-6.2)/.6))))
        hp=(hpos(t) if t>=2.2 else hpos(0)+TR(t)-V((X0,TY,0))); r=hp-(truck.location+PV); L_=r.length; key(yaw,f,rot=(0,0,math.atan2(-r.x,r.y))); key(pit,f,rot=(math.asin(r.z/L_),0,0)); key(e1,f,(0,(L_-1.9)/2,0)); key(e2,f,(0,L_-1.9,0)); key(head,f,hp-truck.location)
        mp=mpos(t) if t>=2.2 else V(pick)+TR(t)-V((X0,TY,0)); key(mis,f,mp)
        for i,k in enumerate(crew):
            p=V(lin(W[i],t)); t0=W[i][0][0]; vis=t>=t0-.02
            if t<t0: p=V((*SILL,.95))+TR(t)-V((X0,TY,0))
            v=(p-last[i]) if last[i] is not None else V((0,0,0)); last[i]=p.copy(); sp=v.xy.length*FPS; ground=p.z<.02 or abs(p.z-.25)<.01
            at=math.atan2(mp.y-p.y,mp.x-p.x)-math.pi/2; work=(i<2 and t>9.2) or (i==2 and t>6.3)
            if i<2 and t>9.2: want=math.pi if i==0 else 0.
            elif work: want=at
            elif sp>.15: want=math.atan2(v.y,v.x)-math.pi/2
            else: want=yaws[i]
            if 18.2<t and i<2: want=(math.atan2(OP[1]-p.y,OP[0]-p.x)-math.pi/2)
            yaws[i]=ang(yaws[i],want,.28); y=yaws[i]; fw=V((-math.sin(y),math.cos(y),0)); rt=V((math.cos(y),math.sin(y),0)); up=V((0,0,1))
            ph[i]+=sp/FPS/.36*math.pi*2 if ground else 0; amp=min(1,sp/1.1) if ground else 0; feet=[]
            for q in(0,math.pi): c=ph[i]+q; feet.append((math.cos(c)*.075*amp,max(0,-math.sin(c))*.055*amp))
            bob=abs(math.sin(ph[i]))*.018*amp; drop=0; lean=.12*amp; look=0; hands=None
            if not ground: feet=[(.05,.05),(-.03,.02)]; hands=[p+up*.5-rt*.33+fw*.05,p+up*.5+rt*.33+fw*.05]
            c0=p+up*.30+fw*.20
            if i<2 and t<SET[i]+.35:      # carrying the stool, then putting it down
                u=sm((t-SET[i]+.35)/.5); s0=p+up*.17+fw*.25; pos=s0.lerp(V((WX,(NOSE if i==0 else TAIL),0)),u) if t>SET[i]-.35 else s0; key(stools[i],f,pos,(0,0,y*(1-u) if u<1 else 0)); hands=[pos+up*.2-rt*.19,pos+up*.2+rt*.19]; lean+=.35*math.sin(u*math.pi)
            elif i<2 and 11.0<t<17.2:      # hands on the missile end
                u=sm((t-11)/.7)*(1-sm((t-16.8)/.4)); en=mp+V((0,1.5 if i==0 else -1.30,-.02)); hh=[en-rt*.085,en+rt*.085]; rest=[p+up*.15-rt*.17,p+up*.15+rt*.17]; hands=[a.lerp(b,u) for a,b in zip(rest,hh)]; look=.25*u*(1 if t>14.5 else 0)
            elif i<2 and 9.2<t<=11.0: look=.35; hands=[p+up*.15-rt*.17,p+up*(.62+.04*math.sin(t*9))+rt*(.20+.08*math.sin(t*9))+fw*.06] if i==0 else None
            if i==2 and t>5.0:
                c=p+up*.27+fw*.16; key(rem,f,c,(0,0,y)); hands=[c-rt*.09,c+rt*.09]; look=.25 if 7<t<11 else 0
                if t>17.4: hands[1]=c.lerp(p+up*.60+rt*.32+fw*.05,sm((t-17.4)/.35))
            if i<2 and t>18.4:              # job done
                h=abs(math.sin((t-18.4)*6+i))*.10; p=p+up*h; hands=[p+up*.62-rt*.32,p+up*.62+rt*.32]; feet=[(0,0),(0,0)]
            k.pose(f,p+up*bob,y,hands,feet,lean,look,drop)
            for o in k.o.children: 
                if f==0 or (vis and not k.__dict__.get('on')): o.hide_render=o.hide_viewport=not vis; o.keyframe_insert('hide_render',frame=f); o.keyframe_insert('hide_viewport',frame=f)
            k.on=vis
        for st,i in((stools[0],0),(stools[1],1)): st.scale=[1e-3]*3 if t<W[i][0][0]+.3 else (1,1,1); (f<100) and st.keyframe_insert('scale',frame=f)
        rem.scale=[1e-3]*3 if t<5.05 else (1,1,1); (f<110) and rem.keyframe_insert('scale',frame=f)
build()
# ---- light, ground, shots
wd=bpy.data.worlds.new('w'); sc.world=wd; wd.use_nodes=True; bg=next(n for n in wd.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.45,.58,.75,1); bg.inputs[1].default_value=.75
l=bpy.data.lights.new('sun','SUN'); l.energy=3.4; l.angle=.03; o=bpy.data.objects.new('sun',l); o.rotation_euler=(math.radians(48),math.radians(18),math.radians(35)); col.objects.link(o)
prim('plane',flat((.20,.205,.21),.9),size=160); [box(yel,(.12,40,.004),(x,0,.002)) for x in(-6.5,8.6)]
for y in range(-24,25,6): box(flat((.12,.125,.13),.9),(160,.04,.003),(0,y,.0015))
sc.render.engine='BLENDER_EEVEE'; sc.eevee.taa_render_samples=8; sc.view_settings.view_transform='Standard'; sc.render.resolution_x,sc.render.resolution_y=960,540; sc.render.fps=FPS; sc.frame_start=0; sc.frame_end=END
SH=[(0,2.3,(2.2,-9.5,3.0),(5.0,-1.0,.9),32),(2.3,5.6,(4.15,-3.3,1.35),(5.05,.8,.80),30),(5.6,9.6,(1.6,-6.8,3.6),(5.2,-1.0,1.4),34),(9.6,12.2,(6.2,5.6,1.7),(3.6,-.5,.8),34),(12.2,17.3,(3.9,3.7,1.0),(2.3,-.3,.68),34),(17.3,20.1,(7.2,6.6,2.6),(2.6,-.4,.7),36)]
for a,b,p,q,ln in SH:
    c=bpy.data.objects.new(f'cam {a}',bpy.data.cameras.new('c')); col.objects.link(c); c.location=p; c.data.lens=ln; c.rotation_euler=(V(q)-V(p)).to_track_quat('-Z','Y').to_euler(); mk=sc.timeline_markers.new(f'{a}',frame=round(a*FPS)); mk.camera=c
    if a==0: sc.camera=c
bpy.context.preferences.filepaths.save_version=0; bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=B+'/loadcrew/loadcrew.blend'); print('SAVED')
