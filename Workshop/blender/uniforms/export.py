import sys,os; HS='D:/KSP_Dev/blender/uniforms'; O=sys.argv[sys.argv.index('--')+1]; sys.argv=sys.argv[:sys.argv.index('--')+1]+[O,'misc']
src=open(HS+'/../airlifter/export.py').read().split("if W=='hold':")[0].replace("from shape import *;","").replace("if W!='iva': bpy.ops.wm.open_mainfile(filepath=f'{H}/{W}.blend')","")
__file__='D:/KSP_Dev/blender/airlifter/export.py'; exec(src)
for w,heads in(('pilot',('Shell','Mask','Hose','Lens')),('crew',('Cap','Set'))):
    bpy.ops.wm.open_mainfile(filepath=f'{HS}/{w}.blend'); N=w.title()
    for ob in bpy.data.objects: ob.location=(0,0,0)
    for n,gs in((N+'Head',heads),(N+'Vest',('Vest',))):
        m=begin(n)
        for g in gs: m.node(g); m.n+=m.mesh(M(g),UP); m.end()
        m.mats(w+'Gear',0); m.save(n)
