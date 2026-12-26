def ed(p,*R):
    s=open(p,encoding='utf-8').read()
    for a,b in R: assert s.count(a)==1,(p,s.count(a),a[:60]); s=s.replace(a,b)
    open(p,'w',encoding='utf-8',newline='\n').write(s)
CT="ct=curve([(0,0),(.05,.14),(.15,.31),(.30,.44),(.55,.47),(.72,.41),(.87,.23),(1,0)]); cw=curve([(0,.06),(.06,.24),(.15,.355),(.40,.42),(.70,.39),(.86,.28),(1,.10)])"
OLD="c0,c1=1.92,5.0; ct=curve([(0,0),(.06,.13),(.18,.29),(.36,.43),(.55,.44),(.8,.26),(1,0)]); cw=curve([(0,.06),(.08,.24),(.25,.37),(.5,.42),(.75,.36),(1,.10)])"
ed('twin45/final.py',
 (OLD,"c0,c1=1.92,5.6; "+CT),
 ("s=s.replace('((1.18,10.02","s=s.replace('''"+OLD+"''','''c0,c1=1.92,5.6; "+CT+"''').replace('hoop(.235); hoop(.60,.022); hoop(.93,.05)','hoop(.20); hoop(.49,.022); hoop(.93,.05)'); assert 'c0,c1=1.92,5.6' in s and 'hoop(.49' in s     # two seats: a longer bubble\ns=s.replace('((1.18,10.02"),
 ("    return 'Body'\nconv","    if n=='Air data probe': return 'Nose'\n    return 'Body'\nconv"),
 ("begin(skin)\n","begin(skin); nosecone(5.55)\n"),
 ("canopy(1.92+3.08*.235,4.95,","canopy(1.92+3.68*.20,5.52,"),
 ("cockpit(2.95,.02,3.05,1.36,-.13,(3.84,4.30,-.32),'hornet',lambda y:cw((6.4-y-c0)/(c1-c0))); port(.62)","cockpit(3.35,.02,2.93,1.47,-.13,(3.84,4.30,-.32),'hornet',lambda y:cw(min(1,max(0,(6.4-y-c0)/(c1-c0)))),(2.15,.10)); port(.28)"),
 ("((.235,.03),(.60,.018),(.9,.03))","((.20,.03),(.49,.018),(.9,.03))"),
 ("'Canopy':1.2,'Windscreen':1.2}","'Canopy':1.2,'Windscreen':1.2,'Radar':1.5}"))
s=open('jets/common.py',encoding='utf-8').read(); a=s.index("def cockpit(")
s=s[:a]+'''def nosecone(yn,deg=112):
    """parts the radome at yn: a hollow shell that swings to the right, and behind it a flat radar array on the bulkhead"""
    mid=lambda y:(0,y,(zt(0,y)+zb(0,y))/2); half=lambda y:(xs(mid(y)[2],y),(zt(0,y)-zb(0,y))/2)
    bm=bmesh.new(); bm.from_mesh(J.s0.data); al=lambda b:b.verts[:]+b.edges[:]+b.faces[:]; bmesh.ops.bisect_plane(bm,geom=al(bm),dist=1e-5,plane_co=(0,yn+.004,0),plane_no=(0,-1,0),clear_outer=True)
    me=bpy.data.meshes.new('n'); me.materials.append(K.mat('skin')); me.materials.append(K.mat('radin')); [setattr(f,'material_index',0) for f in bm.faces]
    b2=bm.copy(); ye=yn+.72; bmesh.ops.bisect_plane(b2,geom=al(b2),dist=1e-5,plane_co=(0,ye,0),plane_no=(0,1,0),clear_outer=True)
    for v in b2.verts: c=V(mid(max(yn+.004,v.co.y))); d=V((v.co.x,0,v.co.z-c.z)); v.co=V((0,v.co.y,c.z))+d*max(.05,1-.022/max(.03,d.length))
    e=[e for e in b2.edges if e.is_boundary and all(v.co.y>ye-.01 for v in e.verts)]; bmesh.ops.holes_fill(b2,edges=e,sides=0); bmesh.ops.reverse_faces(b2,faces=b2.faces[:]); [setattr(f,'material_index',1) for f in b2.faces]
    t=bpy.data.meshes.new('t'); b2.to_mesh(t); b2.free(); bm.from_mesh(t); bpy.data.meshes.remove(t); e=[e for e in bm.edges if e.is_boundary]; r=bmesh.ops.bridge_loops(bm,edges=e); [setattr(f,'material_index',1) for f in r['faces']]; bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    bm.to_mesh(me); bm.free(); o=bpy.data.objects.new('Nose',me); bpy.context.scene.collection.objects.link(o); check(o,'Nose'); put('Nose',o,30)
    k=J.skin; k.data.materials.append(K.mat('bay')); n=len(k.data.materials)-1; bm=bmesh.new(); bm.from_mesh(k.data); bmesh.ops.bisect_plane(bm,geom=al(bm),dist=1e-5,plane_co=(0,yn,0),plane_no=(0,1,0),clear_outer=True); r=bmesh.ops.holes_fill(bm,edges=[e for e in bm.edges if e.is_boundary],sides=0); [setattr(f,'material_index',n) for f in r['faces']]; bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]); bm.to_mesh(k.data); bm.free(); check(k,'Skin without nose')
    cz=mid(yn)[2]; w,h=half(yn); x=xs(cz,yn); HINGE['Nose']=((x-.004,yn,cz-.5),(x-.004,yn,cz+.5),-deg)
    g='Radar'; el=lambda a,s_,y:(math.cos(a)*w*s_,y,cz+math.sin(a)*h*s_); N=48; A=[2*math.pi*i/N for i in range(N)]
    loft(g,[[el(a,s_,y) for a in A] for s_,y in((.93,yn-.001),(.93,yn+.014),(.80,yn+.014),(.80,yn-.001))],'steel',sharp=30); [cyl(g,el(a,.865,yn+.013),el(a,.865,yn+.022),.009,'metal2',8) for a in[2*math.pi*(i+.5)/20 for i in range(20)]]
    for a in(math.pi*.72,math.pi,math.pi*1.28): p=V(el(a,.80,yn+.02)); kb(g,tuple(p),(.035,.045,.03),'orange',.005)
    for q in(1,-1): cyl(g,(x-.030,yn+.004,cz+q*.15-.03),(x-.030,yn+.004,cz+q*.15+.03),.013,'steel',12)
    # the array: a round plate, tipped back a little, with rows of small radiating blocks
    ya=yn+.215; wa,ha=half(ya+.06); ra=min(wa,ha)-.045; tl=math.radians(10); nn=V((0,math.cos(tl),math.sin(tl))); vv=V((0,-math.sin(tl),math.cos(tl))); O=V((0,ya,mid(ya)[2])); at=lambda u,v,d=0:tuple(O+V((u,0,0))+vv*v+nn*d); disc=lambda r,d:[at(r*math.cos(a),r*math.sin(a),d) for a in A]
    loft(g,[disc(ra*.96,-.040),disc(ra,-.034),disc(ra,-.004),disc(ra*.975,0)],'aplate',cap0=True,cap1=True,sharp=30); loft(g,[disc(ra+.012,-.022),disc(ra+.012,.006),disc(ra*.985,.006),disc(ra*.985,-.002)],'steel',sharp=30); pu,pv=.0350,.0300; c_=0
    for i in range(-12,13):
        for j in range(-12,13):
            u=(i+(.5 if j%2 else 0))*pu; v=j*pv
            if math.hypot(abs(u)+pu*.42,abs(v)+pv*.42)>ra*.965: continue
            loft(g,[[at(u+a*pu*s_,v+b*pv*s_,d) for a,b in((-1,-1),(1,-1),(1,1),(-1,1))] for s_,d in((.41,-.002),(.36,.008))],'aesa',cap1=True,sharp=10); c_+=1
    # behind it: mount, electronics with cooling fins, coolant lines
    cyl(g,(0,yn-.002,cz),at(0,0,-.038),.075,'metal2',24)
    for a in(math.pi*.25,math.pi*.75,math.pi*1.25,math.pi*1.75): cyl(g,el(a,.70,yn),at(ra*.72*math.cos(a),ra*.72*math.sin(a),-.036),.011,'steel',10)
    for q in(1,-1):
        kb(g,(q*.145,yn+.055,cz),(.09,.11,.20),'panel',.008); [kb(g,(q*.145,yn+.115,cz-.08+.032*k),(.080,.012,.010),'metal',.001) for k in range(6)]
        P=[(q*.05,yn,cz-.17),(q*.05,yn+.07,cz-.17),(q*.07,yn+.12,cz-.12),at(q*.07,-.10,-.036)]; [cyl(g,a,b,.010,'cool' if q>0 else 'orange',10) for a,b in zip(P,P[1:])]
    kb(g,(0,yn+.045,cz+.175),(.17,.09,.06),'panel',.008); [cyl(g,(-.05+.05*k,yn+.09,cz+.175),(-.05+.05*k,yn+.105,cz+.175),.014,'metal',12) for k in range(3)]; print('NOSE array elements',c_,'radius %.3f'%ra,'section %.3f %.3f'%(w,h))
'''+s[a:]
s=s.replace("zf,foot,mode,cwid=None):","zf,foot,mode,cwid=None,seat2=None):")
a=s.index("    d=cab.Dash(sy,sz,hw,lambda x,y:zt"); b=s.index("    RIG['cab']=dict(")
s=s[:a]+'''    for k,(sy_,sz_) in enumerate([(sy,sz)]+([seat2] if seat2 else [])):
        d=cab.Dash(sy_,sz_,hw,lambda x,y:zt(x,y)-.05,mode,k==0); cab.chair('EjSeat',sy_,sz_); d.body('Body')
        for x,z_,s in cab.screens(d): box_on('Body',d,x,z_,(.255*s,.245*s,.012),'panel'); box_on('Body',d,x,z_,(.215*s,.205*s,.018),'screen')
        [kb('Body',(q*.285,sy_,sz_+.106),(.12,.46,.012),'panel',.003) for q in(1,-1)]; cyl('Body',(0,sy_+.30,sz_-.10),(0,sy_+.27,sz_+.13),.016,'metal',10); cyl('Body',(0,sy_+.27,sz_+.13),(0,sy_+.285,sz_+.24),.024,'black',12,r2=.019); kb('Body',(-.285,sy_+.12,sz_+.16),(.10,.05,.05),'black',.012)
'''+s[b:].replace("RIG['cab']=dict(sy=sy","RIG['cab']=dict(seat2=seat2,sy=sy",1)
open('jets/common.py','w',encoding='utf-8',newline='\n').write(s)
ed('jets/cab.py',("def __init__(s,sy,sz,hw,cap,mode):","def __init__(s,sy,sz,hw,cap,mode,hud=True):"),("s.sy,s.sz,s.hw,s.cap,s.mode=sy,sz,hw,cap,mode;","s.sy,s.sz,s.hw,s.cap,s.mode=sy,sz,hw,cap,mode; s.hud=hud;"),("        # head-up display:","        if not s.hud: return\n        # head-up display:"))
s=open('jets/view.py').read()
s=s.replace("port=0,ctl=0):","port=0,ctl=0,nose=0):").replace("    for n in HI:\n","    if 'Nose' in O: O['Nose'].matrix_world=rot('Nose',nose)\n    for n in HI:\n",1)
s=s.replace("V=dict(a=","V=dict(n=((-3.6,9.2,1.3),(0,5.3,-.05),44,dict(nose=1),(-.4,.9,.7)),m=((-.9,8.0,.5),(.15,5.6,-.1),40,dict(nose=1),(-.2,.9,.6)),p=((-4.2,4.6,1.7),(0,2.8,.55),46,{},(-.5,.5,.8)),a=")
open('jets/view.py','w').write(s)
print('edited')
