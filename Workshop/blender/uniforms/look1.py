import sys; sys.path.insert(0,'D:/KSP_Dev/blender/uniforms'); from load import *
bpy.ops.wm.read_factory_settings(use_empty=True); sc,c=scene(1800,800); D=H+'/dump/tex_'; k=0; mm={}
for name,x,hel in(('kerbalEVA',-1.6,1),('kerbalEVA',-.8,0),('kerbalEVASlimSuit',0,1),('kerbalEVASlimSuit',.8,0),('kerbalEVASlimSuitFemale',1.6,0)):
    d,o=load(name)
    for p,ob in o.items():
        q=p.lower(); ob.location.x=x; t=ob['tex'] or ''
        if not hel and ('helmet' in q): ob.hide_render=True
        if 'visor' in q and hel: ob.hide_render=True
        f=f'{D}{t}.png'
        if t and os.path.exists(f): mm.setdefault(f,None); mm[f]=mm[f] or texmat(f); ob.data.materials.append(mm[f])
        else: ob.data.materials.append(flat((.05,.05,.05) if 'pupil' in q else (.8,.8,.8)))
        ob.rotation_euler.z=0
aim(c,(1.2,-6.5,1.2),(0,0,.05),62); sc.render.filepath=H+'/look1.png'; bpy.ops.render.render(write_still=True)
