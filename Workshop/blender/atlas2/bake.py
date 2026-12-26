"""Atlas 2: turns the approved grey model (build.py) into groups, one KSP mesh each, and bakes the maps for painting. args: -- [dry]"""
import sys,os,re; A=sys.argv[sys.argv.index('--')+1:]; HH=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HH+'/..')
s=open(HH+'/build.py',encoding='utf-8').read(); s=s[:s.index('# ---- fine panel joints')]
def sub(a,b,n=1):
    global s; assert s.count(a)==n,(a,s.count(a)); s=s.replace(a,b)
FIX='''
import re as _re
src=src.replace('for k in range(7):','for k in range(1):').replace('a=2*math.pi*k/7+.24','a=0'); src='\\n'.join(l for l in src.split('\\n') if not _re.match(r'gun\\(\\(1\\.62',l))+"\\nn0=set(bpy.data.objects); gun((0,0,0),0); [o.__setitem__('gun',1) for o in set(bpy.data.objects)-n0]\\n"
_w=wheel
def wheel(*a,**k):
    n0=set(bpy.data.objects); _w(*a,**k)
    for o in set(bpy.data.objects)-n0: o['w']=1
_b=box
def box(c,s,id='body',bev=.02,rot=None,name='box'): return _b(c,s,id,0 if bev<=.011 or min(s)<.045 else bev,rot,name)      # a chamfer under a centimetre is not seen in the game
'''
sub("exec(base); COL.update","exec(base); exec(FIX); COL.update"); sub('for k in range(7):','for k in range(1):'); sub('a=2*math.pi*k/7+.24','a=0'); sub('    at(M,one)',"    n0=set(bpy.data.objects); at(M,one); [o.__setitem__('blade',1) for o in set(bpy.data.objects)-n0]")
sub("for y,z in((-6.2,.42),(4.9,.5))","for y,z in((4.9,.5),)")      # the second aerial stood in the ramp opening, in the way of the pallets
s+='\n[(box((q*1.20,-1.5,2.02),(.44,1.15,.06),"dark",.01),[cyl((q*1.36,yy,2.0),(q*1.02,yy,2.0),.02) for yy in(-1.9,-1.1)]) for q in(1,-1)]\n'      # gun sills
g_=globals(); exec(compile(s,'build','exec'),g_); bpy.context.view_layer.update()
def ctr(o): b=[o.matrix_world@V(c) for c in o.bound_box]; return sum(b,V())/8
T0=V((-.42,-14.0,7.45))
def group(o,c,i):
    x,y,h=c
    if o.get('gun'): return 'gunYaw' if i=='metal' and h<-.2 else 'gunPitch'
    if o.get('w'): return 'wheelT' if y>5 else 'wheelR' if x>0 else None
    if o.name=='glass': return 'Glass'
    if o.get('blade') or o.name.startswith('blade') or i=='dark' and h>6.3 and x>.8 and abs(y-1)<.3: return 'blade'
    if abs(y-1)<.7 and abs(x)<.6 and h>5.53: return 'rotor'
    if y<-13.5 and i in('dark','steel','metal') and (c-T0).length<1.5: return 'tailRotor'
    if i in('metal','steel','dark') and h<1.1 and -1.9<y<-1.3 and 1.8<abs(x)<2.45: return 'legR' if x>0 else None
    if i in('metal','steel') and 6.7<y<7.4 and h<1.12 and abs(x)<.1: return 'legT'
    if h<.6 and -7<y<-4 or i=='steel' and abs(y+4.88)<.1 and h<.9: return 'ramp'
    if i=='light' and y>8.7 or i in('red','green') and (abs(x)>2.5 or y<-13 or h<.7) or i=='light' and y<-11: return 'LampF'
    if o.name!='hull' and abs(x)<1.41 and -4<y<9 and .8<h<4.06 and i!='glass' and not(y>7.9 and abs(x)<.5 and h>2.2): return 'Cabin'
    return 'Hull'
import kit; kit.IDS.clear(); kit.OBJ.clear(); bpy.ops.object.select_all(action='DESELECT')
for m in MATS.values(): kit.IDS.append(m.name); m['id']=len(kit.IDS)-1
for o in [o for o in bpy.data.objects if o.type=='MESH']:
    g=group(o,ctr(o),o.data.materials[0].name if len(o.data.materials)==1 else 'multi')
    if g is None: bpy.data.objects.remove(o); continue
    kit.OBJ.setdefault(g,[]).append(o)
for l in kit.OBJ.values():
    for o in l:
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.convert(target='MESH'); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
        bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=2e-4); bmesh.ops.dissolve_degenerate(bm,edges=bm.edges,dist=1e-5); op=[e for e in bm.edges if e.is_boundary]
        if op: bmesh.ops.holes_fill(bm,edges=op,sides=12); print('HOLES',o.name,len(op),'->',sum(e.is_boundary for e in bm.edges))
        bm.to_mesh(o.data); bm.free()
for g,l in kit.OBJ.items():
    P=[o.matrix_world@v.co for o in l for v in o.data.vertices]; print('GROUP',g,len(l),'objects',sum(len(p.vertices)-2 for o in l for p in o.data.polygons),'triangles',[tuple(round(f(p[k] for p in P),2) for k in range(3)) for f in(min,max)],flush=True)
print('IDS',kit.IDS,flush=True)
if 'dry' in A: sys.exit(0)
kit.finish('atlas',4096,HH,samples=10,ao=1.0,bevel=.02,away={'gunYaw':(0,0,14),'gunPitch':(0,0,14)},soft=2,island=.0012,scale={'Cabin':.62,'wheelR':.7,'wheelT':.7})
