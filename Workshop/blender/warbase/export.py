"""Writes the buildings. args: -- outdir"""
import sys,os; H=os.path.dirname(os.path.abspath(__file__))
src=open(H+'/../truck/export.py',encoding='utf-8-sig').read(); src=src[:src.index('# ---------------- truck body')].replace("json.load(open(H+'/dims.json'))","{}").replace("json.load(open(H+'/cabin.json'))","{}"); exec(src)
import bmesh; L=open(H+'/../airlifter/export.py',encoding='utf-8-sig').read(); exec(L[L.index('def add(m,g'):L.index('pts=lambda')])
TX='WarBase'; bpy.ops.wm.open_mainfile(filepath=H+'/warbase.blend'); [setattr(o,'location',(0,0,0)) for o in bpy.data.objects]
f=lambda v:(v[0],v[2],v[1])                                 # Unity axes: x right, y up, z front
bm=bmesh.new(); bm.from_mesh(M('Command')); bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.x>9.59 and 9.7<v.co.y<10.3 and 8.2<v.co.z<10.4],context='VERTS'); bm.to_mesh(M('Command')); bm.free()
for g in('Shelter','Command','Fuel','Ammo','Wall','Tower'): m=begin(g); add(m,g,f); m.mats(TX,0); m.save(g)
m=begin('Radar'); add(m,'Radar',f); add(m,'RadarSpin',f); m.mats(TX,0); m.save('Radar'); print('EXPORT ok')
