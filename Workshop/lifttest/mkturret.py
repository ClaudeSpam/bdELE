import math
H="""ship = {n}
version = 1.12.5
description = {d}
type = VAB
size = 4,6,4
steamPublishedFileId = 0
persistentId = 0
rot = 0,0,0,1
missionFlag = Squad/Flags/default
vesselType = Base
"""
I=(0,0,0,1); S=math.sqrt(.5)
def rot(q,v):
    x,y,z,w=q; a=(y*v[2]-z*v[1]+w*v[0], z*v[0]-x*v[2]+w*v[1], x*v[1]-y*v[0]+w*v[2])
    return (v[0]+2*(y*a[2]-z*a[1]), v[1]+2*(z*a[0]-x*a[2]), v[2]+2*(x*a[1]-y*a[0]))
class P:
    def __init__(s,name,pos,q=I,par=None,here=None,there=None,mods=""): s.n=name;s.p=pos;s.q=q;s.par=par;s.h=here;s.t=there;s.m=mods;s.k=[]
def write(path,name,desc,ps):
    for i,p in enumerate(ps): p.id=f"{p.n}_{4100000001+i}"
    for p in ps:
        if p.par: p.par.k.append(p)
    f=H.format(n=name,d=desc)
    for p in ps:
        c=lambda v:",".join(f"{x:.5f}" for x in v)
        f+="PART\n{\n"+f"\tpart = {p.id}\n\tpartName = Part\n\tpos = {c(p.p)}\n\tattPos = 0,0,0\n\tattPos0 = {c([a-b for a,b in zip(p.p,p.par.p)] if p.par else p.p)}\n\trot = {c(p.q)}\n\tattRot = 0,0,0,1\n\tattRot0 = {c(p.q)}\n\tmir = 1,1,1\n\tsymMethod = Radial\n\tautostrutMode = Off\n\trigidAttachment = False\n\tistg = 0\n\tresPri = 0\n\tdstg = 0\n\tsidx = -1\n\tsqor = -1\n\tsepI = 0\n\tattm = {0 if p.h or not p.par else 1}\n\tmodCost = 0\n\tmodMass = 0\n\tmodSize = 0,0,0\n"
        for k in p.k: f+=f"\tlink = {k.id}\n"
        if p.par and not p.h: f+=f"\tsrfN = srfAttach,{p.par.id}\n"
        if p.h: f+=f"\tattN = {p.h},{p.par.id}\n"
        for k in p.k:
            if k.h: f+=f"\tattN = {k.t},{k.id}\n"
        f+=p.m+"}\n"
    open(path,"w",newline="\n").write(f)
def turret(path,name,weapon="bahaHiddenVulcan"):
    A=[]
    def add(*a,**k): A.append(P(*a,**k)); return A[-1]
    root=add("probeStackLarge",(0,1,0))
    b=root;y=.7
    b1=add("batteryBankLarge",(0,.70,0),par=root,here="top",there="bottom")
    b2=add("batteryBankLarge",(0,.448,0),par=b1,here="top",there="bottom")
    ad=add("adapterSize2-Size1",(0,2.44,0),par=root,here="bottom",there="top")
    ro=add("IR.Rotatron.Basic.v3",(0,3.79,0),par=ad,here="bottom",there="top")
    c1=add("strutCube",(0,4.1187,0),par=ro,here="bottom",there="top")
    pi=add("IR.Pivotron.Basic.v3",(0,4.5475,0),par=c1,here="bottom",there="top")
    c2=add("strutCube",(0,4.9762,0),par=pi,here="bottom",there="top")
    pl=add("structuralPanel2",(0,5.1325,0),par=c2,here="bottom",there="top")
    f=(S,0,0,S) # part up -> world forward
    add("missileController",(0,1.0,1.25),q=(S,0,0,S),par=root)
    for x in (-.5,.5): add("baha20mmAmmo",(x,5.16+.1129,-.7),par=pl)
    # side armour stands on the cradle
    for x,q in ((-.95,(0,0,S,S)),(.95,(0,0,-S,S))):
        for z in (-.5,.5): add("structuralPanel1",(x,5.66,z),q=(0,0,S,S),par=pl)
    for x in (-.4,.4): add("strutCube",(x,5.29,.2),par=pl); add("strutCube",(x,5.29,-.2),par=pl)
    for x in (-.4,0,.4): add("batteryBankMini" if False else "strutCube",(x,4.98,-.6),q=(1,0,0,0),par=pl)
    g=(0,0,0,1)
    for x in (-.4,.4): add(weapon,(x,5.43,.3),q=g,par=pl)
    write(path,name,"Two fixed guns on Infernal Robotics joints. Turn guard mode on and it aims and fires by itself; or move it by hand from the Infernal Robotics window.",A); return len(A)
K="D:/KSP_Dev/KSP_Stock3/Ships/SPH/"
print(turret(K+"ELE Joint Turret.craft","ELE Joint Turret"))
A=[P("probeStackLarge",(0,1,0))]; r=A[0]
A.append(P("adapterSize2-Size1",(0,2.44,0),par=r,here="bottom",there="top")); A.append(P("missileController",(0,1,1.25),q=(S,0,0,S),par=r)); a=P("batteryBankLarge",(0,.7,0),par=r,here="top",there="bottom"); A.append(a)
write(K+"ELE Joint Target.craft","ELE Joint Target","test target",A)
