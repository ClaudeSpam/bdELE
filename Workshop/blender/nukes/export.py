"""Writes the .mu files. args: outdir big|small"""
import sys,os; HS=os.path.dirname(os.path.abspath(__file__)); _a=sys.argv[sys.argv.index('--')+1:]; O,W=_a[:2]; sys.argv=sys.argv[:sys.argv.index('--')+1]+[O,'misc']
src=open(HS+'/../airlifter/export.py').read().split("if W=='hold':")[0].replace("from shape import *;","").replace("if W!='iva': bpy.ops.wm.open_mainfile(filepath=f'{H}/{W}.blend')","")
__file__=os.path.join(HS,'..','airlifter','export.py'); exec(src); W=_a[1]; TEX='Nuke'+W.title(); bpy.ops.wm.open_mainfile(filepath=f'{HS}/{W}.blend'); r2=math.sqrt(.5); EX=(-r2,0,0,r2)
for ob in bpy.data.objects: ob.location=(0,0,0)
def out(m,name):
    m.I(10,1); m.S(name); m.S('KSP/Bumped Specular'); m.I(5); m.S('_MainTex'); m.I(4,0); m.F(1,1,0,0); m.S('_BumpMap'); m.I(4,1); m.F(1,1,0,0); m.S('_Color'); m.I(0); m.F(1,1,1,1); m.S('_SpecColor'); m.I(0); m.F(.35,.35,.36,1); m.S('_Shininess'); m.I(3); m.F(.22); m.I(12,2); m.S(TEX+'.png'); m.I(0); m.S(TEX+'_NRM.png'); m.I(1); m.save(name)
def turn(name,parts,dur,n=16):
    """parts: path -> (axis x|y, from, to) degrees"""
    m.I(2,1); m.S(name); m.F(*[0]*6); m.I(0,4*len(parts)); e=lambda t:(lambda u:u*u*(3-2*u))(min(1,max(0,t/dur)))
    for p,(ax,a,b) in parts.items():
        g=lambda t:math.radians(a+(b-a)*e(t))/2
        for c,h in(('x',(lambda t:math.sin(g(t))) if ax=='x' else lambda t:0),('y',(lambda t:math.sin(g(t))) if ax=='y' else lambda t:0),('z',lambda t:0),('w',lambda t:math.cos(g(t)))):
            m.S(p); m.S('m_LocalRotation.'+c); m.I(0,8,8,n+1)
            for i in range(n+1): t=dur*i/n; d=(h(t+1e-3)-h(t-1e-3))/2e-3; m.F(t,h(t),d,d); m.I(0)
    m.S(name); m.B(0)
rnd=lambda prof,k=12:[(r*math.cos(2*math.pi*i/k),y,r*math.sin(2*math.pi*i/k)) for y,r in prof for i in range(k)]
def tail(z): m.node('exhaustTransform',(0,0,z),EX); m.end(); m.node('boostTransform',(0,0,z),EX); m.end()
def petals(g,off,R,y):
    for i in range(4): a=math.radians(off+90*i); u=(math.cos(a),math.sin(a),0); q=look((0,0,1),u); m.node(f'hinge{i}',(u[0]*R,u[1]*R,y),tuple(q)); m.node(f'petal{i}'); m.n+=m.mesh(M(g),UP); m.end(); m.end()
if W=='big':
    m=begin('Reckoning'); m.node('Upper'); m.n+=m.mesh(M('ICBM'),UP); m.end(); cvx(m,'col_upper',rnd([(-.95,.95),(3.2,.95),(5.6,.8),(7.4,.40),(8.1,.05)]),UP); m.node('Stage1'); m.node('stageSkin'); m.n+=m.mesh(M('Stage1'),UP); m.end(); cvx(m,'col_stage',rnd([(-8.02,1.03),(-7.25,.95),(-.96,.95)]),UP); m.node('boostExhaust',(0,0,-8.3),EX); m.end(); m.end(); m.node('exhaustTransform',(0,0,-1.5),EX); m.end(); out(m,'Reckoning')
    m=begin('ReckoningStand'); m.node('Frame'); m.n+=m.mesh(M('Stand'),UP); m.end(); pol=lambda q,r,z:(r*math.cos(math.radians(q)),r*math.sin(math.radians(q)),z)
    for i in range(8): cvx(m,f'col_ring{i}',[pol(45*i+d,r,z) for d in(-22.5,22.5) for r in(1.04,1.46) for z in(1.56,1.89)],UP,0,0)
    for i in range(4): a=45+90*i; cvx(m,f'col_leg{i}',[pol(a+d,r,z) for z,r0,r1,w in((0,1.76,2.40,9),(.12,1.76,2.40,9),(1.6,1.2,1.42,5)) for r in(r0,r1) for d in(-w,w)],UP,0,0)
    cvx(m,'col_mast',[(2.55+.3*z/10.7+sx*w,sy*w,z) for z,w in((0,.6),(10.8,.32)) for sx in(-1,1) for sy in(-1,1)],UP,0,0); out(m,'ReckoningStand')
    m=begin('OldKing'); turn('OldKingBrakes',{f'hinge{i}/petal{i}':('x',0,64) for i in range(4)},.9); m.node('Body'); m.n+=m.mesh(M('King'),UP); m.end(); petals('petalK',0,1.0,.35); cvx(m,'col',rnd([(-3.6,1.1),(-1.0,1.02),(1.1,1.02),(2.6,.84),(3.7,.12)]),UP); tail(-3.7); out(m,'OldKing')
else:
    m=begin('Nightfall'); turn('NightfallWings',{'wingR':('y',88,0),'wingL':('y',-88,0)},.8); m.node('Body'); m.n+=m.mesh(M('Night'),UP); m.end(); s=math.radians(88)/2
    for q,e in(('R',1),('L',-1)): m.node('wing'+q,(.15*e,.246 if e>0 else .290,-.35),(0,e*math.sin(s),0,math.cos(s))); m.n+=m.mesh(M('wing'+q),UP); m.end()
    cvx(m,'col',[(sx*w,y,z) for y,w,t,b in((2.88,.03,.0,-.05),(1.2,.33,.205,-.18),(-1.25,.33,.205,-.18),(-2.8,.2,.095,-.085)) for sx in(-1,1) for z in(t,b)],UP); tail(-2.82); out(m,'Nightfall')
    m=begin('Firebrand'); m.node('Body'); m.n+=m.mesh(M('Fire'),UP); m.end(); cvx(m,'col',rnd([(-3.0,.25),(1.45,.27),(2.6,.185),(3.4,.02)],8)+[(sx*.47,y,z) for sx in(-1,1) for y in(.6,-2.2) for z in(-.13,.13)],UP); tail(-3.34); out(m,'Firebrand')
    m=begin('Ember'); m.node('Body'); m.n+=m.mesh(M('Ember'),UP); m.end(); cvx(m,'col',rnd([(-1.75,.09),(-.75,.17),(.95,.17),(1.8,.03)]),UP); tail(-1.82); out(m,'Ember')
    m=begin('Anvil'); turn('AnvilBrakes',{f'hinge{i}/petal{i}':('x',0,66) for i in range(4)},.45); m.node('Body'); m.n+=m.mesh(M('Anvil'),UP); m.end(); petals('petalA',45,.30,.18); cvx(m,'col',rnd([(-1.95,.17),(-.9,.31),(1.15,.31),(1.9,.2)]),UP); tail(-2.02); out(m,'Anvil')
