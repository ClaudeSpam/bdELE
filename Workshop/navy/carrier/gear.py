"""Deck gear: the approved shapes from blender/deckgear, sorted into moving pieces, turned to front +y, baked to one texture. arg: [pv]"""
import sys,os,re; HERE='D:/KSP_Dev/navy/carrier'; sys.path[:0]=[HERE,'D:/KSP_Dev/blender']; import bpy,bmesh,json; from kit import *; import kit
PV='pv' in sys.argv; bpy.ops.wm.open_mainfile(filepath='D:/KSP_Dev/blender/deckgear/quick.blend'); IDS.clear(); OBJ.clear(); INFO={}
MAP={'gear body':'gbody','gear panel':'gpanel','gear dark':'gdark','gear tyre':'gtyre','gear glass':'gglass','gear lamp':'glamp','steel':'gsteel','bright steel':'gbright'}
COLS=['Tug','Fire','Crane','Cart','Power','Edge']; R90=Matrix.Rotation(math.pi/2,4,'Z')
def mid(o): v=[o.matrix_world@q.co for q in o.data.vertices]; return Vector([(min(p[i] for p in v)+max(p[i] for p in v))/2 for i in range(3)])
def rad(o): v=[q.co.z for q in o.data.vertices]; return (max(v)-min(v))/2
def gid(c,m,f):                                            # bodies get their own paint per machine, bombs and rafts too
    b=MAP.get(m.split('.')[0],'gsteel'); n=c.lower()
    if b=='gbody': return n+'body'
    if c=='Cart' and f=='Store' or c=='Cart' and f=='Fin': return 'bomb'
    if f=='Raft barrel': return 'raft'
    return 'edgedeck' if c=='Edge' and b=='gpanel' else b
for ci,c in enumerate(COLS):
    O=[o for o in bpy.data.collections[c].objects if o.type=='MESH']; W=[(mid(o),rad(o)) for o in O if o.name.split('.')[0]=='Tyre']; INFO[c]=dict(wheels=[])
    for o in O:
        f=o.name.split('.')[0]; g=c; p=mid(o)
        if f in('Tyre','Rim','Nut'): k=min(range(len(W)),key=lambda i:(W[i][0]-p).length); g=f'{c}_w{k+1}'
        if c=='Fire' and f in('Turret foot','Nozzle','Muzzle'): g='Fire_g1' if p.x>.7 else 'Fire_g2'
        if c=='Crane' and f in('Cable','Hook','Hook block','Hook shank'): g='Crane_cable' if f=='Cable' else 'Crane_hook'
        if c=='Edge' and f in('Aerial foot','Whip aerial'): g='Edge_whip'
        for i,s in enumerate(o.material_slots): s.material=mat(gid(c,s.material.name,f))
        o.data.transform(R90@o.matrix_world); o.matrix_world=Matrix.Identity(4); OBJ.setdefault(g,[]).append(o)
    INFO[c]['wheels']=[[-w.y,w.x,w.z,r] for w,r in W]
tip=max((v.co for o in OBJ['Crane_cable'] for v in o.data.vertices),key=lambda q:q.z); INFO['Crane']['tip']=list(tip); INFO['Fire']['guns']=[[0,1.30,1.14],[0,-.12,2.02]]; json.dump(INFO,open(f'{HERE}/gear.json','w'))
for o in list(bpy.data.objects):
    if o.type!='MESH': bpy.data.objects.remove(o)
for q in bpy.context.scene.collection.children: q.hide_render=False
for g,l in OBJ.items():
    for o in l:
        if not o.data.uv_layers: o.data.uv_layers.new(name='UVMap')
print('GEAR',{g:sum(len(o.data.polygons) for o in l) for g,l in OBJ.items()},INFO)
if PV:
    for g,l in OBJ.items(): bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]; len(l)>1 and bpy.ops.object.join(); l[0].name=g
    bpy.ops.wm.save_as_mainfile(filepath=f'{HERE}/pv_gear.blend'); sys.exit()
finish('gear',4096,HERE,samples=12,ao=.45,bevel=.015,away={g:(16*COLS.index(g.split('_')[0]),0,0) for g in OBJ},soft=2,scale={'Edge':.6},island=.001)
