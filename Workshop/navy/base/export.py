"""Writes the pieces as models. args: -- outdir"""
import sys,os; H=os.path.dirname(os.path.abspath(__file__)); BL=H+'/../../blender'
src=open(BL+'/truck/export.py',encoding='utf-8-sig').read(); src=src[:src.index('# ---------------- truck body')].replace("json.load(open(H+'/dims.json'))","{}").replace("json.load(open(H+'/cabin.json'))","{}").replace("H+'/..","BL+'"); exec(src)
import bmesh; L=open(BL+'/airlifter/export.py',encoding='utf-8-sig').read(); exec(L[L.index('def add(m,g'):L.index('pts=lambda')])
TX='Base'; bpy.ops.wm.open_mainfile(filepath=H+'/base.blend'); G=[o.name for o in bpy.data.objects if o.type=='MESH']; [setattr(o,'location',(0,0,0)) for o in bpy.data.objects]; f=lambda v:(v[0],v[2],v[1])
for g in G: m=begin(g); add(m,g,f); m.mats(TX,0); m.save(g)
print('EXPORT ok',len(G))
