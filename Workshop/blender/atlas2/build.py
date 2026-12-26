# Atlas heavy-lift helicopter, detailed. Takes the flying Atlas (blender/apron/helo.py, same sizes, hinges and hold) and builds the detail on it.
import os; S='D:/KSP_Dev/blender/apron/'; src=open(S+'helo.py',encoding='utf-8').read(); src=src[src.index('\n')+1:src.index('# cargo: medium pallets')]; base=open(S+'base.py',encoding='utf-8').read(); base=base[:base.index("H=os.path.dirname")] if "H=os.path.dirname" in base else base
base=base.replace("bpy.context.view_layer.objects.active=o; o.select_set(True); bpy.ops.object.shade_auto_smooth(angle=math.radians(smooth)); o.select_set(False)","me.set_sharp_from_angle(angle=math.radians(smooth))").replace("bpy.context.view_layer.objects.active=o; o.select_set(True); bpy.ops.object.shade_auto_smooth(angle=math.radians(a)); o.select_set(False)","o.data.set_sharp_from_angle(angle=math.radians(a))")
exec(base); COL.update(seat=(.10,.13,.11),screen=(.35,.75,.62),red=(.75,.05,.04),green=(.05,.6,.12),panel=(.30,.32,.335),steel=(.62,.63,.65),strap=(.55,.42,.08),net=(.24,.25,.20)); exec(src.replace('(7.05,2.62),(8.62,1.95),(9.0,2.02),(7.75,3.18),(6.95,3.52)','(7.05,2.62),(8.62,1.95),(9.3,2.07),(8.3,3.7),(6.88,4.15)').replace('kerbal(1.9,8.9); kerbal(2.6,-6.5); kerbal(-1.0,2.9,.83)',''))
def many(n,f):
    """everything f makes becomes one object"""
    a=set(bpy.data.objects); f(); l=[o for o in bpy.data.objects if o not in a]; bpy.context.view_layer.update(); return l
def sph(p,r,id='dark',s=20): bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=s,v_segments=s//2+2,radius=r); o=obj(bm,'ball',id); o.location=p; return o
def pipe(P,r,id='metal',n=10): [cyl(a,b,r,id,n) for a,b in zip(P,P[1:])]; [sph(p,r,id,10) for p in P[1:-1]]
def at(M,f): a=set(bpy.data.objects); f(); bpy.context.view_layer.update(); [setattr(o,'matrix_world',M@o.matrix_world) for o in set(bpy.data.objects)-a]
RR=[r for r in spline(K,5)]
def sec(y):
    for a,b in zip(RR,RR[1:]):
        if b[0]<=y<=a[0]: t=(a[0]-y)/(a[0]-b[0]); return [p+(q-p)*t for p,q in zip(a,b)]
def side(y,z,off=0):
    """outside of the hull at a station and height"""
    _,c,w,u,d,e=sec(y); q=min(.999,abs(z-c)/(u if z>=c else d)); return w*(1-q**e)**(1/e)+off
def roof(y,x=0): _,c,w,u,d,e=sec(y); return c+u*(1-min(.999,abs(x)/w)**e)**(1/e)
# ---- cockpit: a real room behind real glass
def room(g): return loft([ring(y,0,r[1],r[2]-g,r[3]-g,min(r[4]-g,r[1]-1.02),r[5],40) for y,r in((y,sec(y)) for y in(5.42,5.8,6.4,7.0,7.6,8.1,8.5,8.75))],'room')
PN=[prism([(7.05,2.62),(8.62,1.95),(9.3,2.07),(8.3,3.7),(6.88,4.15)],'x',a,b,bev=.03) for a,b in((.05,1.02),(-1.02,-.05))]+[prism([(5.72,2.42),(6.88,2.42),(6.78,3.30),(5.72,3.40)],'x',a,b,bev=.03) for a,b in((1.0,2.2),(-2.2,-1.0))]+[prism([(6.98,2.42),(7.9,1.98),(8.35,1.92),(7.2,2.92),(6.90,3.18)],'x',a,b,bev=.03) for a,b in((1.08,2.2),(-2.2,-1.08))]+[prism([(7.7,1.25),(8.5,1.32),(8.45,1.72),(7.7,1.80)],'x',a,b,bev=.03) for a,b in((.72,2.2),(-2.2,-.72))]
print('before',len(h.data.polygons))
boo(h,room(.10),id='inner')
for q in PN: boo(h,q,id='dark'); print('pane',len(h.data.polygons))
boo(g,room(.045),id='glass'); boo(h,box((0,5.32,1.92),(.84,.5,1.74),bev=.05),id='inner'); smooth(h,38); smooth(g,40); print(edges(h),edges(g))
m=mat('glass'); nt=m.node_tree; ou=next(q for q in nt.nodes if q.type=='OUTPUT_MATERIAL'); b=next(q for q in nt.nodes if q.type=='BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value=.05; t_=nt.nodes.new('ShaderNodeBsdfTransparent'); t_.inputs[0].default_value=(.60,.70,.72,1); x_=nt.nodes.new('ShaderNodeMixShader'); x_.inputs[0].default_value=.35; nt.links.new(t_.outputs[0],x_.inputs[1]); nt.links.new(b.outputs[0],x_.inputs[2]); nt.links.new(x_.outputs[0],ou.inputs[0])
for k,e in(('screen',1.3),('red',2),('green',2),('light',1)): q=next(x for x in mat(k).node_tree.nodes if x.type=='BSDF_PRINCIPLED'); q.inputs['Emission Color'].default_value=(*COL[k],1); q.inputs['Emission Strength'].default_value=e
def seat(x,y,z,arm=True):
    box((x,y,z+.36),(.50,.50,.12),'seat',.04); box((x,y-.24,z+.74),(.50,.13,.74),'seat',.04,(-6,0,0)); box((x,y-.28,z+1.17),(.30,.12,.20),'seat',.04); [box((x+s*.29,y-.18,z+.62),(.05,.52,.86),'panel',.02) for s in((1,-1) if arm else ())]; [box((x+s*.11,y-.15,z+.72),(.045,.03,.62),'strap',.005,(-6,0,0)) for s in(1,-1)]; [cyl((x+s*.2,y+q,z),(x+s*.2,y+q,z+.32),.02,'metal',8) for s in(1,-1) for q in(-.18,.18)]; box((x,y,z+.03),(.46,.8,.04),'metal',.01)
zc=1.03
for s in(1,-1):
    seat(s*.62,6.75,zc); cyl((s*.62,7.18,zc),(s*.62,7.10,zc+.55),.022,'dark',10); cyl((s*.62,7.10,zc+.55),(s*.62,7.06,zc+.70),.032,'dark',10); cyl((s*.62-.36,6.62,zc+.28),(s*.62-.36,6.98,zc+.50),.02,'dark',10); box((s*.62-.36,7.02,zc+.53),(.06,.12,.06),'dark',.015); [box((s*.62+q*.13,7.58,zc+.16),(.11,.05,.17),'metal',.01,(-25,0,0)) for q in(1,-1)]
    for i in range(2): at(Matrix.Translation((s*(.36+i*.44),7.63,zc+.66))@Matrix.Rotation(math.radians(-14),4,'X'),lambda:(box((0,0,0),(.42,.07,.36),'dark',.015),box((0,-.038,.01),(.355,.012,.285),'screen',.004),[box((q*.045,-.04,-.158),(.028,.012,.018),'light',.002) for q in range(-3,4)]))
box((0,7.72,zc+.60),(2.05,.16,.56),'panel',.04); box((0,7.66,zc+.92),(2.16,.44,.06),'dark',.02,(8,0,0)); box((0,7.05,zc+.26),(.34,1.25,.46),'panel',.03); [cyl((q*.07,7.22,zc+.49),(q*.07,7.15,zc+.68),.014,'metal',8) for q in(-1,0,1)]; [box((q*.07,7.15,zc+.69),(.045,.03,.045),'red' if q==0 else 'light',.008) for q in(-1,0,1)]
[box((-.12+.06*i,6.95-.09*j,zc+.495),(.035,.045,.014),['light','screen','light','green','mark'][(i*3+j)%5],.003) for i in range(5) for j in range(7)]; box((0,6.55,3.36),(.7,1.0,.07),'panel',.02); [box((-.27+.09*i,6.95-.12*j,3.315),(.035,.05,.03),['light','light','green','red'][(i+j*2)%4],.004) for i in range(7) for j in range(8)]
for s in(1,-1): box((s*.95,5.62,zc+.75),(.5,.34,1.5),'panel',.03); [box((s*.95,5.44+.36,zc+.35+.3*k),(.40,.012,.20),'dark',.01) for k in range(4)]
seat(0,5.98,zc,False)
# ---- hold: frames, side seats, lamps, rails, winch, control panel
for y in[4.95-.75*i for i in range(12)]:
    for s in(1,-1):
        if 3.7<y<5 or -2.1<y<-.9: continue
        box((s*1.385,y,2.35),(.05,.07,2.95),'panel',.01)
    box((0,y,4.03),(2.72,.07,.05),'panel',.01)
for s in(1,-1):
    for y in[3.3-.55*i for i in range(8)]:
        box((s*1.20,y,1.33),(.36,.46,.03),'net',.01); box((s*1.36,y,1.72),(.03,.46,.62),'net',.01); [cyl((s*1.37,y+q,1.34),(s*1.05,y+q,1.34),.014,'mark',8) for q in(-.23,.23)]; cyl((s*1.04,y-.22,1.33),(s*1.10,y-.22,.83),.012,'metal',8)
    cyl((s*1.33,3.6,2.12),(s*1.33,-1.0,2.12),.018,'mark',8); pipe([(s*1.2,4.9,3.96),(s*1.2,-3.6,3.96)],.03,'metal'); pipe([(s*1.10,4.9,3.98),(s*1.10,-3.6,3.98)],.018,'mark')
    [cyl((s*q,5.0,.84),(s*q,-3.7,.84),.012,'dark',6) for q in(.65,1.15)]
[box((0,y,3.985),(.16,.7,.04),'light',.01) for y in(4.2,2.4,.6,-1.2,-3.0)]; cyl((-.28,5.12,1.05),(.28,5.12,1.05),.17,'mark',24); [box((q*.34,5.12,1.0),(.06,.42,.40),'metal',.02) for q in(1,-1)]; [cyl((q*1.0,y,.85),(q*1.0,y,.875),.05,'mark',12) for q in(1,-1) for y in[4.4-1.0*i for i in range(9)]]
box((1.36,3.55,2.5),(.05,.35,.45),'dark',.01); [box((1.33,3.45+.1*i,2.6-.12*j),(.02,.045,.045),['green','light','red'][(i+j)%3],.004) for i in range(3) for j in range(3)]; [cyl((q*1.28,-3.35,.95),(q*1.12,-6.4,1.10 if 0 else .62),.03,'steel',10) for q in(1,-1)]
# ---- engines: particle filters in front, cooled exhausts turned up and out, cowling lines, latches
for s in(1,-1):
    cyl((s*1.06,3.60,4.29+D),(s*1.06,4.45,4.29+D),.40,'panel',32,.43,.03); cyl((s*1.06,4.45,4.29+D),(s*1.06,4.62,4.29+D),.43,'dark',32,.20,.02); [cyl((s*1.06+.29*math.cos(a),4.38,4.29+D+.29*math.sin(a)),(s*1.06+.29*math.cos(a),4.52,4.29+D+.29*math.sin(a)),.06,'metal',10) for a in[2*math.pi*i/12 for i in range(12)]]
    P=[((s*1.22,-2.35,4.25+D),.33),((s*1.30,-2.85,4.27+D),.36),((s*1.48,-3.25,4.36+D),.37),((s*1.74,-3.50,4.52+D),.38)]
    for (a,r),(b_,q) in zip(P,P[1:]): cyl(a,b_,r,'panel',28,q)
    d=(V(P[-1][0])-V(P[-2][0])).normalized(); e=V(P[-1][0]); cyl(e,e+d*.10,.40,'dark',28,.38); cyl(e+d*.101,e+d*.105,.31,'dark',24); [cyl(e+d*(-.02+.0*i)+V((0,.0,0)),e+d*.108,.03+.09*i,'metal' if i%2 else 'dark',20) for i in(2,1,0)]
    [box((s*1.735,2.4-.75*i,4.30+D),(.02,.015,.95),'dark',.002) for i in range(5)]; [box((s*1.735,2.1-.75*i,4.02+D),(.03,.10,.045),'steel',.006) for i in range(5)]; box((s*1.73,-.35,4.62+D),(.02,.6,.16),'dark',.01); [box((s*1.745,-.58+.12*i,4.62+D),(.03,.03,.15),'panel',.004) for i in range(5)]
cyl((0,-2.6,5.0),(0,-3.4,4.98),.30,'dark',24,.26); [box((0,3.3-.0*i,4.95+.05*i),(.9-.1*i,.05,.03),'dark',.004) for i in range(4)]; box((0,-4.4,4.62),(.5,1.0,.10),'panel',.03)
# drive shaft cover along the tail, with hinges
for y0,y1 in((-5.4,-7.2),(-7.25,-9.05),(-9.1,-10.6)): loft([[(x,y,roof(y)-.05+z) for x,z in((-.17,0),(-.14,.14),(0,.20),(.14,.14),(.17,0))] for y in[y0+(y1-y0)*i/4 for i in range(5)]],'cover','panel'); [box((.16,y0+(y1-y0)*q,roof(y0+(y1-y0)*q)+.02),(.03,.12,.03),'steel',.004) for q in(.2,.5,.8)]
# ---- rotor head: swashplate, pitch links, dampers, blade cuffs, vibration weights
Zr=6.05+D; cyl((0,1,Zr-.98),(0,1,Zr-.90),.52,'steel',36,bev=.01); cyl((0,1,Zr-.89),(0,1,Zr-.82),.46,'metal',36,bev=.01); cyl((0,1,5.0),(0,1,5.55),.52,'panel',32,.30,.02)
for k in range(7):
    a=2*math.pi*k/7+.24; M=Matrix.Translation((0,1,Zr))@Matrix.Rotation(a,4,'Z')
    def one(): cyl((.44,.17,-.86),(.86,.27,-.08),.026,'steel',10); box((.86,.24,-.04),(.16,.18,.08),'metal',.02); cyl((.30,-.20,.02),(1.02,-.20,.02),.055,'metal',14); cyl((.62,-.20,.02),(1.02,-.20,.02),.035,'steel',12); box((1.28,.02,0),(.30,.34,.12),'metal',.03); [cyl((1.2+.14*i,.02+.10*j,-.075),(1.2+.14*i,.02+.10*j,.085),.022,'steel',8) for i in(0,1) for j in(-1,1)]; cyl((.62,0,-.14),(.62,0,.15),.10,'steel',18); box((8.0,.17,-.20),(2.6,.03,.03),'steel',.004)
    at(M,one)
[cyl((0,0+1+.38*math.sin(a),Zr+.14),(0,1+.38*math.sin(a),Zr+.15),.02,'steel',8) for a in(0,)]; cyl((0,1,Zr+.40),(0,1,Zr+.52),.09,'dark',16,.06)
# tail rotor head and gearbox
at(Matrix.Translation(T)@ax.to_track_quat('Z','Y').to_matrix().to_4x4(),lambda:(cyl((0,0,-.05),(0,0,.24),.15,'steel',20),[at(Matrix.Rotation(math.pi/2*k+.4,4,'Z'),lambda:(cyl((.12,.10,.20),(.40,.12,.03),.016,'steel',8),box((.42,0,0),(.26,.22,.10),'metal',.02))) for k in range(4)])); sph((0,-13.95,6.9+D),.30,'panel')
# ---- outside: doors, rails, steps, tanks, lamps, aerials, guard wires
def onhull(y,z,s,dx,size,id='panel',bev=.01): return box((s*side(y,z,dx),y,z),size,id,bev)
for s in(1,-1):
    box((s*1.77,3.55,3.28),(.05,2.9,.06),'metal',.01); box((s*1.77,2.92,2.35),(.06,1.2,1.78),'body',.03); box((s*1.81,3.38,2.35),(.03,.05,.22),'dark',.008); cyl((s*1.77,2.92,2.72),(s*1.812,2.92,2.72),.20,'dark',24); cyl((s*1.77,2.92,2.72),(s*1.818,2.92,2.72),.155,'glass',24)
    [box((s*1.86,4.35,z),(.22,.62,.035),'metal',.01) for z in(1.05,)]; [cyl((s*1.75,4.35+q,1.35),(s*1.9,4.35+q,1.05),.018,'metal',8) for q in(-.26,.26)]
    for z in(2.0,2.4,2.8,3.2,3.6): onhull(5.35,z,s,.03,(.06,.28,.03),'dark',.008)
    box((s*2.74,.4,1.2),(.015,4.6,.012),'dark',.002); [box((s*2.71,y,1.2),(.03,.014,.95),'dark',.002) for y in(2.4,.9,-.6)]; cyl((s*2.70,1.9,1.42),(s*2.745,1.9,1.42),.09,'mark',20); box((s*2.55,2.9,1.75),(.05,.05,.02),'steel',.004)
    box((s*2.66,3.35,1.18),(.07,.16,.09),'green' if s>0 else 'red',.02); cyl((s*.55,8.85,1.30),(s*.56,9.13,1.27),.09,'light',18,.10); cyl((s*.55,8.80,1.30),(s*.56,9.10,1.27),.105,'panel',18,.115)
    for i in range(5):
        for j in range(3): onhull(-4.55-.17*i,2.2+.17*j,s,.0,(.05,.13,.13),'dark',.01)
    onhull(-4.89,2.37,s,-.015,(.05,.98,.62),'panel',.02); onhull(7.3,1.55,s,.0,(.07,.24,.24),'dark',.05); onhull(-8.4,4.3,s,.02,(.12,.26,.18),'panel',.05); box((s*.25,5.4,4.45),(.03,.34,.26),'dark',.01)
    cyl((s*1.62,8.55 if 0 else 7.95,1.02),(s*1.5,7.4,1.10),.0001,'dark',4)
    pipe([(s*2.2,-1.45,1.1),(s*2.2,-1.70,.55)],.045,'steel'); box((s*2.2,-1.75,.80),(.16,.16,.5),'metal',.03); [box((s*2.2+q*.36,-1.75,.72),(.03,1.5,.34),'body',.01,(0,q*-18,0)) for q in(1,-1)]; pipe([(s*2.12,-1.62,1.05),(s*2.10,-1.60,.62),(s*2.0,-1.70,.46)],.013,'dark')
box((0,6.80,.62),(.12,.14,.42),'metal',.02); pipe([(0,7.3,1.0),(0,6.86,.62)],.03,'steel'); [box((s*.42,6.75,.86),(.025,1.15,.34),'body',.008,(0,s*-14,0)) for s in(1,-1)]
box((0,8.95,2.33),(.02,.44,.20),'dark',.005,(-32,0,0)); [box((x,8.02,2.98),(.022,.72,.022),'dark',.004,(-37,0,x*20)) for x in(.35,-.35)]; [cyl((x,8.40,2.62),(x,8.40,2.70),.035,'metal',12) for x in(.35,-.35)]
for y,z in((-6.2,.42),(4.9,.5)): box((0,y,roof(y)+.2) if y>0 else (0,y,2.35),(.02,.36,.4),'dark',.005)
cyl((0,-11.5,roof(-11.5)-.05),(0,-11.5,roof(-11.5)+.12),.16,'light',24,.12); sph((0,-13.7,8.1),.07,'red'); sph((0,.4,.62),.08,'red'); [box((s*.55,-8.2,3.62),(.03,1.2,.03),'dark',.005) for s in(1,-1)]
# rescue hoist over the right door
box((1.72,4.55,3.72),(.55,.30,.26),'panel',.05); cyl((1.95,4.32,3.70),(1.95,4.78,3.70),.13,'mark',20); cyl((1.98,4.55,3.58),(1.98,4.55,3.05),.012,'steel',6); sph((1.98,4.55,3.02),.05,'mark',12)
# sensor ball fairing, fuel probe collar, sling hook frames
cyl((0,8.40,1.10),(0,8.5,.88),.20,'panel',24,.24); cyl((0,8.55,.62),(0,8.83,.70),.0001,'dark',4); cyl((.95,7.55,1.30),(.955,7.9,1.305),.12,'panel',20,.08); cyl((1.0,11.2,1.40),(1.003,11.4,1.403),.085,'metal',20)
for y in(3.2,.4,-2.4): box((0,y,.655),(.7,.5,.05),'panel',.01); [cyl((q*.3,y,.62),(0,y,.42),.022,'steel',8) for q in(1,-1)]
# ---- fine panel joints and rivets on the grey, from the frames
for m,(sx,sy) in((mat('body'),(1.02,.92)),):
    nt=m.node_tree; b=next(q for q in nt.nodes if q.type=='BSDF_PRINCIPLED'); co=nt.nodes.new('ShaderNodeNewGeometry'); se=nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(co.outputs['Position'],se.inputs[0])
    def Mt(op,a,b_=None):
        k=nt.nodes.new('ShaderNodeMath'); k.operation=op
        for i,v in enumerate((a,b_)):
            if v is not None:
                if isinstance(v,(int,float)): k.inputs[i].default_value=v
                else: nt.links.new(v,k.inputs[i])
        return k.outputs[0]
    ln=lambda s,p,o,w:Mt('LESS_THAN',Mt('PINGPONG',Mt('ADD',s,o),p/2),w); l=Mt('MAXIMUM',ln(se.outputs[1],sx,.1,.006),ln(se.outputs[2],sy,.32,.006)); ri=Mt('MULTIPLY',Mt('LESS_THAN',Mt('PINGPONG',Mt('ADD',se.outputs[1],.1+.04),sx/2),.006),Mt('LESS_THAN',Mt('PINGPONG',se.outputs[2],.04),.009)); v=Mt('SUBTRACT',1,Mt('MAXIMUM',Mt('MULTIPLY',l,.5),Mt('MULTIPLY',ri,.0))); hs=nt.nodes.new('ShaderNodeHueSaturation'); hs.inputs['Color'].default_value=(.27,.285,.29,1); nt.links.new(v,hs.inputs['Value']); nt.links.new(hs.outputs[0],b.inputs['Base Color'])
H='D:/KSP_Dev/blender/atlas2'; print('faces',sum(len(o.data.polygons) for o in bpy.data.objects if o.type=='MESH')); bpy.ops.wm.save_as_mainfile(filepath=H+'/quick.blend')
for x,y,z,e in((0,6.6,3.2,30),(0,3.4,3.7,60),(0,.5,3.7,60),(0,-2.4,3.7,60)): l=bpy.data.lights.new('f','POINT'); l.energy=e; l.shadow_soft_size=.3; o=bpy.data.objects.new('f',l); o.location=(x,y,z); sc.collection.objects.link(o)
