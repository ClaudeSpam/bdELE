import os; exec(open(os.path.dirname(os.path.abspath(__file__))+'/soldier.py').read())
MODE=sys.argv[-1]
M,g=p_aim(); 
if MODE=='line':
    for i,(role,p) in enumerate((('leader',p_point),('rifle',p_aim),('mg',p_walk),('at',p_at),('sniper',p_kneel),('medic',p_run))): M,g=p(); soldier((-1.75+.70*i,0,0),-158 if i in(0,2,5) else -140,role,M,g)
    shoot('squad',[((.0,-6.4,1.5),(.0,0,.33),48),((.9,6.4,1.7),(0,0,.33),48)],(1600,520))
else: # out of the carrier
    with bpy.data.libraries.load(H+'/ifv.blend') as(s,d): d.objects=[n for n in s.objects if n.split('.')[0]!='k']
    for o in d.objects:
        if o and o.type=='MESH': 
            if o.name.split('.')[0]=='cyl' and o.data.materials[0].name.startswith('light') and o.dimensions.z>.40: continue
            sc.collection.objects.link(o)
    for x,y,z,yw,r,p in((-.42,-4.05,.42,172,'rifle',lambda:p_run(1)),(.42,-4.75,.10,190,'at',None),(-.75,-5.35,0,158,'mg',lambda:p_run(-1)),(1.45,-5.35,0,-140,'sniper',p_kneel),(-1.9,-5.0,0,140,'rifle',p_aim),(.35,-6.0,0,176,'leader',p_point)):
        if p is None: M,g=p_run(-1); g=G(.262,.0,.095,0,0,0); M,_=(pose(off=(0,0,.01),chest=(-14,0,6),head=(10,0,-4),pel=(-6,0,-8),hands=[at_(g,.0,-.020),(-.17,.12,-.02)],feet=[(.075,-.10,-.12),(-.075,.08,-.165)],toes=(-18,8)),0)
        else: M,g=p()
        soldier((x,y,z),yw,r,M,g)
    for y in(-1.45,-2.12): M,g=p_sit(); soldier((.56,y,.86),90,'rifle',M,g)
    shoot('ramp',[((-3.9,-9.6,2.5),(-.1,-4.0,.95),47),((1.6,-8.6,1.3),(0,-4.2,.85),40)],(1400,800))
