"""Writes the harbour. args: -- outdir"""
import sys,os; H=os.path.dirname(os.path.abspath(__file__))
src=open(H+'/../truck/export.py',encoding='utf-8-sig').read(); src=src[:src.index('# ---------------- truck body')].replace("json.load(open(H+'/dims.json'))","{}").replace("json.load(open(H+'/cabin.json'))","{}"); exec(src)
import bmesh; L=open(H+'/../airlifter/export.py',encoding='utf-8-sig').read(); exec(L[L.index('def add(m,g'):L.index('pts=lambda')])
TX='Port'; bpy.ops.wm.open_mainfile(filepath=H+'/port.blend'); [setattr(o,'location',(0,0,0)) for o in bpy.data.objects]; f=lambda v:(v[0],v[2],v[1])
for g in('Pier','Crane','Store','Boxes'): m=begin(g); add(m,g,f); m.mats(TX,0); m.save(g)
m=begin('Light'); add(m,'Light',f); add(m,'LightSpin',f); m.mats(TX,0); m.save('Light'); print('EXPORT ok')
