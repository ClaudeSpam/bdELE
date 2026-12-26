"""Writes the submarine .mu files. args: outdir ext|int|arms A|B|X"""
import sys,os; HS=os.path.dirname(os.path.abspath(__file__)); _a=sys.argv[sys.argv.index('--')+1:]; W,K=_a[1],_a[2]
src=open(HS+'/../airlifter/export.py').read().split("if W=='hold':")[0]
src=src.replace("'iva':'LiftDeck'}[W]","'iva':'LiftDeck'}.get(W,'')").replace("from shape import *;","").replace("if W!='iva': bpy.ops.wm.open_mainfile(filepath=f'{H}/{W}.blend')","")
_w=W; __file__=os.path.join(HS,'..','airlifter','export.py'); exec(src); W=_w; H=HS; sys.path[:0]=[H]; from slines import *; f3=None
TEX={'ext':'Sub'+K,'int':'Sub'+K+'In','arms':'SubArms'}[W]; FA=f'{H}/fast_{W}_{K}.blend'; bpy.ops.wm.open_mainfile(filepath=FA if os.path.exists(FA) else f'{H}/{W}_{K}.blend'); ID=lambda v:(v[0],v[1],-v[2])
def mats(m,glass=False):
    m.I(10,2 if glass else 1); m.S(TEX+'0'); m.S('KSP/Emissive/Bumped Specular'); m.I(7); m.S('_MainTex'); m.I(4,0); m.F(1,1,0,0); m.S('_BumpMap'); m.I(4,1); m.F(1,1,0,0); m.S('_Color'); m.I(0); m.F(1,1,1,1); m.S('_SpecColor'); m.I(0); m.F(.4,.4,.41,1); m.S('_Shininess'); m.I(3); m.F(.25); m.S('_Emissive'); m.I(4,2); m.F(1,1,0,0); m.S('_EmissiveColor'); m.I(0); m.F(1,1,1,1)
    if glass: m.S(TEX+'Glass'); m.S('KSP/Alpha/Translucent Specular'); m.I(4); m.S('_MainTex'); m.I(4,0); m.F(1,1,0,0); m.S('_Color'); m.I(0); m.F(.55,.75,.85,.42); m.S('_SpecColor'); m.I(0); m.F(.6,.65,.7,1); m.S('_Shininess'); m.I(3); m.F(.4)
    m.I(12,3); [(m.S(TEX+e+'.png'),m.I(k)) for e,k in(('',0),('_NRM',1),('_GLOW',0))]
def out(m,name,glass=False): mats(m,glass); m.save(name)
def sub(m,name,g,pos,rot=(0,0,0,1),f=ID): m.node(name,pos,rot); m.n+=m.mesh(M(g),f); m.end()
if W!='arms': s=Sub(K); k=s.R/4.6; E=json.load(open(f'{H}/ext_{K}.json'))
if W=='ext':
    r5=math.sqrt(.5)
    def lids(m,f):
        for i,(x,y,z) in enumerate(E['cells']): q=1 if i%2==0 else -1; o=q*s.cell_r; m.node(f'lid{i+1}',f((x+o,y,z+.018))); m.n+=m.mesh(M('lid'),lambda v,o=o:ID((v[0]-o,v[1],v[2]))); m.end()
    for n in('Bow','Hull','Stern','Sail'):
        f=PART(s.org[n]); m=begin(f'Sub{K}{n}'); add(m,n,f)
        for c,p,_ in E['col'].get(n,[]): cvx(m,'col_'+c,p,f,0,9)
        if s.cell_part==n: lids(m,f)
        if n=='Bow':
            for i,p in enumerate(E['tubeDoor']): sub(m,f'tubeDoor{i+1}',f'tubeDoor{i+1}',f(p))
            m.node('shaft'); m.end()
        fx,fy,fz=E['fin']; at='Bow' if fy>s.cut[1] else 'Hull'
        if n==at: [sub(m,'planeF'+q,'planeF'+q,f((e*fx,fy,fz))) for q,e in(('R',1),('L',-1))]
        if n=='Hull':
            d=look((0,1,0),(0,0,-1)); w=E['well']; m.caps('airlockBridge',f((0,w[1]+.25,w[2]+.55)),d,.30,.8,'Airlock'); m.caps('airlockDeck',f((0,s.dy,s.ztop(s.dy)+.62)),d,.30,.8,'Airlock')
        if n=='Stern':
            x0,ty=E['tail']; sub(m,'propR','propR',f(E['prop']))
            for a,q in((45,'A'),(135,'B'),(-45,'C'),(-135,'D')):
                t=math.radians(a); X=Vector((math.cos(t),0,-math.sin(t))); Q=Matrix((X,(0,1,0),X.cross(Vector((0,1,0))))).transposed().to_quaternion(); m.node('tail'+q,f((x0*math.cos(t),ty,x0*math.sin(t))),(Q.x,Q.y,Q.z,Q.w)); sub(m,'plane'+q,'blade',(0,0,0)); m.end()
            y=s.cut[2]-3*k; m.node('cmTransform',f((0,y,s.ztop(y)+.3)),look((0,-.6,-.8),(0,-.8,.6))); m.end(); m.node('shaft'); m.end()
        if n=='Sail':
            add(m,'SailGlass',f,1)
            for q,p in zip('ABCD',E['mast']):
                p=(p[0],p[1],p[2]+.03); m.node('mast'+q,f(p)); 
                hd,st=[M('mast'+q).copy() for _ in(0,1)]                    # head and tube apart: the tube slides into itself as the mast comes down
                for me_,keep in((hd,0),(st,1)):
                    bm=bmesh.new(); bm.from_mesh(me_); bmesh.ops.delete(bm,geom=[g for g in bm.faces if (max(v.co.z for v in g.verts)<=-.019)!=bool(keep)],context='FACES'); bm.to_mesh(me_); bm.free()
                m.node('stem'+q); m.n+=m.mesh(st,ID); m.end()
                if q!='D': m.n+=m.mesh(hd,ID)
                else: m.node('radarBase',(0,0,0),(-r5,0,0,r5)); m.node('radarSpin'); m.n+=m.mesh(hd,UP); m.end(); m.end()
                if q=='A': m.node('scopeCam',ID((0,.24*k,.22*k)),look((0,1,0),(0,0,-1))); m.end()
                m.end()
        out(m,f'Sub{K}{n}',n=='Sail')
if W=='arms':
    r=math.sqrt(.5); ex=(-r,0,0,r)
    for g,n,L,R,e in(('Torp','Torpedo',2.30,.24,-2.32),('SLBM','SLBM',4.80,.75,-4.82)):
        m=begin('Sub'+n); add(m,g,UP); cvx(m,'col',[(a*math.cos(t),y,a*math.sin(t)) for y,a in((-L,R*.6),(-L*.85,R),(L*.55,R),(L,R*.2)) for t in[i*math.pi/5 for i in range(10)]],UP,0,0)
        if g=='Torp': m.node('prop',UP((0,-2.08,0))); m.n+=m.mesh(M('torpProp'),UP); m.end()
        for t in('exhaustTransform','boostTransform'): m.node(t,(0,0,e),ex); m.end()
        out(m,'Sub'+n)
if W=='int':
    J=json.load(open(f'{H}/int_{K}.json')); o=s.org['Hull']; f=lambda v:(-(v[0]-o[0]),v[2]-o[2],-(v[1]-o[1])); m=begin(f'Sub{K}IVA',20); LG=[Vector((l[0],l[1],l[2]*2.5)) for l in J['lights']]
    # every room gets its own mesh, so each is lit by its own few lamps
    me=M('Rooms'); own=[]
    for p in me.polygons: c=p.center; v=Vector((0,c.y,c.z*2.5)); own.append(min(range(len(LG)),key=lambda i:(LG[i]-v).length))
    for i in range(len(LG)):
        bm=bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[bm.faces[j] for j,q in enumerate(own) if q!=i],context='FACES'); 
        if not bm.faces: continue
        q=me.copy(); bm.to_mesh(q); bm.free(); m.node(f'Room{i}',layer=20); m.n+=m.mesh(q,f); m.end()
    m.node('RoomsGlass',layer=20); m.n+=m.mesh(M('RoomsGlass'),f,1); m.end()
    # moving pieces: a holder at the pivot, the mesh turned to its yaw; code finds them by name
    for n,g,p,yaw in J['mov']: q=yaw*math.pi/360; m.node(n,f(p),(0,-math.sin(q),0,math.cos(q)),layer=20); m.n+=m.mesh(M(g),lambda v:(-v[0],v[2],-v[1])); m.end()
    for n,p,_ in J['col']['Rooms']:
        if n not in('rail','chair'): cvx(m,'c_'+n,p,f,16,0)      # chairs are not solid: getting up put kerbals on top of theirs, wedged
    for n,p,yaw in J['seats']: a=math.radians(yaw); m.node(n,f(p),look(tuple(p_-q for p_,q in zip(f((-math.sin(a),math.cos(a),0)),f((0,0,0)))),(0,1,0)),layer=16); m.end()
    for i,l in enumerate(J['lights']): m.light('cabinLight%d'%i,f(l[:3]),(0,0,0,1),.8,max(5.5,l[3]*.95),(1,.95,.86,1),0)
    sh=bmesh.new(); sh.from_mesh(me); ST=[(Matrix.Rotation(-math.radians(yw),4,'Z'),Vector(q)) for _,q,yw in J['seats']]; inch=lambda v:any(abs(l.x)<.34 and -.42<l.y<.26 and -.42<l.z<.75 for R_,q in ST for l in[R_@(v-q)]); bmesh.ops.delete(sh,geom=[g for g in sh.faces if all(inch(v.co) for v in g.verts)],context='FACES'); bmesh.ops.triangulate(sh,faces=sh.faces); bmesh.ops.remove_doubles(sh,verts=sh.verts,dist=.001); sh.verts.index_update(); print('shell',len(sh.verts)); col(m,'shellCollider',sh,f,0,16); out(m,f'Sub{K}IVA',True)
