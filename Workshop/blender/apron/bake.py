"""Turns a grey apron model into groups (one KSP mesh each) and bakes the maps for painting. args: -- tug|fire|helo [quick]"""
import sys,os,re; A=sys.argv[sys.argv.index('--')+1:]; W=A[0]; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..')
s=open(f'{H}/{W}.py').read(); first,s=s.split('\n',1)
wrap='''
_w=wheel
def wheel(*a,**k):
    n0=set(bpy.data.objects); _w(*a,**k)
    for o in set(bpy.data.objects)-n0: o['w']=1
def kerbal(*a): pass
'''
s=s[:s.index("shoot('")]
def sub(a,b,n=1):
    global s; assert s.count(a)>=1,a; s=s.replace(a,b)
if W=='tug':
    sub('(.56,1.16,.98)','(.56,1.18,1.04)'); s='\n'.join(l for l in s.split('\n') if "an aeroplane's nose wheel" not in l)
    sub('for y in(1.72,-1.62): wheel(','for y in(): wheel(')
if W=='fire':
    sub('[(y-.66,.5),(y-.66,1.02),(y-.45,1.24),(y+.45,1.24),(y+.66,1.02),(y+.66,.5)]','[(y-.58,.5),(y-.58,.98),(y-.40,1.17),(y+.40,1.17),(y+.58,.98),(y+.58,.5)]'); sub('for y in(2.15,-1.25,-2.62): wheel(','for y in(): wheel(')
    sub('box((0,1.95,3.05),(.21,1.2,.21)','box((0,.05,3.05),(.21,5.0,.21)'); s+='\n[box((q*1.0,-3.97,.95),(.26,.05,.16),"mark",.01,name="rear") for q in(1,-1)]\n'
if W=='helo':
    sub('for k in range(7):','for k in range(1):'); sub('a=2*math.pi*k/7+.24','a=0'); s='\n'.join(l for l in s.split('\n') if not re.match(r'(stack\(|gun\(\(-|gun\(\(1\.05|for q in\(1,-1\): cyl\(\(q\*1\.22)',l)); s=re.sub(r'(?m)^gun\(\(1\.62.*$',"n0=set(bpy.data.objects); gun((0,0,0),0); [o.__setitem__('gun',1) for o in set(bpy.data.objects)-n0]",s)
if W=='helo': s+='\n[(box((q*1.20,-1.5,2.02),(.44,1.15,.06),"dark",.01),[cyl((q*1.36,yy,2.0),(q*1.02,yy,2.0),.02) for yy in(-1.9,-1.1)]) for q in(1,-1)]\n'
exec(first+wrap+s); bpy.context.view_layer.update()
def ctr(o): b=[o.matrix_world@V(c) for c in o.bound_box]; return sum(b,V())/8
def group(o,c,i,z):
    x,y,h=c
    if W=='tug':
        if i=='light' or i=='mark' and h>1.5: return 'LampF'
        if i=='mark' and y<-2.9: return 'LampR'
        if abs(x)<.62 and -2.3<y<-.9 and h<.75 and i in('mark','metal'): return 'ArmR' if x>0 else 'ArmL'
        return 'Body'
    if W=='fire':
        if o.name.startswith('rear'): return 'LampR'
        if i=='light' or i=='mark' and h>2.68 and h<2.76: return 'LampF'
        if y>4.2 and abs(x)<.2 and h>1.05: return 'monPitch'
        if y>4.2 and abs(x)<.2 and h>.9: return 'monYaw'
        if abs(x)<.4 and y>2.5 and h>2.9: return 'boomHead'
        if abs(x)<.4 and h>2.6 and not(abs(y-1)<.1 and h<2.8) and i!='x':
            if o.data.polygons and abs(x)<.4 and y<-2.9: return 'boomYaw'
            if h>2.8: return 'boomExt' if i in('metal','mark') and y>-.2 and abs(x)<.2 or i=='dark' and y>2 else 'boomPitch'
        return 'Body'
    if W=='helo':
        if o.get('gun'): return 'gunYaw' if i=='metal' and h<-.2 else 'gunPitch'
        if o.get('w'): return 'wheelT' if y>5 else 'wheelR' if x>0 else None
        if o.name.startswith('blade') or i=='dark' and h>6.3 and x>.8 and abs(y-1)<.3 and y>0: return 'blade'
        if abs(y-1)<.7 and abs(x)<.6 and h>5.6: return 'rotor'
        if y<-13.5 and i=='dark' and abs(h-7.45)<1.4: return 'tailRotor'
        if i=='metal' and h<1.1 and abs(y+1.75)<.1 and abs(x)>1.8: return 'legR' if x>0 else None
        if i=='metal' and abs(y-6.75)<.05 and h<1.1: return 'legT'
        if h<.6 and y<-4 and y>-7: return 'ramp'
        return 'Hull'
import kit; kit.IDS.clear(); kit.OBJ.clear(); bpy.ops.object.select_all(action='DESELECT')
for m in MATS.values(): kit.IDS.append(m.name); m['id']=len(kit.IDS)-1
for o in [o for o in bpy.data.objects if o.type=='MESH']:
    g=group(o,ctr(o),o.data.materials[0].name if len(o.data.materials)==1 else 'multi',0)
    if g is None: bpy.data.objects.remove(o); continue
    kit.OBJ.setdefault(g,[]).append(o)
for l in kit.OBJ.values():
    for o in l:
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.convert(target='MESH'); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
        bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=2e-4); bmesh.ops.dissolve_degenerate(bm,edges=bm.edges,dist=1e-5); op=[e for e in bm.edges if e.is_boundary]
        if op: bmesh.ops.holes_fill(bm,edges=op,sides=12); print('HOLES',o.name,len(op),'->',sum(e.is_boundary for e in bm.edges))
        bm.to_mesh(o.data); bm.free()
print({g:(len(l),sum(len(o.data.polygons) for o in l)) for g,l in kit.OBJ.items()},flush=True)
if 'dry' in A: sys.exit(0)
cfg=dict(tug=(2048,.5,.012,{}),fire=(2048,.7,.014,{}),helo=(4096,1.2,.02,{'gunYaw':(0,0,14),'gunPitch':(0,0,14)}))[W]
kit.finish(W,cfg[0],H,samples=12,ao=cfg[1],bevel=cfg[2],away=cfg[3],soft=2,island=.0015)
