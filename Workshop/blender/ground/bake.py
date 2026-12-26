"""Groups the model into moving pieces and bakes the paint maps. args: -- name bake [dry]"""
import sys,os; A=sys.argv[sys.argv.index('--')+1:]; W=A[0]; H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H+'/..'); exec(open(f'{H}/{W}.py').read())
A=sys.argv[sys.argv.index('--')+1:]; W=A[0]
import kit,json; kit.IDS.clear(); kit.OBJ.clear(); at('Hull')
used=[]
for o in bpy.data.objects:
    if o.type=='MESH':
        for m in o.data.materials:
            if m not in used: used.append(m)
for m in used: kit.IDS.append(m.name); m['id']=len(kit.IDS)-1
bpy.context.view_layer.update(); bpy.ops.object.select_all(action='DESELECT')
for o in [o for o in sc.collection.all_objects if o.type=='MESH']: kit.OBJ.setdefault(o.get('g','Hull'),[]).append(o)
for l in kit.OBJ.values():
    for o in l:
        if o.data.users>1: o.data=o.data.copy()
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.convert(target='MESH'); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
        if o.name in('Cab','LampF','LampR','wheel'): continue
        bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=2e-4); bmesh.ops.dissolve_degenerate(bm,edges=bm.edges,dist=1e-5); op=[e for e in bm.edges if e.is_boundary]
        if op: bmesh.ops.holes_fill(bm,edges=op,sides=12)
        bm.to_mesh(o.data); bm.free()
json.dump(dict(mg=MGS,noses=globals().get('NS',[])),open(f'{H}/{W}_at.json','w')); print('GROUPS',W,{g:(len(l),sum(len(o.data.polygons) for o in l)) for g,l in kit.OBJ.items()},flush=True)
if 'dry' in A: sys.exit(0)
far=['link','road','idler','sprocket','rwsYaw','rwsPitch','ram','rod','rocket']; aw={g:(12+3*i,0,0) for i,g in enumerate(far)}
G=list(kit.OBJ); S=W=='squadgear'
if S: aw={g:(3+1.5*i,0,0) for i,g in enumerate(G)}
kit.finish(W,1024 if S else 2048,H,samples=10,ao=.08 if S else .5,bevel=.0025 if S else .012,soft=1 if S else 2,island=.003 if S else .0015,away=aw,scale=None if S else {g:.45 for g in G if g.startswith('nose')}|{'link':1.4})
