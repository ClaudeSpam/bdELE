# writes ShipZenith.mu and ShipPike.mu: nose +z, middle at the origin, tail at -2.05, exactly as ShipSAM.mu lies. arg: outdir
import sys; T='D:/KSP_Dev/blender/truck/export.py'; A='D:/KSP_Dev/blender/airlifter/export.py'; __file__=T; s=open(T).read(); exec(s[:s.index('# ---------------- truck body')]); import bmesh
a=open(A).read(); exec(a[a.index('def cvx'):a.index('def bx')]); bpy.ops.wm.open_mainfile(filepath='D:/KSP_Dev/blender/shipmsl/game.blend')
F=lambda v:(-v[0],v[1],v[2]-2.05); q=math.sqrt(.5); ex=(-q,0,0,q)
for n,prof in(('Zenith',((.02,.25),(1.62,.26),(3.12,.172),(4.08,.03))),('Pike',((.02,.12),(3.30,.127),(4.08,.03)))):
    m=begin('Ship'+n); m.node(n); m.n+=m.mesh(M(n+'Mesh'),F,0); m.end(); cvx(m,'col',[(r*math.cos(i*math.pi/4),r*math.sin(i*math.pi/4),z) for z,r in prof for i in range(8)],F,0,0); m.node('exhaustTransform',(0,0,-2.06),ex); m.end(); m.end()
    m.I(10,1); m.S('ShipMissilePaint'); m.S('KSP/Specular'); m.I(4); m.S('_MainTex'); m.I(4,0); m.F(1,1,0,0); m.S('_Color'); m.I(0); m.F(1,1,1,1); m.S('_SpecColor'); m.I(0); m.F(.4,.4,.41,1); m.S('_Shininess'); m.I(3); m.F(.25); m.I(12,1); m.S('ShipMissiles.png'); m.I(0)
    open(f'{OUT}/Ship{n}.mu','wb').write(m.b); print('MU',n,m.n,'tris',len(m.b))
