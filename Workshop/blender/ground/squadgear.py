import os; exec(open(os.path.dirname(os.path.abspath(__file__))+'/soldier.py').read())
# all gear once, in rest position; the game puts each piece on the matching bone
def once(f,*a):
    have={o.get('g') for o in bpy.data.objects}; n0=set(bpy.data.objects); f(*a)
    for o in set(bpy.data.objects)-n0:
        if o.get('g') in have: bpy.data.objects.remove(o)
for r in('rifle','leader','medic','at','mg','sniper'): once(helmet,r); once(vest,r)
at('knee'); box((.072,.030,-.120),(.062,.022,.046),'strap',.010); at('elbow'); box((.190,-.074,.064),(.052,.018,.050),'strap',.008)
for n,f in(('w_rifle',rifle),('w_dmr',dmr),('w_mg',mgun),('w_at',launcher)): at(n); f()
for o in list(HEAD): bpy.data.objects.remove(o)
at('Hull')
