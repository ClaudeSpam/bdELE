"""Where everything stands. Frame: x right, y out to sea, z=0 quay deck, metres; column c is x=(c-15)*20, row r is y=r*20+10. Writes Base.cfg, read by the game and by view.py"""
import os,random; H=os.path.dirname(os.path.abspath(__file__)); X=lambda c:(c-15)*20.; Y=lambda r:r*20+10.
land=set((c,r) for c in range(31) for r in range(8))
land|=set((c,r) for c in(0,1) for r in range(8,22))            # carrier pier 40 x 280
land|=set((8,r) for r in range(8,18))                          # destroyer pier 20 x 200
dk1=set((c,r) for c in(14,15) for r in range(8,20)); dk2=set((c,r) for c in(17,18) for r in range(13,20))
land|=set((c,r) for c in range(13,20) for r in range(8,20))-dk1-dk2
land|=set((c,r) for c in range(25,31) for r in range(8,21))     # cargo quay 120 x 260
P=[]; put=lambda m,x,y,t=0,z=0:P.append((m,x,y,z,t))
# turn: degrees clockwise seen from above; a piece's front (+y) looks out to sea at 0
for x in(-60,60): put('Guard',x/4,6)
put('HQ',0,60,180); put('Hall',X(17.5),Y(10)-0,180) if 0 else None
for i in range(4): put('Barrack',-108-15*i,34,0); put('Barrack',-108-15*i,68,0)
put('Hall',X(18),Y(9.6),0); put('Store',X(5.5),40,0); put('Store',X(5.5),84,0)
put('Pad',X(1),46); put('Pad',X(1),98)
for x in(80,125,170): put('Berm',x,30)                       # empty berms for the player's own air defence
put('Berm',X(0.9),Y(8.2)+4) if 0 else None
for x,y in((215,25),(240,25),(265,25),(290,25),(215,52),(240,52)): put('Tank',x,y)
put('Ball',268,54); put('Ball',290,54); [put('Pipes',312-6,y,90) for y in range(70,400,20)]
for x in(100,150): put('Store',x,96,0)
put('Slew',X(16),Y(11)); put('Slew',X(13),Y(15)); put('Slew',X(19),Y(16)); put('Slew',X(8),Y(12)); put('Light',X(0)-4,Y(21)); put('Light',X(30),Y(20)+2)
for y in(Y(12),Y(15)): put('Arms',X(30)+8,y,90)
qx=X(25)-10                                                     # cargo quay edge; cranes look to -x
for y in range(170,420,20): put('Rail',qx+3,y,90); put('Rail',qx+19,y,90)
random.seed(3)
for bx in(X(26)+6,X(27)+10,X(28)+14):
    for by in range(176,404,16):
        n=random.choice((1,2,2,3,3)); [put(f'Box{random.randrange(5)}',bx+dx,by+dy,90,k*2.5) for dx in(-3,0,3) for dy in(0,6.3) for k in range(max(0,n-random.choice((0,0,1))))]
for c,r in((2,3),(8,5),(12,5),(19,5),(24,5),(29,4),(0,12),(0,18),(8,9),(8,16),(13,12),(16,16),(19,12),(29,10),(29,14),(29,18),(26,8),(5,7),(22,7)): put('Lamp',X(c)+(9 if c in(29,) else 0),Y(r)+8)
for r in(7,): [put('Line',X(c),Y(r)-9) for c in range(1,30)]; [put('Line',X(c),Y(r)+1) for c in range(1,30)]
[put('Line',x,y,90) for x in(-9,9) for y in(10,30)]
MOVE=[('Crane',qx+19,Y(10),-90),('Crane',qx+19,Y(16),-90)]
DOCK=[('Dock 1',X(14.5),160,400),('Dock 2',X(17.5),260,400)]
# name kind x y heading(from out-to-sea, clockwise) length depth
BERTH=[('Carrier pier','Carrier',X(1)+10+17,Y(14.5),0,260,8),('Destroyer pier west','Warship',X(8)-10-9,Y(12.5),0,120,6),('Destroyer pier east','Warship',X(8)+10+9,Y(12.5),0,120,6),('Dock 1','DryDock',X(14.5),280,0,230,8),('Dock 2','DryDock',X(17.5),330,0,130,8),
('Container quay','Container',qx-14,Y(14),0,240,7),('Tanker jetty','Tanker',X(30)+10+13,Y(13.5),0,170,7),('Helipad 1','Helipad',X(1),46,0,26,0),('Helipad 2','Helipad',X(1),98,0,26,0),('Launch basin','Spawn',X(22),Y(17),0,170,7),*[('Sea gate '+n,'SeaGate',x,900,0,0,8) for n,x in(('carrier',X(1)+27),('west',X(8)-19),('east',X(8)+19),('dock 1',X(14.5)),('dock 2',X(17.5)),('cargo',qx-14),('tanker',X(30)+23))]]
def edges():
    for c,r in sorted(land):
        for dc,dr,t in((0,1,0),(1,0,90),(0,-1,180),(-1,0,270)):
            if (c+dc,r+dr) not in land and not(dr==-1 and c in(14,15,16)): yield X(c)+dc*10,Y(r)+dr*10,t
if __name__=='__main__':
    f=lambda *a:', '.join(f'{v:g}' if isinstance(v,(int,float)) else v for v in a); o=['// Kerbin naval base layout, written by navy/base/layout.py','ELE_NAVAL_BASE','{']
    rows={}
    for c,r in land: rows.setdefault(r,[]).append(c)
    runs=[]
    for r in sorted(rows):
        cs=sorted(rows[r]); a=cs[0]
        for q,w in zip(cs,cs[1:]+[99]):
            if w!=q+1: runs.append((a,q,r)); a=w
    # merge equal runs of neighbouring rows into one block
    done=[]; op={}
    for a,b,r in runs:
        k=(a,b)
        if k in op and op[k][1]==r-1: op[k][1]=r
        else:
            if k in op: done.append((*k,*op[k]))
            op[k]=[r,r]
    done+=[(*k,*v) for k,v in op.items()]
    o+=[f'\tland = {f(X(a)-10,X(b)+10,r0*20,r1*20+20)}' for a,b,r0,r1 in done]; o+=[f'\tpiece = {f(*p)}' for p in P]; o+=[f'\tcrane = {f(m,x,y,t)}' for m,x,y,t in MOVE]; o+=[f'\tdock = {f(*d)}' for d in DOCK]; o+=[f'\tberth = {f(*b)}' for b in BERTH]; o.append('}')
    os.makedirs(H+'/mod',exist_ok=True); open(H+'/mod/Base.cfg','w').write('\n'.join(o)+'\n'); print(len(done),'blocks',len(P),'pieces',len(land),'tiles',sum(1 for _ in edges()),'edges')
