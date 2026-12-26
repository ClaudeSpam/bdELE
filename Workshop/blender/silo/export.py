"""Writes Silo.mu. args: outdir"""
import sys,os; HS=os.path.dirname(os.path.abspath(__file__)); O=sys.argv[sys.argv.index('--')+1]; sys.argv=sys.argv[:sys.argv.index('--')+1]+[O,'misc']
src=open(HS+'/../airlifter/export.py').read().split("if W=='hold':")[0].replace("from shape import *;","").replace("if W!='iva': bpy.ops.wm.open_mainfile(filepath=f'{H}/{W}.blend')","")
__file__=os.path.join(HS,'..','airlifter','export.py'); exec(src); exec(open(HS+'/shape.py').read()); bpy.ops.wm.open_mainfile(filepath=HS+'/silo.blend')
for ob in bpy.data.objects: ob.location=(0,0,0)
m=begin('Silo'); R=lambda a,r,z:(r*math.cos(math.radians(a)),r*math.sin(math.radians(a)),z)
for g,i in(('Shaft',0),('Mount',0),('Walk',0),('Pipes',0),('Lamps',1)): m.node(g); m.n+=m.mesh(M(g),UP,i); m.end()
wedge=lambda n,a0,a1,r0,r1,z0,z1,k=1:cvx(m,n,[R(a0+(a1-a0)*i/k,r,z) for i in range(k+1) for r in(r0,r1) for z in(z0,z1)],UP,0,0)
for i in range(12): wedge(f'col_wall{i}',30*i,30*i+30,RI,RO,.02,G+.6)
cvx(m,'col_floor',[R(30*i,RI,z) for i in range(12) for z in(0,.25)],UP,0,0); c8=1/math.cos(math.pi/8)
for i in range(8): a=22.5+45*i; wedge(f'col_apron{i}',a,a+45,RI,8.4*c8*.995,G-1.6,G+.22); cvx(m,f'col_curb{i}',[R(q,r,z) for q in(a,a+45) for r,z in((RI+.05,G),(6.2*c8,G),(RI+.05,TOP),(5.95*c8,TOP))],UP,0,0)
for i in range(8): wedge(f'col_ring{i}',45*i,45*i+45,1.06,1.5,TBL-.34,TBL-.02)
for i in range(4): a=45+90*i; cvx(m,f'col_leg{i}',[R(a+d,r,z) for z,r0,r1,w in((.25,2.1,2.8,8),(TBL-.3,1.15,1.52,8)) for r in(r0,r1) for d in(-w,w)],UP,0,0)
for k,z in enumerate(RINGS):
    for a in(0,90,180,270):
        for j,(p,q) in enumerate(((6,36),(54,84)) if a==0 else((6,45),(45,84))): wedge(f'col_deck{k}_{a}_{j}',a+p,a+q,2.42,3.56,z-.05,z)
for s in(1,-1): bx(m,'col_vent',-1.8,1.8,s*6.95-.67,s*6.95+.67,G+.2,G+.68,UP)
bx(m,'col_box',-5.8,-4.2,-5.55,-4.45,G+.2,G+1.6,UP); bx(m,'col_power',-5.85,-4.15,4.45,5.55,G+.2,G+1.22,UP)
m.caps('ladder',R(45,3.16,G/2+.3),look(UP(R(45,1,0)),(0,1,0)),.25,G+.4,'Ladder')
for i,z in enumerate((3.4,9.6,14.6,19.6)): m.light(f'siloLight{i}',UP(R(20+90*i,2.9,z)),(0,0,0,1),1.05,9.5,(1,.93,.78,1),0)
m.light('mastLight',UP((4.7,4.7,G+3.4)),look(UP((-1,-1,-.9)),(0,1,0)),1.8,22,(1,.95,.82,1),95)
for s,n in((1,'R'),(-1,'L')):
    pv=(s*HX,0,TOP+.36); m.node('Door'+n,UP(pv)); m.n+=m.mesh(M('Door'+n),UP,0,UP(pv)); loc=lambda v,p=pv:UP(tuple(a-b for a,b in zip(v,p)))
    cvx(m,'col_door'+n,[(s*max(.02,4.0*math.cos(math.radians(q))),4.0*math.sin(math.radians(q)),z) for q in range(-90,91,15) for z in(TOP+.07,TOP+.07+DT)],loc)
    for j,y in enumerate((-1.4,1.4)): m.node(f'rodEnd{n}{j}',UP((-s*1.25,y,.62))); m.end()
    m.end()
    for j,y in enumerate((-1.4,1.4)):
        for g in('RamBody','RamRod'): m.node(f'{g}{n}{j}',UP((s*5.6,y,TOP+.10))); m.n+=m.mesh(M(g),lambda v:(v[0],v[1],v[2])); m.end()
    m.node('vent'+n,UP((0,s*6.95,G+.7))); m.end()
m.node('launchPoint',UP((0,0,TBL))); m.end()
m.mats('Silo',1); m.save('Silo')
