import sys; sys.path[:0]=['D:/KSP_Dev/blender/uniforms']; from load import *
a=sys.argv[sys.argv.index('--')+1:]; out=a[0]; views=a[1:] or ['f']; bpy.ops.wm.read_factory_settings(use_empty=True); sc,c=scene(1800,1000); D=H+'/dump/tex_'; tm={}
def T(f): tm.setdefault(f,None); tm[f]=tm[f] or texmat(f); return tm[f]
lens=flat((.03,.022,.012),.05,.62)
def put(who,name,x,rot,suit,gear,hidebun=True):
    d,o=load(name); e=bpy.data.objects.new('e',None); sc.collection.objects.link(e); e.location.x=x; e.rotation_euler.z=math.radians(rot)
    for p,ob in o.items():
        q=p.lower(); ob.hide_render=any(k in q for k in('jetpack','chute','cargo','backpack','storage')); ob.parent=e; t=ob['tex'] or ''
        if 'helmet' in q.split('/')[-1] or 'visor' in q or ('pcube1' in q and gear): ob.hide_render=True
        s=f'{H}/{suit}.png' if 'slimSuit' in t and os.path.exists(f'{H}/{suit}.png') else f'{D}{t}.png'; ob.data.materials.append(T(s) if t and os.path.exists(s) else flat((.03,.03,.03) if 'pupil' in q else (.85,.85,.85),.3))
    if gear:
        with bpy.data.libraries.load(f'{H}/{gear}.blend') as(s,dd): dd.objects=list(s.objects)
        for g in dd.objects:
            if g is None or g.type!='MESH': continue
            sc.collection.objects.link(g); g.location=(0,0,0); g.parent=e; g.data.materials.clear(); g.data.materials.append(lens if g.name.startswith('Lens') else (T(f'{H}/{gear}Gear.png') if os.path.exists(f'{H}/{gear}Gear.png') else flat((.35,.38,.33))))
for i,(rp,rc) in enumerate({'f':(155,205),'b':(20,-20),'s':(100,80)}[v] for v in views): 
    k=i*2.1-1.05*(len(views)-1); put('p','kerbalEVASlimSuit',k-.5,rp,'pilotSuit','pilot'); put('c','kerbalEVASlimSuitFemale' if i%2==0 else 'kerbalEVASlimSuit',k+.5,rc,'crewSuit','crew')
aim(c,(0,-6.5,.6),(0,0,.17),62 if len(views)>1 else 125); sc.render.filepath=f'{H}/{out}.png'; bpy.ops.render.render(write_still=True)
