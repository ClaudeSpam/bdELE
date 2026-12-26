# two ship missiles, grey shapes only, 4.1 m tall to fit the destroyer's cells. Standing up, z up, ground 0. Zenith at x=-1, Pike at x=+1
import sys; sys.path.insert(0,'D:/KSP_Dev/blender/strato2'); from tools import *
G=mat('body',(.50,.515,.53),.42); G2=mat('dark',(.22,.235,.25),.5); W=mat('nose',(.68,.69,.70),.35); FL=mat('nozzle',(.2,.19,.18),.32,.85); Y=mat('band',(.75,.55,.10),.5); GLS=mat('window',(.02,.05,.07),.08)
Rz=lambda a:Matrix.Rotation(a,4,'Z'); Tr=lambda *p:Matrix.Translation(p)
def grp(f,M):
    a=set(bpy.data.objects); f(); bpy.context.view_layer.update()
    for o in set(bpy.data.objects)-a: o.matrix_world=M@o.matrix_world
def fin(name,root,tipc,span,r,z,sweep,t,m=G2):
    # a wedge section fin standing on the body: root chord from z up, tip swept back
    def sec(x,z0,c,h): return [(x,0,z0),(x,h,z0+c*.35),(x,h*.8,z0+c*.75),(x,0,z0+c),(x,-h*.8,z0+c*.75),(x,-h,z0+c*.35)]
    v=sec(r-.012,z,root,t)+sec(r+span,z+sweep,tipc,t*.45); n=6; mesh(name,v,[tuple(range(n)),tuple(range(n,2*n))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],m,'Fins')
    if 'trake' not in name: rod(name+' hub',(r-.005,0,z+root*.45),(r+.03,0,z+root*.45),.028,S,'Fins',14)
def band(z,r,m,h=.03): turn('Band',[(z,r-.002),(z,r+.0025),(z+h,r+.0025),(z+h,r-.002)],(0,0,0),'z',m,'Bands',64)
def joint(z,r): turn('Joint',[(z-.004,r),(z-.004,r+.0035),(z+.004,r+.0035),(z+.004,r)],(0,0,0),'z',G2,'Bands',64)
def nozzle(r,z=0): turn('Nozzle',[(z,r*.80),(z+.03,r*.78),(z+.16,r*.42),(z+.18,r*.42),(z+.18,0),(z+.17,0),(z+.16,r*.34),(z+.02,r*.70),(z,r*.72),(z,r*.80)],(0,0,0),'z',FL,'Engines',48)
def screws(z,r,n=12):
    for i in range(n): a=2*math.pi*i/n; rod('Screw',((r-.002)*math.cos(a),(r-.002)*math.sin(a),z),((r+.003)*math.cos(a),(r+.003)*math.sin(a),z),.007,S,'Bands',8)
def zenith():
    R1,R2=.265,.175; k=turn('Booster',[(.10,0),(.10,R1),(1.62,R1),(1.80,R2+.01),(1.80,0)],(0,0,0),'z',G,'Skin',72,30); boo(k,turn('c',[(0,R1*.86),(.24,R1*.80),(.24,0),(0,0)],(0,0,0),'z',I2,'cut',48)); smooth(k,30); check(k); nozzle(R1,.0)
    u=turn('Upper stage',[(1.80,0),(1.80,R2),(3.12,R2),(3.34,R2*.86),(3.56,R2*.66),(3.80,R2*.40),(3.98,R2*.17),(4.07,R2*.05),(4.09,0)],(0,0,0),'z',G,'Skin',72,40)
    boo(u,box('c',R2*.28,R2*1.2,-.055,.055,3.36,3.62,GLS,'cut',.0,Matrix.Identity(4))); smooth(u,40); check(u); turn('Nose cap',[(3.86,R2*.312),(3.98,R2*.18),(4.07,R2*.06),(4.10,0)],(0,0,.002),'z',W,'Skin',48,40)
    grp(lambda:box('Sensor window',-.004,.004,-.045,.045,-.10,.10,GLS,'Details',.003),Tr(R2*.50,0,3.49)@Matrix.Rotation(-.42,4,'Y'))
    for i in range(4):
        a=math.radians(45+90*i); grp(lambda:(fin('Booster fin',.36,.20,.17,R1,.16,.06,.018),fin('Upper fin',.26,.13,.12,R2,1.90,.05,.012),fin('Long strake',.95,.80,.045,R2,2.22,.05,.009)),Rz(a))
        for z in(3.18,3.23,3.28): grp(lambda:turn('Side jet',[(0,0),(0,.016),(.006,.014),(.006,0)],(R2*(1 if z<3.2 else .95),0,z),'x',FL,'Details',14),Rz(a+.785))
    [joint(z,R1) for z in(.45,1.15,1.60)]; [joint(z,R2) for z in(2.10,3.12)]; band(1.50,R1,Y); band(2.98,R2,Y,.02); screws(1.58,R1,16); screws(3.09,R2,12); grp(lambda:box('Cable run',R1-.01,R1+.018,-.03,.03,.40,1.60,G2,'Details',.006),Rz(0)); grp(lambda:box('Cable run',R2-.01,R2+.014,-.022,.022,1.86,3.05,G2,'Details',.005),Rz(0))
def pike():
    R=.127; k=turn('Body',[(.05,0),(.05,R),(3.30,R),(3.52,R*.90),(3.72,R*.72),(3.88,R*.50),(4.0,R*.27),(4.07,R*.10),(4.09,0)],(0,0,0),'z',G,'Skin',64,40); boo(k,turn('c',[(0,R*.86),(.2,R*.8),(.2,0),(0,0)],(0,0,0),'z',I2,'cut',40)); smooth(k,40); check(k); nozzle(R,.0)
    turn('Radome',[(3.305,R+.0015),(3.52,R*.905),(3.72,R*.727),(3.88,R*.507),(4.0,R*.277),(4.07,R*.107),(4.10,0)],(0,0,0),'z',W,'Skin',64,40)
    for i in range(4):
        a=math.radians(45+90*i); grp(lambda:(fin('Tail fin',.27,.15,.17,R,.10,.02,.012),fin('Strake',1.15,.98,.05,R,1.35,.10,.008)),Rz(a))
        grp(lambda:box('Fuze window',R-.003,R+.0025,-.022,.022,3.02,3.14,GLS,'Details',.002),Rz(a+.785))
    [joint(z,R) for z in(.42,1.28,2.62,2.95,3.30)]; band(1.18,R,Y,.022); band(2.70,R,Y,.022); screws(2.92,R,10); screws(.40,R,10); grp(lambda:box('Cable run',R-.008,R+.012,-.018,.018,.42,2.9,G2,'Details',.004),Rz(0))
grp(zenith,Tr(-.55,0,0)); grp(pike,Tr(.55,0,0))
if 'cut' in COL: sc.collection.children.unlink(COL['cut'])
bpy.ops.wm.save_as_mainfile(filepath='D:/KSP_Dev/blender/shipmsl/quick.blend')
