import os; exec(open(os.path.dirname(os.path.abspath(__file__))+'/common.py').read())
# recovery and digging vehicle: blade in front, crew cab front left, crane front right, winch in the nose, spare parts deck
W=1.62; TX=1.32; RW=.37
h=solid([(3.55,1.00),(3.25,.62),(2.85,.46),(-3.40,.46),(-3.70,.70),(-3.72,1.42),(-3.60,1.52),(2.45,1.52),(3.45,1.24)],[(-1.02,.2),(1.02,.2),(1.02,1.05),(W,1.05),(W,1.38),(1.50,1.9),(-1.50,1.9),(-W,1.38),(-W,1.05),(-1.02,1.05)],.03)
cab=solid([(2.35,1.45),(-.85,1.45),(-.85,2.20),(-.68,2.40),(1.55,2.40),(1.78,2.28)],[(-1.50,1.4),(.28,1.4),(.28,2.32),(.16,2.6),(-1.22,2.6),(-1.52,1.62)],.03); print(edges(h),edges(cab))
cs=[(2.98,.84,.30)]+[(y,RW+.045,RW) for y in(2.30,1.32,.34,-.64,-1.62,-2.60)]+[(-3.28,.84,.30)]
both(lambda s:track(s*TX,.56,cs,82))
def sides(s):
    Y=[2.95,2.05,1.10,.15,-.80,-1.75,-2.70,-3.45]
    for k in range(7): a,b=Y[k]-.02,Y[k+1]+.02; slab([(a,.74+(.22 if k==0 else 0)),(a,1.34),(b,1.34),(b,.74+(.18 if k==6 else 0))],s*(W+.08),.07,'plate'); box((s*(W+.01),(a+b)/2,1.36),(.16,.12,.05),'low',.01)
    hook(s*.72,-3.80,.66); lamp(s*1.40,-3.74,1.22,True); lamp(s*1.28,3.02,1.44); prism([(3.62,.92),(3.40,1.16),(2.95,1.30),(2.95,1.24),(3.36,1.10),(3.54,.92)],'x',min(s*1.04,s*(W+.07)),max(s*1.04,s*(W+.07)),'guard','body',.01)
    # blade arms and rams
    at('blade'); prism([(2.75,.62),(3.95,.50),(4.05,.62),(4.0,.80),(2.80,.92),(2.68,.78)],'x',s*.80-.07,s*.80+.07,'arm','low',.02); cyl((s*.80-.10,2.80,.77),(s*.80+.10,2.80,.77),.10,'metal',18); at('Hull'); cyl((s*.48,3.28,1.20),(s*.48,3.62,1.02),.075,'low',18); at('blade'); cyl((s*.48,3.60,1.03),(s*.48,4.05,.80),.045,'metal',14); at('Hull')
both(sides)
at('blade')
# dozer blade: curved, hollow side forward, bolted cutting edge
P=[(4.02+.30*(q*q)*1.0,.10+1.02*t) for t in[k/10 for k in range(11)] for q in[2*t-1.05]]; prism(P+[(y-.07,z) for y,z in P[::-1]],'x',-1.86,1.86,'blade','plate',.008,smooth=30); both(lambda s:prism([(4.00,.10),(4.38,.10),(4.33,1.12),(3.95,1.12)],'x',s*1.86-.03,s*1.86+.03,'cheek','low',.01)); prism([(4.28,.02),(4.36,.02),(4.33,.24),(4.26,.24)],'x',-1.88,1.88,'edge','metal',.005); [cyl((x,4.27,.17),(x,4.36,.17),.028,'dark',8) for x in[-1.7+.34*k for k in range(11)]]; [box((x,3.96,.62),(.06,.14,.85),'low',.01) for x in(-1.4,-.8,0,.8,1.4)]
at('Hull'); cyl((-.22,3.52,.92),(.22,3.52,.92),.09,'metal',18); box((0,3.48,.92),(.62,.12,.28),'dark',.02)
# cab: front windows with armour shutters, side door, hatches, machine gun, light bar
for x in(-1.0,-.32): box((x,2.085,1.92),(.54,.06,.40),'low',.02,(34.5,0,0)); box((x,2.105,1.935),(.42,.06,.27),'glass',.01,(34.5,0,0)); box((x,1.90,2.29),(.56,.26,.04),'plate',.01,(12,0,0))
def wall(y0,y1,z0,z1,id,o): p=lambda z:-1.50-.02+(z-1.62)*.306-o; bm=bmesh.new(); A=[bm.verts.new((p(z),y,z)) for y,z in((y0,z0),(y1,z0),(y1,z1),(y0,z1))]; B=[bm.verts.new((v.co.x+.05,v.co.y,v.co.z)) for v in A]; bm.faces.new(A); bm.faces.new(B); [bm.faces.new((A[i],A[(i+1)%4],B[(i+1)%4],B[i])) for i in range(4)]; obj(bm,'w',id,25,.01)
wall(.25,1.10,1.66,2.24,'plate',.025); wall(.42,.94,1.90,2.16,'low',.035); wall(.47,.89,1.94,2.12,'glass',.042); wall(-.65,.05,1.66,2.24,'plate',.025)
hatch(-.95,.95,2.39,.26); hatch(-.30,.10,2.39,.25,scopes=0); mg(-.95,.05,2.40); box((-.66,1.45,2.46),(1.15,.10,.10),'low',.02); [box((-1.08+.28*k,1.50,2.46),(.20,.03,.07),'light',.008) for k in range(4)]; smoke(-1.16,-.62,2.42,-1,4); aerial(-.2,-.70,2.38,1.7); cyl((.05,1.3,2.38),(.05,1.3,2.58),.07,'mark',18)
# crane: slewing ring, box boom in two stages, ram, hook block
C=V((.95,1.35,1.52)); cyl(C,C+V((0,0,.12)),.46,'low',40,bev=.01); at('craneYaw'); cyl(C+V((0,0,.12)),C+V((0,0,.70)),.30,'plate',32,bev=.02); both(lambda s:prism([(1.05,2.1),(1.65,2.1),(1.62,2.62),(1.40,2.78),(1.18,2.70)],'x',.95+s*.25-.04,.95+s*.25+.04,'ear','plate',.015))
az=0 if BAKE else math.radians(-32); el=0 if BAKE else math.radians(34); d=V((-math.sin(az)*math.cos(el),math.cos(az)*math.cos(el),math.sin(el))); B0=V((.95,1.35,2.60)); X=V((math.cos(az),math.sin(az),0)); Q=Matrix((X,d,X.cross(d))).transposed()
def beam(a,b,w,h,id): o=box((0,0,0),(w,b-a,h),id,.02); o.matrix_world=Matrix.Translation(B0+d*(a+b)/2)@Q.to_4x4(); return o
at('craneBoom'); beam(-.45,2.7,.36,.42,'plate'); at('craneExt'); beam(1.4 if BAKE else 2.5,4.0,.27,.32,'low'); beam(3.86,4.16,.36,.36,'plate'); at('craneBoom'); cyl(B0-X*.33,B0+X*.33,.09,'metal',18); up=X.cross(d); BAKE or (cyl(C+V((0,0,.35))+V((d.x,d.y,0))*.34,B0+d*1.0-up*.35,.085,'low',18),cyl(B0+d*.95-up*.38,B0+d*1.55-up*.24,.05,'metal',14))
at('craneExt'); tip=B0+d*4.05; cyl(tip-X*.20,tip+X*.20,.14,'metal',24); h0=V((tip.x,tip.y,1.95 if BAKE else 1.35)); at('cable'); [cyl(tip+X*q,h0+X*q+V((0,0,.2)),.012,'dark',6) for q in(-.06,.06)]; at('hook'); box(h0+V((0,0,.12)),(.24,.16,.30),'mark',.04); cyl(h0+V((0,0,-.03)),h0+V((0,0,-.14)),.03,'metal',10); bpy.ops.mesh.primitive_torus_add(major_radius=.085,minor_radius=.026,location=h0+V((0,0,-.22)),rotation=(0,math.pi/2,0)); bpy.context.object.data.materials.append(mat('metal')); bpy.context.object['g']='hook'
at('craneBoom'); beam(-.62,-.40,.44,.34,'low')
if BAKE: at('ram'); cyl((0,0,0),(0,.62,0),.085,'low',18); at('rod'); cyl((0,-.05,0),(0,.60,0),.05,'metal',14)
at('Hull')
# engine deck, tool chests, spare road wheels and track
grille((-.75,-2.55,1.53),1.25,1.55,14); box((.72,-1.55,1.60),(1.35,1.25,.10),'low',.02); [cyl((.42+.62*k,-1.55,1.65),(.42+.62*k,-1.55,1.87),RW-.03,'rubber',32,bev=.02) for k in range(2)]; [cyl((.42+.62*k,-1.55,1.86),(.42+.62*k,-1.55,1.89),.20,'low',20) for k in range(2)]
box((.72,-2.85,1.76),(1.40,.95,.44),'plate',.04); [box((.72+q*.36,-2.36,1.78),(.60,.03,.30),'low',.01) for q in(1,-1)]; [box((.72+q*.36,-2.335,1.90),(.14,.03,.04),'dark',.005) for q in(1,-1)]; many([((-.95+.31*k,-3.76,1.10),(.28,.08,.24),None) for k in range(4)],'track')
box((.72,-.10,1.66),(1.2,.55,.24),'seat',.05); cyl((.05,-3.85,.92),(.45,-3.85,.92),.055,'metal',14); cyl((-1.15,-.95,1.62),(-1.15,-3.3,1.62),.03,'wood',10)
kerbal(2.6,1.0); kerbal(-.95,.95,2.05); kerbal(3.0,3.9)
done('engineer',[((10.2,9.2,4.4),(.3,.9,2.1),39),((-7.6,-9.4,4.6),(.2,.2,1.9),40),((14.5,.6,2.3),(0,.5,1.9),48)],'8.1 x 3.7 x 2.6 m')
